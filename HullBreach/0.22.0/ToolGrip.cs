using UnityEngine;
namespace ShadowHitchhiker
{
    public sealed partial class PlasmaCutter
    {
        private readonly Collider2D[] hands=new Collider2D[72];
        internal PersonBehaviour Claimant;
        private GripBehaviour carrying;
        private PersonBehaviour Holder(){
            if(Claimant)return Claimant;
            if(carrying&&carrying.isHolding&&carrying.CurrentlyHolding==phys){
                var attached=carrying.GetComponent<LimbBehaviour>();
                if(attached)return attached.Person;
            }
            carrying=null;
            Vector2 p=transform.TransformPoint(handle);
            int n=Physics2D.OverlapCircleNonAlloc(p,Mathf.Max(.17f,.26f*Mathf.Abs(transform.lossyScale.x)),hands);
            for(int i=0;i<n;i++){
                var r=hands[i].attachedRigidbody;
                if(!r||r==body)continue;
                var arm=r.GetComponent<LimbBehaviour>();
                if(!arm||!arm.GripBehaviour)continue;
                if(arm.GripBehaviour.isHolding&&arm.GripBehaviour.CurrentlyHolding==phys){
                    carrying=arm.GripBehaviour;return arm.Person;
                }
            }
            return null;
        }
        private bool ClearHand(Vector2 target,PersonBehaviour person){
            var gap=target-body.position;
            int n=Physics2D.RaycastNonAlloc(body.position,gap.normalized,rays,gap.magnitude);
            for(int i=0;i<n;i++){
                var c=rays[i].collider;
                if(!c||c.isTrigger||c.attachedRigidbody==body)continue;
                var limb=c.attachedRigidbody?c.attachedRigidbody.GetComponent<LimbBehaviour>():null;
                if(limb&&limb.Person==person)continue;
                return false;
            }
            return true;
        }
        private void Fit(){
            if(!Ready||phys.beingHeldByGripper||Holder()||body.bodyType!=RigidbodyType2D.Dynamic||body.constraints!=RigidbodyConstraints2D.None)return;
            Vector2 here=transform.TransformPoint(handle);
            int n=Physics2D.OverlapCircleNonAlloc(here,1.42f,hands);
            LimbBehaviour picked=null;
            float best=1.4f*1.4f;
            for(int i=0;i<n;i++){
                var r=hands[i].attachedRigidbody;
                if(!r||r==body)continue;
                var l=r.GetComponent<LimbBehaviour>();
                if(!l||!Senses.Living(l)||!l.GripBehaviour||l.GripBehaviour.isHolding||l.Frozen)continue;
                Vector2 palm=l.transform.TransformPoint(l.GripBehaviour.GripPosition);
                float d=(here-palm).sqrMagnitude;
                if(l.name.EndsWith("Front"))d-=.022f;
                if(d>=best||!ClearHand(palm,l.Person))continue;
                picked=l;best=d;
            }
            if(!picked)return;
            var hold=picked.GripBehaviour;
            var arm=picked.PhysicalBehaviour.rigidbody;
            float prior=body.rotation,side=Mathf.Sign(picked.transform.lossyScale.x);
            var p=body.position;var v=body.velocity;float spin=body.angularVelocity;
            Vector3 scale=transform.localScale;
            if(side!=Mathf.Sign(transform.lossyScale.x))
                transform.localScale=new Vector3(-scale.x,scale.y,scale.z);
            body.rotation=arm.rotation-90f*side;
            transform.rotation=Quaternion.Euler(0,0,body.rotation);
            body.position=(Vector2)hold.transform.TransformPoint(hold.GripPosition)-(Vector2)transform.TransformVector(handle);
            transform.position=body.position;body.velocity=arm.velocity;body.angularVelocity=arm.angularVelocity;
            Physics2D.SyncTransforms();
            hold.Use(default(ActivationPropagation));
            if(hold.isHolding&&hold.CurrentlyHolding==phys){carrying=hold;Vox.At(phys,Cue.Grip);return;}
            if(hold.isHolding)hold.Use(default(ActivationPropagation));
            body.position=p;body.rotation=prior;body.velocity=v;body.angularVelocity=spin;
            transform.localScale=scale;transform.position=p;transform.rotation=Quaternion.Euler(0,0,prior);
            Physics2D.SyncTransforms();
        }
    }
}
