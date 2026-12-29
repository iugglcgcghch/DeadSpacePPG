using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Brute : HullCrawler
    {
        private static Sprite hull,mask,mandible,nodes,scar;
        private static readonly Sprite[] pieces=new Sprite[4];
        private static Sprite Plate(string s){return ModAPI.LoadSprite("art-"+s+".png",2.9f,true);}
        internal static void Register(){
            hull=Plate("fort");mask=Plate("snout");mandible=Plate("chinplate");nodes=Plate("coreamber");scar=Plate("corecut");
            pieces[0]=Plate("hauler");pieces[1]=Plate("knuckle");pieces[2]=Plate("breakerleg");pieces[3]=Plate("breakerfoot");
            Spawn<Brute>("Brute","A four-legged ram with a plated front. Get behind it and hit the amber joints. A wounded Brute can still lob a volatile sac. Catch it and throw it back.","art-brute.png");
        }
        private readonly Hammer[] bones=new Hammer[8];
        private readonly Segment[] spots=new Segment[2];
        private readonly CircleCollider2D[] exposed=new CircleCollider2D[2];
        private readonly Vector2[] seeds={new Vector2(-.253f,.613f),new Vector2(-.796f,.057f)};
        private readonly Vector2[] sockets={new Vector2(.454f,.267f),new Vector2(.664f,.251f),new Vector2(-.792f,-.134f),new Vector2(-.616f,-.112f)};
        private readonly float[] toes={.35f,1.30f,-1.223f,-.532f};
        private readonly float[] span={.83f,1.069f,.654f,.836f};
        private readonly float[] widths={.449f,.516f,.372f,.239f};
        private readonly float[] loads={.242f,.369f,.213f,.133f};
        private Segment facePlate,jaw;
        private Outline hullPath;
        private CircleCollider2D brow;
        private float jawDrop,flinch,alarm,guard;
        private bool ready;
        public bool Fallen,Reversed;
        public int Broken,HipWounds,BackWounds;
        internal Hammer[] Limbs{get{return bones;}}
        internal int SkinLayer{get{return art.sortingLayerID;}}
        internal Rigidbody2D Chassis{get{return rb;}}
        internal bool Owns(Rigidbody2D body){
            if(!body)return false;
            if(body==rb)return true;
            for(int i=0;i<8;i++)if(bones[i]&&bones[i].Body==body&&!bones[i].loose)return true;
            return false;
        }
        private bool Alive(int limb){return (Broken&(1<<limb))==0;}
        private bool Good(int i){return Alive(i)&&bones[i*2]&&bones[i*2+1]&&!bones[i*2].Lost&&!bones[i*2+1].Lost;}
        private void Awake(){
            SetUp(hull,1.91f,.448f,-.123f);
            if(!enabled)return;
            eyes.Heavy=this;
            rb.angularDrag=5.4f;rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            hullPath=new Outline(art,new int[]{9,91,45,60,100,35,138,48,130,153,81,151,26,139,8,120},
                new int[]{84,53,125,21,174,18,213,38,234,82,219,126,172,167,133,178,95,157,72,110});
            facePlate=new Segment(transform,mask,art,4,1.14f);
            jaw=new Segment(transform,mandible,art,3,.95f);
            brow=Circle(1.17f,.091f,.388f);
            for(int j=0;j<2;j++){
                spots[j]=new Segment(transform,nodes,art,12,1.06f);
                exposed[j]=Circle(seeds[j].x,seeds[j].y,j==0?.262f:.223f);
            }
            Paint();
            phys.BakeColliderGridPoints();
            rb.centerOfMass=new Vector2(.022f,0);
        }
        private void Start(){
            if(!enabled)return;
            Organic();
            face=Mathf.Sign(transform.lossyScale.x)*(Reversed?-1:1);
            Paint();
            for(int i=0;i<4;i++)if(Alive(i))BuildPair(i);
            ready=true;
            if(Fallen)Expire();
        }
        internal static float Angle(Vector2 a,Vector2 b){
            var v=b-a;
            return Mathf.Atan2(v.x,-v.y)*Mathf.Rad2Deg;
        }
        private Vector2 Local(float x,float y){return new Vector2(x*Side,y);}
        private Vector2 Socket(int i){return transform.TransformPoint(Local(sockets[i].x,sockets[i].y));}
        private void Paint(){
            var sign=Side;
            art.flipX=sign<0;hullPath.Face(art.flipX);
            facePlate.sprite.flipX=jaw.sprite.flipX=art.flipX;
            float curl=guard*.146f+.021f*Mathf.Sin(age*4.9f);
            float shift=alarm*.112f-flinch*.086f;
            facePlate.Spot(Local(1.05f+shift,.228f-curl),1.021f);
            facePlate.tr.localRotation=Quaternion.Euler(0,0,sign*(-guard*15+alarm*8-flinch*9));
            jaw.Spot(Local(1.204f+shift,-.049f-curl-jawDrop*.179f),1.037f);
            jaw.tr.localRotation=Quaternion.Euler(0,0,-sign*(9f+26f*jawDrop));
            brow.offset=Local(1.145f+shift,.109f-curl);
            for(int j=0;j<2;j++){
                bool torn=!Alive(j*2);
                float hurt=(j==0?BackWounds:HipWounds);
                spots[j].sprite.sprite=torn?scar:nodes;
                var point=Local(seeds[j].x,seeds[j].y);
                spots[j].Spot(point,(j==0?.939f:.83f)*(1f+.045f*Mathf.Sin(4.16f*age+j)+.13f*flinch));
                exposed[j].offset=point;
                spots[j].sprite.flipX=sign<0;
                spots[j].sprite.color=new Color(1.09f,1-.126f*hurt,1-.155f*hurt,1);
            }
        }
        private void Solve(int leg,Vector2 a,ref Vector2 b,out Vector2 knee){
            int k=leg<2?0:2;
            float h=span[k]*Size,t=span[k+1]*Size;
            Vector2 delta=b-a;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(h-t)+.022f*Size,h+t-.007f*Size);
            Vector2 axis=delta.sqrMagnitude<.00001f?Vector2.down:delta.normalized;
            b=a+axis*d;
            float plane=(d*d+h*h-t*t)/(2*d);
            float outwards=Mathf.Sqrt(Mathf.Max(.000001f,h*h-plane*plane));
            knee=a+axis*plane+new Vector2(-axis.y,axis.x)*(outwards*face*(leg<2?-1f:1f));
        }
        private void BuildPair(int i){
            Vector2 start=Socket(i),hinge;
            Vector2 end=transform.TransformPoint(Local(toes[i],i<2?-1.28f:-1.302f));
            Solve(i,start,ref end,out hinge);
            BuildOne(i*2,rb,start,hinge);
            if(bones[i*2])BuildOne(i*2+1,bones[i*2].Body,hinge,end);
        }
        private void BuildOne(int n,Rigidbody2D pivot,Vector2 a,Vector2 b){
            var prefab=ModAPI.FindSpawnable("Bowling Ball");
            if(!prefab||!prefab.Prefab)return;
            int k=(n>=4?2:0)+n%2;
            var part=Instantiate(prefab.Prefab,(a+b)*.5f,Quaternion.Euler(0,0,Angle(a,b))) as GameObject;
            if(!part)return;
            part.name=n<4?"Brute forelimb":"Brute hind limb";
            part.transform.localScale=Vector3.one*Size;
            part.AddComponent<Optout>();
            var tool=bones[n]=part.AddComponent<Hammer>();
            bool near=n%4<2;
            tool.Build(this,n,pivot,a,b,pieces[k],span[k],widths[k],loads[k],(near?6:-9)+(n>=4?-1:0)+n%2,near?1.089f:.735f);
            tool.Point(face);
            foreach(var c in GetComponents<Collider2D>())if(c&&c.enabled)Physics2D.IgnoreCollision(c,tool.shape,true);
            for(int j=0;j<n;j++)if(bones[j]&&bones[j].shape)Physics2D.IgnoreCollision(bones[j].shape,tool.shape,true);
        }
        private bool Reverse(){
            for(int j=0;j<8;j++)if(Alive(j/2)&&bones[j]&&bones[j].Locked)return false;
            face=-face;Reversed=Side<0;
            rb.rotation=-rb.rotation;rb.angularVelocity=-rb.angularVelocity*.37f;
            for(int j=0;j<8;j++)if(Alive(j/2)&&bones[j])bones[j].Mirror(rb.position.x,face);
            for(int j=0;j<4;j++)feet[j].Open();
            Paint();Physics2D.SyncTransforms();
            return true;
        }
        private void OnDestroy(){
            foreach(var b in bones)if(b)Destroy(b.gameObject);
            foreach(var b in active)if(b)Destroy(b.gameObject);
        }
    }
}
