using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class FallAway : MonoBehaviour
    {
        internal GameObject owner;
        private float vanishAt;
        private void FixedUpdate()
        {
            if(!owner||!owner.activeInHierarchy||Time.time>vanishAt)Destroy(gameObject);
        }
        internal static void Cast(SpriteRenderer part,Rigidbody2D root,float weight,float life,bool longHandle)
        {
            if(!part||!part.enabled||!part.sprite||!root)return;
            Transform prev=part.transform;
            GameObject loose=new GameObject(longHandle?"Dropped hatchet":"Shed tissue");
            loose.layer=root.gameObject.layer;
            var t=loose.transform;
            t.position=prev.position;t.rotation=prev.rotation;t.localScale=prev.lossyScale;
            loose.AddComponent<Optout>();
            var sprite=loose.AddComponent<SpriteRenderer>();
            sprite.sprite=part.sprite;sprite.color=part.color;sprite.flipX=part.flipX;sprite.flipY=part.flipY;
            sprite.sortingLayerID=part.sortingLayerID;sprite.sortingOrder=part.sortingOrder;
            var info=loose.AddComponent<FallAway>();info.owner=root.gameObject;info.vanishAt=Time.time+life;
            Vector2 dim=sprite.sprite.bounds.size;
            var col=loose.AddComponent<BoxCollider2D>();col.size=new Vector2(dim.x*(longHandle?.19f:.54f),dim.y*.9f);
            if(longHandle){
                var cap=loose.AddComponent<BoxCollider2D>();
                cap.offset=new Vector2(0,-dim.y*.37f);
                cap.size=new Vector2(dim.x*.79f,dim.y*.16f);
                foreach(var o in root.GetComponents<Collider2D>())if(o&&o.enabled)Physics2D.IgnoreCollision(o,cap,true);
            }
            var r=loose.AddComponent<Rigidbody2D>();
            r.mass=weight;r.angularDrag=.53f;r.gravityScale=root.gravityScale;
            r.velocity=Vector2.ClampMagnitude(root.GetPointVelocity(t.position),5)+new Vector2(.35f,.69f);
            r.angularVelocity=longHandle?79:183;
            if(root.GetComponent<Lurker>()){
                r.velocity+=((Vector2)t.position-root.position).normalized*.81f;
                r.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            }else foreach(var o in root.GetComponents<Collider2D>())if(o&&o.enabled)Physics2D.IgnoreCollision(o,col,true);
        }
    }
}
