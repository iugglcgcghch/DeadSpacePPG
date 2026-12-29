using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class BroodPouch : MonoBehaviour, IPlasmaSurface
    {
        internal Pregnant owner;
        public void Shot(Shot s){if(owner)owner.Puncture(s.point);}
        public void Stabbed(Stabbing s){if(owner)owner.Puncture(s.point);}
        public void Use(ActivationPropagation s){if(owner)owner.Switch();}
    }

    public sealed class Pregnant : Revenant
    {
        private static Sprite intact,empty,hood,claw;
        internal static void Register(){
            claw=ModAPI.LoadSprite("art-wader.png",3.4f,true);
            intact=ModAPI.LoadSprite("art-brood.png",3.04f,true);
            empty=ModAPI.LoadSprite("art-void.png",3.04f,true);
            hood=ModAPI.LoadSprite("art-bale.png",3.34f,true);
            Sunder.Mutant<Pregnant>("Pregnant","A heavy blade carrier. Cut the arms to stop it safely. A hit to the belly releases five Swarmers. Activate its abdomen before the hit to switch to one Lurker.","art-pregnant.png");
        }
        private readonly GameObject[] brood=new GameObject[5];
        private BoneArt bones;
        private Beam sac;
        private BroodPouch sensor;
        private CircleCollider2D belly;
        private int initialGut,hatches;
        private float timeOpen;
        private bool punctured;
        public bool Open,Large;
        private void Start(){
            if(!Init(true,false))return;
            Bend();
            bones=new BoneArt(host,rig,Build.Brood);bones.Show(rig.Growth,0);
            Wrap(head,hood,.021f,-.029f,1.258f,9,1.035f);
            Workwear.Cover(Part("FootFront"),claw,1.58f,1.48f,.033f,.003f,5,1.15f);
            Workwear.Cover(Part("Foot"),claw,1.58f,1.48f,.033f,.003f,5,.83f);
            Workwear.Cover(rib,BoneArt.Ribs,1.47f,1.49f,-.062f,.069f,3,.886f);
            Workwear.Cover(pelvis,BoneArt.Flesh,1.45f,1.29f,0,.06f,4,1.15f);
            foreach(string key in new[]{"UpperLegFront","UpperLeg","LowerLegFront","LowerLeg"})
                Workwear.Cover(Part(key),BoneArt.Flesh,1.17f,.91f,-.021f,.017f,2,key.EndsWith("Front")?.91f:.79f);
            sac=Wrap(mid,Open?empty:intact,.163f,-.035f,1.08f,13,1.09f);
            belly=mid.gameObject.AddComponent<CircleCollider2D>();
            belly.radius=.405f;belly.offset=new Vector2(.163f,-.035f);
            if(Open){belly.enabled=false;rig.Prone=true;timeOpen=2;}
            else{
                foreach(var c in host.GetComponentsInChildren<Collider2D>()){
                    if(c&&c.enabled&&c!=belly)Physics2D.IgnoreCollision(c,belly,true);
                }
                sensor=mid.gameObject.AddComponent<BroodPouch>();sensor.owner=this;
                initialGut=Sunder.Wounds(mid);
            }
            Tint();
            if(Defeated)End();
        }
        internal void Switch(){
            if(Open||punctured||!started)return;
            Large=!Large;Tint();
        }
        private void Tint(){
            if(sac!=null&&sac.part!=null&&sac.part.sprite)
                sac.part.sprite.color=!Open&&Large?new Color(.76f,1.09f,1.34f):Color.white;
        }
        internal void Puncture(Vector2 hit){
            if(!started||!belly||!mid||Open||punctured)return;
            if(((Vector2)mid.transform.InverseTransformPoint(hit)-belly.offset).sqrMagnitude>.259f)return;
            punctured=true;
        }
        private void Burst(){
            if(Open||!Sunder.Physical(mid)||!belly)return;
            Open=true;timeOpen=0;Vox.At(mid,Cue.Brood);
            belly.enabled=false;
            if(sensor)Destroy(sensor);
            if(sac.part!=null&&sac.part.sprite)sac.part.sprite.sprite=empty;
            Tint();
            var asset=ModAPI.FindSpawnable("Bowling Ball");
            if(!asset||!asset.Prefab)return;
            Vector2 origin=mid.transform.TransformPoint(belly.offset);
            float side=Mathf.Sign(mid.transform.lossyScale.x);
            float scale=Mathf.Clamp(size,.53f,1.93f);
            var body=mid.PhysicalBehaviour.rigidbody;
            Vector2 carry=Vector2.ClampMagnitude(body.GetPointVelocity(origin),4f*scale);
            int goal=Large?1:brood.Length;
            for(int i=0;i<goal;i++){
                float y=Large?0:(i-2)*.149f;
                Vector2 at=origin+new Vector2(side*.041f*(i%2),y)*scale;
                Vector2 throwOff=Large?new Vector2(1.58f*side,1.16f):new Vector2(side*(.65f+2.8f*((i*3)%5)/4f),1.21f+y*5.75f);
                if(!eyes.Path(origin,at,host,null,null))at=origin;
                var child=Instantiate(asset.Prefab,at,Quaternion.identity) as GameObject;
                if(!child)continue;
                brood[i]=child;hatches++;
                child.name=Large?"Lurker":"Swarmer";
                child.transform.localScale=new Vector3(scale*side,scale,1);
                if(Large)child.AddComponent<Lurker>().Spill(host,carry+throwOff*scale);
                else child.AddComponent<Swarmer>().Spill(host,carry+throwOff*scale);
            }
            body.AddForce(body.mass*scale*new Vector2(-side*1.87f,-1.41f),ForceMode2D.Impulse);
        }
        private void FixedUpdate(){
            if(!started||!host||!mid)return;
            if(!Open&&(punctured||Sunder.Wounds(mid)>initialGut))Burst();
            if(Open){
                timeOpen+=Time.fixedDeltaTime;
                if(sac!=null)sac.Place(.163f,-.035f,Mathf.Lerp(1.122f,.792f,Tissue.Ease(.018f,.421f,timeOpen)));
                rig.Prone=true;
            }
            if(!Ready())return;
            if(!Link||Damage>=6||rig.Blades==0){End();return;}
            if(!Open)sac.Place(.163f,-.035f,1.07f+.016f*Mathf.Sin(age*4.09f)+.025f*Mathf.Sin(age*2.41f));
            rig.Paint();bones.Show(rig.Growth,rig.Attack);
            if(Open&&timeOpen<(Large?2.084f:.925f)){
                target=null;
                if(timeOpen<.65f){
                    var r=rib.PhysicalBehaviour.rigidbody;
                    float wave=Mathf.Cos(timeOpen*34f);
                    r.AddTorque(r.inertia*(wave*45-18*rig.Facing));
                }
                return;
            }
            See(8.4f);
            rig.DriveLimit=1.17f;rig.StandOff=1.12f;
            rig.Windup=-.39f-.09f*Mathf.Sin(age*3.74f);
            rig.Move(target);
        }
        internal override void End(){
            if(finished)return;
            if(bones!=null)bones.Stop();
            base.End();
        }
        protected override void OnDestroy(){
            base.OnDestroy();
            if(sensor)Destroy(sensor);
            if(belly)Destroy(belly);
            foreach(var g in brood)if(g)Destroy(g);
        }
    }
}
