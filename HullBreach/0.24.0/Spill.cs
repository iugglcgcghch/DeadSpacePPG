using UnityEngine;
namespace ShadowHitchhiker
{
    [SkipSerialisation]
    internal sealed class Coated : MonoBehaviour
    {
        private float time;
        private PersonBehaviour victim;
        private SpriteRenderer stain;
        internal static void Apply(LimbBehaviour l)
        {
            PersonBehaviour p=l.Person;
            var effect=p.GetComponent<Coated>();
            if(!effect)effect=p.gameObject.AddComponent<Coated>();
            effect.time=2.48f;effect.victim=p;
            var part=Senses.Part(p,"UpperBody");
            if(!part)return;
            if(!effect.stain){
                var sr=part.GetComponent<SpriteRenderer>();
                if(!sr)return;
                effect.stain=Tissue.Layer(part.transform,Caustic.Mucus,sr,16,"Residue");
                effect.stain.enabled=true;
            }
        }
        private void FixedUpdate()
        {
            time-=Time.fixedDeltaTime;
            if(!victim||time<=0||!victim.IsAlive()){Destroy(this);return;}
            float f=Mathf.Min(1,time*2.9f);
            if(stain)stain.transform.localScale=new Vector3(.85f,f*.87f,1);
            foreach(var l in victim.Limbs){
                if(!Senses.Solid(l)||l.Frozen||l.ImmuneToDamage)continue;
                var r=l.PhysicalBehaviour.rigidbody;
                if(r.bodyType!=RigidbodyType2D.Dynamic)continue;
                Vector2 v=r.velocity;
                r.AddForce(-r.mass*f*Vector2.ClampMagnitude(new Vector2(12.5f*v.x,4.5f*v.y),62));
                r.AddTorque(-r.inertia*f*(9f*Mathf.Deg2Rad*r.angularVelocity));
            }
        }
        private void OnDestroy(){if(stain)Destroy(stain.gameObject);}
    }
    [SkipSerialisation]
    internal sealed class Spill : MonoBehaviour
    {
        private readonly Collider2D[] found=new Collider2D[48];
        private readonly PersonBehaviour[] touched=new PersonBehaviour[12];
        private readonly RaycastHit2D[] sight=new RaycastHit2D[10];
        private Vector2 normal;
        private float age,radius,interval,life;
        private Rigidbody2D anchor;
        private bool attached;
        internal static bool Burn(LimbBehaviour l,Vector2 at,float strength)
        {
            if(!Senses.Living(l)||l.ImmuneToDamage)return false;
            l.Damage(strength);l.Person.AddPain(Mathf.Min(.36f,strength*.013f));
            var skin=l.SkinMaterialHandler;
            if(skin){
                skin.AcidProgress=Mathf.Clamp01(skin.AcidProgress+strength*.013f);
                skin.AddDamagePoint(DamageType.Burn,at,Mathf.Min(4.8f,strength*.145f));
            }
            return true;
        }
        internal static void Dot(SpriteRenderer art,Sprite drop,Vector2 at,Vector2 motion,float scale,float life)
        {
            if(!art||!drop)return;
            var chip=new GameObject("Droplet");
            chip.AddComponent<Optout>();
            chip.transform.position=at;
            chip.transform.localScale=Vector3.one*scale;
            var sr=chip.AddComponent<SpriteRenderer>();
            sr.sprite=drop;sr.sortingLayerID=art.sortingLayerID;sr.sortingOrder=art.sortingOrder+19;
            chip.AddComponent<Fleck>().toss=motion;
            Destroy(chip,life);
        }
        internal static bool Impact(int form,SpriteRenderer art,RaycastHit2D contact,LimbBehaviour l,Vector2 dir,float power,Vector2 at)
        {
            bool hit=Burn(l,at,power);
            if(hit){
                if(form==2)Coated.Apply(l);
                else Reaction.Leave(l,at,form==1);
                var r=l.PhysicalBehaviour.rigidbody;
                r.AddForceAtPosition(dir*r.mass*(form==3?.65f:form==2?1.06f:3.14f),at,ForceMode2D.Impulse);
            }
            float bias=.54f*Mathf.Sin(Time.time*41f);
            for(int j=-2;j<=2;j++){
                float s=(j%2==0?.48f:.32f);
                Vector2 v=new Vector2(j*.79f+bias,1.36f+.37f*j+bias)-.81f*dir;
                Dot(art,form==1?art.sprite:Caustic.Spatter,at,v,s,.218f+.018f*j);
            }
            if(form==1&&!l&&contact.normal.y>.66f)Pool(art,contact,.42f,2.75f);
            return hit;
        }
        internal static void Pool(SpriteRenderer art,RaycastHit2D hit,float reach,float seconds)
        {
            if(!art||!hit.collider)return;
            var area=new GameObject("Caustic spill");
            area.AddComponent<Optout>();
            area.transform.position=hit.point+hit.normal*.026f;
            area.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(-hit.normal.x,hit.normal.y)*Mathf.Rad2Deg);
            var sr=area.AddComponent<SpriteRenderer>();sr.sprite=Caustic.Pool;
            sr.sortingLayerID=art.sortingLayerID;sr.sortingOrder=art.sortingOrder+18;
            var a=area.AddComponent<Spill>();
            a.radius=reach;a.normal=hit.normal;a.life=seconds;
            if(hit.rigidbody){
                a.anchor=hit.rigidbody;a.attached=true;
                area.transform.SetParent(hit.rigidbody.transform,true);
            }
            a.Resize(.05f);
        }
        private void Resize(float f)
        {
            var scale=transform.parent?transform.parent.lossyScale:Vector3.one;
            transform.localScale=new Vector3(2f*f*radius/Mathf.Max(.02f,Mathf.Abs(scale.x)),(.39f+.56f*f)/Mathf.Max(.02f,Mathf.Abs(scale.y)),1);
        }
        private void FixedUpdate()
        {
            age+=Time.fixedDeltaTime;
            if(age>=life||(attached&&(!anchor||Vector2.Dot(transform.up,Vector2.up)<.47f))){Destroy(gameObject);return;}
            float f=Mathf.Min(1,Mathf.Min(age*4.5f,(life-age)*1.45f));
            Resize(f);
            if(age<interval)return;
            interval=age+.21f;
            if(attached)normal=transform.up;
            int n=0;
            Vector2 center=transform.position;
            int overlaps=Physics2D.OverlapBoxNonAlloc(center+normal*.044f,new Vector2(2*f*radius,.142f),transform.eulerAngles.z,found);
            for(int i=0;i<overlaps&&n<touched.Length;i++){
                var col=found[i];var rb=col?col.attachedRigidbody:null;
                if(!rb||col.isTrigger)continue;
                var l=rb.GetComponent<LimbBehaviour>();
                if(!Senses.Living(l)||l.ImmuneToDamage)continue;
                bool skip=false;
                for(int j=0;j<n;j++)if(touched[j]==l.Person)skip=true;
                if(skip)continue;
                Vector2 where=col.ClosestPoint(center+normal*.032f);
                Vector2 line=where-center;
                int count=Physics2D.RaycastNonAlloc(center,line.normalized,sight,line.magnitude);
                for(int j=0;j<count;j++){
                    var h=sight[j];if(!h.collider||h.collider.isTrigger||h.rigidbody==rb||h.distance<.002f)continue;
                    if(!h.rigidbody||!h.rigidbody.GetComponent<LimbBehaviour>())skip=true;
                }
                if(!skip&&Burn(l,where,4.6f))touched[n++]=l.Person;
            }
        }
    }
    [SkipSerialisation]
    internal sealed class Fleck : MonoBehaviour
    {
        internal Vector2 toss;
        private void FixedUpdate(){
            toss+=Physics2D.gravity*Time.fixedDeltaTime;
            transform.position+=(Vector3)(toss*Time.fixedDeltaTime);
            transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(toss.x,-toss.y)*Mathf.Rad2Deg);
        }
    }
}
