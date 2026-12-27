using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Hunter : IPlasmaSurface
    {
        private void RemovePart(int id,bool separate){
            Missing|=1<<id;
            wakeAt[id]=age+(id==8?2.01f:2.46f);
            damage[id]=0;
            var old=parts[id];
            parts[id]=null;
            if(!old)return;
            old.Release(separate,face*(id%4<2?-1:1));
            int slot=scraps++%debris.Length;
            if(debris[slot])Destroy(debris[slot].gameObject);
            debris[slot]=old;
        }
        private void Sever(int id){
            if(dead||!ready||!Present(id)&&!parts[id])return;
            losses++;Vox.At(phys,Cue.Sever);
            RemovePart(id,true);
            if((id&1)==0&&id!=8)RemovePart(id+1,false);
            shock=1;stun=id>=4?.61f:.31f;
            if(id>=4&&id<8)OpenGrips();
            Rest(.31f);
        }
        public void Shot(Shot shot){if(shot.damage>0)Wound(-1,shot.damage);}
        public void Stabbed(Stabbing stab){Wound(-1,9);}
        internal void Wound(int id,float power){
            if(dead||!ready||power<=0)return;
            if(id<0){
                shock=Mathf.Max(.68f,shock);
                if(power>31){stun=.39f;Rest(.43f);}
                return;
            }
            if(!parts[id]||Time.time-lastHit[id]<.072f)return;
            lastHit[id]=Time.time;
            damage[id]+=power>=31?2:1;
            shock=Mathf.Max(shock,.41f);
            if(!Present(id)||(id&1)==1||damage[id]>=2)Sever(id);
        }
        private void BurnOut(){
            if(dead)return;
            if(!Scorched)Vox.At(phys,Cue.Expire);Scorched=true;prey=null;OpenGrips();
            Crumple();art.color=new Color(.317f,.248f,.271f);
            for(int i=0;i<9;i++){
                buds[i].Hide();veins[i].Hide();
                if(parts[i]){parts[i].Chill(false);parts[i].Limp();}
            }
        }
        private void Inspect(){
            for(int i=0;i<9;i++){
                if(parts[i]?parts[i].Lost:Present(i))Sever(i);
            }
        }
        private void Regenerate(float dt){
            for(int i=0;i<9;i++){
                if(Present(i))continue;
                bool distal=(i&1)==1;
                if(distal&&!Strong(i-1)){buds[i].Hide();veins[i].Hide();continue;}
                Vector2 p=Socket(i);
                Vector2 local=transform.InverseTransformPoint(p);
                var bone=parts[i];
                float next=age-wakeAt[i];
                if(!bone&&next>=0){
                    Create(i,true);bone=parts[i];if(bone)Vox.At(phys,Cue.Regrow);
                    if(!bone){wakeAt[i]=age+.89f;continue;}
                }
                float grow=bone?bone.growth:0;
                float pulse=.053f*Mathf.Sin(age*10.7f+i);
                float swell=1-Tissue.Ease(.36f,.96f,grow);
                float opening=.57f+.348f*Tissue.Ease(-1.06f,0,next);
                buds[i].Spot(local,(opening+pulse)*swell);
                float sprout=Tissue.Ease(-.53f,0,next)*swell;
                Vector2 basePoint=bone?bone.Body.position:p;
                float tilt=bone?bone.Body.rotation:Folded(i);
                Vector2 trail=i==8?new Vector2(face*.14f,.156f):Vector2.down*.243f;
                var extension=(Vector2)(Quaternion.Euler(0,0,tilt)*trail)*(sprout*Size);
                veins[i].Set(local,transform.InverseTransformPoint(basePoint+extension),.855f*sprout);
                if(!bone||bone.Locked)continue;
                float updated=Mathf.Min(1,grow+dt/(i==8?.79f:i%2==0?.845f:.973f));
                bone.Extend(updated);
                if(updated>=1){
                    Missing&=~(1<<i);returned++;
                    buds[i].Hide();veins[i].Hide();
                }
            }
        }
    }
}
