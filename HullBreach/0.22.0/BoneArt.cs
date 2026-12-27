using UnityEngine;
namespace ShadowHitchhiker
{
    internal enum Build { Common, Ripper, Gland, Runner, Brood, Gorge }

    internal sealed partial class Puppet
    {
        internal Build form;
        internal BoneArt growth;
        internal float ArmSpan {get{return form==Build.Ripper?1.495f:form==Build.Gland?1.415f:form==Build.Runner?1.09f:1;}}
        internal float ForeSpan {get{return form==Build.Ripper?1.235f:form==Build.Gland?1.158f:form==Build.Runner?1.12f:1;}}
        internal float EdgeLength {get{return form==Build.Ripper?.904f:form==Build.Gland?.833f:form==Build.Runner?.861f:.788f;}}
        internal bool Ripping {get{return form==Build.Ripper||form==Build.Gland;}}
        internal bool LowPose {get{return crawling;}}
        internal void Type(Build kind){form=kind;}
        private void Contract(int i,float desired,float stiffness,float damping,float cap)
        {
            if(!Valid(i)||parts[i].Frozen)return;
            var b=rb[i];
            float a=Mathf.DeltaAngle(b.rotation,desired)*stiffness-b.angularVelocity*damping;
            b.AddTorque(b.inertia*Mathf.Clamp(a,-cap,cap)*Mathf.Deg2Rad);
        }
        private void Convulse(int i,float delay)
        {
            if(!Link(i,Rib))return;
            float t=hatch-delay;
            if(t<=.24f)return;
            float close=Ramp(.24f,.65f,t);
            float crack=Ramp(.69f,.845f,t);
            float open=Ramp(.96f,1.57f,t);
            float top=rb[Rib].rotation;
            float dir=i==FrontArm?1:.86f;
            float arm=top+facing*(i==FrontArm?48f:30f);
            arm+=facing*(dir*34f*close+dir*49f*crack+dir*28f*open);
            Contract(i,arm,447f,24,23900f);
            if(!Link(i+1,i))return;
            float curl=112f*close-185f*crack-23f*open;
            Contract(i+1,arm+facing*curl,crack>0&&crack<1?1107:682,27,46700);
        }
        private void Formation()
        {
            float t=hatch;
            if(!Armoured||form!=Build.Ripper)return;
            float spasm=Ramp(.09f,.35f,t)*(1-Ramp(.69f,1.12f,t));
            float draw=Ramp(.51f,.82f,t)*(1-Ramp(1.28f,1.89f,t));
            if(t<1.9f){
                Contract(Rib,rb[Spine].rotation+facing*(16*spasm-12*draw),473f,18f,19400f);
                Contract(Pelvis,rb[Spine].rotation-facing*(13*spasm-21*draw),348f,17f,12700f);
            }
            if(Link(Skull,Rib)){
                float open=Ramp(.24f,.51f,t)-Ramp(.82f,1.03f,t);
                float twist=Ramp(.97f,1.18f,t)-Ramp(1.49f,1.91f,t);
                Contract(Skull,rb[Rib].rotation+facing*(41*open-29*twist),572f,20,26800);
            }
            Convulse(FrontArm,0);
            Convulse(BackArm,.219f);
        }
        private void Carriage(float sign,float blend,float sway,ref float low,ref float mid,ref float high,ref float neck)
        {
            float w=blend*(1-.67f*thrust)*(1-.35f*crouch);
            if(form==Build.Ripper){
                float limpBeat=limp?6.1f:3.4f;
                low-=sign*2*w;
                mid-=sign*(13+stride*limpBeat*sway)*w;
                high-=sign*(20+4*stride*sway+2.7f*Mathf.Sin(3.4f*clock))*w;
                neck-=sign*(24+3*Mathf.Sin(clock*2.99f)+2*sway*stride)*w;
            }else if(form==Build.Gland){
                mid-=sign*(14-8*Windup)*w;
                high-=sign*(22-10*Windup+2*Mathf.Cos(4*clock))*w;
                neck-=sign*(28-11*Windup+5*Mathf.Sin(5*clock))*w;
            }else if(form==Build.Runner){
                float tic=Mathf.Pow(Mathf.Max(0,Mathf.Sin(clock*4.8f)),11f)*Mathf.Sin(51*clock);
                high-=sign*(6+tic*9)*w;neck+=sign*(tic*13-15)*w;
            }else if(form==Build.Gorge||form==Build.Brood){
                low+=sign*4*w;
                mid-=sign*(4+3*sway*stride)*w;
                neck-=sign*(12+Mathf.Sin(clock*5)*4)*w;
            }
        }
    }

