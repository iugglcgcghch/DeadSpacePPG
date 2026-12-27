using UnityEngine;

namespace ShadowHitchhiker
{
    public static class Mod
    {
        internal static readonly Sprite[] Frames=new Sprite[5];
        internal const string Shelf="Dead Space";
        internal static Category ShelfCategory;
        public static void Main()
        {
            ModAPI.RegisterCategory(Shelf,"Isaac Clarke, the Plasma Cutter and Necromorphs from the trilogy.",ModAPI.LoadSprite("creeper-item.png",2,true));
            for(int i=0;i<Frames.Length;i++)Frames[i]=ModAPI.LoadSprite("skull"+i+".png",3.92f,true);
            Tissue.Load();
            Vox.Load();
            ShelfCategory=ModAPI.FindCategory(Shelf);
            if(!ShelfCategory)ShelfCategory=ModAPI.FindCategory("Entities");
            BoneArt.Load();
            Slasher.Register();
            Infector.Register();
            Sunder.Load();
            Waster.Register();
            Leaper.Register();
            Volley.Load();
            Lurker.Register();
            Caustic.Register();
            Twitcher.Register();
            Swarmer.Register();
            Pregnant.Register();
            SwarmInfector.Catalogue();
            Brute.Register();
            Divider.Register();
            Guardian.Register();Pod.Register();
            Hunter.Register();
            IsaacClarke.Register();
            PlasmaCutter.Register();
            ModAPI.Register(new SpawnableModification{
                OriginalItem=ModAPI.FindSpawnable("Bowling Ball"),
                NameOverride="Creeper",
                DescriptionOverride="A crawling head. It prefers dead humans but can wrestle a living one. Activate it to tear it loose. A possessed body becomes a Shambler.",
                CategoryOverride=ShelfCategory,
                ThumbnailOverride=ModAPI.LoadSprite("creeper-item.png",2,true),
                BeforeSpawn=Prepare, AfterSpawn=Prepare
            });
        }
        private static void Prepare(GameObject item)
        {
            if(!item.GetComponent<Hitchhiker>())item.AddComponent<Hitchhiker>();
        }
    }
    public partial class Hitchhiker : MonoBehaviour, IPlasmaSurface
    {
        private readonly Lifecycle cycle=new Lifecycle();
        private readonly Puppet puppet=new Puppet();
        private readonly Collider2D[] near=new Collider2D[160];
        private readonly RaycastHit2D[] ray=new RaycastHit2D[32];
        private PhysicalBehaviour physical;
        private SpriteRenderer art;
        private Rigidbody2D body;
        private LimbBehaviour chest,goal;
        private FixedJoint2D hook;
        private float nextScan,nextPulse,groundUntil,face=1;
        private bool dying;
        public bool DestroyedSkull;
        private void Start(){face=Mathf.Sign(transform.lossyScale.x);if(DestroyedSkull)KillCreeper();}
        private void Awake()
        {
            var random=GetComponent<RandomSpriteBehaviour>();
            if(random){random.enabled=false;Destroy(random);}
            physical=GetComponent<PhysicalBehaviour>();
            body=GetComponent<Rigidbody2D>();
            art=GetComponent<SpriteRenderer>();
            art.sprite=Mod.Frames[1];art.color=Color.white;
            var c=GetComponent<CircleCollider2D>();
            if(c){c.offset=new Vector2(0,-.045f);c.radius=.155f;}
            body.mass=.076f;
            body.angularDrag=5f;
            physical.TrueInitialMass=physical.InitialMass=body.mass;
            physical.InitialBounds=art.bounds;
            physical.BakeColliderGridPoints();

            face=Mathf.Sign(transform.lossyScale.x);
            BuildArt();
        }
        private static bool Intact(LimbBehaviour l)
        {
            if(!l||!l.isActiveAndEnabled||!l.Person||!l.Person.isActiveAndEnabled||l.IsDismembered||
                !l.PhysicalBehaviour||l.PhysicalBehaviour.isDisintegrated)return false;
            Rigidbody2D rb=l.PhysicalBehaviour.rigidbody;
            return rb&&rb.simulated&&rb.bodyType==RigidbodyType2D.Dynamic&&rb.constraints!=RigidbodyConstraints2D.FreezeAll;
        }
        private bool Visible(LimbBehaviour l)
        {
            Vector2 v=(Vector2)l.transform.position-body.position;
            int n=Physics2D.RaycastNonAlloc(body.position,v.normalized,ray,v.magnitude);
            for(int i=0;i<n;i++)
            {
                var c=ray[i].collider;
                if(!c||c.isTrigger)continue;
                var r=c.attachedRigidbody;
                if(r==body)continue;
                if(!r)return false;
                var part=r.GetComponent<LimbBehaviour>();
                if(part&&(part.Person==l.Person||(chest&&part.Person==chest.Person)))continue;
                if(!cycle.Attached&&part&&(part.IsDismembered||(part.Person&&!part.Person.IsAlive())))continue;
                if(aGun.Owns(r)||bGun.Owns(r)||(!part&&HeldGear.InHand(r)))continue;
                return false;
            }
            return true;
        }
        private bool CanClaim(LimbBehaviour l)
        {
            if(!Intact(l)||l.IsAndroid||l.Frozen||l.ImmuneToDamage||l.name!="UpperBody"||
               !Lifecycle.Free(l.Person.GetInstanceID()))return false;
            if(l.Person.GetInstanceID()==lastHost&&Time.time<ignoreUntil)return false;
            var link=l.Joint;
            if(!link||!link.enabled||!link.connectedBody||l.PhysicalBehaviour.BurnProgress>.72f)return false;
            var mid=link.connectedBody.GetComponent<LimbBehaviour>();
            if(!Intact(mid))return false;
            foreach(var lower in l.Person.Limbs){
                if(!lower||lower.name!="LowerBody"||!Intact(lower))continue;
                return (lower.Joint&&lower.Joint.enabled&&lower.Joint.connectedBody==link.connectedBody)||
                    (mid.Joint&&mid.Joint.enabled&&mid.Joint.connectedBody==lower.PhysicalBehaviour.rigidbody);
            }
            return false;
        }
        private LimbBehaviour Scan(bool hunting)
        {
            float radius=hunting?6:4.5f;
            float best=999;
            LimbBehaviour answer=null;
            int n=Physics2D.OverlapCircleNonAlloc(body.position,radius,near);
            for(int i=0;i<n;++i)
            {
                var rb=near[i]?near[i].attachedRigidbody:null;
                var l=rb?rb.GetComponent<LimbBehaviour>():null;
                if(!l||l.RoughClassification!=LimbBehaviour.BodyPart.Torso||l.IsAndroid||!Intact(l))continue;
                var p=l.Person;
                if(hunting ? !p.IsAlive() || p==chest.Person : !CanClaim(l))continue;
                float score=(rb.position-body.position).sqrMagnitude;
                if(!hunting&&p.IsAlive())score+=30;
                if(score>=best||!Visible(l))continue;
                answer=l;best=score;
            }
            return answer;
        }
        private void Release()
        {
            if(hook){hook.enabled=false;Destroy(hook);}
            hook=null;
            if(art&&cycle.Attached)Depth(null);
            RestoreContact();
            aGun.Forget();bGun.Forget();
            puppet.Clear();
            goal=chest=skull=nearHand=farHand=crestTarget=null;crestUntil=0;
            claimTime=fuse=0;seated=severed=cutRequested=false;
            chain.Clear();
            cycle.Release(Time.time);
            nextScan=0;
            if(art){art.color=Color.white;art.sprite=Mod.Frames[1];}
        }
        private void OnDisable(){Release();HideRig();}
        private void OnDestroy(){Release();}
        public void Use(ActivationPropagation a)
        {
            if(!cycle.Attached)return;
            Release();
            if(body)body.AddForce(new Vector2(-1.72f*face,1.25f)*body.mass,ForceMode2D.Impulse);
        }
        public void Shot(Shot hit)
        {
            KillCreeper();
        }
        private void OnCollisionStay2D(Collision2D hit)
        {
            for(int i=0;i<hit.contactCount;++i)
                if(hit.GetContact(i).normal.y>.35f) groundUntil=Time.time+.068f;
        }
        private bool CanPushOff()
        {
            if(Time.time<=groundUntil)return true;
            int n=Physics2D.RaycastNonAlloc(body.position,Vector2.down,ray,.247f*Mathf.Abs(transform.lossyScale.y));
            for(int i=0;i<n;i++)
            {
                Collider2D c=ray[i].collider;
                if(c&&!c.isTrigger&&c.attachedRigidbody!=body&&ray[i].normal.y>.35f)return true;
            }
            return false;
        }
        private bool InReach(Vector2 gap)
        {
            float scale=Mathf.Max(.25f,Mathf.Abs(transform.lossyScale.y));
            if(gap.sqrMagnitude<.2116f*scale*scale)return true;
            if(goal.Person.IsAlive()||gap.sqrMagnitude>.84f*scale*scale)return false;
            foreach(var l in goal.Person.Limbs)
            {
                if(!Intact(l)||!l.Collider||!l.Collider.enabled||!l.Joint||!l.Joint.enabled)continue;
                Vector2 point=l.Collider.ClosestPoint(body.position);
                if((point-body.position).sqrMagnitude<.094f*scale*scale)return true;
            }
            return false;
        }
        private float crestUntil,crestY;
        private LimbBehaviour crestTarget;
        private bool ClimbOver(Vector2 gap)
        {
            if(Time.time<crestUntil&&goal==crestTarget&&body.velocity.y>.24f){
                if(body.position.y>crestY){
                    float dv=Mathf.Clamp(gap.x*2.25f,-2.31f,2.31f)-body.velocity.x;
                    body.AddForce(Vector2.right*(body.mass*Mathf.Clamp(dv,-.227f,.227f)),ForceMode2D.Impulse);
                }
                return true;
            }
            if(goal.Person.IsAlive()||Time.time<nextPulse||body.velocity.y>.26f||
                Mathf.Abs(gap.x)<.7f||Mathf.Abs(gap.x)>2.14f||gap.y>1.24f)return false;
            float size=Mathf.Max(.24f,Mathf.Abs(transform.lossyScale.y));
            float top=body.position.y;
            bool touch=false;
            int close=Physics2D.OverlapCircleNonAlloc(body.position,.385f*size,near);
            for(int i=0;i<close;i++){
                var obstacle=near[i];
                if(!obstacle||obstacle.isTrigger||!obstacle.attachedRigidbody||
                   obstacle.attachedRigidbody==body||!HeldGear.By(goal.Person,obstacle.attachedRigidbody))continue;
                if((obstacle.ClosestPoint(body.position).x-body.position.x)*face<-.04f)continue;
                top=Mathf.Max(top,obstacle.bounds.max.y);
                touch=true;
            }
            if(!touch&&gap.y>.46f)return false;
            foreach(var limb in goal.Person.Limbs){
                if(!Intact(limb)||!limb.Collider||!limb.Collider.enabled)continue;
                var c=limb.Collider;
                var bounds=c.bounds;
                float d=(bounds.center.x-body.position.x)*face;
                if(d<-.04f||d>Mathf.Abs(gap.x)+.17f)continue;
                if((c.ClosestPoint(body.position)-body.position).sqrMagnitude<.385f*.385f*size*size)touch=true;
                top=Mathf.Max(top,bounds.max.y);
            }
            if(!touch||top<body.position.y+.114f*size||!CanPushOff()||!Visible(goal))return false;
            float g=Mathf.Clamp(-Physics2D.gravity.y*body.gravityScale,2.4f,22f);
            float v=Mathf.Sqrt(2*g*Mathf.Clamp(top+.341f*size-body.position.y,.395f,1.24f));
            float side=Mathf.Clamp(gap.x*g/(2*v),-2.35f,2.35f);
            body.AddForce(body.mass*new Vector2(Mathf.Clamp(side-body.velocity.x,-2.45f,2.45f),
                Mathf.Clamp(v-body.velocity.y,0,5.95f)),ForceMode2D.Impulse);
            crestTarget=goal;crestY=top+.055f*size;
            crestUntil=Time.time+v/g;
            nextPulse=crestUntil+.073f;
            return true;
        }
        private Roam roam;
        private void Explore(){
            float size=Mathf.Clamp(Mathf.Abs(transform.lossyScale.y),.12f,6f);
            if(!CanPushOff()||Mathf.Abs(body.velocity.y)>.94f*size)return;
            float pace=roam.Step(physical,face,Vector2.up,size,.218f*size,.47f,.761f);
            if(pace==0||Time.time<nextPulse)return;
            face=Mathf.Sign(pace);
            float push=Mathf.Clamp(pace*size-body.velocity.x,-1.41f*size,1.41f*size);
            body.AddForce(new Vector2(push,.133f*size)*body.mass,ForceMode2D.Impulse);
            nextPulse=Time.time+.089f;
        }
        private void Crawl()
        {
            if(!CanClaim(goal)){goal=null;return;}
            Vector2 gap=(Vector2)goal.transform.position-body.position;
            if(Mathf.Abs(gap.x)>.095f)face=Mathf.Sign(gap.x);
            if(InReach(gap) && Visible(goal)){Attach(goal);return;}
            if(ClimbOver(gap)||Time.time<nextPulse||!CanPushOff())return;
            bool up=gap.y>.55f;
            bool stepOver=false;
            if(!up&&Mathf.Abs(gap.x)>1.06f){
                int count=Physics2D.RaycastNonAlloc(body.position,Vector2.right*face,ray,.54f);
                for(int j=0;j<count;j++){
                    var r=ray[j].rigidbody;
                    if(!r||r==body)continue;
                    var l=r.GetComponent<LimbBehaviour>();
                    if(l&&l.Person!=goal.Person){stepOver=true;break;}
                }
            }
            bool feetFirst=!up&&Mathf.Sign(gap.x)==Mathf.Sign(goal.transform.up.x)&&Mathf.Abs(goal.transform.up.x)>.45f;
            bool vault=(stepOver||Mathf.Abs(gap.x)<(up?1.15f:feetFirst?1.78f:1.06f))&&body.velocity.y<.3f;
            float vx=Mathf.Clamp(gap.x*4f,-1.69f,1.69f);
            float vy=.21f;
            if(vault){
                vy=up?Mathf.Sqrt(19.62f*Mathf.Clamp(gap.y+.25f,.8f,2.2f)):feetFirst?3.94f:2.85f;
                vx=Mathf.Clamp(gap.x*(up?2.55f:feetFirst?1.58f:1.94f),-2.35f,2.35f);
            }
            body.AddForce(body.mass*new Vector2(Mathf.Clamp(vx-body.velocity.x,-2.65f,2.65f),vy),ForceMode2D.Impulse);
            nextPulse=Time.time+(vault?.26f:.088f);
        }

