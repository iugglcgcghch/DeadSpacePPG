using UnityEngine;

namespace ShadowHitchhiker
{
    public partial class Hitchhiker
    {
        private void Tongue(float t,float dt,float side,float size,float grip,float join,float attack)
        {
            Vector2 mouthPos=new Vector2(.052f*side,-.064f-.004f*mouth);
            float wave=Mathf.Sin(t*5.2f),sweep=Mathf.Sin(t*3.29f+.7f);
            Vector2 b=new Vector2(side*.237f,-.081f+.025f*wave);
            Vector2 c=new Vector2(side*(.211f+.021f*sweep),-.22f);
            Vector2 d=new Vector2(side*(.352f+.05f*wave),-.106f+.058f*sweep);
            if(grip>0){
                Vector2 throat=Neck(0,.124f);
                if(skull&&!severed)throat=Local(skull.transform.TransformPoint(.067f,-.02f,0));
                b=Vector2.Lerp(b,new Vector2(.235f*side,-.026f+.04f*wave),grip);
                c=Vector2.Lerp(c,throat+new Vector2(.04f*side,.152f+.027f*sweep),grip);
                d=Vector2.Lerp(d,throat,grip);
            }
            if(join>0){
                Vector2 droop=transform.InverseTransformVector(Vector3.down*size);
                Vector2 forward=new Vector2(side,0);
                Vector2 a=new Vector2(.175f*side,-.081f);
                Vector2 longEnd=a+droop*(.393f+.024f*wave)+forward*(.082f+.097f*sweep)+Vector2.down*.047f;
                Vector2 lunge=new Vector2(.56f*side,-.153f+.086f*sweep);
                Vector2 end=Vector2.Lerp(longEnd,lunge,attack*.82f);
                b=Vector2.Lerp(b,a+forward*.098f+droop*.029f,join);
                c=Vector2.Lerp(c,Vector2.Lerp(a,end,.63f)+forward*(.035f*wave-.034f),join);
                d=Vector2.Lerp(d,end,join);
            }
            Vector2 from=World(mouthPos),p=from;
            bool reset=!draped||side!=lastFace||Vector2.SqrMagnitude(chainNow[0]-from)>.25f*size*size;
            chainOld[0]=chainNow[0]=from;
            for(int i=1;i<=tongueCount;i++){
                float u=(float)i/tongueCount;
                Vector2 target=World(Tissue.Curve(mouthPos,b,c,d,u));
                float span=Mathf.Clamp((target-p).magnitude,.008f*size,.073f*size);
                Vector2 current=chainNow[i];
                Vector2 delta=(current-chainOld[i])*Mathf.Exp(-13.5f*dt);
                Vector2 next=current+delta+(target-current)*Mathf.Clamp01(dt*dt*(571f-390f*u));
                if(reset)next=target;
                chainOld[i]=reset?target:current;
                next=chainNow[i-1]+(next-chainNow[i-1]).normalized*span;
                next.y=Mathf.Max(next.y,terrain+.014f*size);
                chainNow[i]=next;p=target;
                float width=Mathf.Lerp(.765f,.314f,u)+.048f*Mathf.Sin(8.3f*t-7*u);
                if(i==tongueCount)width*=1.65f;
                tongue[i-1].Set(Local(chainNow[i-1]),Local(next),width);
            }
            draped=true;
        }
    }
}
