using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed partial class CleftPart : Wild,IPlasmaSurface
    {
        internal Exploder host;
        internal int index;
        internal HingeJoint2D link;
        internal CapsuleCollider2D skin;
        internal Rigidbody2D Body{get{return rb;}}
        internal bool Locked{get{return !Mobile;}}
        internal bool Lost{get{return !phys||phys.isDisintegrated||!skin||!skin.enabled||!link||!link.enabled||!link.connectedBody;}}
        internal bool loose;
        internal float pad;
        float span,armedAt,restoreAt,trauma;
        bool spent,due,needsRestore;
        LightSprite glow;
        internal void Build(Exploder parent,int n,Sprite tex,Rigidbody2D pivot,Vector2 at,float len,float width,float weight,int z,int depth,float dir){
            host=parent;index=n;span=len;
            SetUp(tex,weight,width*.5f,0);
            art.sortingLayerID=z;art.sortingOrder=35+depth;art.flipX=dir<0;
            pad=n==5?.105f:n==3?.091f:n==4?.046f:.067f;
            core.enabled=false;
            skin=gameObject.AddComponent<CapsuleCollider2D>();
            skin.size=new Vector2(width,span+2f*pad);
            if(n==5){
                skin.offset=new Vector2(0,-.043f);
                glow=ModAPI.CreateLight(transform,new Color(1,.414f,.07f),.68f,.62f);
                if(glow)glow.transform.localPosition=new Vector3(0,-.134f,0);
            }
            skin.sharedMaterial=core.sharedMaterial;
            phys.BakeColliderGridPoints();
            rb.angularDrag=n==5?3.4f:4.62f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.gravityScale=pivot.gravityScale;
            rb.velocity=pivot.GetPointVelocity(rb.position);
            link=gameObject.AddComponent<HingeJoint2D>();
            link.autoConfigureConnectedAnchor=false;
            link.enableCollision=false;
            link.anchor=new Vector2(0,len*.5f);
            link.connectedBody=pivot;
            link.connectedAnchor=pivot.transform.InverseTransformPoint(at);
            armedAt=Time.time+.57f;
        }
        void Start(){Organic();}
        internal void Ignore(Collider2D other,bool value){
            if(skin&&skin.enabled&&other&&other.enabled&&other!=skin)Physics2D.IgnoreCollision(skin,other,value);
        }
        internal void Mirror(float x,float dir){
            if(loose||!rb)return;
            rb.position=new Vector2(2*x-rb.position.x,rb.position.y);
            rb.rotation=-rb.rotation;rb.angularVelocity*=-.4f;
            rb.velocity=new Vector2(-rb.velocity.x*.4f,rb.velocity.y);
            if(link&&index%2==0){
                var a=link.connectedAnchor;a.x=-a.x;link.connectedAnchor=a;
            }
            art.flipX=dir<0;
        }
        internal void Steer(Vector2 a,Vector2 b,Vector2 motion,float effort,bool grounded){
            if(dead||loose||!Mobile||!host)return;
            var goal=Brute.Angle(a,b);
            float error=Mathf.DeltaAngle(rb.rotation,goal);
            var torq=Mathf.Clamp(error*690f-rb.angularVelocity*36.2f,-34500f,34500f);
            rb.AddTorque(rb.inertia*torq*Mathf.Deg2Rad*effort);
            var centre=(a+b)*.5f;
            Vector2 force=(centre-rb.position)*318f+(motion-rb.velocity)*19.8f;
            if(grounded)force-=Physics2D.gravity*rb.gravityScale*.87f;
            rb.AddForce(rb.mass*Vector2.ClampMagnitude(force*effort,(index>=4?162f:96f)*Size));
        }
        internal void Sever(bool detach){
            if(loose)return;
            loose=true;
            if(detach&&link){link.enabled=false;Destroy(link);}
            if(!rb)return;
            rb.angularDrag=2.17f;
            if(index==5){
                armedAt=Time.time+.42f;restoreAt=Time.time+.22f;needsRestore=true;
                if(rb.bodyType==RigidbodyType2D.Dynamic){
                    rb.velocity=Vector2.ClampMagnitude(rb.velocity,2.18f);
                    rb.angularVelocity=Mathf.Clamp(rb.angularVelocity,-82f,82f);
                }
            }else if(art)art.color=new Color(.78f,.62f,.61f);
        }
        internal void Limp(){
            if(!rb||loose)return;
            dead=true;rb.angularDrag=2.21f;
            if(index!=5&&art)art.color=new Color(.83f,.72f,.68f);
            if(link&&link.enabled){
                float a=link.jointAngle;
                link.limits=new JointAngleLimits2D{min=a-68,max=a+68};link.useLimits=true;
            }
        }
        internal void Prime(){if(index==5&&!spent)due=true;}
        void Strike(float power){
            if(index==5){Prime();return;}
            if(loose||!host)return;
            trauma+=Mathf.Max(power,1f);
            if(trauma>=(index==4?6f:23f))host.Amputate(index);
            else host.Stagger();
        }
        public void Shot(Shot q){Strike(q.damage);}
        public void Stabbed(Stabbing q){Strike(9);}
        public void Slice(){Strike(89);}
        public void Break(Vector2 force){Strike(54);}
        void Contact(Collision2D c,bool fresh){
            if(!c.collider||c.collider.isTrigger||!host&&index!=5||spent)return;
            if(!loose&&host&&host.Owns(c.rigidbody))return;
            if(index==5){
                if(loose){
                    if(fresh&&Time.time>=armedAt&&c.relativeVelocity.sqrMagnitude>=49f*Size*Size)Prime();
                }else if(host&&host.Hammering&&host.ForwardOf(rb.position))Prime();
            }else if(!loose&&!dead&&host){
                if(index>=1&&index<=3)host.Support(index,c);
                if(fresh&&Time.time>armedAt&&c.relativeVelocity.magnitude>18.2f*Size)Strike(15);
            }
        }
        void OnCollisionEnter2D(Collision2D c){Contact(c,true);}
        void OnCollisionStay2D(Collision2D c){Contact(c,false);}
        void FixedUpdate(){
            if(!rb||!phys||phys.isDisintegrated)return;
            if(!host||!host.gameObject.activeInHierarchy){
                if(index!=5||!loose){Destroy(gameObject);return;}
                host=null;
            }
            if(!loose&&host&&host.Chassis)rb.gravityScale=host.Chassis.gravityScale;
            if(index!=5){
                if(!loose&&host&&Overheated())host.Amputate(index);
                return;
            }
            if(needsRestore&&Time.time>=restoreAt){
                needsRestore=false;if(host)host.RestoreContacts(this);
            }
            if(glow){
                float heat=host&&!loose?host.Warning:0;
                glow.Brightness=.64f+heat*1.72f+(.091f+heat*.19f)*Mathf.Sin(Time.time*(5.12f+heat*18));
            }
            if(due||Overheated())Burst();
        }
    }
}
