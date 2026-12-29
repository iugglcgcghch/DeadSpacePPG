using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Drift
    {
        private readonly Lifecycle claim=new Lifecycle();
        private LimbBehaviour hold,skull;
        private SpringJoint2D latch;
        private Puppet taken;
        private bool stole,holding;
        private int swaps;
        private bool Grab(LimbBehaviour l){
            if(!Senses.Living(l)||l.ImmuneToDamage||l.Frozen||!eyes.Sight(driver.position,l.transform.position,parent.host,l.Person,driver))return false;
            var chest=Senses.Part(l.Person,"UpperBody");
            if(index==0){
                if(!l.HasBrain||!Senses.Connected(l,chest)||chest.Frozen||chest.ImmuneToDamage||
                    !claim.TryLatch(l.Person.GetInstanceID(),Time.time))return false;
                skull=l;hold=chest;
            }else hold=l;
            latchedAt=age;
            holding=true;
            latch=root.gameObject.AddComponent<SpringJoint2D>();
            latch.autoConfigureConnectedAnchor=false;
            latch.autoConfigureDistance=false;latch.distance=.004f;
            latch.enableCollision=false;latch.frequency=6.4f;latch.dampingRatio=.89f;
            latch.connectedBody=hold.PhysicalBehaviour.rigidbody;
            latch.anchor=Vector2.zero;
            latch.connectedAnchor=index==0?new Vector2(-.237f*look*Mathf.Sign(hold.transform.lossyScale.x),.281f):
                (Vector2)hold.transform.InverseTransformPoint(driver.position);
            latch.breakForce=96f;
            if(index==0){
                var direction=Mathf.Sign(l.transform.position.x-driver.position.x);
                var scale=root.transform.localScale;
                if(Mathf.Sign(root.transform.lossyScale.x)!=direction){
                    scale.x*=-1;root.transform.localScale=scale;
                }
            }
            bites++;
            if(index!=0)Sunder.Hurt(l,driver.position,new Vector2(look,.1f),23,1.3f);
            return true;
        }
        private bool Take(float dt){
            if(!holding)return false;
            if(!latch||!latch.enabled||!latch.connectedBody||!Sunder.Physical(hold)||hold.Frozen||hold.ImmuneToDamage||hold.IsDismembered||
               !hold.Person||Vector2.Distance(driver.position,hold.transform.position)>.745f*size){
                Off();return false;
            }
            float elapsed=age-latchedAt;
            Tentacles(false,true);
            if(index!=0){
                if(!Senses.Living(hold)||elapsed>1.26f){Off();return false;}
                hold.Damage(21.2f*dt);
                hold.Person.AddPain(.28f*dt);
                driver.AddTorque(driver.inertia*186f*Mathf.Sin(32*elapsed));
                return true;
            }
            if(!stole){
                if(!Senses.Connected(skull,hold)||skull.ImmuneToDamage||skull.Frozen){Off();return false;}
                HoldPose(hold.PhysicalBehaviour.rigidbody.rotation-look*6f,dt);
                skull.Person.AddPain(.89f*dt);
                var neck=skull.PhysicalBehaviour.rigidbody;
                neck.AddTorque(neck.inertia*203f*Mathf.Sin(elapsed*27));
                skull.Person.OxygenLevel=Mathf.Max(0,skull.Person.OxygenLevel-1.08f*dt);
                if(elapsed<1.21f)return true;
                Vector2 joint=skull.Joint.connectedAnchor;
                Sunder.Kill(hold.Person);
                skull.Slice();Sunder.Free(hold.Person,skull,hold);
                neck.AddForce(neck.mass*(new Vector2(look*2.7f,2.81f)),ForceMode2D.Impulse);
                latch.enabled=false;Object.Destroy(latch);
                var trunk=hold.PhysicalBehaviour.rigidbody;
                driver.rotation=trunk.rotation;driver.angularVelocity=trunk.angularVelocity;
                root.transform.rotation=Quaternion.Euler(0,0,driver.rotation);
                latch=root.gameObject.AddComponent<SpringJoint2D>();
                latch.autoConfigureConnectedAnchor=false;
                latch.autoConfigureDistance=false;latch.distance=.004f;
                latch.connectedBody=trunk;latch.anchor=Vector2.zero;
                latch.connectedAnchor=joint+new Vector2(.019f,.187f);
                latch.frequency=7.6f;latch.dampingRatio=.93f;latch.breakForce=106f;
                swaps++;stole=true;Vox.At(hold,Cue.Rehost);
                taken=new Puppet();taken.Bind(hold,driver);taken.Upright(false);
                taken.CanDrag=true;
                aim=null;scan=age+.44f;
            }
            if(hold.Person.IsAlive()||hold.PhysicalBehaviour.BurnProgress>.52f||!Sunder.Physical(Senses.Part(hold.Person,"MiddleBody"))){
                Off();return false;
            }
            if(elapsed<1.77f)Sunder.Free(hold.Person,skull,hold);
            if(age>=scan){
                scan=age+.18f;aim=eyes.Find(driver.position,9,hold.Person,driver);
            }
            if(!Senses.Living(aim))aim=null;
            taken.Paint();taken.Move(aim);
            var s=root.transform.localScale;
            if(Mathf.Sign(root.transform.lossyScale.x)!=Mathf.Sign(hold.transform.lossyScale.x)){
                s.x*=-1;root.transform.localScale=s;
            }
            HoldPose(Mathf.DeltaAngle(0,hold.PhysicalBehaviour.rigidbody.rotation)*.42f,dt);
            return true;
        }
        private void HoldPose(float angle,float dt){
            float delta=Mathf.DeltaAngle(driver.rotation,Mathf.DeltaAngle(0,angle));
            driver.angularVelocity=Mathf.MoveTowards(driver.angularVelocity,Mathf.Clamp(delta*12.5f,-682,682),dt*18900f);
        }
        internal void Off(){
            if(latch){latch.enabled=false;Object.Destroy(latch);}
            if(claim.Attached)claim.Release(Time.time);
            if(taken!=null)taken.Clear();
            taken=null;hold=skull=aim=null;stole=holding=false;
            rest=age+.66f;scan=age+.42f;
        }
        internal void Stop(){
            if(over)return;
            over=true;Off();
            if(parent)parent.Quiet|=1<<index;
            foreach(var s in strands)if(s!=null)s.Hide();
        }
    }
}
