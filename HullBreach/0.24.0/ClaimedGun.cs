using System.Collections.Generic;
using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class ClaimedGun
    {
        private PhysicalBehaviour weapon;
        private GripBehaviour grip;
        private LimbBehaviour hand;
        private FirearmBehaviour barrel;
        private PlasmaCutter cutter;
        private FixedJoint2D joint;
        private Vector2 localPoint;
        private float until;
        private bool clasped;
        private Collider2D crown;
        private float retry;
        private void Mute(Collider2D a,Collider2D b)
        {
            if(!b||!b.enabled||b.isTrigger||Physics2D.GetIgnoreCollision(a,b))return;
            Physics2D.IgnoreCollision(a,b,true);
            for(int i=0;i<ignored.Count;i+=2)if(ignored[i]==a&&ignored[i+1]==b)return;
            ignored.Add(a);ignored.Add(b);
        }
        private void CheckContacts()
        {
            retry=Time.time+.42f;
            foreach(var a in weapon.GetComponents<Collider2D>()){
                if(!a||!a.enabled||a.isTrigger)continue;
                Mute(a,crown);
                foreach(var part in hand.Person.Limbs){
                    if(!part||!part.PhysicalBehaviour||part.IsDismembered)continue;
                    foreach(var b in part.GetComponents<Collider2D>())Mute(a,b);
                }
            }
        }
        private readonly List<Collider2D> ignored=new List<Collider2D>(16);
        internal int Tries {get;private set;}
        internal PhysicalBehaviour Phys {get{return weapon;}}
        internal bool Ready {get{return Linked&&(cutter?cutter.Ready:barrel.isActiveAndEnabled);}}
        internal Vector2 BarrelPosition{get{return cutter?cutter.Muzzle:barrel.BarrelPosition;}}
        internal Vector2 BarrelDirection{get{return cutter?cutter.Forward:barrel.BarrelDirection;}}
        internal bool Automatic{get{return !cutter&&barrel&&barrel.Automatic;}}
        internal float FireDelay{get{return cutter?PlasmaCutter.Interval:barrel.FireDelay;}}
        internal bool Shoot(){
            if(!Ready)return false;
            if(cutter)return cutter.Fire(hand.Person);
            barrel.Shoot();
            return true;
        }
        private static bool Intact(LimbBehaviour limb)
        {
            return limb&&!limb.IsDismembered&&limb.BreakingThreshold>0f&&
                limb.Joint&&limb.Joint.enabled&&limb.Joint.connectedBody;
        }
        private bool ArmIntact()
        {
            return Intact(hand)&&Intact(hand.Joint.connectedBody.GetComponent<LimbBehaviour>());
        }
        internal bool Linked {
            get{return grip&&weapon&&(barrel||cutter)&&ArmIntact()&&
                !weapon.isDisintegrated&&weapon.gameObject.activeInHierarchy&&
                ((joint&&joint.enabled&&joint.connectedBody==hand.PhysicalBehaviour.rigidbody)||
                (grip.isHolding&&grip.CurrentlyHolding==weapon));}
        }
        internal bool Owns(Rigidbody2D r){return weapon&&weapon.rigidbody==r;}
        internal void Remember(LimbBehaviour l,Collider2D rider)
        {
            Forget();Tries=0;
            if(!l||l.IsDismembered||!l.GripBehaviour)return;
            var g=l.GripBehaviour;
            if(!g.isHolding||!g.CurrentlyHolding)return;
            var f=g.CurrentlyHolding.GetComponent<FirearmBehaviour>();
            var plasma=g.CurrentlyHolding.GetComponent<PlasmaCutter>();
            if((!f&&!plasma)||!g.CurrentlyHolding.rigidbody)return;
            cutter=plasma;
            if(cutter)cutter.Claimant=l.Person;
            hand=l;crown=rider;grip=g;weapon=g.CurrentlyHolding;barrel=f;
            localPoint=weapon.transform.InverseTransformPoint(g.transform.TransformPoint(g.GripPosition));
            until=Time.time+.25f;
        }
        internal void Hold()
        {
            if(!grip&&!clasped)return;
            if(!grip||!weapon||(!barrel&&!cutter)||!ArmIntact()||!weapon.rigidbody||
                weapon.isDisintegrated||!weapon.gameObject.activeInHierarchy)
            {Forget();return;}
            if(clasped){
                if(!joint||!joint.enabled||!joint.connectedBody||grip.isHolding||weapon.beingHeldByGripper)Forget();
                else if(Time.time>=retry)CheckContacts();
                return;
            }
            if(grip.isHolding){
                if(grip.CurrentlyHolding!=weapon)Forget();
                return;
            }
            Vector2 at=grip.transform.TransformPoint(grip.GripPosition);
            if(Time.time>until||weapon.beingHeldByGripper||weapon.PreventGripping||
               (at-(Vector2)weapon.transform.TransformPoint(localPoint)).sqrMagnitude>.0169f){Forget();return;}
            Tries++;
            clasped=true;
            joint=weapon.gameObject.AddComponent<FixedJoint2D>();
            joint.enabled=false;
            joint.autoConfigureConnectedAnchor=false;
            joint.connectedBody=hand.PhysicalBehaviour.rigidbody;
            joint.anchor=localPoint;
            joint.connectedAnchor=grip.GripPosition;
            joint.enableCollision=false;
            joint.breakForce=138;
            joint.breakTorque=31;
            joint.enabled=true;HeldGear.Link(joint);
            CheckContacts();
            if(hand.PhysicalBehaviour.OnSingleUse!=null)hand.PhysicalBehaviour.OnSingleUse.AddListener(ReleaseGrip);
        }
        private void ReleaseGrip(ActivationPropagation source){Forget();}
        internal void Forget()
        {
            if(clasped&&hand&&hand.PhysicalBehaviour&&hand.PhysicalBehaviour.OnSingleUse!=null)
                hand.PhysicalBehaviour.OnSingleUse.RemoveListener(ReleaseGrip);
            if(joint){HeldGear.Unlink(joint);joint.enabled=false;Object.Destroy(joint);}
            for(int k=0;k<ignored.Count;k+=2){
                var a=ignored[k];var b=ignored[k+1];
                if(a&&b&&a.enabled&&b.enabled&&a.gameObject.activeInHierarchy&&b.gameObject.activeInHierarchy)
                    Physics2D.IgnoreCollision(a,b,false);
            }
            ignored.Clear();
            joint=null;clasped=false;
            if(cutter)cutter.Claimant=null;
            weapon=null;hand=null;crown=null;grip=null;barrel=null;cutter=null;
        }
    }

    public partial class Hitchhiker
    {
        private readonly ClaimedGun aGun=new ClaimedGun(),bGun=new ClaimedGun();
    }
}
