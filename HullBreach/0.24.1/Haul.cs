using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Leaper
    {
        private static Sprite bicep,radius,claws;
        private readonly Grip[] palms={new Grip(),new Grip()};
        private readonly Vector2[] rests=new Vector2[2];
        private readonly CircleCollider2D[] fingers=new CircleCollider2D[2];
        private float approach,landing,tailSwing;
        private bool walking;
        private Outline hull;
        public bool Turned;
        private void LetFall(){
            walking=false;
            foreach(var grip in palms)grip.Open();
            planted=0;
        }
        private void Haul(float speed,float tension){
            BeginWalk(speed,Arms==2?.785f:.553f);
            walking=true;
            for(int i=0;i<2;i++){
                if((Injuries&(1<<i))!=0){palms[i].Open();continue;}
                float reach=face*((i==0?.165f:.378f)-tension*.19f);
                rests[i]=StepOn(palms[i],reach,i==0?0:.5f,speed,.227f,.123f,.24f);
            }
            float effortPhase=Mathf.Cos(12.56637f*stride);
            float thrust=Mathf.Abs(speed)>.2f?.028f*effortPhase:.007f*Mathf.Sin(clock);
            float lift=Arms==1?.199f:.242f;
            float dip=landing>.01f?.053f*landing:0;
            float tilt=face*(2.3f+4.1f*Mathf.Sin(6.2832f*stride)-10f*tension)-dip*48f*face;
            PullFrom(speed,lift-.064f*tension+thrust-dip,tilt,palms);
            float target=Mathf.Abs(speed)>.15f?.152f:0;
            tailSwing=Mathf.MoveTowards(tailSwing,target,Time.fixedDeltaTime*.51f);
        }
        private void Elbows(float dir,float fall)
        {
            for(int i=0;i<2;i++){
                if((Injuries&(1<<i))!=0)continue;
                int j=i*4;
                bool fore=i==0;
                var shoulder=new Vector2(dir*(fore?.033f:.128f),.031f);
                var tipPoint=walking?rests[i]:new Vector2(dir*(fore?.051f:.398f),-.207f);
                if(flying){
                    float fold=Tissue.Ease(.40f,.83f,(Time.time-airStart)/Mathf.Max(.25f,airUntil-airStart-.24f));
                    tipPoint=new Vector2(dir*(fore?.66f:.82f),fore?-.13f:.082f);
                    tipPoint=Vector2.Lerp(tipPoint,new Vector2(dir*(fore?.29f:.37f),fore?-.195f:.154f),fold);
                }
                if(!walking&&!flying&&!dead){
                    float p=clock+i*3.37f;
                    tipPoint=new Vector2(dir*((fore?.131f:.363f)+.174f*Mathf.Sin(p)),-.233f+.104f*Mathf.Cos(p));
                }
                if(dead)tipPoint=Vector2.Lerp(tipPoint,new Vector2(dir*(fore?.106f:.44f),-.088f),fall);
                Vector2 knuckles=new Vector2(dir*(flying?.159f:.136f),flying?-.017f:-.058f);
                var wrist=tipPoint-knuckles;
                var span=wrist-shoulder;
                var bend=new Vector2(-span.y,span.x).normalized*(fore?-1:1)*dir;
                if(flying)bend=Vector2.down*(fore?1:-1);
                float reach=fore?.286f:.248f;
                var elbow=(shoulder+wrist)*.5f+bend*Mathf.Sqrt(Mathf.Max(.0022f,reach*reach-.25f*span.sqrMagnitude));
                if(!flying&&walking)elbow.y=Mathf.Max(elbow.y,tipPoint.y+.126f);
                if(dead)elbow=Vector2.Lerp(elbow,new Vector2(dir*(fore?-.178f:.29f),-.069f),fall);
                armsArt[j].Set(shoulder,elbow+(elbow-shoulder).normalized*.032f,fore?1.02f:.926f);
                armsArt[j+1].Set(elbow+(elbow-wrist).normalized*.025f,wrist+(wrist-elbow).normalized*.016f,.943f);
                armsArt[j+2].Spot(elbow,1.08f);
                armsArt[j+3].Set(wrist,tipPoint,.786f);
                arms[i].offset=elbow;
                fingers[i].offset=(tipPoint+wrist)*.5f+Vector2.up*(flying?0:.032f);
            }
        }
    }
}
