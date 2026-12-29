using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class CleftPart
    {
        bool Covered(Vector2 origin,Vector2 end,Rigidbody2D dest){
            Vector2 v=end-origin;
            if(v.sqrMagnitude<.0004f)return false;
            int n=Physics2D.RaycastNonAlloc(origin,v.normalized,eyes.ray,v.magnitude);
            for(int i=0;i<n;i++){
                var q=eyes.ray[i];
                if(!q.collider||q.collider.isTrigger)continue;
                var target=q.rigidbody;
                if(!target)return true;
                if(target==dest||target==rb||target.GetComponent<LimbBehaviour>()||target.GetComponent<Wild>())continue;
                var h=target.GetComponent<PhysicalBehaviour>();
                if(h&&(h.beingHeldByGripper||h.isDisintegrated))continue;
                return true;
            }
            return false;
        }
        static LimbBehaviour Branch(LimbBehaviour limb){
            for(int i=0;i<4&&limb.Joint&&limb.Joint.enabled&&limb.Joint.connectedBody;i++){
                var next=limb.Joint.connectedBody.GetComponent<LimbBehaviour>();
                if(!next||next.Person!=limb.Person||next.RoughClassification!=limb.RoughClassification)break;
                limb=next;
            }
            return limb;
        }
        struct Tear{
            internal LimbBehaviour limb,branch;
            internal float distance;
        }
        void FindTear(Tear[] hits,ref int count,LimbBehaviour l,Vector2 at,float size,float range){
            if(range>1.48f||l.IsAndroid||!Senses.Solid(l)||!l.Joint||!l.Joint.enabled||!l.Joint.connectedBody)return;
            if(l.RoughClassification!=LimbBehaviour.BodyPart.Arms&&l.RoughClassification!=LimbBehaviour.BodyPart.Legs)return;
            var parent=l.Joint.connectedBody.GetComponent<LimbBehaviour>();
            if(!parent||parent.Frozen||parent.ImmuneToDamage||parent.Person!=l.Person)return;
            Vector2 joint=l.transform.TransformPoint(l.Joint.anchor);
            float d=Vector2.Distance(at,joint)/size;
            if(d>1.54f||Covered(at,joint,l.PhysicalBehaviour.rigidbody))return;
            float score=.4f*range+.6f*d;
            var root=Branch(l);
            int slot=0;
            while(slot<count&&hits[slot].branch!=root)slot++;
            if(slot<count&&hits[slot].distance<=score)return;
            if(slot==count)count++;
            hits[slot]=new Tear{limb=l,branch=root,distance=score};
        }
        static void TearOff(Tear[] hits,int count,Vector2 at,float size){
            for(int i=0;i<count;i++){
                var l=hits[i].limb;
                if(!l||!l.Person||!l.Joint||l.IsDismembered)continue;
                float closest=hits[i].distance;
                int rank=0;
                for(int j=0;j<count;j++){
                    if(!hits[j].limb||hits[j].limb.Person!=l.Person)continue;
                    float other=hits[j].distance;
                    closest=Mathf.Min(closest,other);
                    if(other<hits[i].distance||(other==hits[i].distance&&j<i))rank++;
                }
                if(rank>=(closest<.84f?3:closest<1.16f?2:1))continue;
                var b=l.PhysicalBehaviour.rigidbody;
                Vector2 away=(b.worldCenterOfMass-at).normalized;
                Vector2 cross=new Vector2(-away.y,away.x);
                float spread=rank==0?1:rank==1?-1:0;
                float kick=Mathf.Min(14f,size*Mathf.Lerp(3.5f,8.5f,Mathf.InverseLerp(1.52f,.25f,hits[i].distance)));
                l.Slice();
                b.AddForce((away+cross*spread*.83f+Vector2.up*.56f)*b.mass*kick,ForceMode2D.Impulse);
                b.AddTorque(b.inertia*(rank==1?-12f:12f),ForceMode2D.Impulse);
            }
        }
        void Burst(){
            if(spent||index!=5||!rb)return;
            spent=true;due=false;
            Vector2 at=rb.position;
            float size=Size,radius=2.65f*size;
            if(skin)skin.enabled=false;
            if(glow)glow.gameObject.SetActive(false);
            if(link)link.enabled=false;
            if(host&&!loose)host.Ruptured();
            int n=Physics2D.OverlapCircleNonAlloc(at,radius,eyes.near);
            var hits=new Tear[n];
            int count=0;
            for(int j=0;j<n;j++){
                var c=eyes.near[j];
                if(!c||c.isTrigger||!c.attachedRigidbody||c.attachedRigidbody==rb)continue;
                var b=c.attachedRigidbody;
                Vector2 p=c.ClosestPoint(at);
                float range=Vector2.Distance(at,p)/size;
                float t=Mathf.Clamp01(1-range/2.65f);
                if(t<=.01f||Covered(at,p,b))continue;
                var l=b.GetComponent<LimbBehaviour>();
                if(l&&(l.Collider!=c||l.ImmuneToDamage||l.Frozen||!l.isActiveAndEnabled||!l.PhysicalBehaviour||l.PhysicalBehaviour.isDisintegrated))continue;
                bool first=true;
                if(!l)for(int i=0;i<j;i++)if(eyes.near[i]&&!eyes.near[i].isTrigger&&eyes.near[i].attachedRigidbody==b){first=false;break;}
                if(first&&b.bodyType==RigidbodyType2D.Dynamic){
                    Vector2 launch=(b.worldCenterOfMass-at).normalized+Vector2.up*.28f;
                    float impulse=Mathf.Min(2.2f*size,b.mass*Mathf.Min(18f,(6.2f+4.8f*t)*size));
                    b.AddForce(launch*impulse*t,ForceMode2D.Impulse);
                }
                var other=b.GetComponent<CleftPart>();
                if(other){if(t>.21f&&other.index==5)other.Prime();continue;}
                if(l){
                    if(b.bodyType==RigidbodyType2D.Dynamic&&b.constraints!=RigidbodyConstraints2D.FreezeAll)
                        FindTear(hits,ref count,l,at,size,range);
                    float power=(228f+58f*t)*Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.42f));
                    l.Damage(power);
                    if(l.SkinMaterialHandler)l.SkinMaterialHandler.AddDamagePoint(DamageType.Burn,p,5.6f*t);
                    continue;
                }
                var creature=b.GetComponent<Wild>();
                if(!creature||creature==host&&!loose||t<.135f)continue;
                if(!first)continue;
                var q=new Shot((at-b.position).normalized,p,112f*t,false,null);
                foreach(var component in b.GetComponents<IPlasmaSurface>())component.Shot(q);
            }
            TearOff(hits,count,at,size);
            ExplosionCreator.CreatePulseExplosion(at,0f,radius,true,false);
            Destroy(gameObject);
        }
    }
    internal sealed partial class Exploder
    {
        internal int blasts,breaks;
        void Collapse(){
            if(dead)return;
            if(!Fallen)Vox.At(phys,Cue.Expire);
            Fallen=true;target=null;wind=false;jolt=0;
            Crumple();PlantReset();
            if(mask)mask.color=art.color;
            if(cheek)cheek.color=art.color;
            foreach(var b in bones)if(b)b.Limp();
        }
        internal void Ruptured(){
            blasts++;Disarmed=true;
            if(bones[4])bones[4].Sever(true);
            Collapse();
        }
        internal void RestoreContacts(CleftPart sac){
            foreach(var c in GetComponents<Collider2D>())if(c&&c.enabled)sac.Ignore(c,false);
            for(int i=0;i<5;i++)if(bones[i])sac.Ignore(bones[i].skin,false);
        }
        internal void Stagger(){flinch=1;}
        internal void Amputate(int n){
            if(n>=4){
                if(Disarmed)return;
                Disarmed=true;breaks++;
                if(bones[5])bones[5].Sever(true);
                if(bones[4])bones[4].Sever(true);
            }else{
                if((Missing&(1<<n))!=0)return;
                Missing|=1<<n;
                if(bones[n])bones[n].Sever(true);
                if(n%2==0&&bones[n+1])bones[n+1].Sever(false);
                contacts[n/2].Open();
            }
            if(dead)return;
            Vox.At(phys,Cue.Sever);
            flinch=1;wind=false;recover=age+.63f;
            if(!Pair(0)&&!Pair(2))Collapse();
        }
        public void Shot(Shot q){
            if(dead||!rb)return;
            float w=Vector2.Distance(q.point,transform.TransformPoint(skull.offset))<.246f*Size?1.56f:1;
            Wounds+=Mathf.Max(1,q.damage)*w;flinch=1;
            if(Wounds>=61)Collapse();
        }
        public void Slice(){if(!dead)Collapse();}
        public void Stabbed(Stabbing q){if(dead)return;Wounds+=10;flinch=1;if(Wounds>=61)Collapse();}
        void OnCollisionEnter2D(Collision2D c){
            if(dead||!ready||age<.51f||!c.collider||c.collider.isTrigger||Owns(c.rigidbody))return;
            float impact=c.relativeVelocity.magnitude/Size;
            if(impact>11.8f){Wounds+=Mathf.Min(120,(impact-11.8f)*6.3f);if(Wounds>=61)Collapse();}
        }
    }
}
