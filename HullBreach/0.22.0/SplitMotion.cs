using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        private bool isolatedPelvis,tool;
        internal void Upright(bool carry)
        {
            tool=carry;
            Observe();hatch=4.3f;rise=.64f;
            referenceX=lastX=rb[Pelvis].position.x;
            floor=rb[Pelvis].position.y-1.02f*size;
        }
        internal void Divide(bool legs)
        {
            Recover(1);
            isolatedPelvis=legs;tool=false;
            rise=0;clock=0;drive=0;walk=new Roam();ResetStance();
        }
        internal float RunHalf(LimbBehaviour target,float stopAt)
        {
            Standing=false;
            if(!Stance(true))return -1;
            var body=rb[Pelvis];
            float surface;
            if(body.velocity.y>3.2f*size){Fall();return 0;}
            if(!Support(out surface)||!Bearing(Pelvis)&&!Bearing(FrontLeg)&&!Bearing(BackLeg)&&
               !Bearing(FrontLeg+1)&&!Bearing(BackLeg+1)&&!(Leg(FrontLeg)&&Bearing(FrontLeg+2))&&!(Leg(BackLeg)&&Bearing(BackLeg+2))){
                offGround+=Time.fixedDeltaTime;
                if(offGround>.081f){Fall();return 0;}
                surface=floor;
            }else offGround=0;
            floor=surface;
            float dt=Time.fixedDeltaTime;
            rise=Mathf.Min(1,rise+dt*1.91f);
            forceMix=Mathf.Lerp(.65f,1,rise);
            float dx=target?(target.transform.position.x-body.position.x)/size:0;
            float way=facing;
            Standing=rise>.7f&&body.position.y-floor>.72f*size;
            float want=Standing?Mathf.Clamp((Mathf.Abs(dx)-stopAt)*2.7f,0,2.29f)*way:0;
            float patrol=Wander(Pelvis,!target&&Standing,.66f,.57f);
            if(!target){want=patrol;way=facing;}
            if(limp)want*=Leg(FrontLeg)||Leg(BackLeg)?.57f:.35f;
            drive=Mathf.MoveTowards(drive,want,dt*6.5f);
            stride=Mathf.MoveTowards(stride,Mathf.Clamp01(Mathf.Abs(drive)*1.55f),dt*5.1f);
            clock+=dt;
            if(rise<=.067f){referenceX=lastX=body.position.x;}
            float measured=Mathf.Clamp((body.position.x-lastX)/size/dt,-2,2);
            lastX=body.position.x;
            gait=Mathf.Repeat(gait+dt*Mathf.Lerp(Mathf.Abs(drive),Mathf.Abs(measured),.46f)/.926f,1);
            travel=drive*size;
            referenceX=Mathf.Clamp(referenceX+travel*dt,body.position.x-size*.2f,body.position.x+size*.2f);
            float height=(limp?.787f:.89f)-.029f*stride*Mathf.Cos(4*Mathf.PI*gait)+.015f*Mathf.Sin(clock*4.8f);
            float rot=-way*(7f+3*Mathf.Sin(clock*6.27f));
            Vector2 hip=new Vector2(referenceX,floor+size*height);
            Drive(Pelvis,hip+Up(rot)*.14f*size,rot,travel,0,1.21f);
            Step(FrontLeg,hip,gait,1,rise);
            Step(BackLeg,hip,Mathf.Repeat(gait+.5f,1),-1,rise);
            return drive;
        }
        internal bool DragHalf(LimbBehaviour target,float stopAt)
        {
            if(!Link(Rib,Spine)||Arms()==0)return false;
            var root=rb[Spine];
            if(!root||!root.simulated)return false;
            Vector2 from=root.position;
            float surface;
            if(root.velocity.y>2.8f*size&&rb[Rib].velocity.y>2.8f*size||!Ground(from+Vector2.up*(.082f*size),.82f*size,out surface)){
                Fall();return true;
            }
            float dt=Time.fixedDeltaTime;
            bool contact=Bearing(Spine)||Bearing(Rib)||(HaulArm(FrontArm)&&Bearing(FrontArm+1))||(HaulArm(BackArm)&&Bearing(BackArm+1));
            offGround=contact?0:offGround+dt;
            if(offGround>.082f){Fall();return true;}
            if(!contact){drive=travel=0;ReleaseContacts();return true;}
            floor=surface;
            clock+=dt;
            var rib=rb[Rib];
            float dx=target?(target.transform.position.x-rib.position.x)/size:0;
            float crawl=Wander(Spine,!target,.76f,.34f);
            float sign=facing;
            float want=target?(dx*sign>stopAt?1.55f:0):Mathf.Abs(crawl)*1.51f;
            bool moving=want>.021f;
            if(moving)dragPhase=Mathf.Repeat(dragPhase+dt*.97f,1);
            float other=Mathf.Repeat(dragPhase+.5f,1);
            float grip=Mathf.Max(Purchase(ref nearHand,FrontArm,dragPhase,sign,moving,dt),
                                 Purchase(ref farHand,BackArm,other,sign,moving,dt));
            dragMix=Mathf.MoveTowards(dragMix,grip,dt*9.49f);
            drive=Mathf.MoveTowards(drive,sign*want*dragMix,dt*10.7f);
            travel=drive*size;forceMix=1;
            float low=-sign*69f,high=-sign*49f,neck=-sign*22f;
            Vector2 spine=new Vector2(from.x+travel*.092f,floor+(.182f+.05f*dragMix)*size);
            Vector2 top=spine+size*(Up(low)*.13f+Up(high)*.11f);
            Drive(Spine,spine,low,travel,0,1.05f);
            Drive(Rib,top,high,travel,0,1.13f);
            if(Link(Skull,Rib))Drive(Skull,top+size*(Up(high)*.12f+Up(neck)*.18f),neck,travel,0,.83f);
            ReachFloor(ref nearHand,FrontArm,top,dragPhase,sign,moving);
            ReachFloor(ref farHand,BackArm,top,other,sign,moving);
            return true;
        }
    }
}