    internal sealed class BoneArt
    {
        internal static Sprite Spur,Flesh,Ribs,Jaw;
        private static Sprite split,rapier,arch,scutes,heel,web;
        internal static void Load()
        {
            Spur=Get("spur",3.76f);Flesh=Get("muscle",3.22f);
            Ribs=Get("fissure",3.25f);Jaw=Get("jaw",3.26f);
            split=Get("cradle",3.43f);
            rapier=Get("needle",3.76f);
            arch=Get("arch",3.62f);scutes=Get("scutes",3.48f);heel=Get("heel",3.77f);
            web=Get("horsetail",3.34f);
        }
        private static Sprite Get(string id,float ppu){return ModAPI.LoadSprite("art-"+id+".png",ppu,true);}
        private readonly Segment[] bone=new Segment[2],sleeve=new Segment[2],bicep=new Segment[2],tine=new Segment[6];
        private readonly LimbBehaviour[] wrists=new LimbBehaviour[2],arms=new LimbBehaviour[2];
        private readonly Segment pelvisFlesh,tail,caseSide,hipWeb,upperTie,rip,face,belly,collar,spike,scapula,stalk;
        private readonly Segment[] joint=new Segment[2],root=new Segment[2],footSpur=new Segment[2],shin=new Segment[2],thigh=new Segment[2],tendon=new Segment[2];
        private readonly LimbBehaviour jaw,chest,spine;
        private readonly PersonBehaviour owner;
        private readonly Puppet rig;
        private readonly Build type;
        private float frozen;
        private bool stopped;
        private readonly PolygonCollider2D[] edges=new PolygonCollider2D[2];
        private PolygonCollider2D dorsal;
        internal float Profile=1;
        private readonly Vector3[] rest=new Vector3[6];
        private readonly float[] previous=new float[6];
        private readonly HingeJoint2D[] elbows=new HingeJoint2D[2];
        private readonly bool[] changed=new bool[2];
        private readonly float[] shoulderStart=new float[2], shoulderRaised=new float[2];
        private bool classic { get{return type==Build.Ripper||type==Build.Gland;} }
        private bool gland {get{return type==Build.Gland;}}
        internal static Segment On(LimbBehaviour l,Sprite image,int layer,float tint)
        {
            if(!l||!image)return null;
            var sr=l.GetComponent<SpriteRenderer>();
            return sr?new Segment(l.transform,image,sr,layer,tint):null;
        }
        internal BoneArt(PersonBehaviour person,Puppet puppet,Build variant)
        {
            owner=person;rig=puppet;type=variant;rig.Type(type);rig.growth=this;
            jaw=Senses.Part(person,"Head");chest=Senses.Part(person,"UpperBody");spine=Senses.Part(person,"MiddleBody");
            collar=On(chest,Flesh,1,.844f);spike=On(chest,Spur,3,.92f);
            if(classic&&jaw){
                var original=jaw.GetComponent<SpriteRenderer>();
                if(original){
                    int highest=original.sortingOrder;
                    foreach(var limb in person.Limbs){
                        if(!limb||limb==jaw)continue;
                        var baseLayer=limb.GetComponent<SpriteRenderer>();
                        if(baseLayer&&baseLayer.sortingLayerID==original.sortingLayerID)
                            highest=Mathf.Max(highest,baseLayer.sortingOrder+10);
                    }
                    original.sortingOrder=highest;
                }
            }
            face=On(jaw,Jaw,1,1);
            rip=gland?null:On(chest,classic?split:Ribs,classic?5:1,1);
            belly=On(spine,Flesh,2,1);
            if(classic){
                var baseOfSpine=Senses.Part(person,"LowerBody");
                pelvisFlesh=On(baseOfSpine,Flesh,2,.946f);
                caseSide=On(baseOfSpine,scutes,1,.765f);
                hipWeb=On(baseOfSpine,web,3,.870f);
                tail=On(baseOfSpine,web,2,1.01f);
                upperTie=On(chest,Flesh,6,.88f);
                scapula=On(chest,arch,-1,1);stalk=On(spine,scutes,-2,.87f);
            }
            for(int i=0;i<2;i++){
                string side=i==0?"Front":"";
                var arm=arms[i]=Senses.Part(person,"UpperArm"+side);
                var wrist=wrists[i]=Senses.Part(person,"LowerArm"+side);
                float shade=i==0?1.025f:.714f;
                sleeve[i]=On(wrist,Flesh,2,shade);
                bicep[i]=On(arm,Flesh,1,shade);
                joint[i]=On(wrist,Tissue.Knee,4,shade);
                root[i]=On(arm,Tissue.Shank,2,shade);
                bone[i]=On(wrist,gland?rapier:Spur,3,shade);
                tine[i*3]=On(chest,Tissue.Muscle,3+i,shade);
                tine[i*3+1]=On(chest,Tissue.Shank,3+i,shade);
                tine[i*3+2]=On(chest,Tissue.Thorn,3+i,shade);
                if(classic){
                    footSpur[i]=On(Senses.Part(person,"Foot"+side),heel,2,shade);
                    shin[i]=On(Senses.Part(person,"LowerLeg"+side),Flesh,2,shade*.88f);
                    thigh[i]=On(Senses.Part(person,"UpperLeg"+side),Flesh,2,shade*.91f);
                    tendon[i]=On(Senses.Part(person,"UpperLeg"+side),web,3,shade);
                }
                if(arm){
                    rest[i]=arm.transform.localScale;
                    if(arm.Joint&&arm.Joint.connectedBody)shoulderStart[i]=arm.Joint.connectedAnchor.y;
                }
                if(wrist){rest[i+2]=wrist.transform.localScale;elbows[i]=wrist.Joint;}
            }
            if(chest)rest[4]=chest.transform.localScale;
            if(spine)rest[5]=spine.transform.localScale;
        }
        private bool fixedSeat;
        internal void Remember(Slasher source)
        {
            fixedSeat=source.Changing||source.ConversionTime>0;
            var saved=source.OriginalShape;
            if(saved!=null&&saved.Length==rest.Length){
                for(int i=0;i<rest.Length;i++)
                    if(Mathf.Abs(saved[i].x)>.0001f&&Mathf.Abs(saved[i].y)>.0001f)rest[i]=saved[i];
                shoulderStart[0]=source.OriginalSockets.x;
                shoulderStart[1]=source.OriginalSockets.y;
            }else{
                source.OriginalShape=rest;
                source.OriginalSockets=new Vector2(shoulderStart[0],shoulderStart[1]);
            }
        }
        private void Solid(PolygonCollider2D shape)
        {
            foreach(var item in owner.GetComponentsInChildren<Collider2D>()){
                if(item&&shape!=item&&item.enabled&&item.attachedRigidbody!=shape.attachedRigidbody)
                    Physics2D.IgnoreCollision(item,shape,true);
            }
        }
        private void Harden(int side)
        {
            if(edges[side]||bone[side]==null||!bone[side].tr||!wrists[side]||!owner)return;
            var go=bone[side].tr.gameObject;
            go.layer=wrists[side].gameObject.layer;
            var col=go.AddComponent<PolygonCollider2D>();
            col.points=gland?new Vector2[]{
                new Vector2(-.068f,.28f),new Vector2(.052f,.29f),new Vector2(.069f,.131f),
                new Vector2(.035f,-.059f),new Vector2(-.038f,-.254f),new Vector2(-.078f,-.315f),
                new Vector2(-.019f,.084f)
            }:new Vector2[]{
                new Vector2(-.061f,.29f),new Vector2(.042f,.304f),new Vector2(.076f,.135f),
                new Vector2(.047f,-.036f),new Vector2(-.042f,-.235f),new Vector2(-.1f,-.328f),
                new Vector2(-.012f,.046f),new Vector2(-.059f,.118f)
            };
            edges[side]=col;
            Solid(col);
        }
        private static float E(float a,float b,float t){return Tissue.Ease(a,b,t);}
        private static void Stretch(Segment art,float x,float y,float endX,float endY,float width,float u)
        {
            if(art==null||!art.tr)return;
            var start=new Vector2(x,y);
            var finish=Vector2.Lerp(start,new Vector2(endX,endY),u);
            art.Set(start,finish,width*Mathf.Min(1,u*3.2f));
        }
        private static bool Alive(LimbBehaviour l){return l&&l.PhysicalBehaviour&&!l.PhysicalBehaviour.isDisintegrated&&!l.IsDismembered;}
        private void Enlarge(int n,LimbBehaviour limb,float progress,float width,float height)
        {
            if(stopped||!Alive(limb)||progress<=previous[n])return;
            previous[n]=progress;
            var start=rest[n];
            float sign=Mathf.Sign(limb.transform.localScale.x);
            float x=Mathf.Abs(start.x),y=Mathf.Abs(start.y);
            if(Mathf.Abs(x-width)<.002f&&Mathf.Abs(y-height)<.002f)return;
            limb.transform.localScale=new Vector3(sign*x*Mathf.Lerp(1,width,progress),
                y*Mathf.Lerp(1,height,progress),start.z);
        }

