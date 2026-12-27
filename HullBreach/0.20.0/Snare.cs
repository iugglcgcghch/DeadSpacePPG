using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class Filament
    {
        private readonly Segment[] nodes;
        private readonly Segment hook;
        internal Filament(Transform parent,SpriteRenderer sr,int count,int layer,float tint){
            nodes=new Segment[count];
            for(int i=0;i<count;i++)nodes[i]=new Segment(parent,Divider.Rope,sr,layer,tint*(i%2==0?.962f:1));
            hook=new Segment(parent,Divider.Hook,sr,layer+1,tint);
        }
        internal void Hang(Vector2 a,Vector2 midA,Vector2 midB,Vector2 end,float width){
            if(!hook.sprite)return;
            Vector2 p=a;
            for(int i=0;i<nodes.Length;i++){
                float t=(i+1f)/nodes.Length;
                Vector2 q=Tissue.Curve(a,midA,midB,end,t);
                nodes[i].Set(p,q,width*(1.03f-.43f*t));p=q;
            }
            var f=end-midB;
            if(f.sqrMagnitude<.000003f)f=Vector2.down;
            f=f.normalized*.119f*width;
            hook.Set(end-f,end+f,.885f*width);
        }
        internal void Hide(){
            foreach(var c in nodes)if(c.sprite)c.Hide();
            if(hook.sprite)hook.Hide();
        }
    }
    public sealed partial class Divider
    {
        private Filament tongue;
        private LimbBehaviour throat;
        private DistanceJoint2D grip;
        private float wind,next,squeeze;
        private int grabs,slashes;
        private bool swept;
        private void Thread(){
            if(head)tongue=new Filament(head.transform,head.GetComponent<SpriteRenderer>(),12,21,1.25f);
        }
        private void Unhook(){
            wind=squeeze=0;swept=false;rig.Reach=0;rig.Windup=0;
            if(grip){grip.enabled=false;Destroy(grip);}
            grip=null;throat=null;
            if(tongue!=null)tongue.Hide();
            next=age+1.22f;
        }
        private bool Viable(LimbBehaviour l){
            return Senses.Living(l)&&!l.ImmuneToDamage&&!l.Frozen&&Sunder.Parent(l,Senses.Part(l.Person,"UpperBody"));
        }
        private void Snatch(bool facing){
            if(!Mouth||tongue==null)return;
            var tr=head.transform;
            var lips=new Vector2(.122f,-.077f);
            float dt=Time.fixedDeltaTime;
            Vector2 want=lips+new Vector2(.086f+.038f*Mathf.Sin(age*4),-.321f);
            float wave=.108f;
            if(throat&&(!Viable(throat)||!facing||!target||throat.Person!=target.Person))Unhook();
            if(!throat&&facing&&target&&rig.Standing&&age>next){
                var pick=Senses.Part(target.Person,"Head");
                if(Viable(pick)){
                    var diff=(Pos(pick)-Pos(head))/size;
                    if(diff.x*rig.Facing>.105f&&diff.magnitude<1.86f)throat=pick;
                }
            }
            if(throat){
                var from=(Vector2)tr.TransformPoint(lips);
                var to=Pos(throat);
                var far=(to-from).magnitude/size;
                if((to.x-from.x)*rig.Facing<-.038f||far>2.16f||!eyes.Sight(from,to,host,throat.Person,null)){
                    Unhook();return;
                }
                wind+=dt;
                float send=Tissue.Ease(.274f,.51f,wind);
                want=Vector2.Lerp(want,tr.InverseTransformPoint(to),send);
                wave=.096f+.161f*(1-send);
                rig.Windup=.81f*Tissue.Ease(0,.21f,wind)-.67f*send;
                if(!grip&&send>=.997f){
                    grip=head.gameObject.AddComponent<DistanceJoint2D>();
                    grip.autoConfigureDistance=false;grip.autoConfigureConnectedAnchor=false;
                    grip.enableCollision=true;grip.maxDistanceOnly=true;
                    grip.anchor=lips;grip.connectedAnchor=Vector2.zero;
                    grip.connectedBody=throat.PhysicalBehaviour.rigidbody;
                    grip.distance=far*size;
                    grabs++;Vox.At(rib,Cue.Divider);
                }
                if(grip){
                    if(!grip.connectedBody||!grip.enabled){Unhook();return;}
                    squeeze+=dt;
                    grip.distance=Mathf.MoveTowards(grip.distance,.677f*size,dt*.72f*size);
                    rig.Reach=Tissue.Ease(.44f,.79f,squeeze)*(1-Tissue.Ease(1.38f,1.76f,squeeze));
                    throat.Person.OxygenLevel=Mathf.Max(.01f,throat.Person.OxygenLevel-dt*.93f);
                    throat.Person.AddPain(.4f*dt);
                    var neck=throat.PhysicalBehaviour.rigidbody;
                    neck.AddTorque(neck.inertia*174f*Mathf.Sin(27*squeeze));
                    if(!swept&&rig.Reach>.26f)Rake();
                    if(squeeze>=2.02f){
                        throat.Damage(93);
                        if(!throat.Broken)throat.BreakBone();
                        Unhook();return;
                    }
                }
            }
            var d=want-lips;
            Vector2 flare=new Vector2(.112f,-wave*.42f);
            tongue.Hang(lips,lips+d*.245f+flare,lips+d*.71f+new Vector2(-.05f,wave*Mathf.Sin(age*5.3f)),want,.61f);
        }
        private void Rake(){
            for(int j=0;j<2;j++){
                var c=claws[j];
                if(!c||!c.enabled)continue;
                foreach(var l in throat.Person.Limbs){
                    if(!Senses.Living(l)||!l.Collider||l.Frozen||l.ImmuneToDamage)continue;
                    var dist=c.Distance(l.Collider);
                    if(!dist.isValid||dist.distance>.047f*size)continue;
                    if(Sunder.Hurt(l,dist.pointB,new Vector2(rig.Facing,-.13f),38f,2.14f)){
                        swept=true;slashes++;return;
                    }
                }
            }
        }
    }
}
