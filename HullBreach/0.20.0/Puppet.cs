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
            ResetHunt();ResetLook();Arm(null,null);
            RemoveShell();
            rider=null;person=null;Standing=false;isolatedPelvis=tool=false;
            age=rise=drive=gait=stride=clock=unsupported=travel=forceMix=0;
            StandOff=DriveLimit=Windup=Reach=Burst=0;Folded=CanDrag=Dangling=Pacifist=Prone=false;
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
        private bool Support(out float surface,float sideStep=0)
        {
            Vector2 from=rb[Pelvis].position+new Vector2(sideStep,.08f)*size;
            float nearest=1.39f*size;
            surface=0;
            int count=Physics2D.RaycastNonAlloc(from,Vector2.down,hits,nearest);
            bool found=false;
            for(int j=0;j<count;j++){
                var hit=hits[j];
                if(!hit.collider || hit.collider.isTrigger || hit.distance<=.001f || hit.distance>=nearest ||
                    hit.normal.y<.48f || (rider&&hit.rigidbody==rider)) continue;
                var obstacle=hit.rigidbody;
                if(obstacle && (obstacle.GetComponent<LimbBehaviour>() || obstacle.GetComponent<Hitchhiker>()))continue;
                if(obstacle && obstacle.bodyType==RigidbodyType2D.Dynamic && obstacle.mass<.2f &&
                    obstacle.constraints!=RigidbodyConstraints2D.FreezeAll)continue;
                nearest=hit.distance;
                surface=hit.point.y;
                found=true;
            }
            return found;
        }
        private static Vector2 Up(float a)
        {
            float r=a*Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(r),Mathf.Cos(r));
        }
        private void Drive(int i,Vector2 aim,float angle,float speed,float yspeed,float strength)
        {
            var r=rb[i];
            if (!r || r.velocity.sqrMagnitude>110f) return;
            float w=forceMix*strength;
            Vector2 err=aim-r.position;
            Vector2 follow=new Vector2(speed,yspeed);
            Vector2 accel=err*202f+(follow-r.velocity)*22f;
            accel-=Physics2D.gravity*r.gravityScale;
            r.AddForce(r.mass*Vector2.ClampMagnitude(accel*w,50f*size));
            bool chop=Armoured&&activeArm!=0&&(i==activeArm||i==activeArm+1)&&strikeAge>.232f&&strikeAge<.632f;
            float spin=Mathf.DeltaAngle(r.rotation,angle)*(chop?925f:485f)-r.angularVelocity*(chop?38f:32f);
            float cap=chop?29100f:14600f;
            r.AddTorque(r.inertia*Mathf.Clamp(spin*w,-cap,cap)*Mathf.Deg2Rad);
        }

        internal bool Move(LimbBehaviour target)
        {
            Standing=false;
            if(!Orient(target))target=null;
            if(Prone||(Armoured||CanDrag)&&(!Leg(FrontLeg)||!Leg(BackLeg)))return Pull(target);
            if(!person || !Link(Pelvis,Spine) || !Link(Rib,Spine) || !Leg(FrontLeg) || !Leg(BackLeg))
            {rise=0; if(activeArm!=0)Recover(.8f);return false;}
            float dt=Time.fixedDeltaTime;
            if (hatch<2.1f)
            {
                if(Link(Skull,Rib) && hatch>=1.37f && hatch<1.56f)
                    rb[Skull].AddTorque(rb[Skull].inertia*32f*facing);
                if(Link(FrontArm+1,FrontArm) && hatch>=1.72f && hatch<1.91f)
                    rb[FrontArm+1].AddTorque(rb[FrontArm+1].inertia*39f*facing);
                return true;
            }
            float surface;
            if(!Support(out surface))
            {
                unsupported+=dt;
                if (unsupported>.13f){rise=0;drive=0;stride=0;return true;}
                if(rise<.3f)return true;
            } else {
                unsupported=0;
                floor=rise<.2f?surface:Mathf.MoveTowards(floor,surface,dt*2.4f*size);
            }
            age+=dt;
            Vector2 hips=rb[Pelvis].position;
            if (rise<=0)referenceX=lastX=hips.x;
            rise=Mathf.Clamp01(rise+dt/1.46f);
            forceMix=Mathf.SmoothStep(.08f,1f,Mathf.Clamp01(rise*2.35f));
            float blend=Mathf.SmoothStep(0,1,rise);
            float dx=target ? (target.transform.position.x-hips.x)/size : 0;
            float sign=facing;
            Standing=rise>=.88f && rb[Rib].position.y>floor+1.16f*size;
            bool ranged=UseGun(target,dx,dt);
            if(tool){
                float ready=target?Mathf.InverseLerp(2.7f,1.93f,Mathf.Abs(dx)):0;
                if(activeArm!=0&&strikeAge>.54f)ready=0;
                guard=Mathf.MoveTowards(guard,ready,dt*2.73f);
            }
            Fight(ranged||Pacifist?null:target,dx,dt);
            float stopAt=StandOff>0?StandOff:ranged?3.35f:Armoured?1.14f:tool?1.162f:.76f;
            float intended=Standing || (rise>=.94f && crouch>.3f) ? Mathf.Clamp((Mathf.Abs(dx)-stopAt)*2.25f,0,DriveLimit>0?DriveLimit:Armoured?2.16f:tool?1.26f:.92f)*sign : 0;
            if(ranged&&Standing&&Mathf.Abs(dx)<2.69f&&ClearStepBack(sign)){
                intended=-Mathf.Min(.91f,1.96f*(2.69f-Mathf.Abs(dx)))*sign;
            }
            float stroll=Wander(Pelvis,!target&&Standing&&unsupported<.04f,.64f,Armoured?.68f:tool?.56f:Dangling?.41f:.55f);
            if(!target){intended=stroll;sign=facing;}
            if(Burst!=0&&target&&Mathf.Sign(dx)==Mathf.Sign(Burst)&&Mathf.Abs(dx)>1.26f)intended=Burst;
            bool chilled=Stutter.Active(person);
            if (activeArm!=0){
                sign=strikeSide;
                intended=thrust*(Armoured?1.03f:.46f)*sign;
            }
            if(chilled)intended*=.19f;
            bool rushing=Mathf.Abs(drive)>2.21f||Burst!=0;
            drive=Mathf.MoveTowards(drive,intended,dt*(chilled?27f:rushing?39.4f:Armoured?5.3f:2.7f));
            stride=Mathf.MoveTowards(stride,Mathf.Clamp01(Mathf.Abs(drive)*1.8f),dt*4f);
            clock+=dt*(.83f+stride*.31f);
            float pace = Mathf.Clamp((hips.x-lastX)/(size*dt),-1.45f,1.45f);
            lastX=hips.x;
            bool nearFoot=gait<.5f;
            gait=Mathf.Repeat(gait+dt*Mathf.Lerp(drive,pace,.52f)/.82f,1f);
            if(Standing&&unsupported<.04f){
                bool step=stride>.26f&&Mathf.Abs(pace)>.135f&&nearFoot!=(gait<.5f);
                breaths.Person(parts[Rib],!target&&activeArm==0&&stride<.18f,step);
            }
            travel=drive*size;
            float bob=Mathf.Cos(gait*Mathf.PI*4f);
            float sway=Mathf.Sin(gait*Mathf.PI*2f);
            float hipHeight=Mathf.Lerp(.36f,.9f-.025f*stride*bob+.008f*Mathf.Sin(4f*clock),blend);
            hipHeight-=.405f*crouch+.067f*wind+.036f*thrust;
            if(rise<.85f)referenceX=Mathf.MoveTowards(referenceX,hips.x,dt*.26f*size);
            else referenceX=Mathf.Clamp(referenceX+travel*dt,hips.x-size*.15f,hips.x+size*.15f);
            Vector2 hip=new Vector2(referenceX,floor+size*hipHeight);
            float low=-sign*(Mathf.Lerp(23,3,blend)+9*crouch);
            float mid=-sign*(Mathf.Lerp(34,10,blend)+3*stride-2*stride*bob+22*crouch-12*wind+15*thrust);
            float high=mid-sign*(10+3*Mathf.Sin(2.8f*clock)+(rushing?12:0));
            high+=sign*Windup*14;
            float neck=high+sign*Windup*18-sign*(Mathf.Lerp(38,-10,blend)+5f*Mathf.Sin(4*clock));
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
            float t=phase*2f;
            bool swing=t>1f;
            float part=swing?t-1f:t;
            float step=swing?Mathf.SmoothStep(-.205f,.205f,part):.205f-.41f*part;
            float lift=swing?Mathf.Sin(Mathf.PI*part):0;
            float dx=Mathf.Lerp(side*.115f*facing,step,stride)+.13f*facing*(1-blend);
            float dy=(hip.y-floor)/size-(.082f+.175f*stride*lift);
            float d=Mathf.Clamp(Mathf.Sqrt(dx*dx+dy*dy),.30f,.848f);
            const float A=.45f,B=.40f;
            float axis=Mathf.Atan2(dx,dy)*Mathf.Rad2Deg;
            float a=axis+facing*Mathf.Acos(Mathf.Clamp((A*A+d*d-B*B)/(2*A*d),-1,1))*Mathf.Rad2Deg;
            float b=axis-facing*Mathf.Acos(Mathf.Clamp((B*B+d*d-A*A)/(2*B*d),-1,1))*Mathf.Rad2Deg;
            Vector2 knee=hip-Up(a)*(A*size);
            Vector2 ankle=knee-Up(b)*(B*size);
            float footAngle=facing*(lift*stride*9f-(1-blend)*24);
            Vector2 offset=new Vector2(facing*.061f,-.043f)*size;
            float stepSpeed=swing?travel*(1+1.3f*lift):0;
            float up=swing?.8f*Mathf.Cos(Mathf.PI*part)*drive:0;
            Drive(i,(hip+knee)*.5f,a,travel,0,.96f);
            Drive(i+1,(ankle+knee)*.5f,b,(stepSpeed+travel)*.5f,up*.6f*size,1f);
            Drive(i+2,ankle+offset,footAngle,stepSpeed,up*size,1.1f);
        }
        private void Swing(int i,Vector2 shoulder,float side,float swing,float layer,float blend)
        {
            if (!Link(i,Rib))return;
            float a=side*(15f+layer*21f+stride*(swing*28f+13f)+Mathf.Sin(clock*4f+layer)*6f);
            float b=a+facing*(16+layer*8f+8*Mathf.Sin(4.2f*clock));
            if(Armoured){
                float above=(layer>0?116f:245f)+7*Mathf.Cos(clock*3.7f+layer)+stride*swing*19;
                a=side*above-facing*27f;
                b=a+facing*(layer>0?57f:21f);
                if(Folded){
                    float front=layer>0?1:-1;
                    float stalk=6*Mathf.Sin(clock*4.24f+layer)+swing*stride*13;
                    a=side*(180f-front*(39f+stalk));
                    b=side*front*(31f+stalk*.65f+Windup*13);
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
            if(Reach>0){a=Mathf.LerpAngle(a,side*(layer>0?75:99),Reach);b=Mathf.LerpAngle(b,side*(layer>0?110:85),Reach);}
            StrikePose(i,ref a,ref b);
            SteerGun(i,ref a,ref b);
            Vector2 elbow=shoulder-Up(a)*(.31f*size);
            if(tool&&i==FrontArm)SwingTool(elbow,b);
            Drive(i,shoulder-Up(a)*(.12f*size),a,travel,0,activeArm==i?1.25f:.84f);
            if(Link(i+1,i))Drive(i+1,elbow-Up(b)*(.21f*size),b,travel,0,activeArm==i?1.45f:.78f);
        }
    }
}
