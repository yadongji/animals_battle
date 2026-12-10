using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Config.Gen;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
using ArenaAnimals.LuaBridge;

namespace ArenaAnimals.GameMode
{
    public sealed class ArenaWorld : MonoBehaviour
    {
        public static ArenaWorld Instance { get; private set; }
        public static bool IsAuthoritative => GameEntry.Instance && GameEntry.Instance.NetService != null && GameEntry.Instance.NetService.IsHost;
        public readonly List<AnimalEntity> Animals = new(5);
        public readonly List<ThrowableItemBase> Items = new(64);
        public ArenaMapConfig Map { get; private set; }
        public float Radius { get; private set; }
        public bool InCombat => GameEntry.Instance && GameEntry.Instance.Match.CurrentPhase == EMatchPhase.Combat;
        public AnimalEntity LocalPlayer
        {
            get
            {
                int localId = GameEntry.Instance?.NetService != null ? GameEntry.Instance.NetService.LocalEntityId : 1;
                for (int i = 0; i < Animals.Count; i++) if (Animals[i] && Animals[i].EntityId == localId) return Animals[i];
                return Animals.Count > 0 ? Animals[0] : null;
            }
        }
        public Transform RoundRoot => _roundRoot;
        public void ApplyMapConfig(ArenaMapConfig config){if(config!=null){Map=config;Radius=config.disc_radius;}}
        private readonly PlayerInputCommand[] _commands = new PlayerInputCommand[6];
        private readonly List<EntitySnapshot> _snapshotEntities = new(5);
        private readonly List<ItemSnapshot> _snapshotItems = new(64);
        private readonly List<SmellZoneSnapshot> _snapshotZones=new(16);
        private readonly List<BeetleBallSnapshot> _snapshotBalls=new(32);
        private readonly List<Rigidbody> _frozenBodies=new(16);
        private bool _roundFrozen;
        private bool _koFinishPending;
        private int _koFinishWinner;
        public bool IsKoFinishPending => _koFinishPending;
        private ArenaItemSpawner _spawner;
        private ItemBattleWorldController _itemBattle;
        private Transform _roundRoot;
        private Transform _characterRoot,_interactableRoot;
        internal Transform CharacterGroup=>_characterRoot;
        internal Transform InteractableGroup=>_interactableRoot;
        private int _selectedAnimal = 1001, _opponents = 4;
        private LobbyState _lobbyRoster;
        public void ConfigureLobbyRoster(LobbyState state){_lobbyRoster=state;_selectedAnimal=state.Slot1.AnimalConfigId;_opponents=4;}
        private ArenaBoundaryComp _boundary;
        private float _hudTimer, _snapshotTimer;
        private uint _tick;
        public void Initialize()
        {
            Instance = this; Map = ConfigTables.Maps[4000];
            Radius = Map.disc_radius; _boundary = ArenaBoundaryComp.Ensure(Radius);
            RestBench.Ensure(Radius);
            GameEntry.Instance.NetService.OnHostReceiveInput += ReceiveInput;
            GameEntry.Instance.NetService.OnEmoteBroadcastReceived += ReceiveEmote;
            GameEntry.Instance.NetService.OnHumanSlotChanged += OnHumanSlotChanged;
            EventBus.Instance.Subscribe<ArenaControlRequest>(OnControl);
            EventBus.Instance.Subscribe<HitFeedbackEvent>(ForwardHitCue);
            EventBus.Instance.Subscribe<AnimalAttackEvent>(ForwardAttackCue);
            EventBus.Instance.Subscribe<CardTriggeredEvent>(ForwardCardCue);
            EventBus.Instance.Subscribe<FoodMorphEvent>(ForwardMorphCue);
            EventBus.Instance.Subscribe<AnimalAbilityCue>(ForwardAbilityCue);
            EventBus.Instance.Subscribe<DraftSnapshot>(ForwardDraftCue);
            EventBus.Instance.Subscribe<AnimalComedyMetricEvent>(ForwardComedyMetric);EventBus.Instance.Subscribe<CosmeticAppearanceEvent>(ForwardCosmetic);
        }
        private void ForwardCosmetic(CosmeticAppearanceEvent e){if(IsAuthoritative)GameEntry.Instance.NetService.BroadcastCombatCue(new CombatCuePacket{CueType=ECombatCueType.CosmeticBreak,EntityId=e.EntityId,IntA=unchecked((int)e.Loadout.Packed),BoolA=e.PlayBreak,Direction=e.Direction});} private void ForwardComedyMetric(AnimalComedyMetricEvent e){if(IsAuthoritative)GameEntry.Instance.NetService.BroadcastCombatCue(new CombatCuePacket{CueType=ECombatCueType.ComedyMetric,EntityId=e.EntityId,OtherEntityId=e.TargetId,IntA=(int)e.Kind,FloatA=e.Value});}
        public void ClearForRemoteClient()
        {
            foreach (var animal in Animals) if (animal) LuaCombatBridge.UnregisterActor(animal);
            foreach (var animal in Animals) if (animal) animal.Carry.DropAll();
            Animals.Clear(); Items.Clear();
            _frozenBodies.Clear(); _roundFrozen = false; _koFinishPending = false; _koFinishWinner = 0;
            ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance?.ResetImmediate();
            if (_roundRoot) { _roundRoot.gameObject.SetActive(false); Destroy(_roundRoot.gameObject); _roundRoot = null; }
            _characterRoot=_interactableRoot=null;
            System.Array.Clear(_commands, 0, _commands.Length);
        }
        private void OnHumanSlotChanged(int entityId, bool isHuman)
        {
            if (!IsAuthoritative) return;
            foreach (var animal in Animals)
            {
                if (!animal || animal.EntityId != entityId) continue;
                var ai = animal.GetComponent<ArenaAIController>();
                if (isHuman && ai) Destroy(ai);
                else if (!isHuman && !ai && entityId > 1) animal.gameObject.AddComponent<ArenaAIController>().Initialize(animal);
            }
        }
        private void ForwardHitCue(HitFeedbackEvent e)
        {
            var net = GameEntry.Instance?.NetService;
            if (net == null || !net.IsHost || !net.IsMultiplayerSession) return;
            net.BroadcastCombatCue(new CombatCuePacket {
                CueType = ECombatCueType.HitFeedback, EntityId = e.TargetId, OtherEntityId = e.AttackerId,
                IntA = (int)e.Kind, IntB = e.ComboIndex, FloatA = e.Damage, FloatB = e.TargetHealing,
                BoolA = e.PhysicalContact, Position = e.Position, Direction = e.Direction
            });
        }
        private void ForwardAttackCue(AnimalAttackEvent e)
        {
            var net = GameEntry.Instance?.NetService;
            if (net == null || !net.IsHost || !net.IsMultiplayerSession) return;
            net.BroadcastCombatCue(new CombatCuePacket {
                CueType = ECombatCueType.AttackSwing, EntityId = e.EntityId, IntA = e.ComboIndex,
                FloatA = e.Reach, BoolA = e.IsWeapon, Direction = e.AttackDirection
            });
        }
        private void ForwardCardCue(CardTriggeredEvent e)
        {
            var net = GameEntry.Instance?.NetService;
            if (net == null || !net.IsHost || !net.IsMultiplayerSession) return;
            net.BroadcastCombatCue(new CombatCuePacket {
                CueType = ECombatCueType.CardTriggered, EntityId = e.EntityId, OtherEntityId = e.OriginEntityId,
                IntA = e.CardId, BoolA = e.TextOnly, Text = e.ShortText
            });
        }
        private void ForwardAbilityCue(AnimalAbilityCue e)
        {
            var net=GameEntry.Instance?.NetService;if(net==null||!net.IsHost||!net.IsMultiplayerSession)return;
            int combo=0;if(e.Kind==AnimalPandaPassiveComp.SpinCueKind){var actor=ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor(e.EntityId);combo=actor&&actor.Panda?actor.Panda.SpinCombo:1;}
            net.BroadcastCombatCue(new CombatCuePacket{CueType=ECombatCueType.AbilityReaction,EntityId=e.EntityId,IntA=e.Kind,IntB=combo,FloatA=e.Duration,Position=e.Position,Text=e.Text});
        }
        private void ForwardMorphCue(FoodMorphEvent e)
        {
            var net = GameEntry.Instance?.NetService;
            if (net == null || !net.IsHost || !net.IsMultiplayerSession) return;
            net.BroadcastCombatCue(new CombatCuePacket { CueType = ECombatCueType.FoodMorph, EntityId = e.EntityId, IntA = e.FoodId, FloatA = e.Duration });
        }
        private void ForwardDraftCue(DraftSnapshot e)
        {
            var net = GameEntry.Instance?.NetService;
            if (net == null || !net.IsHost || !net.IsMultiplayerSession) return;
            net.BroadcastCombatCue(new CombatCuePacket {
                CueType = ECombatCueType.DraftOffer, EntityId = e.DraftId, OtherEntityId = e.Round,
                IntA = e.OfferA, IntB = e.OfferB, IntC = e.OfferC, FloatA = e.Remaining, FloatB = e.Rerolls, BoolA = e.Active
            });
        }
        // Process arguments never change. Cache this once instead of allocating
        // Environment.GetCommandLineArgs() arrays from each gameplay/KO tick.
        private static readonly bool AutomationCliArg=ReadAutomationCliArg();
        public static bool HasAutomationCliArg()=>AutomationCliArg;
        private static bool ReadAutomationCliArg()
        {
            foreach (var arg in System.Environment.GetCommandLineArgs())
                if (!string.IsNullOrEmpty(arg) && arg.StartsWith("-arena", System.StringComparison.Ordinal)) return true;
            return false;
        }
        public static bool IsHumanPlaySession => !GameEntry.LegacyValidation && !HasAutomationCliArg() && !ArenaAnimals.Presentation.ComedyLabController.IsActive;
        private void Start()
        {
            // 正常游玩启动时先进入【游戏模式大厅（选模式 → 匹配/开黑）】，不直接跳选牌开打；
            // 所有 -arena* 命令行自动化测试保持原有直接开局兼容。
            if (!GameEntry.LegacyValidation && !HasAutomationCliArg() && ArenaAnimals.UI.GameModeHubView.Instance)
            {
                ArenaAnimals.UI.GameModeHubView.Instance.Open();
                return;
            }
            StartRound(_selectedAnimal, GameEntry.LegacyValidation ? 1 : _opponents);
        }
        private void OnControl(ArenaControlRequest request)
        {
            if (!IsAuthoritative) return;
            if(GameEntry.Instance.NetService.IsMultiplayerSession)
            {if(request.NextRound&&!GameEntry.Instance.NetService.Lobby.InLobby)GameEntry.Instance.Match.AdvanceRound();return;}
            if (request.NextRound) { GameEntry.Instance.Match.AdvanceRound(); return; }
            StartRound(request.Restart ? _selectedAnimal : request.AnimalId, request.Restart ? _opponents : request.OpponentCount);
        }
        public void StartRound(int animalId, int opponents)
        {
            if (!IsAuthoritative || animalId<1001||animalId>1005||!ConfigTables.Animals.ContainsKey(animalId)) return;
            _selectedAnimal = animalId; _opponents = Mathf.Clamp(opponents, 1, 4);
            GameEntry.Instance.Match.StartNewMatch(true);
        }
        public void PrepareRound()
        {
            EventBus.Instance.Publish(new WorldPresentationResetEvent{RoundId=GameEntry.Instance.Match.DraftId});
            foreach (var animal in Animals) if (animal) LuaCombatBridge.UnregisterActor(animal);
            XLuaManager.Instance.ResetRound();
            // Detach registries before destruction; delayed OnDestroy callbacks can then only remove their own object.
            foreach (var animal in Animals) if (animal) animal.Carry.DropAll();
            Animals.Clear(); Items.Clear();
            _frozenBodies.Clear();_roundFrozen=false;_koFinishPending=false;_koFinishWinner=0;
            ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance?.ResetImmediate();
            if (_roundRoot) { _roundRoot.gameObject.SetActive(false); Destroy(_roundRoot.gameObject); }
            System.Array.Clear(_commands, 0, _commands.Length);
            Radius = Map.disc_radius; _boundary.SetRadius(Radius);
            _roundRoot = ArenaSceneLayers.CreateRoundScope("本轮角色与道具");
            _characterRoot=ArenaSceneLayers.FindOrCreateContainer(_roundRoot,ArenaSceneLayers.Characters);
            _interactableRoot=ArenaSceneLayers.FindOrCreateContainer(_roundRoot,ArenaSceneLayers.Interactables);
            _itemBattle=ItemBattleRules.Enabled||!ArenaAnimals.Tests.ArenaValidationMode.HistoricalRoster?ItemBattleWorldController.Create(_interactableRoot):null;
            RestChairInteractable.Create(_interactableRoot,Radius);
            var roster=new int[5];roster[0]=_selectedAnimal;int slot=1;
            // Keep historical regression fixtures explicit; production and the P0-B suite always use all five species.
            if(ArenaAnimals.Tests.ArenaValidationMode.HistoricalRoster){for(int j=1;j<5;j++)roster[j]=j%2==1?1003:1001;}
            else for(int species=1001;species<=1005;species++)if(species!=_selectedAnimal)roster[slot++]=species;
            if(GameEntry.Instance.NetService.IsMultiplayerSession&&GameEntry.Instance.NetService.Lobby.MatchId>0)
                for(int i=0;i<5;i++)roster[i]=_lobbyRoster.GetSlot(i+1).AnimalConfigId;
            for (int i = 0; i <= _opponents; i++)
            {
                float angle = i * Mathf.PI * 2 / (_opponents + 1);
                var position = new Vector3(Mathf.Sin(angle), 0, -Mathf.Cos(angle)) * 4.4f + Vector3.up * 1.1f;
                int id = roster[i];
                var animal = ArenaFactory.CreateAnimal(i + 1, id, position, _characterRoot);
                Animals.Add(animal);var cosmetics=GameEntry.Instance.NetService;animal.SetCatSkin(cosmetics.IsMultiplayerSession?cosmetics.Lobby.GetSlot(i+1).CatSkinId:i==0&&ArenaWardrobeSystem.Instance?ArenaWardrobeSystem.Instance.EquippedCatSkin:(byte)0);
                var net=GameEntry.Instance.NetService;animal.SetCosmetics(net.IsMultiplayerSession?net.Lobby.GetSlot(i+1).Cosmetics:i==0&&ArenaWardrobeSystem.Instance?ArenaWardrobeSystem.Instance.EquippedCosmetics:default);
                animal.gameObject.AddComponent<ArenaAnimals.Presentation.AnimalWorldPresentationSource>().Initialize(animal);
                LuaCombatBridge.RegisterActor(animal);
                bool humanSlot = GameEntry.Instance?.NetService != null ? GameEntry.Instance.NetService.IsHumanSlot(i + 1) : i == 0;
                if (!humanSlot) animal.gameObject.AddComponent<ArenaAIController>().Initialize(animal);
            }
            _spawner = _roundRoot.gameObject.AddComponent<ArenaItemSpawner>(); _spawner.Initialize(this);
            // Four distinct, well-separated initial pickups; subsequent drops obey the same ground cap.
            bool study=Map.id==4005;
            ArenaFactory.CreateItem(ItemBattleRules.Enabled?2501:study?2301:2001, new Vector3(-5, 1, -3));
            ArenaFactory.CreateItem(ItemBattleRules.Enabled?2502:study?2302:2101, new Vector3(5, 1, -3));
            ArenaFactory.CreateItem(study?2303:2102, new Vector3(-5, 1, 4));
            ArenaFactory.CreateItem(ItemBattleRules.Enabled?2505:study?2102:2103, new Vector3(5, 1, 4));
            SetRoundFrozen(true);
            _hudTimer = 0;
        }
        public void ClearInputs() => System.Array.Clear(_commands, 0, _commands.Length);
        public void SetRoundFrozen(bool frozen)
        {
            if (!_roundRoot) return;
            if(_roundFrozen==frozen)return;_roundFrozen=frozen;
            if(!frozen)
            {
                foreach(var body in _frozenBodies)if(body)
                {
                    var animal=body.GetComponentInParent<AnimalEntity>();
                    if(!animal||animal.IsAlive)body.isKinematic=false;
                }
                _frozenBodies.Clear();return;
            }
            if (frozen) foreach (var a in Animals) if (a) a.Carry.DropAll();
            foreach (var body in _roundRoot.GetComponentsInChildren<Rigidbody>())
            {
                // Preserve intentionally kinematic model bodies and components owned by other systems.
                if(body.isKinematic)continue;
                body.linearVelocity=Vector3.zero;body.angularVelocity=Vector3.zero;body.isKinematic=true;_frozenBodies.Add(body);
            }
        }
        public void RegisterItem(ThrowableItemBase item)
        {
            if (!Items.Contains(item)) Items.Add(item);
            ArenaSceneLayers.StampInteractable(item.gameObject);
            if (_interactableRoot) item.transform.SetParent(_interactableRoot);
        }
        public void UnregisterItem(ThrowableItemBase item) => Items.Remove(item);
        private void ReceiveInput(PlayerInputCommand input)
        {
            if (!IsAuthoritative || !InCombat || input.EntityId < 1 || input.EntityId > Animals.Count) return;
            if(!Animals[input.EntityId-1].IsAlive)return;
            if (float.IsNaN(input.MoveAxis.x) || float.IsNaN(input.MoveAxis.y) || float.IsInfinity(input.MoveAxis.x) || float.IsInfinity(input.MoveAxis.y)) return;
            if (!float.IsFinite(input.AimDirection.x) || !float.IsFinite(input.AimDirection.y) || !float.IsFinite(input.AimDirection.z)) return;
            ref var pending = ref _commands[input.EntityId];
            pending.EntityId = input.EntityId; pending.MoveAxis = Vector2.ClampMagnitude(input.MoveAxis, 1);
            pending.AimDirection = input.AimDirection;
            pending.AttackPressed |= input.AttackPressed;
            pending.UseActivePropPressed|=input.UseActivePropPressed;
            pending.AttackHeld=input.AttackHeld;pending.HasAimPoint=input.HasAimPoint;pending.AimWorldPoint=input.AimWorldPoint;
            pending.InteractPressed |= input.InteractPressed;
            pending.DodgeOrBlockPressed |= input.DodgeOrBlockPressed;
            pending.InteractOrThrowPressed |= input.InteractOrThrowPressed;
            pending.InteractOrThrowReleased |= input.InteractOrThrowReleased;
            pending.InteractOrThrowHeld = input.InteractOrThrowHeld;
        }
        private void ReceiveEmote(EmoteBroadcastPacket packet)
        {
            foreach (var animal in Animals) if (animal.EntityId == packet.EntityId) animal.TryTriggerEmote(packet.EmoteId);
        }
        private void FixedUpdate()
        {
            if (!IsAuthoritative || !InCombat) return;
            float slowScale = ArenaAnimals.Presentation.ArenaKoSlowMoController.SimScale;
            float dt = Time.fixedDeltaTime * slowScale; _tick++;
            if (IsHumanPlaySession && ArenaAnimals.Presentation.ArenaKoSlowMoController.IsActive && slowScale < 0.99f)
                ApplySlowMoPhysicsAssist(slowScale);
            if (_koFinishPending)
            {
                ClearInputs();
                for (int i = 0; i < Animals.Count; i++)
                {
                    var animal = Animals[i]; animal.Tick(dt);
                    animal.Consume(default, dt);
                }
                if (!ArenaAnimals.Presentation.ArenaKoSlowMoController.IsFinalFinishActive)
                {
                    _koFinishPending = false;
                    int finishWinner = _koFinishWinner;
                    _koFinishWinner = 0;
                    GameEntry.Instance.Match.NotifyRoundFinished(finishWinner);
                }
                return;
            }
            if(_spawner&&_spawner.isActiveAndEnabled&&!ArenaAnimals.Presentation.ComedyLabController.IsActive)_spawner.ScanChestnutSlips();
            if(!ArenaAnimals.Presentation.ComedyLabController.IsActive)UpdateBoundary(GameEntry.Instance.Match.PhaseTimer);
            for (int i = 0; i < Animals.Count; i++)
            {
                var animal = Animals[i]; animal.Tick(dt);
                int id = animal.EntityId; var command = _commands[id];
                animal.Consume(command, dt);
                _commands[id].AttackPressed = _commands[id].DodgeOrBlockPressed = false;
                _commands[id].InteractPressed=false;
                _commands[id].UseActivePropPressed=false;
                _commands[id].InteractOrThrowPressed = _commands[id].InteractOrThrowReleased = false;
            }
            int alive = 0, winner = 0;
            foreach (var animal in Animals) if (animal.IsAlive) { alive++; winner = animal.EntityId; }
            if (alive <= 1&&!ArenaAnimals.Presentation.ComedyLabController.IsActive)
            {
                if (IsHumanPlaySession && ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance != null)
                {
                    ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance.EnsureFinalKoSlowMo(winner);
                    _koFinishPending = true;
                    _koFinishWinner = winner;
                    DampBodiesForKoFinish();
                }
                else
                {
                    GameEntry.Instance.Match.NotifyRoundFinished(winner);
                }
            }
        }
        private void DampBodiesForKoFinish()
        {
            for (int i = 0; i < Animals.Count; i++)
            {
                var a = Animals[i];
                if (!a || !a.Body || a.Body.isKinematic) continue;
                a.Body.linearVelocity *= 0.25f;
                a.Body.angularVelocity *= 0.25f;
            }
            for (int i = 0; i < Items.Count; i++)
            {
                var item = Items[i];
                if (!item || !item.Body || item.Body.isKinematic) continue;
                item.Body.linearVelocity *= 0.28f;
                item.Body.angularVelocity *= 0.28f;
            }
        }
        private void ApplySlowMoPhysicsAssist(float slowScale)
        {
            // Compensate gravity proportionally during slow-mo so jumps & flying props arc smoothly without touching Time.timeScale.
            Vector3 antiGravity = -Physics.gravity * Mathf.Clamp01(1f - slowScale * slowScale);
            for (int i = 0; i < Animals.Count; i++)
            {
                var a = Animals[i];
                if (!a || !a.Body || a.Body.isKinematic) continue;
                if (a.Body.useGravity) a.Body.AddForce(antiGravity, ForceMode.Acceleration);
                if (_koFinishPending)
                {
                    Vector3 v = a.Body.linearVelocity;
                    Vector2 flat = new Vector2(v.x, v.z);
                    float maxSpeed = Mathf.Lerp(1.8f, 5.5f, slowScale);
                    if (flat.magnitude > maxSpeed)
                    {
                        flat = flat.normalized * maxSpeed;
                        a.Body.linearVelocity = new Vector3(flat.x, v.y, flat.y);
                    }
                }
            }
            for (int i = 0; i < Items.Count; i++)
            {
                var item = Items[i];
                if (!item || !item.Body || item.Body.isKinematic || !item.Body.useGravity) continue;
                item.Body.AddForce(antiGravity, ForceMode.Acceleration);
            }
        }
        public void UpdateBoundary(float remaining)
        {
            if (GameEntry.LegacyValidation) return;
            var tuning = ArenaSessionTuning.Current;
            float radius = Mathf.Lerp(tuning.FinalRadius, Map.disc_radius, Mathf.Clamp01(remaining / Mathf.Max(.1f,tuning.ShrinkStartsAt)));
            if (Mathf.Abs(radius - Radius) < .001f) return;
            Radius = radius; _boundary.SetRadius(radius);
            // A moving static ring must not strand a walking animal outside its colliders.
            foreach (var a in Animals)
            {
                if (!a.IsAlive || a.IsCarried || a.CurrentStatus == EAnimalStatus.Thrown) continue;
                var p = a.Body.position; var flat = new Vector3(p.x,0,p.z);
                float limit = Radius - a.CollisionRadius - .2f;
                if (flat.sqrMagnitude <= limit * limit) continue;
                var n = flat.normalized; p.x = n.x * limit; p.z = n.z * limit; a.Body.position = p;
                var v = a.Body.linearVelocity; float outward = Vector3.Dot(v,n);
                if (outward > 0) a.Body.linearVelocity = v - n * outward;
            }
        }
        private void Update()
        {
            if (!IsAuthoritative || Animals.Count == 0) return;
            if (InCombat&&!_koFinishPending&&!ArenaAnimals.Presentation.ComedyLabController.IsActive) _spawner.Tick(Time.deltaTime);
            _hudTimer -= Time.deltaTime; _snapshotTimer -= Time.deltaTime;
            if (_hudTimer <= 0) { _hudTimer = .1f; PublishHud(); }
            if (_snapshotTimer <= 0)
            {
                _snapshotTimer = .04f; _snapshotEntities.Clear(); _snapshotItems.Clear();
                foreach (var animal in Animals)
                    _snapshotEntities.Add(new EntitySnapshot { GameplayScale=animal.GameplayScale,ShibaInflate=animal.Beetle?animal.Beetle.InflateRemaining:0,ShibaSmirk=animal.Beetle?animal.Beetle.SmirkRemaining:0,ShibaDeflate=animal.Beetle?animal.Beetle.DeflateRemaining:0,StoredNuts=animal.Squirrel?animal.Squirrel.StoredNuts:(byte)0,RoosterKick=animal.Seagull?animal.Seagull.KickRemaining:0,RoosterDash=animal.Seagull?animal.Seagull.DashRemaining:0,RoosterSlam=animal.Seagull?animal.Seagull.SlamRemaining:0,RoosterCooldown=animal.Seagull?animal.Seagull.CooldownRemaining:0, BossState=animal.BossAccessoryState,StainMask=animal.Stains?animal.Stains.StainMask:0,EraseRemaining=animal.Stains?animal.Stains.EraseRemaining:0,WeakRemaining=animal.StudyStatus?animal.StudyStatus.WeakRemaining:0,EntityId = animal.EntityId,AnimalConfigId=animal.AnimalConfigId,SpecialGauge=animal.SpecialGauge,IsRestingChair=animal.RestChair, Position = animal.transform.position,Velocity=animal.Body.linearVelocity,IsCarried=animal.IsCarried,CarriedOpponentId=animal.CarriedOpponent?animal.CarriedOpponent.EntityId:0,BandageRemaining=animal.ComedyProps?animal.ComedyProps.BandageRemaining:0,PddLockRemaining=animal.Roguelike.PddLockRemaining,CarnivalBuffRemaining=animal.Roguelike.CarnivalBuffRemaining,
                        CardA=animal.EquippedCardIds.Count>0?animal.EquippedCardIds[0]:0,CardB=animal.EquippedCardIds.Count>1?animal.EquippedCardIds[1]:0,CardC=animal.EquippedCardIds.Count>2?animal.EquippedCardIds[2]:0,OverloadStacks=animal.Roguelike.OverloadStacks,
                        CatSkinId=animal.CatSkinId,CatRunBlend=animal.Cat?animal.Cat.RunBlend:0,CatRunSkid=animal.Cat?animal.Cat.RunSkidRemaining:0,CatSmug=animal.Cat?animal.Cat.SmugRemaining:0,CatRunFacing=animal.Cat?animal.Cat.RunFacing:Vector3.zero,Cosmetics=animal.Cosmetics,PlungerFaceRemaining=animal.Chaos?animal.Chaos.FaceRemaining:0,PlungerDragRemaining=animal.Chaos?animal.Chaos.DragRemaining:0,PlungerDragSourceId=animal.Chaos?animal.Chaos.DragSourceId:0,
                        CatAction=animal.Cat?animal.Cat.ActionState:(byte)0,CatActionAge=animal.Cat?animal.Cat.ActionAge:0,CatOverloadRemaining=animal.Cat?animal.Cat.OverloadRemaining:0,CatFocus=animal.Cat?animal.Cat.ActionFocus:Vector3.zero,
                        Rotation = animal.transform.rotation, Hp = animal.CurrentHp, MaxHp = animal.MaxHp, Stamina = animal.Stamina.CurrentStamina, Status = animal.CurrentStatus,
                        IsRestingSpectator=animal.IsRestingSpectator,RestSeatIndex=animal.RestSeatIndex,BrokenChairRemaining=animal.ComedyProps?animal.ComedyProps.BrokenChairRemaining:0,
                        BiteTargetId=animal.Beetle&&animal.Beetle.BiteTarget?animal.Beetle.BiteTarget.EntityId:0,BiteRemaining=animal.Beetle?animal.Beetle.BiteTimer:0,
                        BiteEscapeClicks=animal.Beetle?(byte)animal.Beetle.BiteEscapeClicks:(byte)0,BiteEscapeRequired=animal.Beetle?(byte)animal.Beetle.BiteEscapeRequired:(byte)0,
                        ShibaPouncePhase=animal.Beetle?animal.Beetle.PouncePhase:(byte)0,ShibaPounceRemaining=animal.Beetle?animal.Beetle.PounceRemaining:0,ShibaPounceDirection=animal.Beetle?animal.Beetle.PounceDirection:Vector3.zero,
                        FoodMorphItemId=animal.FoodMorphItemId,FoodMorphRemaining=animal.FoodMorphRemaining,IsCharging=animal.Carry.IsCharging,Charge=animal.Carry.ChargeNormalized,ChargeCap=animal.Carry.ChargeCap,
                        ActivePropId=animal.ActiveProp.ItemId,ActivePropUses=(byte)animal.ActiveProp.UsesRemaining,ActivePropCooldown=animal.ActiveProp.CooldownRemaining,
                        CharredRemaining=animal.ActiveProp.CharredRemaining,FrizzedRemaining=animal.ActiveProp.FrizzedRemaining,RootedRemaining=animal.ActiveProp.RootedRemaining,GlueRemaining=animal.ActiveProp.GlueRemaining,GlueSlowRemaining=animal.ActiveProp.GlueSlowRemaining,TaserRemaining=animal.ActiveProp.TaserRemaining,RocketRemaining=animal.ActiveProp.RocketRemaining,
                        NettedRemaining=animal.ActiveProp.Batch2.NettedRemaining,NetCenter=animal.ActiveProp.Batch2.NetCenter,BumperRemaining=animal.ActiveProp.Batch2.CarRemaining,PropDriveDirection=animal.ActiveProp.Batch2.DriveDirection,SnowDriverId=animal.ActiveProp.Batch2.SnowDriverId,SnowRemaining=animal.ActiveProp.Batch2.SnowRemaining });
                foreach (var item in Items)
                {
                    if (!item) continue;
                    _snapshotItems.Add(new ItemSnapshot {
                        ItemRuntimeId = item.RuntimeId, ItemConfigId = item.ItemConfigId,BasketballBounces=item is BasketballWeapon ball?ball.BouncesRemaining:(byte)0,
                        Position = item.transform.position, Rotation = item.transform.rotation,
                        BalloonArmed=item is MagneticBalloonItem balloon&&balloon.Armed,BalloonFuse=item is MagneticBalloonItem fuse?fuse.FuseRemaining:0,BalloonWarning=item is MagneticBalloonItem warn&&warn.Warning,
                        IsLaserActive=item is LaserPointerItem laser&&laser.IsLaserActive,LaserPoint=item is LaserPointerItem laserPoint?laserPoint.LaserPoint:Vector3.zero,
                        HeldByEntityId = item.Holder ? item.Holder.EntityId : 0,
                        Durability = item is IWeaponItem w ? w.CurrentDurability : item is DurianItem fruit?fruit.RemainingHits:1, IsFlying = item.IsFlying,
                        PinnedToEntityId=item is DurianItem pinned&&pinned.PinnedTo?pinned.PinnedTo.EntityId:0,HeadPinnedAge=item is DurianItem aged?aged.PinnedAge:0,HeadUnlockRemaining=item is DurianItem timer?timer.UnlockRemaining:0
                    });
                }
                var match = GameEntry.Instance.Match;
                _snapshotZones.Clear();SmellZone.AppendSnapshots(_snapshotZones);
                _snapshotBalls.Clear();BeetleBall.AppendSnapshots(_snapshotBalls);
                GameEntry.Instance.NetService.BroadcastWorldSnapshot(new WorldSnapshot { ChairDestroyedRemaining=RestChairDestroyedRemaining(),ChairPosition=RestChairPosition(),MapId=ArenaMapManager.Instance?ArenaMapManager.Instance.CurrentMapId:0,StudyDesk=ArenaMapManager.Instance?ArenaMapManager.Instance.Snapshot():default,
                    Remains=ArenaAnimals.Presentation.MatchPodiumPresenter.Instance?ArenaAnimals.Presentation.MatchPodiumPresenter.Instance.NetworkRemains:default,
                    Scores=new MatchScoreSet{A=match.Scores[1],B=match.Scores[2],C=match.Scores[3],D=match.Scores[4],E=match.Scores[5]},
                    Tick = _tick, Phase = match.CurrentPhase, Round = match.CurrentRound, TotalRounds = match.TotalRounds,
                    WinnerId = match.WinnerId, DraftId = match.DraftId, PhaseTimer = match.PhaseTimer, ArenaRadius = Radius,
                    Entities = _snapshotEntities, Items = _snapshotItems,SmellZones=_snapshotZones,BeetleBalls=_snapshotBalls,ActiveProps=_itemBattle?_itemBattle.Snapshot():default
                });
            }
        }
        private void PublishHud()
        {
            var player = LocalPlayer; int alive = 0;bool threat=false;
            foreach (var animal in Animals){if (animal.IsAlive) alive++;if(animal.Beetle&&(animal.Beetle.NoCooldownRemaining>0||animal.Beetle.IsInflated))threat=true;}
            EventBus.Instance.Publish(new HudSnapshot {
                LocalRestingChair=player.IsRestingAtChair,LocalLifted=player.IsCarried,LocalPddWindow=player.Roguelike.PddLockRemaining,ThreatActive=threat,LocalPosition=player.transform.position,
                Hp = player.CurrentHp, MaxHp = player.MaxHp, Stamina = player.Stamina.CurrentStamina,
                AnimalConfigId=player.AnimalConfigId,
                AttackCooldownRemaining=player.Attack.RemainingCooldown,ItemThrowCooldownRemaining=player.Carry.ItemThrowCooldownRemaining,
                Gauge = player.SpecialGauge, Remaining = GameEntry.Instance.Match.PhaseTimer,
                Alive = alive, Total = Animals.Count, HeldItemId = player.HeldItem?.ItemConfigId ?? 0,
                Durability = player.HeldItem is IWeaponItem weapon ? weapon.CurrentDurability : 0,
                IsCarrying = player.CarriedOpponent, Status = player.IsAlive ? (int)player.CurrentStatus : 10,
                Phase = (int)GameEntry.Instance.Match.CurrentPhase, WinnerId = GameEntry.Instance.Match.WinnerId,
                Round = GameEntry.Instance.Match.CurrentRound, TotalRounds = GameEntry.Instance.Match.TotalRounds,
                LocalPoints = GameEntry.Instance.Match.Scores[1], ArenaRadius = Radius,
                CardA = player.EquippedCardIds.Count > 0 ? player.EquippedCardIds[0] : 0,
                CardB = player.EquippedCardIds.Count > 1 ? player.EquippedCardIds[1] : 0,
                CardC = player.EquippedCardIds.Count > 2 ? player.EquippedCardIds[2] : 0,
                OverloadStacks=player.Roguelike.OverloadStacks,
                BuffRemaining = player.Roguelike.CarnivalBuffRemaining, InfiniteStamina = player.Roguelike.InfiniteStamina,
                HoldDuration = player.MaxHoldOpponentDuration,
                Score1 = GameEntry.Instance.Match.Scores[1], Score2 = GameEntry.Instance.Match.Scores[2], Score3 = GameEntry.Instance.Match.Scores[3], Score4 = GameEntry.Instance.Match.Scores[4], Score5 = GameEntry.Instance.Match.Scores[5],
                Rank1 = GameEntry.Instance.Match.Ranks[1], Rank2 = GameEntry.Instance.Match.Ranks[2], Rank3 = GameEntry.Instance.Match.Ranks[3], Rank4 = GameEntry.Instance.Match.Ranks[4], Rank5 = GameEntry.Instance.Match.Ranks[5]
            });
        }
        public void FinishByHealth()
        {
            int winner = 0; float best = -1;
            foreach (var animal in Animals)
            {
                if (!animal.IsAlive) continue;
                float ratio = animal.CurrentHp / animal.MaxHp;
                if (Mathf.Abs(ratio - best) < .001f) winner = 0;
                else if (ratio > best) { best = ratio; winner = animal.EntityId; }
            }
            if (IsHumanPlaySession && ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance != null && !_koFinishPending)
            {
                ArenaAnimals.Presentation.ArenaKoSlowMoController.Instance.EnsureFinalKoSlowMo(winner);
                _koFinishPending = true;
                _koFinishWinner = winner;
                DampBodiesForKoFinish();
                return;
            }
            GameEntry.Instance.Match.NotifyRoundFinished(winner);
        }
        private Vector3 RestChairPosition(){foreach(var obj in SceneInteractions.Objects)if(obj is RestChairInteractable chair)return chair.transform.position;return Vector3.zero;}
        private float RestChairDestroyedRemaining(){foreach(var obj in SceneInteractions.Objects)if(obj is RestChairInteractable chair)return chair.DestroyedRemaining;return 0;}
        private void OnDestroy()
        {
            EventBus.Instance.Unsubscribe<ArenaControlRequest>(OnControl);
            EventBus.Instance.Unsubscribe<HitFeedbackEvent>(ForwardHitCue);
            EventBus.Instance.Unsubscribe<AnimalAttackEvent>(ForwardAttackCue);
            EventBus.Instance.Unsubscribe<CardTriggeredEvent>(ForwardCardCue);
            EventBus.Instance.Unsubscribe<FoodMorphEvent>(ForwardMorphCue);
            EventBus.Instance.Unsubscribe<AnimalAbilityCue>(ForwardAbilityCue);
            EventBus.Instance.Unsubscribe<DraftSnapshot>(ForwardDraftCue);
            EventBus.Instance.Unsubscribe<AnimalComedyMetricEvent>(ForwardComedyMetric);EventBus.Instance.Unsubscribe<CosmeticAppearanceEvent>(ForwardCosmetic);
            if (GameEntry.Instance?.NetService != null)
            {
                GameEntry.Instance.NetService.OnHostReceiveInput -= ReceiveInput;
                GameEntry.Instance.NetService.OnEmoteBroadcastReceived -= ReceiveEmote;
                GameEntry.Instance.NetService.OnHumanSlotChanged -= OnHumanSlotChanged;
            }
            if (Instance == this) Instance = null;
        }
    }
}
