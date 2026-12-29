using UnityEngine;
namespace ShadowHitchhiker
{
    internal struct Footfalls
    {
        private float next,atRest,phase;
        private bool alternate,second;
        private Cue first,other,shoeA,shoeB;

        internal void Voice(PersonBehaviour owner){
            first=Cue.Hush;other=Cue.Rasp;shoeA=Cue.ScrapeA;shoeB=Cue.ScrapeB;
            if(!owner)return;
            if(owner.GetComponent<Waster>()){
                shoeA=Cue.BootA;shoeB=Cue.BootB;first=Cue.Pant;
            }else if(owner.GetComponent<Twitcher>()){
                first=Cue.Spasm;other=Cue.Pant;shoeA=Cue.StepA;shoeB=Cue.StepB;
            }else if(owner.GetComponent<Divider>()){
                first=Cue.Hollow;other=Cue.Howl;shoeA=Cue.PaceA;shoeB=Cue.PaceB;
            }else if(owner.GetComponent<Caustic>()){
                first=Cue.Bubble;other=owner.GetComponent<Puker>()?Cue.Thorax:Cue.Hush;
            }else if(owner.GetComponent<Pregnant>()){
                first=Cue.Thorax;other=Cue.Bubble;shoeA=Cue.PaceA;shoeB=Cue.PaceB;
            }else if(owner.GetComponent<Slasher>()){
                first=Cue.Rasp;other=Cue.Hush;shoeA=Cue.StepA;shoeB=Cue.StepB;
            }
        }
        internal void Person(LimbBehaviour chest,bool calm,bool step){
            if(!chest||chest.Frozen)return;
            if(step)Plant(chest.PhysicalBehaviour,shoeA,shoeB,.097f);
            Idle(chest.PhysicalBehaviour,calm,first,other);
        }
        private static bool Active(PhysicalBehaviour p){
            if(Time.timeScale<=0||!p||p.beingHeldByGripper||p.isDisintegrated||!p.isActiveAndEnabled)return false;
            var r=p.rigidbody;
            if(!r||!r.simulated||r.bodyType!=RigidbodyType2D.Dynamic||r.constraints==RigidbodyConstraints2D.FreezeAll)return false;
            return true;
        }
        internal void Plant(PhysicalBehaviour p,Cue a,Cue b,float spacing){
            float now=Time.time;
            if(now<next||!Active(p))return;
            next=now+spacing;
            atRest=Mathf.Max(atRest,now+1.36f);
            Vox.At(p,alternate?b:a);alternate=!alternate;
        }
        internal void Idle(PhysicalBehaviour p,bool calm,Cue a,Cue b){
            float now=Time.time;
            if(!calm){if(atRest>0)atRest=Mathf.Max(atRest,now+1.25f);return;}
            if(now<atRest||!Active(p))return;
            if(atRest<=0){
                int code=p.GetInstanceID()&65535;
                phase=Mathf.Repeat((code%197)*.618034f,1f);
                atRest=now+1.21f+1.29f*phase;
                return;
            }
            phase=Mathf.Repeat(phase+.381966f,1);
            bool played=Vox.At(p,second?b:a);
            if(played)second=!second;
            atRest=now+(played?4.13f+phase*2.86f:.83f+phase*1.37f);
        }
    }
}
