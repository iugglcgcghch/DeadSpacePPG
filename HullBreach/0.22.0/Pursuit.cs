using UnityEngine;

namespace ShadowHitchhiker
{
    internal sealed partial class Hunter
    {
        private enum Mode{Watch,Raise,Rake,Recover}
        private Mode mode;
        private LimbBehaviour prey;
        private readonly Grip[] feet={new Grip(),new Grip()};
        private int club,swings,contacts,turns;
        private bool grounded,struck,chilled;
        private float impactSpeed;
        private float beat,rest,speed,turnAgain,aimHeight;
        private readonly Grip[] braces={new Grip(),new Grip()};
        private bool usingArms;
        private readonly ContactPoint2D[] bracing=new ContactPoint2D[14];
        private bool SurfaceContact(Rigidbody2D part)
        {
            if(!part)return false;
            int n=part.GetContacts(bracing);
            for(int i=0;i<n;i++){
                var c=bracing[i];
                if(!c.enabled||Vector2.Dot(c.normal,normal)<.49f)continue;
                var other=c.rigidbody==part?c.otherRigidbody:c.rigidbody;
                if(!other||other==floor.attachedRigidbody)return true;
            }
            return false;
        }
        private void Brace(int pair)
        {
            int index=pair*2;
            var g=braces[pair];
            float padX=pair==0?.663f:.979f;
            Vector2 local=StepOn(g,padX*face,pair*.5f,speed,.333f,.336f,1.05f);
            Vector2 point=(Vector2)transform.TransformPoint(local)+normal*(.079f*Size);
            Vector2 start=Socket(index);
            Vector2 delta=point-start;
            var axis=delta.sqrMagnitude>.00001f?delta.normalized:Vector2.down;
            float a=span[0]*Size,b=span[1]*Size;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(b-a)+.02f*Size,b+a-.008f*Size);
            float along=(a*a-b*b+d*d)/(2*d);
            Vector2 bent=new Vector2(-axis.y,axis.x)*face;
            Vector2 elbow=start+axis*along+bent*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
            Vector2 v=forward*(speed*Size);
            parts[index].Aim(Brute.Angle(start,elbow),start,v*.49f,1.08f);
            parts[index+1].Aim(Brute.Angle(elbow,point)+face*9.85f,elbow,g.planted?Vector2.zero:v*1.16f,1.12f);
            if(g.planted&&!SurfaceContact(parts[index+1].Body)){
                g.planted=false;
                planted--;
            }
        }

