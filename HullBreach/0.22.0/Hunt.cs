using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        private readonly Collider2D[] strikeArea=new Collider2D[48];
        private int activeArm, nextArm;
        private LimbBehaviour prey;
        private float strikeAge, rest, strikeSide, lockedAngle, crouch, thrust, wind;
        private bool spent;
        private Vector2 oldTip,cutVector;
        private float edgeSpeed;
        internal int Attacks { get; private set; }
        internal int Impacts { get; private set; }
        private bool CanSwing(int arm)
        {
            return Link(arm,Rib) && Link(arm+1,arm) && (Armoured || (!parts[arm].Broken && !parts[arm+1].Broken));
        }
        private void ResetHunt()
        {
            rest=crouch=thrust=wind=0;
            Attacks=Impacts=activeArm=0;
            nextArm=FrontArm;
            prey=null;
        }
        private void Recover(float pause)
        {
            activeArm=0;prey=null;
            thrust=wind=0;
            rest=pause;
        }
        private LimbBehaviour PickMark(LimbBehaviour seen)
        {
            var p=seen.Person;
            LimbBehaviour best=seen;
            float score=50;
            bool ankles=crawling||(form==Build.Runner&&seen.name.StartsWith("LowerLeg"));
            foreach(var l in p.Limbs)
            {
                if(!l || !l.PhysicalBehaviour || !l.PhysicalBehaviour.rigidbody ||
                    !l.gameObject.activeInHierarchy || l.IsDismembered || l.PhysicalBehaviour.isDisintegrated ||
                    (!l.HasBrain && l.RoughClassification!=LimbBehaviour.BodyPart.Torso && !(ankles&&l.name.StartsWith("LowerLeg")))) continue;
                float d=(l.PhysicalBehaviour.rigidbody.position-rb[Rib].position).magnitude/size;
                float k=d+(l.HasBrain?(Attacks%2==1?-.55f:.22f):l.name=="UpperBody"?-.16f:0);
                if(ankles&&l.name.StartsWith("LowerLeg"))k-=.6f;
                if(k<score){score=k;best=l;}
            }
            return best;
        }
        private bool ClearArc(Vector2 origin, Vector2 to,PersonBehaviour victim)
        {
            return Arc(origin,to,victim,true);
        }
        private bool Arc(Vector2 origin,Vector2 to,PersonBehaviour victim,bool looking)
        {
            var gap=to-origin;
            int count=Physics2D.RaycastNonAlloc(origin,gap.normalized,hits,gap.magnitude);
            for(int i=0;i<count;i++)
            {
                var c=hits[i].collider;
                if(!c||c.isTrigger||(rider&&c.attachedRigidbody==rider)||(carried&&c.attachedRigidbody==carried)||(cutter&&c.attachedRigidbody==cutter))continue;
                var l=c.attachedRigidbody?c.attachedRigidbody.GetComponent<LimbBehaviour>():null;
                if(l && (l.Person==victim||l.Person==person))continue;
                if(looking&&!l&&HeldGear.InHand(c.attachedRigidbody))continue;
                return false;
            }
            return true;
        }
        private Vector2 Tip()
        {
            if(carried&&tool&&activeArm==FrontArm)return carried.transform.TransformPoint(new Vector3(.105f,.302f,0));
            if(Armoured&&growth!=null)return growth.Tip(activeArm==FrontArm?0:1);
            return parts[activeArm+1].transform.TransformPoint(new Vector3(Armoured?-.089f:.025f,Armoured?-.779f:tool&&activeArm==FrontArm?-.609f:-.287f,0));
        }
        private static float Ramp(float low,float high,float t){return Mathf.SmoothStep(0,1,(t-low)/(high-low));}
        private void Fight(LimbBehaviour seen,float dx,float dt)
        {
            rest-=dt;
            float low=seen && Mathf.Abs(dx)<1.65f ? Mathf.InverseLerp(1.10f,.38f,(seen.transform.position.y-floor)/size) : 0;
            crouch=Mathf.MoveTowards(crouch,low,dt*2.75f);
            if(activeArm==0 && seen && dx*facing>=-.025f && rest<=0 && rise>=.96f && Mathf.Abs(dx)<(Ripping?(crawling?1.788f:1.69f):Armoured?1.48f:tool?1.51f:1.03f))
            {
                int hand=tool?FrontArm:nextArm;
                if(!CanSwing(hand))hand=hand==FrontArm?BackArm:FrontArm;
                if (!CanSwing(hand))return;
                var mark=PickMark(seen);
                var p=mark.PhysicalBehaviour.rigidbody.position;
                if(!ClearArc(rb[Rib].position,p,seen.Person) || p.y>rb[Rib].position.y+1.03f*size)return;
                activeArm=hand;
                strikeSide=facing;
                nextArm=hand==FrontArm?BackArm:FrontArm;
                prey=mark;strikeAge=0;spent=false;Attacks++;
                Vox.At(parts[Rib],tool?Cue.Axe:Armoured?Cue.Slasher:Cue.Hands);
                flash=1;
                oldTip=Tip();edgeSpeed=0;cutVector=Vector2.zero;
            }
            if(activeArm==0)return;
            bool through=Armoured&&spent;
            if(!CanSwing(activeArm)||(!through&&(!prey||!prey.Person||!prey.Person.IsAlive()||prey.IsDismembered ||
                !prey.gameObject.activeInHierarchy || !prey.PhysicalBehaviour || prey.PhysicalBehaviour.isDisintegrated)))
            { Recover(.74f);return; }
            if(!spent&&(strikeSide!=facing||(prey.transform.position.x-rb[Rib].position.x)*facing<-.15f*size)){
                Recover(.239f);return;
            }
            strikeAge+=dt;
            float t=strikeAge;
            if(t>(Armoured?.93f:1.08f)){Recover(Armoured?.68f:1.04f);return;}
            wind=Ramp(0,.24f,t)*(1-Ramp(.31f,.47f,t));
            thrust=Ramp(.31f,.53f,t)*(1-Ramp(.76f,1.08f,t));
            if(Armoured){
                wind=Ramp(0,.195f,t)*(1-Ramp(.247f,.364f,t));
                thrust=Ramp(.265f,.396f,t)*(1-Ramp(.621f,.93f,t));
            }
            if(!through&&t<.53f){
                var toward=(Vector2)prey.transform.position-rb[Rib].position;
                lockedAngle=Mathf.Clamp(Mathf.Atan2(Mathf.Abs(toward.x),-toward.y)*Mathf.Rad2Deg,8,143);
            }
            var tip=Tip();
            if(Armoured&&t>.25f){
                edgeSpeed=Mathf.Max(0,edgeSpeed-dt*24f);
                var motion=(tip-oldTip)/dt;
                float speed=motion.magnitude/size;
                if(speed>edgeSpeed){cutVector=motion;edgeSpeed=speed;}
            }
            if(!(tool&&activeArm==FrontArm)&&!spent&&t>=(Armoured?.294f:.38f)&&t<=(Armoured?.75f:.93f))TryCut(tip);
            oldTip=tip;
        }
        private void StrikePose(int arm,ref float upper,ref float lower)
        {
            if(activeArm!=arm)return;
            if(Armoured||(tool&&arm==FrontArm)){
                float edge=lockedAngle+(tool?-13f:-5f)-Mathf.Max(0,strikeAge-.58f)*99f;
                if(Armoured){
                    float follow=Ramp(.369f,.667f,strikeAge);
                    float reach=Ramp(.28f,.406f,strikeAge)*(1-Ramp(.68f,.93f,strikeAge));
                    float down=lockedAngle-10f-30f*follow;
                    upper=Mathf.LerpAngle(Mathf.LerpAngle(upper,strikeSide*146f-facing*7f,wind),strikeSide*down-facing*7f,thrust);
                    lower=Mathf.LerpAngle(Mathf.LerpAngle(lower,strikeSide*166f+facing*14f,wind),strikeSide*(down-6f*follow)+facing*8f,reach);
                    return;
                }
                float whip=Ramp(.303f,.59f,strikeAge)*(1-Ramp(.78f,1.08f,strikeAge));
                upper=Mathf.LerpAngle(Mathf.LerpAngle(upper,strikeSide*151f-facing*18f,wind),strikeSide*edge-facing*7f,thrust);
                lower=Mathf.LerpAngle(Mathf.LerpAngle(lower,strikeSide*151f+facing*20f,wind),strikeSide*edge+facing*9f,whip);
                return;
            }
            float attack=lockedAngle-Mathf.Max(0,strikeAge-.64f)*62f;
            float angle=strikeSide*attack;
            float a=Mathf.LerpAngle(upper,strikeSide*(-32f),wind);
            float b=Mathf.LerpAngle(lower,strikeSide*(-32f)+facing*96f,wind);
            upper=Mathf.LerpAngle(a,angle-facing*6f,thrust);
            lower=Mathf.LerpAngle(b,angle+facing*6f,thrust);
        }
        private void TryCut(Vector2 tip)
        {
            var arm=rb[activeArm+1];
            float radius=(Armoured?.073f:.115f)*size;
            Vector2 origin=rb[Rib].position;
            var h=prey.Person;
            var blade=crawling&&Ripping&&growth!=null?growth.EdgeAt(activeArm==FrontArm?0:1):null;
            if(!blade&&!Arc(origin,tip,h,false))return;
            Vector2 mid=Vector2.Lerp(arm.position,tip,Armoured?.58f:.72f);
            Vector2 travel=tip-oldTip;
            var count=blade?Physics2D.OverlapCircleNonAlloc(blade.bounds.center,blade.bounds.extents.magnitude+radius,strikeArea)
                           :Physics2D.OverlapCircleNonAlloc(mid,radius+size*(Armoured?.38f:.22f),strikeArea);
            LimbBehaviour chosen=null;
            Vector2 point=tip;
            float best=99;
            for(int j=0;j<count;j++){
                var c=strikeArea[j];
                if(!c || c.isTrigger || !c.attachedRigidbody) continue;
                var l=c.attachedRigidbody.GetComponent<LimbBehaviour>();
                if(!l || l.Person!=h || l.IsDismembered || !l.PhysicalBehaviour || l.PhysicalBehaviour.isDisintegrated) continue;
                Vector2 p=c.ClosestPoint(tip);
                float q=Mathf.Clamp01(Vector2.Dot(p-oldTip,travel)/(travel.sqrMagnitude+.00001f));
                float d=Mathf.Min((p-(oldTip+travel*q)).magnitude,(c.ClosestPoint(mid)-mid).magnitude);
                if(Armoured){
                    Vector2 basePos=(Vector2)parts[activeArm+1].transform.TransformPoint(0,-.16f,0);
                    Vector2 edge=tip-basePos;
                    float f=Mathf.Clamp01(Vector2.Dot((Vector2)c.bounds.center-basePos,edge)/(edge.sqrMagnitude+.00001f));
                    Vector2 near=basePos+edge*f;
                    Vector2 closest=c.ClosestPoint(near);
                    float gap=(closest-near).magnitude;
                    if(gap<d || gap<.075f*size){d=gap; p=closest;}
                }
                if(blade){
                    var contact=blade.Distance(c);
                    if(contact.isValid&&contact.distance<=.024f*size){p=contact.pointB;d=Mathf.Max(0,contact.distance);}
                }
                if(d>radius)continue;
                float score=d/size-(l==prey?.19f:l.HasBrain?.07f:l.RoughClassification==LimbBehaviour.BodyPart.Torso?.046f:0);
                if(score<best){chosen=l;point=p;best=score;}
            }
            if(!chosen || !Arc(origin,point,h,false))return;
            spent=true;
            if(chosen.ImmuneToDamage)return;
            var struck=chosen.PhysicalBehaviour.rigidbody;
            var impulse=(point-origin).normalized;
            if(impulse.sqrMagnitude<.1f)impulse=Vector2.right*strikeSide;

            if(Armoured){
                if(Edge.Strike(chosen,point,impulse,cutVector,edgeSpeed,1)){
                    Impacts++;
                    arm.AddForce(-impulse*arm.mass*1.69f,ForceMode2D.Impulse);
                    flash=.97f;
                }
                return;
            }
            Impacts++;
            float factor=tool&&activeArm==FrontArm?1.28f:1;
            struck.AddForce(impulse*(Mathf.Min(.24f,struck.mass)*3.35f*factor),ForceMode2D.Impulse);
            arm.AddForce(-impulse*arm.mass*1.1f,ForceMode2D.Impulse);
            chosen.Damage(31f*factor);
            if(chosen.SkinMaterialHandler)
                chosen.SkinMaterialHandler.AddDamagePoint(DamageType.Stab,point,2.6f);
            if(chosen.CirculationBehaviour && !chosen.CirculationBehaviour.ImmuneToDamage)
                chosen.CirculationBehaviour.Cut(point,-impulse);
            h.AddPain(.29f);
            flash=.83f;
        }
    }
}
