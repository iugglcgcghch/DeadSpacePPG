using UnityEngine;
namespace ShadowHitchhiker
{
    internal static class Edge
    {
        internal static bool Strike(LimbBehaviour limb,Vector2 at,Vector2 outwards,Vector2 sweep,float speed,float mass)
        {
            if(!Senses.Living(limb)||limb.Frozen||limb.ImmuneToDamage)return false;
            Rigidbody2D struck=limb.PhysicalBehaviour.rigidbody;
            float pace=Mathf.InverseLerp(1.45f,12.5f,speed);
            float power=Mathf.Clamp01(mass*(.32f+.80f*pace));
            Vector2 dir=(outwards.normalized*.73f+sweep.normalized*.43f).normalized;
            if(dir.sqrMagnitude<.65f)dir=outwards.normalized;
            var force=dir*(Mathf.Min(.22f,struck.mass)*Mathf.Lerp(3.51f,13.26f,power));
            struck.AddForceAtPosition(force,Vector2.Lerp(struck.worldCenterOfMass,at,.65f),ForceMode2D.Impulse);
            limb.Damage(Mathf.Lerp(17f,83f,power));
            if(limb.SkinMaterialHandler)
                limb.SkinMaterialHandler.AddDamagePoint(DamageType.Stab,at,2.18f+4.28f*power);
            var blood=limb.CirculationBehaviour;
            if(blood&&!blood.ImmuneToDamage)blood.Cut(at,-dir);
            limb.Person.AddPain(.24f+power*.42f);
            if(limb.Health<=0&&power>.55f){
                if(limb.HasLungs)limb.LungsPunctured=true;
                if(!limb.HasBrain&&limb.RoughClassification!=LimbBehaviour.BodyPart.Torso&&limb.Joint&&power>.76f)
                    limb.Slice();
                else if(!limb.HasBrain&&!limb.Broken)limb.BreakBone();
            }
            return true;
        }
    }
}
