using UnityEngine;

namespace ShadowHitchhiker
{
    public partial class Hitchhiker
    {
        private const int Tendons=4, tongueCount=11;
        private readonly Segment[] ankles=new Segment[4];
        private readonly Segment[] legs=new Segment[Tendons*4],tongue=new Segment[tongueCount],fibres=new Segment[8];
        private readonly Vector2[] chainNow=new Vector2[tongueCount+1],chainOld=new Vector2[tongueCount+1];
        private int naturalLayer;
        private SpriteRenderer wound;
        private void Jaw(float side,float amount){
            if(!wound)return;
            wound.enabled=true;
            wound.flipX=side<0;
            wound.sortingLayerID=art.sortingLayerID;
            wound.transform.localPosition=new Vector3(.108f*side,-.074f,0);
            wound.transform.localScale=new Vector3(1f,.78f+amount*.49f,1f);
        }
        private LimbBehaviour front;
        private void Depth(PersonBehaviour human)
        {
            front=null;
            int id=naturalLayer;
            if(human){
                foreach(var part in human.Limbs)
                {
                    if(!part||!part.PhysicalBehaviour||!part.PhysicalBehaviour.spriteRenderer)continue;
                    if(part.name=="UpperArmFront")front=part;
                    int a=part.PhysicalBehaviour.spriteRenderer.sortingLayerID;
                    if(SortingLayer.GetLayerValueFromID(a)>SortingLayer.GetLayerValueFromID(id))id=a;
                }
            }
            art.sortingLayerID=id;
            for(int j=0;j<legs.Length;j++)if(legs[j]!=null){
                legs[j].sprite.sortingLayerID=id;
                if(j>=12)legs[j].sprite.sortingOrder=art.sortingOrder+(human?1:-4)+(j%4==0?0:1);
            }
            foreach(var seg in ankles)if(seg!=null)seg.sprite.sortingLayerID=id;
            foreach(var seg in tongue)if(seg!=null)seg.sprite.sortingLayerID=id;
            foreach(var seg in fibres)if(seg!=null)seg.sprite.sortingLayerID=id;
        }
        private float gait,terrain,mouth,lastFace,previousTime;
        private Footfalls patter;
        private int nextContact;
        private static readonly Cue[] toeSounds={Cue.ClickA,Cue.ClickB,Cue.TickA,Cue.TickB,Cue.ClickA,Cue.TickB,Cue.TickA,Cue.ClickB,Cue.TickA,Cue.TickB,Cue.ClickA,Cue.ClickB,Cue.ClickA,Cue.TickB};
        private bool draped;
        private void BuildArt()
        {
            naturalLayer=art.sortingLayerID;
            art.sortingOrder=32;
            wound=Tissue.Layer(transform,Mod.Wound,art,3,"Creeper jaw");
            for(int j=0;j<Tendons;j++)
            {
                int index=j*4,order=j<2?-8:j==3?-4:1;
                float tint=j<2?.72f:1;
                ankles[j]=new Segment(transform,Tissue.Knee,art,order+2,tint);
                legs[index]=new Segment(transform,Tissue.Muscle,art,order,tint);
                legs[index+1]=new Segment(transform,Tissue.Shank,art,order+1,tint);
                legs[index+2]=new Segment(transform,Tissue.Thorn,art,order+1,tint);
                legs[index+3]=new Segment(transform,Tissue.Knee,art,order+2,tint);
            }
            for(int i=0;i<tongueCount;i++)
                tongue[i]=new Segment(transform,i==tongueCount-1?Tissue.Tip:Tissue.Lingual,art,18-i,1.02f);
            for(int i=0;i<fibres.Length;i++)
                fibres[i]=new Segment(transform,i%4==3?Tissue.Tip:Tissue.Cord,art,4,.91f);
        }
        private Vector2 Local(Vector2 p){return transform.InverseTransformPoint(p);}
        private Vector2 World(Vector2 p){return transform.TransformPoint(p);}
        private Vector2 Neck(float x,float y){return transform.InverseTransformPoint(chest.transform.TransformPoint(x,y,0));}
        private float FloorAt(Vector2 p,float range)
        {
            int n=Physics2D.RaycastNonAlloc(p,Vector2.down,ray,range);
            float y=p.y-range;
            for(int i=0;i<n;i++){
                var h=ray[i];var col=h.collider;
                if(!col||col.isTrigger||col.attachedRigidbody==body||h.normal.y<.32f||h.distance<.002f)continue;
                var part=col.attachedRigidbody?col.attachedRigidbody.GetComponent<LimbBehaviour>():null;
                if(chest&&part&&part.Person==chest.Person)continue;
                y=Mathf.Max(h.point.y,y);
            }
            return y;
        }
        private void LateUpdate()
        {
            if(dying){DeathPose();return;}
            if(!body||!art||!physical||physical.isDisintegrated||legs[0]==null)return;
            float t=Time.time;
            float dt=Mathf.Min(.055f,Time.deltaTime);
            if(previousTime==t&&draped)return;
            previousTime=t;
            float sign=face*Mathf.Sign(transform.lossyScale.x);
            float size=Mathf.Abs(transform.lossyScale.y);
            float clamp=chest?Tissue.Ease(.01f,.39f,claimTime):0;
            float set=severed?Tissue.Ease(.08f,.74f,claimTime-cutAt+fuse):0;
            float reach=seated?Tissue.Ease(0,1.56f,fuse):0;
            float attack=seated?puppet.Attack:0;
            float speed=Mathf.Clamp01(Mathf.Abs(body.velocity.x)/1.37f);
            bool wasLeft=gait<.5f;
            gait=Mathf.Repeat(gait+dt*(.42f+speed*3.8f),1);
            art.flipX=sign<0;
            mouth=Mathf.MoveTowards(mouth,Mathf.Clamp01(.34f+.18f*Mathf.Sin(t*6)+.12f*speed+clamp*.38f+attack*.7f),dt*3.2f);
            if(art.sprite!=Mod.HumanHead)art.sprite=Mod.HumanHead;
            Jaw(sign,mouth);
            if(art.sortingOrder!=32)art.sortingOrder=32;
            terrain=FloorAt((Vector2)transform.position+Vector2.up*.05f*size,.96f*size);
            if(!cycle.Attached&&dt>0){
                bool grounded=Mathf.Abs(body.velocity.y)<.84f*size&&(t<groundUntil||body.position.y-terrain<.251f*size);
                if(grounded&&speed>.13f&&wasLeft!=(gait<.5f)){
                    Cue toe=toeSounds[nextContact];
                    nextContact=(nextContact+1)%toeSounds.Length;
                    patter.Plant(physical,toe,toe,.087f);
                }
                patter.Idle(physical,grounded&&!goal&&speed<.115f,Cue.Skull,Cue.Chirr);
            }
            for(int i=0;i<Tendons;i++)Leg(i,t,sign,size,speed,clamp,set,reach);
            Roots(sign,t);
            Tongue(t,dt,sign,size,clamp,set,attack);
            lastFace=sign;
        }
        private void Leg(int i,float t,float sign,float size,float speed,float grip,float joined,float reach)
        {
            bool fore=i%2==1, back=i<2;
            float dir=(fore?1:-1)*sign;
            float phase=Mathf.Repeat(gait+((i==0||i==3)?.5f:0),1);
            float up=phase>.53f?Mathf.Sin((phase-.53f)*Mathf.PI/.47f):0;
            float step=phase<.53f?Mathf.Lerp(.101f,-.101f,phase/.53f):Mathf.SmoothStep(-.101f,.101f,(phase-.53f)/.47f);
            Vector2 root=new Vector2(sign*(fore?-.013f:-.081f),back?-.065f:-.081f);
            float x=dir*(back?.238f:.381f)-sign*.017f+step*sign*speed;
            float flutter=Mathf.Sin(t*6.8f+i*1.72f);
            float y=-.2f;
            if(!cycle.Attached&&Reflex.Free(body)&&(physical==Reflex.Held||physical.beingHeldByGripper||Mathf.Abs(body.velocity.y)>1.4f*size||body.position.y-terrain>.36f*size)){
                float p=t*15.8f+i*2.81f;
                x+=dir*(.064f*Mathf.Sin(p)-.035f);
                y=-.187f+.096f*Mathf.Cos(p);
                up=.53f+.45f*Mathf.Sin(p-.76f);
            }else if(grip<.99f){
                Vector2 probe=World(new Vector2(x,.08f));
                float floor=FloorAt(probe,.387f*size);
                y=Mathf.Clamp(Local(new Vector2(probe.x,floor)).y,-.284f,-.05f);
                y+=up*(.06f+.043f*speed);
            }
            Vector2 toe=new Vector2(x,y);
            Vector2 knee=new Vector2((root.x+x)*.47f+dir*(back?.04f:.019f),(back?.044f:.092f)+.017f*flutter+.056f*up);
            Vector2 ankle=Vector2.Lerp(knee,toe,.66f)+new Vector2(dir*.045f,.033f);
            if(grip>0){
                var wrap=Neck((back?-.096f:.11f)*sideOnNeck,fore?.034f:.21f);
                if(!severed&&skull&&fore)wrap=transform.InverseTransformPoint(skull.transform.TransformPoint((back?-.13f:-.08f)*sideOnNeck,back?.107f:-.075f,0));
                else if(!severed&&skull&&!back)wrap=transform.InverseTransformPoint(skull.transform.TransformPoint(-.052f*sideOnNeck,.126f,0));
                var point=Neck((i%2==0?-.076f:.076f)*(back?.86f:1),Mathf.Lerp(.10f,back?-.016f:-.118f,reach));
                wrap=Vector2.Lerp(wrap,point,joined);
                Vector2 bow=Vector2.Lerp(root,wrap,.38f);
                bow+=Vector2.Lerp(new Vector2(dir*.164f,(fore?.133f:-.052f)+.024f*flutter),new Vector2(dir*(back?.068f:.081f),.009f*flutter),joined);
                Vector2 elbow=Vector2.Lerp(bow,wrap,.57f)+new Vector2(dir*(.052f-joined*.031f),.021f*flutter);
                knee=Vector2.Lerp(knee,bow,grip);
                ankle=Vector2.Lerp(ankle,elbow,grip);
                toe=Vector2.Lerp(toe,wrap,grip);
            }
            float thick=(back?.79f:.95f)*(1-joined*.49f);
            int j=i*4;
            legs[j].Set(root,knee,.84f*thick);
            legs[j+1].Set(knee,ankle,1.02f*thick);
            legs[j+2].Set(ankle,toe,.94f*thick);
            legs[j+3].Spot(knee,thick);
            ankles[i].Spot(ankle,thick*.77f);
        }
        private void Roots(float sign,float t)
        {
            for(int i=0;i<2;i++){
                float u=seated?Tissue.Ease(.11f+i*.36f,1.27f+i*.47f,fuse):0;
                if(u<=.005f){for(int j=i*4;j<i*4+4;j++)fibres[j].Hide();continue;}
                float side=i==0?-1:1;
                Vector2 a=Neck(.042f*side,.154f);
                Vector2 b=Neck(.17f*side,.098f);
                Vector2 c=Neck(-.046f*side+.011f*Mathf.Sin(t*6),-.024f);
                Vector2 d=Neck(.092f*side,i==0?-.086f:-.123f);
                if(i==1&&front&&front.Joint&&front.Joint.enabled&&front.Joint.connectedBody==hook.connectedBody){
                    c=Local(front.transform.TransformPoint(.062f,-.022f,0));
                    d=Local(front.transform.TransformPoint(-.017f,-.172f,0));
                }
                Vector2 p=a;
                for(int j=0;j<4;j++){
                    float v=Mathf.Min(u,(j+1)*.25f);
                    Vector2 q=Tissue.Curve(a,b,c,d,v);
                    fibres[i*4+j].Set(p,q,.56f-j*.085f);
                    p=q;
                }
            }
        }
    }
}
