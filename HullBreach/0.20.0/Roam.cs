using UnityEngine;
namespace ShadowHitchhiker
{
    internal struct Roam
    {
        private float phase,wait,pathTime,check,watch,way,pace;
        private bool started,reverse;
        private int runs;
        private Vector2 at;
        private static readonly RaycastHit2D[] probe=new RaycastHit2D[40];
        internal bool Walking{get{return pathTime>0;}}
        private float Next(){phase=Mathf.Repeat(phase+.381966f,1f);return phase;}
        internal void Stop(){
            if(!started)return;
            pathTime=0;wait=1.63f+phase*1.31f;way=0;runs=0;reverse=false;
        }
        private static bool Solid(RaycastHit2D h,Rigidbody2D actor){
            if(!h.collider||h.collider.isTrigger)return false;
            var b=h.rigidbody;
            if(!b)return true;
            if(b==actor||b.GetComponent<LimbBehaviour>()||b.GetComponent<Wild>()||b.GetComponent<Hitchhiker>())return false;
            return b.bodyType!=RigidbodyType2D.Dynamic||b.constraints==RigidbodyConstraints2D.FreezeAll||b.mass>.38f;
        }
        internal static float Clearance(Rigidbody2D actor,Vector2 to,float length){
            int n=Physics2D.RaycastNonAlloc(actor.position,to,probe,length);
            for(int j=0;j<n;j++)if(Solid(probe[j],actor))length=Mathf.Min(length,probe[j].distance);
            return length;
        }
        private static bool Safe(Rigidbody2D actor,Vector2 up,float size,float height,float lead,float dir,float bladeReach){
            var f=new Vector2(up.y,-up.x)*dir;
            var baseAt=actor.position-up*height;
            var toe=baseAt+up*(.20f*size);
            int n=Physics2D.RaycastNonAlloc(toe,f,probe,lead*size);
            for(int j=0;j<n;j++)if(Solid(probe[j],actor))return false;
            if(height>.38f*size){
                n=Physics2D.RaycastNonAlloc(actor.position,f,probe,lead*size);
                for(int j=0;j<n;j++)if(Solid(probe[j],actor))return false;
            }
            if(bladeReach>0){
                float reach=bladeReach*size;
                if(Clearance(actor,f,reach)<reach)return false;
                n=Physics2D.RaycastNonAlloc(actor.position+up*(.92f*size),f,probe,reach);
                for(int j=0;j<n;j++)if(Solid(probe[j],actor))return false;
            }
            for(int i=0;i<2;i++){
                var pos=toe+f*(lead*size*(i==0?1:.52f));
                n=Physics2D.RaycastNonAlloc(pos,-up,probe,.46f*size);
                bool ok=false;
                for(int k=0;k<n;k++){
                    var hit=probe[k];
                    if(hit.distance>.018f*size&&Vector2.Dot(hit.normal,up)>.61f&&Solid(hit,actor)){ok=true;break;}
                }
                if(!ok)return false;
            }
            return true;
        }
        internal float Step(PhysicalBehaviour p,float face,Vector2 up,float scale,float height,float lead,float speed,float bladeReach=0f){
            if(!p||!p.rigidbody||p.beingHeldByGripper||p.isDisintegrated||p.Temperature< -25f){Stop();return 0;}
            var r=p.rigidbody;
            if(!r.simulated||r.bodyType!=RigidbodyType2D.Dynamic||
                (r.constraints&RigidbodyConstraints2D.FreezePositionX)!=0){Stop();return 0;}
            float dt=Time.fixedDeltaTime;
            if(!started){
                started=true;phase=Mathf.Repeat((p.GetInstanceID()&255)*.618034f,1);
                wait=2.98f+phase*1.34f;
            }
            if(wait>0){wait-=dt;return 0;}
            if(pathTime<=0){
                if(way==0)way=reverse?-face:face;
                watch=1.06f;at=r.position;check=0;
                pathTime=2.96f+Next()*2.73f;pace=.87f+Next()*.25f;
            }
            pathTime-=dt;check-=dt;watch-=dt;
            if(pathTime<=0){
                runs++;
                reverse=runs>=2||Next()<.39f;
                if(reverse)runs=0;
                wait=2.07f+Next()*1.74f;way=0;return 0;
            }
            if(check<=0){
                check=.106f+phase*.033f;
                bool stuck=watch<=0&&(r.position-at).sqrMagnitude<.0064f*scale*scale;
                if(watch<=0){watch=.91f;at=r.position;}
                if(stuck||!Safe(r,up,scale,height,lead,way,bladeReach)){
                    way=-way;pathTime=0;runs=0;
                    wait=Safe(r,up,scale,height,lead,way,bladeReach)?.31f:.91f+Next();
                    return 0;
                }
            }
            return way*speed*pace;
        }
    }

    internal sealed partial class Puppet
    {
        private Roam walk;
        private float Wander(int anchor,bool free,float width,float rate){
            var part=parts[anchor];
            if(free&&settle>0)return 0;
            if(!free||!part||part.Frozen||activeArm!=0||wanting>0||Stutter.Active(person)){
                walk.Stop();return 0;
            }
            float desired=walk.Step(part.PhysicalBehaviour,facing,Vector2.up,size,rb[anchor].position.y-floor,width,rate,Armoured?1.56f:0f);
            if(desired*facing>=0)return desired;
            if(Time.fixedTime-turnedAt>.55f&&Pivot(anchor)){
                turnedAt=Time.fixedTime;settle=.155f;look=false;
            }
            return 0;
        }
    }
}
