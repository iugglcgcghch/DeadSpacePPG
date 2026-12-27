using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed class BoneArt
    {
        internal static Sprite Spur,Flesh,Ribs,Jaw;
        internal static void Load()
        {
            Spur=ModAPI.LoadSprite("art-spur.png",3.76f,true);
            Flesh=ModAPI.LoadSprite("art-muscle.png",3.22f,true);
            Ribs=ModAPI.LoadSprite("art-fissure.png",3.25f,true);
            Jaw=ModAPI.LoadSprite("art-jaw.png",3.26f,true);
        }
        private readonly Segment[] bone=new Segment[2],sleeve=new Segment[2],bicep=new Segment[2],tine=new Segment[6];
        private readonly LimbBehaviour[] wrists=new LimbBehaviour[2],arms=new LimbBehaviour[2];
        private readonly Segment rip,face,belly,collar,spike;
        private readonly Segment[] joint=new Segment[2],root=new Segment[2];
        private readonly LimbBehaviour jaw,chest,spine;
        private float frozen;
        private bool stopped;
        private readonly PolygonCollider2D[] edges=new PolygonCollider2D[2];
        private void Harden(int side)
        {
            if(edges[side]||bone[side]==null||!bone[side].tr||!wrists[side]||!wrists[side].Person)return;
            var go=bone[side].tr.gameObject;
            go.layer=wrists[side].gameObject.layer;
            var col=go.AddComponent<PolygonCollider2D>();
            col.points=new Vector2[]{
                new Vector2(-.058f,.239f),new Vector2(.04f,.239f),new Vector2(.082f,.104f),
                new Vector2(.062f,-.015f),new Vector2(-.098f,-.299f),new Vector2(-.032f,-.062f)
            };
            foreach(var part in wrists[side].Person.Limbs){
                if(!part||!part.Collider||!part.Collider.enabled)continue;
                Physics2D.IgnoreCollision(col,part.Collider,true);
            }
            if(edges[1-side])Physics2D.IgnoreCollision(col,edges[1-side],true);
            edges[side]=col;
        }
        internal static Segment On(LimbBehaviour l,Sprite image,int layer,float tint)
        {
            if(!l || !image)return null;
            var sr=l.GetComponent<SpriteRenderer>();
            return sr?new Segment(l.transform,image,sr,layer,tint):null;
        }
        internal BoneArt(PersonBehaviour person)
        {
            jaw=Senses.Part(person,"Head");chest=Senses.Part(person,"UpperBody");spine=Senses.Part(person,"MiddleBody");
            collar=On(chest,Flesh,1,.84f);spike=On(chest,Spur,1,.92f);
            face=On(jaw,Jaw,1,1);rip=On(chest,Ribs,2,1);belly=On(spine,Flesh,1,.88f);
            for(int i=0;i<2;i++){
                string side=i==0?"Front":"";
                var arm=arms[i]=Senses.Part(person,"UpperArm"+side);
                var wrist=wrists[i]=Senses.Part(person,"LowerArm"+side);
                float shade=i==0?1:.78f;
                sleeve[i]=On(wrist,Flesh,2,shade);
                bicep[i]=On(arm,Flesh,1,shade);
                joint[i]=On(wrist,Tissue.Knee,1,shade);
                root[i]=On(arm,Tissue.Shank,2,shade);
                bone[i]=On(wrist,Spur,3,shade);
                tine[i*3]=On(chest,Tissue.Muscle,3+i,shade);
                tine[i*3+1]=On(chest,Tissue.Shank,3+i,shade);
                tine[i*3+2]=On(chest,Tissue.Thorn,3+i,shade);
            }
        }
        internal void Stop(){stopped=true;Show(frozen,0);}
        private static float E(float a,float b,float t){return Tissue.Ease(a,b,t);}
        private static void Stretch(Segment art,float x,float y,float endX,float endY,float width,float u)
        {
            if(art==null||!art.tr)return;
            var start=new Vector2(x,y);
            var finish=Vector2.Lerp(start,new Vector2(endX,endY),u);
            art.Set(start,finish,width*Mathf.Min(1,u*3.2f));
        }
        internal float Profile=1;
        internal void Show(float age,float twitch)
        {
            frozen=age;
            if(jaw && face!=null && !jaw.IsDismembered){
                float g=E(.13f,.79f,age);
                if(face.sprite)face.sprite.flipX=Profile<0;
                face.Spot(new Vector2(.019f*Profile,-.014f-.009f*twitch),1.015f*g);
            }
            float breath=stopped?0:Mathf.Sin(5.3f*age);
            if(chest){
                Stretch(collar,.05f,.02f,-.122f,.125f,.99f,E(.17f,.8f,age));
                Stretch(spike,-.064f,.067f,-.244f,.229f,.42f,E(.67f,1.42f,age));
            }
            if(chest && rip!=null)
                Stretch(rip,.015f,.111f,.064f,-.146f,.95f+.041f*breath+.06f*twitch,E(.015f,.52f,age));
            if(spine)Stretch(belly,.048f,.132f,-.018f,-.092f,.65f,E(.33f,.92f,age));
            for(int i=0;i<2;i++){
                float t=age-.225f*i;
                var arm=arms[i];var hand=wrists[i];
                if(arm&&!arm.IsDismembered){
                    Stretch(bicep[i],-.024f,.146f,.038f,-.221f,1.02f,E(.41f,.91f,t));
                    Stretch(root[i],-.037f,.084f,-.058f,-.147f,.85f,E(.69f,1.05f,t));
                    if(hand&&!hand.IsDismembered){
                        if(joint[i]!=null&&joint[i].tr)joint[i].Spot(new Vector2(0,.196f),1.37f*E(.64f,.96f,t));
                        Stretch(sleeve[i],.022f,.223f,-.016f,-.226f,1.04f,E(.76f,1.38f,t));
                        float grown=E(1.18f,2.08f,t);
                        Stretch(bone[i],0,-.123f,0,-.788f,.96f,grown);
                        if(grown>.22f&&!edges[i])Harden(i);
                    }
                }
                if(!chest || tine[i*3]==null || !tine[i*3].tr)continue;
                int k=i*3;
                float e=E(.59f,1.63f,t),f=E(.93f,1.83f,t);
                float pulse=stopped?0:Mathf.Sin(6.14f*age+i*3.14f);
                float flip=i==0?1:-1;
                var start=new Vector2(.045f,-.066f);
                var elbow=start+e*new Vector2(.06f+.055f*flip,-.112f-.043f*flip+.024f*pulse);
                var handEnd=elbow+f*new Vector2(.138f+.047f*twitch,.07f*flip+.027f*pulse);
                var tip=handEnd+f*new Vector2(.05f+.025f*twitch,.043f+.031f*flip-.029f*pulse);
                tine[k].Set(start,elbow,.79f*e);
                tine[k+1].Set(elbow,handEnd,.73f*f);
                tine[k+2].Set(handEnd,tip,.62f*f);
            }
        }
    }
}
