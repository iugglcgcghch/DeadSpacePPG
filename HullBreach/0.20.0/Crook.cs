using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Leaper : IPlasmaSurface
    {
        private readonly CircleCollider2D[] arms=new CircleCollider2D[2];
        private CircleCollider2D tip,teeth;
        private readonly Segment[] armsArt=new Segment[8],tail=new Segment[11];
        private Vector2 oldEdge;
        private float graze;
        private void SetRig()
        {
            for(int i=0;i<2;i++){
                int order=i==0?2:-3;
                float bright=i==0?1f:.75f;
                armsArt[i*4]=new Segment(transform,bicep,art,order,bright);
                armsArt[i*4+1]=new Segment(transform,radius,art,order,bright);
                armsArt[i*4+2]=new Segment(transform,Tissue.Knee,art,order+1,bright);
                armsArt[i*4+3]=new Segment(transform,claws,art,order+1,bright);
                fingers[i]=Circle(0,-.115f,.036f);
                arms[i]=Circle(i==0?-.22f:.35f,-.132f,.081f);
            }
            teeth=Circle(.305f,.024f,.128f);
            for(int j=0;j<11;j++)tail[j]=new Segment(transform,j==10?sting:Sunder.Vein,art,-4,1);
            tip=Circle(-.62f,.48f,.081f);
            rb.centerOfMass=Vector2.zero;
            Display();
            phys.BakeColliderGridPoints();
        }
        private void Display()
        {
            float dir=Side;
            float fall=dead?Tissue.Ease(.01f,.62f,Time.time-deathTime):0;
            float windup=Tissue.Ease(.01f,.35f,crouch);
            int pose=dead?0:flying||jaw>.54f?2:goal||jaw>.18f?1:0;
            art.sprite=frames[pose];art.flipX=dir<0;
            teeth.offset=new Vector2(.281f*dir,.014f);
            Turned=dir<0;
            hull.Face(Turned);
            Elbows(dir,fall);
            if(!Tail||trailing)return;
            var a=new Vector2(-dir*.319f,.011f);
            float flex=.034f*Mathf.Sin(clock*1.11f);
            float sweep=Tissue.Ease(.208f,.379f,lash)*(1-Tissue.Ease(.54f,.84f,lash));
            float coil=Tissue.Ease(0,.19f,lash)*(1-sweep);
            float wave=tailSwing*Mathf.Sin(6.28318f*stride);
            float tuck=Mathf.Max(windup,coil);
            var b=new Vector2(-dir*(.70f+.10f*tuck),-.138f+.3f*flex);
            var c=new Vector2(-dir*(1.19f-.19f*tuck+wave*.49f),-.15f+.75f*tuck+.18f*wave);
            var d=new Vector2(-dir*(1.45f-.87f*tuck)+flex,.122f+.45f*tuck+2*flex+.45f*wave);
            if(flying){
                b=new Vector2(-dir*.87f,-.127f);
                c=new Vector2(-dir*1.17f,.249f);
                d=new Vector2(-dir*1.81f,.25f+.143f*Mathf.Sin(clock*2));
            }else if(lash>0){
                Vector2 at=transform.InverseTransformPoint(slashAt);
                Vector2 pull=Vector2.ClampMagnitude(at,1.48f);
                b=Vector2.Lerp(b,new Vector2(-dir*.72f,.83f),sweep);
                c=Vector2.Lerp(c,pull+new Vector2(-dir*.03f,.65f),sweep);
                d=Vector2.Lerp(d,pull,sweep);
            }
            if(walking&&!dead&&!flying&&!goal&&lash<=0&&windup<=0){
            float room=Roam.Clearance(rb,-face*forward,1.78f*Size)/Size;
            float bend=Mathf.Clamp01((1.69f-room)/1.13f);
            if(bend>0){
                float reach=Mathf.Max(.324f,room-.185f);
                b.x=-dir*Mathf.Min(.70f,reach);
                c.x=-dir*Mathf.Min(Mathf.Abs(c.x),reach);
                d.x=-dir*Mathf.Min(Mathf.Abs(d.x),reach);
                c.y+=bend*.54f;
                d.y+=bend*.889f;
            }
        }
        if(fall>0){
                c=Vector2.Lerp(c,new Vector2(-dir*1.17f,-.097f),fall);
                d=Vector2.Lerp(d,new Vector2(-dir*1.47f,-.084f),fall);
            }
            var p=a;track[0]=a;
            for(int i=0;i<tail.Length;i++){
                float u=i==10?1:(i+1)*.082f;
                var q=Tissue.Curve(a,b,c,d,u);
                if(walking&&!flying&&lash<=0&&i<9){
                    Vector2 groundLocal=transform.InverseTransformPoint(rb.position-normal*SupportGap);
                    Vector2 outward=transform.InverseTransformDirection(normal);
                    float gap=Vector2.Dot(outward,q-groundLocal);
                    float baseHeight=Mathf.Lerp(.117f,.067f,u);
                    if(gap<baseHeight)q+=outward*(baseHeight-gap);
                    else if(i>0&&tuck<.12f)q-=outward*(Mathf.Min(.068f,gap-baseHeight)*Mathf.Sin(Mathf.PI*u));
                }
                track[i+1]=q;
                tail[i].Set(p,q,i==10?1.01f:1.37f-u*.57f);
                if(i==10)tip.offset=Vector2.Lerp(p,q,.46f);
                p=q;
            }
            Vector2 edge=transform.TransformPoint(d);
            if(lash>.24f&&lash<.58f&&!hit&&lashTarget&&Senses.Living(lashTarget)){
                var path=edge-oldEdge;
                foreach(var l in lashTarget.Person.Limbs){
                    if(!Senses.Solid(l)||!l.Collider)continue;
                    float u=Mathf.Clamp01(Vector2.Dot((Vector2)l.transform.position-oldEdge,path)/(path.sqrMagnitude+.00001f));
                    var pt=oldEdge+path*u;
                    var cut=l.Collider.ClosestPoint(pt);
                    if((pt-cut).magnitude>.153f*Size||!eyes.Path(rb.position,cut,null,l.Person,rb))continue;
                    hit=true;
                    if(Edge.Strike(l,cut,cut-rb.position,path,path.magnitude/(Size*Time.fixedDeltaTime),.88f))contacts++;
                    break;
                }
            }
            oldEdge=edge;
        }
        private void LoseTail(bool cast)
        {
            if(cast)DropTrain(false);
            Injuries|=4;lash=crouch=0;tip.enabled=false;
            for(int j=1;j<tail.Length;j++)tail[j].Hide();
        }
        private void LoseArm(int k,bool cast)
        {
            if(cast)FallAway.Cast(armsArt[k*4+1].sprite,rb,.034f,16,false);
            Injuries|=1<<k;
            arms[k].enabled=false;fingers[k].enabled=false;palms[k].Open();
            for(int j=0;j<4;j++)armsArt[k*4+j].Hide();
            crouch=0;
            if(Arms==0)Kill();
        }
        private void DamageAt(Vector2 point)
        {
            if(dead||Time.time<graze)return;
            graze=Time.time+.04f;
            Vector2 local=transform.InverseTransformPoint(point);
            float min=.132f;
            int which=-1;
            for(int k=0;k<3;k++){
                var c=k==2?tip:arms[k];
                if(!c||!c.enabled)continue;
                float dist=(local-c.offset).magnitude;
                if(k<2&&fingers[k].enabled)dist=Mathf.Min(dist,(local-fingers[k].offset).magnitude);
                if(dist<min){min=dist;which=k;}
            }
            if(which==2)LoseTail(true);
            else if(which>=0)LoseArm(which,true);
            else if(++Damage>=4)Kill();
        }
        public void Shot(Shot s){DamageAt(s.point);}
        public void Stabbed(Stabbing s){DamageAt(s.point);}
    }
}