        private void OpenGrips(){foreach(var g in feet)g.Open();foreach(var g in braces)g.Open();planted=0;}
        private void Change(Mode m){mode=m;beat=0;}
        private void Rest(float seconds){Change(Mode.Recover);rest=seconds;}
        private int CountLegs(){return (Pair(2)?1:0)+(Pair(3)?1:0);}
        private void FixedUpdate(){
            if(!ready||!phys||!rb||dead)return;
            if(phys.isDisintegrated||phys.Temperature>500||phys.BurnProgress>.89f){BurnOut();return;}
            Inspect();
            bool cold=phys.Temperature< -25f;
            if(cold!=chilled){
                chilled=cold;
                art.color=chilled?new Color(.51f,.904f,1.46f):Color.white;
                foreach(var part in parts)if(part)part.Chill(chilled);
            }
            if(HeldBack()||chilled){
                speed=0;prey=null;OpenGrips();Rest(.35f);return;
            }
            float dt=Time.fixedDeltaTime;
            age+=dt;beat+=dt;stun-=dt;
            shock=Mathf.MoveTowards(shock,0,3.7f*dt);
            Regenerate(dt);
            grounded=AttachSurface(false,false,1.735f)&&normal.y>.65f;
            if(!grounded){OpenGrips();speed=0;Rest(.29f);return;}
            int legs=CountLegs();
            if(age>=scan){
                scan=age+.131f;
                prey=Strong(8)?eyes.Find(rb.position,15.74f*Size,null,rb):null;
            }
            bool target=Strong(8)&&Senses.Living(prey);
            sounds.Idle(phys,!target&&Strong(8)&&Missing==0&&stun<=0&&!roam.Walking,Cue.Heave,Cue.Howl);
            Vector2 delta=target?(prey.PhysicalBehaviour.rigidbody.position-rb.position)/Size:Vector2.zero;
            float dx=face*delta.x;
            bool low=legs==0;
            if(low!=usingArms){OpenGrips();usingArms=low;speed=0;Rest(.22f);}
            bool active=(legs>0||(Pair(0)||Pair(1))&&SupportGap<.823f*Size)&&stun<=0&&age>.372f;
            float want=0;
            if(mode==Mode.Recover&&beat>=rest)Change(Mode.Watch);
            if(mode==Mode.Rake&&struck){
                if(beat>.39f)Rest(.749f);
            }else if(!active||!target||dx<.071f||Mathf.Abs(delta.y)>2.25f){
                if(mode==Mode.Raise||mode==Mode.Rake)Rest(.31f);
                if(active&&target&&dx<-.114f&&age>=turnAgain&&TurnAround()){
                    turns++;speed=0;turnAgain=age+.54f;Rest(.29f);
                }
            }else if(mode==Mode.Raise||mode==Mode.Rake){
                if(!Pair(club)||!eyes.Sight(rb.position,prey.transform.position,null,prey.Person,rb))Rest(.36f);
                else if(mode==Mode.Raise&&beat>=.438f){
                    aimHeight=Mathf.Clamp(delta.y*.63f,-.71f,.55f);
                    swings++;struck=false;Change(Mode.Rake);Vox.At(phys,Cue.Hunter);
                }else if(mode==Mode.Rake){
                    want=face*(beat<.19f&&dx>.988f?.737f:0);
                    if(beat>.471f)Rest(.674f);
                }
            }else if(mode==Mode.Watch){
                bool armed=Pair(0)||Pair(1);
                club=(swings%2==0&&Pair(1)||!Pair(0))?1:0;
                float reach=low?(club==1?1.19f:.91f):club==1?1.46f:1.15f;
                if(armed&&dx<reach&&Mathf.Abs(delta.y)<1.39f){
                    Change(Mode.Raise);
                }else if(dx>(low?.84f:1.14f))want=face*(low?.844f:legs<2?.68f:dx>4.8f?1.71f:1.27f);
            }
            float patrol=Stroll(!target&&active&&Strong(8)&&Missing==0&&mode==Mode.Watch,1.08f,.75f);
            if(patrol*face<0){
                if(age>=turnAgain&&TurnAround()){turnAgain=age+.48f;speed=0;}
            }else if(!target&&mode==Mode.Watch)want=patrol;
            speed=Mathf.MoveTowards(speed,want,dt*9.1f);
            Stride(legs);
        }
        private void Stride(int legs){
            BeginWalk(speed,1.06f);
            bool walking=Mathf.Abs(speed)>.075f;
            float phase=stride*6.283185f;
            float h=legs>1?1.486f:1.032f;
            h+=(walking?.049f*Mathf.Cos(phase*2):.019f*Mathf.Cos(age*3.75f))-.091f*shock;
            float lean=(legs>1?-11.4f:-20f)+(mode==Mode.Raise?6.2f:mode==Mode.Rake?-8.71f:0);
            float sway=Mathf.Sin(phase)*(walking?5.6f:1.85f);
            for(int j=0;j<2;j++){
                int id=4+j*2;
                if(!Pair(j+2)){feet[j].Open();Relax(id);continue;}
                float offset=legs>1?(j==0?-.232f:.24f):.01f;
                float lift=legs>1?.211f:.071f;
                Vector2 local=StepOn(feet[j],offset*face,j*.5f,speed,.33f,lift,1.58f);
                Vector2 toe=(Vector2)transform.TransformPoint(local)+normal*(.088f*Size);
                var hip=Socket(id);
                Vector2 knee=Knee(hip,toe);
                var swing=forward*(speed*Size);
                parts[id].Aim(Brute.Angle(hip,knee),hip,swing*.66f,1.06f);
                parts[id+1].Aim(Brute.Angle(knee,toe),knee,feet[j].planted?Vector2.zero:swing*1.12f,1.06f);
            }
            if(legs>0){
                PullFrom(speed,h,lean*face,feet);
                if(!walking&&planted>0){
                    float diff=Vector2.Dot(rb.velocity,forward);
                    if(floor&&floor.attachedRigidbody)diff-=Vector2.Dot(floor.attachedRigidbody.GetPointVelocity(rb.position),forward);
                    rb.AddForce(-forward*Mathf.Clamp(diff*24f,-5.8f,5.8f)*rb.mass);
                }
            }
            if(parts[8])parts[8].Aim(rb.rotation+face*(-8f-14*shock+3.1f*Mathf.Sin(age*3.6f)),Socket(8),rb.velocity,.98f);
            for(int j=0;j<2;j++){
                int root=j*2;
                if(!Pair(j)){braces[j].Open();Relax(root);continue;}
                float breath=2.17f*Mathf.Sin(age*3.49f+j);
                float upper=j==0?128f-sway+breath:149f+sway-breath;
                float lower=j==0?47f-.47f*sway-breath:63f+.53f*sway+breath;
                bool air=j==club&&(mode==Mode.Raise||mode==Mode.Rake);
                if(air){
                    float t=mode==Mode.Raise?Tissue.Ease(0,.376f,beat):1;
                    upper=Mathf.LerpAngle(upper,178f,t);
                    lower=Mathf.LerpAngle(lower,136f,t);
                    if(mode==Mode.Rake){
                        float r=Tissue.Ease(0,.316f,beat);
                        upper=Mathf.Lerp(178,48+aimHeight*19,r);
                        lower=Mathf.Lerp(136,-4+aimHeight*29,r);
                    }
                }
                if(legs==0){
                    if(!air&&SupportGap<.861f*Size){Brace(j);continue;}
                    braces[j].Open();
                    if(!air){upper=j==0?54:66;lower=j==0?40:53;}
                }
                Vector2 start=Socket(root);
                var a=rb.rotation+face*upper;
                var end=start+(Vector2)(Quaternion.Euler(0,0,a)*Vector2.down)*(span[0]*Size);
                parts[root].Aim(a,start,rb.velocity,air?1.65f:.95f);
                parts[root+1].Aim(rb.rotation+face*lower,end,rb.velocity,air?1.67f:.961f);
            }
            if(legs==0&&planted>0)PullFrom(speed,.531f,-face*13f,braces);
        }
        private void Relax(int id){
            for(int j=id;j<=id+1;j++)if(parts[j]){
                parts[j].Aim(Folded(j),Socket(j),rb.velocity,.715f);
            }
        }
        private Vector2 Knee(Vector2 a,Vector2 b){
            Vector2 delta=b-a;
            var axis=delta.sqrMagnitude<.000001f?Vector2.down:delta.normalized;
            float u=span[2]*Size,v=span[3]*Size;
            float d=Mathf.Clamp(delta.magnitude,Mathf.Abs(v-u)+.015f*Size,v+u-.008f*Size);
            float along=(u*u-v*v+d*d)/(2*d);
            float across=Mathf.Sqrt(Mathf.Max(.00001f,u*u-along*along));
            return a+axis*along+new Vector2(-axis.y,axis.x)*across*face;
        }
        internal void Contact(Collision2D c,int id){
            if(!ready||dead||struck||beat<.052f||mode!=Mode.Rake||id!=club*2+1||!grounded||HeldBack()||c.contactCount==0)return;
            var body=c.rigidbody;
            if(!body||body.bodyType!=RigidbodyType2D.Dynamic||body.constraints==RigidbodyConstraints2D.FreezeAll)return;
            var limb=body.GetComponent<LimbBehaviour>();
            if(!Senses.Living(limb)||limb.ImmuneToDamage||limb.Frozen)return;
            Vector2 p=c.GetContact(0).point;
            if((p.x-rb.position.x)*face<.077f*Size)return;
            float force=Mathf.Clamp01(.33f+c.relativeVelocity.magnitude/8.93f);
            float power=Mathf.Lerp(56,151,force);
            if(!Sunder.Hurt(limb,p,new Vector2(face*.87f,-.59f),power,4.52f))return;
            if(force>.67f&&limb.Joint&&limb.Joint.enabled)limb.Slice();
            impactSpeed=c.relativeVelocity.magnitude;contacts++;struck=true;
        }
    }
}
