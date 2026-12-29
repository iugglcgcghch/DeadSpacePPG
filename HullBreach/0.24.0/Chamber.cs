using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Guardian
    {
        private bool Front(Vector2 p){
            return Vector2.Dot(Exit,p-rb.position)>.34f*Size;
        }
        private LimbBehaviour Scan(){
            var start=rb.position+Exit*(.21f*Size);
            int n=Physics2D.OverlapCircleNonAlloc(start,11.2f*Size,eyes.near);
            float best=float.MaxValue;
            LimbBehaviour choice=null;
            for(int j=0;j<n;j++){
                var c=eyes.near[j];
                if(!c||!c.attachedRigidbody)continue;
                var l=c.attachedRigidbody.GetComponent<LimbBehaviour>();
                if(!l||l.name!="UpperBody"||!Senses.Solid(l)||l.IsAndroid)continue;
                bool living=l.Person.IsAlive();
                if(!living&&(!Brood||!Infector.Usable(l,false,true)))continue;
                var p=c.attachedRigidbody.position;
                float d=(p-start).sqrMagnitude/(Size*Size);
                if(living&&Brood&&d>4)d+=150;
                if(d<best&&Front(p)&&eyes.Sight(start,p,null,l.Person,rb)){
                    choice=l;best=d;
                }
            }
            return choice;
        }
        private float Strike(float dt,ref Vector2 point){
            if(!victim)return 0;
            var tip=tips[nearest];
            if(!Senses.Living(victim)||victim.ImmuneToDamage||victim.Frozen||!Alive(nearest)){
                victim=null;lash=0;return 0;
            }
            var end=victim.PhysicalBehaviour.rigidbody.position;
            var begin=(Vector2)transform.TransformPoint(.245f,.304f,0);
            if(!Front(end)||Vector2.Distance(begin,end)>(1.53f+.111f*Active)*Size||
                !eyes.Sight(begin,end,null,victim.Person,rb)){
                victim=null;lash=0;return 0;
            }
            lash+=dt;
            point=transform.InverseTransformPoint(end);
            float pull=Tissue.Ease(.18f,.31f,lash);
            if(lash>.315f&&pull>.98f){
                if((end-tip.End).sqrMagnitude<.149f*.149f*Size*Size&&Senses.Connected(victim,Senses.Part(victim.Person,"UpperBody"))){
                    sweeps++;Vox.At(phys,Cue.Feelers);
                    var r=victim.PhysicalBehaviour.rigidbody;
                    Sunder.Hurt(victim,end,Exit,126,2.1f);
                    victim.Slice();
                    r.AddForce(r.mass*(Exit*2.18f+Vector2.up*1.94f),ForceMode2D.Impulse);
                    victim=null;lash=0;repeat=1.32f;
                }else if(lash>.47f){victim=null;lash=0;repeat=.67f;}
            }
            return pull;
        }
        private int Place(){
            int limit=Brood?4:3;
            for(int i=0;i<limit;i++){
                if(!children[i])return i;
                var p=children[i].GetComponent<Pod>();
                if(p){
                    if(p.Spent&&Time.time-p.Gone>3.56f)return i;
                }else{
                    var s=children[i].GetComponent<SwarmInfector>();
                    if(s&&s.Crushed)return i;
                }
            }
            return -1;
        }
        private void Spit(Vector2 to){
            int j=Place();
            if(j<0)return;
            Vector2 from=transform.TransformPoint(.70f,-.272f,0);
            if(!eyes.Path(rb.position,from,null,target.Person,rb)||!eyes.Sight(from,to,null,target.Person,rb))return;
            int count=Brood?swarmCount:seedCount;
            float side=Mathf.Sign(to.x-from.x);
            float gap=Mathf.Abs(to.x-from.x)/Size;
            float landing=Brood?.925f:.68f+.105f*(count%3-1);
            Vector2 delta=to-from;
            delta.x*=landing;
            delta.y=Brood?Mathf.Min(delta.y,.22f*Size):-Mathf.Min(1.21f*Size,Mathf.Max(.52f*Size,from.y-to.y+.987f*Size));
            float time=Mathf.Clamp(.59f+gap*.06f,.65f,1.09f);
            Vector2 speed=delta/time-Physics2D.gravity*(.5f*rb.gravityScale*time);
            var prefab=ModAPI.FindSpawnable("Bowling Ball");
            if(!prefab||!prefab.Prefab)return;
            if(children[j])Destroy(children[j]);
            var item=Instantiate(prefab.Prefab,from,Quaternion.identity) as GameObject;
            if(!item)return;
            item.name=Brood?"Swarm Infector":"Pod";Vox.At(phys,Cue.Guardian);
            item.transform.localScale=new Vector3(Size*side,Size,1);
            item.AddComponent<Optout>();
            if(Brood){item.AddComponent<SwarmInfector>();swarmCount++;}
            else{item.AddComponent<Pod>();seedCount++;}
            var r=item.GetComponent<Rigidbody2D>();
            r.gravityScale=rb.gravityScale;r.velocity=speed;
            r.angularVelocity=side*-137f;
            foreach(var a in GetComponents<Collider2D>())if(a&&a.enabled)
                foreach(var b in item.GetComponents<Collider2D>())if(b&&b.enabled)Physics2D.IgnoreCollision(a,b,true);
            children[j]=item;
        }
        private void LoosePose(float dt){
            age+=dt;
            for(int i=0;i<5;i++)if(Alive(i))tips[i].Set(age*2.7f,.23f+.123f*Mathf.Sin(i*2.43f+age*8.1f),0,Vector2.zero);
            Paint(.12f+.086f*Mathf.Sin(age*6.4f));
        }
        private void FixedUpdate(){
            if(!ready||dead||!rb||!phys)return;
            if(phys.isDisintegrated||Overheated()){Finish();return;}
            float dt=Time.fixedDeltaTime;
            if(!root.Secure){
                if(fixedOnce){Finish();return;}
                if(AwakeBody&&phys.Temperature>=-27){
                    if(Grasped||Time.time<scan){
                        LoosePose(dt);return;
                    }
                    scan=Time.time+.122f;Settle();
                    if(!root.Secure)LoosePose(dt);else age=0;
                }
                return;
            }
            if(HeldBack()||phys.Temperature< -27){
                victim=target=null;launch=lash=0;return;
            }
            age+=dt;
            wake=Tissue.Ease(.054f,.731f,age);flinch=Mathf.MoveTowards(flinch,0,dt*3f);
            cooldown-=dt;repeat-=dt;
            if(age>=scan){scan=age+.146f;target=Scan();}
            if(!Senses.Solid(target)||(!target.Person.IsAlive()&&!Brood))target=null;
            if(target&&!Front(target.transform.position))target=null;
            sounds.Idle(phys,!victim&&!target&&wake>.8f,Cue.Howl,Cue.Bubble);
            if(!victim&&target&&target.Person.IsAlive()&&repeat<=0&&wake>.87f){
                var h=Senses.Part(target.Person,"Head");
                if(Senses.Connected(h,target)&&!h.Frozen&&!h.ImmuneToDamage&&Front(h.transform.position)){
                    var delta=transform.InverseTransformPoint(h.transform.position);
                    if(Vector2.Distance(delta,new Vector2(.235f,.304f))<1.405f+.103f*Active){
                        float low=99;
                        for(int j=0;j<5;j++)if(Alive(j)){
                            float distance=Vector2.Distance(tips[j].End,h.transform.position);
                            if(distance<low){low=distance;nearest=j;}
                        }
                        victim=h;lash=0;launch=0;
                    }
                }
            }
            Vector2 point=Vector2.zero;
            float reach=Strike(dt,ref point);
            for(int i=0;i<5;i++)if(Alive(i)){
                float phase=Mathf.Repeat(age+i*1.34f,6.71f);
                float fold=age>3.3f?Tissue.Ease(5.54f,6.02f,phase)*(1-Tissue.Ease(6.19f,6.67f,phase)):0;
                bool strike=i==nearest&&reach>0;
                float extension=strike?1:Mathf.Clamp01(wake*(1-.813f*fold)-.082f*flinch);
                tips[i].Set(age,extension,strike?reach:0,point);
            }
            if(target&&!victim&&wake>.97f&&cooldown<=0&&Place()>=0){
                launch+=dt;
                if(launch>.62f){
                    Spit(target.PhysicalBehaviour.rigidbody.position);
                    launch=0;cooldown=Brood?1.75f:2.47f;
                }
            }else launch=0;
            breathe=Mathf.MoveTowards(breathe,launch*1.84f,dt*4.32f);
            Paint(Mathf.Clamp01(breathe));
        }
    }
}
