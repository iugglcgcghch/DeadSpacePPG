using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Guardian : IPlasmaSurface
    {
        private sealed class Vine
        {
            internal readonly EdgeCollider2D vein;
            private readonly Segment[] strands=new Segment[11];
            private readonly Vector2[] line=new Vector2[12];
            private readonly Vector2[] trace=new Vector2[6];
            private readonly Segment claw;
            private readonly Guardian owner;
            private readonly int slot;
            private GameObject tip;
            internal Vector2 At{get{return owner.transform.TransformPoint(line[8]);}}
            internal Vector2 End{get{return owner.transform.TransformPoint(line[11]);}}
            internal Vine(Guardian g,int i){
                slot=i;owner=g;
                for(int j=0;j<11;j++)strands[j]=new Segment(g.transform,j<5?vessel:redLine,g.art,10+i,1-.034f*i);
                claw=new Segment(g.transform,spike,g.art,16+i,1.12f);
                vein=g.gameObject.AddComponent<EdgeCollider2D>();
                vein.edgeRadius=.069f;vein.enabled=false;
            }
            internal void Hide(){
                foreach(var s in strands)s.Hide();claw.Hide();
                if(vein)vein.enabled=false;
            }
            internal void Set(float elapsed,float strength,float lunge,Vector2 to){
                if(strength<.085f){Hide();return;}
                float theta=1.29f-slot*.64f;
                float wave=Mathf.Sin(3.1f*elapsed+1.45f*slot);
                float pulse=Mathf.Cos(2.89f*elapsed+slot*1.37f);
                float sign=slot<2?1:-1;
                var start=new Vector2(.235f,.437f-.092f*slot);
                float length=1.347f+.086f*wave-.083f*Mathf.Cos(slot*2.28f);
                float angle=theta+wave*.116f;
                var arm=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var side=new Vector2(-arm.y,arm.x);
                var end=start+length*arm;
                var a=start+arm*.53f+side*(sign*-.486f+.171f*pulse);
                var b=start+arm*(length*.82f)+side*(.477f*sign+.20f*wave);
                if(lunge>0){
                    end=Vector2.Lerp(end,to,lunge);
                    a=Vector2.Lerp(a,Vector2.Lerp(start,to,.33f)+new Vector2(.11f,-.38f),lunge);
                    b=Vector2.Lerp(b,Vector2.Lerp(start,to,.77f)+new Vector2(.014f,.18f*sign),lunge);
                }
                line[0]=start;
                for(int j=1;j<=11;j++){
                    var p=Tissue.Curve(start,a,b,end,j/11f);
                    line[j]=Vector2.Lerp(start,p,strength);
                    strands[j-1].Set(line[j-1],line[j],(1.09f-.044f*j)*Mathf.Min(1,strength*2.3f));
                    if(j>=5&&j<=10)trace[j-5]=line[j];
                }
                var dir=(line[11]-line[10]).normalized;
                claw.Set(line[10]-dir*.048f,line[11]+dir*(.196f*strength),.683f*strength);
                bool exposed=strength>.57f&&lunge<.29f;
                if(exposed)vein.points=trace;
                if(exposed!=vein.enabled)vein.enabled=exposed;
            }
            internal float Near(Vector2 local){
                if(!vein||!vein.enabled)return 100;
                float shortest=10;
                for(int j=1;j<6;j++){
                    Vector2 a=trace[j-1],v=trace[j]-a;
                    var closest=a+v*Mathf.Clamp01(Vector2.Dot(local-a,v)/(v.sqrMagnitude+.000001f));
                    shortest=Mathf.Min(shortest,(closest-local).sqrMagnitude);
                }
                return shortest;
            }
            internal void Fall(){
                if(!vein.enabled){Hide();return;}
                var start=(Vector2)owner.transform.TransformPoint(line[6]);var end=End;
                Hide();
                var twig=tip=new GameObject("Cut tendril");twig.layer=owner.gameObject.layer;
                twig.AddComponent<Optout>();
                twig.transform.position=(start+end)*.5f;
                twig.transform.rotation=Quaternion.Euler(0,0,Brute.Angle(start,end));
                float scale=owner.Size;
                var stalk=new Segment(twig.transform,redLine,owner.art,11,.82f);
                var blade=new Segment(twig.transform,spike,owner.art,12,.9f);
                Vector2 top=Vector2.up*((end-start).magnitude*.5f);
                stalk.Set(top,-top,.54f*scale);
                blade.Set(-top+Vector2.up*(scale*.083f),-top-Vector2.up*(scale*.227f),.68f*scale);
                var cap=twig.AddComponent<CapsuleCollider2D>();
                cap.size=new Vector2(.121f*scale,top.y*2+.11f*scale);
                var r=twig.AddComponent<Rigidbody2D>();r.mass=.074f;
                r.gravityScale=owner.rb.gravityScale;
                r.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
                r.velocity=owner.rb.velocity+(end-start).normalized*1.36f;
                r.angularVelocity=129f*(slot%2==1?1:-1);
                foreach(var col in owner.GetComponents<Collider2D>())if(col&&col.enabled)Physics2D.IgnoreCollision(cap,col,true);
                var life=twig.AddComponent<ShedTail>();life.owner=owner.rb;life.until=Time.time+8.35f;
            }
            internal void Clean(){if(tip)Object.Destroy(tip);}
        }
        private int nearest;
        private int Active{get{
            int n=0;for(int j=0;j<5;j++)if(Alive(j))n++;return n;
        }}
        private bool Alive(int index){return (Pruned&(1<<index))==0;}
        private bool Hit(Vector2 at){
            if(!ready||dead||age<nextLoss)return false;
            var local=(Vector2)transform.InverseTransformPoint(at);
            int j=-1;float best=.122f*.122f;
            for(int i=0;i<5;i++){
                if(!Alive(i))continue;
                float d=tips[i].Near(local);
                if(d<best){best=d;j=i;}
            }
            if(j<0)return false;
            nextLoss=age+.062f;Pruned|=1<<j;
            flinch=1;tips[j].Fall();launch=0;
            cooldown=Mathf.Max(cooldown,.49f);
            if(nearest==j){lash=0;victim=null;}
            if(Active==0)Finish();
            return true;
        }
        public void Shot(Shot s){Hit(s.point);}
        public void Stabbed(Stabbing s){Hit(s.point);}
    }
}
