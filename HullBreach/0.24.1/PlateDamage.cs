using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Brute : IPlasmaSurface
    {
        private int glances,launches,ruptures,counters;
        private float lastWound=-1,armorUntil=-1;
        private Volatile lastBall;
        private readonly Volatile[] active=new Volatile[4];
        private void Expire(){
            if(dead)return;
            if(!Fallen)Vox.At(phys,Cue.Expire);Fallen=true;Begin(Mode.Idle);prey=null;
            jawDrop=.9f;guard=.4f;alarm=0;flinch=0;
            Paint();Crumple();
            for(int j=0;j<8;j++)if(bones[j])bones[j].Limp();
            facePlate.sprite.color=jaw.sprite.color=art.color;
            for(int j=0;j<2;j++)spots[j].sprite.color=new Color(.51f,.39f,.29f);
        }
        internal void Sever(int limb){
            if(dead||!Alive(limb))return;
            Broken|=1<<limb;
            float dir=face*(limb<2?1:-1);
            for(int i=2*limb;i<2*limb+2;i++)if(bones[i])bones[i].Cut(i%2==0,dir);
            feet[limb].Open();
            flinch=1;Rest(.89f);
            Paint();
            if((Broken&3)==3||(Broken&12)==12||((Broken&3)!=0&&(Broken&12)!=0))Expire();
        }
        public void Shot(Shot s){Impact(s.point,s.normal,s.damage,-1);}
        public void Stabbed(Stabbing s){Impact(s.point,s.normal,7,-1);}
        internal void Impact(Vector2 pt,Vector2 dir,float damage,int limb){
            if(dead||!ready||damage<=0)return;
            var at=(Vector2)transform.InverseTransformPoint(pt);
            at.x*=Side;
            int j=(at-seeds[0]).sqrMagnitude<.319f*.319f?0:(at-seeds[1]).sqrMagnitude<.342f*.342f?1:-1;
            if(at.x>.32f&&dir.x*face>.28f)armorUntil=Time.time+.082f;
            if(j<0||!Alive(j*2)||dir.x*face>.46f||Time.time<armorUntil){
                glances++;
                flinch=Mathf.Max(flinch,.23f);
                return;
            }
            if(age-lastWound<.071f)return;
            lastWound=age;
            flinch=1;
            if(mode!=Mode.Recover)Rest(.57f);
            int amount=damage>=45?2:1;
            if(j==0)BackWounds+=amount;else HipWounds+=amount;
            if((j==0?BackWounds:HipWounds)>=2)Sever(j*2);
        }
        private void ThrowAt(Rigidbody2D who){
            if(!who||!Mobile||dead||Broken==0)return;
            Vector2 start=transform.TransformPoint(Local(1.48f,.34f));
            float dist=(who.position.x-start.x)*face;
            if(dist<.31f*Size)return;
            float time=Mathf.Clamp(.51f+dist/(11.57f*Size),.68f,1.46f);
            Vector2 delta=who.position-start+Vector2.ClampMagnitude(who.velocity*.225f,.48f*Size);
            Vector2 speed=delta/time-Physics2D.gravity*rb.gravityScale*(.5f*time);
            var item=ModAPI.FindSpawnable("Bowling Ball");
            if(!item||!item.Prefab)return;
            var obj=Instantiate(item.Prefab,start,Quaternion.identity) as GameObject;
            if(!obj)return;
            obj.name="Volatile sac";obj.transform.localScale=Vector3.one*Size;
            obj.AddComponent<Optout>();
            var orb=obj.AddComponent<Volatile>();
            orb.Cast(this,nodes,speed,face);
            int idx=launches%active.Length;
            if(active[idx])Destroy(active[idx].gameObject);
            active[idx]=lastBall=orb;
            launches++;Vox.At(phys,Cue.Spore);
        }
        internal void Rebound(bool returned){
            ruptures++;
            if(returned&&!dead){counters++;Expire();}
        }
    }
    [SkipSerialisation]
    internal sealed class Volatile : Wild, IPlasmaSurface
    {
        private Brute origin;
        private float life,sign;
        private bool armed,returned;
        internal void Cast(Brute who,Sprite skin,Vector2 speed,float dir){
            origin=who;sign=dir;
            SetUp(skin,.116f,.177f,0);
            rb.gravityScale=origin.Chassis.gravityScale;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.angularVelocity=dir*-225;rb.velocity=speed;
            Ignore(true);
        }
        private void Ignore(bool pass){
            if(!origin||!core||!core.enabled)return;
            foreach(var c in origin.GetComponents<Collider2D>())if(c&&c.enabled)Physics2D.IgnoreCollision(c,core,pass);
            foreach(var x in origin.Limbs)if(x&&!x.loose&&x.shape&&x.shape.enabled)Physics2D.IgnoreCollision(x.shape,core,pass);
        }
        private void Start(){Organic();}
        private void FixedUpdate(){
            if(!origin||!phys||phys.isDisintegrated){Destroy(gameObject);return;}
            if(HeldBack())return;
            life+=Time.fixedDeltaTime;
            if(life>=.125f&&!armed){
                armed=true;Ignore(false);
            }
            if(rb.velocity.x*sign<-.91f*Size)returned=true;
            float t=.5f+.5f*Mathf.Sin(life*17.3f);
            art.color=new Color(1,.74f+.26f*t,.71f+.29f*t,1);
            if(life>9||Overheated())Burst(false);
        }
        private void OnCollisionEnter2D(Collision2D c){
            if(dead||!origin||!Mobile)return;
            bool host=origin.Owns(c.rigidbody);
            if(host&&(!armed||!returned))return;
            Burst(host&&returned);
        }
        public void Shot(Shot s){Burst(false);}
        private void Burst(bool back){
            if(dead||!rb)return;
            dead=true;
            Vector2 pos=rb.position;
            if(origin)origin.Rebound(back);
            int n=Physics2D.OverlapCircleNonAlloc(pos,1.18f*Size,eyes.near);
            for(int i=0;i<n;i++){
                var c=eyes.near[i];
                if(!c||c.isTrigger||!c.attachedRigidbody)continue;
                var l=c.attachedRigidbody.GetComponent<LimbBehaviour>();
                if(!Senses.Living(l)||l.ImmuneToDamage||l.Frozen||c!=l.Collider)continue;
                var d=c.ClosestPoint(pos);
                if(!eyes.Path(pos,d,null,l.Person,rb))continue;
                float p=Mathf.Clamp01(1-Vector2.Distance(pos,d)/(1.18f*Size));
                l.Damage(p*69.2f);
                if(l.SkinMaterialHandler)l.SkinMaterialHandler.AddDamagePoint(DamageType.Burn,d,p*3.6f);
            }
            ExplosionCreator.CreatePulseExplosion(pos,1.41f*Size,1.12f*Size,true,false);
            Destroy(gameObject);
        }
    }
}
