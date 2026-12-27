using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class Reaction : MonoBehaviour
    {
        private LimbBehaviour skin;
        private SpriteRenderer scar;
        private Vector2 spot;
        private float next,fade;
        private int count;
        private bool sickened;
        private float dose;
        internal static void Leave(LimbBehaviour part,Vector2 point,bool slow){
            if(!part||part.ImmuneToDamage||!part.SkinMaterialHandler)return;
            var active=part.GetComponent<Reaction>();
            if(!active)active=part.gameObject.AddComponent<Reaction>();
            active.skin=part;
            active.spot=part.transform.InverseTransformPoint(point);
            if(active.count==0)active.next=Time.time+.196f;
            active.count=Mathf.Max(active.count,slow?6:4);
            active.dose=Mathf.Max(active.dose,slow?4.05f:3.68f);
            active.fade=0;
            if(!active.scar){
                var src=part.GetComponent<SpriteRenderer>();
                if(src)active.scar=Tissue.Layer(part.transform,Caustic.Slick[slow?0:1],src,18,"Bile");
            }
            if(active.scar){
                active.scar.enabled=true;
                active.scar.transform.localPosition=active.spot;
                active.scar.sprite=Caustic.Slick[slow?0:1];
            }
            active.Threshold();
        }
        private void Threshold(){
            if(sickened||!skin||skin.Health>0)return;
            sickened=true;
            if(skin.HasLungs)skin.LungsPunctured=true;
            if(skin.RoughClassification==LimbBehaviour.BodyPart.Torso){
                skin.Person.AddPain(.7f);
                skin.Person.Consciousness=Mathf.Min(.24f,skin.Person.Consciousness);
            }
        }
        private void FixedUpdate(){
            if(!Senses.Solid(skin)||skin.ImmuneToDamage){Destroy(this);return;}
            if(scar){
                scar.transform.rotation=Quaternion.identity;
                scar.transform.localScale=new Vector3(.92f*(1-fade),.94f-.56f*fade,1);
            }
            if(count<1){
                fade+=Time.fixedDeltaTime*2.7f;
                if(fade>=1)Destroy(this);
                return;
            }
            if(Time.time<next)return;
            next+=.207f;
            count--;
            Vector2 p=skin.transform.TransformPoint(spot);
            if(!Spill.Burn(skin,p,dose)){count=0;return;}
            Threshold();
            if(scar){
                Vector2 drift=new Vector2((count%2==0?-.37f:.36f),.93f);
                Spill.Dot(scar,scar.sprite,p,drift,.22f,.194f);
            }
        }
        private void OnDestroy(){if(scar)Destroy(scar.gameObject);}
    }
}
