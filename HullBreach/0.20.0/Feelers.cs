using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class Feelers : MonoBehaviour, IPlasmaSurface
    {
        private const int Sections=7;
        private readonly Segment[] strand=new Segment[3*Sections];
        private Segment bud;
        private readonly CircleCollider2D[] bulbs=new CircleCollider2D[3];
        private readonly Vector2[] ends=new Vector2[3];
        private readonly Senses eyes=new Senses();
        private LimbBehaviour baseLimb;
        private PersonBehaviour own;
        private float size,growth,delay,clock,side,repeatHit;
        private bool legs,pumped,stopped,landed;
        private int tip=-1,next;
        private Vector2 locked;
        private LimbBehaviour selected;
        internal int Severed;
        internal int Hits {get;private set;}
        internal int Swipes {get;private set;}
        internal Vector2 Point(int k){return bulbs[k]?transform.TransformPoint(bulbs[k].offset):transform.position;}
        internal void Init(LimbBehaviour limb,bool bottom,int mask,bool mature)
        {
            baseLimb=limb;own=limb.Person;
            size=Mathf.Clamp(Mathf.Abs(transform.lossyScale.y),.2f,4f);
            side=Mathf.Sign(transform.lossyScale.x);
            legs=bottom;Severed=mask;
            bud=BoneArt.On(limb,Sunder.Bud,4,1);
            for(int i=0;i<3;i++){
                if((mask&(1<<i))!=0)continue;
                for(int j=0;j<Sections;j++){
                    var spr=j==Sections-1?Sunder.Tip:Sunder.Vein;
                    strand[i*Sections+j]=BoneArt.On(limb,spr,5+i,.8f+.095f*i);
                }
            }
            growth=mature?1.4f:0;
            delay=.36f;
        }
        private void EnableTip(int k,Vector2 position)
        {
            var c=gameObject.AddComponent<CircleCollider2D>();bulbs[k]=c;
            c.radius=.078f;c.offset=position;
            foreach(var l in own.Limbs){
                if(l&&l!=baseLimb&&l.Collider&&l.Collider.enabled)Physics2D.IgnoreCollision(c,l.Collider,true);
            }
        }
        private void Cut(Vector2 p)
        {
            if(stopped||Time.time<repeatHit)return;
            float nearest=.14f*size;
            int id=-1;
            for(int i=0;i<3;i++)if(bulbs[i]&&bulbs[i].enabled){
                float distance=(Point(i)-p).magnitude;
                if(distance<nearest){nearest=distance;id=i;}
            }
            if(id<0)return;
            repeatHit=Time.time+.037f;
            Severed|=1<<id;bulbs[id].enabled=false;
            if(Sunder.Physical(baseLimb))FallAway.Cast(strand[id*Sections+Sections-1].sprite,baseLimb.PhysicalBehaviour.rigidbody,.012f,14,false);
            for(int i=0;i<Sections;i++)if(strand[Sections*id+i]!=null)strand[Sections*id+i].Hide();
            if(tip==id){tip=-1;delay=.63f;}
        }
        public void Stabbed(Stabbing s){Cut(s.point);}
        public void Shot(Shot s){Cut(s.point);}
        internal void Stop()
        {
            if(stopped)return;
            stopped=true;
            foreach(var c in bulbs)if(c)c.enabled=false;
            foreach(var s in strand)if(s!=null&&s.sprite)s.sprite.color=new Color(.65f,.49f,.54f,1);
        }
        private void StartLash(LimbBehaviour candidate,Vector2 origin)
        {
            if(!Senses.Living(candidate))return;
            float best=legs?1.76f:1.69f;
            LimbBehaviour mark=null;
            foreach(var part in candidate.Person.Limbs){
                if(!Senses.Solid(part)||!part.Collider)continue;
                float d=((Vector2)part.transform.position-origin).magnitude/size;
                if(part.HasBrain)d-=.18f;
                if(part.name=="MiddleBody")d-=.11f;
                if(d<best&&eyes.Sight(origin,part.transform.position,own,part.Person,null)){
                    best=d;mark=part;
                }
            }
            if(!mark)return;
            for(int choice=0;choice<3;choice++){
                int k=(next+choice)%3;
                if((Severed&(1<<k))!=0)continue;
                tip=k;next=(k+1)%3;
                selected=mark;clock=0;landed=pumped=false;Swipes++;Vox.At(GetComponent<PhysicalBehaviour>(),Cue.Feelers);
                locked=mark.transform.position;return;
            }
        }
        private void Touch(int k,Vector2 from,Vector2 to)
        {
            if(landed||!Senses.Living(selected)||clock<.19f||clock>.54f)return;
            var human=selected.Person;
            LimbBehaviour best=null;
            Vector2 p=to;
            float min=.121f*size;
            var diff=to-from;
            foreach(var l in human.Limbs){
                if(!Senses.Solid(l)||!l.Collider)continue;
                var a=(Vector2)l.transform.position;
                float u=Mathf.Clamp01(Vector2.Dot(a-from,diff)/(diff.sqrMagnitude+.000001f));
                var closest=from+diff*u;
                var mark=l.Collider.ClosestPoint(closest);
                float range=(closest-mark).magnitude;
                if(range<min){min=range;p=mark;best=l;}
            }
            if(!best||!eyes.Path(transform.position,p,own,human,null))return;
            landed=true;
            if(Edge.Strike(best,p,p-(Vector2)transform.position,diff,diff.magnitude/(size*Time.fixedDeltaTime),.748f))Hits++;
        }
        private Vector2 Local(Vector2 p){return transform.InverseTransformPoint(p);}
        internal void Advance(LimbBehaviour candidate)
        {
            if(stopped||!baseLimb||!own||bud==null)return;
            float dt=Time.fixedDeltaTime;
            growth+=dt;delay-=dt;
            Vector2 root=transform.TransformPoint(0,legs?.102f:-.113f,0);
            side=Mathf.Sign(transform.lossyScale.x);
            if(candidate&&(candidate.transform.position.x-root.x)*side<-.066f*size)candidate=null;
            var b=Local(root);
            bud.Spot(b,Tissue.Ease(.01f,.39f,growth)*1.19f);
            if(growth>=1.16f&&delay<=0&&tip<0)StartLash(candidate,root);
            if(tip>=0){
                clock+=dt;
                if(!candidate||!Senses.Living(selected)||candidate.Person!=selected.Person||clock>.92f||
                    (selected.transform.position.x-root.x)*side<-.13f*size){tip=-1;delay=.324f;}
                else if(clock<.217f){
                    locked=(Vector2)selected.transform.position+selected.PhysicalBehaviour.rigidbody.velocity*.101f;
                    pumped=true;
                }
            }
            for(int i=0;i<3;i++){
                if((Severed&(1<<i))!=0)continue;
                float e=Tissue.Ease(.12f+i*.114f,.78f+i*.166f,growth);
                if(e<=0)continue;
                float wave=Mathf.Sin(4.08f*growth+2.1f*i);
                float wind=Mathf.Sin(3.16f*growth+2.31f*i);
                float outwards=i-1;
                float offset=.21f*wave+outwards*.46f;
                float top=i==1?1.05f:i==0?.68f:.76f;
                Vector2 a=root+new Vector2(.06f*outwards*side,0)*size;
                Vector2 p1=a+new Vector2(side*(outwards*.37f-.067f),.38f)*size;
                Vector2 p2=a+new Vector2(side*(offset+.14f),top+.42f+.079f*wind)*size;
                Vector2 end=a+new Vector2(side*(offset+.39f+.13f*wind),top+.12f*wave)*size;
                if(!legs){
                    p1.x-=side*.27f*size;
                    p2.x-=side*.07f*size;
                }
                if(tip==i&&pumped){
                    float strike=Tissue.Ease(.195f,.346f,clock)*(1-Tissue.Ease(.53f,.91f,clock));
                    float coil=Tissue.Ease(0,.164f,clock)*(1-Tissue.Ease(.196f,.343f,clock));
                    p2.x-=coil*side*.35f*size;
                    end.x-=coil*side*.35f*size;
                    Vector2 gap=Vector2.ClampMagnitude(locked-a,1.79f*size);
                    Vector2 strikeEnd=a+gap+gap.normalized*.048f*size;
                    p1=Vector2.Lerp(p1,a+gap*.33f+Vector2.up*.22f*size,strike);
                    p2=Vector2.Lerp(p2,a+gap*.77f+Vector2.up*.11f*size,strike);
                    end=Vector2.Lerp(end,strikeEnd,strike);
                }
                Vector2 prev=a;
                for(int j=0;j<Sections;j++){
                    float u=j==Sections-1?1:(j+1)*.137f;
                    Vector2 pt=Tissue.Curve(a,p1,p2,end,u*e);
                    var strandPart=strand[i*Sections+j];
                    if(strandPart!=null)strandPart.Set(Local(prev),Local(pt),Mathf.Min(1,e*3)*(j==Sections-1?1.02f:1.33f-u*.63f));
                    if(j==Sections-1){
                        Vector2 loc=Local(Vector2.Lerp(prev,pt,.27f));
                        if(!bulbs[i]&&e>.66f)EnableTip(i,loc);
                        if(bulbs[i])bulbs[i].offset=loc;
                        if(tip==i)Touch(i,ends[i],pt);
                        ends[i]=pt;
                    }
                    prev=pt;
                }
            }
        }
    }
}
