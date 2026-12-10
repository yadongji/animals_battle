using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;

namespace ArenaAnimals.Combat
{
    public sealed class AnimalDebtComp : MonoBehaviour
    {
        private AnimalEntity _owner;
        private float _remaining, _transferCooldown;
        private GameObject _mark;
        public bool IsActive => _remaining > 0;
        public float SpeedMultiplier => _owner.AnimalConfigId == 1001 ? 1f : ConfigTables.Tuning.DebtSpeedMultiplier;
        public void Initialize(AnimalEntity owner)
        {
            _owner = owner;
            _mark = ArenaVisuals.Primitive("红花债务标记", PrimitiveType.Sphere, owner.VisualRig.HeadAnchor, Vector3.zero, new Vector3(.35f, .35f, .35f), new Color(1f, .16f, .26f));
            _mark.SetActive(false);
        }
        public void Attach(float duration)
        {
            _remaining = duration; _transferCooldown = ConfigTables.Tuning.DebtTransferCooldown;
            _mark.SetActive(true);
        }
        public void Clear(){_remaining=0;_transferCooldown=0;if(_mark)_mark.SetActive(false);}
        public void Tick(float dt)
        {
            _remaining -= dt; _transferCooldown -= dt;
            if (!IsActive) _mark.SetActive(false);
        }
        private readonly DamageContext _context = new();
        private void OnCollisionEnter(Collision collision) => TryTransfer(collision);
        private void OnCollisionStay(Collision collision) => TryTransfer(collision);
        private void TryTransfer(Collision collision)
        {
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance || !ArenaWorld.Instance.InCombat || !IsActive || _transferCooldown > 0) return;
            var other = collision.gameObject.GetComponent<AnimalEntity>();
            if (!other || !other.IsAlive || other.Debt.IsActive) return;
            _context.Reset(_owner, other, 2103, 0, EDamageTag.Debt, other.transform.position - transform.position, 0);
            DamagePipeline.Resolve(_context);
            if(!_context.WasResolved)return;
            if(!_context.SuppressDebt)other.Debt.Attach(_remaining); _remaining = 0; _mark.SetActive(false);
        }
    }
}
