using UnityEngine;
using System.Collections.Generic;
namespace ShadowHitchhiker
{
    internal sealed class HandTool
    {
        internal GameObject item;
        internal PhysicalBehaviour blade;
        internal FixedJoint2D joint;
        internal Rigidbody2D edge;
        private LimbBehaviour hand;
        private readonly List<Collider2D> muted=new List<Collider2D>();
        internal bool Held {
            get {return item&&blade&&blade.rigidbody&&hand&&Sunder.Physical(hand)&&!blade.isDisintegrated&&
              joint&&joint.enabled&&joint.connectedBody==hand.PhysicalBehaviour.rigidbody&&!blade.beingHeldByGripper;}
        }
        internal bool Equip(LimbBehaviour palm)
        {
            if(!Sunder.Physical(palm)||!palm.GripBehaviour||palm.GripBehaviour.isHolding)return false;
            var asset=ModAPI.FindSpawnable("Axe");
            if(!asset||!asset.Prefab)return false;
            hand=palm;
            var tr=hand.transform;
            Vector3 grip=tr.TransformPoint(hand.GripBehaviour.GripPosition);
            item=Object.Instantiate(asset.Prefab,grip,Quaternion.identity) as GameObject;
            if(!item)return false;
            item.name="Axe";
            item.transform.localScale=tr.lossyScale;
            blade=item.GetComponentInChildren<PhysicalBehaviour>();
            if(!blade){Discard();return false;}
            var r=blade.GetComponent<Rigidbody2D>();
            if(!r){Discard();return false;}
            Vector2 grab=new Vector2(-.0357f,-.193f);
            float turn=hand.PhysicalBehaviour.rigidbody.rotation+180;
            item.transform.rotation=Quaternion.Euler(0,0,turn);
            item.transform.position+=grip-r.transform.TransformPoint(grab);
            foreach(var part in item.GetComponentsInChildren<Rigidbody2D>()){
                if(part!=r)edge=part;
                part.position=part.transform.position;
                part.rotation=part.transform.eulerAngles.z;
                part.velocity=hand.PhysicalBehaviour.rigidbody.GetPointVelocity(grip);
                part.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            }
            foreach(var a in item.GetComponentsInChildren<Collider2D>()){
                if(!a||!a.enabled||a.isTrigger)continue;
                foreach(var l in hand.Person.Limbs){
                    if(!Sunder.Physical(l))continue;
                    foreach(var b in l.GetComponents<Collider2D>()){
                        if(!b||!b.enabled||b.isTrigger||Physics2D.GetIgnoreCollision(a,b))continue;
                        Physics2D.IgnoreCollision(a,b,true);muted.Add(a);muted.Add(b);
                    }
                }
            }
            joint=r.gameObject.AddComponent<FixedJoint2D>();
            joint.autoConfigureConnectedAnchor=false;
            joint.enableCollision=false;
            joint.connectedBody=hand.PhysicalBehaviour.rigidbody;
            joint.anchor=grab;joint.connectedAnchor=hand.GripBehaviour.GripPosition;
            joint.frequency=0;HeldGear.Link(joint);
            return true;
        }
        private void Unlink()
        {
            if(joint){HeldGear.Unlink(joint);joint.enabled=false;Object.Destroy(joint);}
            joint=null;
            for(int i=0;i<muted.Count;i+=2){
                var a=muted[i];var b=muted[i+1];
                if(a&&b&&a.enabled&&b.enabled&&a.gameObject.activeInHierarchy&&b.gameObject.activeInHierarchy)
                    Physics2D.IgnoreCollision(a,b,false);
            }
            muted.Clear();
            hand=null;edge=null;
        }
        internal void Drop(){
            if(Held&&edge&&blade.rigidbody){
                var rib=hand.Person?Senses.Part(hand.Person,"UpperBody"):null;
                float away=rib?Mathf.Sign(edge.position.x-rib.transform.position.x):Mathf.Sign(hand.transform.lossyScale.x);
                var impulse=new Vector2(2.15f*away,1.29f);
                blade.rigidbody.AddForce(impulse*blade.rigidbody.mass,ForceMode2D.Impulse);
                edge.AddForce(impulse*edge.mass,ForceMode2D.Impulse);
            }
            Unlink();blade=null;item=null;
        }
        internal void Discard(){
            Unlink();
            if(item)Object.Destroy(item);
            blade=null;item=null;
        }
    }
    internal sealed partial class Puppet
    {
        private Rigidbody2D carried,cutter;
        private float guard;
        internal void EquipAxe(Rigidbody2D handle,Rigidbody2D head){
            carried=handle;cutter=head;tool=handle!=null;
        }
        private void SwingTool(Vector2 elbow,float angle){
            if(!carried||!tool)return;
            var axis=-Up(angle);
            bool attack=activeArm==FrontArm;
            float power=attack?1:Mathf.Lerp(.6f,.89f,guard);
            Vector2 target=elbow+axis*(size*.585f);
            Vector2 point=carried.transform.TransformPoint(new Vector3(-.028f,0,0));
            Vector2 desired=new Vector2(travel,0);
            Vector2 accel=(target-point)*315f+(desired-carried.GetPointVelocity(point))*26f;
            accel=Vector2.ClampMagnitude(accel*power,66*size)-Physics2D.gravity*carried.gravityScale;
            float m=carried.mass+(cutter?cutter.mass:0);
            carried.AddForceAtPosition(accel*m,point);
            float turn=Mathf.DeltaAngle(carried.rotation,angle+180);
            float spin=turn*530f-carried.angularVelocity*28f;
            float inertia=carried.inertia+(cutter?cutter.mass*.087f*size*size:0);
            carried.AddTorque(inertia*Mathf.Clamp(power*spin,-18800,18800)*Mathf.Deg2Rad);
        }
    }
}
