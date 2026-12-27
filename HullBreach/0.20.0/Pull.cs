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
        private bool Pull(LimbBehaviour target)
        {
            if(!Link(Rib,Spine)||!Link(Pelvis,Spine)||hatch<2.1f)return false;
            float surface;
            if(!Support(out surface))return false;
            floor=surface;
            float dt=Time.fixedDeltaTime;
            float clearance=(rb[Pelvis].position.y-floor)/size;
            if(clearance>.58f){if(activeArm!=0)Recover(.46f);rise=0;return true;}
            rise=Mathf.Min(1,rise+dt*1.99f);
            forceMix=Mathf.Lerp(.17f,1,rise);
            clock+=dt;
            float phase=clock*5.9f;
            float dx=target?(target.transform.position.x-rb[Rib].position.x)/size:0;
            float way=facing;
            Fight(Pacifist?null:target,dx,dt);
            if(activeArm!=0)way=strikeSide;
            float cycle=.6f+.37f*Mathf.Sin(phase);
            float speed=target&&Mathf.Abs(dx)>1.08f&&(CanSwing(FrontArm)||CanSwing(BackArm))?cycle*way*(CanDrag?1.66f:1f):0;
            float creep=Wander(Pelvis,!target&&rise>.65f&&(CanSwing(FrontArm)||CanSwing(BackArm)),.75f,.53f);
            if(!target){speed=creep*cycle;way=facing;}
            if(Stutter.Active(person))speed*=.19f;
            drive=Mathf.MoveTowards(drive,speed,dt*3.95f);
            travel=drive*size;
            float low=-way*77f,mid=-way*61f,high=-way*45f,tilt=-way*21f;
            float x=rb[Pelvis].position.x+travel*.119f;
            Vector2 hip=new Vector2(x,floor+size*(.164f+.028f*cycle));
            Vector2 core=hip+(Up(low)*.14f+Up(mid)*.13f)*size;
            Vector2 shoulder=core+(Up(mid)*.13f+Up(high)*.11f)*size;
            Drive(Pelvis,hip,low,travel,0,.67f);
            Drive(Spine,core,mid,travel,0,.89f);
            Drive(Rib,shoulder,high,travel,0,1);
            if(Link(Skull,Rib))Drive(Skull,shoulder+(Up(high)*.12f+Up(tilt)*.18f)*size,tilt,travel,0,.68f);
            for(int j=0;j<2;j++){
                int i=j==0?FrontArm:BackArm;
                if(!Link(i,Rib))continue;
                float t=phase+j*3.14159f;
                float a=way*(48f+Mathf.Sin(t)*26f)-facing*7;
                float b=way*96+Mathf.Sin(t)*14f;
                StrikePose(i,ref a,ref b);
                Vector2 elbow=shoulder-Up(a)*.31f*size;
                Drive(i,shoulder-Up(a)*.12f*size,a,travel,0,1.18f);
                if(Link(i+1,i))Drive(i+1,elbow-Up(b)*.21f*size,b,travel,0,1.35f);
            }
            return true;
        }
    }
}
