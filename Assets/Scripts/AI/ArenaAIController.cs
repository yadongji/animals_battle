using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.AI
{
    public sealed class ArenaAIController : MonoBehaviour
    {
        private AnimalEntity _owner;
        private float _decision, _throwTimer;
        private bool _wasHolding;
        private FoodItemBase _foodTarget;
        private bool _wasCrushed;
        public void Initialize(AnimalEntity owner)
        {
            _owner = owner; _decision = Random.Range(0f, .5f);
            EventBus.Instance.Subscribe<AnimalEliminatedEvent>(OnEliminated);
            EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHitFeedback);
        }
        private void OnEliminated(AnimalEliminatedEvent e)
        {
            if (!_owner || !ArenaWorld.IsAuthoritative || e.EntityId != _owner.EntityId) return;
            if (Random.value < .7f) _owner.TryTriggerEmote(Random.value < .55f ? 5002 : 5003);
        }
        private void OnHitFeedback(HitFeedbackEvent e)
        {
            if (!_owner || !ArenaWorld.IsAuthoritative || e.AttackerId != _owner.EntityId) return;
            if (e.Kind == EHitFeedbackKind.WallSlam && Random.value < .55f) _owner.TryTriggerEmote(5001);
        }
        private void OnDestroy()
        {
            EventBus.Instance.Unsubscribe<AnimalEliminatedEvent>(OnEliminated);
            EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHitFeedback);
        }
        private void Update()
        {
            var world = ArenaWorld.Instance;
            if (!_owner || !world || !world.InCombat || !_owner.IsAlive || !ArenaWorld.IsAuthoritative) return;
            bool crushed = _owner.HasStatus(EAnimalStatus.Crushed);
            if (crushed && !_wasCrushed && Random.value < .45f) _owner.TryTriggerEmote(5004);
            _wasCrushed = crushed;
            _decision -= Time.deltaTime;
            if (_decision > 0) return;
            _decision = ConfigTables.Tuning.AiDecisionInterval;
            AnimalEntity target = null; float nearest = float.MaxValue;
            foreach (var animal in world.Animals)
            {
                if (animal == _owner || !animal.IsAlive || animal.IsCarried || ItemBattleWorldController.IsHiddenInBush(animal.EntityId)) continue;
                float weight=TargetScore(_owner,animal);
                if (weight < nearest) { nearest = weight; target = animal; }
            }
            var command = new PlayerInputCommand { EntityId = _owner.EntityId };
            if (!target) { GameEntry.Instance.NetService.SendInputToHost(command); return; }
            if(_owner.RestChair)
            {if((target.transform.position-transform.position).sqrMagnitude<16)command.MoveAxis=Vector2.up;GameEntry.Instance.NetService.SendInputToHost(command);return;}
            var offset = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
            Vector3 destination = target.transform.position;
            bool carrying = _owner.CarriedOpponent;
            bool hasItem = _owner.HeldItem != null;
            if (carrying)
            {
                Vector3 outwards = Vector3.ProjectOnPlane(transform.position, Vector3.up).normalized;
                if (outwards.sqrMagnitude < .1f) outwards = Vector3.right;
                destination = transform.position; // No carrying an opponent across the arena: the window is only one second.
                command.AimDirection = outwards;
                command.InteractOrThrowHeld = true;
                if (!_wasHolding) _throwTimer = .3f;
                _throwTimer -= _decision;
                if (_throwTimer <= 0 || _owner.Carry.HoldRemainingTime <= _decision * 1.5f)
                { command.InteractOrThrowReleased = true; command.InteractOrThrowHeld = false; }
            }
            else
            {
                command.AimDirection = offset.normalized;
                if(_owner.ActiveProp&&_owner.ActiveProp.ItemId==2504){command.HasAimPoint=true;command.AimWorldPoint=target.transform.position;}
                if(_owner.ActiveProp&&_owner.ActiveProp.UsesRemaining>0&&_owner.ActiveProp.CooldownRemaining<=0&&offset.sqrMagnitude<ItemBattleTuning.Current.AiUseDistance*ItemBattleTuning.Current.AiUseDistance)command.UseActivePropPressed=true;
                if (!hasItem)
                {
                    if (target.CanBeLifted && offset.magnitude < ConfigTables.Tuning.PickupReach) command.InteractPressed = true;
                    else
                    {
                        float best = 7f;
                        foreach (var item in world.Items)
                        {
                            if (!item || !item.IsAvailable || !item.CanInteract(_owner)||item.ItemConfigId == 2101||item is FoodItemBase) continue;
                            float distance = Vector3.Distance(transform.position, item.transform.position);
                            if (distance < best) { best = distance; destination = item.transform.position; }
                        }
                        if (best < ConfigTables.Tuning.PickupReach) command.InteractPressed = true;
                    }
                }
                if(_owner.Seagull){if(offset.magnitude<AllStarCombatTuning.Current.BallShotRange&&_owner.Stamina.CurrentStamina>=1&&!_owner.Seagull.IsCasting)command.AttackPressed=true;if(_owner.Stamina.IsFull&&offset.magnitude<AllStarCombatTuning.Current.BallShotRange&&Random.value<.3f){command.DodgeOrBlockPressed=true;command.AttackPressed=false;}if(offset.magnitude<3.8f)destination=transform.position-offset.normalized*2;}
                else if(_owner.HeldItem is LaserPointerItem)
                {
                    command.AttackHeld=true;command.HasAimPoint=true;
                    var bait=target.transform.position+new Vector3(Mathf.Sin(Time.time*1.8f)*2,0,Mathf.Cos(Time.time*1.8f)*2);
                    bait.y=0;command.AimWorldPoint=bait;
                    if(target.Cat)destination=transform.position-offset.normalized*2;
                }
                else if(_owner.HeldItem is FoodItemBase)command.AttackPressed=true;
                else if (hasItem && !(_owner.HeldItem is IWeaponItem) && offset.magnitude < 11f)
                {
                    command.InteractOrThrowHeld = true;
                    if (!_wasHolding) { command.InteractOrThrowPressed = true; _throwTimer = .6f; }
                    _throwTimer -= _decision;
                    if (_throwTimer <= 0) { command.InteractOrThrowReleased = true; command.InteractOrThrowHeld = false; }
                }
                else if (offset.magnitude < (_owner.HeldItem is IWeaponItem ? 2.7f : _owner.MeleeReach) && _owner.Stamina.CurrentStamina >= 1 && Random.value > .25f)
                    command.AttackPressed = true;
                if (_owner.Stamina.CurrentStamina < 1.2f) destination = transform.position - offset.normalized * 2f;
                if(!hasItem&&!target.CanBeLifted)
                {
                    if(!_foodTarget||!_foodTarget.IsAvailable||(_foodTarget.ItemConfigId==2205&&_owner.Squirrel&&_owner.Squirrel.StoredNuts>=Mathf.Clamp(AllStarCombatTuning.Current.MaxNuts,1,5)))
                    {
                        _foodTarget=null;float best=10;
                        foreach(var item in world.Items)if(item is FoodItemBase food&&food.IsAvailable)
                        {
                            if(_owner.AnimalConfigId==1004&&!food.IsPreferredBy(_owner))continue;
                            if(food.ItemConfigId==2205&&_owner.Squirrel&&_owner.Squirrel.StoredNuts>=Mathf.Clamp(AllStarCombatTuning.Current.MaxNuts,1,5))continue;
                            float d=Vector3.Distance(transform.position,food.transform.position);
                            bool own=food.PreferredAnimalId==_owner.AnimalConfigId||_owner.EquippedCardIds.Contains(3009);
                            if(d<best&&((own&&_owner.CurrentHp<_owner.MaxHp*.7f)||(!own&&d<5&&Random.value<.25f))){_foodTarget=food;best=d;}
                        }
                    }
                    if(_foodTarget){destination=_foodTarget.transform.position;if(Vector3.Distance(destination,transform.position)<ConfigTables.Tuning.PickupReach)command.InteractPressed=true;}
                    else if(_owner.CurrentHp<_owner.MaxHp*.35f&&offset.magnitude>7)
                        foreach(var scene in SceneInteractions.Objects)if(scene is RestChairInteractable chair&&chair.CanInteract(_owner))
                        {destination=chair.transform.position;if(Vector3.Distance(destination,transform.position)<ConfigTables.Tuning.PickupReach)command.InteractPressed=true;break;}
                }
                if(!(_owner.HeldItem is IWeaponItem)&&_owner.Stamina.CurrentStamina>=1&&_owner.CanAct)
                {
                    if(_owner.Cat&&offset.magnitude<3.2f&&Random.value<.3f)command.DodgeOrBlockPressed=true;
                    if(_owner.Seagull&&offset.magnitude>2&&offset.magnitude<5&&Random.value<.25f)command.DodgeOrBlockPressed=true;
                    if(_owner.Beetle&&offset.magnitude<9&&Random.value<.12f)command.DodgeOrBlockPressed=true;
                }
            }
            if(!carrying&&_owner.CanAct&&ArenaAirdropController.Instance)
            {
                float best=49;foreach(var pickup in ArenaAirdropController.Instance.Pickups)
                {if(!pickup||!pickup.Root||!pickup.Root.activeInHierarchy)continue;float d=(pickup.Root.transform.position-transform.position).sqrMagnitude;if(d<best){best=d;destination=pickup.Root.transform.position;}}
            }
            var delta = Vector3.ProjectOnPlane(destination - transform.position, Vector3.up);
            float stop=_foodTarget&&(destination-_foodTarget.transform.position).sqrMagnitude<.001f?FoodApproachStopDistance(_owner,_foodTarget):_owner.Seagull?5.8f:Mathf.Sqrt(1.5f);
            var move = delta.sqrMagnitude > stop*stop ? delta.normalized : Vector3.zero;
            float radial = new Vector2(transform.position.x, transform.position.z).magnitude;
            if (radial > world.Radius - 1.8f) move = -Vector3.ProjectOnPlane(transform.position, Vector3.up).normalized;
            command.MoveAxis = new Vector2(move.x, move.z);
            _wasHolding = command.InteractOrThrowHeld;
            GameEntry.Instance.NetService.SendInputToHost(command);
        }
        internal static float FoodApproachStopDistance(AnimalEntity actor,FoodItemBase food)
            =>food&&food.IsPreferredBy(actor)?Mathf.Max(.05f,(actor.CollisionRadius+P0BGameplayTuning.Current.AutoFoodExtraRadius)*.7f):Mathf.Sqrt(1.5f);
        internal static float TargetScore(AnimalEntity observer,AnimalEntity candidate)
        {if(ItemBattleWorldController.IsHiddenInBush(candidate.EntityId))return float.PositiveInfinity;float distance=(candidate.transform.position-observer.transform.position).sqrMagnitude;float weight=candidate.Panda&&candidate.HasStatus(EAnimalStatus.Sleep)?distance*.2f:distance;if(candidate.Squirrel&&candidate.Squirrel.StoredNuts>=AllStarCombatTuning.Current.NutAlarmThreshold)weight*=AllStarCombatTuning.Current.NutAiTargetWeight;return weight;}
    }
}
