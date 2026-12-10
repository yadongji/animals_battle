using UnityEngine;

namespace ArenaAnimals.Combat
{
    // Physical modifiers written by Lua lifecycle hooks. Card rules and buff clocks live in Lua.
    public sealed class AnimalRoguelikeComp:MonoBehaviour
    {
        public bool Registered;
        public float HoldDurationMultiplier=1;
        public float ThrowDistanceOverride;
        public bool PreventKnockback,InfiniteStamina;
        public bool ShowLastHpBadge;
        public float PddLockRemaining,PddCooldownRemaining;
        public float CarnivalBuffRemaining;
        public int OverloadStacks;
        public float OverloadMoveMultiplier=1,OverloadAttackMultiplier=1;
        public void ResetModifiers()
        {OverloadStacks=0;OverloadMoveMultiplier=OverloadAttackMultiplier=1;HoldDurationMultiplier=1;ThrowDistanceOverride=0;PreventKnockback=InfiniteStamina=ShowLastHpBadge=false;CarnivalBuffRemaining=PddLockRemaining=PddCooldownRemaining=0;}
    }
}
