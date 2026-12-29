using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class SwarmInfector : Swarmer
    {
        private static Sprite sack,spark;
        private static readonly Sprite[] gulp=new Sprite[7];
        private LimbBehaviour jaw,chest;
        private Segment pearl;
        private float feeding;
        private bool converted,climbing;
        private int takes;
        public bool Worker;
        protected override float Clearance{get{return .123f;}}
        internal static void Catalogue(){
            for(int j=0;j<gulp.Length;j++)gulp[j]=ModAPI.LoadSprite("art-gulp"+j+".png",3.64f,true);
            sack=ModAPI.LoadSprite("art-amber.png",3.64f,true);
            spark=ModAPI.LoadSprite("art-gleam.png",3.48f,true);
            Spawn<SwarmInfector>("Swarm Infector","Seeks bodies first, then living humans. Shake it off or activate it to escape. Activate it while loose to switch between a Slasher (gold) and a Waster (red).","art-scurry.png");
        }
        protected override void Awake(){
            base.Awake();
            if(!enabled)return;
            art.sprite=sack;core.radius=.078f;core.offset=new Vector2(0,.014f);
            phys.InitialBounds=art.bounds;phys.BakeColliderGridPoints();
            pearl=new Segment(transform,spark,art,3,1.19f);
            pearl.Hide();
        }
        protected override void Start(){
            base.Start();Dye();
        }
        private void Dye(){
            if(art&&!Crushed)art.color=Worker?new Color(1.03f,.50f,.41f):Color.white;
        }
        public override void Use(ActivationPropagation pulse){
            if(attached){base.Use(pulse);return;}
            if(dead||converted)return;
            Worker=!Worker;Dye();
        }
        protected override float Spread {get{return 1.46f*(1-Tissue.Ease(.09f,.49f,feeding));}}
        protected override LimbBehaviour Search(){
            if(!chain.CanSearch(Time.time)||converted)return null;
            int n=Physics2D.OverlapCircleNonAlloc(rb.position,7.95f*Size,eyes.near);
            LimbBehaviour found=null;
            float best=float.MaxValue;
            for(int i=0;i<n;i++){
                var c=eyes.near[i];
                if(!c||!c.attachedRigidbody)continue;
                var upper=c.attachedRigidbody.GetComponent<LimbBehaviour>();
                if(!upper||upper.name!="UpperBody"||!Infector.Usable(upper,false,true))continue;
                Vector2 point=upper.transform.position;
                float score=(rb.position-point).sqrMagnitude/(Size*Size)+(upper.Person.IsAlive()?100:0);
                if(score<best&&eyes.Sight(rb.position,point,null,upper.Person,rb)){
                    best=score;found=upper;
                }
            }
            return found;
        }
        protected override bool Valid(LimbBehaviour l){
            if(converted||!Senses.Solid(l)||l.ImmuneToDamage||l.Frozen||l.IsAndroid)return false;
            if(chain.Attached)
                return chest&&jaw&&l.Person==chest.Person&&Infector.Usable(chest,true,true);
            if(!chain.CanSearch(Time.time))return false;
            if(aim&&aim.Person!=l.Person&&aim.Person&&!aim.Person.IsAlive()&&l.Person.IsAlive())return false;
            var upper=l.name=="UpperBody"?l:Senses.Part(l.Person,"UpperBody");
            return Infector.Usable(upper,false,true);
        }
        private void OnCollisionStay2D(Collision2D contact){
            if(!aim||pending||attached||converted||!Mobile||Grasped||
                !chain.CanSearch(Time.time)||!contact.rigidbody)return;
            var hit=contact.rigidbody.GetComponent<LimbBehaviour>();
            if(!hit||!hit.Person||hit.Person!=aim.Person||hit.Person.IsAlive())return;
            if(Valid(hit))pending=hit;
        }
        protected override bool Request(LimbBehaviour l){
            if(!chain.TryLatch(l.Person.GetInstanceID(),Time.time))return false;
            chest=Senses.Part(l.Person,"UpperBody");jaw=Senses.Part(l.Person,"Head");
            feeding=0;climbing=false;takes++;
            return true;
        }
        protected override void Release(){
            chain.Release(Time.time);
            jaw=chest=null;feeding=0;
            if(art)art.sprite=sack;
            if(pearl!=null&&pearl.sprite)pearl.Hide();
        }
        protected override void Meal(LimbBehaviour limb,float duration){
            if(!chest||!jaw||!grip||!grip.connectedBody){Fall(true);return;}
            float dt=Time.fixedDeltaTime;
            float scale=Mathf.Clamp(Mathf.Abs(chest.transform.lossyScale.y),.4f,3f);
            var mouth=(Vector2)jaw.transform.TransformPoint(.127f,-.066f,0);
            Vector2 point=grip.connectedBody.transform.TransformPoint(grip.connectedAnchor);
            if(!climbing&&Vector2.Distance(point,chest.transform.position)<.29f*scale){
                climbing=true;
                Transfer(chest,point);
            }
            var destination=climbing?mouth:(Vector2)chest.transform.position;
            Vector2 travel=destination-point;
            if(!eyes.Sight(rb.position,destination,null,limb.Person,rb)&&duration>.33f){Fall(true);return;}

            if(duration>5.24f||(point-rb.position).sqrMagnitude>.227f*scale*scale){Fall(true);return;}
            if(duration>.115f){
                point=Vector2.MoveTowards(point,destination,dt*scale*(climbing?1.09f:1.37f));
                grip.connectedAnchor=grip.connectedBody.transform.InverseTransformPoint(point);
                if(travel.sqrMagnitude>.008f)art.flipX=transform.InverseTransformPoint(destination).x<0;
            }
            float tolerance=feeding>0?.158f:.121f;
            if(!climbing||Vector2.Distance(mouth,rb.position)>tolerance*scale){feeding=0;art.sprite=sack;pearl.Hide();return;}
            Transfer(jaw,point);
            feeding+=dt;
            if(feeding>.092f)art.sprite=gulp[Mathf.Min(6,(int)((feeding-.092f)*14.03f))];
            float enter=Tissue.Ease(.345f,.61f,feeding);
            var throat=(Vector2)jaw.transform.TransformPoint(.025f,-.159f,0);
            pearl.Spot(transform.InverseTransformPoint(Vector2.Lerp(mouth,throat,enter)),
                Tissue.Ease(.09f,.329f,feeding)*(.753f+.126f*Mathf.Cos(23*feeding)));
            pearl.tr.rotation=jaw.transform.rotation;
            if(feeding<.594f)return;
            var person=limb.Person;
            if(!Infector.Usable(chest,true,true)){Fall(true);return;}
            var top=jaw.PhysicalBehaviour.rigidbody;
            var neck=chest.PhysicalBehaviour.rigidbody;
            Sunder.Kill(person);Vox.At(chest,Cue.Burrow);
            top.AddTorque(top.inertia*(-8.56f)*Mathf.Sign(chest.transform.lossyScale.x),ForceMode2D.Impulse);
            neck.AddForce(Vector2.up*(1.24f*scale*neck.mass),ForceMode2D.Impulse);
            var shed=chest.gameObject.AddComponent<ThroatPulse>();
            shed.Begin(chest,spark);
            converted=true;Fall(false);
            if(Worker){
                var worker=person.gameObject.AddComponent<Waster>();
                worker.Converted=worker.Fresh=true;
            }else{
                var adult=person.gameObject.AddComponent<Slasher>();
                adult.Wake(false);
            }
            dead=true;Destroy(gameObject);
        }
    }

    [SkipSerialisation]
    internal sealed class ThroatPulse : MonoBehaviour
    {
        private Segment mark;
        private float age;
        internal void Begin(LimbBehaviour upper,Sprite seed){
            mark=BoneArt.On(upper,seed,9,1.14f);
        }
        private void FixedUpdate(){
            age+=Time.fixedDeltaTime;
            if(mark==null||!mark.tr||age>.784f){
                if(mark!=null&&mark.tr)Destroy(mark.tr.gameObject);
                Destroy(this);return;
            }
            float u=Tissue.Ease(.014f,.712f,age);
            mark.Spot(new Vector2(.028f,.159f-.284f*u),(.794f+.165f*Mathf.Sin(15f*age))*(1-Tissue.Ease(.527f,.781f,age)));
        }
    }
}
