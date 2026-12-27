using System.Collections.Generic;

namespace ShadowHitchhiker
{
    internal sealed class Lifecycle
    {
        private static readonly HashSet<int> Owners = new HashSet<int>();
        private int host;
        private float freeAt;
        public bool Attached { get; private set; }
        public static bool Free(int id) { return !Owners.Contains(id); }
        public bool CanSearch(float now) { return !Attached && now >= freeAt; }
        public bool TryLatch(int id,float now)
        {
            if(!CanSearch(now) || !Owners.Add(id))return false;
            host=id;Attached=true;return true;
        }
        public void Release(float now)
        {
            if(Attached){ Owners.Remove(host);freeAt = now + 2.5f; }
            Attached=false;
        }
    }
}
