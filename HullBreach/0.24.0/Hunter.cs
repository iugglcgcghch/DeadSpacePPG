using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Hunter : HullCrawler
    {
        private static Sprite trunk,wound,filament;
        private static readonly Sprite[] tissue=new Sprite[5],fresh=new Sprite[5];
        private static Sprite Load(string file){return ModAPI.LoadSprite("art-"+file+".png",3.26f,true);}
        internal static void Register(){
            trunk=Load("kiln");wound=Load("remnant");filament=Load("vascular");
            tissue[0]=Load("mantle");tissue[1]=Load("drawsaw");tissue[2]=Load("clad");tissue[3]=Load("trample");tissue[4]=Load("visor");
            fresh[0]=Load("sleeveless");fresh[1]=Load("sawraw");fresh[2]=Load("thighraw");fresh[3]=Load("heelraw");fresh[4]=Load("crownraw");
            Spawn<Hunter>("Hunter","Sever a blade or take out its legs to slow it down. Lost parts grow back. Chill the torso below -25 C to suspend it. Heat the torso above 500 C to destroy it.","art-hunter.png");
        }
        private static readonly float[] span={.539f,.925f,.514f,.572f,.357f};
        private static readonly float[] widths={.272f,.21f,.281f,.209f,.412f};
        private static readonly float[] pad={.096f,.092f,.085f,.086f,.055f};
        private static readonly float[] load={.122f,.14f,.158f,.116f,.158f};
        private static readonly Vector2[] pins={new Vector2(-.103f,.279f),new Vector2(.087f,.306f),new Vector2(-.147f,-.39f),new Vector2(.021f,-.407f),new Vector2(.241f,.26f)};
        private readonly Graft[] parts=new Graft[9];
        private readonly Graft[] debris=new Graft[18];
        private readonly Segment[] buds=new Segment[9],veins=new Segment[9];
        private readonly float[] wakeAt=new float[9],lastHit=new float[9];
        private readonly int[] damage=new int[9];
        private bool ready;
        private int scraps,losses,returned;
        private float age,stun,shock;
        private Outline outline;
        public int Missing,Restored;
        public bool Scorched,Reversed;
        internal int Order{get{return art.sortingLayerID;}}
        internal Rigidbody2D Body{get{return rb;}}
        private bool Present(int id){return (Missing&(1<<id))==0;}
        private bool Strong(int id){return Present(id)&&parts[id]&&!parts[id].Locked;}
        private bool Pair(int i){return Strong(i*2)&&Strong(i*2+1);}
        private static int Kind(int id){return id<4?id%2:(id==8?4:2+id%2);}
        internal bool Owns(Rigidbody2D item){
            if(!item)return false;
            if(item==rb)return true;
            var part=item.GetComponent<Graft>();
            return part&&part.owner==this;
        }
        private Vector2 Socket(int id){
            if((id&1)==1&&parts[id-1])return parts[id-1].End;
            Vector2 p=pins[id/2];p.x*=Side;
            return transform.TransformPoint(p);
        }
        private void Awake(){
            SetUp(trunk,1.05f,.289f,-.03f);
            if(!enabled)return;
            eyes.Tracker=this;
            rb.angularDrag=5.47f;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            outline=new Outline(art,new int[]{15,24,46,6,77,8,105,30,97,70,76,102,74,127,45,135,24,124,25,85,14,58});
            rb.centerOfMass=new Vector2(0,-.01f);
            phys.BakeColliderGridPoints();
            for(int j=0;j<9;j++){
                buds[j]=new Segment(transform,wound,art,j%4>1?-4:9,1.04f);
                veins[j]=new Segment(transform,filament,art,10,.944f);
                lastHit[j]=-4f;
            }
        }
        private void Start(){
            if(!enabled)return;
            Organic();face=Mathf.Sign(transform.lossyScale.x)*(Reversed?-1f:1f);
            Orient();
            for(int i=0;i<9;i++){
                if((i&1)==1&&!Present(i-1))Missing|=1<<i;
                if(Present(i))Create(i,false);else wakeAt[i]=2.47f;
            }
            ready=true;
            if(Scorched)BurnOut();
        }
        private float Folded(int id){
            float theta=id>=8?-17f:id==0?129f:id==1?47f:id==2?149f:id==3?63f:id==4?7f:id==5?-32f:id==6?46f:2f;
            return face*theta+rb.rotation;
        }
        private void Create(int id,bool grow){
            var template=ModAPI.FindSpawnable("Bowling Ball");
            bool root=(id&1)==0;
            if(!template||!template.Prefab||!root&&!parts[id-1])return;
            int k=Kind(id);
            var anchor=root?rb:parts[id-1].Body;
            if(!anchor)return;
            Vector2 from=Socket(id);
            var go=Instantiate(template.Prefab,from,Quaternion.Euler(0,0,Folded(id))) as GameObject;
            if(!go)return;
            go.name=k==4?"Hunter head":k==1?"Hunter blade":k==0?"Hunter arm":"Hunter leg";
            go.transform.localScale=Vector3.one*Size;
            go.AddComponent<Optout>();
            var g=parts[id]=go.AddComponent<Graft>();
            bool near=id%4<2;
            if(grow)Restored|=1<<id;
            Sprite image=(Restored&(1<<id))==0?tissue[k]:fresh[k];
            g.Bind(this,id,anchor,from,image,span[k],widths[k],pad[k],load[k],
                id==8?11:(near?6:-9)+(id>=4?-3:0)+id%2,near?1.035f:.758f,Size,face,grow?0:1);
            foreach(var col in GetComponents<Collider2D>())if(col&&col.enabled)Physics2D.IgnoreCollision(col,g.surface,true);
            foreach(var piece in parts)if(piece&&piece!=g&&piece.surface)Physics2D.IgnoreCollision(piece.surface,g.surface,true);
            foreach(var piece in debris)if(piece&&piece.surface)Physics2D.IgnoreCollision(piece.surface,g.surface,true);
        }
        private void Orient(){
            art.flipX=Side<0;
            outline.Face(art.flipX);
        }
        private bool TurnAround(){
            foreach(var piece in parts)if(piece&&piece.Locked)return false;
            face=-face;Reversed=Side<0;
            rb.rotation=-rb.rotation;rb.angularVelocity*=-.45f;
            transform.SetPositionAndRotation(rb.position,Quaternion.Euler(0,0,rb.rotation));
            foreach(var piece in parts)if(piece)piece.Mirror(rb.position.x,face);
            OpenGrips();Orient();Physics2D.SyncTransforms();
            return true;
        }
        private void OnDestroy(){
            foreach(var piece in parts)if(piece)Destroy(piece.gameObject);
            foreach(var old in debris)if(old)Destroy(old.gameObject);
        }
    }
}
