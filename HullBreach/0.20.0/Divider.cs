using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation] internal sealed class Seam : MonoBehaviour, IPlasmaSurface
    {
        internal Divider colony;
        internal int section;
        public void Shot(Shot s){if(colony)colony.Wound(section,s.damage);}
        public void Stabbed(Stabbing s){if(colony)colony.Wound(section,16);}
        public void Use(ActivationPropagation a){if(colony)colony.Loosen(section);}
    }
    public sealed partial class Divider : Revenant
    {
        private static Sprite skull,thorax,strings,baseBone,hum,ulna,femur,shin,toes,fingers;
        internal static Sprite Rope,Hook;
        private static Sprite Load(string f){return ModAPI.LoadSprite("art-"+f+".png",3.59f,true);}
        internal static void Register(){
            skull=Load("gallow");thorax=Load("ladder");strings=Load("threads");baseBone=Load("knot");
            hum=Load("huskarm");ulna=Load("gallowsarm");femur=Load("longthigh");shin=Load("ropeleg");
            toes=Load("wirefoot");fingers=Load("pronghand");Rope=Load("tether");Hook=Load("cleft");
            Sunder.Mutant<Divider>("Divider","A slow strangler with a long reach. Damage it or activate its chest to scatter the colony. The head can take another body. Immobilise a limb before the split to trap it.","art-divider.png");
        }
        public bool Tall,Scatter;
        public int Quiet,Trauma;
        private readonly Drift[] scraps=new Drift[6];
        private readonly Segment[] wrists=new Segment[2];
        private readonly CapsuleCollider2D[] claws=new CapsuleCollider2D[2];
        private readonly LimbBehaviour[] roots=new LimbBehaviour[6];
        
        private float unravel,lastHit=-99;
        private bool coming;
        private int freed;
        private void Start(){
            if(!Tall){
                var s=transform.localScale;
                transform.localScale=new Vector3(s.x*1.42f,s.y*1.42f,s.z);
                Tall=true;
                Physics2D.SyncTransforms();
            }
            if(!Init(false,false))return;
            roots[0]=head;roots[1]=left;roots[2]=right;
            roots[3]=Part("UpperLegFront");roots[4]=Part("UpperLeg");roots[5]=rib;
            rig.Dangling=true;rig.Pacifist=true;rig.StandOff=1.275f;rig.DriveLimit=.714f;
            foreach(var l in host.Limbs)if(l)Dress(l);
            for(int j=0;j<2;j++)MakeHand(j);

            if(Scatter){Scatter=false;BreakApart(true);return;}
            if(Defeated){End();return;}
            Thread();
        }
        internal static int Slot(LimbBehaviour l){
            if(l.HasBrain)return 0;
            if(l.name.Contains("Arm"))return l.name.EndsWith("Front")?1:2;
            if(l.name.Contains("Leg")||l.name.Contains("Foot"))return l.name.EndsWith("Front")?3:4;
            return 5;
        }
        private void Dress(LimbBehaviour l){
            var c=l.gameObject.AddComponent<Seam>();
            c.colony=this;c.section=Slot(l);
            var source=l.GetComponent<SpriteRenderer>();
            if(!source)return;
            var pic=skull;
            float w=.34f,h=.414f,x=.013f,y=0;
            switch(l.name){
                case "Head":y=-.012f;break;
                case "UpperBody":pic=thorax;w=.467f;h=.453f;x=-.03f;break;
                case "MiddleBody":pic=strings;w=.296f;h=.369f;x=-.015f;break;
                case "LowerBody":pic=baseBone;w=.353f;h=.373f;x=0;break;
                case "UpperArm":case "UpperArmFront":pic=hum;w=.236f;h=.442f;x=0;break;
                case "LowerArm":case "LowerArmFront":pic=ulna;w=.214f;h=.525f;x=0;break;
                case "UpperLeg":case "UpperLegFront":pic=femur;w=.225f;h=.533f;x=0;break;
                case "LowerLeg":case "LowerLegFront":pic=shin;w=.195f;h=.484f;x=0;break;
                case "Foot":case "FootFront":pic=toes;w=.276f;h=.172f;x=.013f;y=.021f;break;
            }
            var sr=Tissue.Layer(l.transform,pic,source,3,"Colony");
            var tr=sr.transform;tr.localPosition=new Vector3(x,y,0);
            tr.localScale=new Vector3(w/pic.bounds.size.x,h/pic.bounds.size.y,1);
            float shade=c.section==2||c.section==4?.724f:1.06f;
            sr.color=new Color(shade,shade,shade,1);
            sr.enabled=true;source.enabled=false;
        }
        private void MakeHand(int j){
            var arm=j==0?hand:other;
            if(!Sunder.Physical(arm))return;
            wrists[j]=BoneArt.On(arm,fingers,5,j==0?1.1f:.731f);
            wrists[j].Spot(new Vector2(.016f,-.389f),.76f);
            var hit=claws[j]=arm.gameObject.AddComponent<CapsuleCollider2D>();
            hit.size=new Vector2(.141f,.303f);hit.offset=new Vector2(.015f,-.349f);
            foreach(var c in host.GetComponentsInChildren<Collider2D>())
                if(c&&c.enabled&&hit!=c&&c.attachedRigidbody!=hit.attachedRigidbody)Physics2D.IgnoreCollision(c,hit,true);
        }
        internal void Wound(int j,float damage){
            if(!started||damage<=0)return;
            if(Scatter){if(scraps[j]!=null)scraps[j].Stop();return;}
            if(finished||Time.time-lastHit<.074f)return;
            lastHit=Time.time;
            Trauma+=damage>=44f?2:1;
            if(Trauma>=3)coming=true;
        }
        internal void Loosen(int section){
            if(Scatter){if(scraps[section]!=null)scraps[section].Off();return;}
            if(section==5)coming=true;
        }
        private bool WholeLeg(LimbBehaviour limb,string suffix){
            var calf=Part("LowerLeg"+suffix);
            return Sunder.Parent(limb,pelvis)&&Sunder.Parent(calf,limb)&&Sunder.Parent(Part("Foot"+suffix),calf);
        }
        private void FixedUpdate(){
            if(!started||!host)return;
            if(Scatter){foreach(var drift in scraps)if(drift!=null)drift.Tick();return;}
            if(finished)return;
            if(host.IsAlive()||rib&&rib.PhysicalBehaviour&&rib.PhysicalBehaviour.BurnProgress>.68f){End();return;}
            if(!Mouth||!Link||!Arm(true)||!Arm(false)||!WholeLeg(roots[3],"Front")||!WholeLeg(roots[4],""))coming=true;
            if(coming){
                if(unravel==0)Unhook();
                unravel+=Time.fixedDeltaTime;
                if(unravel>.282f)BreakApart(false);
                return;
            }
            if(!Ready()){Unhook();return;}
            See(10);
            rig.Paint();
            bool look=rig.Orient(target);
            Snatch(look);
            rig.Move(target);
            for(int i=0;i<2;i++){
                var w=wrists[i];
                if(w!=null&&w.tr)w.tr.localRotation=Quaternion.Euler(0,0,8+12*Mathf.Sin(age*3.8f+3*i)+23*rig.Reach);
            }
        }
        private void BreakApart(bool paste){
            if(Scatter)return;
            if(!paste)Vox.At(rib,Cue.Scatter);End();Scatter=true;
            for(int j=0;j<6;j++){
                var limb=roots[j];
                if(!Sunder.Physical(limb))continue;
                var parent=j<3?rib:pelvis;
                if(j<5&&Sunder.Parent(limb,parent))limb.Slice();
                if(j<5)Sunder.Free(host,limb,parent);
                if((Quiet&(1<<j))!=0||limb.PhysicalBehaviour.BurnProgress>.53f)continue;
                var fragment=new Drift(this,j,limb);
                scraps[j]=fragment;freed++;
                if(!paste)fragment.Scatter();
            }
        }
        internal override void End(){
            if(finished)return;
            Unhook();
            base.End();
        }
        protected override void OnDestroy(){
            foreach(var q in scraps)if(q!=null)q.Off();
            foreach(var c in claws)if(c)Destroy(c);
            base.OnDestroy();
        }
    }
}