        internal Collider2D EdgeAt(int side){return edges[side];}
        internal Vector2 Tip(int i)
        {
            var a=bone[i];
            if(a!=null&&a.tr&&a.sprite&&a.sprite.enabled){
                return a.tr.TransformPoint(gland?new Vector2(-.078f,-.315f):new Vector2(-.100f,-.328f));
            }
            return wrists[i]? (Vector2)wrists[i].transform.position : Vector2.zero;
        }
        private void Alter(int i,float t)
        {
            var elbow=elbows[i];
            if(!elbow||!elbow.enabled||!Alive(wrists[i])||!Alive(arms[i])||!elbow.connectedBody)return;
            if(changed[i]&&elbow.useLimits==rig.LowPose)elbow.useLimits=!rig.LowPose;
            if(t>.61f&&!changed[i]){
                var bounds=elbow.limits;
                bounds.min=-148;bounds.max=148;elbow.limits=bounds;elbow.useLimits=true;
                changed[i]=true;
            }
            if(classic){
                var upper=arms[i].Joint;
                var up=E(.42f,1.37f,t);
                if(upper&&upper.enabled&&upper.connectedBody&&chest&&upper.connectedBody==chest.PhysicalBehaviour.rigidbody&&up>shoulderRaised[i]){
                    var socket=upper.connectedAnchor;
                    if(fixedSeat&&upper.autoConfigureConnectedAnchor)upper.autoConfigureConnectedAnchor=false;
                    socket.y=shoulderStart[i]+up*(i==0?.091f:.073f);
                    upper.connectedAnchor=socket;
                    shoulderRaised[i]=up;
                }
            }
            Enlarge(i,arms[i],E(.44f,1.08f,t),gland?1.046f:1.119f,rig.ArmSpan);
            Enlarge(i+2,wrists[i],E(.716f,1.51f,t),gland?1.098f:1.169f,rig.ForeSpan);
        }
        private void Torso(float age,float breath,float twitch)
        {
            float load=E(.31f,1.4f,age);
            float waist=E(.653f,1.536f,age);
            Stretch(pelvisFlesh,.014f,.174f,-.037f,-.066f,1.12f+.05f*breath,waist);
            Stretch(caseSide,-.069f,.125f,-.081f,-.084f,.77f,waist);
            Stretch(hipWeb,.019f,.072f,.101f,-.115f+.016f*breath,.638f,waist);
            Stretch(tail,-.054f,.082f,-.117f,-.167f+.027f*breath,.456f,waist);
            Stretch(upperTie,-.065f,.079f,.037f,-.082f,1.224f,E(.237f,.87f,age));
            Enlarge(4,chest,E(.186f,.903f,age),gland?1.215f:1.169f,gland?1.051f:1.088f);
            Enlarge(5,spine,E(.334f,1.034f,age),gland?.944f:.962f,1.052f);
            if(scapula!=null&&scapula.tr&&Alive(chest)){
                float mass=gland?1.10f:1.02f;
                scapula.Spot(new Vector2(-.102f*load,.067f*load),mass*load);
                if(!dorsal&&load>.24f){
                    var go=scapula.tr.gameObject;
                    go.layer=chest.gameObject.layer;
                    dorsal=go.AddComponent<PolygonCollider2D>();
                    dorsal.points=new Vector2[]{
                        new Vector2(.11f,-.085f),new Vector2(.095f,.105f),
                        new Vector2(-.028f,.16f),new Vector2(-.146f,.122f),
                        new Vector2(-.19f,.056f),new Vector2(-.139f,-.052f),
                        new Vector2(-.009f,-.14f)
                    };
                    Solid(dorsal);
                }
            }
            if(stalk!=null&&stalk.tr&&Alive(spine))stalk.Spot(new Vector2(-.102f*load,.067f*load),.91f*load);
        }
        internal void Stop(){stopped=true;Show(frozen,0);}
        internal void Show(float age,float twitch)
        {
            frozen=age;
            float breath=stopped?0:Mathf.Sin(4.93f*age);
            if(classic)Torso(age,breath,twitch);
            if(Alive(jaw)&&face!=null&&face.sprite){
                face.sprite.flipX=Profile<0;
                face.Spot(new Vector2(.019f*Profile,-.014f-.009f*twitch),1.015f*E(.13f,.79f,age));
            }
            if(chest){
                Stretch(collar,.05f,.02f,-.122f,.125f,classic?1.39f:.99f,E(.17f,.8f,age));
                Stretch(spike,-.064f,.067f,-.244f,.229f,classic?.29f:.42f,E(.61f,1.42f,age));
                Stretch(rip,.015f,.128f,.044f,-.162f,.997f+.042f*breath+.074f*twitch,E(.01f,.529f,age));
            }
            if(spine)Stretch(belly,.048f,.132f,-.018f,-.128f,classic?1.06f:.65f,E(.33f,.92f,age));
            for(int i=0;i<2;i++){
                float t=age-.219f*i;
                var arm=arms[i];var hand=wrists[i];
                if(classic){
                    Stretch(thigh[i],-.027f,.233f,-.072f,i==0?.03f:-.056f,.744f,E(.76f,1.67f,t));
                    Stretch(tendon[i],-.048f,.099f,-.07f,-.145f,i==0?.488f:.28f,E(1.21f,1.91f,t));
                    Stretch(shin[i],-.024f,.18f,-.046f,-.064f,.549f,E(.73f,1.48f,t));
                    Stretch(footSpur[i],.045f,.039f,.157f,-.034f,.727f,E(.95f,1.71f,t));
                }
                if(Alive(arm)){
                    if((classic||type==Build.Runner)&&!stopped)Alter(i,t);
                    Stretch(bicep[i],-.007f,.177f,.011f,-.221f,classic?1.32f:1.055f,E(.41f,.91f,t));
                    Stretch(root[i],-.037f,.084f,-.058f,-.147f,.894f,E(.69f,1.05f,t));
                    if(Alive(hand)){
                        if(joint[i]!=null&&joint[i].tr)joint[i].Spot(new Vector2(0,.196f),1.41f*E(.64f,.96f,t));
                        Stretch(sleeve[i],.012f,.253f,-.006f,-.226f,classic?1.184f:1.044f,E(.76f,1.38f,t));
                        float grown=E(1.07f,2.048f,t);
                        float bend=classic?Mathf.Lerp(.163f,.021f,E(1.42f,2.041f,t)):0;
                        Stretch(bone[i],0,-.123f,bend,-rig.EdgeLength,gland?.93f:.98f,grown);
                        if(grown>.18f&&!edges[i])Harden(i);
                    }
                }
                if(!chest||tine[i*3]==null||!tine[i*3].tr)continue;
                int k=i*3;
                float e=E(.57f,1.47f,t),f=E(.91f,1.8f,t);
                float pulse=stopped?0:Mathf.Sin(5.83f*age+i*3.14f);
                var start=new Vector2(.042f,.006f);
                var elbow=start+e*new Vector2(.106f+(i==0?.026f:0),-.137f+.037f*pulse);
                var tip=elbow+f*new Vector2(.123f+.044f*twitch,.026f+.064f*pulse);
                var end=tip+f*new Vector2(.048f,-.041f-.05f*pulse);
                tine[k].Set(start,elbow,.86f*e);
                tine[k+1].Set(elbow,tip,.76f*f);
                tine[k+2].Set(tip,end,.68f*f);
            }
        }
    }
}
