using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class Hammer : Wild, IPlasmaSurface
    {
        internal Brute host;
        internal int index;
        internal HingeJoint2D link;
        internal CapsuleCollider2D shape;
        internal float length,pad;
        internal bool loose;
        internal Rigidbody2D Body{get{return rb;}}
        internal Vector2 End{get{return transform.TransformPoint(0,-length*.5f,0);}}
        internal bool Locked{get{return !Mobile;}}
        internal bool Lost{get{return !phys||phys.isDisintegrated||!shape||!shape.enabled||!link||!link.connectedBody||!link.enabled||Overheated();}}
        internal void Build(Brute parent,int slot,Rigidbody2D pivot,Vector2 a,Vector2 b,Sprite image,float span,float width,float mass,int layer,float tint){
            host=parent;index=slot;length=span;
            SetUp(image,mass,width*.5f,0);
            art.sortingLayerID=parent.SkinLayer;art.sortingOrder=35+layer;
            art.color=new Color(tint,tint,tint,1);
            pad=slot<4?(slot%2==1?.154f:.119f):(slot%2==1?.127f:.09f);
            core.enabled=false;
            shape=gameObject.AddComponent<CapsuleCollider2D>();
            shape.size=new Vector2(width,span+pad*2);
            shape.sharedMaterial=core.sharedMaterial;
            phys.BakeColliderGridPoints();
            rb.angularDrag=5.94f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.gravityScale=pivot.gravityScale;
            rb.velocity=pivot.GetPointVelocity((a+b)*.5f);
            link=gameObject.AddComponent<HingeJoint2D>();
            link.autoConfigureConnectedAnchor=false;link.enableCollision=false;
            link.anchor=new Vector2(0,length*.5f);
            link.connectedBody=pivot;
            link.connectedAnchor=pivot.transform.InverseTransformPoint(a);
        }
        internal void Mirror(float axis,float direction){
            if(!rb||loose)return;
            var p=rb.position;
            p.x=2*axis-p.x;
            rb.position=p;rb.rotation=-rb.rotation;
            rb.angularVelocity=-rb.angularVelocity*.46f;
            rb.velocity=new Vector2(-rb.velocity.x*.46f,rb.velocity.y);
            if(link&&index%2==0){
                var pin=link.connectedAnchor;pin.x*=-1;link.connectedAnchor=pin;
            }
            art.flipX=direction<0;
        }
        internal void Point(float direction){art.flipX=direction<0;}
        internal void Effort(Vector2 a,Vector2 b,Vector2 delta,float amount,bool grounded){
            if(!Mobile||loose||dead||!host)return;
            var angle=Brute.Angle(a,b);
            float error=Mathf.DeltaAngle(rb.rotation,angle);
            float spin=Mathf.Clamp(error*678f-rb.angularVelocity*36.5f,-27000f,27000f);
            rb.AddTorque(rb.inertia*spin*Mathf.Deg2Rad*amount);
            Vector2 aim=(a+b)*.5f;
            Vector2 force=(aim-rb.position)*272f+(delta-rb.velocity)*18.6f;
            if(grounded)force-=Physics2D.gravity*rb.gravityScale*.81f;
            rb.AddForce(rb.mass*Vector2.ClampMagnitude(force*amount,97f*Size));
        }
        internal void Cut(bool free,float dir){
            if(loose)return;
            loose=true;
            if(free&&link){link.enabled=false;Destroy(link);}
            if(!free&&link){
                float r=link.jointAngle;
                link.limits=new JointAngleLimits2D{min=r-54,max=r+54};link.useLimits=true;
            }
            if(rb&&rb.bodyType==RigidbodyType2D.Dynamic){
                rb.angularDrag=2.78f;
                rb.velocity=Vector2.ClampMagnitude(rb.velocity,6.8f)+new Vector2(dir*1.7f,1.42f);
            }
            if(art)art.color*=new Color(.86f,.73f,.75f,1);
        }
        internal void Limp(){
            if(!rb||loose)return;
            dead=true;
            rb.angularDrag=2.34f;
            if(art)art.color*=new Color(.81f,.67f,.65f,1);
            if(link&&link.enabled){
                float r=link.jointAngle;
                link.limits=new JointAngleLimits2D{min=r-63,max=r+63};link.useLimits=true;
            }
        }
        public void Shot(Shot shot){if(host&&!loose)host.Impact(shot.point,shot.normal,shot.damage,index);}
        public void Stabbed(Stabbing blade){if(host&&!loose)host.Impact(blade.point,blade.normal,7,index);}
        private void OnCollisionEnter2D(Collision2D c){if(host&&!loose&&!dead)host.Contact(c,index);}
        private void OnCollisionStay2D(Collision2D c){if(host&&!loose&&!dead)host.Contact(c,index);}
        private void Start(){Organic();}
        private void FixedUpdate(){
            if(!host||!host.gameObject.activeInHierarchy){Destroy(gameObject);return;}
            if(!loose&&rb&&host.Chassis)rb.gravityScale=host.Chassis.gravityScale;
        }
    }
}