        private readonly System.Collections.Generic.List<LimbBehaviour> chain =
            new System.Collections.Generic.List<LimbBehaviour>(16);

        private void Pull(float side, float speed)
        {
            chain.Clear();
            chain.Add(chest);
            var limbs = chest.Person.Limbs;
            bool supported = false;
            for (int i=0; i<chain.Count; ++i)
            {
                var part = chain[i];
                if (part.Collider)
                {
                    int count = Physics2D.RaycastNonAlloc(part.transform.position,Vector2.down,ray,part.Collider.bounds.extents.y + .12f);
                    for (int j=0; j<count; ++j)
                    {
                        var c=ray[j].collider;
                        if (!c || c.isTrigger || c.attachedRigidbody==body) continue;
                        if (c.attachedRigidbody && c.attachedRigidbody.GetComponent<LimbBehaviour>()) continue;
                        supported = true;
                    }
                }
                foreach(var l in limbs)
                {
                    if (!Intact(l) || chain.Contains(l)) continue;
                    if ((l.Joint && l.Joint.enabled && l.Joint.connectedBody == part.PhysicalBehaviour.rigidbody) ||
                        (part.Joint && part.Joint.enabled && part.Joint.connectedBody == l.PhysicalBehaviour.rigidbody))
                        chain.Add(l);
                }
            }
            if (!supported && Time.time > groundUntil) return;
            foreach(var part in chain)
            {
                var rb = part.PhysicalBehaviour.rigidbody;
                if (rb.velocity.sqrMagnitude > 12f) continue;
                float lift = part.RoughClassification == LimbBehaviour.BodyPart.Torso ? 1.68f : .83f;
                float dx = Mathf.Clamp(side*speed - rb.velocity.x, -1.65f, 1.65f);
                rb.AddForce(rb.mass * new Vector2(dx,Mathf.Clamp(lift-rb.velocity.y,0,1.8f)),ForceMode2D.Impulse);
            }
        }
        private void Drag()
        {
            puppet.Paint();
            bool hunt = Intact(goal) && goal.Person.IsAlive();
            if (puppet.Move(hunt ? goal : null)) return;
            if (Time.time < nextPulse || !hunt) return;
            var rb = chest.PhysicalBehaviour.rigidbody;
            Vector2 delta = (Vector2)goal.transform.position - rb.position;
            if (delta.sqrMagnitude < .24f || !Visible(goal)) return;
            float distance = Mathf.Abs(delta.x);
            if (distance > .48f)
                Pull(Mathf.Sign(delta.x),Mathf.Clamp((distance-.36f)*2.7f,.48f,1.6f));
            nextPulse = Time.time + .42f;
        }

