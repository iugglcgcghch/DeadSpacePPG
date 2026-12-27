using UnityEngine;
namespace ShadowHitchhiker
{
    public sealed partial class PlasmaCutter : MonoBehaviour
    {
        private static Sprite frame,spot,flux;
        private static readonly Sprite[] jaw=new Sprite[9];
        private static AudioClip zap;
        private static Cartridge trace;
        private static readonly Vector3 handle=new Vector3(-.218f,.019f,0);
        private const float Axis=.075f;
        internal const float Interval=.398f;
        private PhysicalBehaviour phys;
        private Rigidbody2D body;
        private BoxCollider2D housing,grip,cell,bearing,mouth,upper,lower;
        private SpriteRenderer skin,tines;
        private float slide,clock,glare,nextSight;
        private int tooth=-1;
        private bool ready;
        public bool Horizontal,SightOff;
        internal int Fired {get;private set;}
        internal Vector2 Muzzle{get{return transform.TransformPoint(new Vector3(.337f,Axis,0));}}
        internal Vector2 Forward{get{return ((Vector2)transform.TransformVector(Vector3.right)).normalized;}}
        internal bool Ready{get{return ready&&isActiveAndEnabled&&body&&body.simulated&&phys&&!phys.isDisintegrated;}}
        internal static void Register(){
            frame=ModAPI.LoadSprite("art-shear-base.png",4.5f,true);
            for(int j=0;j<jaw.Length;j++)jaw[j]=ModAPI.LoadSprite("art-shear-jaw"+j+".png",4.5f,true);
            spot=ModAPI.LoadSprite("art-shear-focus.png",4,true);
            flux=ModAPI.LoadSprite("art-shear-flux.png",4,true);
            var source=ModAPI.FindSpawnable("Blaster");
            var blaster=source&&source.Prefab?source.Prefab.GetComponent<BlasterBehaviour>():null;
            if(blaster&&blaster.Clips!=null&&blaster.Clips.Length>0)zap=blaster.Clips[0];
            var reference=ModAPI.FindSpawnable("Pistol");
            var sidearm=reference&&reference.Prefab?reference.Prefab.GetComponent<FirearmBehaviour>():null;
            if(sidearm){
                trace=sidearm.Cartridge;
                if(!zap&&sidearm.ShotSounds!=null&&sidearm.ShotSounds.Length>0)zap=sidearm.ShotSounds[0];
            }
            ModAPI.Register(new SpawnableModification{
                OriginalItem=ModAPI.FindSpawnable("Metal Cube"),
                NameOverride="Plasma Cutter",
                DescriptionOverride="Activate to fire. Right-click to rotate the cutter, toggle aiming dots or fit it to a nearby hand. The vertical fan cuts across limbs. The horizontal beam can pass through one soft limb.",
                CategoryOverride=Mod.ShelfCategory,
                ThumbnailOverride=ModAPI.LoadSprite("art-plasma-cutter.png",2,true),
                BeforeSpawn=Mount,AfterSpawn=Mount
            });
        }
        private static void Mount(GameObject o){
            if(!o.GetComponent<PlasmaCutter>())o.AddComponent<PlasmaCutter>();
        }
        private void Awake(){
            body=GetComponent<Rigidbody2D>();skin=GetComponent<SpriteRenderer>();phys=GetComponent<PhysicalBehaviour>();
            if(!phys||!body||!skin){enabled=false;return;}
            skin.sprite=frame;skin.color=Color.white;
            var boxes=GetComponents<BoxCollider2D>();
            housing=boxes.Length>0?boxes[0]:gameObject.AddComponent<BoxCollider2D>();
            grip=boxes.Length>1?boxes[1]:gameObject.AddComponent<BoxCollider2D>();
            mouth=boxes.Length>2?boxes[2]:gameObject.AddComponent<BoxCollider2D>();
            cell=boxes.Length>3?boxes[3]:gameObject.AddComponent<BoxCollider2D>();
            bearing=boxes.Length>4?boxes[4]:gameObject.AddComponent<BoxCollider2D>();
            upper=boxes.Length>5?boxes[5]:gameObject.AddComponent<BoxCollider2D>();
            lower=boxes.Length>6?boxes[6]:gameObject.AddComponent<BoxCollider2D>();
            housing.offset=new Vector2(-.149f,.222f);housing.size=new Vector2(.293f,.121f);
            grip.offset=new Vector2(-.215f,.053f);grip.size=new Vector2(.107f,.233f);
            cell.offset=new Vector2(-.135f,-.12f);cell.size=new Vector2(.405f,.101f);
            bearing.offset=new Vector2(.062f,.077f);bearing.size=new Vector2(.198f,.29f);
            mouth.offset=new Vector2(.231f,Axis);mouth.size=new Vector2(.148f,.088f);
            body.mass=.095f;
            phys.TrueInitialMass=phys.InitialMass=body.mass;
            phys.HoldingPositions=new Vector3[]{handle};
            phys.PreventGripping=false;
            phys.InitialBounds=skin.bounds;
            tines=Tissue.Layer(transform,jaw[0],skin,1,"Rotating head");
            tines.enabled=true;
            BuildLight();
            Pose(0);
            phys.BakeColliderGridPoints();
        }
        private void Start(){
            if(!enabled||ready)return;
            slide=Horizontal?1:0;Pose(slide);
            ready=true;
            if(phys.ContextMenuOptions!=null){
                var buttons=phys.ContextMenuOptions.Buttons;
                buttons.Add(new ContextMenuButton("hb_rotate","Rotate cutter","Switch between the vertical fan and a narrow horizontal cut.",Switch));
                buttons.Add(new ContextMenuButton("hb_dots","Toggle aiming dots","Show or hide the points where a shot will land.",Dots));
                buttons.Add(new ContextMenuButton("hb_grip","Fit to nearest hand","Place the cutter in the nearest empty hand within reach.",Fit));
            }
        }
        private void Switch(){Horizontal=!Horizontal;nextSight=0;HideDots();Vox.At(phys,Cue.Turn);}
        private void Dots(){SightOff=!SightOff;nextSight=0;HideDots();Vox.At(phys,Cue.Dot);}
        private void Pose(float t){
            int mode=Mathf.Clamp(Mathf.RoundToInt(Mathf.SmoothStep(0f,1f,t)*(jaw.Length-1)),0,jaw.Length-1);
            if(tooth==mode)return;
            tooth=mode;
            tines.sprite=jaw[mode];
            float spread=Mathf.Cos(mode*Mathf.PI/16);
            float height=.045f+.169f*spread;
            upper.size=lower.size=new Vector2(.296f,height);
            upper.offset=new Vector2(.181f,Axis+.023f+.127f*spread);
            lower.offset=new Vector2(.181f,Axis-.023f-.127f*spread);
        }
        private void Update(){
            if(!ready)return;
            float dt=Time.deltaTime;
            clock=Mathf.Max(0,clock-dt);
            slide=Mathf.MoveTowards(slide,Horizontal?1:0,dt*3.85f);
            Pose(slide);
            tines.transform.localPosition=Vector3.left*(.021f*Mathf.Clamp01((clock-.23f)/.168f));
            Paint(dt);
        }
        public void Use(ActivationPropagation a){Fire(null);}
        public void UseContinuous(ActivationPropagation a){Fire(null);}
        internal bool Fire(PersonBehaviour user){
            if(!Ready||clock>0||Time.timeScale<=0||Mathf.Abs((Horizontal?1:0)-slide)>.03f)return false;
            clock=Interval;glare=.14f;Fired++;
            var direction=Forward;
            Cut(user?user:Holder(),direction);
            if(body.bodyType==RigidbodyType2D.Dynamic){
                float recoil=Horizontal?.85f:.64f;
                body.AddForceAtPosition(-direction*body.mass*recoil,Muzzle,ForceMode2D.Impulse);
            }
            if(!Vox.At(phys,Horizontal?Cue.Focus:Cue.Cut)&&zap)phys.PlayClipOnce(zap,.42f);
            return true;
        }
        private void OnDisable(){ClearLight();}
    }
}
