using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed class ActiveBattlePickup:ThrowableItemBase
    {
        public bool CanClaim(AnimalEntity actor)=>actor&&actor.CanAct&&!actor.IsCarried&&!actor.CarriedOpponent&&IsAvailable&&actor.ActiveProp;
        public bool Claim(AnimalEntity actor)
        {
            if(!ArenaWorld.IsAuthoritative||!CanClaim(actor)||!actor.ActiveProp.Equip(ItemConfigId))return false;
            RetireItem();return true;
        }
    }
}
