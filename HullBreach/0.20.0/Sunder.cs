using UnityEngine;
namespace ShadowHitchhiker
{
    internal static class Sunder
    {
        internal static Sprite Bud,Tip,Vein;
        internal static void Load()
        {
            Bud=ModAPI.LoadSprite("art-bud.png",3.25f,true);
            Vein=ModAPI.LoadSprite("art-vein.png",3.33f,true);
            Tip=ModAPI.LoadSprite("art-thorn.png",3.51f,true);

        }
        internal static void Kill(PersonBehaviour person){
            var brain=Senses.Part(person,"Head");
            if(brain)brain.Health=0;
            person.Braindead=true;
        }
        internal static bool Physical(LimbBehaviour l)
        {
            return l&&l.isActiveAndEnabled&&l.PhysicalBehaviour&&!l.PhysicalBehaviour.isDisintegrated&&
                l.PhysicalBehaviour.rigidbody&&l.PhysicalBehaviour.rigidbody.simulated;
        }
        internal static bool Parent(LimbBehaviour l,LimbBehaviour parent)
        {
            return Physical(l)&&Physical(parent)&&l.Joint&&l.Joint.enabled&&l.Joint.connectedBody==parent.PhysicalBehaviour.rigidbody;
        }
        internal static int Wounds(LimbBehaviour limb)
        {
            if(!limb||!limb.CirculationBehaviour)return 0;
            var c=limb.CirculationBehaviour;
            return c.GunshotWoundCount+c.StabWoundCount;
        }
        internal static void Free(PersonBehaviour person,LimbBehaviour a,LimbBehaviour b)
        {
            if(!person||!Physical(a)||!Physical(b))return;
            var x=a.PhysicalBehaviour.rigidbody;var y=b.PhysicalBehaviour.rigidbody;
            foreach(var g in person.GetComponentsInChildren<GoreStringBehaviour>()){
                if(!g||!g.Joint)continue;
                var r=g.Joint.attachedRigidbody;
                if(r==x&&g.Other==y||r==y&&g.Other==x)g.DestroyJoint();
            }
        }
        internal static bool Hurt(LimbBehaviour l,Vector2 p,Vector2 direction,float damage,float velocity)
        {
            if(!Senses.Living(l)||l.ImmuneToDamage)return false;
            var r=l.PhysicalBehaviour.rigidbody;
            r.AddForceAtPosition(direction*(Mathf.Min(.21f,r.mass)*velocity),p,ForceMode2D.Impulse);
            l.Damage(damage);
            if(l.SkinMaterialHandler)l.SkinMaterialHandler.AddDamagePoint(DamageType.Stab,p,Mathf.Clamp(damage*.086f,1f,5.1f));
            if(l.CirculationBehaviour&&!l.CirculationBehaviour.ImmuneToDamage)
                l.CirculationBehaviour.Cut(p,-direction);
            l.Person.AddPain(.21f);
            return true;
        }
        internal static void Mutant<T>(string name,string description,string art) where T:MonoBehaviour
        {
            ModAPI.Register(new SpawnableModification{
                OriginalItem=ModAPI.FindSpawnable("Human"),NameOverride=name,
                DescriptionOverride=description,CategoryOverride=Mod.ShelfCategory,
                ThumbnailOverride=ModAPI.LoadSprite(art,2,true),
                BeforeSpawn=Prepare<T>,AfterSpawn=Prepare<T>
            });
        }
        private static void Prepare<T>(GameObject obj) where T:MonoBehaviour
        {
            if(!obj.GetComponent<T>())obj.AddComponent<T>();
        }
    }
}
