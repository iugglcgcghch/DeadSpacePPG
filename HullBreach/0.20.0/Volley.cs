using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class Salvo
    {
        internal int Shots,Hits,Blocked;
        internal string LastBarrier;
    }
    [SkipSerialisation]
    internal sealed partial class Volley : MonoBehaviour
    {
        internal static Sprite Quill;
        internal static void Load()
        {
            Quill=ModAPI.LoadSprite("art-quill.png",4.01f,true);
            CutSprites();
        }
        private Vector2 velocity;
        private float radius,life,gravity,power;
        private int form;
        private Rigidbody2D origin;
        private PersonBehaviour friendly;
        private SpriteRenderer sprite;
        private readonly RaycastHit2D[] path=new RaycastHit2D[32];
        private Salvo stats;
        internal static Volley Launch(SpriteRenderer source,Sprite image,Rigidbody2D self,PersonBehaviour own,Salvo log,Vector2 point,Vector2 speed,float scale,float strength,int kind)
        {
            var o=new GameObject("Spine");
            o.AddComponent<Optout>();
            o.transform.position=point;
            o.transform.localScale=new Vector3(scale,scale,1);
            var art=o.AddComponent<SpriteRenderer>();art.sprite=image;
            art.sortingLayerID=source.sortingLayerID;art.sortingOrder=source.sortingOrder+37;
            var shot=o.AddComponent<Volley>();
            shot.stats=log;shot.origin=self;shot.friendly=own;shot.velocity=speed;
            shot.form=kind;shot.power=strength;shot.radius=(kind==0?.029f:.061f)*scale;
            shot.gravity=kind==0?.127f:.61f;
            shot.sprite=art;shot.Turn();shot.life=2.82f;
            if(kind==0){
                art.sprite=shaft[0];
                shot.lead=Quill.bounds.size.y*scale;
                o.transform.position=point+speed.normalized*shot.lead;
            }
            if(log!=null)log.Shots++;
            return shot;
        }
        private void Turn()
        {
            transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(velocity.x,-velocity.y)*Mathf.Rad2Deg);
        }
        private void FixedUpdate()
        {
            float dt=Time.fixedDeltaTime;
            if(pinned){Penetrate(dt);return;}
            life-=dt;
            if(life<=0||!sprite||!origin){Destroy(gameObject);return;}
            Vector2 pos=transform.position;
            if(lead>0)pos-=velocity.normalized*lead;
            velocity+=Physics2D.gravity*(gravity*dt);
            Vector2 dir=velocity.normalized;
            float span=velocity.magnitude*dt+lead;lead=0;
            float closest=span+.001f;
            int n=Physics2D.CircleCastNonAlloc(pos,radius,dir,path,span);
            int id=-1;
            for(int j=0;j<n;j++){
                var h=path[j];var other=h.rigidbody;
                if(!h.collider||h.collider.isTrigger||h.distance>=closest||other==origin)continue;
                var l=other?other.GetComponent<LimbBehaviour>():null;
                if(friendly&&l&&l.Person==friendly)continue;
                closest=h.distance;id=j;
            }
            Turn();
            if(id<0){transform.position=pos+dir*span;return;}
            var contact=path[id];
            var rb=contact.rigidbody;
            LimbBehaviour limb=rb?rb.GetComponent<LimbBehaviour>():null;
            Vector2 at=contact.point;
            if((at-pos).sqrMagnitude>1.24f)at=pos;
            bool hit=false;
            if(form==0)hit=Sunder.Hurt(limb,at,dir,power,1.41f);
            else hit=Spill.Impact(form,sprite,contact,limb,dir,power,at);
            if(!hit&&rb&&rb.bodyType==RigidbodyType2D.Dynamic)rb.AddForceAtPosition(dir*.075f,at,ForceMode2D.Impulse);
            if(stats!=null){if(hit)stats.Hits++;else {stats.Blocked++;stats.LastBarrier=contact.collider.name;}}
            if(form==0)Pin(contact,at,dir,limb);
            else{enabled=false;Destroy(gameObject);}
        }
    }
}
