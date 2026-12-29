using UnityEngine;
namespace ShadowHitchhiker
{
    internal static class Workwear
    {
        private static Sprite hood,upper,middle,waist,sleeve,wrist,trouser,guard,boot;
        private static Sprite Load(string part){return ModAPI.LoadSprite("art-"+part+".png",3.2f,true);}
        internal static void Load(){
            hood=Load("parka");upper=Load("coat");middle=Load("hemp");waist=Load("waist");
            sleeve=Load("sleeve");wrist=Load("brace");trouser=Load("trouser");guard=Load("guard");boot=Load("boot");
        }
        internal static void Cover(LimbBehaviour l,Sprite part,float width,float height,float dx,float dy,int order,float light)
        {
            if(!l||!part)return;
            var source=l.GetComponent<SpriteRenderer>();
            if(!source||!source.sprite)return;
            var origin=source.sprite.bounds;
            var sr=Tissue.Layer(l.transform,part,source,order,"Workwear");
            sr.color=new Color(light,light,light,1);
            sr.transform.localPosition=origin.center+new Vector3(dx,dy,0);
            sr.transform.localScale=new Vector3(width*origin.size.x/part.bounds.size.x,height*origin.size.y/part.bounds.size.y,1);
            sr.enabled=true;
        }
        internal static void Dress(PersonBehaviour human){
            Cover(Senses.Part(human,"Head"),hood,1.325f,1.29f,-.016f,.012f,3,1);
            Cover(Senses.Part(human,"UpperBody"),upper,1.22f,1.33f,0,0,2,1);
            Cover(Senses.Part(human,"MiddleBody"),middle,1.22f,1.31f,0,-.012f,2,.965f);
            Cover(Senses.Part(human,"LowerBody"),waist,1.21f,1.17f,0,0,1,.95f);
            for(int i=0;i<2;i++){
                string side=i==0?"Front":"";
                float shade=i==0?1:.75f;
                Cover(Senses.Part(human,"UpperArm"+side),sleeve,1.31f,1.21f,0,0,2,shade);
                Cover(Senses.Part(human,"LowerArm"+side),wrist,1.28f,1.135f,0,0,2,shade);
                Cover(Senses.Part(human,"UpperLeg"+side),trouser,1.34f,1.12f,0,0,1,shade);
                Cover(Senses.Part(human,"LowerLeg"+side),guard,1.35f,1.19f,0,0,1,shade);
                Cover(Senses.Part(human,"Foot"+side),boot,1.11f,1.34f,0,.006f,1,shade);
            }
        }
    }
}
