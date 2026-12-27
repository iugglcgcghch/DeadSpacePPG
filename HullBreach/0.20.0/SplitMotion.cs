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
            rise=0;clock=0;drive=0;walk=new Roam();
        }
        internal float RunHalf(LimbBehaviour target,float stopAt)
        {
            Standing=false;
            if(!Leg(FrontLeg)||!Leg(BackLeg))return -1;
            var body=rb[Pelvis];
            float surface;
            if(!Support(out surface)){rise=0;return 0;}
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
            drive=Mathf.MoveTowards(drive,want,dt*6.5f);
            stride=Mathf.MoveTowards(stride,Mathf.Clamp01(Mathf.Abs(drive)*1.55f),dt*5.1f);
            clock+=dt;
            if(rise<=.067f){referenceX=lastX=body.position.x;}
            float measured=Mathf.Clamp((body.position.x-lastX)/size/dt,-2,2);
            lastX=body.position.x;
            gait=Mathf.Repeat(gait+dt*Mathf.Lerp(drive,measured,.46f)/.79f,1);
            travel=drive*size;
            referenceX=Mathf.Clamp(referenceX+travel*dt,body.position.x-size*.2f,body.position.x+size*.2f);
            float height=.891f-.029f*stride*Mathf.Cos(4*Mathf.PI*gait)+.015f*Mathf.Sin(clock*4.8f);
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
            int count=Physics2D.RaycastNonAlloc(from,Vector2.down,hits,.74f*size);
            bool floorHere=false;
            for(int n=0;n<count;n++){
                var c=hits[n].collider;
                if(!c||c.isTrigger||hits[n].normal.y<.4f||
                    (c.attachedRigidbody&&c.attachedRigidbody.GetComponent<LimbBehaviour>()))continue;
                floorHere=true;floor=hits[n].point.y;break;
            }
            if(!floorHere)return true;
            float dt=Time.fixedDeltaTime;
            clock+=dt;
            float phase=clock*6.42f;
            var rib=rb[Rib];
            float dx=target?(target.transform.position.x-rib.position.x)/size:0;
            float sign=facing;
            float pull=Mathf.Max(0,Mathf.Sin(phase));
            float want=Mathf.Abs(dx)>stopAt?sign*(.59f+.88f*pull):0;
            float crawl=Wander(Spine,!target,.76f,.34f);
            if(!target){want=crawl*(.6f+.66f*pull);sign=facing;}
            drive=Mathf.MoveTowards(drive,want,dt*7.4f);
            travel=drive*size;forceMix=1;
            float low=-sign*69f,high=-sign*49f,neck=-sign*22f;
            Vector2 spine=new Vector2(from.x+travel*.092f,floor+(.182f+.05f*pull)*size);
            Vector2 top=spine+size*(Up(low)*.13f+Up(high)*.11f);
            Drive(Spine,spine,low,travel,0,1.05f);
            Drive(Rib,top,high,travel,0,1.13f);
            if(Link(Skull,Rib))Drive(Skull,top+size*(Up(high)*.12f+Up(neck)*.18f),neck,travel,0,.83f);
            for(int j=0;j<2;j++){
                int i=j==0?FrontArm:BackArm;
                if(!Link(i,Rib))continue;
                float beat=phase+j*Mathf.PI;
                float a=sign*(42f+31f*Mathf.Sin(beat))-facing*12;
                float b=sign*(88f+19f*Mathf.Sin(beat+.28f));
                var elbow=top-Up(a)*.31f*size;
                Drive(i,top-Up(a)*.12f*size,a,travel,0,1.06f);
                if(Link(i+1,i))Drive(i+1,elbow-Up(b)*.21f*size,b,travel,0,1.21f);
            }
            return true;
        }
    }
}
