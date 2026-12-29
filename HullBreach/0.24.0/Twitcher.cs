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
            Sunder.Mutant<Twitcher>("Twitcher","A relentless sprinter with violent muscle spasms. Shoot the blue unit on its chest to cripple its speed and briefly slow nearby mutants.","art-twitcher.png");
        }
        private Beam hat,unit;
        private Regulator relay;
        private BoneArt edge;
        private float breath;
        private int pulses,stalled;
        private bool running;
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
            if(Defeated)End();
        }
        internal void Contact(Vector2 hit){
            if(!started||Cracked||finished||!panel)return;
            var p=(Vector2)rib.transform.InverseTransformPoint(hit);
            if(Mathf.Abs(p.y-panel.offset.y)>.145f||Mathf.Abs(p.x-panel.offset.x)>.323f)return;
            Cracked=true;running=false;Vox.At(rib,Cue.Fault);rig.Overdrive=false;rig.DriveLimit=1.46f;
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
            rig.Overdrive=!Cracked&&!Stutter.Active(host);
            rig.DriveLimit=down?1.42f:Cracked?1.46f:rig.Overdrive?5.78f:1.95f;
            rig.StandOff=down?1.126f:1.18f;
            rig.Move(approach);
            bool chasing=rig.Overdrive&&target&&rig.Standing&&rig.PairedFeet&&d>1.75f&&!down;
            if(chasing&&!running&&age>=breath){Vox.At(rib,Cue.Rush);breath=age+1.73f;}
            running=chasing;
            if(!Cracked){
                int show=rig.Overdrive?(rig.Spike>.48f?2:chasing?1:0):0;
                unit.part.sprite.sprite=marks[show];
                unit.Place(.115f,.018f,show==2?.965f:.862f);
            }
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

    internal sealed partial class Puppet
    {
        internal bool Overdrive;
        private float lockTime,interval,neckKick,ribKick,nearKick,farKick,jerkSide;
        private int pulseIndex;
        internal float Spike {get{return Mathf.Abs(neckKick);}}

        private static float Contraction(float t){
            if(t<=0||t>.227f)return 0;
            return Ramp(0,.026f,t)-1.68f*Ramp(.055f,.105f,t)+.68f*Ramp(.143f,.219f,t);
        }
        private void Spasms(float dt){
            if(!Overdrive){
                neckKick=ribKick=nearKick=farKick=lockTime=interval=0;
                return;
            }
            lockTime+=dt;
            if(lockTime>=interval){
                lockTime=0;
                int n=++pulseIndex;
                float u=Mathf.Repeat(n*.6180339f+(person.GetInstanceID()&31)*.076f,1);
                interval=n%5==2?.158f:Mathf.Lerp(.191f,.312f,u);
                jerkSide=(n%6==2||n%6==3||n%6==5?-1:1)*Mathf.Lerp(.91f,1.08f,u);
            }
            float pull=activeArm!=0?.38f:1f;
            bool recoil=lockTime>=.073f&&lockTime-dt<.073f;
            if((lockTime==0||recoil)&&rise>.35f&&!landing&&Link(Skull,Rib)&&!parts[Skull].Frozen){
                var a=rb[Skull];var b=rb[Rib];
                float strength=Mathf.Lerp(19.6f,9.5f,Mathf.InverseLerp(.90f,1.08f,size));
                float kick=jerkSide*facing*pull*(recoil?-.85f:1)*strength*(a.inertia*b.inertia)/Mathf.Max(.000001f,a.inertia+b.inertia);
                a.AddTorque(kick,ForceMode2D.Impulse);
                b.AddTorque(-kick,ForceMode2D.Impulse);
            }
            neckKick=jerkSide*Contraction(lockTime)*pull;
            ribKick=jerkSide*Contraction(lockTime-.034f)*pull;
            nearKick=jerkSide*Contraction(lockTime-(pulseIndex%2==0?.015f:.068f))*pull;
            farKick=-jerkSide*Contraction(lockTime-(pulseIndex%2==0?.076f:.006f))*pull;
        }
    }
}
