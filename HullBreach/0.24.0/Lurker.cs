using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class Lurker : HullCrawler, IPlasmaSurface
    {
        private static Sprite clasp,upper,palm,stemArt,sac;
        private readonly Grip[] grips={new Grip(),new Grip(),new Grip(),new Grip()};
        private readonly Vector2[] contacts=new Vector2[4];
        private readonly Segment[] whiskers=new Segment[24];
        private bool braced,backing;
        internal static void Register(){
            clasp=ModAPI.LoadSprite("art-clasp.png",3.6f,true);
            upper=ModAPI.LoadSprite("art-elbow.png",3.7f,true);
            palm=ModAPI.LoadSprite("art-palm.png",3.78f,true);
            stemArt=ModAPI.LoadSprite("art-stalk.png",4.08f,true);
            sac=ModAPI.LoadSprite("art-calyx.png",3.97f,true);
            Spawn<Lurker>("Lurker","Climbs walls and ceilings. Every surviving stalk fires a spine. Aim for the exposed amber bulbs before the volley.","art-lurker.png");
        }
        private readonly Segment[] legs=new Segment[12],shafts=new Segment[21],horns=new Segment[3];
        private readonly CircleCollider2D[] glands=new CircleCollider2D[3];
        private readonly Salvo salvo=new Salvo();
        public int Broken,Damage;
        public bool Destroyed,LookingBack;
        private Outline outline;
        private readonly CircleCollider2D[] pads=new CircleCollider2D[4];
        private LimbBehaviour mark;
        private Vector2 lastSeen,locked;
        private float age,coil,fan,threat,cooldown,hitTime,woundTime;
        private int volleys;
        private void Awake()
        {
            SetUp(clasp,.135f,.096f,0);
            if(!enabled)return;
            outline=new Outline(art,
                new int[]{9,30,11,17,20,6,27,8,35,24,32,38,21,47,13,42},
                new int[]{24,15,36,8,49,7,59,16,62,39,50,47,36,43,29,34},
                new int[]{52,18,70,14,80,18,87,28,89,42,84,51,66,45,54,33});
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            for(int i=0;i<24;i++)
                whiskers[i]=new Segment(transform,stemArt,art,i<6||i>=12?-1:1,.79f);
            for(int i=0;i<4;i++){
                pads[i]=Circle(0,-.16f,.025f);
                pads[i].sharedMaterial=core.sharedMaterial;
                float shade=i%2==0?1:.74f;
                int order=i%2==0?2:-3;
                legs[3*i]=new Segment(transform,upper,art,order,shade);
                legs[3*i+1]=new Segment(transform,upper,art,order,shade);
                legs[3*i+2]=new Segment(transform,palm,art,order,shade);
            }
            for(int k=0;k<3;k++){
                for(int j=0;j<7;j++)shafts[k*7+j]=new Segment(transform,j==6?sac:stemArt,art,k-3,.84f+.078f*k);
                horns[k]=new Segment(transform,Volley.Quill,art,3,1);
                glands[k]=Circle(0,.05f,.081f);glands[k].enabled=false;
            }
            rb.centerOfMass=Vector2.zero;
            Pose();
            phys.BakeColliderGridPoints();
        }
        private void Start()
        {
            face=Mathf.Sign(transform.lossyScale.x)*(LookingBack?-1:1);
            art.flipX=LookingBack;Pose();
            for(int i=0;i<3;i++)if((Broken&(1<<i))!=0)Cut(i,false);
            if(Broken==7||Destroyed)Kill();
        }
        private void Kill()
        {
            if(dead)return;
            if(!Destroyed)Vox.At(phys,Cue.Tiny);Destroyed=true;
            float rotation=rb.angularVelocity;
            Crumple();
            rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            rb.angularVelocity=rotation;
            rb.angularDrag=3.35f;
            mark=null;
            foreach(var c in glands)c.enabled=false;
        }
        private void Cut(int k,bool cast)
        {
            Broken|=1<<k;glands[k].enabled=false;
            if(cast)FallAway.Cast(shafts[7*k+6].sprite,rb,.014f,14,false);
            for(int j=0;j<7;j++)shafts[7*k+j].Hide();
            horns[k].Hide();
            if(Broken==7)Kill();
        }
        private void Break(Vector2 world)
        {
            if(dead||Time.time<woundTime)return;
            woundTime=Time.time+.034f;
            Vector2 at=transform.InverseTransformPoint(world);
            int best=-1;float d=.121f;
            for(int k=0;k<3;k++){
                if(!glands[k].enabled)continue;
                float gap=(at-glands[k].offset).magnitude;
                if(gap<d){best=k;d=gap;}
            }
            if(best>=0)Cut(best,true);
            else if(++Damage>=5)Kill();
        }
        public void Shot(Shot s){Break(s.point);}
        public void Stabbed(Stabbing s){Break(s.point);}
        private float bornAt;
        internal void Spill(PersonBehaviour carrier,Vector2 velocity){
            Pass(carrier);bornAt=Time.time+.48f;rb.velocity=velocity;
        }
        private void FixedUpdate()
        {
            if(!phys||phys.isDisintegrated||!rb)return;
            if(bornAt>0){if(Time.time<bornAt)return;bornAt=0;SolidAgain();}
            if(rb.collisionDetectionMode!=CollisionDetectionMode2D.Continuous)
                rb.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
            if(Overheated()&&!dead)Kill();
            if(dead){
                if(Time.time-deathTime<.68f||fan>0){
                    fan=Mathf.MoveTowards(fan,0,2*Time.fixedDeltaTime);Pose();
                }
                return;
            }
            if(!Mobile&&!(Grasped&&AwakeBody))return;
            float dt=Time.fixedDeltaTime;
            age+=dt;cooldown-=dt;threat-=dt;
            if(Time.time>=scan){
                mark=eyes.Find(rb.position,9.39f,null,rb);
                scan=Time.time+.14f;
                if(mark){threat=2.51f;lastSeen=mark.transform.position;}
            }
            if(!Senses.Living(mark))mark=null;
            bool inHand=Grasped;
            bool attached=!inHand&&AttachSurface(true,threat>0&&fan<.32f,.418f);
            sounds.Idle(phys,attached&&!mark&&!roam.Walking&&fan<.12f,Cue.Flutter,Cue.Chirr);
            if(!attached){
                braced=false;foreach(var grip in grips)grip.Open();coil=0;roam.Stop();
                float flick=inHand?.37f+.094f*Mathf.Sin(age*8.1f):.19f;
                fan=Mathf.MoveTowards(fan,flick,2.87f*dt);
                if(!inHand)Balance(0,386);
                Pose();return;
            }
            bool behind=mark&&Vector2.Dot((Vector2)mark.transform.position-rb.position,forward)*face<-.16f*Size;
            if(behind){
                coil=0;
                if(fan<.14f){
                    AimSurface(mark.transform.position);
                    foreach(var grip in grips)grip.Open();
                }
            }else if(fan<.14f&&threat>0)AimSurface(mark?(Vector2)mark.transform.position:lastSeen);
            float dist=Vector2.Distance(rb.position,lastSeen)/Size;
            backing=mark&&(dist<1.89f||backing&&dist<2.49f);
            bool retreat=backing;
            bool line=mark&&eyes.Sight(rb.position,mark.transform.position,null,mark.Person,rb);
            bool firing=line&&!behind&&!backing&&dist>=1.82f&&dist<=8.8f&&cooldown<=0;
            float speed=0;
            if(threat>0&&fan<.35f){
                if(retreat)speed=-face*1.85f;
                else if(!line||dist>8.8f)speed=face*1.24f;
                else if(cooldown>.37f&&dist<3.43f)speed=-face*.86f;
            }
            float creep=Stroll(!mark&&threat<=0&&fan<.065f,.445f,.41f);
            if(creep*face<0){
                foreach(var grip in grips)grip.Open();
                AimSurface(rb.position+forward*(creep*Size));
            }
            if(creep!=0)speed=creep;
            BeginWalk(speed,.46f);
            for(int i=0;i<4;i++){
                float along=face*((i<2?-.187f:.197f)+(i%2==0?-.051f:.057f));
                contacts[i]=StepOn(grips[i],along,i==0||i==3?0:.5f,speed,.134f,.081f,.24f);
            }
            braced=true;
            float strideBob=speed==0?Mathf.Sin(age*3.31f)*.006f:Mathf.Cos(stride*4*Mathf.PI)*.016f;
            PullFrom(speed,.236f+strideBob,face*(speed==0?2.05f*Mathf.Sin(4.2f*age):4.3f*Mathf.Sin(6.28318f*stride)),grips);
            if(firing){
                coil+=dt;if(coil>=.16f&&coil-dt<.16f)Vox.At(phys,Cue.Lurker);
                if(coil<.86f)locked=mark.transform.position;
            }else coil=0;
            fan=Mathf.MoveTowards(fan,firing?1:0,dt*(firing?1.96f:2.43f));
            Pose();
            if(firing&&coil>1.13f){Release();coil=0;cooldown=1.39f;}
        }
        private void Release()
        {
            volleys++;hitTime=Time.time;Vox.At(phys,Cue.Volley);
            for(int i=0;i<3;i++){
                if((Broken&(1<<i))!=0||!glands[i].enabled)continue;
                Vector2 at=transform.TransformPoint(glands[i].offset);
                if(!eyes.Path(rb.position,at,null,null,rb))continue;
                Vector2 aim=locked+Vector2.up*(i-1)*.258f;
                float travel=Mathf.Max(.09f,(Vector2.Distance(at,aim)-Volley.Quill.bounds.size.y*.93f*Size)/9.13f);
                var speed=(aim-at).normalized*9.13f-Physics2D.gravity*(.0635f*travel);
                Volley.Launch(art,Volley.Quill,rb,null,salvo,at,speed,.93f*Size,15.68f,0);
                rb.AddForce(-speed.normalized*.035f,ForceMode2D.Impulse);
            }
        }
        private void Pose()
        {
            float side=Side;
            LookingBack=side<0;
            outline.Face(LookingBack);
            float fold=dead?Tissue.Ease(0,.283f,Time.time-deathTime):0;

            for(int i=0;i<4;i++){
                int slot=i*3;
                float axis=i<2?-1:1;
                var shoulder=new Vector2(side*((i<2?-.209f:.078f)+(i%2==0?-.01f:.037f)),i<2?.027f:-.02f);
                var tip=braced?contacts[i]:new Vector2(side*(axis*.165f+.042f*(i%2==0?-1:1)),-.248f);
                if(!braced&&!dead){
                    float p=age*10.6f+2.8f*i;
                    tip+=new Vector2(side*.076f*Mathf.Sin(p),.058f+.063f*Mathf.Cos(p));
                }
                if(dead){
                    tip=Vector2.Lerp(tip,shoulder+new Vector2(side*(axis*.069f+(i%2==0?-.024f:.039f)),(i<2?-.17f:-.121f)),fold);
                }
                Vector2 palmTo=new Vector2(side*(i<2?.059f:.079f),-.056f);
                Vector2 hand=tip-palmTo;
                var bone=hand-shoulder;
                Vector2 bend=new Vector2(-bone.y,bone.x).normalized*(-axis*side);
                float length=i<2?.171f:.139f;
                Vector2 joint=(hand+shoulder)*.5f+bend*Mathf.Sqrt(Mathf.Max(.00075f,length*length-.25f*bone.sqrMagnitude));
                if(joint.y<tip.y+.061f)joint.y=tip.y+.061f;
                pads[i].offset=tip-palmTo*.49f+Vector2.up*(.032f*(1-fold));
                legs[slot].Set(shoulder+(.007f*(shoulder-joint).normalized),joint+(joint-shoulder).normalized*.014f,i<2?.978f:.756f);
                legs[slot+1].Set(joint+(joint-hand).normalized*.019f,hand+(hand-joint).normalized*.011f,i<2?.661f:.588f);
                legs[slot+2].Set(hand,tip,i<2?.598f:.663f);
            }
            for(int i=0;i<3;i++){
                Vector2 lip=new Vector2(side*(.237f+.016f*i),-.133f);
                Vector2 p=lip;
                for(int j=0;j<4;j++){
                    float t=(j+1)*.25f;
                    float flex=dead?0:.019f*Mathf.Sin(age*5.41f+2.82f*t+i*2.21f);
                    float length=Mathf.Lerp(.126f-i*.014f,.017f,fold);
                    var q=lip+new Vector2(side*(flex*t+t*t*(.053f*(i-1)-.038f)), -t*length+.023f*t*t*t);
                    whiskers[i*4+j].Set(p,q,.391f-j*.078f);p=q;
                }
            }
            for(int w=0;w<3;w++){
                var start=new Vector2(side*(w*.055f-.096f),-.046f);
                var tip=(braced?contacts[w]:new Vector2(0,-.219f));
                var end=Vector2.Lerp(start,new Vector2(side*(w*.067f-.086f),tip.y+.016f),1-fold);
                Vector2 from=start;
                for(int j=0;j<4;j++){
                    float t=(j+1)*.25f;
                    var to=Vector2.Lerp(start,end,t)+new Vector2((.024f*Mathf.Sin(3.8f*age+w*2+t*4)-.068f*side*t*t)*t*(1-fold),0);
                    whiskers[12+4*w+j].Set(from,to,(.68f-.129f*j)*(1-fold));from=to;
                }
            }
            var gaze=(Vector2)transform.InverseTransformPoint(locked);
            float recoil=hitTime>0?.147f*(1-Tissue.Ease(0,.31f,Time.time-hitTime)):0;
            for(int i=0;i<3;i++){
                if((Broken&(1<<i))!=0)continue;
                float spread=i-1;
                float amount=Tissue.Ease(i*.079f,.864f+i*.063f,fan);
                float move=Mathf.Sin(age*6.03f+i*1.6f);
                var root=new Vector2((spread*.103f-.075f)*side,.141f);
                var b=root+new Vector2((spread*.04f+.13f*move)*side,.34f);
                var c=root+new Vector2((spread*.545f-.21f-.07f*move)*side,.79f+.064f*move);
                var end=root+new Vector2((spread*.449f+.03f*move)*side,.838f+.183f*spread+.046f*move-recoil);
                var stem=Vector2.Lerp(root,end,amount);
                var dir=(gaze-stem).normalized;
                var p=root;
                for(int j=0;j<7;j++){
                    var q=j==6?stem:Vector2.Lerp(root,Tissue.Curve(root,b,c,end,(j+1)/6f),amount);
                    if(j==6)q=p+dir*.185f*amount;
                    else if(j<5)q.x+=side*amount*(.082f+.017f*move)*Mathf.Sin((j+1)*1.0472f)*(i==2?1:-1);
                    shafts[i*7+j].Set(p,q,Mathf.Min(1,amount*2.7f)*(j==6?.889f:.98f-j*.058f));
                    p=q;
                }
                var point=stem+dir*(.079f*amount);
                float loaded=hitTime>0?Tissue.Ease(.295f,.88f,Time.time-hitTime):1;
                horns[i].Set(point,point+dir*(.281f*amount*loaded),.78f*amount*loaded);
                glands[i].offset=point;
                bool solid=amount>.52f&&!dead;
                if(glands[i].enabled!=solid)glands[i].enabled=solid;
            }
        }
    }
}
