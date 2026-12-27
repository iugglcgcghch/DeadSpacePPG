using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        private float wanting,settle,turnedAt,checkedAt;
        private int turns;
        private bool look;
        private readonly bool[] joined=new bool[14];
        private readonly Vector3[] looseAt=new Vector3[14];
        private readonly Quaternion[] looseRot=new Quaternion[14];
        private readonly float[] looseSide=new float[14];
        internal float Facing{get{return facing;}}
        private void ResetLook(){
            wanting=settle=turns=0;turnedAt=checkedAt=-3;look=true;
        }
        private void Connect(int index){
            for(int n=0;n<joined.Length;n++)joined[n]=n==index;
            for(int pass=0;pass<joined.Length;pass++){
                bool changed=false;
                for(int n=0;n<joined.Length;n++){
                    var l=parts[n];
                    if(!l||!l.Joint||!l.Joint.enabled||!l.Joint.connectedBody||!rb[n]||!rb[n].simulated)continue;
                    var parent=l.Joint.connectedBody;
                    for(int i=0;i<rb.Length;i++){
                        if(rb[i]!=parent||joined[n]==joined[i])continue;
                        joined[i]=joined[n]=true;changed=true;
                    }
                }
                if(!changed)break;
            }
        }
        private static void Across(Transform tr,float at){
            Vector3 p=tr.position;
            p.x=2*at-p.x;
            var scale=tr.localScale;
            scale.x=-scale.x;
            tr.localScale=scale;
            tr.SetPositionAndRotation(p,Quaternion.Euler(0,0,-tr.eulerAngles.z));
        }
        private static void Relink(FixedJoint2D joint){
            if(!joint||!joint.enabled||!joint.connectedBody)return;
            var attached=joint.connectedBody;
            joint.connectedBody=null;
            joint.connectedBody=attached;
        }
        private static void FollowItem(Rigidbody2D r,float axis,Transform root){
            if(!r||r.transform.root==root)return;
            Across(r.GetComponent<Seam>()?r.transform:r.transform.root,axis);
            r.angularVelocity=-r.angularVelocity*.62f;
        }
        private bool Pivot(int pivot){
            if(!person||!rb[pivot])return false;
            var baseBody=rb[pivot];
            Vector3 center=baseBody.position;
            var root=person.transform;
            Connect(pivot);
            for(int i=0;i<parts.Length;i++){
                var l=parts[i];var b=rb[i];
                if(!l||!b)continue;
                if(!joined[i]){
                    looseAt[i]=l.transform.position;
                    looseRot[i]=l.transform.rotation;
                    looseSide[i]=Mathf.Sign(l.transform.lossyScale.x);
                }else if(l.Frozen||b.bodyType!=RigidbodyType2D.Dynamic||b.constraints==RigidbodyConstraints2D.FreezeAll)return false;
            }
            var primary=frontGun!=null&&frontGun.Linked?frontGun.Phys:null;
            var secondary=backGun!=null&&backGun.Linked?backGun.Phys:null;
            Rigidbody2D first=primary?primary.rigidbody:null;
            Rigidbody2D second=secondary?secondary.rigidbody:null;
            Across(root,center.x);
            for(int i=0;i<parts.Length;i++){
                var l=parts[i];var b=rb[i];
                if(!l||!b)continue;
                if(!joined[i]){
                    var t=l.transform;
                    if(Mathf.Sign(t.lossyScale.x)!=looseSide[i]){
                        var scale=t.localScale;scale.x=-scale.x;t.localScale=scale;
                    }
                    t.SetPositionAndRotation(looseAt[i],looseRot[i]);
                    continue;
                }
                b.angularVelocity=-b.angularVelocity*.43f;
                Vector2 v=b.velocity;
                v.x*=.31f;
                b.velocity=v;
            }
            if(tool)FollowItem(carried,center.x,root);
            FollowItem(rider,center.x,root);
            FollowItem(first,center.x,root);
            if(second&&(!first||first.transform.root!=second.transform.root))FollowItem(second,center.x,root);
            Physics2D.SyncTransforms();
            person.OnFlip(center);
            var limits=person.GetComponent<HingeJointLimitAutofixBehaviour>();
            if(limits)limits.OnFlip(center);
            for(int i=0;i<parts.Length;i++){
                if(joined[i]&&parts[i])parts[i].OnFlip(center);
            }
            if(tool&&carried)Relink(carried.GetComponent<FixedJoint2D>());
            if(rider)Relink(rider.GetComponent<FixedJoint2D>());
            if(first)Relink(first.GetComponent<FixedJoint2D>());
            if(second&&second!=first)Relink(second.GetComponent<FixedJoint2D>());
            facing=Mathf.Sign(baseBody.transform.lossyScale.x);
            if(rb[Pelvis])lastX=referenceX=rb[Pelvis].position.x;
            aiming=kick=gunSnap=drive=guard=stride=0;
            burst=0;shotDelay=.29f;gait=.21f;
            ReleaseContacts();
            turns++;
            return true;
        }
        internal bool Orient(LimbBehaviour aim){
            if(checkedAt==Time.fixedTime)return look;
            checkedAt=Time.fixedTime;
            int pivot=isolatedPelvis||Link(Pelvis,Spine)?Pelvis:Rib;
            if(!person||!rb[pivot])return look=false;
            facing=Mathf.Sign(rb[pivot].transform.lossyScale.x);
            float dt=Time.fixedDeltaTime;
            settle=Mathf.Max(0,settle-dt);
            if(!aim||!Senses.Living(aim)){wanting=0;return look=settle<=0;}
            float delta=(aim.transform.position.x-rb[pivot].position.x)*facing/size;
            if(delta<-.173f){
                aiming=0;burst=0;
                if(activeArm!=0){
                    if(spent&&Armoured&&strikeAge<.663f)return look=false;
                    Recover(.244f);
                }
                wanting+=dt;
                if(wanting>=.116f&&Time.fixedTime-turnedAt>.349f&&Pivot(pivot)){
                    wanting=0;turnedAt=Time.fixedTime;settle=.115f;
                }
                return look=false;
            }
            wanting=0;
            return look=settle<=0&&delta>=-.025f;
        }
    }
}
