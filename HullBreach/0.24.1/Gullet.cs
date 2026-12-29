using UnityEngine;
namespace ShadowHitchhiker
{
    public abstract partial class Caustic
    {
        private LimbBehaviour held,grip;
        private int grips,streams,globs;
        private void Begin(int kind){
            chosen=target;attacking=true;mode=kind;
            Vox.At(head,kind==1?Cue.Spitter:Cue.Puker);
            clock=0;shots=0;locked=false;aim=Pos(target);
            discharge=kind==3?.572f:.677f;
        }
        private void Cancel(){
            Shut(0);attacking=locked=false;clock=0;chosen=held=grip=null;
            readyAt=age+(mode==3?1.54f:mode==2?.825f:1.254f);
        }
        private void Act(float distance){
            if(!Mouth||Leaked||!Senses.Living(chosen)||!Link||!target||chosen.Person!=target.Person||
                (Pos(chosen).x-Pos(pelvis).x)*rig.Facing<-.12f*size){Cancel();return;}
            clock+=Time.fixedDeltaTime;
            if(mode==3){
                if(distance>2.781f||clock<.54f&&!eyes.Sight(Pos(head),Pos(chosen),host,chosen.Person,null)){Cancel();return;}
                if(clock>.248f&&clock<1.282f)Restrain();
                else if(clock>=1.282f)held=grip=null;
                Vector2 lead=held?Pos(held):Pos(chosen);
                aim=Vector2.MoveTowards(aim,lead,Time.fixedDeltaTime*2.39f*size);
            }else if(!locked){
                if(target!=chosen||!eyes.Sight(Pos(head),Pos(chosen),host,chosen.Person,null)){Cancel();return;}
                aim=Pos(chosen);
                if(clock>.411f)locked=true;
            }
            if(mode==3)Spray();
            else if(clock>=discharge&&shots==0){
                var local=head.transform.InverseTransformPoint(aim);
                if(local.x<.01f||local.x<Mathf.Abs(local.y)*.21f){
                    if(clock>discharge+.46f)Cancel();
                    return;
                }
                Emit();shots++;
            }
            if(clock>(mode==3?1.306f:.752f))Cancel();
        }
        private void Emit(){
            var origin=head.PhysicalBehaviour.rigidbody;
            Face(aim);
            Vector2 tip=head.transform.TransformPoint(.117f*profile,-(bulk?.142f:.086f),0);
            Vector2 dir=(aim-tip).normalized;
            if(!eyes.Path(Pos(head),tip,host,chosen.Person,null))tip=Pos(head);
            float travel=Mathf.Max(.049f,Vector2.Distance(tip,aim)/(mode==2?6.221f:9.58f));
            Vector2 speed=(aim-tip)/travel-Physics2D.gravity*(.305f*travel);
            Sprite image=mode==1?sour:resin;
            float strength=mode==1?32.5f:8.25f;
            Volley.Launch(head.GetComponent<SpriteRenderer>(),image,origin,host,salvo,tip,speed,(mode==1?.978f:1.14f)*size,strength,mode);
            globs++;Vox.At(head,mode==1?Cue.Acid:Cue.Bile);
            origin.AddForce(-dir*origin.mass*1.44f,ForceMode2D.Impulse);
        }
        private void Restrain(){
            if(grip&&(!Arm(grip==hand)||!Senses.Living(held)||Vector2.Distance(Pos(held),Pos(grip))>size*.635f)){
                grip=held=null;
            }
            if(!grip&&clock<.82f){
                float shortest=.16f*size;
                for(int j=0;j<2;j++){
                    if(!Arm(j==0))continue;
                    var wrist=j==0?hand:other;
                    var p=(Vector2)wrist.transform.TransformPoint(0,-.151f,0);
                    foreach(var skin in chosen.Person.Limbs){
                        if(!Senses.Living(skin)||!skin.Collider)continue;
                        float d=Vector2.Distance(skin.Collider.ClosestPoint(p),p);
                        if(d>=shortest)continue;
                        shortest=d;grip=wrist;held=skin;
                    }
                }
                if(grip)grips++;
            }
            if(!grip||!held)return;
            var a=grip.PhysicalBehaviour.rigidbody;
            var b=held.PhysicalBehaviour.rigidbody;
            var contact=(Vector2)grip.transform.TransformPoint(0,-.124f,0);
            Vector2 force=Vector2.ClampMagnitude((contact-b.position)*125f+(a.velocity-b.velocity)*10f,35f)*Mathf.Min(a.mass,b.mass);
            b.AddForce(force);a.AddForceAtPosition(-force,contact);
        }
    }
}
