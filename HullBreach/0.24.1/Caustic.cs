using UnityEngine;
namespace ShadowHitchhiker
{
    public sealed class Spitter : Caustic { }
    public sealed class Puker : Caustic { }

    public abstract partial class Caustic : Revenant
    {
        private static Sprite cluster,storage,claw,sour,resin,spray;
        private static readonly Sprite[] throat=new Sprite[3];
        internal static Sprite Mucus,Pool,Spatter;
        private static readonly Sprite[] flow=new Sprite[4];
        internal static readonly Sprite[] Slick=new Sprite[2];
        private static Sprite Get(string id,float ppu){return ModAPI.LoadSprite("art-"+id+".png",ppu,true);}
        internal static void Register(){
            cluster=Get("bellow",3.4f);storage=Get("crop",3.53f);
            claw=Get("grasper",3.92f);
            sour=Get("sour",3.83f);resin=Get("resin",3.73f);spray=Get("spume",3.68f);
            Spatter=spray;
            for(int i=0;i<4;i++)flow[i]=Get("flow"+i,3.77f);
            for(int i=0;i<2;i++)Slick[i]=Get("slick"+i,3.62f);
            Mucus=Get("glaze",3.57f);Pool=Get("sump",3.657f);
            for(int i=0;i<3;i++)throat[i]=Get("retch"+i,4.37f);
            Sunder.Mutant<Spitter>("Spitter","Fires a quick acidic shot that keeps burning on contact. Uses its blades up close. Cutting off the head interrupts its aim.","art-spitter.png");
            Sunder.Mutant<Puker>("Puker","A sticky long shot slows a human down. Up close, it grabs and sprays a stream of burning bile. Sever its arms to break a hold. A ruptured belly leaks onto the floor.","art-puker.png");
        }
        private bool bulk,attacking,locked;
        private int shots,mode;
        private float clock,readyAt,contract,discharge;
        private Vector2 aim;
        private LimbBehaviour chosen;
        private readonly Salvo salvo=new Salvo();
        private BoneArt spurs;
        private Beam knot,face,foam;
        public bool Leaked;
        private int initialGut;
        private CircleCollider2D reservoir;
        private void Fill(float sizeOfSac,float charge){
            if(!reservoir||!knot.part.sprite||!knot.part.sprite.enabled)return;
            float x=bulk?.066f+.039f*charge:.086f+.047f*charge;
            float y=bulk?.031f-.018f*charge:-.072f+.036f*charge;
            if(Leaked){sizeOfSac=.71f;x=.03f;y=.027f;}
            knot.Place(x,y,sizeOfSac);
            float radius=knot.part.sprite.sprite.bounds.extents.x*sizeOfSac*(bulk?.91f:.75f);
            if(Mathf.Abs(reservoir.radius-radius)>.0005f)reservoir.radius=radius;
            var at=new Vector2(x,y);
            if((reservoir.offset-at).sqrMagnitude>.00000031f)reservoir.offset=at;
        }
        private void Reservoir(){
            var organ=bulk?mid:rib;
            if(!organ||knot==null||knot.part==null||!knot.part.sprite||!knot.part.sprite.sprite)return;
            reservoir=organ.gameObject.AddComponent<CircleCollider2D>();
            Fill(bulk?1.04f:.974f,0);
            if(organ.Collider)reservoir.sharedMaterial=organ.Collider.sharedMaterial;
            foreach(var c in host.GetComponentsInChildren<Collider2D>())
                if(c&&c.enabled&&c!=reservoir&&c.attachedRigidbody!=reservoir.attachedRigidbody)
                    Physics2D.IgnoreCollision(reservoir,c,true);
        }
        protected void Start()
        {
            bulk=this is Puker;
            if(!Init(!bulk,false))return;
            rig.CanDrag=bulk;if(bulk)rig.Type(Build.Gorge);
            if(!bulk){
                Bend();spurs=new BoneArt(host,rig,Build.Gland);
                spurs.Show(rig.Growth,0);
                knot=Wrap(rib,cluster,.055f,-.087f,.902f,8,1);
                Workwear.Cover(pelvis,BoneArt.Flesh,.72f,.87f,-.048f,.026f,1,.89f);
                Workwear.Cover(Part("UpperLegFront"),Sunder.Vein,.54f,.77f,-.055f,.041f,1,.86f);
                Workwear.Cover(Part("LowerLeg"),BoneArt.Flesh,.68f,.54f,.031f,.056f,1,.84f);
            }else{
                knot=Wrap(mid,storage,.052f,.042f,1,5,1);
                face=Wrap(head,throat[0],.027f,-.076f,1,5,1);
                initialGut=Sunder.Wounds(mid);
                Details(hand,left,1);
                Details(other,right,.83f);
                Workwear.Cover(rib,BoneArt.Ribs,1.16f,1.26f,.027f,-.046f,3,.954f);
                Workwear.Cover(pelvis,BoneArt.Flesh,.91f,.93f,-.018f,.034f,2,.91f);
                Workwear.Cover(Part("UpperLegFront"),BoneArt.Flesh,.78f,.87f,-.039f,.041f,2,.926f);
                Workwear.Cover(Part("LowerLegFront"),Sunder.Vein,.68f,.89f,.033f,.014f,2,.94f);
                if(Leaked&&knot.part!=null)knot.part.sprite.color=new Color(.36f,.27f,.31f);
            }
            Reservoir();
            foam=Wrap(head,bulk?resin:sour,.112f,-.073f,0,12,1);
            readyAt=.83f;
            if(Defeated)End();
        }
        private void Details(LimbBehaviour wrist,LimbBehaviour shoulder,float tint){
            Wrap(wrist,claw,0,-.183f,.96f,4,tint);
            Workwear.Cover(wrist,BoneArt.Flesh,.915f,.842f,-.021f,-.044f,2,tint);
            Workwear.Cover(shoulder,Sunder.Vein,.701f,.633f,.034f,-.061f,1,.78f*tint);
        }
        private void Paint(){
            float tension=attacking?Tissue.Ease(.02f,.551f,clock):0;
            float lunge=Tissue.Ease(.52f,.72f,clock)*(1-Tissue.Ease(.72f,1.02f,clock));
            contract=Mathf.MoveTowards(contract,tension,Time.fixedDeltaTime*5.36f);
            rig.Windup=contract-1.94f*lunge;
            if(knot!=null){
                float charge=contract*(1-Tissue.Ease(discharge-.056f,discharge+.028f,clock));
                float expansion=.017f*Mathf.Sin(age*4.82f)+.238f*charge-lunge*.11f;
                Fill((bulk?1.04f:.974f)+expansion,charge);
            }
            if(target&&Mouth)Face(attacking?aim:Pos(target));
            if(spurs!=null){spurs.Profile=profile;spurs.Show(rig.Growth,rig.Attack);}
            if(!Mouth||Leaked){if(foam!=null)foam.Hide();return;}
            if(bulk&&face!=null&&face.part!=null&&face.part.sprite){
                face.part.sprite.sprite=throat[contract<.28f?0:contract<.71f?1:2];
                face.part.sprite.flipX=profile<0;
                face.Place(.027f*profile,-.076f,1);
            }
            if(foam!=null&&foam.part!=null&&foam.part.sprite){
                float charge=attacking?Mathf.Clamp01(1.4f*contract)*(1-Tissue.Ease(.53f,.68f,clock)):0;
                foam.part.sprite.sprite=mode==3?spray:bulk?resin:sour;
                foam.Place(.118f*profile,-(bulk?.144f:.086f),charge*.53f);
            }
        }
        private void Rupture(){
            if(Leaked||!bulk)return;
            Leaked=true;Fill(.71f,0);Vox.At(mid,Cue.Caustic);
            Cancel();
            if(knot!=null&&knot.part!=null&&knot.part.sprite)knot.part.sprite.color=new Color(.36f,.27f,.31f);
            var anchor=Sunder.Physical(mid)?mid:rib;
            if(!anchor)return;
            var point=Pos(anchor);
            RaycastHit2D ground=new RaycastHit2D();
            float gap=2.66f*size;
            int n=Physics2D.RaycastNonAlloc(point,Vector2.down,eyes.ray,gap);
            for(int i=0;i<n;i++){
                var h=eyes.ray[i];
                if(!h.collider||h.collider.isTrigger||h.distance<.002f||h.distance>=gap)continue;
                if(h.rigidbody&&h.rigidbody.GetComponent<LimbBehaviour>())continue;
                gap=h.distance;ground=h;
            }
            if(ground.collider&&ground.normal.y>.51f)Spill.Pool(anchor.GetComponent<SpriteRenderer>(),ground,1.029f*size,4.57f);
        }
        protected void FixedUpdate(){
            if(!Ready()){Shut(0);return;}
            if(bulk&&!Leaked&&(!Link||Sunder.Wounds(mid)>initialGut))Rupture();
            if(!Link||Damage>=6||(!bulk&&rig.Blades==0)||(bulk&&(!Arm(true)&&!Arm(false))&&(!Mouth||Leaked))){
                End();return;
            }
            rig.Paint();
            See(9.04f);
            float range=target?Vector2.Distance(Pos(rib),Pos(target))/size:100;
            bool aligned=rig.Orient(target);
            if(!aligned&&attacking)Cancel();
            bool charged=aligned&&Mouth&&!Leaked;
            rig.StandOff=bulk?.71f:charged&&range>1.83f?4.42f:1.099f;
            rig.DriveLimit=bulk?1.56f:2.08f;
            if(!attacking&&charged&&target&&age>=readyAt&&age>.78f){
                if(!bulk&&range>1.88f)Begin(1);
                else if(bulk&&range>2.63f&&!target.Person.GetComponent<Coated>())Begin(2);
                else if(bulk&&range<=2.49f)Begin(3);
            }
            if(attacking)Act(range);
            rig.Pacifist=attacking||bulk&&charged;
            rig.Reach=Mathf.MoveTowards(rig.Reach,attacking&&mode==3?1:0,Time.fixedDeltaTime*4.4f);
            Paint();
            rig.Move(target);
        }
        internal override void End(){
            if(finished)return;
            Cancel();
            if(spurs!=null)spurs.Stop();
            if(foam!=null)foam.Hide();
            base.End();
        }
    }
}