        private void FixedUpdate()
        {
            if(dying||!physical||!body)return;
            if(physical.isDisintegrated){Release();HideRig();return;}
            if(physical.BurnProgress>.5f||physical.Temperature>215f){KillCreeper();return;}
            if(seated&&puppet.LostBody()){LeaveWreck();return;}
            if(cycle.Attached&&(!hook||!hook.enabled||!Intact(chest)||hook.connectedBody!=chest.PhysicalBehaviour.rigidbody||
                physical.isDisintegrated||physical.beingHeldByGripper||!body.simulated||body.bodyType!=RigidbodyType2D.Dynamic))
            {Release();return;}
            if(physical.isDisintegrated||!body.simulated||body.bodyType!=RigidbodyType2D.Dynamic||
                body.constraints==RigidbodyConstraints2D.FreezeAll||physical.beingHeldByGripper)return;
            if(!cycle.Attached)
            {
                float angle=Mathf.DeltaAngle(body.rotation,0);
                body.angularVelocity=Mathf.Clamp(angle*14f,-470,470);
                if(!cycle.CanSearch(Time.time))return;
            }
            else if(!seated){TakeOver();return;}
            else if(chest.Person.IsAlive()){Release();return;}
            if(Time.time>=nextScan)
            {
                nextScan=Time.time+.19f;
                goal=Scan(cycle.Attached);
            }
            if(cycle.Attached){
                aGun.Hold();bGun.Hold();
                fuse+=Time.fixedDeltaTime;
                Drag();
                face=puppet.Facing;
            }
            else if(goal){roam.Stop();Crawl();}
            else Explore();
        }
    }
}
