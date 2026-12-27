using UnityEngine;
namespace ShadowHitchhiker
{
    internal abstract partial class HullCrawler
    {
        protected sealed class Grip
        {
            internal Vector2 at,local;
            internal Collider2D on;
            internal bool set,planted;
            internal float recover;
            internal void Open(){set=planted=false;recover=0;on=null;}
        }
        protected float stride;
        protected int planted;
        protected float effort;
        protected void BeginWalk(float desired,float length)
        {
            float pace=Mathf.Abs(Vector2.Dot(rb.velocity-platform,forward))/Size;
            float speed=Mathf.Abs(desired);
            float rate=Mathf.Lerp(speed,Mathf.Min(pace,2.8f),.47f);
            stride=Mathf.Repeat(stride+Time.fixedDeltaTime*(speed>.08f?Mathf.Clamp(rate/length,1.22f,4.91f):0),1);
            planted=0;effort=0;
        }
        protected Vector2 StepOn(Grip hand,float relativeX,float offset,float speed,float reach,float lift,float height)
        {
            float phase=Mathf.Repeat(stride+offset,1);
            bool moving=Mathf.Abs(speed)>.08f;
            bool wasPlanted=hand.planted;
            bool support=!moving||phase<.565f;
            float u=moving?Mathf.SmoothStep(0,1,(phase-.565f)/.435f):0;
            float side=moving?Mathf.Sign(speed):0;
            float span=reach*Size;
            float x=relativeX*Size;
            Vector2 center=rb.position+forward*x;
            bool reset=!hand.set||!hand.on||!hand.on.enabled||!hand.on.gameObject.activeInHierarchy;
            if(!reset){
                var p=(Vector2)hand.on.transform.TransformPoint(hand.local);
                var diff=p-center;
                if(Mathf.Abs(Vector2.Dot(diff,forward))>span*1.48f||Mathf.Abs(Vector2.Dot(diff,normal))>(height+.19f)*Size)reset=true;
                else if(support&&hand.planted)hand.at=p;
            }
            if(reset&&hand.planted)hand.recover=Time.time+.064f;
            if(Time.time<hand.recover){
                support=false;u=1f-(hand.recover-Time.time)*8f;
            }
            if(!support||reset||!hand.planted){
                float travel=support?(reset?.47f:1f):2*u-1;
                var probe=center+forward*(span*side*travel);
                RaycastHit2D best=new RaycastHit2D();
                float depth=(height+.293f)*Size;
                int n=Physics2D.RaycastNonAlloc(probe+normal*(.053f*Size),-normal,eyes.ray,depth);
                for(int i=0;i<n;i++){
                    RaycastHit2D h=eyes.ray[i];
                    if(!h.collider||h.collider.isTrigger||h.rigidbody==rb||h.distance<.001f||h.distance>depth||Vector2.Dot(h.normal,normal)<.61f)continue;
                    if(h.rigidbody&&(h.rigidbody.GetComponent<LimbBehaviour>()||h.rigidbody.GetComponent<Wild>()||
                        h.rigidbody.GetComponent<Hitchhiker>()||(h.rigidbody.bodyType==RigidbodyType2D.Dynamic&&
                        h.rigidbody.constraints!=RigidbodyConstraints2D.FreezeAll&&h.rigidbody.mass<.28f)))continue;
                    best=h;depth=h.distance;
                }
                hand.planted=support&&best.collider;
                hand.on=best.collider;hand.set=true;
                hand.at=best.collider?best.point:probe-normal*(height*Size);
                if(!support)hand.at+=normal*(lift*Size*Mathf.Sin(u*Mathf.PI));
                if(hand.on)hand.local=hand.on.transform.InverseTransformPoint(hand.at);
            }
            if(hand.planted){
                planted++;
                if(!wasPlanted&&moving&&Mathf.Abs(Vector2.Dot(rb.velocity-platform,forward))>.085f*Size){
                    if(this is Brute)sounds.Plant(phys,Cue.MassA,Cue.MassB,.152f);
                    else if(this is Hunter)sounds.Plant(phys,Cue.PaceA,Cue.PaceB,.122f);
                    else if(this is Leaper)sounds.Plant(phys,Cue.DragA,Cue.DragB,.127f);
                    else if(this is Lurker)sounds.Plant(phys,Cue.TapA,Cue.TapB,.101f);
                    else sounds.Plant(phys,Cue.ClickB,Cue.TapA,.174f);
                }
                effort+=moving?Mathf.Sin(Mathf.PI*Mathf.Clamp01(phase/.565f)):1;
            }
            return transform.InverseTransformPoint(hand.at);
        }
        protected void PullFrom(float speed,float height,float lean,Grip[] feet)
        {
            if(!floor||planted==0)return;
            float tug=Mathf.Clamp01(effort);
            Vector2 rel=rb.velocity-platform;
            float dx=speed*Size*(.63f+.51f*tug)-Vector2.Dot(rel,forward);
            float dy=Vector2.Dot(rel,normal);
            Vector2 g=Physics2D.gravity*rb.gravityScale;
            float pressure=(height*Size-distance)*224f-dy*20-Vector2.Dot(normal,g);
            float pull=dx*14f-Vector2.Dot(forward,g);
            Vector2 force=(normal*Mathf.Clamp(pressure,-37f,34f)+forward*Mathf.Clamp(pull,-27f,27f))*(rb.mass/planted);
            foreach(var foot in feet){
                if(!foot.planted||!foot.on)continue;
                rb.AddForceAtPosition(force,Vector2.Lerp(rb.position,foot.at,.30f));
                var baseBody=foot.on.attachedRigidbody;
                if(baseBody&&baseBody.bodyType==RigidbodyType2D.Dynamic&&baseBody.constraints!=RigidbodyConstraints2D.FreezeAll)
                    baseBody.AddForceAtPosition(-force,foot.at);
            }
            Balance(Mathf.Atan2(-normal.x,normal.y)*Mathf.Rad2Deg+lean,589);
        }
    }
}
