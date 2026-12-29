using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Volley
    {
        private static Sprite[] shaft;
        private static void CutSprites(){
            if(shaft!=null&&shaft.Length>0&&shaft[0]&&shaft[0].texture==Quill.texture)return;
            Rect r=Quill.rect;
            int rows=Mathf.RoundToInt(r.height);
            shaft=new Sprite[rows];
            for(int i=0;i<rows;i++){
                Rect slice=new Rect(r.x,r.y+i,r.width,r.height-i);
                shaft[i]=Sprite.Create(Quill.texture,slice,new Vector2(.5f,0),Quill.pixelsPerUnit,0,SpriteMeshType.FullRect);
            }
        }
        private bool pinned;
        private float lead,elapsed,sinkFor;
        private int buried,limit;
        private Collider2D surface;
        private void Pin(RaycastHit2D contact,Vector2 at,Vector2 dir,LimbBehaviour limb){
            if(!contact.collider){Destroy(gameObject);return;}
            surface=contact.collider;
            pinned=true;
            var body=contact.rigidbody;
            Vector2 support=body?body.GetPointVelocity(at):Vector2.zero;
            float speed=Mathf.Max(0,Vector2.Dot(velocity-support,dir));
            float incidence=Mathf.Clamp01(-Vector2.Dot(dir,contact.normal));
            float force=Mathf.InverseLerp(2.4f,10.5f,speed)*(.46f+.54f*incidence);
            bool soft=limb&&!limb.IsAndroid;
            float fraction=soft?Mathf.Lerp(.485f,.703f,force):Mathf.Lerp(.062f,.23f,force);
            limit=Mathf.Clamp(Mathf.RoundToInt(shaft.Length*fraction),1,shaft.Length-2);
            sinkFor=soft?.119f:.105f;
            elapsed=0;
            sprite.sprite=shaft[0];
            float seat=limb?(limb.HasBrain?.026f:.009f)*Mathf.Abs(limb.transform.lossyScale.x):0;
            transform.position=at+dir*seat;
            transform.SetParent(surface.transform,true);
            if(limb){
                var sr=limb.GetComponent<SpriteRenderer>();
                if(sr){sprite.sortingLayerID=sr.sortingLayerID;sprite.sortingOrder=sr.sortingOrder-1;}
            }
            Destroy(gameObject,3.2f);
        }
        private void Penetrate(float dt){
            if(!surface||!surface.enabled||!sprite){Destroy(gameObject);return;}
            elapsed+=dt;
            float t=Mathf.Min(1f,elapsed/sinkFor);
            int depth=Mathf.RoundToInt(limit*t*(1.84f-.84f*t));
            if(depth>buried){buried=depth;sprite.sprite=shaft[buried];}
            if(t>=1)enabled=false;
        }
    }
}
