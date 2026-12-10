using UnityEngine;
using ArenaAnimals.Config;

namespace ArenaAnimals.Combat
{
    public sealed class AnimalStaminaComp : MonoBehaviour
    {
        public float CurrentStamina { get; private set; }
        public bool IsFull => CurrentStamina >= ConfigTables.Tuning.StaminaSegments - .01f;
        private AnimalEntity _owner;
        private float _recoverDelay;
        public void Initialize(AnimalEntity owner) { _owner = owner; CurrentStamina = ConfigTables.Tuning.StaminaSegments; }
        public bool HasEnough(int cost) => cost > 0 && ((_owner.Roguelike&&_owner.Roguelike.InfiniteStamina)||CurrentStamina + .001f >= cost);
        public bool TrySpend(int cost)
        {
            if (!_owner.IsAlive || !HasEnough(cost)) return false;
            if(_owner.Roguelike&&_owner.Roguelike.InfiniteStamina)return true;
            CurrentStamina = Mathf.Max(0, CurrentStamina - cost);
            _recoverDelay = ConfigTables.Tuning.StaminaDelay;
            if (CurrentStamina <= .001f) _owner.SetStatus(EAnimalStatus.Exhausted, ConfigTables.Tuning.ExhaustDuration);
            return true;
        }
        public void Restore(float value) => CurrentStamina = Mathf.Clamp(CurrentStamina + value, 0, ConfigTables.Tuning.StaminaSegments);
        public void Tick(float dt)
        {
            if(_owner.Seagull&&_owner.Seagull.IsCasting)return;
            var recoveringTime = Mathf.Max(0, dt - Mathf.Max(0, _recoverDelay));
            _recoverDelay = Mathf.Max(0, _recoverDelay - dt);
            if (recoveringTime > 0) Restore(ConfigTables.Tuning.StaminaRecovery * recoveringTime);
        }
        internal void DrainBasketballCombo(){CurrentStamina=0;_recoverDelay=ConfigTables.Tuning.StaminaDelay;}
    }
}
