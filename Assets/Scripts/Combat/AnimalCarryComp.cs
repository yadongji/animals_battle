using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.Core;

namespace ArenaAnimals.Combat
{
    public sealed class AnimalCarryComp : MonoBehaviour
    {
        public IThrowableItem HeldItem { get; private set; }
        public AnimalEntity CarriedOpponent { get; private set; }
        public float HoldRemainingTime { get; private set; }
        public float HoldDuration { get; private set; }
        public Vector3 PreviewLandingPoint { get; private set; }
        public float OpponentThrowDistance => CarriedOpponent ? OpponentThrowBallistics.DistanceFor(_owner,CarriedOpponent) : 0f;
        public Vector3 HoldPosition => _owner && _owner.VisualRig ? _owner.VisualRig.CarryAnchor.position : transform.position + Vector3.up * ConfigTables.Tuning.CarryHeight;
        public Vector3 ItemHoldPosition => _owner&&_owner.AnimalConfigId==1005&&HeldItem is BasketballWeapon&&!CarriedOpponent?BasketballWeapon.WaistPosition(_owner):_owner && _owner.VisualRig ? _owner.VisualRig.HandAnchor.position : HoldPosition;
        private AnimalEntity _owner;
        private float _charge;
        private float _itemThrowCooldown;
        public float ItemThrowCooldownRemaining=>Mathf.Max(0,_itemThrowCooldown);
        public float ChargeNormalized=>_charge;
        public int AffordableTier=>_owner.Roguelike&&_owner.Roguelike.InfiniteStamina?3:Mathf.Clamp(Mathf.FloorToInt(_owner.Stamina.CurrentStamina+.001f),0,3);
        public float ChargeCap=>AffordableTier/3f;
        public int CurrentChargeTier=>Mathf.Clamp(Mathf.CeilToInt(_charge*3-.0001f),1,Mathf.Max(1,AffordableTier));
        public bool IsCharging=>_aiming&&HeldItem!=null&&!CarriedOpponent&&_owner.CanAct&&AffordableTier>0;
        public AnimalEntity LockedTarget{get;private set;}
        private bool _aiming;
        private bool _chargeInterrupted;
        public void InterruptCharge(){if(_aiming)_chargeInterrupted=true;HidePreview();}
        private Vector3 _lastAim = Vector3.forward;
        private LineRenderer _line, _landingRing,_lockRing;
        private readonly Vector3[] _points = new Vector3[48];

