using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed class Senses
    {
        internal bool Small;
        internal Brute Heavy;
        internal Exploder Carrier;
        internal Hunter Tracker;
        internal Rigidbody2D Equipped,EquippedHead;
        internal readonly Collider2D[] near=new Collider2D[192];
        internal readonly RaycastHit2D[] ray=new RaycastHit2D[48];
        internal static bool Solid(LimbBehaviour l)
        {
            return l && l.isActiveAndEnabled && l.Person && l.Person.isActiveAndEnabled &&
                !l.IsDismembered && l.PhysicalBehaviour && !l.PhysicalBehaviour.isDisintegrated &&
                l.PhysicalBehaviour.rigidbody && l.PhysicalBehaviour.rigidbody.simulated;
        }
        internal static LimbBehaviour Part(PersonBehaviour person,string name)
        {
            if(person)foreach(var l in person.Limbs)if(l && l.name==name)return l;
            return null;
        }
        internal static bool Living(LimbBehaviour l)
        {
            return Solid(l)&&!l.IsAndroid&&l.Person.IsAlive();
        }
        internal static bool Connected(LimbBehaviour end,LimbBehaviour start)
        {
            return Solid(end)&&Solid(start)&&end.Joint&&end.Joint.enabled&&end.Joint.connectedBody==start.PhysicalBehaviour.rigidbody;
        }
        internal bool Sight(Vector2 from,Vector2 to,PersonBehaviour own,PersonBehaviour other,Rigidbody2D self)
        {
            return Path(from,to,own,other,self,other!=null);
        }
        internal bool Path(Vector2 from,Vector2 to,PersonBehaviour own,PersonBehaviour other,Rigidbody2D self,bool looking=false)
        {
            Vector2 vector=to-from;
            int n=Physics2D.RaycastNonAlloc(from,vector.normalized,ray,vector.magnitude);
            for(int i=0;i<n;i++)
            {
                var c=ray[i].collider;
                if(!c||c.isTrigger)continue;
                var r=c.attachedRigidbody;
                if(!r)return false;
                if(r==self||r==Equipped||r==EquippedHead)continue;
                if(Small&&r.GetComponent<Swarmer>())continue;
                if(Heavy&&Heavy.Owns(r))continue;
                if(Carrier&&Carrier.Owns(r))continue;
                if(Tracker&&Tracker.Owns(r))continue;
                if(self){
                    var scrap=r.GetComponent<FallAway>();
                    if(scrap&&scrap.owner==self.gameObject)continue;
                    var strand=r.GetComponent<ShedTail>();
                    if(strand&&strand.owner==self)continue;
                }
                var part=r.GetComponent<LimbBehaviour>();
                if(part&&part.Person&&(part.Person==own||part.Person==other||part.IsDismembered||!part.Person.IsAlive()))continue;
                if(looking&&!part&&HeldGear.InHand(r))continue;
                return false;
            }
            return true;
        }
        internal LimbBehaviour Find(Vector2 at,float radius,PersonBehaviour avoid,Rigidbody2D self)
        {
            float best=radius*radius;
            LimbBehaviour victim=null;
            int n=Physics2D.OverlapCircleNonAlloc(at,radius,near);
            for(int j=0;j<n;j++){
                if(!near[j]||!near[j].attachedRigidbody)continue;
                var rb=near[j].attachedRigidbody;
                var l=rb.GetComponent<LimbBehaviour>();
                if(!l||l.Person==avoid||l.name!="UpperBody"||!Living(l))continue;
                float distance=(rb.position-at).sqrMagnitude;
                if(distance>=best||!Sight(at,rb.position,avoid,l.Person,self))continue;
                victim=l;best=distance;
            }
            return victim;
        }
    }
}
