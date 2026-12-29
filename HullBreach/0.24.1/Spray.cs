using UnityEngine;
namespace ShadowHitchhiker
{
    public abstract partial class Caustic
    {
        private const int Links=14;
        private readonly Segment[] ribbon=new Segment[Links];
        private readonly RaycastHit2D[] jetHits=new RaycastHit2D[48];
        private int visible;
        private float dripAt;
        private void Shut(int from){
            while(visible>from){
                visible--;
                if(ribbon[visible]!=null&&ribbon[visible].sprite)ribbon[visible].Hide();
            }
        }
        private void Draw(int i,Vector2 a,Vector2 b,float width,int frame){
            var piece=ribbon[i];
            if(piece==null||!piece.sprite){
                piece=ribbon[i]=BoneArt.On(head,flow[0],41+i,1);
                if(piece==null)return;
            }
            piece.sprite.sprite=flow[frame&3];
            Vector2 dir=(b-a).normalized;
            piece.Set(head.transform.InverseTransformPoint(a-dir*(.009f*size)),head.transform.InverseTransformPoint(b+dir*(.009f*size)),width);
            visible=Mathf.Max(visible,i+1);
        }
        private bool Block(Vector2 a,Vector2 b,float width,out RaycastHit2D hit){
            hit=new RaycastHit2D();
            var span=b-a;
            float len=span.magnitude;
            int n=Physics2D.CircleCastNonAlloc(a,width,span.normalized,jetHits,len);
            bool found=false;
            for(int k=0;k<n;k++){
                var h=jetHits[k];
                if(!h.collider||h.collider.isTrigger||h.distance>len)continue;
                if(h.rigidbody){
                    var l=h.rigidbody.GetComponent<LimbBehaviour>();
                    if(l&&l.Person==host)continue;
                }
                hit=h;len=h.distance;found=true;
            }
            return found;
        }
        private void Spray(){
            const float depart=.54f;
            float time=clock-depart;
            if(time<=0||!Mouth){Shut(0);return;}
            Face(aim);
            var src=head.GetComponent<SpriteRenderer>();
            Vector2 lip=head.transform.TransformPoint(.083f*profile,-.126f,0);
            if(!eyes.Path(Pos(head),lip,host,chosen.Person,null))lip=Pos(head);
            Vector2 line=aim-lip;
            float dist=Mathf.Max(.23f*size,line.magnitude);
            Vector2 dir=line.sqrMagnitude>.001f?line.normalized:Vector2.right*profile;
            Vector2 cross=new Vector2(-dir.y,dir.x);
            float flowTime=time*8.45f*size;
            float reach=Mathf.Min(flowTime,2.773f*size);
            float tail=Mathf.Max(0,flowTime-5.42f*size);
            bool pulse=clock>=discharge&&shots<9;
            if(pulse){
                if(shots==0)Vox.At(head,Cue.Bile);discharge+=.073f;shots++;streams++;salvo.Shots++;
                var body=head.PhysicalBehaviour.rigidbody;
                body.AddForce(-dir*(body.mass*.175f),ForceMode2D.Impulse);
            }
            float span=0;
            int count=0;
            Vector2 a=lip;
            int cel=Mathf.FloorToInt(time*21);
            float baseWidth=Mathf.Min(1,(1.319f-clock)*7.4f);
            while(span<reach-.001f&&count<Links){
                float u=Mathf.Min(reach,span+.203f*size);
                float speed=u/(size*8.45f);
                float lift=6.09f*speed*(dist/(size*8.45f)-speed);
                float wave=Mathf.Sin((time-speed)*27.3f+Mathf.Sin(time*37)*.24f);
                float move=.009f*wave+.026f*Mathf.Sin((time-speed)*16.1f);
                Vector2 b=lip+u*dir+Vector2.up*(lift*size)+cross*move*Mathf.Min(u,size);
                float w=baseWidth*(.691f+.154f*wave+.61f*Mathf.Min(u/size,1));
                RaycastHit2D stop;
                bool hit=Block(a,b,.046f*w*size,out stop);
                Vector2 cut=hit?stop.point:b;
                if(hit&&(cut-a).sqrMagnitude>.25f*size*size)cut=stop.collider.ClosestPoint(a);
                float along=hit?span+stop.distance:u;
                if(along>=tail){
                    Vector2 from=Vector2.Lerp(a,b,Mathf.InverseLerp(span,u,tail));
                    if(Vector2.Distance(cut,from)>.004f){
                        Draw(count,from,cut,w,cel-count);
                        count++;
                    }
                    if(hit&&pulse){
                        var victim=stop.rigidbody?stop.rigidbody.GetComponent<LimbBehaviour>():null;
                        if(Spill.Impact(3,src,stop,victim,(b-a).normalized,10.25f,cut))salvo.Hits++;
                        else{salvo.Blocked++;salvo.LastBarrier=stop.collider.name;}
                    }
                }
                if(hit)break;
                span=u;a=b;
            }
            if(count>0&&clock>dripAt){
                dripAt=clock+.054f;
                float at=Mathf.Min(span,Mathf.Max(.073f,dist*(.3f+.15f*Mathf.Cos(33*time))));
                var point=lip+dir*Mathf.Min(at,reach);
                Spill.Dot(src,spray,point,dir*(1.8f+Mathf.Cos(21*time))+new Vector2(0,-.8f+1.53f*Mathf.Sin(52f*time)),.309f,.189f);
            }
            Shut(count);
        }
    }
}
