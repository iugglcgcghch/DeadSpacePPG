using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class ShedTail : MonoBehaviour
    {
        internal Rigidbody2D owner;
        internal float until;
        private void FixedUpdate(){
            if(!owner||!owner.gameObject.activeInHierarchy||!owner.simulated||Time.time>=until)
                Destroy(gameObject);
        }
    }
    internal sealed partial class Leaper
    {
        private bool trailing;
        private readonly Vector2[] track=new Vector2[12];
        private void DropTrain(bool fasten)
        {
            if(trailing||!rb||tail[0]==null)return;
            trailing=true;
            var own=GetComponents<Collider2D>();
            var built=new Collider2D[5];
            Rigidbody2D other=fasten?rb:null;
            Vector2 socket=track[0];
            for(int i=0;i<5;i++){
                int low=i<2?2*i:3*i-2;
                int high=i==4?11:low+(i<2?2:3);
                Vector2 a=transform.TransformPoint(track[low]);
                Vector2 b=transform.TransformPoint(track[high]);
                var go=new GameObject("Spinal segment");
                go.layer=gameObject.layer;
                go.AddComponent<Optout>();
                var tr=go.transform;
                tr.position=a;
                float angle=Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg;
                tr.rotation=Quaternion.Euler(0,0,angle);
                var cleanup=go.AddComponent<ShedTail>();
                cleanup.owner=rb;cleanup.until=fasten?float.PositiveInfinity:Time.time+18f;
                float length=Mathf.Max(.048f*Size,(b-a).magnitude);
                float width=(i==4?.132f:.145f-i*.015f)*Size;
                for(int j=low;j<high;j++){
                    var piece=new Segment(tr,j==10?sting:Sunder.Vein,art,-4,fasten?.72f:.93f);
                    float x=length*(j-low)/(high-low);
                    float end=length*(j-low+1)/(high-low);
                    piece.Set(new Vector2(x,0),new Vector2(end,0),Size*(j==10?1.01f:1.37f-.047f*j));
                }
                var r=go.AddComponent<Rigidbody2D>();
                r.mass=rb.mass*(.149f-.017f*i);r.gravityScale=rb.gravityScale;
                r.angularDrag=6.48f;r.drag=.88f;r.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
                r.velocity=Vector2.ClampMagnitude(rb.GetPointVelocity((a+b)*.5f),18);
                r.angularVelocity=rb.angularVelocity;
                var col=go.AddComponent<CapsuleCollider2D>();
                col.direction=CapsuleDirection2D.Horizontal;col.size=new Vector2(Mathf.Max(length+.023f*Size,width),width);
                col.offset=Vector2.right*(length*.5f);
                foreach(var c in own)if(c&&c.enabled)Physics2D.IgnoreCollision(c,col,true);
                for(int j=0;j<i;j++)Physics2D.IgnoreCollision(built[j],col,true);
                built[i]=col;
                if(other){
                    var pin=go.AddComponent<HingeJoint2D>();pin.autoConfigureConnectedAnchor=false;
                    pin.connectedBody=other;pin.anchor=Vector2.zero;pin.connectedAnchor=socket;
                    if(i>0){pin.limits=new JointAngleLimits2D{min=-49,max=49};pin.useLimits=true;}
                }
                other=r;socket=Vector2.right*length;
            }
            foreach(var strip in tail)strip.Hide();
        }
    }
}
