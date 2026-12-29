using UnityEngine;

namespace ShadowHitchhiker
{
    public partial class Hitchhiker
    {
        private LimbBehaviour skull,nearHand,farHand;
        private void Resist(LimbBehaviour hand,float when,float weight)
        {
            if(!Intact(hand)||hand.Broken||hand.Frozen||!hand.Joint||!hand.Joint.enabled||!hand.Joint.connectedBody||
                chest.Person.Consciousness<.36f||claimTime<when)return;
            Rigidbody2D arm=hand.PhysicalBehaviour.rigidbody;
            var shoulder=hand.Joint.connectedBody.GetComponent<LimbBehaviour>();
            if(!Intact(shoulder)||shoulder.Broken||!shoulder.Joint||shoulder.Joint.connectedBody!=hook.connectedBody)return;
            float t=claimTime-when;
            float effort=Tissue.Ease(0,.32f,t)*(.82f+.18f*Mathf.Sin(t*13f));
            Vector2 palm=hand.transform.TransformPoint(0,-.172f,0);
            Vector2 to=body.position-palm;
            Vector2 push=Vector2.ClampMagnitude(to*177f+(body.velocity-arm.GetPointVelocity(palm))*15f,72f);
            Vector2 force=arm.mass*push*effort*weight;
            arm.AddForceAtPosition(force,palm);
            hook.connectedBody.AddForceAtPosition(-force,body.position);
        }
        private bool startedAlive,seated,severed,cutRequested;
        private float claimTime,gripTime,sideOnNeck,fuse,cutAt;
        private Vector2 socket;
        private bool OnNeck()
        {
            if(!skull||!skull.PhysicalBehaviour||skull.PhysicalBehaviour.isDisintegrated||!skull.gameObject.activeInHierarchy)return false;
            return skull.Joint && skull.Joint.enabled && skull.Joint.connectedBody==hook.connectedBody;
        }
        private void Attach(LimbBehaviour l)
        {
            if(!CanClaim(l))return;
            var person=l.Person;
            skull=nearHand=farHand=null;
            foreach(var part in person.Limbs)if(part){
                if(part.HasBrain)skull=part;
                if(part.name=="LowerArmFront")nearHand=part;
                if(part.name=="LowerArm")farHand=part;
            }
            startedAlive=person.IsAlive();
            if(startedAlive&&(!skull||!Intact(skull)||skull.ImmuneToDamage||skull.Frozen))return;
            if(skull&&skull.Joint&&skull.Joint.enabled&&skull.ImmuneToDamage)return;
            if(!cycle.TryLatch(person.GetInstanceID(),Time.time))return;
            Vox.At(physical,Cue.Creeper);
            chest=l;
            var anchor=chest.PhysicalBehaviour.rigidbody;
            var point=(Vector2)chest.transform.InverseTransformPoint(body.position);
            var away=chest.transform.InverseTransformVector(Vector3.up);
            sideOnNeck=Mathf.Abs(away.x)>.35f?Mathf.Sign(away.x):Mathf.Sign(point.x);
            claimTime=fuse=0;
            cutRequested=seated=severed=false;
            goal=null;
            SoftenContact(person);
            Depth(person);
            body.velocity=anchor.GetPointVelocity(body.position);
            body.angularVelocity=anchor.angularVelocity;
            body.rotation=anchor.rotation;
            hook=gameObject.AddComponent<FixedJoint2D>();
            hook.enabled=false;
            hook.autoConfigureConnectedAnchor=false;
            hook.connectedBody=anchor;
            hook.anchor=Vector2.zero;
            hook.connectedAnchor=point;
            hook.enableCollision=false;
            hook.breakForce=320f;
            hook.breakTorque=48f;
            hook.enabled=true;
            socket=OnNeck()?skull.Joint.connectedAnchor:new Vector2(0,.12f);
            gripTime=OnNeck()?(startedAlive?2.34f:1.18f):.53f;
            if(!OnNeck())skull=null;
            nextPulse=Time.time+gripTime+.8f;
            nextScan=0;
        }
        private void TakeOver()
        {
            float dt=Time.fixedDeltaTime;
            claimTime+=dt;
            if(cutRequested){aGun.Hold();bGun.Hold();}
            if(!chest.Joint||!chest.Joint.connectedBody||chest.ImmuneToDamage||
                (body.position-hook.connectedBody.position).sqrMagnitude>1.44f*Mathf.Pow(chest.transform.lossyScale.y,2))
            {Release();return;}
            if(!startedAlive&&chest.Person.IsAlive()){Release();return;}
            float size=Mathf.Max(.2f,Mathf.Abs(transform.lossyScale.y/chest.transform.lossyScale.y));
            Vector2 seat=socket+Vector2.up*(.159f*size);
            if(!severed){
                Vector2 head=socket+Vector2.up*.158f;
                if(OnNeck())head=chest.transform.InverseTransformPoint(skull.transform.position);
                Vector2 perch=head+new Vector2(sideOnNeck*(.184f+.13f*size),.015f);
                if(!skull)perch=seat+new Vector2(sideOnNeck*.135f,.06f);
                hook.connectedAnchor=Vector2.MoveTowards(hook.connectedAnchor,perch,dt*2.55f);
                face=-sideOnNeck*Mathf.Sign(chest.transform.lossyScale.x);
                if(claimTime<gripTime){
                    if(startedAlive&&OnNeck()){
                        Resist(nearHand,.26f,1.06f);
                        Resist(farHand,.69f,.71f);
                        if(!skull||skull.ImmuneToDamage||!Intact(skull)){Release();return;}
                        float wave=Mathf.Sin(claimTime*18f);
                        if(claimTime>.36f) {
                            var headRb=skull.PhysicalBehaviour.rigidbody;
                            headRb.AddTorque(headRb.inertia*(wave*128f-sideOnNeck*43f));
                            hook.connectedBody.AddForce(Vector2.right*(.64f*wave));
                            if(Mathf.Repeat(claimTime,.43f)<dt)chest.Person.AddPain(.082f);
                        }
                    }
                    return;
                }
                if(!cutRequested){
                    cutAt=claimTime;
                    cutRequested=true;
                    aGun.Remember(nearHand,shell);bGun.Remember(farHand,shell);
                    if(OnNeck()){
                        if(!Intact(skull)||skull.ImmuneToDamage||skull.Frozen){Release();return;}
                        skull.Slice();
                        return;
                    }
                }
                if(OnNeck()){
                    if(claimTime-cutAt>.48f)Release();
                    return;
                }
                if(skull&&skull.PhysicalBehaviour&&skull.PhysicalBehaviour.rigidbody&&!skull.PhysicalBehaviour.isDisintegrated){
                    var old=skull.PhysicalBehaviour.rigidbody;
                    foreach(var tether in chest.Person.GetComponentsInChildren<GoreStringBehaviour>())
                    {
                        if(!tether||!tether.Joint)continue;
                        var from=tether.Joint.attachedRigidbody;
                        if((from==old&&tether.Other==hook.connectedBody)||(from==hook.connectedBody&&tether.Other==old))
                            tether.DestroyJoint();
                    }
                    float dx=Mathf.Sign(old.position.x-chest.transform.position.x);
                    if(Mathf.Abs(old.position.x-chest.transform.position.x)<.08f)dx=face;
                    old.AddForce(old.mass*new Vector2(dx*2.25f,2.68f),ForceMode2D.Impulse);
                    old.angularVelocity+=-dx*319f;
                }
                severed=true;Vox.At(physical,Cue.Nest);
                cutAt=claimTime;
                skull=null;
            }
            float elapsed=claimTime-cutAt;
            if(elapsed<.15f)return;
            hook.connectedAnchor=Vector2.MoveTowards(hook.connectedAnchor,seat,dt*1.15f);
            if(elapsed<.52f||(hook.connectedAnchor-seat).sqrMagnitude>.0002f) return;
            if(chest.Person.IsAlive()){
                if(elapsed>1.2f)Release();
                return;
            }
            face=Mathf.Sign(chest.transform.lossyScale.x);
            seated=true;fuse=0;Vox.At(chest,Cue.Host);
            puppet.Bind(chest,body);
            puppet.Arm(aGun,bGun);puppet.Observe();
        }
    }
}
