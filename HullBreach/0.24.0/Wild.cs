using System.Collections.Generic;
using UnityEngine;

namespace ShadowHitchhiker
{
    internal abstract class Wild : MonoBehaviour
    {
        protected readonly Senses eyes=new Senses();
        protected readonly Lifecycle chain=new Lifecycle();
        protected SpriteRenderer art;
        protected PhysicalBehaviour phys;
        protected Rigidbody2D rb;
        protected CircleCollider2D core;
        protected int baseLayer;
        protected bool dead;
        protected Footfalls sounds;
        protected Roam roam;
        protected float face=1,scan,heatLimit=.6f,deathTime;
        protected float Size {get{return Mathf.Clamp(Mathf.Abs(transform.lossyScale.y),.12f,6f);}}
        protected float Side {get{return face*Mathf.Sign(transform.lossyScale.x);}}
        protected bool AwakeBody {get{return !dead&&art&&phys&&!phys.isDisintegrated&&isActiveAndEnabled&&Reflex.Free(rb);}}
        internal bool Grasped {get{return phys&&(phys.beingHeldByGripper||phys==Reflex.Held);}}
        protected bool Mobile {get{return rb&&rb.simulated&&phys&&!phys.isDisintegrated&&rb.bodyType==RigidbodyType2D.Dynamic&&rb.constraints!=RigidbodyConstraints2D.FreezeAll&&!phys.beingHeldByGripper;}}
        protected void SetUp(Sprite first,float weight,float radius,float drop)
        {
            var rand=GetComponent<RandomSpriteBehaviour>();
            if(rand){rand.enabled=false;Destroy(rand);}
            rb=GetComponent<Rigidbody2D>();
            art=GetComponent<SpriteRenderer>();phys=GetComponent<PhysicalBehaviour>();
            if(!rb||!art||!phys){enabled=false;return;}
            art.sprite=first;art.color=Color.white;art.sortingOrder=35;
            baseLayer=art.sortingLayerID;
            core=GetComponent<CircleCollider2D>();
            if(!core)core=gameObject.AddComponent<CircleCollider2D>();
            core.offset=new Vector2(0,drop);core.radius=radius;
            rb.mass=weight;rb.angularDrag=4.8f;phys.TrueInitialMass=phys.InitialMass=weight;
            phys.InitialBounds=art.bounds;
            phys.BakeColliderGridPoints();
            face=Mathf.Sign(transform.lossyScale.x);
        }
        protected void Organic(){
            if(!phys)return;
            phys.PlaySliderSound=false;
            if(phys.rollingAudioSource)phys.rollingAudioSource.mute=true;
            if(phys.slidingAudioSource)phys.slidingAudioSource.mute=true;
            var human=ModAPI.FindSpawnable("Human");
            if(!human||!human.Prefab)return;
            var skin=human.Prefab.GetComponentInChildren<PhysicalBehaviour>();
            if(skin&&skin.Properties&&skin.Properties.HardImpact!=null&&skin.Properties.HardImpact.Length!=0)
                phys.OverrideImpactSounds=skin.Properties.HardImpact;
        }
        protected void Turn(Vector2 destination,float centre)
        {
            float v=destination.x-rb.position.x;
            if(Mathf.Abs(v)>centre*Size)face=Mathf.Sign(v);
            art.flipX=Side<0;
        }
        protected void Balance(float angle,float rate)
        {
            float delta=Mathf.DeltaAngle(rb.rotation,angle);
            rb.angularVelocity=Mathf.MoveTowards(rb.angularVelocity,Mathf.Clamp(delta*13f,-rate,rate),22f*rate*Time.fixedDeltaTime);
        }
        protected bool Ground(float metres)
        {
            int n=Physics2D.RaycastNonAlloc(rb.position,Vector2.down,eyes.ray,metres*Size);
            for(int j=0;j<n;j++){
                var hit=eyes.ray[j];
                if(hit.collider&&!hit.collider.isTrigger&&hit.rigidbody!=rb&&hit.normal.y>.25f)return true;
            }
            return false;
        }
        protected void Kick(Vector2 desired,float limit)
        {
            if(!Mobile)return;
            Vector2 delta=Vector2.ClampMagnitude(desired-rb.velocity,limit*Size);
            rb.AddForce(delta*rb.mass,ForceMode2D.Impulse);
        }
        protected bool Overheated(){return phys&&(phys.BurnProgress>heatLimit||phys.Temperature>218);}
        protected CircleCollider2D Circle(float x,float y,float radius)
        {
            var c=gameObject.AddComponent<CircleCollider2D>();
            c.offset=new Vector2(x,y);c.radius=radius;return c;
        }
        private readonly List<Collider2D> local=new List<Collider2D>();
        private readonly List<Collider2D> remote=new List<Collider2D>();
        protected void Pass(PersonBehaviour p)
        {
            var own=GetComponents<Collider2D>();
            foreach(var l in p.Limbs){
                if(!l||!l.gameObject.activeInHierarchy)continue;
                foreach(var f in l.GetComponentsInChildren<Collider2D>()){
                    if(!f||!f.enabled||f.isTrigger||f.attachedRigidbody!=l.PhysicalBehaviour.rigidbody)continue;
                    foreach(var c in own){
                        if(!c||!c.enabled||c.isTrigger||Physics2D.GetIgnoreCollision(c,f))continue;
                        Physics2D.IgnoreCollision(c,f,true);
                        local.Add(c);remote.Add(f);
                    }
                }
            }
        }
        protected void SolidAgain()
        {
            for(int i=0;i<local.Count;i++)
                if(local[i]&&local[i].enabled&&remote[i]&&remote[i].enabled&&remote[i].gameObject.activeInHierarchy)
                    Physics2D.IgnoreCollision(local[i],remote[i],false);
            local.Clear();remote.Clear();
        }
        protected void InFront(PersonBehaviour p)
        {
            int id=baseLayer;
            if(p)foreach(var l in p.Limbs){
                if(!l||!l.PhysicalBehaviour||!l.PhysicalBehaviour.spriteRenderer)continue;
                int other=l.PhysicalBehaviour.spriteRenderer.sortingLayerID;
                if(SortingLayer.GetLayerValueFromID(other)>SortingLayer.GetLayerValueFromID(id))id=other;
            }
            foreach(var renderer in GetComponentsInChildren<SpriteRenderer>())renderer.sortingLayerID=id;
        }
        protected void Crumple()
        {
            dead=true;deathTime=Time.time;
            if(rb){rb.angularDrag=1.1f;rb.angularVelocity+=face*105;}
            if(art)art.color=new Color(.64f,.53f,.56f);
        }
        protected bool HeldBack(){
            return !Mobile||dead||!art||!isActiveAndEnabled;
        }
    }
}
