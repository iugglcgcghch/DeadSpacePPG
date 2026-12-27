using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Puppet
    {
        private int baseline,initialArms;
        private int Wounds()
        {
            int wounds=0;
            for(int i=Pelvis;i<=Rib;i++){
                if(!parts[i]||!parts[i].CirculationBehaviour)continue;
                var c=parts[i].CirculationBehaviour;
                wounds+=c.GunshotWoundCount+c.StabWoundCount;
            }
            return wounds;
        }
        private int Arms()
        {
            return (Link(FrontArm,Rib)&&Link(FrontArm+1,FrontArm)?1:0)+(Link(BackArm,Rib)&&Link(BackArm+1,BackArm)?1:0);
        }
        internal bool LostBody()
        {
            return !person||!Link(Rib,Spine)||!Link(Spine,Pelvis)||(initialArms>0&&Arms()==0)||
                   Wounds()-baseline>=3||parts[Rib].PhysicalBehaviour.BurnProgress>.72f;
        }
        internal void Observe(){baseline=Wounds();initialArms=Arms();}
    }

    public partial class Hitchhiker
    {
        private int lastHost;
        private float ignoreUntil;
        private void LeaveWreck()
        {
            if(chest&&chest.Person){
                lastHost=chest.Person.GetInstanceID();ignoreUntil=Time.time+18;
            }
            float toward=face;
            var next=Scan(false);
            if(next)toward=Mathf.Sign(next.transform.position.x-body.position.x);
            Release();
            if(!body||!body.simulated||body.bodyType!=RigidbodyType2D.Dynamic)return;
            body.velocity=Vector2.ClampMagnitude(body.velocity,1.45f)+new Vector2(toward*1.74f,1.91f);
            body.angularVelocity=-340*toward;
        }
        private void KillCreeper()
        {
            if(dying)return;
            if(!DestroyedSkull)Vox.At(physical,Cue.Tiny);dying=DestroyedSkull=true;
            Release();
            if(body){
                body.angularDrag=.58f;
                body.angularVelocity+=-178f*face;
            }
            collapsedAt=Time.time;
        }
        private float collapsedAt;
        private void DeathPose()
        {
            if(!body||!art||legs[0]==null||!physical)return;
            if(physical.isDisintegrated){HideRig();return;}
            float fall=Tissue.Ease(0,.43f,Time.time-collapsedAt);
            art.color=Color.Lerp(Color.white,new Color(.57f,.45f,.47f),fall);
            art.sprite=Mod.Frames[4];
            float side=art.flipX?-1:1;
            for(int i=0;i<Tendons;i++){
                float dir=(i%2==0?-side:side);
                float spread=i<2?.85f:1;
                float impulse=Mathf.Sin(29f*(Time.time-collapsedAt)+i)*(1-fall)*.03f;
                Vector2 root=new Vector2(-.061f*side,-.085f);
                var joint=root+new Vector2(dir*(.17f-.08f*fall)*spread,.065f-.101f*fall+impulse);
                var ankle=joint+new Vector2(dir*(.138f-.065f*fall)*spread,-.129f+.172f*fall);
                var end=ankle+new Vector2(-dir*.07f,.014f+impulse);
                int j=i*4;legs[j].Set(root,joint,.86f);legs[j+1].Set(joint,ankle,.82f);
                legs[j+2].Set(ankle,end,.84f);legs[j+3].Spot(joint,.75f);ankles[i].Spot(ankle,.65f);
            }
            var a=new Vector2(.05f*side,-.063f);
            for(int i=0;i<tongueCount;i++){
                float u=(i+1f)/tongueCount;
                var b=new Vector2(side*(.052f+(.24f-.152f*fall)*u),-.063f-.09f*u+.012f*Mathf.Sin(u*5));
                tongue[i].Set(a,b,.58f-.27f*u);a=b;
            }
            foreach(var f in fibres)f.Hide();
        }
        private void HideRig()
        {
            foreach(var s in legs)if(s!=null)s.Hide();
            foreach(var s in ankles)if(s!=null)s.Hide();
            foreach(var s in tongue)if(s!=null)s.Hide();
            foreach(var s in fibres)if(s!=null)s.Hide();
        }
        public void Stabbed(Stabbing wound){KillCreeper();}
        public void OnFragmentHit(float force){if(force>1)KillCreeper();}
    }
}
