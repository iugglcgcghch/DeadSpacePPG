using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Leaper : HullCrawler
    {
        private static readonly Sprite[] frames=new Sprite[3];
        private static Sprite sting;
        internal static void Register()
        {
            for(int k=0;k<3;k++)frames[k]=ModAPI.LoadSprite("art-crook"+k+".png",3.36f,true);
            sting=ModAPI.LoadSprite("art-sting.png",3.66f,true);
            bicep=ModAPI.LoadSprite("art-brawn.png",3.6f,true);
            radius=ModAPI.LoadSprite("art-radius.png",3.53f,true);
            claws=ModAPI.LoadSprite("art-rake.png",3.95f,true);
            Spawn<Leaper>("Leaper","Clings to surfaces and springs at people. Target an arm to stop its leaps. Shooting the tail also prevents jumping and leaves it with a bite.","art-leaper.png");
        }
        private int jumps,bites,sweeps,contacts;
        private float clock,crouch,airUntil,wait,biteLock,lash,jaw,airStart;
        private bool flying,sprung,hit;
        private Vector2 destination,slashAt;
        private LimbBehaviour goal,lashTarget;
        private int Arms {get{return ((Injuries&1)==0?1:0)+((Injuries&2)==0?1:0);}}
        private bool Tail {get{return (Injuries&4)==0;}}
        public int Injuries,Damage;
        public bool Destroyed;
        private void Awake()
        {
            SetUp(frames[0],.213f,.112f,-.009f);
            if(!enabled)return;
            hull=new Outline(art,
                new int[]{2,24,9,14,39,4,60,6,71,23,62,48,26,46,13,38},
                new int[]{60,19,78,10,90,12,96,22,97,33,89,40,74,42});
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            SetRig();
        }
        private void Start()
        {
            face=Mathf.Sign(transform.lossyScale.x)*(Turned?-1:1);Display();
            if(!Tail)LoseTail(false);
            for(int i=0;i<2;i++)if((Injuries&(1<<i))!=0)LoseArm(i,false);
            if(Destroyed||Arms==0)Kill();
        }
        private void FixedUpdate()
        {
            if(!rb||!phys||!art||phys.isDisintegrated)return;
            float dt=Time.fixedDeltaTime;
            if(rb.collisionDetectionMode!=CollisionDetectionMode2D.Continuous)
                rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            if(!dead&&Overheated())Kill();
            if(!dead&&!Mobile&&!(Grasped&&AwakeBody))return;
            if(!dead&&Grasped){
                LetFall();flying=false;sprung=false;crouch=lash=0;goal=lashTarget=null;
                roam.Stop();wait=Time.time+.24f;clock+=dt*9.1f;
                jaw=.36f+.27f*Mathf.Sin(clock*1.62f);floor=null;
                Display();return;
            }
            if(dead){if(Time.time<deathTime+1.2f)Display();return;}
            landing=Mathf.Max(0,landing-dt*3.84f);
            jaw=Mathf.Max(0,jaw-dt*3.2f);
            if(Time.time>=scan){
                scan=Time.time+.144f;
                goal=eyes.Find(rb.position,8.62f,null,rb);
            }
            if(!Senses.Living(goal))goal=null;else roam.Stop();
            approach=goal?Mathf.Min(1,approach+dt):0;
            clock+=dt*(goal?8.1f:!walking?8.8f:2.32f);
            if(flying){
                if(!sprung&&goal&&Time.time-airStart>.08f)Bite(goal,true);
                if(Time.time>=airUntil||(Time.time-airStart>.22f&&Ground(.33f)&&rb.velocity.y<0))Land();
                else if(flying)Balance(Mathf.Clamp(rb.velocity.y*2.3f,-23,23)*face,387);
            }
            if(!flying){
                bool surface=AttachSurface(Arms>1,goal&&Arms>1,.43f);
                sounds.Idle(phys,surface&&!goal&&!roam.Walking&&landing<.1f,Cue.Rasp,Cue.Pant);
                if(Tail)tip.enabled=!surface||Vector2.Dot(transform.up,normal)>.75f;
                if(!surface){LetFall();crouch=0;Balance(0,380);}
                else if(!goal){
                    float patrol=Stroll(landing<.1f&&lash<=0,.73f,Arms>1?.66f:.38f);
                    if(patrol*face<0){LetFall();AimSurface(rb.position+forward*(patrol*2f*Size));}
                    Haul(patrol,0);crouch=0;
                }
                else{
                    var diff=(Vector2)goal.transform.position-rb.position;
                    float dist=diff.magnitude/Size;
                    float tangent=Vector2.Dot(diff,forward)/Size;
                    float away=Vector2.Dot(diff,normal)/Size;
                    if(tangent*face<-.16f){
                        if(lash>0){lash=0;wait=Time.time+.22f;}
                        crouch=0;
                        LetFall();
                    }
                    if(crouch<=0&&lash<=0)AimSurface(goal.transform.position);
                    bool canLaunch=Tail&&Arms==2&&approach>.675f&&Time.time>wait&&dist<6.35f&&dist>1.61f&&away>-.22f&&
                        (Mathf.Abs(tangent)>1.36f||away>1.79f)&&lash<=0;
                    if(canLaunch){
                        if(crouch<.249f)
                            destination=(Vector2)goal.transform.position+goal.PhysicalBehaviour.rigidbody.velocity*.229f;
                        crouch+=dt;
                        Haul(0,Tissue.Ease(0,.336f,crouch));
                        if(crouch>=.39f&&planted>=1){
                            LetFall();
                            float flight=Mathf.Clamp(Mathf.Abs(destination.x-rb.position.x)/6.9f+.172f,.46f,.98f);
                            jumps++;flying=true;sprung=false;Vox.At(phys,Cue.Leaper);
                            airStart=Time.time;airUntil=Time.time+flight+.24f;
                            Vector2 impulse=Vector2.ClampMagnitude(Ballistic(destination,flight),11.33f)-rb.velocity;
                            rb.AddForce(rb.mass*impulse,ForceMode2D.Impulse);
                            rb.angularVelocity=0;floor=null;crouch=0;
                        }
                    }else{
                        crouch=0;
                        float speed=Mathf.Clamp((Mathf.Abs(tangent)-(Tail?.596f:.348f))*3,0,Arms>1?1.47f:.76f);
                        Haul(speed*face,0);
                        Bite(goal,false);
                        if(Tail&&lash<=0&&Time.time>wait&&dist<1.94f){
                            lashTarget=FindMark(goal);
                            if(lashTarget){
                                slashAt=lashTarget.transform.position;
                                hit=false;lash=.001f;sweeps++;Vox.At(phys,Cue.Tail);
                            }
                        }
                    }
                }
            }
            if(lash>0){
                lash+=dt;
                if(!Tail||!goal||!Senses.Living(lashTarget)||lash>.84f||goal.Person!=lashTarget.Person||
                    Vector2.Dot((Vector2)lashTarget.transform.position-rb.position,forward)*face<-.16f*Size){lash=0;wait=Time.time+.72f;}
                else if(lash<.225f)slashAt=lashTarget.transform.position;
            }
            Display();
        }
        private LimbBehaviour FindMark(LimbBehaviour l)
        {
            var p=l.Person;
            float best=999;
            LimbBehaviour found=null;
            foreach(var a in p.Limbs){
                if(!Senses.Solid(a)||!a.Collider)continue;
                var d=Vector2.Distance(rb.position,a.transform.position)/Size;
                if(a.name=="LowerBody")d-=.48f;
                if(d<best){best=d;found=a;}
            }
            return found;
        }
        private void Land()
        {
            if(!flying)return;
            flying=false;landing=1;approach=0;wait=Time.time+.47f;airUntil=0;crouch=0;
        }
        private void Bite(LimbBehaviour l,bool inAir)
        {
            if(!l||!l.Person||Time.time<biteLock||!Senses.Living(l))return;
            Vector2 mouth=transform.TransformPoint(Side*.354f,0,0);
            float dist=(inAir?.195f:.131f)*Size;
            LimbBehaviour best=null;Vector2 point=mouth;
            foreach(var part in l.Person.Limbs){
                if(!Senses.Solid(part)||!part.Collider)continue;
                Vector2 hitPoint=part.Collider.ClosestPoint(mouth);
                float span=(hitPoint-mouth).magnitude;
                if(span<dist){best=part;point=hitPoint;dist=span;}
            }
            if(!best||!eyes.Path(rb.position,point,null,best.Person,rb))return;
            var dir=(point-rb.position).normalized;
            if(Sunder.Hurt(best,point,dir,inAir?36:17,inAir?2.8f:1.47f))bites++;
            jaw=1;biteLock=Time.time+1.14f;
            if(inAir)sprung=true;
        }
        private void OnCollisionEnter2D(Collision2D c)
        {
            if(!flying||dead||Time.time-airStart<.045f)return;
            var other=c.rigidbody;
            var limb=other?other.GetComponent<LimbBehaviour>():null;
            if(limb){
                if(Senses.Living(limb)&&!sprung)Bite(limb,true);
                if(!sprung)return;
            }
            Land();
        }
        private void Kill()
        {
            if(dead)return;
            if(Tail)DropTrain(true);
            LetFall();Crumple();if(!Destroyed)Vox.At(phys,Cue.Fade);rb.angularVelocity-=face*105;rb.angularDrag=3.6f;Destroyed=true;lash=0;flying=false;goal=null;
            if(tip)tip.enabled=false;
            foreach(var a in arms)if(a)a.enabled=false;
            foreach(var f in fingers)if(f)f.enabled=false;
        }
    }
}
