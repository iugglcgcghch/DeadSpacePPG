using UnityEngine;
namespace ShadowHitchhiker
{
    public sealed class Waster : MonoBehaviour
    {
        internal static void Register(){
            Workwear.Load();
            Sunder.Mutant<Waster>("Waster","A worker gripping a vanilla Axe. Cutting off a leg or an arm produces different survivors. Aim for the three amber tips.","art-waster.png");
        }
        private readonly Puppet rig=new Puppet();
        private readonly Lifecycle claim=new Lifecycle();
        private readonly Senses eyes=new Senses();
        private LimbBehaviour head,rib,mid,pelvis,front,back,fa,ba,ll,rl,lf,rf,anchor,victim;
        private PersonBehaviour host;
        private Feelers rack;
        private bool changedShoulder;
        private readonly HandTool axe=new HandTool();
        public bool Disarmed,Converted;
        [HideInInspector] public bool Fresh;
        private readonly Segment[] scars=new Segment[6];
        [HideInInspector] public float change;
        private void Morph(float u){
            for(int j=0;j<scars.Length;j++){
                var piece=scars[j];
                if(piece==null||!piece.tr)continue;
                float t=Tissue.Ease(.035f+.147f*j,.447f+.147f*j,u);
                if(j==0)piece.Spot(new Vector2(.016f,-.043f),t);
                else{
                    Vector2 a=new Vector2(j==1?.092f:-.057f,j>2?.122f:.095f);
                    Vector2 b=new Vector2(j==1?-.071f:.038f,j==5?-.213f:-.124f);
                    piece.Set(a,Vector2.Lerp(a,b,t),t*(j==2?.65f:.85f));
                }
            }
        }
        private void LetGo(){
            if(changedShoulder&&front&&front.Joint)front.Joint.useLimits=true;
            changedShoulder=false;
            Disarmed=true;
            eyes.Equipped=eyes.EquippedHead=null;
            rig.EquipAxe(null,null);
            axe.Drop();
        }
        private int upperHits,lowerHits,postSplit;
        private float scan,elapsed;
        private bool active,done,parted;
        public int Half,Missing;
        public bool Defeated;
        private LimbBehaviour Get(string n){return Senses.Part(host,n);}
        private int Top(){return Sunder.Wounds(rib)+Sunder.Wounds(head)+Sunder.Wounds(front)+Sunder.Wounds(back)+Sunder.Wounds(fa)+Sunder.Wounds(ba);}
        private int Bottom(){return Sunder.Wounds(pelvis)+Sunder.Wounds(ll)+Sunder.Wounds(lf)+Sunder.Wounds(rl)+Sunder.Wounds(rf);}
        private int Core(){return Sunder.Wounds(anchor);}
        private bool Linked(LimbBehaviour c,LimbBehaviour p){return Sunder.Parent(c,p);}
        private bool HasHips(){return Linked(pelvis,mid)||Linked(mid,pelvis);}
        private void Start()
        {
            host=GetComponent<PersonBehaviour>();
            if(!host||!claim.TryLatch(host.GetInstanceID(),Time.time))return;
            head=Get("Head");rib=Get("UpperBody");mid=Get("MiddleBody");pelvis=Get("LowerBody");
            front=Get("UpperArmFront");back=Get("UpperArm");fa=Get("LowerArmFront");ba=Get("LowerArm");
            ll=Get("UpperLegFront");rl=Get("UpperLeg");lf=Get("LowerLegFront");rf=Get("LowerLeg");
            if(!rib||!mid||!pelvis){End();return;}
            Sunder.Kill(host);
            if(!Converted){
                Workwear.Dress(host);
                var jaw=BoneArt.On(head,BoneArt.Jaw,2,.81f);
                var hurt=BoneArt.On(rib,BoneArt.Flesh,1,.88f);
                var wound=BoneArt.On(mid,BoneArt.Ribs,3,.83f);
                if(jaw!=null)jaw.Spot(new Vector2(.015f,-.022f),.962f);
                if(hurt!=null)hurt.Set(new Vector2(.114f,.10f),new Vector2(-.049f,-.127f),.87f);
                if(wound!=null)wound.Spot(new Vector2(.05f,-.086f),.61f);
    
            }else{
                Disarmed=true;
                scars[0]=BoneArt.On(head,BoneArt.Jaw,4,.94f);
                scars[1]=BoneArt.On(rib,BoneArt.Flesh,4,1.13f);
                scars[2]=BoneArt.On(mid,BoneArt.Ribs,3,1);
                scars[3]=BoneArt.On(front,BoneArt.Flesh,3,1);
                scars[4]=BoneArt.On(back,BoneArt.Flesh,2,.78f);
                scars[5]=BoneArt.On(rl,BoneArt.Flesh,1,.78f);
                Morph(Fresh?Mathf.Clamp01((change-1.36f)/6.93f)*1.28f:2);
            }
            upperHits=Top();lowerHits=Bottom();
            anchor=rib;
            rig.Bind(rib,null);rig.Upright(false);
            if(!Fresh)rig.Decay(Puppet.ChangeTime);
            if(!Disarmed&&!Defeated&&Half==0&&axe.Equip(fa)){
                eyes.Equipped=axe.blade.GetComponent<Rigidbody2D>();
                eyes.EquippedHead=axe.edge;
                rig.EquipAxe(eyes.Equipped,axe.edge);
                if(front&&front.Joint&&front.Joint.useLimits){front.Joint.useLimits=false;changedShoulder=true;}
            }else Disarmed=true;
            active=true;
            if(Half!=0)Split(Half,true);
            if(Defeated)End();
        }
        private bool BothLegs(){return Linked(ll,pelvis)&&Linked(lf,ll)&&Linked(rl,pelvis)&&Linked(rf,rl);}
        private void Split(int which,bool restore)
        {
            if(parted)return;
            Half=which;parted=true;if(!restore)Vox.At(rib,Cue.Split);
            bool runner=Half==1;
            if(HasHips()){
                if(Linked(pelvis,mid))pelvis.Slice();
                else mid.Slice();
            }
            rig.Divide(runner);
            anchor=runner?pelvis:mid;
            if(!Sunder.Physical(anchor)){End();return;}
            rack=anchor.gameObject.AddComponent<Feelers>();
            rack.Init(anchor,runner,Missing,restore);
            LetGo();
            postSplit=Core();scan=0;
            if(!restore){
                var loose=runner?mid:pelvis;
                if(Sunder.Physical(loose)){
                    var r=loose.PhysicalBehaviour.rigidbody;
                    float sign=victim?Mathf.Sign(victim.transform.position.x-anchor.transform.position.x):Mathf.Sign(transform.lossyScale.x);
                    r.AddForce(r.mass*new Vector2(-sign*4.07f,runner?2.2f:-.43f),ForceMode2D.Impulse);
                }
            }
        }
        private void End()
        {
            if(done)return;
            Defeated=done=true;LetGo();
            if(rack)rack.Stop();
            claim.Release(Time.time);
        }
        private void OnDestroy(){axe.Discard();claim.Release(Time.time);}
        private void FixedUpdate()
        {
            if(done||!active)return;
            if(!Disarmed&&!axe.Held)LetGo();
            if(!host||!Sunder.Physical(anchor)||anchor.PhysicalBehaviour.BurnProgress>.71f||host.IsAlive()){End();return;}
            var r=anchor.PhysicalBehaviour.rigidbody;
            if(r.constraints==RigidbodyConstraints2D.FreezeAll||r.bodyType!=RigidbodyType2D.Dynamic||anchor.Frozen)return;
            if(Fresh){
                if(!HasHips()||!Linked(rib,mid)){End();return;}
                float before=change;
                change=Mathf.Min(Puppet.ChangeTime,change+Time.fixedDeltaTime);
                rig.ConvertStep(before,change,false);
                Morph(Mathf.Clamp01((change-1.36f)/6.93f)*1.28f);
                if(change>=9.31f)rig.Move(null);
                if(change>=Puppet.ChangeTime)Fresh=false;
                return;
            }
            if(Time.time>=scan){victim=eyes.Find(r.position,8.7f,host,null);scan=Time.time+.162f;}
            if(!Senses.Living(victim))victim=null;
            if(Half==0){
                bool low=!BothLegs()||Bottom()-lowerHits>=2;
                bool high=!Linked(head,rib)||!Linked(front,rib)||!Linked(back,rib)||!Linked(fa,front)||!Linked(ba,back)||
                    !Linked(rib,mid)||Top()-upperHits>=2;
                if(low&&high){End();return;}
                if(high||low||!HasHips())Split(low?2:1,false);
                else{rig.Paint();rig.Move(victim);return;}
            }
            if(done||!rack)return;
            elapsed+=Time.fixedDeltaTime;
            if(elapsed<.16f)Sunder.Free(host,mid,pelvis);
            Missing=rack.Severed;
            if(Missing==7||Core()-postSplit>=4||Half==1&&!BothLegs()){End();return;}
            var aligned=rig.Orient(victim)?victim:null;
            if(Half==1)rig.RunHalf(aligned,1.02f);
            else if(!rig.DragHalf(aligned,.79f)){End();return;}
            rack.Advance(aligned);
        }
    }
}
