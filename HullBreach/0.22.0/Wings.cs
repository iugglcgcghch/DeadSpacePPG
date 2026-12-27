using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Infector : IPlasmaSurface
    {
        private readonly SpriteRenderer[] wing=new SpriteRenderer[2];
        private readonly bool[] intact={true,true};
        private readonly Segment[] probe=new Segment[9];
        private readonly CircleCollider2D[] elbows=new CircleCollider2D[2],barbs=new CircleCollider2D[3];
        private float wingTime,wrap,extension;
        private void Build()
        {
            for(int i=0;i<2;i++){
                wing[i]=Tissue.Layer(transform,sails[1],art,i==1?2:-2,"Wing");
                wing[i].color=i==1?Color.white:new Color(.79f,.75f,.81f);
                elbows[i]=Circle(i==0?-.285f:.285f,.16f,.103f);
            }
            for(int i=0;i<probe.Length;i++)
                probe[i]=new Segment(transform,i==8?beak:Tissue.Lingual,art,4,1);
            for(int i=0;i<3;i++)barbs[i]=Circle(.3f,.0f,.059f);
            DrawWings();
        }
        private void DrawWings()
        {
            float dt=Time.fixedDeltaTime;
            float rate=dead?0:chain.Attached?3.1f:aim?9.45f:roam.Walking?7.37f:2.51f;
            wingTime+=rate*dt;
            if((aim||roam.Walking)&&!dead&&!disabled&&!chain.Attached&&Mobile&&
               Mathf.Repeat(wingTime,6.283185f)<rate*dt)
                sounds.Plant(phys,Cue.Fold,Cue.Fold,.26f);
            float front=Side;
            float sink=dead?Tissue.Ease(0,.42f,Time.time-deathTime):0;
            float closed=chain.Attached?Tissue.Ease(0,.71f,latch):0;
            wrap=Mathf.MoveTowards(wrap,closed,dt*3.38f);
            for(int i=0;i<2;i++){
                if(!intact[i]||!wing[i])continue;
                float sign=i==0?front:-front;
                float wave=Mathf.Sin(wingTime+i*2.91f);
                float movement=(aim?.9f:roam.Walking?.612f:.31f)*(1-wrap);
                float phase=.86f+movement*(1+wave)+wrap*4.88f;
                int frame=Mathf.Clamp(Mathf.RoundToInt(phase),0,6);
                var sr=wing[i];
                sr.enabled=true;sr.sprite=sails[frame];
                float twist=movement*12.2f*wave+1.6f-wrap*28.7f-31*sink;
                float r=twist*Mathf.Deg2Rad;
                float reach=.361f;
                Vector2 root=new Vector2(sign*.059f,-.014f-.027f*wrap);
                Vector2 centre=root+new Vector2(sign*(reach*Mathf.Cos(r)-.029f*Mathf.Sin(r)),reach*Mathf.Sin(r)+.029f*Mathf.Cos(r));
                sr.transform.localPosition=centre;
                sr.transform.localScale=new Vector3(sign,1-.36f*sink,1);
                sr.transform.localRotation=Quaternion.Euler(0,0,sign*twist);
                float v=(40-frame*2.66f)*.0088f;
                float height=(29+frame*.82f)*.0088f;
                elbows[i].offset=root+new Vector2(sign*(v*Mathf.Cos(r)-height*Mathf.Sin(r)),v*Mathf.Sin(r)+height*Mathf.Cos(r));
                if(dead)sr.color=art.color;
            }
            if(disabled)return;
            float t=wingTime;
            float push=chain.Attached?Tissue.Ease(.28f,.86f,latch):0;
            if(wrestling&&pierced)push=1-.57f*Mathf.Max(0,Mathf.Sin((strike-latch)*3.07f));
            extension=Mathf.MoveTowards(extension,push,dt*5.3f);
            var a=new Vector2(.159f*front,-.026f);
            var b=new Vector2(.339f*front,-.009f+.071f*Mathf.Sin(2.1f*t)-sink*.13f);
            var c=new Vector2(.55f*front,.109f+.051f*Mathf.Cos(1.42f*t)-sink*.23f);
            var d=new Vector2(.561f*front,-.133f+.05f*Mathf.Sin(t)-sink*.118f);
            if(skull&&chain.Attached){
                Vector2 point=transform.InverseTransformPoint(skull.transform.position);
                var bulge=new Vector2(.176f*front,.104f);
                b=Vector2.Lerp(b,a+bulge,extension);
                c=Vector2.Lerp(c,point+bulge+new Vector2(.02f*front,.04f*Mathf.Sin(12*t)),extension);
                d=Vector2.Lerp(d,point,extension);
            }
            Vector2 prev=a;
            for(int i=0;i<9;i++){
                float u=i<8?(i+1)*.09125f:1;
                Vector2 end=Tissue.Curve(a,b,c,d,u);
                probe[i].Set(prev,end,i==8?1.03f:.89f-.37f*u);
                if(i==1||i==5||i==8)barbs[i==1?0:i==5?1:2].offset=Vector2.Lerp(prev,end,.47f);
                if(dead)probe[i].sprite.color=art.color;
                prev=end;
            }
        }
        private void Die()
        {
            if(dead)return;
            if((Scars&16)==0)Vox.At(phys,Cue.Fade);Scars|=16;Separate(false);Crumple();
            foreach(var c in elbows)c.enabled=false;
            foreach(var c in barbs)c.enabled=false;
        }
        private void SeverWing(int i){
            Scars|=1<<i;
            intact[i]=false;wing[i].enabled=false;elbows[i].enabled=false;
        }
        private void SeverProbe(){
            Scars|=4;disabled=true;
            foreach(var c in barbs)c.enabled=false;
            foreach(var strand in probe)strand.Hide();
        }
        private float recoverShot;
        private void Break(Vector2 hit)
        {
            if(dead)return;
            Vector2 place=transform.InverseTransformPoint(hit);
            float best=(place-core.offset).magnitude-core.radius;
            int index=-1;
            for(int i=0;i<2;i++)if(intact[i]){
                float distance=(place-elbows[i].offset).magnitude-elbows[i].radius;
                if(distance<best){index=i;best=distance;}
            }
            for(int j=0;j<barbs.Length;j++)if(!disabled){
                float distance=(place-barbs[j].offset).magnitude-barbs[j].radius;
                if(distance<best){index=2;best=distance;}
            }
            if(index==2){
                FallAway.Cast(probe[8].sprite,rb,.014f,14,false);
                SeverProbe();
                Separate(true);return;
            }
            if(index>=0){
                FallAway.Cast(wing[index],rb,.047f,18,false);
                SeverWing(index);
                if(!intact[0]&&!intact[1])Die();else Separate(true);
                return;
            }
            Scars|=8;
            if(++wounds>=2)Die();else Separate(true);
        }
        public void Shot(Shot s){
            if(Time.time<recoverShot)return;
            recoverShot=Time.time+.034f;
            Break(s.point);
        }
        public void Stabbed(Stabbing s){Break(s.point);}
    }
}
