using UnityEngine;
namespace ShadowHitchhiker
{
    internal interface IPlasmaSurface
    {
        void Shot(Shot entry);
    }

    public sealed partial class PlasmaCutter
    {
        private readonly RaycastHit2D[] rays=new RaycastHit2D[96];
        private readonly Rigidbody2D[] struck=new Rigidbody2D[4];
        private int impacts;
        private static readonly int[] path={0,1,-1};
        private Vector2 Origin(int lane){
            return transform.TransformPoint(new Vector3(.031f,Axis+path[lane]*.133f,0));
        }
        private bool Trace(int lane,PersonBehaviour user,Vector2 direction,Rigidbody2D skip,out RaycastHit2D hit){
            hit=default(RaycastHit2D);
            float distance=32f;
            int length=Physics2D.RaycastNonAlloc(Origin(lane),direction,rays,distance);
            for(int j=0;j<length;j++){
                var q=rays[j];var c=q.collider;
                if(!c||c.isTrigger||q.distance>distance)continue;
                var r=q.rigidbody;
                if(r==body||skip&&r==skip)continue;
                if(user&&r){
                    var l=r.GetComponent<LimbBehaviour>();
                    if(l&&l.Person==user)continue;
                }
                distance=q.distance;hit=q;
            }
            return hit.collider!=null;
        }
        private bool Impact(RaycastHit2D hit,Vector2 direction){
            var r=hit.rigidbody;
            if(!r)return false;
            for(int j=0;j<impacts;j++)if(struck[j]==r)return false;
            if(impacts>=struck.Length)return false;
            struck[impacts++]=r;
            var limb=r.GetComponent<LimbBehaviour>();
            bool soft=limb&&!limb.ImmuneToDamage&&!limb.IsAndroid;
            var p=hit.point;
            float power=Horizontal?52:34;
            Vector2 normal=hit.normal.sqrMagnitude>.01f?hit.normal:-direction;
            var mark=new Shot(normal,p,power,false,trace);
            var receivers=r.GetComponents<IPlasmaSurface>();
            for(int i=0;i<receivers.Length;i++)receivers[i].Shot(mark);
            if(!r)return soft;
            var material=r.GetComponent<PhysicalBehaviour>();
            if(material)material.Shot(mark);
            if(limb){
                if(limb.CirculationBehaviour)limb.CirculationBehaviour.Shot(mark);
                limb.Shot(mark);
            }
            else if(r){
                var fragile=r.GetComponent<DestroyableBehaviour>();
                var machine=r.GetComponent<DamagableMachineryBehaviour>();
                var charge=r.GetComponent<ExplosiveBehaviour>();
                if(fragile)fragile.Shot(mark);
                if(machine)machine.Shot(mark);
                if(charge)charge.Shot(mark);
            }
            if(!r)return soft;
            if(soft&&limb&&!limb.IsDismembered&&limb.Joint&&limb.Joint.enabled&&
             (limb.RoughClassification==LimbBehaviour.BodyPart.Arms||limb.RoughClassification==LimbBehaviour.BodyPart.Legs))
                limb.Slice();
            if(r.bodyType==RigidbodyType2D.Dynamic){
                float impulse=Mathf.Min(.255f,r.mass*1.78f);
                r.AddForceAtPosition(direction*impulse,p,ForceMode2D.Impulse);
            }
            return soft;
        }
        private void Cut(PersonBehaviour user,Vector2 direction){
            HideDots();
            impacts=0;
            int count=Horizontal?1:3;
            for(int k=0;k<3;k++){
                active[k]=k<count;contact[k]=false;lines[k].enabled=flares[k].enabled=false;
                if(!active[k])continue;
                RaycastHit2D hit;
                Vector2 start=Origin(k);
                Vector2 last=start+direction*32f;
                if(Trace(k,user,direction,null,out hit)){
                    contact[k]=true;last=hit.point;
                    var first=hit.rigidbody;
                    if(Impact(hit,direction)&&Horizontal){
                        RaycastHit2D beyond;
                        if(Trace(k,user,direction,first,out beyond)){
                            last=beyond.point;Impact(beyond,direction);
                        }
                    }
                }
                to[k]=last;
            }
            for(int i=0;i<impacts;i++)struck[i]=null;
            Paint(0);
        }
        private readonly Vector2[] to=new Vector2[3];
        private readonly SpriteRenderer[] points=new SpriteRenderer[3],lines=new SpriteRenderer[3],flares=new SpriteRenderer[3];
        private readonly bool[] active=new bool[3],contact=new bool[3];
        private SpriteRenderer burst;
        private SpriteRenderer Visual(Sprite s,string title,int order){
            var sr=Tissue.Layer(transform,s,skin,order,title);
            sr.sortingLayerName="Foreground";sr.sortingOrder=order;
            return sr;
        }
        private void BuildLight(){
            for(int j=0;j<3;j++){
                points[j]=Visual(spot,"Aiming dot",22);
                lines[j]=Visual(flux,"Cut",21);
                flares[j]=Visual(spot,"Contact",23);
            }
            burst=Visual(spot,"Emitter flash",24);
        }
        private void HideDots(){
            for(int j=0;j<3;j++)if(points[j])points[j].enabled=false;
        }
        private void ClearLight(){
            HideDots();
            if(burst)burst.enabled=false;
            for(int j=0;j<3;j++){
                if(lines[j])lines[j].enabled=false;
                if(flares[j])flares[j].enabled=false;
            }
        }
        private void Light(SpriteRenderer pic,Vector2 where,float width,float opacity){
            pic.transform.position=where;
            pic.transform.localScale=new Vector3(width,width,1);
            pic.color=new Color(1,1,1,opacity);
            pic.enabled=true;
        }
        private void Paint(float dt){
            if(!Ready){ClearLight();return;}
            bool prior=glare>0;
            glare=Mathf.Max(0,glare-dt);
            if(glare<=0){
                if(prior)ClearLight();
                if(SightOff||Time.time<nextSight||Mathf.Abs((Horizontal?1f:0f)-slide)>.03f)return;
                nextSight=Time.time+.046f;
                var who=Holder();
                for(int i=0;i<3;i++){
                    RaycastHit2D hit;
                    bool allow=i==0||!Horizontal;
                    if(allow&&Trace(i,who,Forward,null,out hit)&&hit.distance>.29f)
                        Light(points[i],hit.point-Forward*.011f,.73f,.9f);
                    else points[i].enabled=false;
                }
                return;
            }
            float f=glare/.14f;
            var kick=transform.TransformVector(tines.transform.localPosition);
            Light(burst,Muzzle+(Vector2)kick,.64f+3.07f*f,Mathf.Min(1,f*1.2f));
            for(int k=0;k<3;k++){
                if(!active[k])continue;
                var a=new Vector3(.327f,Axis+path[k]*.133f,0)+tines.transform.localPosition;
                var b=transform.InverseTransformPoint(to[k]);
                if(b.x<a.x+.001f){lines[k].enabled=false;a=b;}
                a.z=b.z=0;
                var dir=b-a;float span=dir.magnitude;
                if(span>.001f){
                    var sr=lines[k];
                    sr.transform.localPosition=(a+b)*.5f;
                    sr.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                    sr.transform.localScale=new Vector3(span/flux.bounds.size.x,(Horizontal?1.38f:.69f)*(.29f+.71f*f),1);
                    sr.color=new Color(1,1,1,Mathf.Sqrt(f));sr.enabled=true;
                }
                if(contact[k])Light(flares[k],to[k],1.2f+2.1f*f,f);
            }
        }
    }
}
