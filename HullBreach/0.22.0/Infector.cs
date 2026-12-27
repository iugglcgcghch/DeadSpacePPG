using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Infector : Wild
    {
        private static Sprite hull,beak;
        private static readonly Sprite[] sails=new Sprite[7];
        private FixedJoint2D grip;
        private LimbBehaviour aim,host,skull;
        private float latch,lastJump,strike,escape;
        private float releaseCollisions;
        private void FinishExit(){
            if(releaseCollisions<=0)return;
            releaseCollisions=0;
            SolidAgain();
        }
        private int wounds,converted,strikes;
        private float skitter;
        private bool wrestling,pierced,disabled;
        public int Scars;
        private void Start()
        {
            face=Mathf.Sign(transform.lossyScale.x);
            if((Scars&1)!=0)SeverWing(0);
            if((Scars&2)!=0)SeverWing(1);
            if((Scars&4)!=0)SeverProbe();
            wounds=(Scars&8)!=0?1:0;
            if((Scars&16)!=0)Die();
        }
        internal static void Register()
        {
            hull=ModAPI.LoadSprite("art-keel.png",3.23f,true);
            beak=ModAPI.LoadSprite("art-beak.png",3.75f,true);
            for(int i=0;i<7;i++)sails[i]=ModAPI.LoadSprite("art-sail"+i+".png",3.23f,true);
            ModAPI.Register(new SpawnableModification{
                OriginalItem=ModAPI.FindSpawnable("Bowling Ball"),
                NameOverride="Infector",
                DescriptionOverride="Folds over a body and turns it into a Slasher. Shoot its exposed probe or both wings. Activate it to interrupt the grapple.",
                CategoryOverride=Mod.ShelfCategory,
                ThumbnailOverride=ModAPI.LoadSprite("art-infector.png",2,true),
                BeforeSpawn=Setup,AfterSpawn=Setup
            });
        }
        private static void Setup(GameObject g){if(!g.GetComponent<Infector>())g.AddComponent<Infector>();}
        private void Awake()
        {
            SetUp(hull,.123f,.18f,-.021f);
            Build();
        }
        private bool Accept(LimbBehaviour part,bool reserved)
        {return Usable(part,reserved,wrestling);}
        internal static bool Usable(LimbBehaviour part,bool reserved,bool living)
        {
            if(!Senses.Solid(part)||part.IsAndroid||part.ImmuneToDamage||part.Frozen||
                part.PhysicalBehaviour.BurnProgress>.58f||part.name!="UpperBody")return false;
            var p=part.Person;
            if(!reserved&&!Lifecycle.Free(p.GetInstanceID()))return false;
            if(p.GetComponent<Slasher>()||p.GetComponent<Waster>()||p.GetComponent<Revenant>())return false;
            if(!part.Joint||!part.Joint.connectedBody||part.PhysicalBehaviour.rigidbody.bodyType!=RigidbodyType2D.Dynamic||
                part.PhysicalBehaviour.rigidbody.constraints==RigidbodyConstraints2D.FreezeAll)return false;
            var mid=part.Joint.connectedBody.GetComponent<LimbBehaviour>();
            if(!Senses.Solid(mid))return false;
            var head=Senses.Part(p,"Head");
            if(!Senses.Connected(head,part)||head.ImmuneToDamage||head.Frozen)return false;
            var lower=Senses.Part(p,"LowerBody");
            if(!Senses.Connected(lower,mid)&&!Senses.Connected(mid,lower))return false;
            if(p.IsAlive())return !reserved||living;
            int arms=0,legs=0;
            foreach(var l in p.Limbs){
                if(!l||!l.Joint||!l.Joint.connectedBody||!Senses.Solid(l))continue;
                if(l.name=="LowerArmFront"||l.name=="LowerArm"){
                    if(Senses.Connected(l.Joint.connectedBody.GetComponent<LimbBehaviour>(),part))arms++;
                }
                if(l.name=="LowerLegFront"||l.name=="LowerLeg"){
                    if(Senses.Connected(l.Joint.connectedBody.GetComponent<LimbBehaviour>(),lower))legs++;
                }
            }
            return arms>0&&arms+legs>=2;
        }
        private LimbBehaviour Choose()
        {
            LimbBehaviour selected=null;
            float best=1000;
            int n=Physics2D.OverlapCircleNonAlloc(rb.position,7.7f,eyes.near);
            for(int i=0;i<n;i++){
                var c=eyes.near[i];if(!c||!c.attachedRigidbody)continue;
                var l=c.attachedRigidbody.GetComponent<LimbBehaviour>();
                if(!l||l.name!="UpperBody"||!Accept(l,false))continue;
                Vector2 point=c.attachedRigidbody.position;
                float d=(point-rb.position).sqrMagnitude+(l.Person.IsAlive()?72:0);
                if(d<best&&eyes.Sight(rb.position,point,null,l.Person,rb)){best=d;selected=l;}
            }
            return selected;
        }
        private void Pursue()
        {
            Vector2 gap=(Vector2)aim.transform.position-rb.position;
            float size=Size;
            Turn(aim.transform.position,.18f);
            bool close=gap.sqrMagnitude<Mathf.Pow(.31f*size+.28f*Mathf.Abs(aim.transform.lossyScale.y),2);
            if(!close&&gap.sqrMagnitude<1.45f*size*size){
                var head=Senses.Part(aim.Person,"Head");
                close=Senses.Connected(head,aim)&&head.Collider&&
                    (head.Collider.ClosestPoint(rb.position)-rb.position).sqrMagnitude<.53f*.53f*size*size;
            }
            if(!close&&aim.Collider&&barbs[2]){
                Vector2 tip=transform.TransformPoint(barbs[2].offset);
                float gapToSkin=(aim.Collider.ClosestPoint(tip)-tip).magnitude;
                close=gapToSkin<.14f*size;
            }
            if(close&&Accept(aim,false)&&eyes.Sight(rb.position,aim.transform.position,null,aim.Person,rb)){
                Hold();return;
            }
            bool prone=!aim.Person.IsAlive()&&Mathf.Abs(gap.x)<2.33f*size&&gap.y<size*.28f;
            bool land=Ground(prone?.59f:.36f);
            float x=Mathf.Clamp(gap.x*3.4f,-2.32f,2.32f)*(intact[0]&&intact[1]?1:.63f);
            float flap=Mathf.Sin(wingTime*2.2f);
            if(land&&Time.time>lastJump){
                lastJump=Time.time+.34f;
                float height=Mathf.Clamp(gap.y+.26f,.125f,1.89f);
                float launch=Mathf.Sqrt(height*Mathf.Max(6,-2*Physics2D.gravity.y));
                if(prone&&Mathf.Abs(gap.x)>.73f*size)launch=Mathf.Max(launch,3.63f*size);
                if(Mathf.Abs(gap.x)>2.75f)launch=1.75f;
                if(Mathf.Abs(gap.x)>1.31f&&BlockedByAlly()){
                    launch=Mathf.Sqrt(6.92f*Mathf.Max(5,-Physics2D.gravity.y));
                    lastJump=Time.time+.86f;
                }
                Kick(new Vector2(x,launch),10.33f);
            }else{
                float acceleration=Mathf.Clamp((x-rb.velocity.x)*9,-17,17);
                rb.AddForce(rb.mass*new Vector2(acceleration,land?0:Mathf.Max(0,flap*1.49f)));
            }
        }
        private bool BlockedByAlly()
        {
            int n=Physics2D.RaycastNonAlloc(rb.position,new Vector2(face,.18f),eyes.ray,1.64f*Size);
            for(int i=0;i<n;i++){
                var r=eyes.ray[i].rigidbody;
                var l=r?r.GetComponent<LimbBehaviour>():null;
                if(l&&l.Person&&l.Person.GetComponent<Slasher>())return true;
            }
            return false;
        }
        private void Hold()
        {
            if(!chain.TryLatch(aim.Person.GetInstanceID(),Time.time))return;
            FinishExit();
            Vox.At(phys,Cue.Infector);
            host=aim;aim=null;skull=Senses.Part(host.Person,"Head");
            wrestling=host.Person.IsAlive();
            latch=0;strike=.93f;pierced=false;
            Pass(host.Person);InFront(host.Person);
            var r=host.PhysicalBehaviour.rigidbody;
            rb.velocity=r.GetPointVelocity(rb.position);rb.angularVelocity=r.angularVelocity;
            grip=gameObject.AddComponent<FixedJoint2D>();grip.enabled=false;
            grip.autoConfigureConnectedAnchor=false;
            grip.connectedBody=r;grip.anchor=Vector2.zero;
            grip.connectedAnchor=host.transform.InverseTransformPoint(rb.position);
            grip.enableCollision=false;grip.breakForce=125f;grip.breakTorque=33f;grip.enabled=true;
            if(skull)Turn(skull.transform.position,.033f);
        }
        private void Separate(bool retreat)
        {
            if(grip){grip.enabled=false;Destroy(grip);}
            grip=null;aim=host=skull=null;
            if(chain.Attached&&art)InFront(null);
            releaseCollisions=0;SolidAgain();chain.Release(Time.time);
            if(retreat&&Mobile){
                escape=Time.time+.51f;
                Kick(new Vector2(-face*1.96f,2.61f),5.3f);
            }
            scan=0;wrestling=pierced=false;latch=0;
        }
        private void Feed()
        {
            if(!grip||!grip.enabled||!host||!skull||!host.Person||
                !host.PhysicalBehaviour||grip.connectedBody!=host.PhysicalBehaviour.rigidbody||
                !Accept(host,true)||!eyes.Sight(rb.position,skull.transform.position,null,host.Person,rb))
            {Separate(true);return;}
            float dt=Time.fixedDeltaTime;
            latch+=dt;
            var anchor=grip.connectedBody;
            Vector2 perch=anchor.position+Vector2.up*(.303f*Size)-Vector2.right*face*.075f*Size;
            Vector2 local=host.transform.InverseTransformPoint(perch);
            grip.connectedAnchor=Vector2.MoveTowards(grip.connectedAnchor,local,dt*2.25f);
            if(latch<.56f)Turn(skull.transform.position,.087f);
            if(wrestling&&!host.Person.IsAlive()){wrestling=false;latch=.37f;strike=.93f;pierced=false;return;}
            if(Vector2.Distance(skull.transform.position,rb.position)>1.1f*Size+.18f){Separate(true);return;}
            if(latch<strike)return;
            var facePoint=(Vector2)skull.transform.position;
            if(!pierced || wrestling){
                pierced=true;Vox.At(phys,Cue.Probe);
                if(skull.SkinMaterialHandler)skull.SkinMaterialHandler.AddDamagePoint(DamageType.Stab,facePoint,1.97f);
                if(wrestling){
                    strike=latch+1.02f;
                    strikes++;
                    host.Person.AddPain(.26f);
                    skull.Damage(17.5f);
                    if(skull.CirculationBehaviour&&!skull.CirculationBehaviour.ImmuneToDamage)
                        skull.CirculationBehaviour.Cut(facePoint,(rb.position-facePoint).normalized);
                    skull.PhysicalBehaviour.rigidbody.AddForce(Vector2.right*face*.098f,ForceMode2D.Impulse);
                    return;
                }
            }
            if(wrestling || latch<1.89f)return;
            var victim=host.Person.gameObject;
            Separate(true);
            if(victim&&!victim.GetComponent<Slasher>()){
                var adult=victim.AddComponent<Slasher>();
                if(adult.Wake(false)){
                    var former=victim.GetComponent<PersonBehaviour>();
                    if(former){
                        Pass(former);
                        releaseCollisions=Time.time+.73f;
                    }
                    converted++;
                    var next=Choose();
                    if(next&&!next.Person.IsAlive()&&Mobile){
                        float way=Mathf.Sign(next.transform.position.x-rb.position.x);
                        face=way;art.flipX=Side<0;
                        Kick(new Vector2(way*2.53f,3.45f),8.1f);
                        escape=0;
                    }
                }
                else Destroy(adult);
            }
        }
        public void Use(ActivationPropagation a){if(chain.Attached)Separate(true);}
        private void OnDestroy(){Separate(false);}
        private void OnDisable(){Separate(false);}
        private float rambleAt;
        private void FlutterAlong(){
            if(!Ground(.49f)||!chain.CanSearch(Time.time))return;
            float speed=roam.Step(phys,face,Vector2.up,Size,Mathf.Min(.43f*Size,core.radius*Size),.76f,.88f);
            if(speed==0||Time.time<rambleAt)return;
            face=Mathf.Sign(speed);art.flipX=Side<0;
            float factor=intact[0]&&intact[1]?1:.61f;
            rambleAt=Time.time+.431f;
            Kick(new Vector2(speed*factor,1.62f*factor)*Size,3.23f);
        }
        private void FixedUpdate()
        {
            if(!rb||!art||!phys)return;
            if(releaseCollisions>0&&Time.time>=releaseCollisions)FinishExit();
            if(phys.isDisintegrated){Separate(false);return;}
            if(!dead&&Overheated())Die();
            if(disabled&&!HeldBack()){
                Balance(0,385);
                if(Time.time>=skitter&&Ground(.41f)){
                    skitter=Time.time+1.29f;
                    var threat=eyes.Find(rb.position,3.5f,null,rb);
                    if(threat)face=Mathf.Sign(rb.position.x-threat.transform.position.x);
                    art.flipX=Side<0;
                    Kick(new Vector2(face*.67f,1.43f),2.63f);
                }
            }
            if(!dead&&!HeldBack()&&!disabled){
                if(chain.Attached)Feed();
                else{
                    Balance(Mathf.Sin(wingTime)*4*face,392f);
                    if(chain.CanSearch(Time.time)&&Time.time>=scan){
                        aim=Choose();scan=Time.time+.178f;
                    }
                    if(aim&&Senses.Solid(aim)){roam.Stop();Pursue();}
                    else if(Time.time<escape)rb.AddForce(Vector2.left*face*rb.mass*2.3f);
                    else FlutterAlong();
                    sounds.Idle(phys,!aim&&!roam.Walking,Cue.Flutter,Cue.Rasp);
                }
            }else if(chain.Attached)Separate(false);
            DrawWings();
        }
    }
}
