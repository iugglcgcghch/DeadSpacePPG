using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Brute
    {
        private enum Mode{Idle,Brace,Rush,Recover,Windup,Smash,Rear}
        private readonly Grip[] feet={new Grip(),new Grip(),new Grip(),new Grip()};
        private float age,beat,wait,pivot,passLine,velocity,contactAfter,retreat;
        private int club,charges,blows,stops,pounds,turns;
        private Mode mode;
        private LimbBehaviour prey;
        private bool grounded;
        private float Run{get{return face*rb.velocity.x/Size;}}
        private void Begin(Mode next){
            mode=next;beat=0;
            if(next==Mode.Rush){charges++;Vox.At(phys,Cue.Brute);}
            if(next==Mode.Smash){pounds++;Vox.At(phys,Cue.Maul);}
        }
        private void Rest(float delay){
            Begin(Mode.Recover);wait=delay;
        }
        private void FixedUpdate(){
            if(!ready||dead||!rb||!phys)return;
            if(Overheated()||phys.isDisintegrated){Expire();return;}
            for(int i=0;i<4;i++)if(Alive(i)&&!Good(i))Sever(i);
            if(dead)return;
            if(HeldBack()||phys.Temperature< -26f){
                if(mode!=Mode.Idle)Begin(Mode.Idle);
                for(int j=0;j<4;j++)feet[j].Open();
                return;
            }
            float dt=Time.fixedDeltaTime;
            age+=dt;beat+=dt;
            flinch=Mathf.MoveTowards(flinch,0,dt*3.4f);
            grounded=AttachSurface(false,false,1.726f)&&normal.y>.61f;
            if(!grounded){
                if(mode!=Mode.Recover)Rest(.32f);
                planted=0;
                for(int j=0;j<4;j++)feet[j].Open();
                return;
            }
            if(age>=scan){
                scan=age+.125f;
                prey=eyes.Find(rb.position+Vector2.up*.14f*Size,13.25f*Size,null,rb);
            }
            bool seeing=Senses.Living(prey);
            sounds.Idle(phys,!seeing&&mode==Mode.Idle&&!roam.Walking,Cue.Low,Cue.Heave);
            Vector2 delta=seeing?(prey.PhysicalBehaviour.rigidbody.position-rb.position)/Size:Vector2.zero;
            float dx=delta.x*face;
            bool front=seeing&&dx>.16f;
            float speed=0;
            if(mode==Mode.Recover&&beat>wait)Begin(Mode.Idle);
            if(mode==Mode.Rush){
                if(beat>2.33f||rb.position.x*face>=passLine||beat>.26f&&Run<.57f){stops++;Rest(.91f);}
                else speed=6.48f*face;
            }
            if(mode!=Mode.Rush&&mode!=Mode.Recover){
                if(!front||Mathf.Abs(delta.y)>4f){
                    if(mode!=Mode.Idle)Begin(Mode.Idle);
                    if(seeing&&dx<-.16f&&age>pivot&&Reverse()){
                        turns++;pivot=age+.40f;Rest(.29f);
                    }
                }else if(mode==Mode.Brace){
                    if(beat>=.58f){passLine=rb.position.x*face+(dx+1.325f)*Size;Begin(Mode.Rush);}
                }else if(mode==Mode.Windup){
                    if(beat>=.465f)Begin(Mode.Smash);
                }else if(mode==Mode.Smash){
                    if(beat>=.43f)Rest(.74f);
                }else if(mode==Mode.Rear){
                    if(beat>=.71f){
                        ThrowAt(prey.PhysicalBehaviour.rigidbody);
                        Rest(1.87f);
                    }
                }else if(dx<2.24f&&Mathf.Abs(delta.y)<1.95f){
                    club=Good(0)?0:1;
                    if(Good(club))Begin(Mode.Windup);
                }else if(Broken!=0&&dx<11.5f)Begin(Mode.Rear);
                else if(dx>3.68f&&dx<11.74f&&Mathf.Abs(delta.y)<1.82f)Begin(Mode.Brace);
                else speed=face*(Broken==0?1.68f:.88f);
            }
            float walk=Stroll(!seeing&&mode==Mode.Idle&&Broken==0,1.59f,.69f);
            if(walk*face<0){
                if(age>=pivot&&Reverse()){pivot=age+.38f;velocity=0;}
            }else if(!seeing&&mode==Mode.Idle)speed=walk;
            velocity=Mathf.MoveTowards(velocity,speed,dt*(mode==Mode.Rush?28f:20f));
            if(mode!=Mode.Rush)velocity=Mathf.Clamp(velocity,-2.12f,2.12f);
            float curl=mode==Mode.Brace||mode==Mode.Rush?1:0;
            guard=Mathf.MoveTowards(guard,curl,dt*4.2f);
            alarm=Mathf.MoveTowards(alarm,(mode==Mode.Rear||mode==Mode.Windup)?1:0,dt*4f);
            jawDrop=Mathf.MoveTowards(jawDrop,(mode==Mode.Rear||mode==Mode.Smash||mode==Mode.Brace)?1:0,dt*5.1f);
            Paint();Tread(velocity);
            retreat=Mathf.Max(Run,retreat-dt*11);
        }
        private Vector2 Swing(){
            float pull=mode==Mode.Windup?Mathf.SmoothStep(0,1,beat/.414f):1f;
            var cock=Vector2.Lerp(new Vector2(toes[club],-1.27f),new Vector2(.825f,1.57f),pull);
            if(mode==Mode.Smash){
                float t=Mathf.Clamp01(beat/.268f);
                float a=Mathf.Lerp(1.25f,-.828f,t);
                cock=Vector2.Lerp(cock,sockets[club]+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*1.89f,Mathf.Clamp01(beat/.061f));
            }
            return transform.TransformPoint(Local(cock.x,cock.y));
        }
        private void Tread(float speed){
            BeginWalk(speed,mode==Mode.Rush?1.53f:1.18f);
            bool moving=Mathf.Abs(speed)>.2f;
            float h=1.44f-(Broken!=0?.225f:0)-guard*.184f-flinch*.085f+alarm*.066f;
            float lean=-4.6f*guard+alarm*4.65f+(moving?3.65f*Mathf.Sin(stride*6.28319f):0);
            for(int i=0;i<4;i++){
                if(!Good(i)){feet[i].Open();continue;}
                var upper=bones[i*2];var lower=bones[i*2+1];
                bool hit=i==club&&(mode==Mode.Smash||mode==Mode.Windup);
                Vector2 end,start=Socket(i),elbow;
                if(hit){feet[i].Open();end=Swing();}
                else{
                    var sole=StepOn(feet[i],toes[i]*face,(i==0||i==3)?0:.5f,speed,
                        mode==Mode.Rush?.512f:.34f,i<2?.291f:.199f,1.51f);
                    end=(Vector2)transform.TransformPoint(sole)+normal*(lower.pad*Size*.988f);
                }
                Solve(i,start,ref end,out elbow);
                float amount=hit?1.36f:1;
                Vector2 swing=forward*speed*Size;
                upper.Effort(start,elbow,swing*.78f,amount,true);
                lower.Effort(elbow,end,feet[i].planted?Vector2.zero:swing*1.19f,amount,true);
            }
            float strideHeight=moving?Mathf.Cos(stride*12.56637f)*.044f:.017f*Mathf.Sin(3.45f*age);
            PullFrom(speed,h+strideHeight,lean*face,feet);
            if(!moving&&planted>1){
                var baseBody=floor.attachedRigidbody;
                Vector2 difference=rb.velocity-(baseBody?baseBody.GetPointVelocity(rb.position):Vector2.zero);
                rb.AddForce(-forward*Mathf.Clamp(Vector2.Dot(difference,forward)*24f,-4.5f,4.5f)*rb.mass);
            }
        }
        private void OnCollisionEnter2D(Collision2D c){Contact(c,-1);}
        private void OnCollisionStay2D(Collision2D c){Contact(c,-1);}
        internal void Contact(Collision2D c,int id){
            if(!ready||dead||HeldBack()||!grounded||age<contactAfter||c.contactCount==0)return;
            bool smash=mode==Mode.Smash&&id/2==club&&id>=0;
            bool charge=mode==Mode.Rush&&Mathf.Max(retreat,Run)>.84f;
            if(!charge&&!smash)return;
            var body=c.rigidbody;
            if(Owns(body))return;
            var ct=c.GetContact(0);
            if((ct.point.x-rb.position.x)*face<.32f*Size)return;
            if(!body||body.bodyType!=RigidbodyType2D.Dynamic||body.constraints==RigidbodyConstraints2D.FreezeAll){
                if(charge&&Mathf.Abs(ct.normal.x)>.58f){stops++;flinch=1;Rest(1.08f);}
                return;
            }
            var limb=body.GetComponent<LimbBehaviour>();
            if(!Senses.Living(limb)||limb.ImmuneToDamage||limb.Frozen)return;
            float force=smash?1:Mathf.Clamp01(.26f+Mathf.Max(retreat,Run)/7);
            contactAfter=age+.49f;blows++;
            limb.Damage(force*(smash?136:109));
            limb.Person.AddPain(.71f);
            if(limb.SkinMaterialHandler)limb.SkinMaterialHandler.AddDamagePoint(DamageType.Blunt,ct.point,5.24f*force);
            if(force>.75f&&!limb.Broken)limb.BreakBone();
            Vector2 toss=new Vector2(face*(smash?6.6f:9.6f),smash?-3.4f:2.84f);
            foreach(var l in limb.Person.Limbs)if(Senses.Solid(l)&&!l.ImmuneToDamage&&!l.Frozen){
                var r=l.PhysicalBehaviour.rigidbody;
                if(r.bodyType==RigidbodyType2D.Dynamic)r.AddForce(r.mass*toss*force*(limb==l?1:.69f),ForceMode2D.Impulse);
            }
            if(charge){rb.velocity*=.5f;Rest(1.04f);}
        }
    }
}
