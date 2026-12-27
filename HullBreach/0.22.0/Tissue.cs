using UnityEngine;

namespace ShadowHitchhiker
{
    internal static class Tissue
    {
        internal static Sprite Muscle,Shank,Thorn,Cord,Tip,Knee,Lingual;
        internal static void Load()
        {
            Muscle=ModAPI.LoadSprite("flexor.png",3,true);
            Shank=ModAPI.LoadSprite("shank.png",3,true);
            Thorn=ModAPI.LoadSprite("thorn.png",3,true);
            Cord=ModAPI.LoadSprite("cord.png",3,true);
            Tip=ModAPI.LoadSprite("tip.png",3,true);
            Lingual=ModAPI.LoadSprite("throat.png",3,true);
            Knee=ModAPI.LoadSprite("knuckle.png",3,true);
        }
        internal static SpriteRenderer Layer(Transform parent,Sprite sprite,SpriteRenderer source,int order,string name)
        {
            var go=new GameObject(name);
            go.transform.SetParent(parent,false);
            go.AddComponent<Optout>();
            var sr=go.AddComponent<SpriteRenderer>();
            sr.sprite=sprite;
            sr.sortingLayerID=source.sortingLayerID;
            sr.sortingOrder=source.sortingOrder+order;
            sr.enabled=false;
            return sr;
        }
        internal static float Ease(float a,float b,float t)
        {
            return Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        }
        internal static Vector2 Curve(Vector2 a,Vector2 b,Vector2 c,Vector2 d,float t)
        {
            float s=1-t;
            return (s*s*s)*a+(3*s*s*t)*b+(3*s*t*t)*c+(t*t*t)*d;
        }
    }
    internal sealed class Segment
    {
        internal readonly SpriteRenderer sprite;
        internal readonly Transform tr;
        private readonly float height;
        internal Segment(Transform parent,Sprite image,SpriteRenderer source,int order,float shade)
        {
            sprite=Tissue.Layer(parent,image,source,order,"Tendon");
            sprite.color=new Color(shade,shade,shade,1);
            tr=sprite.transform;
            height=image.bounds.size.y;
        }
        internal void Set(Vector2 a,Vector2 b,float width)
        {
            Vector2 v=b-a;
            float length=v.magnitude;
            bool draw=length>.001f&&width>.012f;
            if(sprite.enabled!=draw)sprite.enabled=draw;
            if(!draw)return;
            tr.localPosition=(a+b)*.5f;
            tr.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(v.x,-v.y)*Mathf.Rad2Deg);
            tr.localScale=new Vector3(width,(length+.011f*width)/height,1);
        }
        internal void Spot(Vector2 p,float width)
        {
            sprite.enabled=width>.01f;
            tr.localPosition=p;
            tr.localScale=new Vector3(width,width,1);
        }
        internal void Hide(){if(sprite.enabled)sprite.enabled=false;}
    }
}
