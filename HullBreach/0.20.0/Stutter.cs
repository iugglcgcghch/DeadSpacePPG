using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class Stutter : MonoBehaviour
    {
        private static int count;
        private float ends;
        private Rigidbody2D[] parts;
        private Segment glint;
        private void Awake(){count++;}
        private void OnDestroy(){count--;if(glint!=null&&glint.sprite)Destroy(glint.sprite.gameObject);}
        internal static bool Active(PersonBehaviour p){return count>0&&p&&p.GetComponent<Stutter>();}
        private void FixedUpdate(){
            if(Time.time>=ends||parts==null){Destroy(this);return;}
            float scale=Mathf.Min(1,(ends-Time.time)*3);
            foreach(var body in parts){
                if(!body||!body.simulated||body.bodyType!=RigidbodyType2D.Dynamic||body.constraints==RigidbodyConstraints2D.FreezeAll)continue;
                Vector2 v=body.velocity;
                body.AddForce(-body.mass*scale*Vector2.ClampMagnitude(new Vector2(23f*v.x,5f*v.y),123f));
                body.AddTorque(-body.inertia*scale*Mathf.Deg2Rad*14f*body.angularVelocity);
            }
            if(glint!=null&&glint.sprite){
                float u=Time.time*16f;
                float x=.093f*Mathf.Sin(u);
                glint.Set(new Vector2(x-.105f,.04f),new Vector2(x+.092f,-.106f),scale*(.81f+.29f*Mathf.Cos(u)));
            }
        }
        internal static int Trigger(Vector2 center,float size,SpriteRenderer source){
            int total=0;
            var pulse=new GameObject("Capacitor discharge");
            pulse.AddComponent<Optout>();
            pulse.transform.position=center;
            var shock=pulse.AddComponent<Discharge>();
            shock.Spawn(source,size*3.46f);
            var contact=Physics2D.OverlapCircleAll(center,size*3.46f);
            foreach(var col in contact){
                if(!col||col.isTrigger||!col.attachedRigidbody)continue;
                Rigidbody2D r=col.attachedRigidbody;
                var limb=r.GetComponent<LimbBehaviour>();
                var host=limb?limb.Person:null;
                if(host){
                    if(Lifecycle.Free(host.GetInstanceID())||limb.IsDismembered)continue;
                }else if(!r.GetComponent<Wild>()&&!r.GetComponent<Hitchhiker>())continue;
                GameObject g=host?host.gameObject:r.gameObject;
                var slowdown=g.GetComponent<Stutter>();
                if(slowdown){slowdown.ends=Time.time+1.925f;continue;}
                var chest=host?Senses.Part(host,"UpperBody"):null;
                var focus=chest?chest.transform:r.transform;
                var art=focus.GetComponent<SpriteRenderer>();
                slowdown=g.AddComponent<Stutter>();
                slowdown.ends=Time.time+1.925f;
                slowdown.parts=host?host.GetComponentsInChildren<Rigidbody2D>():new Rigidbody2D[]{r};
                if(art)slowdown.glint=new Segment(focus,Twitcher.Spark,art,22,1);
                total++;
            }
            return total;
        }
    }
    [SkipSerialisation]
    internal sealed class Discharge : MonoBehaviour
    {
        private readonly Segment[] flashes=new Segment[23];
        private float age,radius;
        internal void Spawn(SpriteRenderer source,float reach){
            radius=reach;
            for(int i=0;i<flashes.Length;i++)flashes[i]=new Segment(transform,Twitcher.Spark,source,26,1);
        }
        private void FixedUpdate(){
            age+=Time.fixedDeltaTime;
            if(age>.363f){Destroy(gameObject);return;}
            float t=age/.363f;
            float r=radius*t*(2-t),width=.914f*(1-t*t);
            const float arc=6.2831853f/23f;
            for(int i=0;i<flashes.Length;i++){
                float a=i*arc+.09f*t,b=a+arc*(.93f-.25f*(i%3));
                flashes[i].Set(new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r,new Vector2(Mathf.Cos(b),Mathf.Sin(b))*r,width);
            }
        }
    }
}
