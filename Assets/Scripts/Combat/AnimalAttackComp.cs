using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;

namespace ArenaAnimals.Combat
{
    public sealed class AnimalAttackComp : MonoBehaviour
    {
        private AnimalEntity _owner;
        private float _cooldown, _comboTimer;
        private int _combo;
        public float RemainingCooldown=>Mathf.Max(0,_cooldown);
        public float ComboResetWindow=>Mathf.Max(.05f,_owner.MeleeAttackCooldown)+ConfigTables.Tuning.ComboGrace;
        private readonly DamageContext _context = new();
        public int LastSweepHitMask{get;private set;}
        public bool IsBlocking { get; private set; }
        private float _blockTimer;
        public void Initialize(AnimalEntity owner) => _owner = owner;
        public void Tick(float dt)
        {
            _cooldown -= dt; _comboTimer -= dt; _blockTimer -= dt;
            IsBlocking = _blockTimer > 0 && _owner.CanAct;
            if (_comboTimer <= 0) _combo = 0;
        }
        public bool TryAttack()
        {
            if(!ArenaWorld.IsAuthoritative)return false;
            if(AnimalBeetlePassiveComp.ConsumeEscape(_owner))return true;
            if(_owner.HeldItem is FoodItemBase food)return food.TryEat(_owner);
            if(_owner.Seagull)
            {
                if(!_owner.CanAct||_cooldown>0||_owner.CarriedOpponent||!_owner.Seagull.TryRangedAttack())return false;
                _cooldown=AllStarCombatTuning.Current.BallShotCooldown;
                ItemBattleWorldController.RevealFromBush(_owner.EntityId);
                EventBus.Instance.Publish(new AnimalAttackEvent{EntityId=_owner.EntityId,AttackDirection=transform.forward,ComboIndex=0,Reach=AllStarCombatTuning.Current.BallShotRange,IsWeapon=true});return true;
            }
            if(_owner.HasStatus(EAnimalStatus.Crushed)&&_owner.HeldItem is IWeaponItem)return false;
            if (!_owner.CanAct || _cooldown > 0 || _owner.CarriedOpponent || !_owner.Stamina.TrySpend(1)) return false;
            ItemBattleWorldController.RevealFromBush(_owner.EntityId);
            var tuning = ConfigTables.Tuning;
            bool catSlap=_owner.Cat&&_owner.HeldItem==null;
            bool squirrelQuick=_owner.AnimalConfigId==1003&&_owner.HeldItem==null;
            _cooldown = catSlap?CatCombatTuning.Current.SlapDebounce:squirrelQuick?0.1f:Mathf.Max(.05f,_owner.MeleeAttackCooldown); _comboTimer = ComboResetWindow;
            bool isWeapon=_owner.HeldItem is IWeaponItem;
            if(!isWeapon)_combo=(_combo%3)+1;
            bool pandaSpin=_owner.Panda&&_owner.HeldItem==null&&!_owner.Panda.IsRolling;
            var allStar=AllStarCombatTuning.Current;
            bool rooster=_owner.AnimalConfigId==1005&&_owner.HeldItem==null;
            float reach=pandaSpin?_owner.MeleeReach*(_combo==3?allStar.PandaHeavySpinReachMultiplier:allStar.PandaSpinReachMultiplier):rooster?_owner.MeleeReach*allStar.RoosterSweepReachMultiplier:_owner.MeleeReach;
            EventBus.Instance.Publish(new AnimalAttackEvent{EntityId=_owner.EntityId,AttackDirection=transform.forward,ComboIndex=isWeapon?0:_combo,
                Reach=isWeapon?tuning.ChairReach:reach,IsWeapon=isWeapon});
            if (_owner.HeldItem is IWeaponItem weapon) weapon.TryMeleeAttack(_owner);
            else
            {
                if(pandaSpin)_owner.Panda.TriggerSpinAttack(_combo);
                float damage=_owner.Definition.melee_damage*_owner.MeleeDamageMultiplier*(_combo==3?tuning.ThirdHitMultiplier:1f);
                float force=catSlap?0f:_owner.Definition.melee_knockback*(_combo==3?tuning.ThirdHitMultiplier:1f);
                if(_owner.Beetle&&_owner.HeldItem==null)BiteSweep(reach,tuning.MeleeHalfAngle,damage);
                else if(rooster)RoosterSweep(reach,damage,force,_combo==3?tuning.ThirdHitStun:0);
                else Sweep(reach, pandaSpin?180f:tuning.MeleeHalfAngle,damage,force,_combo==3?tuning.ThirdHitStun:0,0);
            }
            if (_owner.Panda) _owner.Panda.AddGauge(tuning.AttackSleepGauge);
            // The historical kick entry point now drives the grounded shoulder strike.
            // Keep the shared sweep/combo damage and the basketball weapon branch intact.
            if (_owner.AnimalConfigId == 1005 && _owner.HeldItem == null && _owner.Seagull) _owner.Seagull.TriggerRoosterFootKick(_combo);
            if(catSlap){_owner.Cat.RecordSlap();if(LastSweepHitMask!=0)_owner.Cat.CelebrateSlap();} // The third palm resolves before exhaustion starts.
            return true;
        }
        private void BiteSweep(float reach,float halfAngle,float damage)
        {
            LastSweepHitMask=0;_owner.Beetle.TryDemolishNearby();ArenaMapManager.Instance?.SweepTowers(_owner,reach,halfAngle);
            AnimalEntity nearest=null;float best=reach*reach;
            foreach(var target in ArenaWorld.Instance.Animals)
            {
                if(target==_owner||!target.IsAlive||target.IsCarried||target.IsRestingAtChair)continue;
                var offset=target.transform.position-transform.position;var flat=Vector3.ProjectOnPlane(offset,Vector3.up);
                if(Mathf.Abs(offset.y)>2||flat.sqrMagnitude>best||Vector3.Angle(transform.forward,flat)>halfAngle)continue;
                best=flat.sqrMagnitude;nearest=target;
            }
            if(!nearest)return;_context.Reset(_owner,nearest,0,damage,EDamageTag.Physical,nearest.transform.position-transform.position,0,true);
            _context.ComboIndex=_combo;DamagePipeline.Resolve(_context);
            if(_context.WasResolved&&!_context.IsBlocked){LastSweepHitMask=1<<nearest.EntityId;_owner.Beetle.TryBeginBite(nearest);}
        }
        private void RoosterSweep(float reach,float damage,float force,float stun)
        {
            LastSweepHitMask=0;var tuning=AllStarCombatTuning.Current;var left=Vector3.ProjectOnPlane(-transform.right,Vector3.up).normalized;
            ArenaMapManager.Instance?.SweepTowers(_owner,reach,Mathf.Acos(tuning.RoosterSweepMinDot)*Mathf.Rad2Deg);
            foreach(var target in ArenaWorld.Instance.Animals)
            {
                if(target==_owner||!target.IsAlive||target.IsCarried)continue;
                var offset=target.transform.position-transform.position;var flat=Vector3.ProjectOnPlane(offset,Vector3.up);
                if(Mathf.Abs(offset.y)>2||flat.sqrMagnitude>reach*reach||(flat.sqrMagnitude>.0001f&&Vector3.Dot(flat.normalized,left)<tuning.RoosterSweepMinDot))continue;
                _context.Reset(_owner,target,0,damage,EDamageTag.Physical,(flat.normalized+left*tuning.RoosterSweepLeftBias).normalized,force*tuning.RoosterSweepKnockbackMultiplier,true);
                _context.ComboIndex=_combo;_context.AdditionalUpwardVelocity=tuning.RoosterSweepUpwardVelocity*(_combo==3?ConfigTables.Tuning.ThirdHitMultiplier:1);
                if(_combo==3)_context.FeedbackKind=EHitFeedbackKind.HeavyMelee;
                if(stun>0){_context.StatusToApply=EAnimalStatus.Stun;_context.StatusDuration=stun;}
                DamagePipeline.Resolve(_context);if(_context.WasResolved&&!_context.IsBlocked)LastSweepHitMask|=1<<target.EntityId;
            }
        }
        public void Sweep(float radius, float halfAngle, float damage, float force, float stun, int itemId)
        {
            LastSweepHitMask=0;
            _owner.Beetle?.TryDemolishNearby();
            ArenaAnimals.GameMode.ArenaMapManager.Instance?.SweepTowers(_owner,radius,halfAngle);
            var animals = ArenaWorld.Instance.Animals;
            for (int i = 0; i < animals.Count; i++)
            {
                var target = animals[i];
                if (target == _owner || !target.IsAlive || target.IsCarried) continue;
                var offset = target.transform.position - transform.position;
                if (Mathf.Abs(offset.y) > 2 || Vector3.ProjectOnPlane(offset, Vector3.up).magnitude > radius || Vector3.Angle(transform.forward, offset) > halfAngle) continue;
                _context.Reset(_owner, target, itemId, damage, EDamageTag.Physical, offset, force, true);
                _context.ComboIndex=itemId==0?_combo:0;
                if(itemId==0&&_combo==3)_context.FeedbackKind=EHitFeedbackKind.HeavyMelee;
                _context.HitPoint=target.Body.ClosestPointOnBounds(transform.position+Vector3.up*.2f);
                if (stun > 0) { _context.StatusToApply = EAnimalStatus.Stun; _context.StatusDuration = stun; }
                DamagePipeline.Resolve(_context);
                if(_context.WasResolved&&!_context.IsBlocked)LastSweepHitMask|=1<<target.EntityId;
                if (stun > 0) target.Carry.DropAll();
            }
        }
        public bool TryDefend()
        {
            bool used=TryDefendCore();if(used)ItemBattleWorldController.RevealFromBush(_owner.EntityId);return used;
        }
        private bool TryDefendCore()
        {
            if(_owner.ActiveProp&&_owner.ActiveProp.BlocksDodge)return false;
            if(_owner.Seagull)return _owner.Seagull.TryAbility();
            if (_owner.AnimalConfigId == 1005 && _owner.HeldItem is BasketballWeapon && _owner.Seagull && _owner.Seagull.CooldownRemaining <= 0)
                return _owner.Seagull.TryAbility();
            if (_owner.HeldItem is IWeaponItem)
            {
                if (!_owner.Stamina.TrySpend(1)) return false;
                _blockTimer = ConfigTables.Tuning.BlockDuration; IsBlocking = true; return true;
            }
            if(_owner.Panda)return _owner.Panda.TryRoll();
            if(_owner.Beetle)return _owner.Beetle.TryAbility();
            if(_owner.Cat)return _owner.Cat.TryAbility();
            if(_owner.Seagull)return _owner.Seagull.TryAbility();
            return _owner.Movement.TryDodge();
        }
    }
}
