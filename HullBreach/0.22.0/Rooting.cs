using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class Rooting
    {
        internal Collider2D support;
        internal FixedJoint2D joint;
        private Rigidbody2D body;
        private Vector2 here;
        private bool moving;
        internal bool Secure{
            get{return joint&&joint.enabled&&support&&support.enabled&&support.gameObject.activeInHierarchy&&
                (!moving||body&&body.simulated&&joint.connectedBody==body)&&
                (Foot-(Vector2)joint.transform.TransformPoint(joint.anchor)).sqrMagnitude<.329f;}
        }
        private Vector2 Foot{get{return support?(Vector2)support.transform.TransformPoint(here):Vector2.zero;}}
        internal static bool Suitable(Collider2D hit,Rigidbody2D self,bool needMass){
            if(!hit||!hit.enabled||hit.isTrigger||!hit.gameObject.activeInHierarchy)return false;
            var other=hit.attachedRigidbody;
            if(!other)return true;
            if(other==self||!other.simulated||other.GetComponent<LimbBehaviour>()||other.GetComponent<Wild>()||other.GetComponent<Hitchhiker>())return false;
            return !needMass||other.bodyType!=RigidbodyType2D.Dynamic||other.constraints==RigidbodyConstraints2D.FreezeAll||other.mass>=.25f;
        }
        internal void Tie(Rigidbody2D seed,Collider2D hit,Vector2 pin,Vector2 at,float rotation){
            Clear();
            body=hit.attachedRigidbody;moving=body;
            support=hit;here=hit.transform.InverseTransformPoint(pin);
            seed.rotation=rotation;seed.position=at;
            seed.transform.SetPositionAndRotation(at,Quaternion.Euler(0,0,rotation));
            seed.velocity=body?body.GetPointVelocity(at):Vector2.zero;
            seed.angularVelocity=body?body.angularVelocity:0;
            Physics2D.SyncTransforms();
            joint=seed.gameObject.AddComponent<FixedJoint2D>();
            joint.enableCollision=false;joint.autoConfigureConnectedAnchor=false;
            joint.connectedBody=body;
            joint.anchor=seed.transform.InverseTransformPoint(pin);
            joint.connectedAnchor=body?(Vector2)body.transform.InverseTransformPoint(pin):pin;
            joint.frequency=0;
        }
        internal void Clear(){
            if(joint){joint.enabled=false;Object.Destroy(joint);}
            support=null;joint=null;body=null;moving=false;
        }
    }
    internal sealed partial class Guardian : HullCrawler
    {
        private static Sprite body,head,vessel,redLine,spike;
        private static readonly Sprite[] opening=new Sprite[4];
        internal static Sprite Stalk,Needle;
        private static Sprite Load(string file,float factor){return ModAPI.LoadSprite("art-"+file+".png",factor,true);}
        internal static void Register(){
            body=Load("belfry",3.11f);head=Load("howl",3.38f);
            for(int i=0;i<4;i++)opening[i]=Load("bell"+i,3.12f);
            vessel=Load("artery",3.42f);redLine=Load("lit",3.42f);spike=Load("lancet",3.35f);
            Stalk=Load("siphon",3.83f);Needle=Load("peartip",3.91f);
            Spawn<Guardian>("Guardian","Place next to a wall. It roots into the surface, lashes at close range and launches Pods. Activate to switch to Swarm Infectors. Sever the five orange tendrils to kill it.","art-guardian.png");
        }
        private readonly Rooting root=new Rooting();
        private Segment skull,sac;
        private readonly Vine[] tips=new Vine[5];
        private readonly GameObject[] children=new GameObject[4];
        private float age,wake,breathe,cooldown,flinch,launch,lash,nextLoss,repeat;
        private LimbBehaviour target,victim;
        private bool fixedOnce,ready;
        private int seedCount,swarmCount,sweeps;
        public bool Brood,Spent;
        public int Pruned;
        private Vector2 Exit{get{return transform.right*Mathf.Sign(transform.lossyScale.x);}}
        private void Awake(){
            SetUp(body,.988f,.395f,-.144f);
            if(!enabled)return;
            var main=gameObject.AddComponent<CapsuleCollider2D>();
            main.size=new Vector2(.871f,1.861f);
            main.offset=new Vector2(-.046f,-.014f);
            main.sharedMaterial=core.sharedMaterial;
            Circle(.177f,.765f,.202f);
            core.offset=new Vector2(.117f,-.274f);
            skull=new Segment(transform,head,art,4,1.12f);
            sac=new Segment(transform,opening[0],art,7,1);
            for(int j=0;j<5;j++)tips[j]=new Vine(this,j);
            phys.BakeColliderGridPoints();
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.centerOfMass=Vector2.zero;
        }
        private void Start(){
            if(!enabled)return;
            Organic();ready=true;Paint(0);
            if(Spent||Pruned==31){Finish();return;}
            Settle();
        }
        private void Settle(){
            float nearest=1.157f*Size;
            Vector2 axis=transform.right;
            RaycastHit2D best=default(RaycastHit2D);
            for(int sign=-1;sign<=1;sign+=2){
                var into=sign*axis;
                int n=Physics2D.RaycastNonAlloc(rb.position,into,eyes.ray,nearest);
                for(int j=0;j<n;j++){
                    var r=eyes.ray[j];
                    if(r.distance<.005f||r.distance>=nearest||Mathf.Abs(r.normal.x)<.72f||Vector2.Dot(r.normal,into)>-.73f||
                       !Rooting.Suitable(r.collider,rb,true))continue;
                    nearest=r.distance;best=r;
                }
            }
            if(!best.collider)return;
            var outward=best.normal;
            float facing=Mathf.Sign(Vector2.Dot(outward,axis));
            var s=transform.localScale;
            if(facing!=Mathf.Sign(transform.lossyScale.x)){s.x=-s.x;transform.localScale=s;}
            float angle=Mathf.Atan2(facing*outward.y,facing*outward.x)*Mathf.Rad2Deg;
            root.Tie(rb,best.collider,best.point,best.point+outward*(.527f*Size),angle);
            fixedOnce=true;cooldown=.82f;scan=0;
        }
        private void Paint(float t){
            float beat=Mathf.Cos(age*2.81f);
            float yaw=.057f*beat+flinch*.124f;
            skull.Spot(new Vector2(.258f-.07f*flinch,.766f+yaw),1.03f);
            skull.tr.localRotation=Quaternion.Euler(0,0,9+7*beat-26*flinch+11*t);
            sac.sprite.sprite=opening[Mathf.Clamp(Mathf.RoundToInt(t*3),0,3)];
            sac.Spot(new Vector2(.339f,-.321f),.934f+t*.29f-.034f*beat);
            sac.sprite.color=Brood?new Color(1.71f,1.30f,.31f):new Color(1f,.961f,.98f);
        }
        public void Use(ActivationPropagation p){
            if(dead||!ready)return;
            Brood=!Brood;launch=0;target=null;scan=0;cooldown=.52f;
            Paint(0);
        }
        private void Finish(){
            if(dead)return;
            if(!Spent)Vox.At(phys,Cue.Expire);Spent=true;root.Clear();target=victim=null;Crumple();
            skull.sprite.color=sac.sprite.color=art.color;
            foreach(var v in tips)if(v!=null)v.Hide();
        }
        private void OnDestroy(){
            root.Clear();
            foreach(var o in children)if(o)Destroy(o);
            foreach(var v in tips)if(v!=null)v.Clean();
        }
    }
}
