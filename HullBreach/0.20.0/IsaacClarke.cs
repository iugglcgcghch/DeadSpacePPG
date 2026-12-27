using UnityEngine;

namespace ShadowHitchhiker
{
    public sealed class IsaacClarke : MonoBehaviour
    {
        private static readonly Sprite[] garment=new Sprite[14];
        private static readonly string[] images={"helmet","chest","waist","belt","upper","cuff","thigh","shin","boot","farupper","farcuff","farthigh","farshin","farboot"};
        private readonly SpriteRenderer[] fabric=new SpriteRenderer[14];
        private readonly SpriteRenderer[] original=new SpriteRenderer[14];
        private readonly LimbBehaviour[] joints=new LimbBehaviour[14];
        private int count;
        private float next,bootUntil;
        private PersonBehaviour owner;
        private bool living,booted;
        private Footfalls walker;
        private bool shoeReady,leftFloor,rightFloor;
        internal static void Register()
        {
            for(int i=0;i<images.Length;i++)
                garment[i]=ModAPI.LoadSprite("art-rig-"+images[i]+".png",1.8f,true);
            Sunder.Mutant<IsaacClarke>("Isaac Clarke","Isaac in the Level 3 Engineering Suit. A normal Human with no extra armour or immunity. Spawn the Plasma Cutter separately and fit it to his hand.","art-isaac.png");
        }
        private void Fit(PersonBehaviour p,string name,int id,int order,float width,float height,float x,float y)
        {
            var part=Senses.Part(p,name);
            if(!part)return;
            var skin=part.GetComponent<SpriteRenderer>();
            if(!skin||!garment[id])return;
            int slot=count++;
            original[slot]=skin;joints[slot]=part;
            skin.color=new Color(.14f,.125f,.142f,skin.color.a);
            var patch=Tissue.Layer(part.transform,garment[id],skin,order,"Engineering suit "+images[id]);
            patch.transform.localPosition=new Vector3(x,y,0);
            var size=garment[id].bounds.size;
            patch.transform.localScale=new Vector3(width/size.x,height/size.y,1f);
            patch.enabled=skin.enabled;
            fabric[slot]=patch;
        }
        private void Start(){
            if(count>0)return;
            var p=GetComponent<PersonBehaviour>();
            if(!p)return;
            owner=p;living=p.IsAlive();bootUntil=Time.time+.48f;
            Fit(p,"Head",0,6,.409f,.393f,.012f,.018f);
            Fit(p,"UpperBody",1,4,.471f,.420f,-.041f,.010f);
            Fit(p,"MiddleBody",2,2,.376f,.267f,-.045f,0);
            Fit(p,"LowerBody",3,3,.391f,.353f,-.011f,-.004f);
            for(int j=0;j<2;j++){
                string side=j==0?"Front":"";
                int id=4+5*j;
                Fit(p,"UpperArm"+side,id,4,.251f,.434f,-.039f,.011f);
                Fit(p,"LowerArm"+side,id+1,3,.222f,.48f,0,0);
                Fit(p,"UpperLeg"+side,id+2,2,.243f,.501f,0,0);
                Fit(p,"LowerLeg"+side,id+3,3,.236f,.459f,0,0);
                Fit(p,"Foot"+side,id+4,4,.327f,.174f,0,.027f);
            }
        }
        private void LateUpdate(){
            if(Time.time<next)return;
            next=Time.time+.085f;
            if(owner&&count>=2){
                bool awake=owner.IsAlive();
                if(!booted&&awake)booted=Time.time>=bootUntil||Vox.At(joints[1],Cue.Rig);
                if(living&&!awake)Vox.At(joints[1],Cue.Vitals);
                if(awake&&count==14&&joints[1]&&joints[8]&&joints[13]&&!joints[1].Frozen){
                    var chest=joints[1].PhysicalBehaviour;
                    bool left=joints[8].IsOnFloor,right=joints[13].IsOnFloor;
                    if(chest&&chest.rigidbody){
                        var v=chest.rigidbody.velocity;
                        if(shoeReady&&((left&&!leftFloor)||(right&&!rightFloor))&&Mathf.Abs(v.x)>.2f)
                            walker.Plant(chest,Cue.BootA,Cue.BootB,.194f);
                        walker.Idle(chest,v.sqrMagnitude<.05f&&(left||right),Cue.Valve,Cue.Valve);
                    }
                    shoeReady=true;leftFloor=left;rightFloor=right;
                }
                living=awake;
            }
            for(int i=0;i<count;i++){
                var part=joints[i];var layer=fabric[i];
                if(!layer)continue;
                layer.enabled=part&&original[i]&&original[i].enabled&&part.PhysicalBehaviour&&!part.PhysicalBehaviour.isDisintegrated;
                if(!layer.enabled)continue;
                layer.sortingLayerID=original[i].sortingLayerID;
                float tone=(1f-.76f*Mathf.Clamp01(part.PhysicalBehaviour.BurnProgress));
                float damage=1f-Mathf.Clamp01(part.Health/Mathf.Max(.01f,part.InitialHealth));
                layer.color=new Color(tone,tone*(1f-.15f*damage),tone*(1f-.14f*damage),1f);
            }
        }
        private void OnDestroy(){
            for(int i=0;i<count;i++)if(fabric[i])Destroy(fabric[i].gameObject);
        }
    }
}
