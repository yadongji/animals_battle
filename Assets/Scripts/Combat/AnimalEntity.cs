using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Config.Gen;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Combat
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class AnimalEntity : MonoBehaviour, IDamageable,IInteractable
    {
        public int EntityId { get; private set; }
        public int AnimalConfigId { get; private set; }
        public float MaxHp { get; private set; }
        public float CurrentHp { get; private set; }
        public float MoveSpeed { get; private set; }
        public float Mass => Body ? Body.mass : Definition.mass;
        public float ThrowPower => _throwOverride != null && _throwOverride.ThrowPowerOverride > 0
            ? _throwOverride.ThrowPowerOverride : Definition.throw_power;
        private float BaseHoldOpponentDuration => _throwOverride != null && _throwOverride.MaxHoldDurationOverride > 0
            ? _throwOverride.MaxHoldDurationOverride : Definition.max_hold_opponent_duration > 0
                ? Definition.max_hold_opponent_duration : ConfigTables.Tuning.MaxHoldOpponentDuration;
        public float MaxHoldOpponentDuration=>BaseHoldOpponentDuration*(Roguelike?Roguelike.HoldDurationMultiplier:1);
        public float CollisionRadius => _capsule ? _capsule.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z) : .5f;
        public float StandingHeight => (_capsule ? Mathf.Max(_capsule.height * transform.lossyScale.y * .5f, CollisionRadius) : .8f) + Physics.defaultContactOffset;
        public float SpecialGauge;
        [Header("Item throw tuning (0 loads animal config; editable during Play)")]
        [Range(0,3)]public float ItemThrowSpeedMultiplier;
        [Range(0,3)]public float ItemThrowArcMultiplier;
        [Header("Combat rhythm (0 loads per-animal ArenaTuning defaults)")]
        [Min(0)]public float MeleeAttackCooldown;
        [Min(0)]public float ItemThrowCooldown;
        public float MeleeDamageMultiplier=>(ConfigTables.Tuning.GetCombatRhythm(AnimalConfigId)?.MeleeDamageMultiplier??1)*(Roguelike?Roguelike.OverloadAttackMultiplier:1);
        public float MeleeReach=>ConfigTables.Tuning.GetMeleeReach(AnimalConfigId);
        public int FoodMorphItemId{get;private set;}
        public float FoodMorphRemaining{get;private set;}
        public bool IsAlive => !_eliminated && CurrentHp > 0;
        public bool IsRestingSpectator { get; private set; }
        public int RestSeatIndex { get; private set; } = -1;
        public bool IsCarried { get; private set; }
        public bool IsInvulnerable => (Movement && Movement.IsInvulnerable)||(ActiveProp&&ActiveProp.IsRocketRiding);
        public bool CanAct => IsAlive && !IsCarried && !RestChair && !(ActiveProp&&(ActiveProp.IsRocketRiding||ActiveProp.Batch2.IsConfined)) && !(Chaos&&Chaos.IsDragged) && !(Panda&&Panda.IsRolling) && !(Beetle&&(Beetle.IsRebuilding||Beetle.IsBiting||Beetle.IsPouncing)) && !(Cat&&(Cat.IsBurying||Cat.IsKicking||Cat.IsOverloaded)) && (CurrentStatus == EAnimalStatus.Normal||CurrentStatus==EAnimalStatus.Crushed);
        public RestChairInteractable RestChair{get;internal set;}
        private bool _remoteRestingChair;private float _remoteCrushedUntil;
        public bool IsRestingAtChair=>RestChair||_remoteRestingChair;
        public string PromptText=>"E 抓起 "+Definition.display_name;public int Priority=>300;public Vector3 InteractionPoint=>VisualRig.HeadAnchor.position;
        public bool CanInteract(AnimalEntity actor)=>actor&&actor!=this&&actor.CanAct&&!actor.HasStatus(EAnimalStatus.Crushed)&&CanBeLifted&&!actor.CarriedOpponent;
        public void OnInteract(AnimalEntity actor)=>actor.Carry.TryLift(this);
        public bool CanBeLifted => IsAlive && !IsCarried && !(ActiveProp&&(ActiveProp.IsRocketRiding||ActiveProp.Batch2.IsConfined)) && !HasStatus(EAnimalStatus.Thrown) &&
            (((!ItemBattleRules.Enabled||ComedyLabController.IsActive)&&HasStatus(EAnimalStatus.Stun)) || HasStatus(EAnimalStatus.Sleep) || HasStatus(EAnimalStatus.Crushed) ||
             HasStatus(EAnimalStatus.Stuck) || HasStatus(EAnimalStatus.Exhausted)||(Cat&&Cat.IsBurying));
        public EAnimalStatus CurrentStatus { get; private set; }
        public Rigidbody Body { get; private set; }
        private Vector3 _remoteVisualVelocity;
        public Vector3 PresentationVelocity=>ArenaWorld.IsAuthoritative?(Body?Body.linearVelocity:Vector3.zero):_remoteVisualVelocity;
        public AnimalStaminaComp Stamina { get; private set; }
        public AnimalMovementComp Movement { get; private set; }
        public AnimalCarryComp Carry { get; private set; }
        public AnimalAttackComp Attack { get; private set; }
        public AnimalPandaPassiveComp Panda { get; private set; }
        public AnimalBeetlePassiveComp Beetle{get;private set;}
        public AnimalCatPassiveComp Cat{get;private set;}
        public AnimalSquirrelPassiveComp Squirrel{get;private set;}
        public AnimalActivePropComp ActiveProp{get;private set;}
        internal AnimalDigestionComp Digestion{get;private set;}
        public AnimalSeagullPassiveComp Seagull{get;private set;}
        public AnimalDebtComp Debt { get; private set; }
        public AnimalThrownImpactComp Flight { get; private set; }
        public AnimalVisualRig VisualRig { get; private set; }
        public AnimalComedyPropAttachComp ComedyProps{get;private set;}
        public AnimalCatSkinComp CatSkin{get;private set;}public byte CatSkinId=>CatSkin?CatSkin.SkinId:(byte)0;public void SetCatSkin(byte id){if(CatSkin&&IsAlive)CatSkin.Apply(id);}
        public AnimalHatVisual Hat{get;private set;}public byte HatId=>Hat?Hat.HatId:(byte)0;
        public void SetHat(byte id){if(Hat)Hat.SetHat(id);} public ArenaAnimals.Network.CosmeticLoadout Cosmetics=>Hat?Hat.Loadout:default;public void SetCosmetics(ArenaAnimals.Network.CosmeticLoadout value){if(Hat)Hat.SetLoadout(value);}
        public AnimalChaosPropComp Chaos{get;private set;}
        public AnimalStudyStatusComp StudyStatus{get;private set;}
        public PaperStainOverlayComp Stains{get;private set;}
        public BossAccessoryLayer BossAccessories{get;private set;}
        private byte _bossSnapshotState;
        public byte BossAccessoryState=>BossAccessories?BossAccessories.State:_bossSnapshotState;
        internal void BindBossAccessories(BossAccessoryLayer layer){BossAccessories=layer;if(!ArenaWorld.IsAuthoritative)layer.ApplyRemote(_bossSnapshotState);}
        public void ApplyBossAccessorySnapshot(byte state){_bossSnapshotState=state;if(BossAccessories)BossAccessories.ApplyRemote(state);}
        public AnimalRoguelikeComp Roguelike {get;private set;}
        public float GameplayScale { get; private set; } = 1f;
        public AnimalConfig Definition { get; private set; }
        public IThrowableItem HeldItem => Carry ? Carry.HeldItem : null;
        public AnimalEntity CarriedOpponent => Carry ? Carry.CarriedOpponent : null;
        public List<int> EquippedCardIds { get; } = new(3);
        private readonly float[] _statusTimers = new float[10];
        private CapsuleCollider _capsule;
        private float _baseCapsuleRadius, _baseCapsuleHeight;
        private Vector3 _baseCapsuleCenter;
        private AnimalThrowOverride _throwOverride;
        private bool _eliminated;
        private float _speedTimer, _speedMultiplier = 1f, _lastEmote = -10f;
        public float EffectiveSpeed => MoveSpeed * (ActiveProp?ActiveProp.SpeedMultiplier:1) * (Chaos?Chaos.SpeedFactor:1) * (StudyStatus?StudyStatus.SpeedFactor:1) * (Roguelike?Roguelike.OverloadMoveMultiplier:1) * (_speedTimer > 0 ? _speedMultiplier : 1f) *
            (Debt && Debt.IsActive ? Debt.SpeedMultiplier : 1f) *
            (Carry && Carry.CarriedOpponent ? ConfigTables.Tuning.CarryMoveMultiplier : 1f) *
            (AnimalBeetlePassiveComp.FindBiter(this)?AllStarCombatTuning.Current.BiteDragMultiplier:1f);

        public void Initialize(int entityId, int animalConfigId)
        {
            EntityId = entityId; AnimalConfigId = animalConfigId;
            Roguelike=GetComponent<AnimalRoguelikeComp>();if(!Roguelike)Roguelike=gameObject.AddComponent<AnimalRoguelikeComp>();Roguelike.ResetModifiers();
            Definition = ConfigTables.Animals[animalConfigId];
            var rhythm=ConfigTables.Tuning.GetCombatRhythm(animalConfigId);
            if(MeleeAttackCooldown<=0)MeleeAttackCooldown=rhythm?.MeleeAttackCooldown??ConfigTables.Tuning.AttackCooldown;
            if(ItemThrowCooldown<=0)ItemThrowCooldown=rhythm?.ItemThrowCooldown??2;
            if(ItemThrowSpeedMultiplier<=0)ItemThrowSpeedMultiplier=Definition.item_throw_speed_multiplier>0?Definition.item_throw_speed_multiplier:1;
            if(ItemThrowArcMultiplier<=0)ItemThrowArcMultiplier=Definition.item_throw_arc_multiplier>0?Definition.item_throw_arc_multiplier:1;
            _throwOverride = ConfigTables.Tuning.GetThrowOverride(animalConfigId);
            _capsule = GetComponent<CapsuleCollider>();
            transform.localScale = Vector3.one;
            if (_capsule) { _baseCapsuleRadius = _capsule.radius; _baseCapsuleHeight = _capsule.height; _baseCapsuleCenter = _capsule.center; }
            VisualRig = GetComponent<AnimalVisualRig>() ?? gameObject.AddComponent<AnimalVisualRig>();
            VisualRig.EnsureHierarchy(ConfigTables.Tuning.CarryHeight);
            // A prefab's preview props may live below VisualRoot and be removed by
            // ApplyModel later in this initialization. Keep the live state bridge
            // on the stable entity root so remote held/carry poses cannot lose it.
            ComedyProps=GetComponent<AnimalComedyPropAttachComp>()??gameObject.AddComponent<AnimalComedyPropAttachComp>();ComedyProps.Initialize(this);
            MaxHp = CurrentHp = Definition.max_hp; MoveSpeed = Definition.move_speed;
            Body = GetComponent<Rigidbody>(); Body.mass = Definition.mass;
            Body.constraints = RigidbodyConstraints.FreezeRotation;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Movement = gameObject.AddComponent<AnimalMovementComp>(); Movement.Initialize(this);
            Stamina = gameObject.AddComponent<AnimalStaminaComp>(); Stamina.Initialize(this);
            Carry = gameObject.AddComponent<AnimalCarryComp>(); Carry.Initialize(this);
            Attack = gameObject.AddComponent<AnimalAttackComp>(); Attack.Initialize(this);
            Debt = gameObject.AddComponent<AnimalDebtComp>(); Debt.Initialize(this);
            Flight = gameObject.AddComponent<AnimalThrownImpactComp>(); Flight.Initialize(this);
            Digestion=gameObject.AddComponent<AnimalDigestionComp>();Digestion.Initialize(this);
            ActiveProp=gameObject.AddComponent<AnimalActivePropComp>();ActiveProp.Initialize(this);
            if(ItemBattleRules.Enabled){var propFx=new GameObject("ItemBattle_ActorFX");propFx.transform.SetParent(ArenaWorld.Instance&&ArenaWorld.Instance.InteractableGroup?ArenaWorld.Instance.InteractableGroup:transform,false);ArenaSceneLayers.StampInteractable(propFx);ActiveProp.Presentation=propFx.AddComponent<ItemBattleActorPresentation>();ActiveProp.Presentation.Initialize(this);}
            gameObject.AddComponent<ComedyWallBounceObserver>();
            if (animalConfigId == 1001) { Panda = gameObject.AddComponent<AnimalPandaPassiveComp>(); Panda.Initialize(this); }
            if(animalConfigId==1002){Beetle=gameObject.AddComponent<AnimalBeetlePassiveComp>();Beetle.Initialize(this);}
            if(animalConfigId==1003){Squirrel=gameObject.AddComponent<AnimalSquirrelPassiveComp>();Squirrel.Initialize(this);}
            if(animalConfigId==1004){Cat=gameObject.AddComponent<AnimalCatPassiveComp>();Cat.Initialize(this);}
            if(animalConfigId==1005){Seagull=gameObject.AddComponent<AnimalSeagullPassiveComp>();Seagull.Initialize(this);}
            var swapper = GetComponent<AnimalModelSwapper>() ?? gameObject.AddComponent<AnimalModelSwapper>();
            swapper.FallbackAnimalConfigId = animalConfigId; swapper.ApplyModel();
            GetComponent<AnimalVisualController>().BindOwner(this);
            StudyStatus=gameObject.AddComponent<AnimalStudyStatusComp>();StudyStatus.Initialize(this);
            Stains=gameObject.AddComponent<PaperStainOverlayComp>();Stains.Initialize(this);
            Chaos=gameObject.AddComponent<AnimalChaosPropComp>();Chaos.Initialize(this);
            gameObject.AddComponent<AllStarPresentation>().Initialize(this);
            if(Seagull)gameObject.AddComponent<RoosterCombatPresentation>().Initialize(this);
            if(Squirrel)gameObject.AddComponent<SquirrelStashVisual>().Initialize(this);
            Hat=gameObject.AddComponent<AnimalHatVisual>();Hat.Initialize(this);if(animalConfigId==1004){CatSkin=gameObject.AddComponent<AnimalCatSkinComp>();CatSkin.Initialize(this);}
        }
        public void Tick(float dt)
        {
            if(ActiveProp)ActiveProp.Tick(dt);
            if (!IsAlive) return;
            if(Panda)Panda.TickRoll(dt);
            if(Panda&&!ComedyLabController.IsActive)Panda.Tick(dt);
            for (int i = 1; i < _statusTimers.Length; i++) _statusTimers[i] = Mathf.Max(0, _statusTimers[i] - dt);
            RefreshStatus(); _speedTimer -= dt;
            Stamina.Tick(dt); Attack.Tick(dt); Movement.TickTimers(dt); Carry.Tick(dt); Debt.Tick(dt);
            Flight.Tick(dt);
            if(StudyStatus)StudyStatus.Tick(dt);
            if(Beetle)Beetle.Tick(dt);
            if(!ComedyLabController.IsActive){if(Cat)Cat.Tick(dt);if(Seagull)Seagull.Tick(dt);}else{if(Cat)Cat.TickLab(dt);if(Seagull)Seagull.Tick(dt);}
        }
        public void BeginFoodMorph(int foodId,float duration)
        {
            if(!ArenaWorld.IsAuthoritative||!IsAlive)return;FoodMorphItemId=foodId;FoodMorphRemaining=Mathf.Max(.1f,duration);
            EventBus.Instance.Publish(new FoodMorphEvent{EntityId=EntityId,FoodId=foodId,Duration=FoodMorphRemaining});
        }
        private void Update()
        {
            if(!ArenaWorld.IsAuthoritative||FoodMorphRemaining<=0)return;
            FoodMorphRemaining=Mathf.Max(0,FoodMorphRemaining-Time.deltaTime);if(FoodMorphRemaining==0)FoodMorphItemId=0;
        }
        public void Consume(PlayerInputCommand command, float dt)
        {
            if (!IsAlive || IsCarried) return;
            if(command.UseActivePropPressed&&ActiveProp)ActiveProp.TryUse(command);
            if(ActiveProp&&ActiveProp.IsRocketRiding)return;
            if(ActiveProp&&ActiveProp.Batch2.PhysicsDrive(command.MoveAxis,dt)){if(ActiveProp.Batch2.CarRemaining>0)Carry.Process(command,dt);return;}
            if(command.AttackPressed&&AnimalBeetlePassiveComp.ConsumeEscape(this))command.AttackPressed=command.AttackHeld=false;
            if(Beetle&&Beetle.IsBiting)return;
            if(Beetle&&Beetle.PhysicsPounce(dt))return;
            if(RestChair)
            {
                if(command.InteractPressed||command.MoveAxis.sqrMagnitude>.01f||command.AttackPressed||command.DodgeOrBlockPressed||command.InteractOrThrowPressed)
                {RestChair.Leave();command.InteractPressed=false;}
                else return;
            }
            Movement.SetInput(ActiveProp&&ActiveProp.BlocksMovement?Vector2.zero:command.MoveAxis, command.AimDirection);
            if(HeldItem is LaserPointerItem laser)laser.SetAim(command.AttackHeld||command.AttackPressed,command.AimDirection,command.HasAimPoint?command.AimWorldPoint:transform.position+command.AimDirection.normalized*6);
            if (CanAct)
            {
                if (command.AttackPressed&&!(HeldItem is LaserPointerItem)) Attack.TryAttack();
                else if (command.DodgeOrBlockPressed&&!(ActiveProp&&ActiveProp.BlocksDodge)) Attack.TryDefend();
            }
            Carry.Process(command, dt);
            if(RestChair||(Beetle&&(Beetle.IsBiting||Beetle.PhysicsPounce(dt))))return;
            if(ActiveProp&&(ActiveProp.RootedRemaining>0||ActiveProp.TaserRemaining>0)){Movement.PhysicsTick(dt);return;}
            if(Panda&&Panda.IsRolling){Panda.PhysicsRoll();return;}
            if(Seagull&&Seagull.IsGliding){Seagull.PhysicsFlight();return;}
            if(Chaos&&Chaos.PhysicsDrag())return;
            if(Cat&&Cat.PhysicsAbility(dt))return;
            Movement.PhysicsTick(dt);
        }
        public bool HasStatus(EAnimalStatus status) => status != EAnimalStatus.Normal && _statusTimers[(int)status] > 0;
        public void SetStatus(EAnimalStatus status, float seconds)
        {
            if (!IsAlive) return;
            if(Seagull&&seconds>0&&(status==EAnimalStatus.Stun||status==EAnimalStatus.Sleep||status==EAnimalStatus.Thrown||status==EAnimalStatus.Stuck))Seagull.Cancel();
            if(status!=EAnimalStatus.Normal&&seconds>0&&!(status==EAnimalStatus.Stun&&AnimalBeetlePassiveComp.GlueHolds(this)))AnimalBeetlePassiveComp.DetachFor(this,true);
            if(Cat&&(status==EAnimalStatus.Stun||status==EAnimalStatus.Sleep||status==EAnimalStatus.Stuck||status==EAnimalStatus.Thrown||status==EAnimalStatus.Slipping))Cat.CancelBury();
            if (status == EAnimalStatus.Normal) System.Array.Clear(_statusTimers, 0, _statusTimers.Length);
            else _statusTimers[(int)status] = Mathf.Max(_statusTimers[(int)status], seconds);
            // Reapplying a book/environment crush must cancel an older chair-only pose,
            // even if CurrentStatus was already Crushed and no status-change event fires.
            if(ArenaWorld.IsAuthoritative&&status==EAnimalStatus.Crushed&&seconds>0)AnimalEffects.Cue(this,ComedyCueKinds.StandardCrush,"",seconds);
            RefreshStatus();
        }
        public void ClearStatus(EAnimalStatus status) { _statusTimers[(int)status] = 0; RefreshStatus(); }
        private void RefreshStatus()
        {
            // Strong control effects take priority; exhaustion never erases an existing stun/sleep.
            EAnimalStatus next = EAnimalStatus.Normal;
            for (int i = _statusTimers.Length - 1; i >= 1; i--) if (_statusTimers[i] > 0) next = (EAnimalStatus)i;
            if (next == CurrentStatus) return;
            CurrentStatus = next;
            EventBus.Instance.Publish(new AnimalStatusEvent { EntityId = EntityId, Status = next });
            ArenaAnimals.LuaBridge.LuaCombatBridge.OnStatusChanged(this);
        }
        public void ApplyHpDelta(float delta)
        {
            if (!IsAlive) return;
            CurrentHp = Mathf.Clamp(CurrentHp + delta, 0, MaxHp);
            if (CurrentHp <= 0) Eliminate("体力不支");
        }
        public void ApplySpeed(float multiplier, float seconds) { _speedMultiplier = multiplier; _speedTimer = seconds; }
        public void ApplyScaleDelta(float delta)
        {
            var factor = Mathf.Clamp(1f + delta, .5f, 2f);
            var size = Mathf.Clamp(GameplayScale * factor, .4f, 2.2f);
            GameplayScale = size;
            // Keep card-driven size and mass effects while never scaling the physical root transform.
            if (_capsule) { _capsule.radius = _baseCapsuleRadius * size; _capsule.height = _baseCapsuleHeight * size; _capsule.center = _baseCapsuleCenter * size; }
            Body.mass = Mathf.Max(.2f, Definition.mass * size);
            VisualRig.SetGameplayScale(size*(Beetle?Beetle.VisualScale:1));
        }
        public void ApplyKnockback(Vector3 direction, float force)
        {
            if (!IsAlive || IsCarried || force <= 0 || (Roguelike&&Roguelike.PreventKnockback)) return;
            if(!AnimalBeetlePassiveComp.GlueHolds(this))AnimalBeetlePassiveComp.DetachFor(this,false);
            Chaos?.CancelDrag();
            Cat?.CancelBury();
            Cat?.InterruptMotion();
            RestChair?.Interrupt();if(Body.isKinematic)return;
            var flat = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            // Replace residual horizontal motion so a hit has a clean, mass-dependent launch impulse.
            Body.linearVelocity=Vector3.zero;
            Body.AddForce((flat + Vector3.up * ConfigTables.Tuning.KnockbackUpwardLift) * force, ForceMode.Impulse);
            Movement.LoseControl(ConfigTables.Tuning.KnockbackControlDelay);
            if(force>=ArenaSessionTuning.Current.HeavyKnockbackThreshold)ArenaAnimals.LuaBridge.LuaCombatBridge.OnDodgeOrKnockback(this,1);
        }
        public void SetCarried(bool value)
        {
            if(value)AnimalBeetlePassiveComp.DetachFor(this,false);
            IsCarried = value;if(value)Chaos?.CancelDrag();
            if (value)
            {
                Cat?.CancelBury();
                Cat?.InterruptMotion();
                Panda?.Wake(false);Seagull?.Cancel();RestChair?.Leave();
                Flight?.CancelFlight(); Movement?.ResetControl();
                Body.linearVelocity = Vector3.zero; Body.angularVelocity = Vector3.zero;
            }
            Body.isKinematic = value || _eliminated;
            foreach (var col in GetComponents<Collider>()) col.enabled = !value && !_eliminated;
        }
        public int GetCardLevel(int cardId){int level=0;foreach(int id in EquippedCardIds)if(id==cardId)level++;return level;}
        private void Eliminate(string reason)
        {
            if (_eliminated) return;
            AnimalBeetlePassiveComp.DetachFor(this,false);
            EventBus.Instance.Publish(new ActorFinalAppearanceEvent{EntityId=EntityId});
            Vector3 eliminatedAt=Body?Body.position:transform.position;
            _eliminated = true; Carry?.DropAll();
            FoodMorphItemId=0;FoodMorphRemaining=0;
            RestChair?.Leave();Seagull?.Cancel();Beetle?.BreakBall();Beetle?.CancelTransientState();
            // A victim may die while carried through an authoritative HP change. Clear both references first.
            if(ArenaWorld.Instance)foreach(var holder in ArenaWorld.Instance.Animals)
                if(holder&&holder.CarriedOpponent==this)holder.Carry.ReleaseOpponent();
            IsCarried=false;Flight?.CancelFlight();Movement?.ResetControl();
            System.Array.Clear(_statusTimers,0,_statusTimers.Length);RefreshStatus();Debt?.Clear();
            if(Body){if(!Body.isKinematic){Body.linearVelocity=Vector3.zero;Body.angularVelocity=Vector3.zero;}Body.isKinematic=true;Body.useGravity=false;Body.detectCollisions=false;}
            foreach(var col in GetComponentsInChildren<Collider>(true))col.enabled=false;
            bool deferBenchForFinalSlowMo = false;
            bool triggerLocalKillSlowMo = false;
            if (ArenaWorld.IsAuthoritative && ArenaWorld.IsHumanPlaySession && ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance != null)
            {
                int aliveRemaining = 0;
                if (ArenaWorld.Instance)
                    for (int i = 0; i < ArenaWorld.Instance.Animals.Count; i++)
                        if (ArenaWorld.Instance.Animals[i] && ArenaWorld.Instance.Animals[i].IsAlive) aliveRemaining++;
                if (aliveRemaining <= 1) deferBenchForFinalSlowMo = true;
                else if (ArenaAnimals.Presentation.ArenaKoSlowMoController.IsLocalPlayerAttackerFor(EntityId)) triggerLocalKillSlowMo = true;
            }
            if(!deferBenchForFinalSlowMo && RestBench.Instance)RestBench.Instance.SeatEliminated(this);
            EventBus.Instance.Publish(new AnimalEliminatedEvent { EntityId = EntityId, Reason = reason,ArenaPosition=eliminatedAt });
            if(deferBenchForFinalSlowMo)ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance.BeginFinalKoSlowMo(this, eliminatedAt);
            else if(triggerLocalKillSlowMo)ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance.TriggerLocalKillSlowMo(eliminatedAt);
        }
        internal void EnterRestSeat(int index,Transform seat)
        {
            if(!seat)return;
            if(!_eliminated){_eliminated=true;CurrentHp=0;}
            IsRestingSpectator=true;RestSeatIndex=index;
            var position=seat.position+Vector3.up*StandingHeight;
            transform.SetPositionAndRotation(position,seat.rotation);Body.position=position;Body.rotation=seat.rotation;
        }
        /// <summary>纯客户端模式：消费 Host 广播的 EntitySnapshot 同步表现状态（不触发权威结算）。</summary>
        public void SyncFromRemoteSnapshot(ArenaAnimals.Network.EntitySnapshot snap)
        {
            ActiveProp?.ApplyRemote(snap);_remoteVisualVelocity=snap.Velocity;if(Hat)Hat.ApplySnapshot(snap.Cosmetics);CatSkin?.Apply(snap.CatSkinId);Cat?.ApplyRemoteLocomotion(snap.CatRunBlend,snap.CatRunSkid,snap.CatSmug,snap.CatRunFacing);
            Chaos?.ApplyRemote(snap.PlungerFaceRemaining,snap.PlungerDragRemaining,snap.PlungerDragSourceId);
            Beetle?.ApplyRemote(snap.ShibaInflate,snap.ShibaSmirk,snap.ShibaDeflate);Beetle?.ApplyRemotePounce(snap.ShibaPouncePhase,snap.ShibaPounceRemaining,snap.ShibaPounceDirection);Squirrel?.ApplyRemote(snap.StoredNuts);Seagull?.ApplyRemote(snap.RoosterKick,snap.RoosterDash,snap.RoosterSlam,snap.RoosterCooldown);
            if(snap.GameplayScale>0&&Mathf.Abs(snap.GameplayScale-GameplayScale)>.001f)ApplyScaleDelta(snap.GameplayScale/Mathf.Max(.01f,GameplayScale)-1);
            Cat?.ApplyRemote(snap.CatAction,snap.CatActionAge,snap.CatFocus,snap.CatOverloadRemaining);
            IsCarried=snap.IsCarried;if(Roguelike){Roguelike.PddLockRemaining=snap.PddLockRemaining;Roguelike.CarnivalBuffRemaining=snap.CarnivalBuffRemaining;Roguelike.InfiniteStamina=snap.CarnivalBuffRemaining>0;}
            CurrentHp = snap.Hp;
            if (snap.MaxHp > 0) MaxHp = snap.MaxHp;
            _eliminated = snap.IsRestingSpectator || snap.Hp <= 0f;
            SpecialGauge = snap.SpecialGauge;
            CurrentStatus = snap.Status;
            // A breaking-chair bonk explicitly restores an upright short stun on the host.
            // Do not resurrect an older flattened pose while that collar snapshot arrives.
            bool chairBonk=snap.BrokenChairRemaining>0&&snap.Status==EAnimalStatus.Stun;
            bool preserveCrush=!chairBonk&&_statusTimers[(int)EAnimalStatus.Crushed]>0&&Time.time<_remoteCrushedUntil;
            System.Array.Clear(_statusTimers,0,_statusTimers.Length);
            if(snap.Status!=EAnimalStatus.Normal)_statusTimers[(int)snap.Status]=.1f;
            if(snap.Status==EAnimalStatus.Crushed){if(!preserveCrush)_remoteCrushedUntil=Time.time+ArenaCombatFeedbackTuning.Current.FlattenDuration;}
            else if(snap.Status!=EAnimalStatus.Normal&&preserveCrush)_statusTimers[(int)EAnimalStatus.Crushed]=.1f;
            else _remoteCrushedUntil=0;
            _remoteRestingChair=snap.IsRestingChair;
            FoodMorphItemId = snap.FoodMorphItemId;
            FoodMorphRemaining = snap.FoodMorphRemaining;
            EquippedCardIds.Clear();
            if (snap.CardA > 0) EquippedCardIds.Add(snap.CardA);
            if (snap.CardB > 0) EquippedCardIds.Add(snap.CardB);
            if (snap.CardC > 0) EquippedCardIds.Add(snap.CardC);
            if (Roguelike) Roguelike.OverloadStacks = snap.OverloadStacks;
        }
        public bool TryTriggerEmote(int id)
        {
            int normalized = EmoteArtLibrary.NormalizeEmoteId(id);
            if (normalized == 0 || Time.time - _lastEmote < ConfigTables.Tuning.EmoteCooldown) return false;
            _lastEmote = Time.time;
            EventBus.Instance.Publish(new AnimalEmoteEvent { EntityId = EntityId, EmoteId = normalized });
            return true;
        }
        public void EquipItem(IThrowableItem item) => Carry.Equip(item);
        public IThrowableItem ReleaseHeldItem() => Carry.ReleaseItem();
    }
}
