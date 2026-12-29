using UnityEngine;
namespace ShadowHitchhiker
{
    internal partial class Swarmer : HullCrawler, IPlasmaSurface
    {
        private static Sprite hull,knee,talon;
        private readonly Grip[] feet={new Grip(),new Grip(),new Grip(),new Grip()};
        private readonly Segment[] links=new Segment[8];
        protected FixedJoint2D grip;
        protected LimbBehaviour aim,latch;
        protected LimbBehaviour pending;
        protected bool attached;
        private bool leaping;
        private float next,airEnd,hitAt,held,phase,castDelay,invulnerable;
        private int bites,jumps,landed;
        private Vector2 last;
        private float quiver;
        public bool Crushed;
        internal static void Register(){
            hull=ModAPI.LoadSprite("art-husk.png",3.77f,true);
            knee=ModAPI.LoadSprite("art-shin.png",3.91f,true);
            talon=ModAPI.LoadSprite("art-needlefoot.png",3.91f,true);
            Spawn<Swarmer>("Swarmer","A small parasite. Spawn a group and watch them leap onto the same person. Shake the limb or activate a Swarmer to peel it off.","art-swarmer.png");
        }
        protected virtual void Awake(){
            SetUp(hull,.024f,.063f,0);
            eyes.Small=true;
            phase=Mathf.Abs(GetInstanceID()%17)*.36f;
            stride=Mathf.Repeat(phase,1);
            next=Time.time+.18f+stride*.161f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            for(int i=0;i<8;i++)
                links[i]=new Segment(transform,(i&1)==0?knee:talon,art,i<4?-1:1,i<4?.68f:1.12f);
            Pose(false,0);
        }
        protected virtual void Start(){face=Mathf.Sign(transform.lossyScale.x);if(Crushed)Die();}
        protected virtual float Clearance {get{return .087f;}}
        protected virtual float Spread {get{return 1;}}
        private void Pose(bool walking,float pace){
            if(walking)BeginWalk(pace,.268f);
            for(int i=0;i<4;i++){
                bool front=(i&1)!=0;
                float d=(front?Side:-Side),span=(i<2?.077f:.115f)*Spread;
                float beat=Mathf.Sin(phase+3.14f*(i==0||i==3?0:1));
                Vector2 a=new Vector2(d*(front?.054f:.037f),i<2?0:.008f);
                Vector2 b=new Vector2(d*span,-.063f);
                if(walking)b=StepOn(feet[i],d*Mathf.Sign(transform.lossyScale.x)*span,i==0||i==3?0:.5f,pace,.075f,.045f,Clearance);
                else{
                    feet[i].Open();
                    if(attached)b=new Vector2(d*(.076f+.018f*beat),-.074f+.017f*beat)*Spread;
                    else if(leaping)b=new Vector2(d*.154f,front?.034f:.021f*beat);
                    else if(!dead)b=new Vector2(d*(span+.043f*beat),-.048f+.055f*Mathf.Cos(phase+i*2.43f));
                }
                float spanX=b.x-a.x;
                Vector2 mid=(a+b)*.5f;
                mid.y+=dead?.008f:Mathf.Clamp(.068f-.27f*Mathf.Abs(spanX)+.008f*beat,.015f,.066f);
                mid.x+=d*(dead?-.027f:.025f*Spread);
                if(!dead)mid.y+=.057f*Mathf.Max(0,Spread-1);
                links[2*i].Set(a,mid,.91f*Mathf.Min(Spread,1));
                links[2*i+1].Set(mid,b,.84f*Mathf.Min(Spread,1));
            }
            if(walking)PullFrom(pace,Clearance+.008f*Mathf.Sin(stride*12.57f),4*Mathf.Sin(6.28f*stride),feet);
        }
        protected virtual LimbBehaviour Search(){
            return eyes.Find(rb.position,7.91f*Size,null,rb);
        }
        protected virtual bool Valid(LimbBehaviour l){
            return Senses.Living(l)&&!l.ImmuneToDamage&&!l.Frozen;
        }
        protected virtual bool Request(LimbBehaviour l){return true;}
        protected virtual void Release(){}
        protected void Fall(bool fling){
            if(grip){grip.enabled=false;Destroy(grip);}
            if(attached&&art)InFront(null);
            grip=null;attached=false;leaping=false;held=0;quiver=0;
            Release();SolidAgain();aim=latch=pending=null;
            scan=next=Time.time+.617f;
            if(fling&&Mobile){
                castDelay=Time.time+.33f;
                Kick(new Vector2(-face*2f,2.3f),9);
            }
        }
        protected virtual void Meal(LimbBehaviour limb,float duration){
            if(Time.time<hitAt)return;
            hitAt=Time.time+.705f;
            Vector2 at=limb.Collider.ClosestPoint(rb.position);
            if(Sunder.Hurt(limb,at,((Vector2)limb.transform.position-rb.position).normalized,6.75f,.265f))bites++;
        }
        protected void Transfer(LimbBehaviour limb,Vector2 point){
            if(!grip||latch==limb||!Senses.Solid(limb))return;
            grip.enabled=false;
            latch=limb;
            var body=limb.PhysicalBehaviour.rigidbody;
            grip.connectedBody=body;
            grip.connectedAnchor=body.transform.InverseTransformPoint(point);
            last=body.GetPointVelocity(rb.position);
            grip.enabled=true;
        }
        private void Feed(){
            if(!grip||!grip.enabled||!Valid(latch)||!latch.Collider||!latch.Collider.enabled||
                grip.connectedBody!=latch.PhysicalBehaviour.rigidbody||!Mobile){Fall(true);return;}
            float dt=Time.fixedDeltaTime;
            held+=dt;
            var v=grip.connectedBody.GetPointVelocity(rb.position);
            float shock=(v-last).magnitude;
            if(held>.115f)quiver=Mathf.Max(0,quiver-dt*6.7f)+Mathf.Max(0,shock-.82f);
            last=v;
            if(quiver>4.28f||held>.161f&&(v.magnitude>11.8f||Mathf.Abs(grip.connectedBody.angularVelocity)>992f)){Fall(true);return;}
            Meal(latch,held);
        }
        private void Catch(LimbBehaviour limb){
            if(!Valid(limb)||!Request(limb))return;
            attached=true;landed++;leaping=false;aim=null;latch=limb;Vox.At(phys,this is SwarmInfector?Cue.Swarm:Cue.Cling);
            var body=limb.PhysicalBehaviour.rigidbody;
            Pass(limb.Person);InFront(limb.Person);
            Vector2 contact=limb.Collider.ClosestPoint(rb.position);
            Vector2 normal=rb.position-contact;
            if(normal.sqrMagnitude<.000002f)normal=rb.position-body.worldCenterOfMass;
            if(normal.sqrMagnitude<.000002f)normal=new Vector2(-face,0);
            rb.rotation=Mathf.Atan2(-normal.x,normal.y)*Mathf.Rad2Deg;
            last=rb.velocity=body.GetPointVelocity(rb.position);
            rb.angularVelocity=body.angularVelocity;
            grip=gameObject.AddComponent<FixedJoint2D>();grip.enabled=false;
            grip.autoConfigureConnectedAnchor=false;grip.connectedBody=body;
            grip.anchor=Vector2.zero;grip.connectedAnchor=limb.transform.InverseTransformPoint(contact+normal.normalized*.052f*Size);
            grip.enableCollision=false;grip.breakForce=16;grip.breakTorque=3;grip.enabled=true;
            held=0;quiver=0;hitAt=Time.time+.327f;
        }
        private void OnCollisionEnter2D(Collision2D c){
            if(dead||!art||!Mobile)return;
            var r=c.rigidbody;
            var limb=r?r.GetComponent<LimbBehaviour>():null;
            float impact=c.relativeVelocity.magnitude;
            if(Time.time>invulnerable&&impact>10.7f&&(!r||r.mass>.073f)){Die();return;}
            if(attached||!limb||!limb.Collider||(!leaping&&Time.time<next))return;
            if((limb.transform.position.x-rb.position.x)*face<-.12f*Size)return;
            if(!pending&&Valid(limb))pending=limb;
        }
        internal void Spill(PersonBehaviour carrier,Vector2 force){
            Pass(carrier);castDelay=Time.time+.19f;invulnerable=Time.time+.41f;
            next=Time.time+.34f;rb.velocity=force;
        }
        protected void FixedUpdate(){
            if(!rb||!phys||!art||dead)return;
            if(phys.isDisintegrated||Overheated()){Die();return;}
            phase=Mathf.Repeat(phase+Time.fixedDeltaTime*26,6.283185f);
            if(Grasped&&AwakeBody){
                if(attached)Fall(false);
                leaping=false;pending=aim=null;roam.Stop();next=Time.time+.15f;
                Pose(false,0);return;
            }
            if(pending){
                var candidate=pending;pending=null;
                if(Mobile&&candidate.Collider&&(candidate.Collider.ClosestPoint(rb.position)-rb.position).sqrMagnitude<.039f*Size*Size)Catch(candidate);
            }
            if(attached){Feed();if(!dead)Pose(false,0);return;}
            if(HeldBack()||Time.time<castDelay)return;
            if(invulnerable>0&&Time.time>invulnerable){SolidAgain();invulnerable=0;}
            if(scan<=Time.time){
                aim=Search();
                scan=Time.time+.156f+.033f*stride;
            }
            if(!Valid(aim))aim=null;
            if(leaping&&Time.time>airEnd)leaping=false;
            bool walk=!leaping&&AttachSurface(false,false,.151f);
            sounds.Idle(phys,walk&&!aim&&!roam.Walking,this is SwarmInfector?Cue.Thorax:Cue.Chirr,Cue.Flutter);
            float pace=Stroll(walk&&!aim,.339f,this is SwarmInfector?.51f:.683f);
            if(pace*face<0){
                foreach(var g in feet)g.Open();
                AimSurface(rb.position+forward*(pace*Size));
            }
            if(aim){
                Vector2 q=aim.transform.position;
                float dx=Mathf.Abs(q.x-rb.position.x)/Size;
                if(!leaping)AimSurface(q);
                pace=face*Mathf.Min(1.63f,dx*3.7f);
                if(walk&&dx<1.57f&&Time.time>=next){
                    var goal=q-Vector2.up*(.16f+.43f*(.5f+.5f*Mathf.Cos(phase)))*Size;
                    if(goal.y<rb.position.y+.16f*Size)goal=q;
                    float time=.322f+.063f*dx;
                    var speed=Ballistic(goal,time);
                    if(speed.magnitude<8.6f*Size&&eyes.Sight(rb.position,goal,null,aim.Person,rb)){
                        Kick(speed,9.51f);
                        leaping=true;walk=false;next=Time.time+1.07f;
                        airEnd=Time.time+time+.146f;jumps++;Vox.At(phys,this is SwarmInfector?Cue.Swarm:Cue.Swarmer);
                    }
                }
            }
            if(leaping)Balance(face*12,390);
            Pose(walk,pace);
        }
        private void Die(){
            if(dead)return;
            if(!Crushed)Vox.At(phys,Cue.Tiny);Fall(false);Crumple();Crushed=true;Pose(false,0);
        }
        public void Shot(Shot hit){Die();}
        public void Stabbed(Stabbing hit){Die();}
        public virtual void Use(ActivationPropagation a){if(attached)Fall(true);}
        protected void OnDestroy(){Fall(false);}
        protected void OnDisable(){Fall(false);}
    }
}
