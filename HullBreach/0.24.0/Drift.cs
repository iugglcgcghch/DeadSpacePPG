using UnityEngine;
namespace ShadowHitchhiker
{
    internal sealed partial class Drift
    {
        private readonly Divider parent;
        private readonly LimbBehaviour root;
        private readonly Rigidbody2D driver;
        private readonly int index;
        private readonly float size;
        private readonly Senses eyes=new Senses();
        private readonly Filament[] strands=new Filament[3];
        private readonly LimbBehaviour[] set;
        private readonly int[] first;
        private float age,rest,scan,look,run,ground,turned,lastKick,latchedAt;
        private bool over;
        private LimbBehaviour aim;
        private Roam roam;
        private int bites,bounds;
        internal Drift(Divider d,int slot,LimbBehaviour skin){
            parent=d;root=skin;driver=skin.PhysicalBehaviour.rigidbody;index=slot;
            size=d.size;
            set=new LimbBehaviour[3];first=new int[3];set[0]=root;
            string suffix=slot==1||slot==3?"Front":"";
            if(slot==1||slot==2)set[1]=d.Part("LowerArm"+suffix);
            if(slot==3||slot==4){set[1]=d.Part("LowerLeg"+suffix);set[2]=d.Part("Foot"+suffix);}
            if(slot==5){set[1]=d.mid;set[2]=d.pelvis;}
            for(int j=0;j<3;j++){
                first[j]=Sunder.Wounds(set[j]);
                strands[j]=new Filament(root.transform,root.GetComponent<SpriteRenderer>(),6,j==2?6:1,j==1?.82f:1.1f);
            }
            look=slot%2==0?1:-1;
            rest=.32f+slot*.035f;
        }
        private bool Loose(LimbBehaviour skin){
            if(!Sunder.Physical(skin))return false;
            var r=skin.PhysicalBehaviour.rigidbody;
            return !skin.Frozen&&r.simulated&&r.bodyType==RigidbodyType2D.Dynamic&&r.constraints!=RigidbodyConstraints2D.FreezeAll&&
                !skin.PhysicalBehaviour.beingHeldByGripper;
        }
        private bool Allowed(){
            if(!Loose(root))return false;
            for(int j=1;j<set.Length;j++){
                if(!Sunder.Parent(set[j],set[j-1])&&!Sunder.Parent(set[j-1],set[j]))break;
                if(!Loose(set[j]))return false;
            }
            return true;
        }
        internal void Scatter(){
            if(!Allowed())return;
            float push=(index==0?2.5f:index==5?.36f:index>2?3.23f:1.65f);
            for(int i=0;i<set.Length;i++){
                var l=set[i];
                if(!Loose(l)||i>0&&!Sunder.Parent(l,set[i-1])&&!Sunder.Parent(set[i-1],l))break;
                var r=l.PhysicalBehaviour.rigidbody;
                r.velocity=Vector2.ClampMagnitude(r.velocity,2f)+size*new Vector2(look*push,index==0?1.41f:.54f);
                r.angularVelocity=look*(index==0?-129:137);
            }
        }
        internal void Tick(){
            if(over)return;
            if(!parent||!Sunder.Physical(root)||!driver||root.PhysicalBehaviour.BurnProgress>.44f||root.PhysicalBehaviour.Temperature>193){
                Stop();return;
            }
            float dt=Time.fixedDeltaTime;
            age+=dt;
            for(int j=0;j<set.Length;j++)if(Sunder.Wounds(set[j])>first[j]){Stop();return;}
            if(age<.45f&&index!=5)Sunder.Free(parent.host,root,index<3?parent.rib:parent.pelvis);
            if(!Allowed()||root.PhysicalBehaviour.Temperature< -24f){
                if(latch)Off();return;
            }
            var held=Reflex.Held;
            if(held){
                for(int j=0;j<set.Length;j++){
                    if(!set[j]||set[j].PhysicalBehaviour!=held)continue;
                    if(latch)Off();
                    run=0;roam.Stop();Tentacles(false,false);return;
                }
            }
            if(Take(dt))return;
            bool floor=Floor();
            if(age>=scan){
                scan=age+.142f+.021f*index;
                aim=eyes.Find(driver.position,8.1f*size,parent.host,driver);
            }
            if(!Senses.Living(aim))aim=null;
            float speed=0;
            if(aim&&age>rest){
                var dest=Choose();
                if(Senses.Living(dest)){
                    Vector2 diff=((Vector2)dest.transform.position-driver.position)/size;
                    float x=diff.x*look;
                    if(x<-.087f){look*=-1;turned=age+.144f;}
                    else if(age>=turned){
                        float reach=index==0?.386f:.275f;
                        if(diff.magnitude<reach&&x>-.062f){
                            if(Grab(dest))return;
                        }else if(floor&&age>lastKick+.74f&&diff.y>-.48f&&x>-.03f&&x<(index==0?1.73f:1.02f))Pounce(diff);
                        else speed=look*(index==5?1.43f:index==0?3.05f:2.19f);
                    }
                }
            }
            if(aim||age<rest)roam.Stop();
            else if(floor){
                speed=roam.Step(root.PhysicalBehaviour,look,Vector2.up,size,driver.position.y-ground,.428f,index==0?.754f:.42f);
                if(speed!=0)look=Mathf.Sign(speed);
            }
            run=Mathf.MoveTowards(run,speed,dt*(speed==0?20.6f:10.4f));
            if(floor)Pull(dt);
            else if(index==0&&aim)HoldPose(-3f*look,dt);
            Tentacles(floor,false);
        }
        private bool Floor(){
            float span=(index==0?.364f:.483f)*size;
            int n=Physics2D.RaycastNonAlloc(driver.position,Vector2.down,eyes.ray,span);
            bool found=false;
            for(int j=0;j<n;j++){
                var h=eyes.ray[j];var r=h.rigidbody;
                if(!h.collider||h.collider.isTrigger||h.distance<=.001f||h.distance>span||h.normal.y<.61f||
                    r&&(r==driver||r.GetComponent<LimbBehaviour>()||r.GetComponent<Wild>()))continue;
                span=h.distance;ground=h.point.y;found=true;
            }
            return found;
        }
        private LimbBehaviour Choose(){
            var pick=Senses.Part(aim.Person,index==0?"Head":index<3?(index==1?"LowerLegFront":"LowerLeg"):"LowerBody");
            if(!Senses.Living(pick))pick=aim;
            return pick;
        }
        private void Pounce(Vector2 delta){
            float air=index==0?.417f:.294f;
            Vector2 aimed=delta*size/air-Physics2D.gravity*driver.gravityScale*(.5f*air);
            for(int i=0;i<set.Length;i++){
                var l=set[i];
                if(!Loose(l)||i>0&&!Sunder.Parent(l,set[i-1])&&!Sunder.Parent(set[i-1],l))break;
                var r=l.PhysicalBehaviour.rigidbody;
                r.AddForce(r.mass*Vector2.ClampMagnitude(aimed-r.velocity,8.8f*size),ForceMode2D.Impulse);
            }
            lastKick=age;bounds++;
        }
        private void Pull(float dt){
            float pulse=.5f+.5f*Mathf.Sin(age*17.2f+index*1.7f);
            float dx=run*size*(.62f+pulse*.962f)-driver.velocity.x;
            float height=driver.position.y-ground;
            var pressure=(size*(index==0?.198f:.172f)-height)*114f-driver.velocity.y*12;
            if(age>lastKick+.14f){
                var accel=new Vector2(dx*(index==0?15:29),Mathf.Clamp(pressure,-11,11));
                driver.AddForce(Vector2.ClampMagnitude(accel,49f*size)*driver.mass);
            }
            float desired=index==0?(look*Mathf.Sign(root.transform.lossyScale.x)<0?180:0):look*79;
            if(index==0){
                var local=root.transform.localScale;
                if(Mathf.Sign(root.transform.lossyScale.x)!=look){
                    local.x*=-1;root.transform.localScale=local;
                }
                desired=look*(-7+14*pulse);
            }
            float delta=Mathf.DeltaAngle(driver.rotation,desired);
            driver.AddTorque(driver.inertia*Mathf.Clamp(delta*7.2f-driver.angularVelocity*.52f,-179,179));
            if(Loose(set[1])&&(Sunder.Parent(set[1],root)||Sunder.Parent(root,set[1]))){
                var body=set[1].PhysicalBehaviour.rigidbody;
                body.AddForce(Vector2.right*(dx*body.mass*10));
                body.AddTorque(body.inertia*(pulse-.5f)*154f*look);
            }
        }
        private void Tentacles(bool floor,bool bitten){
            if(!root||!driver)return;
            float tension=Tissue.Ease(0,.27f,age);
            for(int i=0;i<strands.Length;i++){
                float phase=age*(6.3f+Mathf.Abs(run)*3.1f)+i*2.08f;
                var anchor=new Vector2(0,index==0?-.122f:.137f);
                if(index==0&&bitten&&hold){
                    var local=hold.transform;
                    float cinch=Tissue.Ease(1.04f,1.42f,age-latchedAt);
                    float side=i==1?-1f:1f;
                    float swing=.014f*Mathf.Sin(phase*.53f);
                    float x=side*(i==2?.05f:.113f);
                    float y=Mathf.Lerp(.145f,i==2?-.147f:-.056f,cinch)+swing;
                    Vector2 seat=root.transform.InverseTransformPoint(local.TransformPoint(x,y,0));
                    Vector2 edge=root.transform.InverseTransformPoint(local.TransformPoint(side*(.151f+swing),.137f,0));
                    Vector2 start=anchor+new Vector2(side*.045f,0);
                    strands[i].Hang(start,start+new Vector2(side*.097f,-.051f),edge,seat,.457f);
                    continue;
                }
                float ux=(i-1)*.232f+.12f*Mathf.Cos(phase);
                float uy=floor?Mathf.Max((ground-driver.position.y)/size,-.43f)+.122f*Mathf.Max(0,Mathf.Sin(phase)):
                    (bitten?.116f:-.19f)+.151f*Mathf.Sin(phase);
                var to=(Vector2)root.transform.InverseTransformPoint(driver.position+size*new Vector2(ux,uy));
                Vector2 end=Vector2.Lerp(anchor,to,tension);
                var c=Vector2.Lerp(anchor,end,.29f)+new Vector2(.105f*Mathf.Sin(phase),.113f)*tension;
                var b=Vector2.Lerp(anchor,end,.62f)+new Vector2(.162f*Mathf.Cos(phase),-.072f)*tension;
                strands[i].Hang(anchor,c,b,end,.401f*tension);
            }
        }
    }
}
