using UnityEngine;
namespace ShadowHitchhiker
{
    public abstract class Revenant : MonoBehaviour
    {
        internal readonly Lifecycle hold=new Lifecycle();
        internal readonly Senses eyes=new Senses();
        internal readonly Puppet rig=new Puppet();
        internal PersonBehaviour host;
        internal LimbBehaviour head,rib,mid,pelvis,target,left,right,hand,other;
        internal float size,scan,age;
        internal bool started,finished;
        public bool Defeated;
        private int initial;
        internal LimbBehaviour Part(string name){return Senses.Part(host,name);}
        internal Vector2 Pos(LimbBehaviour l){return l.transform.position;}
        internal bool Mouth { get {return Sunder.Parent(head,rib);} }
        internal bool Arm(bool front){
            return Sunder.Parent(front?left:right,rib)&&Sunder.Parent(front?hand:other,front?left:right);
        }
        internal int Core(){return Sunder.Wounds(rib)+Sunder.Wounds(mid)+Sunder.Wounds(pelvis);}
        internal int Damage {get{return Core()-initial;}}
        internal bool Link {get{return Sunder.Parent(rib,mid)&&(Sunder.Parent(pelvis,mid)||Sunder.Parent(mid,pelvis));}}
        internal Beam Wrap(LimbBehaviour owner,Sprite image,float x,float y,float scale,int layer,float tint)
        {
            var piece=BoneArt.On(owner,image,layer,tint);
            var wrap=new Beam{part=piece};
            wrap.Place(x,y,scale);
            return wrap;
        }
        internal bool Init(bool blade,bool tool)
        {
            host=GetComponent<PersonBehaviour>();
            if(!host||!hold.TryLatch(host.GetInstanceID(),Time.time))return false;
            head=Part("Head");rib=Part("UpperBody");mid=Part("MiddleBody");pelvis=Part("LowerBody");
            left=Part("UpperArmFront");right=Part("UpperArm");hand=Part("LowerArmFront");other=Part("LowerArm");
            if(!rib||!mid||!pelvis){End();return false;}
            size=Mathf.Clamp(Mathf.Abs(rib.transform.lossyScale.y),.4f,3f);
            Sunder.Kill(host);
            rig.Bind(rib,null);rig.Decay(Puppet.ChangeTime);
            if(blade)rig.Scythes(true);else rig.Upright(tool);
            initial=Core();started=true;return true;
        }
        internal bool Ready()
        {
            if(!started||finished)return false;
            if(Defeated||!host||!Sunder.Physical(rib)||host.IsAlive()||rib.PhysicalBehaviour.BurnProgress>.76f){
                End();return false;
            }
            var body=rib.PhysicalBehaviour.rigidbody;
            if(rib.Frozen||body.constraints==RigidbodyConstraints2D.FreezeAll||body.bodyType!=RigidbodyType2D.Dynamic)return false;
            age+=Time.fixedDeltaTime;
            return true;
        }
        internal float profile=1;
        private SpriteRenderer gaze;
        internal void Face(Vector2 point){
            if(!Mouth)return;
            profile=1;
            if(!gaze)gaze=head.GetComponent<SpriteRenderer>();
            if(gaze)gaze.flipX=profile<0;
        }
        internal void See(float distance)
        {
            if(age>=scan){
                scan=age+.152f;
                target=eyes.Find(Pos(rib),distance*size,host,null);
            }
            if(!Senses.Living(target))target=null;
        }
        private readonly HingeJoint2D[] flex=new HingeJoint2D[2];
        internal void Bend(){
            rig.Folded=true;
            for(int j=0;j<2;j++){
                var wrist=j==0?hand:other;
                if(!wrist||!wrist.Joint||!wrist.Joint.useLimits)continue;
                flex[j]=wrist.Joint;flex[j].useLimits=false;
            }
        }
        internal virtual void End(){
            if(finished)return;
            foreach(var h in flex)if(h)h.useLimits=true;
            finished=Defeated=true;
            target=null;
            hold.Release(Time.time);
        }
        protected virtual void OnDestroy(){End();}
    }
    internal sealed class Beam
    {
        internal Segment part;
        internal void Place(float x,float y,float scale)
        {
            if(part!=null&&part.sprite)part.Spot(new Vector2(x,y),scale);
        }
        internal void Hide(){if(part!=null&&part.sprite)part.Hide();}
    }
    internal sealed partial class Puppet
    {
        internal float StandOff,DriveLimit,Windup,Reach,Burst;
        internal bool Dangling,Folded,CanDrag,Pacifist,Prone;
    }
}