        public void Initialize(AnimalEntity owner)
        {
            _owner = owner;
            _line = ArenaVisuals.Line("投掷轨迹", transform, new Color(1f, .84f, .27f), .055f);
            _line.positionCount = _points.Length; _line.enabled = false;
            _landingRing = ArenaVisuals.Line("有限扔人落点", transform, new Color(1f, .84f, .27f), .065f);
            _landingRing.enabled = false;
            _lockRing=ArenaVisuals.Line("蓄力角度锁定",transform,new Color(1,.3f,.12f),.1f);_lockRing.enabled=false;
        }
        public void Tick(float dt)
        {
            _itemThrowCooldown=Mathf.Max(0,_itemThrowCooldown-dt);
            if(ArenaWorld.IsAuthoritative&&HeldItem is ThrowableItemBase forbidden&&!forbidden.CanEnterHandSlot(_owner))
            {var old=ReleaseItem();old.OnDropped(transform.position+transform.right*.6f);}
            if (HeldItem != null && !HeldItem.GameObject) HeldItem = null;
            if (HeldItem != null) HeldItem.GameObject.transform.SetPositionAndRotation(ItemHoldPosition, _owner.VisualRig.HandAnchor.rotation);
            if (CarriedOpponent)
            {
                HoldRemainingTime = Mathf.Max(0, HoldRemainingTime - dt);
                if (!CarriedOpponent.IsAlive || !_owner.CanAct || HoldRemainingTime <= .00001f)
                    ReleaseOpponent();
                else
                {
                    CarriedOpponent.transform.position = HoldPosition;
                    DrawOpponentTrajectory(_lastAim); PublishCarryWindow(true);
                }
            }
            if (!_owner.CanAct) InterruptCharge();
            TickAutoFood();
        }
        internal void TickAutoFood()
        {
            var world=ArenaWorld.Instance;
            if(!ArenaWorld.IsAuthoritative||!world||!world.InCombat||!_owner.CanAct||_owner.IsCarried||_owner.IsRestingAtChair||(_owner.Beetle&&_owner.Beetle.IsBiting))return;
            var tuning=P0BGameplayTuning.Current;
            // Retiring a meal removes it immediately; reverse indexing keeps other items safe.
            for(int i=world.Items.Count-1;i>=0;i--)
            {
                if(world.Items[i] is not FoodItemBase food||!food.CanAutoConsume(_owner))continue;
                float radius=_owner.CollisionRadius+(food.ItemConfigId==2205?AllStarCombatTuning.Current.ChestnutPickupExtraRadius:tuning.AutoFoodExtraRadius);
                var delta=food.transform.position-transform.position;if(Mathf.Abs(delta.y)>tuning.AutoFoodHeightTolerance)continue;delta.y=0;
                if(delta.sqrMagnitude<=radius*radius&&food.TryConsumeDirectly(_owner))break;
            }
        }
        public void Process(PlayerInputCommand command, float dt)
        {
            if(_owner.Seagull&&_owner.Seagull.IsCasting){InterruptCharge();return;}
            if(command.InteractPressed&&!CarriedOpponent&&ArenaWorld.Instance)foreach(var item in ArenaWorld.Instance.Items)
                if(item is DurianItem head&&head.PinnedTo==_owner&&head.CanPull(_owner)){head.Pull(_owner);return;}
            if (!_owner.CanAct)
            {
                if(command.InteractPressed&&_owner.Cat&&_owner.Cat.IsBurying)foreach(var item in ArenaWorld.Instance.Items)
                    if(item is DurianItem d&&d.PinnedTo==_owner&&d.CanPull(_owner)){d.Pull(_owner);break;}
                return;
            }
            if (command.AimDirection.sqrMagnitude > .001f) _lastAim = command.AimDirection;
            if(command.InteractPressed)
            {
                if(CarriedOpponent){TryThrow(_lastAim);return;}
                var candidate=GetInteractionCandidate();candidate?.OnInteract(_owner);
            }
            if(_owner.HasStatus(EAnimalStatus.Crushed)&&HeldItem is IWeaponItem){InterruptCharge();return;}
            if (command.InteractOrThrowPressed)
            {
                _chargeInterrupted=false;
                // The second press throws an opponent immediately, within the hard carry window.
                if (CarriedOpponent) { TryThrow(_lastAim); return; }
                if (HeldItem != null) { _aiming = true; _charge = 0; }
            }
            if(_itemThrowCooldown>0||AffordableTier<1){if(!CarriedOpponent)HidePreview();}
            if (command.InteractOrThrowHeld && !_chargeInterrupted && HeldItem != null && !CarriedOpponent && _itemThrowCooldown<=0 && AffordableTier>0)
            {
                _aiming=true;_charge=Mathf.Min(ChargeCap,Mathf.Clamp01(_charge+dt/Mathf.Max(.1f,ConfigTables.Tuning.ThrowChargeTime)));
                DrawItemTrajectory(LaunchVelocity(_lastAim));
            }
            if (CarriedOpponent) DrawOpponentTrajectory(_lastAim);
            if (command.InteractOrThrowReleased)
            {
                if (CarriedOpponent||_aiming) TryThrow(_lastAim);
                _chargeInterrupted=false;
                _aiming = false; _charge = 0;
                if (!CarriedOpponent) HidePreview();
            }
        }
        public bool TryPickup()
        {
            var candidate=GetInteractionCandidate();if(candidate==null)return false;candidate.OnInteract(_owner);return HeldItem!=null||CarriedOpponent||_owner.RestChair;
        }
        public IInteractable GetInteractionCandidate()
        {
            if(!ArenaWorld.Instance||!ArenaWorld.Instance.InCombat)return null;
            if(_owner.RestChair)return _owner.RestChair;
            if(!CarriedOpponent)foreach(var item in ArenaWorld.Instance.Items)if(item is DurianItem head&&head.PinnedTo==_owner&&head.CanPull(_owner))return head;
            if(!_owner.CanAct||CarriedOpponent)
            {
                if(!CarriedOpponent&&_owner.Cat&&_owner.Cat.IsBurying)foreach(var item in ArenaWorld.Instance.Items)
                    if(item is DurianItem d&&d.PinnedTo==_owner&&d.CanPull(_owner))return item;
                return null;
            }
            if(_owner.Squirrel&&_owner.Squirrel.CanSwallow)
            {
                foreach(var item in ArenaWorld.Instance.Items)if(item is DurianItem d&&d.PinnedTo==_owner&&d.CanPull(_owner))return d;
                return _owner.Squirrel;
            }
            IInteractable best=null;float closest=float.MaxValue;
            // An unlocked head prop has an explicit pull interaction, including on a grabbable victim.
            foreach(var item in ArenaWorld.Instance.Items)if(item is DurianItem d&&d.PinnedTo)Consider(item,ref best,ref closest);
            if(best!=null)return best;
            foreach(var a in ArenaWorld.Instance.Animals)Consider(a,ref best,ref closest);
            if(best!=null)return best;
            foreach(var item in ArenaWorld.Instance.Items)if(item)Consider(item,ref best,ref closest);
            if(best!=null)return best;
            foreach(var scene in SceneInteractions.Objects)if(_owner.AnimalConfigId!=1004||scene is RestChairInteractable)Consider(scene,ref best,ref closest);
            return best;
        }
        private void Consider(IInteractable candidate,ref IInteractable best,ref float closest)
        {
            if(candidate==null||(candidate is UnityEngine.Object obj&&!obj)||!candidate.CanInteract(_owner))return;
            // Animated/scaled head HUD anchors must not change the existing physical grab reach.
            var interactionPosition=candidate is AnimalEntity animal?animal.transform.position:candidate.InteractionPoint;
            var offset=interactionPosition-_owner.transform.position;
            float d=Vector3.ProjectOnPlane(offset,Vector3.up).sqrMagnitude;float reach=ConfigTables.Tuning.PickupReach;
            float verticalReach=candidate is DurianItem {PinnedTo:not null}?5:3;
            if(Mathf.Abs(offset.y)>verticalReach||d>reach*reach)return;
            if(best==null||candidate.Priority>best.Priority||(candidate.Priority==best.Priority&&d<closest)){best=candidate;closest=d;}
        }
        public bool SwapItem(ThrowableItemBase item)
        {
            if(item is ActiveBattlePickup q)return q.Claim(_owner);
            if(!ArenaWorld.IsAuthoritative||!item||!item.AllowsOwner(_owner)||!item.CanInteract(_owner))return false;
            if(_owner.AnimalConfigId==1005&&item is IWeaponItem&&item is not BasketballWeapon)return _owner.Seagull&&_owner.Seagull.RejectHeavyWeapon(item);
            if(HeldItem!=null){var old=ReleaseItem();old.OnDropped(new Vector3(transform.position.x,.5f,transform.position.z)-transform.forward*.65f);}
            Equip(item);return true;
        }
        public bool TryLift(AnimalEntity bestAnimal)
        {
            if(!ArenaWorld.IsAuthoritative||_owner.HasStatus(EAnimalStatus.Crushed)||!bestAnimal||!bestAnimal.CanInteract(_owner))return false;
            if(Vector3.ProjectOnPlane(bestAnimal.transform.position-transform.position,Vector3.up).magnitude>ConfigTables.Tuning.PickupReach)return false;
            if(HeldItem!=null){var old=ReleaseItem();old.OnDropped(transform.position-transform.forward*.65f);}
            bestAnimal.Carry.DropAll();bestAnimal.SetCarried(true);CarriedOpponent=bestAnimal;bestAnimal.transform.position=HoldPosition;
            HoldDuration=Mathf.Max(.1f,_owner.MaxHoldOpponentDuration);HoldRemainingTime=HoldDuration;_charge=0;_aiming=false;
            ArenaAnimals.LuaBridge.LuaCombatBridge.OnOpponentGrabbed(_owner);PublishCarryWindow(true);DrawOpponentTrajectory(_lastAim);return true;
        }
        public void Equip(IThrowableItem item)
        {
            if(_owner&&_owner.AnimalConfigId==1005&&item is ThrowableItemBase heavy&&item is IWeaponItem&&item is not BasketballWeapon){_owner.Seagull?.RejectHeavyWeapon(heavy);return;}
            if (HeldItem != null || CarriedOpponent || item == null) return;
            if(!ArenaWorld.IsAuthoritative||!_owner||_owner.AnimalConfigId==1004)return;
            if(item is ThrowableItemBase pickup&&!pickup.AllowsOwner(_owner))return;
            if(item is FoodItemBase meal&&meal.IsPreferredBy(_owner)){meal.TryConsumeDirectly(_owner);return;}
            if (_owner && _owner.AnimalConfigId == 1005 && item is IWeaponItem && item is not BasketballWeapon) { if (item is ThrowableItemBase tb && _owner.Seagull) _owner.Seagull.RejectHeavyWeapon(tb); return; }
            HeldItem = item; item.OnPickedUp(_owner); _charge = 0;
        }
        public IThrowableItem ReleaseItem() { var result = HeldItem; HeldItem = null;HidePreview(); return result; }
        public bool TryThrow(Vector3 aim)
        {
            if (!ArenaWorld.IsAuthoritative || !_owner.CanAct || (HeldItem == null && !CarriedOpponent)) return false;
            if(_owner.HasStatus(EAnimalStatus.Crushed)&&HeldItem is IWeaponItem)return false;
            if (CarriedOpponent)
            {
                if (HoldRemainingTime <= 0) { ReleaseOpponent(); return false; }
                var opponent = CarriedOpponent;
                // No forward spawn offset, charge multiplier or target-range correction is added to the formula distance.
                var solution = GetOpponentThrowSolution(aim);
                if (!_owner.Stamina.TrySpend(2)) return false;
                CarriedOpponent = null; HoldRemainingTime = 0; PublishCarryWindow(false);
                opponent.transform.position = solution.Origin; opponent.SetCarried(false);
                opponent.Body.position = solution.Origin; opponent.SetStatus(EAnimalStatus.Normal, 0);
                opponent.Movement.ResetControl(); opponent.Flight.Begin(_owner, solution.FlightDuration);
                opponent.Body.linearVelocity = ArenaAnimals.GameMode.ItemBattleWorldController.ScatterLaunch(solution.Velocity);
                EventBus.Instance.Publish(new OpponentThrownEvent { ThrowerId = _owner.EntityId, TargetId = opponent.EntityId,
                    Origin = solution.Origin, Velocity = solution.Velocity });
                HidePreview(); return true;
            }
            if(_itemThrowCooldown>0||AffordableTier<1)return false;
            _charge=Mathf.Min(_charge,ChargeCap);int tier=CurrentChargeTier;
            var velocity = LaunchVelocity(aim);
            if (!_owner.Stamina.TrySpend(tier)) return false;
            var origin=ItemThrowOrigin(velocity);
            var item = ReleaseItem();
            item.GameObject.transform.position = origin;
            if(item is ThrowableItemBase projectile)projectile.LaunchCharged(_owner,velocity,tier,ConfigTables.Tuning.PowerForTier(tier));
            else item.OnThrown(_owner,velocity);
            _itemThrowCooldown=Mathf.Max(0,_owner.ItemThrowCooldown);HidePreview(); return true;
        }
        private Vector3 AssistedDirection(Vector3 aim, out AnimalEntity assistedTarget,bool item=false)
        {
            aim = Vector3.ProjectOnPlane(aim, Vector3.up).normalized;
            if (aim.sqrMagnitude < .01f) aim = transform.forward;
            Vector3 original = aim; float angle = item?ConfigTables.Tuning.ItemSoftAimHalfAngle:ConfigTables.Tuning.SoftAimHalfAngle;float distance=float.MaxValue;
            assistedTarget = null;
            if (!ArenaWorld.Instance) return aim;
            foreach (var other in ArenaWorld.Instance.Animals)
            {
                if (other == _owner || other == CarriedOpponent || !other.IsAlive || other.IsCarried || ItemBattleWorldController.IsHiddenInBush(other.EntityId)) continue;
                var offset = Vector3.ProjectOnPlane(other.transform.position - transform.position, Vector3.up);
                if(offset.sqrMagnitude<.001f)continue;
                if (offset.magnitude > ConfigTables.Tuning.SoftAimRange) continue;
                float candidate = Vector3.Angle(original, offset);
                if (candidate <= angle && (assistedTarget==null||candidate<angle-.01f||Mathf.Abs(candidate-angle)<=.01f&&offset.sqrMagnitude<distance))
                { angle = candidate;distance=offset.sqrMagnitude; aim = offset.normalized; assistedTarget = other; }
            }
            return aim;
        }
        public OpponentThrowSolution GetOpponentThrowSolution(Vector3 aim)
        {
            if (!CarriedOpponent) return default;
            var direction = AssistedDirection(aim, out _);
            return OpponentThrowBallistics.Solve(_owner, CarriedOpponent, HoldPosition, direction);
        }
        public Vector3 LaunchVelocity(Vector3 aim)
        {
            if (CarriedOpponent) return GetOpponentThrowSolution(aim).Velocity;
            var tuning = ConfigTables.Tuning;
            aim = AssistedDirection(aim, out var locked,true);LockedTarget=IsCharging?locked:null;
            if(_lockRing){_lockRing.enabled=LockedTarget;if(LockedTarget)ArenaVisuals.SetCircle(_lockRing,new Vector3(locked.transform.position.x,.08f,locked.transform.position.z),locked.CollisionRadius+.22f);}
            float charge=Mathf.Min(_charge,ChargeCap);
            float lift=tuning.ThrowLift*Mathf.Lerp(tuning.ChargeLightLiftMultiplier,tuning.ChargeFullLiftMultiplier,charge)*Mathf.Max(.1f,_owner.ItemThrowArcMultiplier);
            float flight=ItemFlightTime(lift,ItemThrowOrigin(aim).y);
            float range=Mathf.Lerp(tuning.ChargeLightRange,tuning.ChargeFullRange,charge)*Mathf.Max(.1f,_owner.ItemThrowSpeedMultiplier)*tuning.ThrowSpeed/Mathf.Max(.1f,tuning.ChargeReferenceSpeed);
            return aim*(range/Mathf.Max(.05f,flight))+Vector3.up*lift;
        }
        public Vector3 ItemThrowOrigin(Vector3 velocity)
        {
            var t=ConfigTables.Tuning;var p=transform.position+Vector3.ProjectOnPlane(velocity,Vector3.up).normalized*t.ItemReleaseForward;
            var flat=new Vector3(p.x,0,p.z);if(ArenaWorld.Instance)flat=Vector3.ClampMagnitude(flat,Mathf.Max(.1f,ArenaWorld.Instance.Radius-t.ItemSpawnClearance));
            return new Vector3(flat.x,transform.position.y-_owner.StandingHeight+t.ItemReleaseHeight,flat.z);
        }
        public float ItemFlightTime(float lift,float originY)
        {float gravity=Mathf.Max(.1f,-Physics.gravity.y);return (lift+Mathf.Sqrt(lift*lift+2*gravity*Mathf.Max(.01f,originY-ConfigTables.Tuning.ItemGroundClearance)))/gravity;}
        public Vector3 ItemTrajectoryPoint(Vector3 velocity,float time)=>ItemThrowOrigin(velocity)+velocity*time+.5f*Physics.gravity*time*time;
        private void DrawItemTrajectory(Vector3 velocity)
        {
            if(ArenaAnimals.GameMode.ItemBattleWorldController.SmokeActive){HideTrajectoryVisuals();return;}
            float duration=ItemFlightTime(velocity.y,ItemThrowOrigin(velocity).y);bool clipped=false;Vector3 end=ItemTrajectoryPoint(velocity,duration);_points[0]=ItemThrowOrigin(velocity);
            for (int i = 1; i < _points.Length; i++)
            {
                if(clipped){_points[i]=end;continue;}
                var next=ItemTrajectoryPoint(velocity,duration*i/(_points.Length-1));var delta=next-_points[i-1];
                if(Physics.SphereCast(_points[i-1],ConfigTables.Tuning.ItemGroundClearance,delta.normalized,out var hit,delta.magnitude,(1<<0)|(1<<ArenaBoundaryComp.WallLayer),QueryTriggerInteraction.Ignore))
                {end=_points[i-1]+delta.normalized*hit.distance;next=end;clipped=true;}_points[i]=next;
            }
            PreviewLandingPoint=end;_line.enabled=true;_line.SetPositions(_points);ArenaVisuals.SetCircle(_landingRing,new Vector3(end.x,.07f,end.z),.5f);_landingRing.enabled=true;
        }
        private void DrawOpponentTrajectory(Vector3 aim)
        {
            if(ArenaAnimals.GameMode.ItemBattleWorldController.SmokeActive){HideTrajectoryVisuals();return;}
            if (!CarriedOpponent) return;
            var solution = GetOpponentThrowSolution(aim);
            _points[0] = solution.Origin;
            bool clipped = false; Vector3 end = solution.LandingPoint;
            for (int i = 1; i < _points.Length; i++)
            {
                if (clipped) { _points[i] = end; continue; }
                Vector3 next = solution.PositionAt(solution.FlightDuration * i / (_points.Length - 1));
                var delta = next - _points[i - 1];
                if (Physics.SphereCast(_points[i - 1], CarriedOpponent.CollisionRadius, delta.normalized, out var hit,
                    delta.magnitude, 1 << ArenaBoundaryComp.WallLayer, QueryTriggerInteraction.Ignore))
                { end = _points[i - 1] + delta.normalized * hit.distance; next = end; clipped = true; }
                _points[i] = next;
            }
            PreviewLandingPoint = end;
            _line.enabled = true; _line.SetPositions(_points);
            ArenaVisuals.SetCircle(_landingRing, new Vector3(end.x, .07f, end.z), CarriedOpponent.CollisionRadius);
            _landingRing.enabled = true;
        }
        public void ReleaseOpponent()
        {
            var opponent = CarriedOpponent;
            CarriedOpponent = null; HoldRemainingTime = 0; PublishCarryWindow(false); HidePreview();
            if (!opponent) return;
            Vector3 position = SafeDropPosition(opponent);
            opponent.transform.position = position; opponent.SetCarried(false); opponent.Body.position = position;
            if(!opponent.Body.isKinematic)opponent.Body.linearVelocity = Vector3.zero; opponent.Movement.ResetControl();
            opponent.SetStatus(EAnimalStatus.Normal, 0); // Timeout releases all capture/control locks immediately.
        }
        private Vector3 SafeDropPosition(AnimalEntity opponent)
        {
            float separation = _owner.CollisionRadius + opponent.CollisionRadius + ConfigTables.Tuning.CarryDropClearance;
            Vector3 best = transform.position + transform.forward * separation;
            float bestClearance = float.NegativeInfinity;
            for (int i = 0; i < 8; i++)
            {
                Vector3 direction = Quaternion.AngleAxis(i * 45f, Vector3.up) * transform.forward;
                Vector3 point = Vector3.ProjectOnPlane(transform.position + direction * separation, Vector3.up);
                point = Vector3.ClampMagnitude(point, Mathf.Max(0, ArenaWorld.Instance.Radius - opponent.CollisionRadius - .1f));
                float clearance = float.MaxValue;
                foreach (var animal in ArenaWorld.Instance.Animals)
                {
                    if (animal == opponent || !animal.IsAlive || animal.IsCarried) continue;
                    clearance = Mathf.Min(clearance, Vector3.ProjectOnPlane(point - animal.transform.position, Vector3.up).magnitude - animal.CollisionRadius - opponent.CollisionRadius);
                }
                if (clearance > bestClearance) { bestClearance = clearance; best = point; }
            }
            best.y = opponent.StandingHeight; return best;
        }
        private void PublishCarryWindow(bool active) => EventBus.Instance.Publish(new CarryWindowEvent {
            HolderId = _owner.EntityId, WorldPosition = CarriedOpponent && CarriedOpponent.VisualRig
                ? CarriedOpponent.VisualRig.HeadAnchor.position + Vector3.up * .2f : _owner.VisualRig.HeadAnchor.position + Vector3.up * .2f,
            Remaining = HoldRemainingTime, Duration = HoldDuration, Active = active
        });
        internal void HideTrajectoryVisuals(){LockedTarget=null;if(_lockRing)_lockRing.enabled=false;if(_line)_line.enabled=false;if(_landingRing)_landingRing.enabled=false;}
        private void LateUpdate(){if(ArenaAnimals.GameMode.ItemBattleWorldController.SmokeActive)HideTrajectoryVisuals();}
        private void HidePreview()
        {
            _aiming = false;
            _charge=0;LockedTarget=null;if(_lockRing)_lockRing.enabled=false;
            if (_line) _line.enabled = false;
            if (_landingRing) _landingRing.enabled = false;
        }
        public void DropAll()
        {
            if (HeldItem != null)
            {
                var item = ReleaseItem();
                if (item.GameObject) item.OnDropped(transform.position + transform.right);
            }
            if (CarriedOpponent) ReleaseOpponent();
            HidePreview(); _charge = 0;
        }
    }
}
