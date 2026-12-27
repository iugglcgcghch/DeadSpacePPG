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
        internal float Attack { get { return Mathf.Max(flash,thrust); } }
        private void Grow() {hatch=flash=0;}
        private void RemoveShell() {Armoured=false;hatch=flash=0;}
        internal void Paint()
        {
            hatch+=Time.fixedDeltaTime;
            flash=Mathf.Max(0,flash-Time.fixedDeltaTime*3);
        }
    }
}
