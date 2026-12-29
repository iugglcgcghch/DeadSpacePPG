using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        internal bool Armoured {get; private set;}
        internal float Growth { get {return hatch;} }
        internal int Blades {get{return Arms();}}
        internal bool Legless {get{return !Leg(FrontLeg)||!Leg(BackLeg);}}
        internal void Scythes(bool ready){
            Armoured=true;Observe();
            if(ready){hatch=3.8f;rise=.56f;referenceX=lastX=rb[Pelvis].position.x;floor=rb[Pelvis].position.y-1.02f*size;}
        }
        private float hatch,flash;
        private float decayStep,borrowed;
        private bool Joined(int i)
        {
            if(i==Rib)return Valid(i);
            if(i==Spine||i==Skull||i==FrontArm||i==BackArm)return Link(i,Rib);
            if(i==Pelvis)return Link(Pelvis,Spine)&&Link(Spine,Rib);
            if(i>FrontArm)return Link(i,i-1)&&Link(i-1,Rib);
            int top=i<BackLeg?FrontLeg:BackLeg;
            return Link(top,Pelvis)&&(i==top||Link(top+1,top))&&(i<top+2||Link(top+2,top+1));
        }
        internal void Decay(float t)
        {
            if(t<decayStep)return;
            decayStep=t+.075f;
            for(int i=0;i<parts.Length;i++){
                var l=parts[i];
                if(!l||l.IsAndroid||l.Frozen||!l.SkinMaterialHandler||!Joined(i))continue;
                float begin=i==Rib?.19f:i==Skull?.57f:i==Spine?1.02f:i==Pelvis?2.24f:
                    i>=FrontArm?1.24f+.39f*(i-FrontArm):3.08f+.68f*((i-FrontLeg)%3)+(i>=BackLeg?.43f:0);
                float cap=i==Skull?.406f:i==Rib?.674f:i>=FrontArm?.627f:
                    i==FrontLeg+2||i==BackLeg+2?.472f:.546f;
                float shade=cap*(.72f*Ramp(begin,begin+3.04f,t)+.28f*Ramp(begin+3.11f,begin+5.07f,t));
                if(l.SkinMaterialHandler.RottenProgress<shade)l.SkinMaterialHandler.RottenProgress=shade;
            }
        }
        private static float Fit(float t,float start,float width)
        {
            float u=(t-start)/width;
            return u<=0||u>=1?0:Mathf.Sin(u*Mathf.PI);
        }
        private void Jolt(int i,float spin)
        {
            if(Mathf.Abs(spin)<.025f||!Joined(i)||parts[i].Frozen)return;
            var b=rb[i];
            b.AddTorque(b.inertia*Mathf.Clamp(spin,-349,349));
        }
        private void Arch(int lifted,int brace,float strength,float limit)
        {
            if(strength<=.001f||!Joined(lifted)||!Joined(brace)||parts[lifted].Frozen||parts[brace].Frozen)return;
            var a=rb[lifted];var b=rb[brace];
            float height=(a.position.y-b.position.y)/size;
            float room=1-Ramp(limit*.63f,limit,height);
            float speed=(a.velocity.y-b.velocity.y)/size;
            float pull=Mathf.Clamp(strength*room-5f*Mathf.Max(0,speed),0,69);
            if(pull<=0)return;
            var force=Vector2.up*(size*pull*Mathf.Min(a.mass,b.mass));
            a.AddForce(force);
            b.AddForce(-force);
        }
        private void Pulse(float t,bool blade)
        {
            float a=Fit(t,.14f,.68f),b=Fit(t,1.03f,1.23f),c=Fit(t,2.61f,.61f);
            float d=Fit(t,4.19f,.38f)+Fit(t,5.26f,.42f)+Fit(t,6.74f,.65f);
            float force=a+b+.86f*c+.6f*d;
            if(!blade)force+=Fit(t,3.62f,.42f)+.64f*Fit(t,7.79f,.56f);
            if(force<.002f)return;
            if(t<3.29f&&(Bearing(Pelvis)||Bearing(Spine)||Bearing(Rib)||(Joined(Skull)&&Bearing(Skull)))){
                float rise=Fit(t,.19f,.182f)+Fit(t,.48f,.133f)+Fit(t,1.14f,.234f)+Fit(t,1.59f,.162f)+Fit(t,2.68f,.259f);
                float wring=Fit(t,.29f,.239f)+Fit(t,1.25f,.159f)+Fit(t,1.94f,.18f)+Fit(t,2.87f,.192f);
                Arch(Rib,Pelvis,61f*rise,.337f);
                Arch(Skull,Spine,49f*rise,.521f);
                Arch(FrontArm+1,Rib,49f*wring,.734f);
                Arch(BackArm+1,Spine,55f*rise,.697f);
                Arch(BackLeg+1,Pelvis,62f*wring,.542f);
            }
            float roll=force*Mathf.Sin(t*23.2f+.8f*Mathf.Sin(t*11.3f));
            float kick=force*Mathf.Sin(t*17.8f+.91f);
            Jolt(Rib,139f*roll*facing);
            Jolt(Spine,-121f*roll*facing);
            Jolt(Skull,-263f*kick*facing);
            Jolt(Pelvis,(125f*roll-101f*kick)*facing);
            Jolt(FrontLeg,177f*kick*facing);
            Jolt(BackLeg,-159f*roll*facing);
            Jolt(FrontLeg+1,-193f*roll*facing);
            Jolt(BackLeg+1,165f*kick*facing);
            if(t<3.29f||!blade){
                Jolt(FrontArm,-246f*kick*facing);
                Jolt(BackArm,219f*roll*facing);
                Jolt(FrontArm+1,335f*roll*facing);
                Jolt(BackArm+1,-313f*kick*facing);
            }
        }
        private void Snap(int arm)
        {
            var fore=parts[arm+1];
            if(!fore||!Joined(arm+1)||fore.Frozen||fore.ImmuneToDamage||parts[arm].Frozen)return;
            if(!fore.Broken)fore.BreakBone();
            if(!Link(arm+1,arm))return;
            var elbow=fore.Joint;
            if(elbow){
                var limits=elbow.limits;
                limits.min=-148;limits.max=148;elbow.limits=limits;
            }
            var foreBody=rb[arm+1];
            var armBody=rb[arm];
            float impulse=Mathf.Min(armBody.inertia,foreBody.inertia)*10.2f*facing;
            foreBody.AddTorque(-impulse,ForceMode2D.Impulse);
            armBody.AddTorque(impulse,ForceMode2D.Impulse);
        }
        internal const float ChangeTime=10f;
        internal static float ShapeAge(float t)
        {
            if(t<1.45f)return 0;
            if(t<3.94f)return (t-1.45f)*.714f/2.49f;
            if(t<4.90f)return .714f+(t-3.94f)*.219f/.96f;
            if(t<8.56f)return .933f+(t-4.90f)*1.167f/3.66f;
            return 2.1f+(t-8.56f);
        }
        internal void ConvertStep(float previous,float t,bool blade)
        {
            if(previous<.3f&&t>=.3f)Vox.At(parts[Rib],Cue.Spasm);
            if(previous<2.21f&&t>=2.21f)Vox.At(parts[Rib],Cue.Fold);
            if(previous<6.14f&&t>=6.14f)Vox.At(parts[Rib],blade?Cue.Scythes:Cue.Heave);
            Decay(t);
            Pulse(t,blade);
            if(!blade){
                float bow=Fit(t,3.31f,1.91f)-.72f*Fit(t,5.64f,1.87f);
                if(Mathf.Abs(bow)>.005f&&Link(Rib,Spine)){
                    Contract(Rib,rb[Spine].rotation+facing*25f*bow,346,22,9700);
                    if(Link(Skull,Rib))Contract(Skull,rb[Rib].rotation-facing*36f*bow,368,22,14600);
                    if(Link(FrontArm,Rib))Contract(FrontArm,rb[Rib].rotation+facing*(23+71*bow),355,22,17800);
                    if(Link(BackArm,Rib))Contract(BackArm,rb[Rib].rotation-facing*(11+36*bow),296,20,12900);
                }
                return;
            }
            hatch=ShapeAge(t);
            if(hatch<2.1f)Formation();
            if(previous<3.94f&&t>=3.94f)Snap(FrontArm);
            if(previous<4.9f&&t>=4.9f)Snap(BackArm);
        }

        internal float Attack { get { return Mathf.Max(flash,thrust); } }
        private void Grow() {hatch=flash=decayStep=borrowed=0;}
        private void RemoveShell() {Armoured=false;hatch=flash=0;}
        internal void Paint()
        {
            hatch+=Time.fixedDeltaTime;
            if(rider&&borrowed<ChangeTime&&person&&!person.IsAlive()){
                borrowed+=Time.fixedDeltaTime;
                Decay(borrowed);
            }
            flash=Mathf.Max(0,flash-Time.fixedDeltaTime*3);
        }
    }
}
