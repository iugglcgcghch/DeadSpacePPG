using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Exploder
    {
        readonly Grip[] contacts={new Grip(),new Grip()};
        LimbBehaviour target;
        PersonBehaviour touched;
        float contactUntil;
        float speed,windAt,recover,pivot;
        bool wind,struck;
        internal int steps,windups,turns,claws,footFrames,palmFrames;
        float beat{get{return age-windAt;}}
        internal float Warning{get{return wind&&!dead?Mathf.Clamp01(beat/.66f):0;}}
        internal bool Hammering{get{return !dead&&wind&&!Disarmed&&beat>.8f;}}
        internal bool ForwardOf(Vector2 p){return Vector2.Dot(p-rb.position,forward)*face>.1f*Size;}
        void PlantReset(){contacts[0].Open();contacts[1].Open();}
        void Cancel(float time){recover=age+time;wind=false;}
        internal void Support(int index,Collision2D c){
            if(dead||!c.collider||!rb||!ready)return;
            if(floor&&floor==c.collider){
                if(index==1)footFrames++;else if(index==3)palmFrames++;
            }
            if(index>=2&&c.rigidbody){
                var victim=c.rigidbody.GetComponent<LimbBehaviour>();
                if(Senses.Living(victim)){touched=victim.Person;contactUntil=age+.18f;}
            }
            if(index!=3||!wind||!Disarmed||struck||beat<.31f||beat>.82f||!c.rigidbody)return;
            var hit=c.rigidbody.GetComponent<LimbBehaviour>();
            if(!Senses.Living(hit)||hit.ImmuneToDamage||!ForwardOf(c.rigidbody.position))return;
            struck=true;claws++;
            var p=c.contactCount>0?c.GetContact(0).point:c.rigidbody.position;
            hit.Damage(53f);
            if(hit.SkinMaterialHandler)hit.SkinMaterialHandler.AddDamagePoint(DamageType.Stab,p,3.2f);
            c.rigidbody.AddForce((forward*face*.37f-normal*.13f)*Size,ForceMode2D.Impulse);
            Vox.At(phys,Cue.Scythes);
        }
        void FixedUpdate(){
            if(!ready||!rb||!phys||phys.isDisintegrated)return;
            float dt=Time.fixedDeltaTime;
            age+=dt;
            if(!Disarmed&&!Pair(4))Amputate(4);
            if(dead)return;
            for(int n=0;n<4;n+=2){
                if((Missing&(1<<n))!=0)continue;
                if(!Intact(n))Amputate(n);
                else if((Missing&(1<<(n+1)))==0&&!Intact(n+1))Amputate(n+1);
            }
            if(dead)return;
            if(Overheated()){Collapse();return;}
            flinch=Mathf.MoveTowards(flinch,0,dt*2.1f);
            if(!AwakeBody||phys.Temperature< -28){
                speed=0;wind=false;PlantReset();roam.Stop();return;
            }
            if(Carried()||!AttachSurface(false,false,1.59f)){
                if(wind)Cancel(.38f);
                touched=null;contactUntil=0;Suspended();
                speed=0;wind=false;PlantReset();roam.Stop();return;
            }
            if(age>=scan){
                scan=age+.177f;
                target=eyes.Find(rb.position+normal*(.146f*Size),16.7f*Size,null,rb);
            }
            bool see=Senses.Living(target);
            if(see&&wind&&!eyes.Sight(rb.position,target.transform.position,null,target.Person,rb))see=false;
            var diff=see?((Vector2)target.transform.position-rb.position)/Size:Vector2.zero;
            float x=Vector2.Dot(diff,forward)*face;
            bool near=see&&Mathf.Abs(Vector2.Dot(diff,normal))<=1.67f;
            if(wind&&beat<(Disarmed?.32f:.72f)&&(!near||x<-.21f))Cancel(.27f);
            if(wind&&beat>(Disarmed?.89f:1.57f))Cancel(.94f);
            float request=0;
            float stroll=Stroll(!see&&!wind&&Pair(0)&&Pair(2),1.42f,.57f);
            if(!wind&&age>=pivot&&(see&&x<-.17f||!see&&stroll*face<0)){
                TurnOver();turns++;speed=0;pivot=age+.53f;recover=age+.25f;
            }else if(!wind&&age>=recover){
                float range=Disarmed?1.34f:!Pair(0)?1.41f:1.12f;
                if(see&&contactUntil>=age&&touched==target.Person)range=1.56f;
                if(age>.33f&&near&&x>-.17f&&x<range&&(!Disarmed||Pair(2))){
                    wind=true;windAt=age;struck=false;windups++;
                    Vox.At(phys,Disarmed?Cue.Heave:Cue.Howl);
                }else if(see&&x>.42f)request=face*(Pair(0)&&Pair(2)?(x>5?1.18f:1.04f):.51f);
                else if(!see)request=stroll;
            }
            speed=Mathf.MoveTowards(speed,request,dt*8.2f);
            jolt=Mathf.MoveTowards(jolt,wind&&beat<(Disarmed?.30f:.84f)?1:0,dt*4.82f);
            sounds.Idle(phys,!see&&!wind&&!roam.Walking,Cue.Hollow,Cue.Bubble);
            if(wind&&!Disarmed&&beat>.72f&&beat-dt<=.72f)Vox.At(phys,Cue.Spore);
            Paint();
            Tread();
            if(!Disarmed&&Pair(4))Carry();
        }
        void Tread(){
            bool lame=!Pair(0)||!Pair(2);
            bool rake=wind&&Disarmed;
            float cycle=stride;
            BeginWalk(speed,.82f);
            if(stride<cycle)steps++;
            bool moving=Mathf.Abs(speed)>.08f;
            float bob=moving?.062f*Mathf.Sin(stride*6.283f-.5f):.012f*Mathf.Sin(age*3.92f);
            float h=(lame?.842f:1.216f)+bob+(.028f*jolt)-flinch*.084f;
            float lean=-4.7f+(lame?-8:0)+jolt*18.8f+(moving?5.2f*Mathf.Sin(stride*6.283f):0);
            if(wind&&beat>.82f&&!Disarmed){h-=.18f;lean-=13.4f;}
            for(int i=0;i<2;i++){
                int n=i*2;
                if(!Pair(n)){contacts[i].Open();continue;}
                var upper=bones[n];var lower=bones[n+1];
                Vector2 start=Anchor(n),k,end;
                bool attack=rake&&i==1;
                if(attack){
                    contacts[i].Open();
                    float a=Mathf.SmoothStep(0,1,beat/.28f);
                    float b=Mathf.SmoothStep(0,1,(beat-.29f)/.32f);
                    Vector2 lift=Vector2.Lerp(new Vector2(.74f,-1.04f),new Vector2(.55f,.8f),a);
                    Vector2 palm=Vector2.Lerp(lift,new Vector2(1.58f,-.48f),b);
                    end=rb.position+(forward*face*palm.x+normal*palm.y)*Size;
                }else{
                    var p=StepOn(contacts[i],(i==0?-.136f:.734f)*face,i==0?0:.48f,speed,lame?.16f:.258f,i==0?.164f:.211f,h+.13f);
                    end=(Vector2)transform.TransformPoint(p)+normal*(lower.pad*Size*.929f);
                }
                Solve(n,start,ref end,out k);
                Vector2 v=forward*speed*Size;
                upper.Steer(start,k,v*.71f,1,true);
                lower.Steer(k,end,contacts[i].planted?Vector2.zero:v*1.14f,attack?1.44f:1f,true);
            }
            PullFrom(speed,h,lean*face,contacts);
        }
        void Carry(){
            float d=-30f+Mathf.Sin(stride*6.283f)*4f;
            float e=-4+Mathf.Sin(age*3.38f)*4f;
            if(wind){
                float raise=Mathf.SmoothStep(0,1,beat/.744f);
                float swing=Mathf.SmoothStep(0,1,(beat-.725f)/.421f);
                float trail=Mathf.SmoothStep(0,1,(beat-.05f)/.765f);
                float crack=Mathf.SmoothStep(0,1,(beat-.795f)/.446f);
                d=Mathf.Lerp(d,-172,raise)-142*swing;
                e=Mathf.Lerp(e,-158,trail)-188*crack;
            }
            Vector2 a=Anchor(4),b=a+Polar(d)*lengths[4]*Size;
            Vector2 c=b+Polar(e)*lengths[5]*Size;
            float strength=wind?1.38f:1;
            Vector2 drive=forward*speed*Size;
            bones[4].Steer(a,b,drive,strength,true);
            bones[5].Steer(b,c,drive,strength,true);
        }
    }
}
