using UnityEngine;
namespace ShadowHitchhiker
{
    internal static class Reflex
    {
        internal static PhysicalBehaviour Held {
            get {
                return Global.main ? DragTool.GetHeldObject() : null;
            }
        }
        internal static bool Free(Rigidbody2D b){
            return b&&b.simulated&&b.bodyType==RigidbodyType2D.Dynamic&&
                (b.constraints&RigidbodyConstraints2D.FreezeRotation)==0;
        }
        internal static void Curl(Rigidbody2D child,Rigidbody2D parent,float angle,float effort){
            if(!Free(child)||!Free(parent)||effort<=0)return;
            float a=child.inertia,b=parent.inertia;
            if(a<=0||b<=0)return;
            float delta=Mathf.DeltaAngle(child.rotation-parent.rotation,angle);
            float speed=child.angularVelocity-parent.angularVelocity;
            float acc=Mathf.Clamp(delta*645f-speed*34f,-38700f,38700f);
            float torque=effort*acc*Mathf.Deg2Rad*(a*b/(a+b));
            child.AddTorque(torque);
            parent.AddTorque(-torque);
        }
    }

    internal sealed partial class Puppet
    {
        private float handCheck=-1;
        private bool dragged;
        private bool InHand(){
            if(handCheck==Time.fixedTime)return dragged;
            handCheck=Time.fixedTime;
            var held=Reflex.Held;
            if(held&&rider&&held.rigidbody==rider)return dragged=true;
            for(int i=0;i<parts.Length;i++){
                var l=parts[i];
                if(!l||!l.PhysicalBehaviour)continue;
                var p=l.PhysicalBehaviour;
                if((p==held||p.beingHeldByGripper)&&Valid(i)&&Attached(i))return dragged=true;
            }
            return dragged=false;
        }
        private bool Attached(int i){
            if(i<4)return i==Skull?Link(i,Rib):true;
            int first=i<BackLeg?FrontLeg:i<FrontArm?BackLeg:i<BackArm?FrontArm:BackArm;
            for(int n=i;n>first;n--)if(!Link(n,n-1))return false;
            return Link(first,first<FrontArm?Pelvis:Rib);
        }
        private void Flex(int a,int b,float angle,float effort){
            if(!Link(a,b)||parts[a].Frozen||parts[b].Frozen)return;
            Reflex.Curl(rb[a],rb[b],facing*angle,effort);
        }
        private void Struggle(){
            if(!person||(!rider&&hatch<2.1f)||Stutter.Active(person))return;
            bool grabbed=InHand();
            int trunk=isolatedPelvis?Pelvis:Rib;
            if(!Valid(trunk)||parts[trunk].Frozen)return;
            float t=Time.fixedTime+(person.GetInstanceID()&31)*.071f;
            float rate=Overdrive?17.8f:form==Build.Brood?5.5f:Dangling?6.4f:8.8f;
            float k=rate*t+.52f*Mathf.Sin(t*3.8f);
            float brace=grabbed?0:Mathf.Clamp01(-rb[trunk].velocity.y/(5.3f*size));
            float push=grabbed?1.08f:.91f;
            if(!isolatedPelvis){
                Flex(Spine,Pelvis,-9+6*Mathf.Sin(k*.55f),.81f*push);
                Flex(Rib,Spine,-10+7*Mathf.Sin(k*.65f),.9f*push);
                float spasm=Overdrive?18*Mathf.Sin(k*1.46f)*Mathf.Sin(k*.69f):0;
                Flex(Skull,Rib,-9+12*Mathf.Sin(k+.92f)+spasm,.88f*push);
            }
            for(int j=0;j<2;j++){
                int arm=j==0?FrontArm:BackArm;
                int thigh=j==0?FrontLeg:BackLeg;
                float q=Mathf.Sin(k+j*2.96f);
                float r=Mathf.Cos(k*.83f+j*3.16f);
                if(!isolatedPelvis&&Link(arm,Rib)){
                    float shoulder=Armoured?111+31*q-24*brace:45+43*q+18*brace;
                    float elbow=Armoured?-67+31*r+15*brace:42+29*r-26*brace;
                    if(Dangling){shoulder=19+34*q+brace*49;elbow=17+17*r;}
                    if(form==Build.Gorge)shoulder+=16;
                    Flex(arm,Rib,shoulder,1.36f*push);
                    Flex(arm+1,arm,elbow,1.32f*push);
                }
                if(Link(thigh,Pelvis)&&(isolatedPelvis||Link(Pelvis,Spine))){
                    Flex(thigh,Pelvis,22+34*r+brace*14,push*1.28f);
                    Flex(thigh+1,thigh,-43-31*q-brace*9,push*1.29f);
                    if(Link(thigh+1,thigh))Flex(thigh+2,thigh+1,7+11*r,.74f);
                }
            }
        }
    }
    internal sealed partial class Hunter
    {
        private bool Carried(){
            if(Grasped)return true;
            for(int i=0;i<9;i++)if(Present(i)&&parts[i]&&!parts[i].Shed&&parts[i].Grasped)return true;
            return false;
        }
        private void Suspended(){
            float t=age*7.6f;
            for(int i=0;i<9;i++){
                if(!Present(i)||!parts[i]||parts[i].Shed||parts[i].Lost)continue;
                bool upper=(i&1)==0;
                if(!upper&&(!Present(i-1)||!parts[i-1]||parts[i-1].Shed||parts[i-1].Lost))continue;
                float wave=t+(i/2)*3.24f+.33f*Mathf.Sin(t*.49f);
                float target=i==8?-26+14*Mathf.Sin(t):i<4?
                    (upper?114+29*Mathf.Cos(wave):-76+37*Mathf.Sin(wave)):
                    (upper?29+26*Mathf.Sin(wave):-48+32*Mathf.Cos(wave));
                Reflex.Curl(parts[i].Body,upper?rb:parts[i-1].Body,target*face,i<4?1.85f:1.24f);
            }
        }
    }
    internal sealed partial class Brute
    {
        private bool Carried(){
            if(Grasped)return true;
            for(int i=0;i<8;i++)if(Alive(i/2)&&bones[i]&&!bones[i].loose&&bones[i].Grasped)return true;
            return false;
        }
        private void Suspended(){
            for(int i=0;i<4;i++){
                if(!Good(i))continue;
                float t=age*5.4f+3.41f*i;
                float a=i<2?-24+24*Mathf.Sin(t):13+26*Mathf.Cos(t);
                float b=i<2?68+28*Mathf.Cos(t):-44+21*Mathf.Sin(t);
                Reflex.Curl(bones[2*i].Body,rb,a*face,1.69f);
                Reflex.Curl(bones[2*i+1].Body,bones[2*i].Body,b*face,1.82f);
            }
        }
    }
    internal sealed partial class Exploder
    {
        private bool Carried(){
            if(Grasped)return true;
            for(int i=0;i<6;i++)if(Intact(i)&&bones[i].Grasped)return true;
            return false;
        }
        private void Suspended(){
            float t=age*7.1f;
            jolt=Mathf.MoveTowards(jolt,0,Time.fixedDeltaTime*4);
            for(int i=0;i<6;i+=2){
                if(!Intact(i))continue;
                float a=i==0?22+34*Mathf.Sin(t):i==2?53+32*Mathf.Cos(t):-29+8*Mathf.Sin(.53f*t);
                float b=i==0?-44+26*Mathf.Cos(t):i==2?-53+37*Mathf.Sin(t):29;
                Reflex.Curl(bones[i].Body,rb,a*face,i==4?.30f:1.42f);
                if(Intact(i+1))Reflex.Curl(bones[i+1].Body,bones[i].Body,b*face,i==4?.15f:1.76f);
            }
            Paint();
        }
    }
}
