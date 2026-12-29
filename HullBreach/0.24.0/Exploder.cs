using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Exploder : HullCrawler, IPlasmaSurface
    {
        static Sprite trunk,split,splitJaw;
        static readonly Sprite[] parts=new Sprite[6];
        static Sprite Load(string s){return ModAPI.LoadSprite("exp-"+s+".png",3f,true);}
        internal static void Register(){
            trunk=Load("hull");split=Load("cleft");splitJaw=Load("jaw");
            string[] names={"haunch","talon","reach","palm","strut","sac"};
            for(int i=0;i<6;i++)parts[i]=Load(names[i]);
            Spawn<Exploder>("Exploder","Hobbles forward and swings a volatile growth at close range. Shoot the sac to detonate it, or cut through the thin part of the arm to drop it intact. Throw the loose sac hard or shoot it to set it off.","exp-item.png");
        }
        readonly CleftPart[] bones=new CleftPart[6];
        static readonly float[] lengths={.469f,.447f,.706f,.858f,.749f,.68f};
        static readonly float[] widths={.194f,.147f,.151f,.132f,.126f,.666f};
        static readonly float[] load={.113f,.092f,.093f,.081f,.073f,.214f};
        static readonly int[] depth={-4,-3,-6,-5,-1,2};
        SpriteRenderer mask,cheek;
        CircleCollider2D skull,hip;
        bool ready;
        float flinch,age,jolt;
        public bool Fallen,Reversed,Disarmed;
        public int Missing;
        public float Wounds;
        internal Rigidbody2D Chassis{get{return rb;}}
        internal bool Owns(Rigidbody2D r){
            if(r==rb)return true;
            for(int i=0;i<6;i++)if(bones[i]&&bones[i].Body==r&&!bones[i].loose)return true;
            return false;
        }
        bool Intact(int i){return bones[i]&&!bones[i].loose&&!bones[i].Lost;}
        bool Pair(int k){return Intact(k)&&Intact(k+1);}
        Vector2 Local(float x,float y){return new Vector2(x*Side,y);}
        Vector2 Anchor(int i){
            if(i==0)return transform.TransformPoint(Local(-.118f,-.306f));
            if(i==2)return transform.TransformPoint(Local(.212f,.206f));
            return transform.TransformPoint(Local(-.192f,.212f));
        }
        void Awake(){
            SetUp(trunk,.513f,.263f,.146f);
            if(!enabled)return;
            eyes.Carrier=this;
            rb.angularDrag=5.63f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            mask=Tissue.Layer(transform,split,art,4,"Cleft");
            cheek=Tissue.Layer(transform,splitJaw,art,5,"Jaw");
            mask.enabled=cheek.enabled=true;
            skull=Circle(.175f,.49f,.216f);
            hip=Circle(-.11f,-.245f,.174f);
            Paint();
            phys.BakeColliderGridPoints();
            rb.centerOfMass=new Vector2(0,-.01f);
        }
        void Start(){
            if(!enabled)return;
            Organic();face=Mathf.Sign(transform.lossyScale.x)*(Reversed?-1:1);
            Paint();
            for(int n=0;n<4;n+=2)if((Missing&(1<<n))==0)Join(n);
            if(!Disarmed){
                Vector2 a=Anchor(4),b=a+Polar(-28f)*lengths[4]*Size;
                NewPart(4,rb,a,b);
                if(bones[4])NewPart(5,bones[4].Body,b,b+Vector2.down*Size*lengths[5]);
            }
            ready=true;
            if(Fallen)Collapse();
        }
        void Paint(){
            bool left=Side<0;
            art.flipX=mask.flipX=cheek.flipX=left;
            float v=.014f*Mathf.Sin(age*4.79f);
            skull.offset=Local(.184f-jolt*.047f-flinch*.077f,.497f+v+.045f*jolt);
            hip.offset=Local(-.113f,-.248f);
            float breath=.072f*(1+Mathf.Sin(age*5.19f));
            float cry=wind?Mathf.SmoothStep(0,1,beat/.18f)*(1-Mathf.SmoothStep(0,1,(beat-(Disarmed?.20f:.62f))/.168f)):0;
            float gape=Fallen?.14f:Mathf.Clamp01(breath+flinch*.38f+cry*(.91f+.1f*Mathf.Sin(beat*31)));
            float roll=-6f+4.23f*Mathf.Sin(age*3.51f)+23*jolt+21*flinch;
            Vector3 pivot=new Vector3(Side*.031f,-.149f,0);
            Vector3 basePoint=(Vector3)skull.offset+Quaternion.Euler(0,0,Side*roll)*pivot;
            mask.transform.localRotation=Quaternion.Euler(0,0,Side*(roll+4.8f*gape));
            cheek.transform.localRotation=Quaternion.Euler(0,0,Side*(roll-10.85f*gape));
            mask.transform.localPosition=basePoint-mask.transform.localRotation*pivot;
            cheek.transform.localPosition=basePoint-cheek.transform.localRotation*pivot;
        }
        Vector2 Polar(float deg){
            float r=deg*Mathf.Deg2Rad;
            return new Vector2(face*Mathf.Sin(r),-Mathf.Cos(r));
        }
        void Solve(int n,Vector2 a,ref Vector2 b,out Vector2 hinge){
            var v=b-a;float L=lengths[n]*Size,R=lengths[n+1]*Size;
            float d=Mathf.Clamp(v.magnitude,Mathf.Abs(L-R)+.025f*Size,L+R-.006f*Size);
            Vector2 dir=v.sqrMagnitude>.0001f?v.normalized:Vector2.down;
            float along=(L*L-R*R+d*d)/(2*d);
            float lift=Mathf.Sqrt(Mathf.Max(0,L*L-along*along));
            hinge=a+dir*along+new Vector2(-dir.y,dir.x)*(lift*face);
            b=a+dir*d;
        }
        void Join(int n){
            Vector2 a=Anchor(n),k;
            Vector2 toe=transform.TransformPoint(Local(n==0?-.15f:.756f,-1.145f));
            Solve(n,a,ref toe,out k);
            NewPart(n,rb,a,k);
            if(bones[n]&&(Missing&(1<<(n+1)))==0)NewPart(n+1,bones[n].Body,k,toe);
        }
        void NewPart(int n,Rigidbody2D pivot,Vector2 a,Vector2 b){
            var item=ModAPI.FindSpawnable("Bowling Ball");
            if(!item||!item.Prefab)return;
            GameObject o=Instantiate(item.Prefab,(a+b)*.5f,Quaternion.Euler(0,0,Brute.Angle(a,b))) as GameObject;
            if(!o)return;
            o.transform.localScale=Vector3.one*Size;
            o.name=n==5?"Explosive sac":n==4?"Exploder strut":n<2?"Exploder leg":"Walking arm";
            o.AddComponent<Optout>();
            CleftPart limb=bones[n]=o.AddComponent<CleftPart>();
            limb.Build(this,n,parts[n],pivot,a,lengths[n],widths[n],load[n],art.sortingLayerID,depth[n],face);
            foreach(var c in GetComponents<Collider2D>())if(c&&c.enabled)limb.Ignore(c,true);
            for(int i=0;i<n;i++)if(bones[i])limb.Ignore(bones[i].skin,true);
        }
        void TurnOver(){
            for(int i=0;i<6;i++)if(Intact(i)&&bones[i].Locked)return;
            face=-face;Reversed=Side<0;
            rb.rotation=-rb.rotation;rb.angularVelocity*=-.47f;
            for(int i=0;i<6;i++)if(Intact(i))bones[i].Mirror(rb.position.x,face);
            PlantReset();Paint();Physics2D.SyncTransforms();
        }
        void OnDestroy(){
            for(int i=0;i<6;i++)if(bones[i]&&!(i==5&&bones[i].loose))Destroy(bones[i].gameObject);
        }
    }
}
