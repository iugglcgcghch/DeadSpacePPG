using System.Collections.Generic;
using UnityEngine;

namespace ShadowHitchhiker
{
    internal static class HeldGear
    {
        private static readonly List<LimbBehaviour> hands=new List<LimbBehaviour>(16);
        private static readonly List<FixedJoint2D> grips=new List<FixedJoint2D>(8);
        private static float lastStep=-1f;

        internal static void Link(FixedJoint2D joint){if(joint)grips.Add(joint);}
        internal static void Unlink(FixedJoint2D joint){grips.Remove(joint);}

        private static bool SameTool(Rigidbody2D held,Rigidbody2D obstacle)
        {
            if(!held)return false;
            if(held==obstacle)return true;
            if(held.transform.root!=obstacle.transform.root)return false;
            var link=obstacle.GetComponent<Joint2D>();
            if(link&&link.enabled&&link.connectedBody==held)return true;
            link=held.GetComponent<Joint2D>();
            return link&&link.enabled&&link.connectedBody==obstacle;
        }
        private static bool Carries(LimbBehaviour arm,Rigidbody2D obstacle)
        {
            if(!arm)return false;
            var grip=arm.GripBehaviour;
            if(!grip||!grip.isHolding||arm.IsDismembered||!arm.isActiveAndEnabled||!arm.Person)return false;
            var item=grip.CurrentlyHolding;
            return item&&!item.isDisintegrated&&SameTool(item.rigidbody,obstacle);
        }
        internal static bool By(PersonBehaviour person,Rigidbody2D obstacle)
        {
            if(!person||!obstacle)return false;
            foreach(var arm in person.Limbs)if(Carries(arm,obstacle))return true;
            return false;
        }
        internal static bool InHand(Rigidbody2D obstacle)
        {
            if(!obstacle)return false;
            if(lastStep!=Time.fixedTime){
                lastStep=Time.fixedTime;
                hands.Clear();
                var limbs=LimbBehaviourManager.Limbs;
                if(limbs!=null)for(int i=0;i<limbs.Count;i++){
                    var l=limbs[i];
                    if(l&&l.GripBehaviour)hands.Add(l);
                }
            }
            for(int i=0;i<hands.Count;i++)if(Carries(hands[i],obstacle))return true;
            for(int i=grips.Count-1;i>=0;i--){
                var joint=grips[i];
                if(!joint||!joint.enabled||!joint.connectedBody){grips.RemoveAt(i);continue;}
                if(SameTool(joint.attachedRigidbody,obstacle))return true;
            }
            return false;
        }
    }
}
