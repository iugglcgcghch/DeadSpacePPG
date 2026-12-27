using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        private ClaimedGun frontGun,backGun;
        private int gunArm,burst;
        private ClaimedGun barrel;
        private float aiming,shotDelay,kick,upperAngle,lowerAngle,sightError;
        private float gunSnap;
        internal int Rounds {get;private set;}
        internal float AimError {get{return sightError;}}
        internal void Arm(ClaimedGun a,ClaimedGun b)
        {
            frontGun=a;backGun=b;
            aiming=kick=gunSnap=0;shotDelay=.31f;
            gunArm=burst=Rounds=0;barrel=null;
        }
        private bool ClearMuzzle(Vector2 start,Vector2 end,LimbBehaviour mark,bool stock=false)
        {
            Vector2 delta=end-start;
            int n=Physics2D.RaycastNonAlloc(start,delta.normalized,hits,delta.magnitude);
            for(int j=0;j<n;j++){
                var c=hits[j].collider;
                if(!c||c.isTrigger||c.attachedRigidbody==rider)continue;
                var r=c.attachedRigidbody;
                if(r && ((frontGun!=null&&frontGun.Owns(r))||(backGun!=null&&backGun.Owns(r))))continue;
                var limb=r?r.GetComponent<LimbBehaviour>():null;
                if(limb&&limb.Person==mark.Person)continue;
                if(!limb&&HeldGear.InHand(r))continue;
                if(limb&&limb.Person==person && (stock||hits[j].distance<.06f))continue;
                return false;
            }
            return true;
        }
        private bool ClearStepBack(float face)
        {
            float below;
            if(!Support(out below,-.51f*face)||Mathf.Abs(below-floor)>.20f*size)return false;
            int count=Physics2D.RaycastNonAlloc(rb[Pelvis].position,Vector2.left*face,hits,.53f*size);
            for(int i=0;i<count;i++){
                var c=hits[i].collider;
                if(!c||c.isTrigger)continue;
                var r=c.attachedRigidbody;
                if(r&&(r==rider||barrel.Owns(r)))continue;
                var l=r?r.GetComponent<LimbBehaviour>():null;
                if(l&&l.Person==person)continue;
                return false;
            }
            return true;
        }
        private bool UseGun(LimbBehaviour target,float dx,float dt)
        {
            ClaimedGun current=null;
            int arm=0;
            if(frontGun!=null&&frontGun.Linked&&Link(FrontArm,Rib)&&Link(FrontArm+1,FrontArm)){current=frontGun;arm=FrontArm;}
            else if(backGun!=null&&backGun.Linked&&Link(BackArm,Rib)&&Link(BackArm+1,BackArm)){current=backGun;arm=BackArm;}
            shotDelay-=dt;
            kick=Mathf.MoveTowards(kick,0,dt*4.7f);
            if(barrel!=current){burst=0;aiming=0;barrel=current;gunSnap=0;}
            gunArm=arm;
            if(barrel==null||!barrel.Ready||!target||Mathf.Abs(dx)<1.07f||rise<.8f||activeArm!=0)
            {aiming=Mathf.MoveTowards(aiming,0,dt*4);burst=0;return false;}
            if(!target.Person||!target.Person.IsAlive())return false;
            aiming=Mathf.MoveTowards(aiming,1,dt*1.86f);
            float side=Mathf.Sign(dx);
            var targetRb=target.PhysicalBehaviour.rigidbody;
            Vector2 mark=targetRb.position+targetRb.velocity*.08f;
            float wobble=(Mathf.Sin(3.6f*clock)*7f+Mathf.Sin(7.33f*clock)*2.95f)*side;
            Vector2 muzzle=barrel.BarrelPosition;
            Vector2 line=barrel.BarrelDirection.normalized;
            Vector2 to=mark-muzzle;
            if(to.sqrMagnitude<.15f){aiming=0;burst=0;return true;}
            float twist=Vector2.SignedAngle(line,to);
            sightError=twist;
            float desired=twist+wobble+side*kick*13.5f;
            float fore=rb[arm+1].rotation+desired;
            float bearing=Mathf.Atan2(to.y,to.x)*Mathf.Rad2Deg;
            float upper=bearing+90f-15f*facing+kick*side*11;
            float curl=Mathf.Clamp(facing*Mathf.DeltaAngle(upper,fore),4,103);
            lowerAngle=fore;
            upperAngle=fore-curl*facing;
            gunSnap=desired;
            if(aiming<.97f||Time.timeScale<=0||shotDelay>0||Mathf.Abs(twist)>11.7f||
               Mathf.Abs(barrel.Phys.rigidbody.angularVelocity)>136f)return true;
            if(!ClearMuzzle(rb[Rib].position,muzzle,target,true)||!ClearMuzzle(muzzle,mark,target))return true;
            if(burst<=0)burst=barrel.Automatic?3:2;
            if(!barrel.Shoot())return true;
            Rounds++;kick=1;burst--;
            shotDelay=burst>0?Mathf.Max(.19f,barrel.FireDelay+.055f):1.55f+.32f*Mathf.Abs(Mathf.Sin(clock));
            return true;
        }
        private void SteerGun(int arm,ref float a,ref float b)
        {
            if(gunArm!=arm||aiming<=0||barrel==null||!barrel.Ready)return;
            float weight=Mathf.SmoothStep(0,1,aiming);
            a=Mathf.LerpAngle(a,upperAngle,weight);
            b=Mathf.LerpAngle(b,lowerAngle,weight);
            Rigidbody2D weapon=barrel.Phys.rigidbody;
            if(!weapon||!weapon.simulated||weapon.bodyType!=RigidbodyType2D.Dynamic)return;
            float spin=Mathf.Clamp(gunSnap*660f-weapon.angularVelocity*38f,-17400,17400);
            weapon.AddTorque(weapon.inertia*spin*Mathf.Deg2Rad*weight);
            weapon.AddForce(weapon.mass*weight*(-Physics2D.gravity*weapon.gravityScale+.98f*(Vector2.right*travel-weapon.velocity)));
        }
    }
}
