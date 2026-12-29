using UnityEngine;
namespace ShadowHitchhiker
{
    internal abstract partial class HullCrawler : Wild
    {
        protected Vector2 normal=Vector2.up;
        protected Vector2 forward {get{return new Vector2(normal.y,-normal.x);}}
        protected Collider2D floor;
        private float distance;
        protected float SupportGap{get{return distance;}}
        private Vector2 platform;
        private float turnUntil;
        private bool firstPose=true;
        private static readonly Vector2[] scanDirs={Vector2.down,Vector2.up,Vector2.right,Vector2.left};
        protected static void Spawn<T>(string name,string description,string thumb) where T:Wild
        {
            ModAPI.Register(new SpawnableModification{
                OriginalItem=ModAPI.FindSpawnable("Bowling Ball"),NameOverride=name,
                DescriptionOverride=description,CategoryOverride=Mod.ShelfCategory,
                ThumbnailOverride=ModAPI.LoadSprite(thumb,2,true),
                BeforeSpawn=Build<T>,AfterSpawn=Build<T>
            });
        }
        private static void Build<T>(GameObject o) where T:Wild
        {if(!o.GetComponent<T>())o.AddComponent<T>();}
        private bool Probe(Vector2 way,float range,ref RaycastHit2D chosen)
        {
            float closest=range*Size;bool found=false;
            int n=Physics2D.RaycastNonAlloc(rb.position,way,eyes.ray,closest);
            for(int i=0;i<n;i++){
                var hit=eyes.ray[i];var c=hit.collider;var body=hit.rigidbody;
                if(!c||c.isTrigger||!c.enabled||body==rb||hit.distance<.007f||hit.distance>=closest)continue;
                if(body && (body.GetComponent<LimbBehaviour>()||body.GetComponent<Wild>()||body.GetComponent<Hitchhiker>()||
                   (body.bodyType==RigidbodyType2D.Dynamic && body.constraints!=RigidbodyConstraints2D.FreezeAll && body.mass<.28f)))continue;
                if(Vector2.Dot(hit.normal,way)>-.54f)continue;
                chosen=hit;found=true;closest=hit.distance;
            }
            return found;
        }
        protected bool AttachSurface(bool climb,bool seekCorner,float reach)
        {
            float range=reach;
            RaycastHit2D picked=new RaycastHit2D();
            bool found=Probe(-normal,range,ref picked);
            if(seekCorner&&climb&&found&&Time.time>=turnUntil){
                var wall=new RaycastHit2D();
                if(Probe(forward*face,range+.13f,ref wall)&&Vector2.Dot(wall.normal,picked.normal)<.3f){
                    turnUntil=Time.time+.37f;
                    picked=wall;
                }
            }
            if(!found&&climb){
                for(int i=0;i<scanDirs.Length;i++){
                    if(Probe(scanDirs[i],range,ref picked)){found=true;range=picked.distance/Size;}
                }
            }
            floor=found?picked.collider:null;
            if(!found){firstPose=false;normal=Vector2.up;return false;}
            normal=picked.normal;
            if(firstPose&&Vector2.Dot(normal,transform.up)<.36f){
                rb.rotation=Mathf.Atan2(-normal.x,normal.y)*Mathf.Rad2Deg;
                rb.angularVelocity=0;
            }
            firstPose=false;
            distance=picked.distance;
            platform=picked.rigidbody?picked.rigidbody.GetPointVelocity(picked.point):Vector2.zero;
            return true;
        }
        protected float Stroll(bool free,float reach,float speed)
        {
            if(!free||!floor){roam.Stop();return 0;}
            return roam.Step(phys,face,normal,Size,SupportGap,reach,speed);
        }
        protected void Follow(float speed,float height,float tilt)
        {
            if(!floor)return;
            var rel=rb.velocity-platform;
            float side=Vector2.Dot(forward,rel),up=Vector2.Dot(normal,rel);
            var g=Physics2D.gravity*rb.gravityScale;
            float stick=(height*Size-distance)*183f-up*20f-Vector2.Dot(normal,g);
            float seek=(speed*Size-side)*11.2f-Vector2.Dot(forward,g);
            rb.AddForce(rb.mass*(normal*Mathf.Clamp(stick,-39,35)+forward*Mathf.Clamp(seek,-31,31)));
            Balance(Mathf.Atan2(-normal.x,normal.y)*Mathf.Rad2Deg+tilt,653);
        }
        protected void AimSurface(Vector2 point)
        {
            float dx=Vector2.Dot(point-rb.position,forward);
            if(Mathf.Abs(dx)>.16f*Size)face=Mathf.Sign(dx);
            art.flipX=Side<0;
        }
        protected Vector2 Ballistic(Vector2 position,float seconds)
        {
            return (position-rb.position)/seconds-Physics2D.gravity*rb.gravityScale*(.5f*seconds);
        }
    }
}
