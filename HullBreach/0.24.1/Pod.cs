using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class Pod : HullCrawler, IPlasmaSurface
    {
        private static Sprite fruit;
        internal static void Register(){
            fruit=ModAPI.LoadSprite("art-seedpod.png",3.91f,true);
            Spawn<Pod>("Pod","Lands on the first solid surface and unfolds a single spike launcher. Aim for the stem or tip. Removing its support interrupts the volley.","art-pod.png");
        }
        private readonly Rooting root=new Rooting();
        private readonly Segment[] stem=new Segment[7];
        private readonly Vector2[] line=new Vector2[8];
        private readonly Salvo salvo=new Salvo();
        private Segment crown,thorn;
        private EdgeCollider2D throat;
        private CircleCollider2D mouth;
        private Collider2D pending;
        private Vector2 pin,outside;
        private float age,charge,fire,slide;
        private int facing=1;
        private LimbBehaviour prey;
        private int impacts,shoots,losses;
        private bool attached;
        public bool Spent;
        internal float Gone{get{return deathTime;}}
        private void Awake(){
            SetUp(fruit,.117f,.166f,-.008f);
            if(!enabled)return;
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            for(int i=0;i<stem.Length;i++)stem[i]=new Segment(transform,Guardian.Stalk,art,i>2?2:-2,1.06f);
            crown=new Segment(transform,Guardian.Needle,art,4,1.09f);
            thorn=new Segment(transform,Volley.Quill,art,3,1.13f);
            throat=gameObject.AddComponent<EdgeCollider2D>();throat.edgeRadius=.049f;throat.enabled=false;
            mouth=Circle(0,.2f,.096f);mouth.enabled=false;
        }
        private void Start(){
            if(!enabled)return;
            Organic();if(Spent)Wilt();
        }
        private void OnCollisionEnter2D(Collision2D hit){Consider(hit);}
        private void OnCollisionStay2D(Collision2D hit){Consider(hit);}
        private void Consider(Collision2D hit){
            if(dead||pending||attached||!Mobile||hit.contactCount==0||!Rooting.Suitable(hit.collider,rb,false))return;
            var ct=hit.GetContact(0);
            if(Vector2.Dot(ct.normal,rb.position-ct.point)<=0)return;
            pending=hit.collider;
            pin=pending.transform.InverseTransformPoint(ct.point);
            outside=pending.transform.InverseTransformDirection(ct.normal);
        }
        private void Bind(){
            var c=pending;pending=null;
            if(!Rooting.Suitable(c,rb,false))return;
            var p=(Vector2)c.transform.TransformPoint(pin);
            Vector2 toward=c.transform.TransformDirection(outside);
            if((p-rb.position).magnitude>.52f*Size)return;
            float angle=Mathf.Atan2(-toward.x,toward.y)*Mathf.Rad2Deg;
            root.Tie(rb,c,p,p+toward*(.169f*Size),angle);
            impacts++;attached=true;Vox.At(phys,Cue.Root);age=charge=0;fire=.79f;scan=0;
        }
        private void Seat(float dt){
            float grow=attached?Tissue.Ease(.074f,.525f,age):.172f+.090f*Mathf.Sin(age*11.7f);
            if(prey){
                Vector2 p=transform.InverseTransformPoint(prey.transform.position);
                if(Mathf.Abs(p.x)>.079f)facing=p.x>0?1:-1;
            }
            slide=Mathf.MoveTowards(slide,facing,dt*5.2f);
            float bend=.071f*Mathf.Sin(5.28f*age);
            Vector2 bottom=new Vector2(-.041f,.072f);
            Vector2 end=new Vector2(slide*.193f+bend,.741f+Mathf.Cos(4.42f*age)*.046f-.159f*charge);
            Vector2 a=bottom+new Vector2(-slide*.287f,.212f);
            Vector2 b=end-new Vector2(slide*.294f,-.198f);
            if(prey){
                var offset=(Vector2)transform.InverseTransformPoint(prey.transform.position)-end;
                b=end-offset.normalized*.32f+Vector2.up*.107f;
            }
            line[0]=bottom;
            for(int i=1;i<8;i++){
                line[i]=Vector2.Lerp(bottom,Tissue.Curve(bottom,a,b,end,i/7f),grow);
                stem[i-1].Set(line[i-1],line[i],(.71f-.039f*i)*grow);
            }
            Vector2 dir=prey?((Vector2)transform.InverseTransformPoint(prey.transform.position)-line[7]).normalized:(end-b).normalized;
            var muzzle=line[7]+dir*.126f*grow;
            crown.Set(line[7]-dir*.072f*grow,muzzle,.668f*grow);
            thorn.Set(muzzle+dir*(charge*.238f*grow),muzzle-dir*.048f*grow,.677f*grow*charge);
            if(grow>.53f){
                throat.points=line;mouth.offset=line[7];
                throat.enabled=mouth.enabled=true;
            }
        }
        private void Shoot(){
            var to=prey.PhysicalBehaviour.rigidbody.position;
            var at=(Vector2)transform.TransformPoint(line[7]);
            var dir=(to-at).normalized;
            at+=dir*.082f*Size;
            if(Vector2.Dot(transform.up,dir)<-.34f||!eyes.Sight(rb.position,to,null,prey.Person,rb)||
                !eyes.Sight(at,to,null,prey.Person,rb))return;
            float travel=Mathf.Max(.06f,(Vector2.Distance(at,to)-.29f*Size)/10.34f);
            Vector2 speed=dir*10.34f-Physics2D.gravity*(.0635f*travel);
            Volley.Launch(art,Volley.Quill,rb,null,salvo,at,speed,.998f*Size,25.37f,0);
            shoots++;Vox.At(phys,Cue.Pod);
        }
        private void Fold(){
            attached=false;root.Clear();prey=null;charge=0;
            foreach(var piece in stem)piece.Hide();
            crown.Hide();thorn.Hide();throat.enabled=mouth.enabled=false;
        }
        private void Wilt(){
            if(dead)return;
            if(!Spent)Vox.At(phys,Cue.Tiny);Spent=true;Crumple();
            Fold();art.color=new Color(.517f,.439f,.451f,1);
        }
        public void Shot(Shot s){Wound(s.point);}
        public void Stabbed(Stabbing s){Wound(s.point);}
        private void Wound(Vector2 point){
            if(dead)return;
            Vector2 local=transform.InverseTransformPoint(point);
            if(!attached||local.y>.094f&&throat.enabled)Wilt();
        }
        private void FixedUpdate(){
            if(dead||!rb||!phys)return;
            if(Overheated()||phys.isDisintegrated){Wilt();return;}
            if(attached&&!root.Secure){losses++;Fold();return;}
            if((HeldBack()&&!(Grasped&&AwakeBody&&!attached))||phys.Temperature< -21f){charge=0;prey=null;return;}
            if(!attached&&Grasped)pending=null;
            if(pending)Bind();
            if(!attached){
                age+=Time.fixedDeltaTime;charge=0;prey=null;
                Seat(Time.fixedDeltaTime);return;
            }
            float dt=Time.fixedDeltaTime;age+=dt;
            if(age>=scan){
                scan=age+.157f;
                prey=eyes.Find(rb.position+(Vector2)transform.up*(.18f*Size),9.87f*Size,null,rb);
            }
            if(!Senses.Living(prey))prey=null;
            sounds.Idle(phys,!prey&&age>.41f,Cue.Thorax,Cue.Flutter);
            fire-=dt;
            bool aligned=prey&&Mathf.Abs(slide-facing)<.29f&&
                Vector2.Dot((Vector2)transform.right*Mathf.Sign(transform.lossyScale.x)*facing,prey.PhysicalBehaviour.rigidbody.position-rb.position)>.19f*Size;
            if(aligned&&fire<=0&&age>.56f)charge+=dt*2.35f;
            else charge=0;
            Seat(dt);
            if(charge>=1){
                Shoot();
                charge=0;fire=1.318f;
            }
        }
        private void OnDestroy(){root.Clear();}
    }
}
