using UnityEngine;
using System.Collections.Generic;
namespace ShadowHitchhiker
{
    public partial class Hitchhiker
    {
        private readonly List<Collider2D> exclusions = new List<Collider2D>(20);
        private Collider2D shell;

        private void SoftenContact(PersonBehaviour host)
        {
            shell = GetComponent<Collider2D>();
            if (!shell || !shell.enabled) return;
            foreach (var part in host.Limbs)
            {
                if (!part || !part.gameObject.activeInHierarchy) continue;
                foreach (var c in part.GetComponents<Collider2D>())
                {
                    if (!c || !c.enabled || c.isTrigger || Physics2D.GetIgnoreCollision(shell,c)) continue;
                    Physics2D.IgnoreCollision(shell,c,true);
                    exclusions.Add(c);
                }
            }
        }
        private void RestoreContact()
        {
            if (shell) foreach (var c in exclusions)
                if (c && c.enabled && c.gameObject.activeInHierarchy) Physics2D.IgnoreCollision(shell,c,false);
            exclusions.Clear();
        }
    }
}
