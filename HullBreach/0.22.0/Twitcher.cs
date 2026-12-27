using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class Regulator : MonoBehaviour, IPlasmaSurface
    {
        internal Twitcher owner;
        public void Shot(Shot hit){if(owner)owner.Contact(hit.point);}
        public void Stabbed(Stabbing hit){if(owner)owner.Contact(hit.point);}
    }
    public sealed class Twitcher : Revenant
    {
        private static readonly Sprite[] marks=new Sprite[4];
        private static Sprite cap,mail,brace;
        internal static Sprite Spark;
        internal static void Register(){
            cap=ModAPI.LoadSprite("art-combat.png",3.38f,true);
            mail=ModAPI.LoadSprite("art-mail.png",3.58f,true);
            brace=ModAPI.LoadSprite("art-lock.png",3.89f,true);
            Spark=ModAPI.LoadSprite("art-spark.png",3.89f,true);
            for(int i=0;i<4;i++)marks[i]=ModAPI.LoadSprite("art-gate"+i+".png",3.40f,true);
            Sunder.Mutant<Twitcher>("Twitcher","A fast blade carrier with a faulty chest regulator. Watch for the blue flash. Shoot the unit to stop its bursts and briefly slow nearby mutants.","art-twitcher.png");
        }
        private Beam hat,unit;
        private Regulator relay;
        private BoneArt edge;
        private float due,phase,side;
        private int rushes,pulses,stalled;
        private bool engaged;
        private CircleCollider2D panel;
        public bool Cracked;
        private void Start(){
            if(!Init(true,false))return;
            Bend();
            edge=new BoneArt(host,rig,Build.Runner);edge.Show(rig.Growth,0);
            hat=Wrap(head,cap,-.028f,.032f,1.042f,4,1);
            Workwear.Cover(mid,mail,1.24f,1.31f,0,-.02f,2,.83f);
            Workwear.Cover(rib,mail,1.21f,1.34f,0,.012f,4,1);
            Workwear.Cover(pelvis,mail,1.15f,1.35f,0,.015f,2,.92f);
            Workwear.Cover(left,brace,1.15f,1.13f,.002f,.025f,3,1.13f);
            Workwear.Cover(right,BoneArt.Flesh,1.26f,1.21f,.002f,.031f,3,.85f);
            Workwear.Cover(Part("UpperLegFront"),mail,1.12f,1.13f,0,.005f,2,.88f);
            Workwear.Cover(Part("LowerLegFront"),brace,1.15f,.66f,0,.106f,3,1);
            Workwear.Cover(Part("UpperLeg"),BoneArt.Flesh,.79f,.91f,.023f,.011f,2,.85f);
            Workwear.Cover(Part("FootFront"),BoneArt.Flesh,.61f,1.21f,-.03f,0,2,.91f);
            unit=Wrap(rib,marks[Cracked?3:0],.115f,.018f,.862f,11,1);
            panel=rib.gameObject.AddComponent<CircleCollider2D>();
            panel.offset=new Vector2(.124f,.039f);panel.radius=.094f;
            if(!Cracked&&!Defeated){
                relay=rib.gameObject.AddComponent<Regulator>();relay.owner=this;
                foreach(var collider in host.GetComponentsInChildren<Collider2D>()){
                    if(collider&&collider.enabled&&collider!=panel)Physics2D.IgnoreCollision(collider,panel,true);
                }
            }else panel.enabled=false;
            due=.83f;
            if(Defeated)End();
        }
        internal void Contact(Vector2 hit){
            if(!started||Cracked||finished||!panel)return;
            var p=(Vector2)rib.transform.InverseTransformPoint(hit);
            if(Mathf.Abs(p.y-panel.offset.y)>.145f||Mathf.Abs(p.x-panel.offset.x)>.323f)return;
            Cracked=true;engaged=false;Vox.At(rib,Cue.Fault);rig.Burst=0;rig.DriveLimit=1.46f;
            unit.part.sprite.sprite=marks[3];pulses++;
            Vector2 center=rib.transform.TransformPoint(panel.offset);
            panel.enabled=false;
            stalled=Stutter.Trigger(center,size,unit.part.sprite);
        }
        private LimbBehaviour ApproachLow(LimbBehaviour chest){
            float direction=Mathf.Sign(Pos(chest).x-Pos(pelvis).x);
            float best=Mathf.Abs(Pos(chest).x-Pos(pelvis).x);
            LimbBehaviour result=chest;
            foreach(var limb in chest.Person.Limbs){
                if(!Senses.Solid(limb)||limb==chest||!limb.name.StartsWith("LowerLeg"))continue;
                var d=Pos(limb)-Pos(pelvis);
                float ahead=d.x*direction;
                if(ahead<.09f*size||ahead>=best||Mathf.Abs(d.y)>1.39f*size)continue;
                if(!eyes.Sight(Pos(rib),Pos(limb),host,chest.Person,null))continue;
                best=ahead;result=limb;
            }
            return result;
        }
        private void FixedUpdate(){
            if(!Ready())return;
            if(!Link||rig.Blades==0||Damage>=6){End();return;}
            rig.Paint();See(10.51f);
            if(target&&Mouth)Face(Pos(target));
            if(Mouth&&hat!=null&&hat.part!=null&&hat.part.sprite){
                hat.part.sprite.flipX=profile<0;hat.Place(-.028f*profile,.038f,1.042f);
            }
            edge.Profile=profile;edge.Show(rig.Growth,rig.Attack);
            float dx=target?(Pos(target).x-Pos(pelvis).x)/size:0;
            float d=Mathf.Abs(dx);
            bool down=target&&target.Person&&Pos(target).y<Pos(pelvis).y+.012f*size;
            var approach=down?ApproachLow(target):target;
            bool viable=rig.Orient(approach)&&!down&&rig.Standing&&rig.PairedFeet&&!Cracked&&!Stutter.Active(host)&&target&&d>1.77f&&Mathf.Abs(Pos(rib).y-Pos(target).y)<1.36f*size;
            if(!engaged&&viable&&age>=due){
                side=Mathf.Sign(dx);phase=0;engaged=true;
            }
            float burst=0;
            float twitch=0;
            if(engaged){
                phase+=Time.fixedDeltaTime;
                if(!viable||side!=Mathf.Sign(dx)||phase>=.635f){
                    engaged=false;due=age+.446f;
                }else if(phase<.253f){
                    twitch=.68f*Mathf.Sin(phase*93f);
                }else{
                    if(rig.Burst==0){rushes++;Vox.At(rib,Cue.Rush);}
                    burst=side*Mathf.Clamp((d-1.11f)*6.28f,2.91f,6.12f);
                    twitch=-.37f;
                }
            }
            rig.Windup=twitch;rig.Burst=burst;
            rig.DriveLimit=down?1.42f:Cracked?1.46f:engaged?.685f:2.085f;
            rig.StandOff=down?1.126f:0;
            if(!Cracked){
                int show=!engaged?0:phase<.22f?1:2;
                unit.part.sprite.sprite=marks[show];
                unit.Place(.115f,.018f,show==2?.983f:.862f);
            }
            rig.Move(approach);
        }
        internal override void End(){
            if(finished)return;
            if(relay)Destroy(relay);
            if(panel)panel.enabled=false;
            if(edge!=null)edge.Stop();
            if(unit!=null&&unit.part!=null&&unit.part.sprite)unit.part.sprite.sprite=marks[3];
            base.End();
        }
    }
}
