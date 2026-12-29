using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        private const int Pelvis=0, Spine=1, Rib=2, Skull=3, FrontLeg=4, BackLeg=7, FrontArm=10, BackArm=12;
        private static readonly string[] Names = {
            "LowerBody","MiddleBody","UpperBody","Head",
            "UpperLegFront","LowerLegFront","FootFront","UpperLeg","LowerLeg","Foot",
            "UpperArmFront","LowerArmFront","UpperArm","LowerArm"
        };
        private readonly LimbBehaviour[] parts = new LimbBehaviour[14];
        private readonly Rigidbody2D[] rb = new Rigidbody2D[14];
        private readonly RaycastHit2D[] hits = new RaycastHit2D[32];
        private Rigidbody2D rider;
        private PersonBehaviour person;
        private Footfalls breaths;
        private float size, facing, rise, floor, gait, drive, stride, clock, unsupported, age;
        private float lastX;
        private float referenceX, travel, forceMix;
        internal bool Standing { get; private set; }
        internal void Bind(LimbBehaviour limb,Rigidbody2D parasite)
        {
            Clear();
            person=limb.Person;
            walk=new Roam();breaths=new Footfalls();breaths.Voice(person);
            rider=parasite;
            foreach (var l in person.Limbs)
            {
                if (!l || !l.PhysicalBehaviour) continue;
                for(int j=0;j<Names.Length;j++) if(l.name==Names[j]){
                    parts[j]=l; rb[j]=l.PhysicalBehaviour.rigidbody; break;
                }
            }
            facing=Mathf.Sign(limb.transform.lossyScale.x);
            size=Mathf.Clamp(Mathf.Abs(limb.transform.lossyScale.y),.4f,3f);
            
            Grow();
        }
        internal void Clear()
        {
            for(int i=0;i<parts.Length;i++){parts[i]=null; rb[i]=null;}
            growth=null;form=Build.Common;ResetHunt();ResetLook();Arm(null,null);ResetStance();
            RemoveShell();
            rider=null;person=null;Standing=false;isolatedPelvis=tool=false;
            age=rise=drive=gait=stride=clock=unsupported=travel=forceMix=0;
            handCheck=-1;dragged=false;
            StandOff=DriveLimit=Windup=Reach=0;Overdrive=false;Folded=CanDrag=Dangling=Pacifist=Prone=false;
        }
        private bool Valid(int i)
        {
            var l=parts[i];
            return l && l.isActiveAndEnabled && l.PhysicalBehaviour && !l.PhysicalBehaviour.isDisintegrated &&
                rb[i] && rb[i].simulated && rb[i].bodyType==RigidbodyType2D.Dynamic &&
                rb[i].constraints!=RigidbodyConstraints2D.FreezeAll && (!l.IsDismembered||(isolatedPelvis&&i==Pelvis));
        }
        private bool Link(int child,int parent)
        {
            if(!Valid(child) || !Valid(parent)) return false;
            var j=parts[child].Joint;
            if (j && j.enabled && j.connectedBody==rb[parent])return true;
            j=parts[parent].Joint;
            return j && j.enabled && j.connectedBody==rb[child];
        }
        internal bool PairedFeet{get{return Leg(FrontLeg)&&Leg(BackLeg);}}
        private bool Leg(int first){return Link(first,Pelvis) && Link(first+1,first) && Link(first+2,first+1);}
        private struct Plant
        {
            internal bool held,down;
            internal float x,y,since,inverted,unroll;
            internal Rigidbody2D surface;
            internal Vector2 local;
            internal void Set(Vector2 contact,Rigidbody2D platform){
                held=true;x=contact.x;y=contact.y;
                surface=platform;
                if(platform)local=platform.GetRelativePoint(contact);
            }
            internal float Follow(){
                if(!held||!surface)return 0;
                Vector2 at=surface.GetPoint(local);
                x=at.x;y=at.y;
                return surface.GetPointVelocity(at).x;
            }
        }
        private Plant nearStep,farStep,nearHand,farHand;
        private readonly ContactPoint2D[] contacts=new ContactPoint2D[16];
        private readonly Collider2D[] soles=new Collider2D[14];
        private int previousLoss;
        private float stumble,offGround,settling,dragPhase,dragMix,gripTime,frontLoad,backLoad;
        private bool crawling,limp,landing;
        private void ReleaseContacts()
        {
            nearStep=farStep=nearHand=farHand=new Plant();
            gripTime=dragMix=0;
        }
        private void ResetStance()
        {
            ReleaseContacts();
            previousLoss=-1;
            foldedTime=stumble=offGround=settling=dragPhase=frontLoad=backLoad=0;
            crawling=limp=landing=false;
            for(int j=0;j<soles.Length;j++)soles[j]=null;
        }
        private bool GroundSurface(Rigidbody2D b)
        {
            if(!b)return true;
            if(b==rider||b==carried||b==cutter||b.GetComponent<LimbBehaviour>()||b.GetComponent<Hitchhiker>())return false;
            if(b.bodyType!=RigidbodyType2D.Dynamic||b.constraints==RigidbodyConstraints2D.FreezeAll)return true;
            return b.mass>=.2f&&!HeldGear.InHand(b);
        }
        private bool Ground(Vector2 origin,float depth,out float y)
        {
            y=0;
            int n=Physics2D.RaycastNonAlloc(origin,Vector2.down,hits,depth);
            bool found=false;
            for(int k=0;k<n;k++){
                var h=hits[k];
                if(!h.collider||h.collider.isTrigger||h.distance<=.0001f||h.distance>depth||h.normal.y<.48f||!GroundSurface(h.rigidbody))continue;
                depth=h.distance;y=h.point.y;found=true;
            }
            return found;
        }
        private bool Touch(int part,out Vector2 on,out Rigidbody2D platform)
        {
            on=Vector2.zero;platform=null;
            var b=rb[part];
            if(!b||!b.simulated)return false;
            int n=b.GetContacts(contacts);
            for(int k=0;k<n;k++){
                var t=contacts[k];
                if(!t.enabled||t.normal.y<.42f)continue;
                var other=t.rigidbody==b?t.otherRigidbody:t.rigidbody;
                if(!GroundSurface(other))continue;
                on=t.point;platform=other;
                return true;
            }
            return false;
        }
        private bool Below(int index,out float y)
        {
            var c=soles[index];
            if(!c) c=soles[index]=parts[index].GetComponent<Collider2D>();
            if(!c||!c.enabled){y=0;return false;}
            var q=c.bounds;
            var at=new Vector2(q.center.x,q.min.y+.079f*size);
            return Ground(at,.119f*size,out y)&&q.min.y-y<.039f*size;
        }
        private bool Bearing(int index)
        {
            Vector2 p;Rigidbody2D b;float y;
            return Touch(index,out p,out b)||(Mathf.Abs(rb[index].velocity.y)<1.14f*size&&Below(index,out y));
        }
        private bool Calf(int leg)
        {
            return Link(leg,Pelvis)&&Link(leg+1,leg);
        }
        private bool Stance(bool half)
        {
            bool a=Calf(FrontLeg),b=Calf(BackLeg);
            bool l=a&&Link(FrontLeg+2,FrontLeg+1),r=b&&Link(BackLeg+2,BackLeg+1);
            int loss=(l?0:1)|(r?0:2)|(a?0:4)|(b?0:8);
            bool crawl=!half&&(Prone||!a||!b||(!l&&!r));
            if(previousLoss!=loss||crawl!=crawling){
                if(previousLoss>=0){
                    if(activeArm!=0)Recover(.44f);
                    stumble=.39f;
                    drive*=.27f;
                    stride*=.38f;
                    if(crawl!=crawling){foldedTime=0;drive=stride=rise=0;dragPhase=0;}
                }
                previousLoss=loss;
                crawling=crawl;
                limp=a&&b&&(!l||!r);
                ReleaseContacts();
                lastX=referenceX=rb[Pelvis].position.x;
            }
            stumble=Mathf.Max(0,stumble-Time.fixedDeltaTime);
            return a&&b;
        }
        private void Fall()
        {
            if(activeArm!=0)Recover(.36f);
            ReleaseContacts();
            drive=travel=stride=rise=forceMix=0;
            aiming=guard=0;burst=0;
            Standing=false;
            landing=true;
            Struggle();
        }


        private bool Balance(float dt)
        {
            var pelvis=rb[Pelvis];
            bool fullFront=Leg(FrontLeg),fullBack=Leg(BackLeg);
            int fa=FrontLeg+(fullFront?2:1),ba=BackLeg+(fullBack?2:1);
            bool f=Bearing(fa),b=Bearing(ba);
            float surface,frontY,backY;
            bool floorHere=Support(out surface);
            if(f&&Below(fa,out frontY) && (!floorHere||Mathf.Abs(frontY-surface)<.32f*size)){floorHere=true;surface=frontY;}
            if(b&&Below(ba,out backY)&&(!floorHere||backY>surface&&backY-surface<.25f*size)){floorHere=true;surface=backY;}
            if(!f&&!b){
                bool canRise=rise<.85f||pelvis.position.y-surface<.74f*size;
                bool seated=canRise&&floorHere&&(Bearing(Pelvis)||Bearing(Spine)||Bearing(Rib)
                    ||Bearing(FrontLeg)||Bearing(BackLeg)||Bearing(FrontLeg+1)||Bearing(BackLeg+1));
                offGround=seated?0:offGround+dt;
            }else offGround=0;
            if(!floorHere||offGround>.089f||Mathf.Abs(pelvis.velocity.y)>3.6f*size&&!(f||b)){
                unsupported+=dt;Fall();return false;
            }
            if(landing){
                if(!f&&!b&&offGround>0)return false;
                landing=false;settling=.145f;
                lastX=referenceX=pelvis.position.x;
                rise=pelvis.position.y>surface+.82f*size&&rb[Rib].position.y>pelvis.position.y+.27f*size?.61f:0;
                floor=surface;
            }
            settling=Mathf.Max(0,settling-dt);
            unsupported=offGround;
            floor=rise<.2f?surface:Mathf.MoveTowards(floor,surface,dt*2.95f*size);
            frontLoad=Mathf.MoveTowards(frontLoad,f?1:0,dt*20);
            backLoad=Mathf.MoveTowards(backLoad,b?1:0,dt*20);
            return true;
        }


        private bool Support(out float surface,float sideStep=0)
        {
            return Ground(rb[Pelvis].position+new Vector2(sideStep,.08f)*size,1.39f*size,out surface);
        }
        private static Vector2 Up(float a)
        {
            float r=a*Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(r),Mathf.Cos(r));
        }
        private void Drive(int i,Vector2 aim,float angle,float speed,float yspeed,float strength)
        {
            var r=rb[i];
            if (!r || r.velocity.sqrMagnitude>(Overdrive?460f:110f)) return;
            float w=forceMix*strength;
            Vector2 err=aim-r.position;
            Vector2 follow=new Vector2(speed,yspeed);
            Vector2 accel=err*202f+(follow-r.velocity)*22f;
            accel-=Physics2D.gravity*r.gravityScale;
            r.AddForce(r.mass*Vector2.ClampMagnitude(accel*w,50f*size));
            bool chop=Armoured&&activeArm!=0&&(i==activeArm||i==activeArm+1)&&strikeAge>.232f&&strikeAge<.632f;
            float spin=Mathf.DeltaAngle(r.rotation,angle)*(chop?925f:485f)-r.angularVelocity*(chop?38f:32f);
            float cap=chop?29100f:14600f;
            if(Overdrive&&i>=FrontLeg&&i<FrontArm&&stride>.2f){
                spin=Mathf.DeltaAngle(r.rotation,angle)*1590f-r.angularVelocity*44f;
                cap=75600f;
            }
            if(Overdrive&&(i==Skull||i==Rib||i>=FrontArm&&activeArm==0)){
                float leverage=Mathf.Clamp((1.055f-size)*6f,0,1);
                float rate=i==Skull?2320f+1750*leverage:i==Rib?945f+255f*leverage:1330f;
                spin=Mathf.DeltaAngle(r.rotation,angle)*rate-r.angularVelocity*(i==Skull?55f:40f);
                cap=i==Skull?105000f+55000*leverage:62300f;
            }
            r.AddTorque(r.inertia*Mathf.Clamp(spin*w,-cap,cap)*Mathf.Deg2Rad);
        }

        internal bool Move(LimbBehaviour target)
        {
            Standing=false;
            if(!Orient(target))target=null;
            if(!person||!Link(Pelvis,Spine)||!Link(Rib,Spine)){
                Fall();return false;
            }
            if(InHand()){Fall();return true;}
            Stance(false);
            if(form==Build.Runner)Spasms(Time.fixedDeltaTime);
            if(rb[Pelvis].velocity.y>2.85f*size&&rb[Rib].velocity.y>2.85f*size){
                Fall();return true;
            }
            if(crawling)return Pull(target);
            float dt=Time.fixedDeltaTime;
            if (hatch<2.1f)
            {
                Formation();
                return true;
            }
            if(!Balance(dt))return true;
            age+=dt;
            Vector2 hips=rb[Pelvis].position;
            if (rise<=0)referenceX=lastX=hips.x;
            rise=Mathf.Clamp01(rise+dt/(Overdrive?.61f:1.46f));
            forceMix=Mathf.SmoothStep(.1f,1f,Mathf.Clamp01(rise*2.35f));
            if(offGround>0)forceMix*=Mathf.Clamp01(1f-offGround*11.2f);
            if(settling>0)forceMix*=Mathf.Lerp(1,.45f,settling/.145f);
            float blend=Mathf.SmoothStep(0,1,rise);
            float dx=target ? (target.transform.position.x-hips.x)/size : 0;
            float sign=facing;
            Standing=rise>=.88f&&offGround<=.06f&&rb[Rib].position.y>floor+(limp?.96f:1.16f)*size;
            bool ranged=UseGun(Standing&&stumble<.18f?target:null,dx,dt);
            if(tool){
                float ready=target?Mathf.InverseLerp(2.7f,1.93f,Mathf.Abs(dx)):0;
                if(activeArm!=0&&strikeAge>.54f)ready=0;
                guard=Mathf.MoveTowards(guard,ready,dt*2.73f);
            }
            Fight(ranged||Pacifist||!Standing||stumble>.18f?null:target,dx,dt);
            float stopAt=StandOff>0?StandOff:ranged?3.35f:Armoured?1.14f:tool?1.162f:.76f;
            bool runner=Overdrive&&!limp&&Standing&&!crawling;
            float intended=Standing || (rise>=.94f && crouch>.3f) ? Mathf.Clamp((Mathf.Abs(dx)-stopAt)*2.25f,0,DriveLimit>0?DriveLimit:Armoured?2.16f:tool?1.26f:.92f)*sign : 0;
            if(ranged&&Standing&&Mathf.Abs(dx)<2.69f&&ClearStepBack(sign)){
                intended=-Mathf.Min(.91f,1.96f*(2.69f-Mathf.Abs(dx)))*sign;
            }
            float stroll=Wander(Pelvis,!target&&Standing&&unsupported<.04f,runner?1.15f:.64f,runner?3.71f:Armoured?.68f:tool?.56f:Dangling?.41f:.55f);
            if(!target){intended=stroll;sign=facing;}
            else if(runner&&dx*facing>0){
                float run=DriveLimit*(1+.043f*Mathf.Sin(clock*13.4f)+.025f*Mathf.Sin(clock*22.1f));
                intended=sign*Mathf.Clamp((Mathf.Abs(dx)-stopAt)*6.28f,0,run);
            }
            if(limp){
                float weight=Leg(FrontLeg)?frontLoad:backLoad;
                float rate=Armoured?1.27f:tool?.815f:.88f;
                intended=Mathf.Clamp(intended*.70f,-rate,rate)*(.55f+.45f*weight);
                if(stumble>.13f)intended*=.22f;
            }
            if(offGround>0)intended=Overdrive&&offGround<.084f?drive:0;
            bool chilled=Stutter.Active(person);
            if (activeArm!=0){
                sign=strikeSide;
                intended=thrust*(Armoured?1.03f:.46f)*sign;
            }
            if(form==Build.Ripper&&activeArm==0&&!limp&&target&&Standing){
                float rush=Ramp(.17f,.41f,Mathf.Repeat(clock,1.71f))*(1-Ramp(.68f,1.08f,Mathf.Repeat(clock,1.71f)));
                intended*=.78f+rush*.49f;
            }
            if(chilled)intended*=.19f;
            bool rushing=runner||Mathf.Abs(drive)>2.21f;
            drive=Mathf.MoveTowards(drive,intended,dt*(chilled?27f:runner?(Mathf.Abs(intended)<Mathf.Abs(drive)?45f:33f):rushing?39.4f:Armoured?5.3f:2.7f));
            stride=Mathf.MoveTowards(stride,Mathf.Clamp01(Mathf.Abs(drive)*1.8f),dt*4f);
            clock+=dt*(.83f+stride*.31f);
            float pace=Mathf.Clamp((hips.x-lastX)/(size*dt),-2.05f,2.05f);
            lastX=hips.x;
            float beat=Mathf.Lerp(Mathf.Abs(drive),Mathf.Abs(pace),.64f);
            if(form==Build.Runner)beat=Mathf.Lerp(beat,Mathf.Min(Mathf.Abs(drive),4.1f),.68f);
            if(stride>.035f)gait=Mathf.Repeat(gait+dt*Mathf.Min(beat,runner?3.59f:3.76f)/(limp?.79f:1.017f),1f);
            if(Standing&&unsupported<.04f)breaths.Person(parts[Rib],!target&&activeArm==0&&stride<.18f,false);
            travel=drive*size;
            float bob=Mathf.Cos(gait*Mathf.PI*4f);
            float sway=Mathf.Sin(gait*Mathf.PI*2f);
            float ache=limp?Mathf.Clamp01(.50f+.48f*sway*(Leg(FrontLeg)?-1:1)+.46f*stumble):0;
            float hipHeight=Mathf.Lerp(.36f,.89f-.044f*stride*bob+.008f*Mathf.Sin(4f*clock),blend);
            if(form==Build.Runner)hipHeight-=.087f*Ramp(1.73f,4.88f,Mathf.Abs(drive));
            hipHeight-=.393f*crouch+.067f*wind+.036f*thrust;
            if(limp)hipHeight-=.074f+.093f*ache+.15f*Mathf.Sin(stumble*(Mathf.PI/.39f));
            if(rise<.85f)referenceX=Mathf.MoveTowards(referenceX,hips.x,dt*.26f*size);
            else referenceX=Mathf.Clamp(referenceX+travel*dt,hips.x-size*.122f,hips.x+size*.122f);


            Vector2 hip=new Vector2(referenceX,floor+size*hipHeight);
            float low=-sign*(Mathf.Lerp(23,3,blend)+9*crouch);
            low-=sign*(limp?9f+7f*ache:0);
            float mid=-sign*(Mathf.Lerp(34,10,blend)+3*stride-2*stride*bob+22*crouch-12*wind+15*thrust);
            mid-=sign*(limp?12f+4f*ache:0);
            float high=mid-sign*(10+3*Mathf.Sin(2.8f*clock)+(rushing?12:0));
            high+=sign*Windup*14;
            float neck=high+sign*Windup*18-sign*(Mathf.Lerp(38,-10,blend)+5f*Mathf.Sin(4*clock));
            Carriage(sign,blend,sway,ref low,ref mid,ref high,ref neck);
            Vector2 lowAxis=Up(low)*size, midAxis=Up(mid)*size, topAxis=Up(high)*size;
            Vector2 pelvis=hip+lowAxis*.14f;
            Vector2 spine=pelvis+lowAxis*.14f+midAxis*.13f;
            Vector2 ribs=spine+midAxis*.13f+topAxis*.11f;
            Drive(Pelvis,pelvis,low,travel,0,1);
            Drive(Spine,spine,mid,travel,0,1);
            Drive(Rib,ribs,high,travel,0,1);
            if(Link(Skull,Rib)) Drive(Skull,ribs+topAxis*.12f+Up(neck)*(.18f*size),neck,travel,0,.86f);
            else if(rider && rider.simulated){
                Vector2 at=ribs+topAxis*.279f;
                Vector2 accel=(at-rider.position)*159f+(new Vector2(travel,0)-rider.velocity)*17f-Physics2D.gravity*rider.gravityScale;
                rider.AddForce(rider.mass*Vector2.ClampMagnitude(accel*forceMix,37f*size));
            }
            Step(FrontLeg,hip,gait,1,blend);
            Step(BackLeg,hip,Mathf.Repeat(gait+.5f,1f),-1,blend);
            Swing(FrontArm,ribs+topAxis*.01f,sign,sway,1,blend);
            Swing(BackArm,ribs+topAxis*.01f,sign,-sway,-1,blend);
            return true;
        }
        private void Step(int i,Vector2 hip,float phase,float side,float blend)
        {
            if(i==FrontLeg)Foot(ref nearStep,i,hip,phase,side,blend);
            else Foot(ref farStep,i,hip,phase,side,blend);
        }
        private void Foot(ref Plant anchor,int i,Vector2 hip,float phase,float side,float blend)
        {
            if(!Calf(i))return;
            bool foot=Link(i+2,i+1);
            int pad=i+(foot?2:1);
            float dir=Mathf.Abs(drive)>.05f?Mathf.Sign(drive):facing;
            bool dash=form==Build.Runner&&Mathf.Abs(drive)>2.17f;
            float split=dash?.55f:limp?(foot?.65f:.44f):.553f;
            bool swing=phase>split&&stride>.075f&&blend>.64f;
            float t=swing?(phase-split)/(1-split):Mathf.Clamp01(phase/split);
            float lift=swing?Mathf.Sin(Mathf.PI*t):0;
            float reach=dash?.33f:limp?(foot?.185f:.152f):.226f;
            float shift=(swing?Mathf.SmoothStep(-reach,reach,t):Mathf.Lerp(reach,-reach,t))*dir;
            float dx=Mathf.Lerp(side*.109f*facing,shift,stride)+.132f*facing*(1-blend);
            float targetX=hip.x+dx*size;
            float supportY=floor;
            Vector2 hit;Rigidbody2D platform;
            bool down=Touch(pad,out hit,out platform);
            float baseY;
            if(!down&&Mathf.Abs(rb[pad].velocity.y)<1.09f*size&&Below(pad,out baseY)){
                down=true;hit=new Vector2(rb[pad].position.x,baseY);
            }
            float push=0;
            if(swing||rise<.69f)anchor.held=false;
            else if(!anchor.held&&down){
                Vector2 heel=foot?rb[pad].position-new Vector2(facing*.057f,0)*size:rb[pad].position-Up(rb[pad].rotation)*(.199f*size);
                anchor.Set(new Vector2(heel.x,hit.y),platform);
            }
            if(anchor.held){
                push=anchor.Follow();
                if(Mathf.Abs(anchor.x-hip.x)>.46f*size||Mathf.Abs(anchor.y-floor)>.284f*size)anchor.held=false;
                else{targetX=anchor.x;supportY=anchor.y;}
            }
            if(!anchor.held){
                float next;
                if(Ground(new Vector2(targetX,floor+.287f*size),.555f*size,out next))supportY=next;
            }
            if(down&&!anchor.down&&Standing&&stride>.18f&&Mathf.Abs(travel)>.15f)breaths.Person(parts[Rib],false,true);
            anchor.down=down;
            float clearance=foot?(limp?.147f:dash?.156f:.199f):.082f;
            float ankleHeight=(foot?.092f:.012f)+stride*lift*clearance;
            dx=(targetX-hip.x)/size;
            float dy=(hip.y-supportY)/size-ankleHeight;
            const float A=.458f,B=.40f;
            float d=Mathf.Clamp(Mathf.Sqrt(dx*dx+dy*dy),.29f,.856f);
            float axis=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg;
            float a=axis+facing*Mathf.Acos(Mathf.Clamp((A*A+d*d-B*B)/(2*A*d),-1,1))*Mathf.Rad2Deg;
            float b=axis-facing*Mathf.Acos(Mathf.Clamp((B*B+d*d-A*A)/(2*B*d),-1,1))*Mathf.Rad2Deg;
            Vector2 knee=hip-Up(a)*(A*size);
            Vector2 ankle=knee-Up(b)*(B*size);
            float toe=facing*(lift*stride*12f-(1-blend)*24);
            Vector2 offset=new Vector2(facing*.057f,-.04f)*size;
            float speed=swing?travel*(1+(dash?1.39f:1.45f)*lift):push;
            float vy=swing?(dash?.54f:.88f)*Mathf.Cos(Mathf.PI*t)*Mathf.Abs(drive)*size:0;
            if(dash&&!swing&&!down)vy=-1.05f*size;
            Drive(i,(hip+knee)*.5f,a,travel*.86f+speed*.14f,vy*.25f,1.09f);
            Drive(i+1,(ankle+knee)*.5f,b,speed*.72f+travel*.28f,vy*.71f,foot?1.03f:1.22f);
            if(foot)Drive(i+2,ankle+offset,toe,speed,vy,dash?(swing?1.45f:1.55f):(swing?1.07f:1.28f));
        }


        private void Swing(int i,Vector2 shoulder,float side,float swing,float layer,float blend)
        {
            if (!Link(i,Rib))return;
            float a=side*(15f+layer*21f+stride*(swing*28f+13f)+Mathf.Sin(clock*4f+layer)*6f);
            float b=a+facing*(16+layer*8f+8*Mathf.Sin(4.2f*clock));
            if(Armoured){
                float above=(layer>0?156f:138f)+5*Mathf.Cos(clock*3.7f+layer)+stride*swing*11;
                a=side*above-facing*27f;
                b=side*((layer>0?46f:28f)+stride*swing*9);
                if(Folded&&!Ripping){
                    float front=layer>0?1f:0f;
                    float stalk=6*Mathf.Sin(clock*4.24f+layer)+swing*stride*13;
                    a=side*(109f+front*26f-stalk*.585f);
                    b=side*(23f+front*15f+stalk*.55f+Windup*13);
                }
                if(Ripping){
                    float drift=1.54f*Mathf.Sin(3.12f*clock+layer)+stride*swing*3.1f;
                    bool near=layer>0;
                    if(form==Build.Gland){
                        a=side*((near?148f:122f)+drift*.7f+Windup*7);
                        b=side*((near?42f:31f)+drift*.42f-9f*Windup);
                    }else{
                        a=side*((near?149f:133f)+drift);
                        b=side*((near?47f:36f)+drift*.56f+7*wind);
                    }
                }
                a=Mathf.LerpAngle(side*25f,a,blend);
                b=Mathf.LerpAngle(side*40f,b,blend);
            }else if(tool&&i==FrontArm){
                a=side*((side==facing?16:46)+Mathf.Sin(clock*3.72f)*7f);
                b=a+facing*(side==facing?31:9);
                a=Mathf.Lerp(a,side*(side==facing?95:143),guard);
                b=Mathf.Lerp(b,side*(side==facing?131:116),guard);
            }else a=Mathf.Lerp(22*side,a,blend);
            if(Dangling){
                a=side*(layer*22f+3+stride*swing*21f+5*Mathf.Sin(clock*3.1f+layer));
                b=side*(layer*.97f+4+stride*swing*16f+Mathf.Cos(clock*3.1f+layer)*5.31f);
            }
            if(!look&&activeArm==0){
                float fold=Mathf.Clamp01(wanting*9.3f+settle*7.4f);
                a=Mathf.LerpAngle(a,side*(Armoured?(Folded?151:161):19),fold);
                b=Mathf.LerpAngle(b,side*(Armoured?(Folded?24:170):78),fold);
            }
            if(Overdrive&&activeArm!=i){
                float spasm=i==FrontArm?nearKick:farKick;
                a+=side*(spasm*43f+stride*swing*19f);
                b+=side*(-spasm*47f+stride*swing*15f);
            }
            if(Reach>0){a=Mathf.LerpAngle(a,side*(layer>0?75:99),Reach);b=Mathf.LerpAngle(b,side*(layer>0?110:85),Reach);}
            StrikePose(i,ref a,ref b);
            SteerGun(i,ref a,ref b);
            if(Ripping)shoulder+=Up(rb[Rib].rotation)*(size*(i==FrontArm?.098f:.078f));
            Vector2 elbow=shoulder-Up(a)*(.31f*size*ArmSpan);
            if(tool&&i==FrontArm)SwingTool(elbow,b);
            Drive(i,shoulder-Up(a)*(.12f*size*ArmSpan),a,travel,0,activeArm==i?1.25f:.84f);
            if(Link(i+1,i))Drive(i+1,elbow-Up(b)*(.21f*size*ForeSpan),b,travel,0,activeArm==i?1.45f:.78f);
        }
    }
}
