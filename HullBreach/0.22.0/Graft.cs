using UnityEngine;

namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class Graft : Wild, IPlasmaSurface
    {
        internal Hunter owner;
        internal HingeJoint2D joint;
        internal Collider2D surface;
        internal int id;
        internal float growth;
        internal Rigidbody2D Body {get{return rb;}}
        internal bool Shed {get{return detached;}}
        internal bool Locked {get{return !Mobile;}}
        internal bool Lost {get{return !phys||phys.isDisintegrated||!joint||!joint.enabled||!joint.connectedBody||
            !surface||!surface.enabled||!rb||!rb.simulated||!gameObject.activeInHierarchy||phys.BurnProgress>.8f||phys.Temperature>478;}}
        internal Vector2 End {get{return transform.TransformPoint(0,-length*.5f,0);}}
        private float scale,length,weight,tint,until;
        private bool detached;
        private Color warm;
        private Outline blade;
        internal void Bind(Hunter host,int slot,Rigidbody2D parent,Vector2 start,Sprite skin,float span,
                           float width,float padding,float mass,int layer,float shade,float spread,float direction,float progress){
            owner=host;id=slot;scale=spread;length=span;weight=mass;tint=shade;
            SetUp(skin,mass,width*.5f,0);
            phys.SpawnSpawnParticles=false;
            art.sortingLayerID=host.Order;art.sortingOrder=35+layer;
            core.enabled=false;
            if(id==1||id==3){
                blade=new Outline(art,new int[]{15,15,25,4,40,6,46,25,47,48,42,70,28,106,8,132,23,94,30,64,30,40,18,30});
                surface=gameObject.GetComponent<PolygonCollider2D>();
            }else{
                var edge=gameObject.AddComponent<CapsuleCollider2D>();
                edge.size=new Vector2(width,span+padding*2);
                if(id==8)edge.offset=new Vector2(direction*.029f,.036f);
                edge.sharedMaterial=core.sharedMaterial;
                surface=edge;
            }
            rb.angularDrag=5.63f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.gravityScale=parent.gravityScale;
            joint=gameObject.AddComponent<HingeJoint2D>();
            joint.autoConfigureConnectedAnchor=false;joint.enableCollision=false;
            joint.connectedBody=parent;
            joint.connectedAnchor=parent.transform.InverseTransformPoint(start);
            joint.anchor=slot==8?new Vector2(-direction*.149f,-.174f):new Vector2(0,length*.5f);
            Orient(direction);Extend(progress);
            var offset=(Vector2)transform.TransformVector(joint.anchor);
            rb.position=start-offset;
            transform.position=rb.position;
            rb.velocity=parent.GetPointVelocity(rb.position);
            phys.BakeColliderGridPoints();
        }
        private void Start(){Organic();}
        private void Orient(float sign){
            art.flipX=sign<0;
            if(blade!=null)blade.Face(art.flipX);
            if(id==8)surface.offset=new Vector2(sign*.029f,.036f);
        }
        internal void Extend(float amount){
            growth=amount;
            float g=Tissue.Ease(0,1,amount);
            float along=.148f+.852f*g;
            float wide=Mathf.Lerp(.29f,1f,Mathf.Sqrt(g));
            transform.localScale=new Vector3(wide*scale,along*scale,1);
            rb.mass=weight*Mathf.Lerp(.17f,1f,g);
            art.color=warm=Color.Lerp(new Color(1.45f,.46f,.39f),Color.white,Tissue.Ease(.21f,.96f,g))*new Color(tint,tint,tint,1);
            if(joint){Vector2 pin=joint.anchor;joint.anchor=pin;}
            if(amount>=1)phys.BakeColliderGridPoints();
        }
        internal void Chill(bool cold){
            if(art&&!detached&&!dead)art.color=cold?Color.Lerp(warm,new Color(.46f,.89f,1.51f),.84f):warm;
        }
        internal void Mirror(float axis,float direction){
            if(!rb||detached)return;
            var p=rb.position;p.x=2*axis-p.x;rb.position=p;
            rb.rotation=-rb.rotation;
            transform.SetPositionAndRotation(p,Quaternion.Euler(0,0,rb.rotation));
            rb.angularVelocity*=-.4f;
            rb.velocity=new Vector2(-rb.velocity.x*.52f,rb.velocity.y);
            if(joint&&(id&1)==0){
                var pin=joint.connectedAnchor;pin.x*=-1;joint.connectedAnchor=pin;
                if(id==8)joint.anchor=new Vector2(-direction*.149f,-.174f);
            }
            Orient(direction);
        }
        internal void Aim(float angle,Vector2 start,Vector2 velocity,float gain){
            if(detached||dead||!Mobile||!joint)return;
            float error=Mathf.DeltaAngle(rb.rotation,angle);
            float acceleration=Mathf.Clamp(error*792f-rb.angularVelocity*37.7f,-36200f,36200f);
            rb.AddTorque(rb.inertia*acceleration*Mathf.Deg2Rad*gain);
            Vector2 anchor=joint.anchor;
            Vector2 v=Vector2.Scale(anchor,transform.localScale);
            var target=start-(Vector2)(Quaternion.Euler(0,0,angle)*v);
            var force=(target-rb.position)*284f+(velocity-rb.velocity)*18-Physics2D.gravity*rb.gravityScale*.81f;
            rb.AddForce(rb.mass*Vector2.ClampMagnitude(force*gain,104f*scale));
        }
        internal void Release(bool atJoint,float dir){
            if(detached)return;
            detached=true;until=Time.time+11.5f;
            if(joint&&atJoint){joint.enabled=false;Destroy(joint);}
            Limp();
            if(rb&&Mobile){
                rb.velocity=Vector2.ClampMagnitude(rb.velocity,6.4f)+new Vector2(dir*2.13f,1.75f);
                rb.angularVelocity=dir*187f;
            }
        }
        internal void Limp(){
            dead=true;
            if(rb)rb.angularDrag=2.49f;
            if(art)art.color*=new Color(.72f,.61f,.66f,1f);
            if(joint&&joint.enabled){
                float a=joint.jointAngle;
                float slack=detached?62f:112f;
                joint.limits=new JointAngleLimits2D{min=a-slack,max=a+slack};
                joint.useLimits=true;
            }
        }
        public void Shot(Shot s){if(!dead&&owner&&s.damage>0)owner.Wound(id,s.damage);}
        public void Stabbed(Stabbing s){if(!dead&&owner)owner.Wound(id,12f);}
        private void OnCollisionEnter2D(Collision2D c){
            if(!dead&&owner){
                owner.Contact(c,id);
                var other=c.rigidbody;
                if(c.relativeVelocity.sqrMagnitude>484&&!owner.Owns(other)&&
                   (!other||!other.GetComponent<LimbBehaviour>()))owner.Wound(id,38);
            }
        }
        private void OnCollisionStay2D(Collision2D c){if(!dead&&owner)owner.Contact(c,id);}
        private void FixedUpdate(){
            if(!owner||!owner.gameObject.activeInHierarchy||detached&&Time.time>=until){Destroy(gameObject);return;}
            if(!detached&&rb&&owner.Body)rb.gravityScale=owner.Body.gravityScale;
        }
    }
}
