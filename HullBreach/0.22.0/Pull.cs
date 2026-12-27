using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        internal bool BrokenSpine()
        {
            return !person||!Senses.Connected(parts[Rib],parts[Spine])||
                !(Senses.Connected(parts[Pelvis],parts[Spine])||Senses.Connected(parts[Spine],parts[Pelvis]))||
                Wounds()-baseline>=6||parts[Rib].PhysicalBehaviour.BurnProgress>.75f;
        }
        private float foldedTime;
        private bool HaulArm(int i)
        {
            return Link(i,Rib)&&Link(i+1,i)&&activeArm!=i&&!parts[i].Frozen&&!parts[i+1].Frozen;
        }
        private float Purchase(ref Plant hand,int i,float u,float way,bool moving,float dt)
        {
            if(!HaulArm(i)){hand=new Plant();return 0;}
            if(Ripping){
                if(hand.unroll>0)hand.unroll=Mathf.Max(0,hand.unroll-dt);
                else{
                    hand.inverted=Up(rb[i].rotation).y<-.455f?hand.inverted+dt:0;
                    if(hand.inverted>.216f){hand.inverted=0;hand.unroll=.337f;}
                }
                if(hand.unroll>0){hand.held=hand.down=false;hand.since=0;return 0;}
            }
            Vector2 point;Rigidbody2D surface;
            bool press=Touch(i+1,out point,out surface);
            if(!press){
                float under;
                if(Below(i+1,out under)&&Mathf.Abs(rb[i+1].velocity.y)<.72f*size){
                    press=true;point=new Vector2(rb[i+1].position.x,under);
                }
            }
            bool load=moving&&u>=.035f&&u<.555f&&press;
            if(!load){hand.held=false;hand.since=0;hand.down=press;return 0;}
            if(!hand.held){
                hand.Set(point,surface);
                if(rise>.62f)breaths.Plant(parts[Rib].PhysicalBehaviour,Cue.ScrapeA,Cue.ScrapeB,.29f);
            }
            hand.down=true;
            hand.since+=dt;
            hand.Follow();
            float contactDistance=(hand.x-rb[Rib].position.x)*way/size;
            if(contactDistance<-.29f||contactDistance>(Ripping?1.958f:1.52f)){hand.held=false;return 0;}
            float push=Mathf.Sin(Mathf.PI*(u-.035f)/.52f);
            return .16f+.84f*push*push;
        }
        private void ReachFloor(ref Plant hand,int i,Vector2 shoulder,float t,float way,bool moving)
        {
            if(!Link(i,Rib))return;
            if(Ripping)shoulder+=Up(rb[Rib].rotation)*(size*(i==FrontArm?.098f:.078f));
            float reach=t<.55f?1f-Mathf.SmoothStep(0,1,t/.55f):Mathf.SmoothStep(0,1,(t-.55f)/.45f);
            float lift=t<.55f?0:Mathf.Sin((t-.55f)/.45f*Mathf.PI);
            if(!moving){reach=i==FrontArm?.66f:.275f;lift=0;}
            float alpha=Mathf.Lerp(Armoured?-34f:-26f,Armoured?51f:38f,reach)+lift*16f;
            if(hand.held){
                float dx=(hand.x-shoulder.x)*way/size-(Armoured?(.144f+EdgeLength)*ForeSpan:.394f);
                float plantAngle=Mathf.Asin(Mathf.Clamp(dx/(.31f*ArmSpan),-.72f,.81f))*Mathf.Rad2Deg;
                alpha=Mathf.Lerp(alpha,plantAngle,.48f);
            }
            if(Ripping)alpha=Mathf.Clamp(alpha,4,58);
            float a=way*alpha;
            float blade=Armoured?(.172f+EdgeLength)*ForeSpan:.414f;
            float depth=(shoulder.y-floor)/size-.307f*ArmSpan*Mathf.Cos(alpha*Mathf.Deg2Rad);
            float margin=lift*(Armoured?.454f:.243f)+(Armoured?(Ripping?-.119f:-.061f):.009f);
            float b=way*Mathf.Clamp(Mathf.Acos(Mathf.Clamp((depth-margin)/blade,-.63f,.88f))*Mathf.Rad2Deg,Armoured?53f:27f,113f);
            if(!moving)b+=way*Mathf.Sin(4*clock+i)*2.6f;
            if(Armoured)b+=way*lift*10f;
            if(Ripping&&!moving&&activeArm==0&&(foldedTime>.252f||rb[Pelvis].position.y-floor>.599f*size)&&(Catching(FrontLeg,way)||Catching(BackLeg,way))){
                a=way*(i==FrontArm?93:73);
                b=way*(i==FrontArm?107:94);
            }
            if(hand.unroll>0&&activeArm!=i){
                a=way*88f;
                b=way*116f;
                lift=.68f;
                if(HaulArm(i)){
                    var upper=rb[i];var lower=rb[i+1];
                    float angle=Mathf.DeltaAngle(upper.rotation,lower.rotation);
                    float twist=Mathf.DeltaAngle(angle,way*28f);
                    if(Mathf.Abs(angle)>135)twist=way*(Mathf.Abs(angle)-28);
                    float spin=lower.angularVelocity-upper.angularVelocity;
                    float pull=Mathf.Clamp(twist*14f-spin*.91f,-1420,1420)*Mathf.Deg2Rad;
                    float lever=(upper.mass+lower.mass)*size*size*.311f;
                    lower.AddTorque(pull*lever);
                    upper.AddTorque(-pull*lever);
                }
            }
            StrikePose(i,ref a,ref b);
            Vector2 elbow=shoulder-Up(a)*(.309f*size*ArmSpan);
            float swing=lift*way*size*1.87f;
            float lockSpeed=hand.held?hand.Follow():travel+swing;
            Drive(i,shoulder-Up(a)*(.122f*size*ArmSpan),a,.47f*(travel+lockSpeed),0,1.28f);
            if(Link(i+1,i))Drive(i+1,elbow-Up(b)*(.206f*size*ForeSpan),b,lockSpeed,0,activeArm==i?1.62f:1.37f);
        }
        private bool Catching(int i,float sign)
        {
            return Calf(i)&&((rb[i+1].position.x-rb[Pelvis].position.x)*sign>.115f*size
                &&Mathf.DeltaAngle(0,rb[i+1].rotation)*sign>-.1f
                ||Mathf.DeltaAngle(0,rb[i+1].rotation)*sign>33);
        }
        private void FoldKnee(int i,float sign)
        {
            if(!Calf(i))return;
            Vector2 hip=rb[Pelvis].position-Up(rb[Pelvis].rotation)*(.144f*size);
            bool caught=Catching(i,sign);
            if(caught&&foldedTime>.13f&&Ripping&&!parts[i+1].Frozen){
                var calf=rb[i+1];
                var pin=calf.position-Up(calf.rotation)*(.178f*size);
                var toHip=hip-pin;
                float tension=Ramp(.13f,.327f,foldedTime);
                if(toHip.sqrMagnitude>.047f*size*size){
                    float weight=calf.mass+(Link(i+2,i+1)?rb[i+2].mass:0);
                    var force=toHip.normalized*(weight*size*42f*tension);
                    calf.AddForceAtPosition(force,pin);
                    rb[Pelvis].AddForceAtPosition(-force,hip);
                }
            }
            float bend=Mathf.Clamp(((hip.y-floor)/size-.419f)/.458f,-.17f,.96f);
            float a=sign*(caught?Mathf.Acos(bend)*Mathf.Rad2Deg:-42f);
            float b=sign*(caught?-37f:-103f);
            Vector2 knee=hip-Up(a)*(.458f*size),ankle=knee-Up(b)*(.4f*size);
            Drive(i,(hip+knee)*.5f,a,0,0,1.26f);
            Drive(i+1,(ankle+knee)*.5f,b,-sign*size,.15f*size,1.53f);
            if(Link(i+2,i+1)){
                float toe=sign*(caught?-7f:-76f);
                Drive(i+2,ankle-Up(toe)*(.057f*size),toe,-sign*size,0,1.26f);
            }
        }
        private float ThighClearance(int i,float low)
        {
            if(!Link(i,Pelvis)||Link(i+1,i)||parts[i].Frozen||!Bearing(i))return 0;
            float arc=.458f*Up(rb[i].rotation).y+.144f*Up(low).y+.074f;
            return Mathf.Min(arc,Mathf.Min(.565f,(rb[Pelvis].position.y-floor)/size+.041f));
        }
        private void Trail(int i,Vector2 pelvis,float low,float way,float t)
        {
            if(!Link(i,Pelvis))return;
            if(Catching(i,way)){FoldKnee(i,way);return;}
            float flex=Mathf.Sin(t*Mathf.PI*2)*12f*dragMix;
            float a=-way*(82f+flex*.43f),b=-way*(108f+flex);
            Vector2 from=pelvis-Up(low)*(.144f*size);
            Vector2 knee=from-Up(a)*(.458f*size);
            Drive(i,(from+knee)*.5f,a,travel*.84f,0,.71f);
            if(!Link(i+1,i))return;
            Vector2 ankle=knee-Up(b)*(.40f*size);
            Drive(i+1,(knee+ankle)*.5f,b,travel*.62f,0,.63f);
            if(!Link(i+2,i+1))return;
            float angle=-way*(78f+flex*.53f);
            Drive(i+2,ankle-Up(angle)*(.051f*size),angle,travel*.55f,0,.53f);
        }

        private void BraceForFall(int arm)
        {
            if(!HaulArm(arm))return;
            Contract(arm,facing*(arm==FrontArm?88:71),1170f,43,57400);
            Contract(arm+1,facing*(arm==FrontArm?102:94),1650,51,78000);
        }
        private bool Pull(LimbBehaviour target)
        {
            if(!Link(Rib,Spine)||!Link(Pelvis,Spine)||hatch<2.1f)return false;
            float dt=Time.fixedDeltaTime;
            var hips=rb[Pelvis];
            var rib=rb[Rib];
            float surface;
            bool ground=Support(out surface);
            if(!ground)ground=Ground(rib.position+Vector2.up*(.081f*size),.831f*size,out surface);
            bool touching=ground&&(Bearing(Pelvis)||Bearing(Spine)||Bearing(Rib)
                ||HaulArm(FrontArm)&&Bearing(FrontArm+1)||HaulArm(BackArm)&&Bearing(BackArm+1)
                ||Link(FrontLeg,Pelvis)&&Bearing(FrontLeg)||Link(BackLeg,Pelvis)&&Bearing(BackLeg)
                ||Calf(FrontLeg)&&(Bearing(FrontLeg+1)||Leg(FrontLeg)&&Bearing(FrontLeg+2))
                ||Calf(BackLeg)&&(Bearing(BackLeg+1)||Leg(BackLeg)&&Bearing(BackLeg+2)));
            offGround=touching?0:offGround+dt;
            if(!ground||offGround>.065f){Fall();return true;}
            if(!touching){
                drive=travel=0;
                ReleaseContacts();
                return true;
            }
            floor=surface;
            float clearance=(hips.position.y-floor)/size;
            if(clearance>.745f&&rise<.39f){
                if(activeArm!=0)Recover(.46f);
                if(Ripping){BraceForFall(FrontArm);BraceForFall(BackArm);}
                rib.AddTorque(-facing*rib.inertia*27f);
                forceMix=.75f;
                FoldKnee(FrontLeg,facing);FoldKnee(BackLeg,facing);
                drive=rise=0;
                return true;
            }
            landing=false;
            rise=Mathf.Min(1,rise+dt*2.51f);
            forceMix=Mathf.Lerp(.31f,1,rise);
            clock+=dt;
            float dx=target?(target.transform.position.x-rib.position.x)/size:0;
            Fight(Pacifist?null:target,dx,dt);
            bool canPull=HaulArm(FrontArm)||HaulArm(BackArm);
            float pace=Wander(Pelvis,!target&&rise>.65f&&canPull,.82f,.46f);
            float way=activeArm!=0?strikeSide:facing;
            bool tucked=Catching(FrontLeg,way)||Catching(BackLeg,way);
            foldedTime=tucked&&Ripping?Mathf.Min(.81f,foldedTime+dt):0;
            bool closing=target&&dx*way>(Ripping?1.204f:Armoured?1.045f:.67f);
            float desire=target?(closing?CanDrag?1.36f:Armoured?1.26f:1.09f:0):Mathf.Abs(pace)*1.72f;
            if(!canPull||activeArm!=0||tucked)desire=0;
            bool slow=Stutter.Active(person);
            bool moving=desire>.02f;
            if(moving)dragPhase=Mathf.Repeat(dragPhase+dt*(slow?.28f:target?.94f:.71f),1);
            float other=Mathf.Repeat(dragPhase+.5f,1);
            float grip=Mathf.Max(Purchase(ref nearHand,FrontArm,dragPhase,way,moving,dt),
                                 Purchase(ref farHand,BackArm,other,way,moving,dt));
            if(grip>0)gripTime=.089f;
            else gripTime=Mathf.Max(0,gripTime-dt);
            dragMix=Mathf.MoveTowards(dragMix,grip,dt*10.3f);
            float power=gripTime>0?dragMix:0;
            float speed=desire*way*power*(slow?.23f:1);
            drive=Mathf.MoveTowards(drive,speed,dt*(grip>0?12.1f:6.9f));
            travel=drive*size;
            float low=-way*(75f+3f*dragMix),mid=-way*(66f-7f*dragMix),high=-way*(53f-9f*dragMix),tilt=-way*23f;
            if((form==Build.Gland||form==Build.Gorge)&&target&&Windup!=0){
                tilt=way*Mathf.Clamp(Mathf.Atan2(target.transform.position.y-rib.position.y,Mathf.Max(.18f,Mathf.Abs(target.transform.position.x-rib.position.x)))*Mathf.Rad2Deg,-21,34);
                high+=way*13;
            }
            if(tucked){low=-way*9f;mid=-way*32f;high=-way*48f;}
            float x=hips.position.x+travel*.082f;
            float level=tucked?.525f:.193f+.031f*dragMix;
            if(Ripping&&!tucked&&clearance>.263f){
                float arc=Mathf.Max(ThighClearance(FrontLeg,low),ThighClearance(BackLeg,low));
                level=Mathf.Max(level,arc);
            }
            Vector2 hip=new Vector2(x,floor+size*level);
            Vector2 core=hip+(Up(low)*.136f+Up(mid)*.129f)*size;
            Vector2 shoulder=core+(Up(mid)*.129f+Up(high)*.107f)*size;
            Drive(Pelvis,hip,low,travel,0,.88f);
            Drive(Spine,core,mid,travel,0,.97f);
            Drive(Rib,shoulder,high,travel,0,1);
            if(Link(Skull,Rib))Drive(Skull,shoulder+(Up(high)*.117f+Up(tilt)*.18f)*size,tilt,travel,0,(form==Build.Gland||form==Build.Gorge)&&target?2.21f:.83f);
            Trail(FrontLeg,hip,low,way,dragPhase);
            Trail(BackLeg,hip,low,way,other);
            ReachFloor(ref nearHand,FrontArm,shoulder,dragPhase,way,moving);
            ReachFloor(ref farHand,BackArm,shoulder,other,way,moving);
            if(!moving&&activeArm==0)breaths.Person(parts[Rib],!target,false);
            return true;
        }


    }
}
