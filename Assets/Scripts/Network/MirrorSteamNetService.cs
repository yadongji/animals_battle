using System;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
#if ENABLE_MIRROR
using Mirror;
#endif

namespace ArenaAnimals.Network
{
#if ENABLE_MIRROR
    public struct ClientInputMsg : NetworkMessage
    {
        public Vector2 MoveAxis;
        public Vector3 AimDirection;
        public bool AttackHeld,HasAimPoint;public Vector3 AimWorldPoint;
        public bool AttackPressed, InteractPressed, InteractOrThrowPressed, InteractOrThrowHeld, InteractOrThrowReleased, DodgeOrBlockPressed;
        public bool UseActivePropPressed;
    }

    public struct ClientEmoteMsg : NetworkMessage { public int EmoteId; }
    public struct ClientDraftPickMsg : NetworkMessage { public int DraftId; public int CardId; }
    public struct ClientDraftRerollMsg : NetworkMessage { public int DraftId; }
    public struct HostAssignSlotMsg : NetworkMessage { public int AssignedEntityId; public int HumanCount; }
    public struct HostEmoteBroadcastMsg : NetworkMessage { public int EntityId; public int EmoteId; }

    public struct HostWorldSnapshotMsg : NetworkMessage
    {
        public uint SessionId;
        public int MapId;public StudyDeskSnapshot StudyDesk;public float ChairDestroyedRemaining;public Vector3 ChairPosition;
        public PodiumRemainsSet Remains;public MatchScoreSet Scores;
        public uint Tick;
        public byte Phase;
        public int Round, TotalRounds, WinnerId, DraftId;
        public float PhaseTimer, ArenaRadius;
        public EntitySnapshot[] Entities;
        public ItemSnapshot[] Items;
        public SmellZoneSnapshot[] SmellZones;
        public BeetleBallSnapshot[] BeetleBalls;
        public ActivePropSet ActiveProps;
    }

    public struct HostCombatCueMsg : NetworkMessage
    {
        public byte CueType;
        public int EntityId, OtherEntityId, IntA, IntB, IntC;
        public float FloatA, FloatB;
        public bool BoolA;
        public Vector3 Position, Direction;
        public string Text;
    }

    /// <summary>轻量 Mirror NetworkManager 子类：关闭自动生成 PlayerPrefab，由 ArenaWorld 统一管理 5 动物槽位。</summary>
    public sealed class ArenaMirrorManager : NetworkManager
    {
        public Action<NetworkConnectionToClient> ServerClientConnected;
        public Action<NetworkConnectionToClient> ServerClientDisconnected;
        public Action ClientConnectedToHost;
        public Action ClientDisconnectedFromHost;
        public Action ServerStarted,ClientStarted;
        public override void OnStartServer()=>ServerStarted?.Invoke();
        public override void OnStartClient()=>ClientStarted?.Invoke();

        public override void Awake()
        {
            autoCreatePlayer = false;
            maxConnections = 5;
            dontDestroyOnLoad=false;
            if(!transport)transport=Transport.active;
            base.Awake();
        }

        public override void OnServerConnect(NetworkConnectionToClient conn)
        {
            base.OnServerConnect(conn);
            ServerClientConnected?.Invoke(conn);
        }

        public override void OnServerDisconnect(NetworkConnectionToClient conn)
        {
            ServerClientDisconnected?.Invoke(conn);
            base.OnServerDisconnect(conn);
        }

        public override void OnClientConnect()
        {
            base.OnClientConnect();
            ClientConnectedToHost?.Invoke();
        }

        public override void OnClientDisconnect()
        {
            base.OnClientDisconnect();
            ClientDisconnectedFromHost?.Invoke();
        }
    }
#endif

    /// <summary>
    /// Host-Client（房主即服务器）+ Mirror KCP（及未来 Steam P2P）真实联机通信服务。
    /// - 房主本机运行权威 Unity 3D 物理与伤害管线，以 25Hz 广播 WorldSnapshot 与可靠 CombatCue；
    /// - 真人客户端占槽位 1..N，剩余空位由 Host 端 AI 自动补齐至 5 人吃鸡。
    /// </summary>
    public sealed partial class MirrorSteamNetService : MonoBehaviour, INetService
    {
        public bool IsHost { get; private set; }
        public bool IsConnected { get; private set; }
        public bool IsMultiplayerSession { get; private set; }
        public int LocalEntityId { get; private set; } = 1;
        public int ConnectedHumanCount => _humanSlots.Count > 0 ? _humanSlots.Count : (IsConnected ? 1 : 0);
        public string StatusLabel { get; private set; } = "未连接";

        public event Action<PlayerInputCommand> OnHostReceiveInput;
        public event Action<WorldSnapshot> OnClientReceiveSnapshot;
        public event Action<EmoteBroadcastPacket> OnEmoteBroadcastReceived;
        public event Action<CardDraftSelectionPacket> OnCardDraftSubmitted;
        public event Action<DraftRerollRequestPacket> OnCardDraftRerollRequested;
        public event Action<int> OnLocalSlotAssigned;
#if ENABLE_MIRROR
        public event Action<CombatCuePacket> OnCombatCueReceived;
        public event Action<int, bool> OnHumanSlotChanged;
#else
        public event Action<CombatCuePacket> OnCombatCueReceived { add { } remove { } }
        public event Action<int, bool> OnHumanSlotChanged { add { } remove { } }
#endif

        private readonly HashSet<int> _humanSlots = new();
#if ENABLE_MIRROR
        private ArenaMirrorManager _manager;
        private Transport _activeTransport;
        private ArenaTransportBootstrap _bootstrap;
        private readonly Dictionary<int, int> _connToEntity = new();
        private readonly Dictionary<int, NetworkConnectionToClient> _entityToConn = new();
        private readonly List<EntitySnapshot> _reusableEntities = new(5);
        private readonly List<ItemSnapshot> _reusableItems = new(16);
        private readonly List<SmellZoneSnapshot> _reusableZones=new(16);
        private readonly List<BeetleBallSnapshot> _reusableBalls=new(32);
        private EntitySnapshot[] _sendEntities=Array.Empty<EntitySnapshot>();private ItemSnapshot[] _sendItems=Array.Empty<ItemSnapshot>();private SmellZoneSnapshot[] _sendZones=Array.Empty<SmellZoneSnapshot>();private BeetleBallSnapshot[] _sendBalls=Array.Empty<BeetleBallSnapshot>();
        private static T[] SnapshotArray<T>(List<T> source,ref T[] cache){int count=source?.Count??0;if(cache.Length!=count)cache=count==0?Array.Empty<T>():new T[count];if(count>0)source.CopyTo(cache);return cache;}
#endif
        public int LastSnapshotChannel{get;private set;}public int LastSnapshotBytes{get;private set;}

        public bool IsHumanSlot(int entityId) => _humanSlots.Contains(entityId);

        public void Initialize()
        {
            InitializeSteam();
#if ENABLE_MIRROR
            EnsureMirrorComponents();
            StatusLabel = "Mirror KCP 就绪";
#else
            StatusLabel = "未开启 ENABLE_MIRROR";
#endif
        }

#if ENABLE_MIRROR
        private void EnsureMirrorComponents()
        {
            if (_manager) return;
            var hostGo = new GameObject("[MirrorNetworkHost]");
            hostGo.transform.SetParent(transform, false);
            _bootstrap=GetComponent<ArenaTransportBootstrap>()??gameObject.AddComponent<ArenaTransportBootstrap>();
            _activeTransport=_bootstrap.Install(hostGo);
            Transport.active=_activeTransport;

            _manager = hostGo.AddComponent<ArenaMirrorManager>();
            _manager.transport = _activeTransport;
            _manager.autoCreatePlayer = false;
            _manager.maxConnections = 5;

            _manager.ServerClientConnected += HandleServerConnect;
            _manager.ServerClientDisconnected += HandleServerDisconnect;
            _manager.ClientConnectedToHost += HandleClientConnected;
            _manager.ClientDisconnectedFromHost += HandleClientDisconnected;
            _manager.ServerStarted+=RegisterServerHandlers;
            _manager.ClientStarted+=RegisterClientHandlers;
        }

        private void RegisterServerHandlers()
        {
            NetworkServer.RegisterHandler<ClientInputMsg>(OnServerReceiveInput, false);
            NetworkServer.RegisterHandler<ClientEmoteMsg>(OnServerReceiveEmote, false);
            NetworkServer.RegisterHandler<ClientDraftPickMsg>(OnServerReceiveDraftPick, false);
            NetworkServer.RegisterHandler<ClientDraftRerollMsg>(OnServerReceiveDraftReroll, false);
            RegisterLobbyServerHandlers();
            NetworkServer.RegisterHandler<ClientLobbyIdentityMsg>(OnServerLobbyIdentity,false);
        }

        private void RegisterClientHandlers()
        {
            NetworkClient.RegisterHandler<HostAssignSlotMsg>(OnClientAssignSlot, false);
            NetworkClient.RegisterHandler<HostWorldSnapshotMsg>(OnClientWorldSnapshot, false);
            NetworkClient.RegisterHandler<HostEmoteBroadcastMsg>(OnClientEmoteBroadcast, false);
            NetworkClient.RegisterHandler<HostCombatCueMsg>(OnClientCombatCue, false);
            RegisterLobbyClientHandlers();
        }

        private void HandleServerConnect(NetworkConnectionToClient conn)
        {
            int slot = AllocateFreeSlot(conn.connectionId == 0 ? 1 : 2);
            if (slot <= 0)
            {
                conn.Disconnect();
                return;
            }
            _connToEntity[conn.connectionId] = slot;
            _entityToConn[slot] = conn;
            _humanSlots.Add(slot);
            _room.Connect(slot,conn.connectionId);
            if(slot==1&&_steam.IsInitialized)_room.SetDisplayName(slot,_steam.PersonaName);
            conn.Send(new HostAssignSlotMsg { AssignedEntityId = slot, HumanCount = _humanSlots.Count }, Channels.Reliable);
            conn.Send(new HostLobbyStateMsg{State=Lobby},Channels.Reliable);
            if(!Lobby.InLobby&&Lobby.MatchId>0)conn.Send(new HostStartMatchMsg{State=Lobby},Channels.Reliable);
            BroadcastLobby();
            StatusLabel = $"{TransportLabel} 房主 · 真人 {_humanSlots.Count}/5";
            OnHumanSlotChanged?.Invoke(slot, true);
            Debug.Log($"[MirrorSteamNetService] 玩家连入 conn={conn.connectionId} -> 分配槽位 EntityId={slot}");
        }

        private void HandleServerDisconnect(NetworkConnectionToClient conn)
        {
            if(_stopping)return;
            if (_connToEntity.TryGetValue(conn.connectionId, out int slot))
            {
                _connToEntity.Remove(conn.connectionId);
                _entityToConn.Remove(slot);
                _humanSlots.Remove(slot);
                _room.Disconnect(slot);BroadcastLobby();
                StatusLabel = $"{TransportLabel} 房主 · 真人 {_humanSlots.Count}/5";
                OnHumanSlotChanged?.Invoke(slot, false);
                Debug.Log($"[MirrorSteamNetService] 玩家断开 conn={conn.connectionId} -> 槽位 {slot} 交还 AI");
            }
        }

        private int AllocateFreeSlot(int startSlot)
        {
            for (int s = startSlot; s <= 5; s++)
            {
                if (!_entityToConn.ContainsKey(s)) return s;
            }
            return 0;
        }

        private void HandleClientConnected()
        {
            IsConnected = true;
            if (!IsHost) StatusLabel = "已连入房主，等待分配槽位...";
        }

        private void HandleClientDisconnected()
        {
            if (!IsHost)
            {
                IsConnected = false;
                IsMultiplayerSession = false;
                StatusLabel = "已从房主断开";
                _steamLobby?.Leave();_usingSteam=false;OnSteamStateChanged?.Invoke();
                if(!_stopping)OnDisconnected?.Invoke("与房主的连接已断开，请重新加入房间。");
            }
        }

        private void OnServerReceiveInput(NetworkConnectionToClient conn, ClientInputMsg msg)
        {
            if (Lobby.InLobby||!_connToEntity.TryGetValue(conn.connectionId, out int slot)) return;
            OnHostReceiveInput?.Invoke(new PlayerInputCommand
            {
                EntityId = slot,
                MoveAxis = msg.MoveAxis,
                AimDirection = msg.AimDirection,
                AttackPressed = msg.AttackPressed,
                AttackHeld=msg.AttackHeld,HasAimPoint=msg.HasAimPoint,AimWorldPoint=msg.AimWorldPoint,
                InteractPressed = msg.InteractPressed,
                InteractOrThrowPressed = msg.InteractOrThrowPressed,
                InteractOrThrowHeld = msg.InteractOrThrowHeld,
                InteractOrThrowReleased = msg.InteractOrThrowReleased,
                DodgeOrBlockPressed = msg.DodgeOrBlockPressed,UseActivePropPressed=msg.UseActivePropPressed
            });
        }

        private void OnServerReceiveEmote(NetworkConnectionToClient conn, ClientEmoteMsg msg)
        {
            if (!_connToEntity.TryGetValue(conn.connectionId, out int slot)) return;
            var pkt = new EmoteBroadcastPacket { EntityId = slot, EmoteId = msg.EmoteId };
            OnEmoteBroadcastReceived?.Invoke(pkt);
            NetworkServer.SendToAll(new HostEmoteBroadcastMsg { EntityId = slot, EmoteId = msg.EmoteId }, Channels.Reliable);
        }

        private void OnServerReceiveDraftPick(NetworkConnectionToClient conn, ClientDraftPickMsg msg)
        {
            if (!_connToEntity.TryGetValue(conn.connectionId, out int slot)) return;
            OnCardDraftSubmitted?.Invoke(new CardDraftSelectionPacket
            {
                EntityId = slot,
                DraftId = msg.DraftId,
                SelectedCardIds = new[] { msg.CardId }
            });
        }

        private void OnServerReceiveDraftReroll(NetworkConnectionToClient conn, ClientDraftRerollMsg msg)
        {
            if (!_connToEntity.TryGetValue(conn.connectionId, out int slot)) return;
            OnCardDraftRerollRequested?.Invoke(new DraftRerollRequestPacket { EntityId = slot, DraftId = msg.DraftId });
        }

        private void OnClientAssignSlot(HostAssignSlotMsg msg)
        {
            LocalEntityId = msg.AssignedEntityId;
            if (!IsHost)
            {
                StatusLabel = $"已联机 · 我的槽位 #{LocalEntityId}";
            }
            OnLocalSlotAssigned?.Invoke(LocalEntityId);
            PublishLocalIdentity();
        }

        private void OnClientWorldSnapshot(HostWorldSnapshotMsg msg)
        {
            if (IsHost||Lobby.InLobby||_waitingForStart||msg.SessionId!=Lobby.MatchId) return;
            _reusableEntities.Clear();
            if (msg.Entities != null) _reusableEntities.AddRange(msg.Entities);
            _reusableItems.Clear();
            if (msg.Items != null) _reusableItems.AddRange(msg.Items);
            _reusableZones.Clear();if(msg.SmellZones!=null)_reusableZones.AddRange(msg.SmellZones);
            _reusableBalls.Clear();if(msg.BeetleBalls!=null)_reusableBalls.AddRange(msg.BeetleBalls);
            OnClientReceiveSnapshot?.Invoke(new WorldSnapshot
            {
                Tick = msg.Tick,
                SessionId=msg.SessionId,
                Phase = (EMatchPhase)msg.Phase,
                Round = msg.Round,
                TotalRounds = msg.TotalRounds,
                WinnerId = msg.WinnerId,
                DraftId = msg.DraftId,
                PhaseTimer = msg.PhaseTimer,
                MapId=msg.MapId,StudyDesk=msg.StudyDesk,ChairDestroyedRemaining=msg.ChairDestroyedRemaining,ChairPosition=msg.ChairPosition,ArenaRadius = msg.ArenaRadius,
                Entities = _reusableEntities,
                Items = _reusableItems,SmellZones=_reusableZones,BeetleBalls=_reusableBalls,Remains=msg.Remains,Scores=msg.Scores,ActiveProps=msg.ActiveProps
            });
        }

        private void OnClientEmoteBroadcast(HostEmoteBroadcastMsg msg)
        {
            if (IsHost) return;
            OnEmoteBroadcastReceived?.Invoke(new EmoteBroadcastPacket { EntityId = msg.EntityId, EmoteId = msg.EmoteId });
        }

        private void OnClientCombatCue(HostCombatCueMsg msg)
        {
            if (IsHost||Lobby.InLobby||_waitingForStart) return;
            OnCombatCueReceived?.Invoke(new CombatCuePacket
            {
                CueType = (ECombatCueType)msg.CueType,
                EntityId = msg.EntityId,
                OtherEntityId = msg.OtherEntityId,
                IntA = msg.IntA,
                IntB = msg.IntB,
                IntC = msg.IntC,
                FloatA = msg.FloatA,
                FloatB = msg.FloatB,
                BoolA = msg.BoolA,
                Position = msg.Position,
                Direction = msg.Direction,
                Text = msg.Text
            });
        }
#endif

        public void StartSoloHost()
        {
            StopExistingSession();
            IsHost = true;
            IsConnected = true;
            IsMultiplayerSession = false;
            _room.Create("",false);
#if ENABLE_MIRROR
            _waitingForStart=false;
#endif
            LocalEntityId = 1;
            _humanSlots.Clear();
            _humanSlots.Add(1);
            StatusLabel = "单人模式 (SoloHost)";
            OnLocalSlotAssigned?.Invoke(1);
            OnLobbyStateChanged?.Invoke(Lobby);
        }

        public void StartListenServer(int maxPlayers = 5)
        {
            StopExistingSession();
#if ENABLE_MIRROR
            EnsureMirrorComponents();
            if(PreferSteam&&SteamAvailable&&_steamLobby.CreateRoom())
            {
                IsHost=IsMultiplayerSession=true;IsConnected=false;LocalEntityId=1;
                _room.Create("Steam 好友房间创建中…",true);StatusLabel="正在创建 Steam 好友房间…";
                OnLobbyStateChanged?.Invoke(Lobby);return;
            }
            SelectTransport(false);StartMirrorHost(_bootstrap.ServerAddress(_activeTransport),maxPlayers);
#else
            StatusLabel = "房主模式(需 ENABLE_MIRROR)";
#endif
        }

        public void JoinRoom(string roomAddressOrSteamId)
        {
            if(SteamLobbyCoordinator.TryParseLobby(roomAddressOrSteamId,out ulong lobbyId)&&_steamLobby.IsBusy)
            {StatusLabel="Steam 请求仍在处理中，请稍候或切换 KCP。";return;}
            StopExistingSession();
            IsHost = false;
            IsConnected = false;
            IsMultiplayerSession = true;
            LocalEntityId = 2;
            _humanSlots.Clear();
            _room.Create(roomAddressOrSteamId,true);
#if ENABLE_MIRROR
            _waitingForStart=true;
            EnsureMirrorComponents();
            if(SteamLobbyCoordinator.TryParseLobby(roomAddressOrSteamId,out lobbyId))
            {
                if(!SteamAvailable||!_steamLobby.JoinRoom(lobbyId)){SteamOperationFailed("Steam 不可用；请启动 Steam，或填写 IP 使用 KCP 连接。",false);return;}
                StatusLabel="正在加入 Steam 好友房间…";OnLobbyStateChanged?.Invoke(Lobby);return;
            }
            SelectTransport(false);StartMirrorClient(string.IsNullOrWhiteSpace(roomAddressOrSteamId)?"127.0.0.1":roomAddressOrSteamId.Trim(),roomAddressOrSteamId);
#else
            StatusLabel = "需开启 ENABLE_MIRROR";
#endif
        }

        private void StopExistingSession()
        {
#if ENABLE_MIRROR
            _stopping=true;
#endif
            _steamLobby?.Leave();
#if ENABLE_MIRROR
            _connToEntity.Clear();
            _entityToConn.Clear();
            if (_manager)
            {
                if (NetworkServer.active && NetworkClient.isConnected) _manager.StopHost();
                else if (NetworkServer.active) _manager.StopServer();
                else if (NetworkClient.isConnected || NetworkClient.active) _manager.StopClient();
            }
#endif
            _humanSlots.Clear();
            _usingSteam=false;OnSteamStateChanged?.Invoke();
#if ENABLE_MIRROR
            _stopping=false;
#endif
        }

        public void Tick(float deltaTime)
        {
            _steam?.PumpCallbacks();_steamLobby?.Tick();
        }

        public void Shutdown()
        {
            StopExistingSession();
            if(_steamLobby){_steamLobby.Changed-=SteamStateChanged;_steamLobby.Shutdown();}
            if(_steam){_steam.PersonaChanged-=PublishLocalIdentity;_steam.Shutdown();}
            IsConnected = false;
            IsHost = false;
            IsMultiplayerSession = false;
        }
        private void OnApplicationQuit()=>Shutdown();

        public void SendInputToHost(PlayerInputCommand input)
        {
            if (IsHost)
            {
                OnHostReceiveInput?.Invoke(input);
                return;
            }
#if ENABLE_MIRROR
            if (NetworkClient.isConnected)
            {
                NetworkClient.Send(new ClientInputMsg
                {
                    MoveAxis = input.MoveAxis,
                    AimDirection = input.AimDirection,
                    AttackPressed = input.AttackPressed,
                    AttackHeld=input.AttackHeld,HasAimPoint=input.HasAimPoint,AimWorldPoint=input.AimWorldPoint,
                    InteractPressed = input.InteractPressed,
                    InteractOrThrowPressed = input.InteractOrThrowPressed,
                    InteractOrThrowHeld = input.InteractOrThrowHeld,
                    InteractOrThrowReleased = input.InteractOrThrowReleased,
                    DodgeOrBlockPressed = input.DodgeOrBlockPressed,UseActivePropPressed=input.UseActivePropPressed
                }, Channels.Unreliable);
            }
#endif
        }

        public void BroadcastWorldSnapshot(WorldSnapshot snapshot)
        {
#if ENABLE_MIRROR
            if (IsHost && IsMultiplayerSession && NetworkServer.active)
            {
                var message=new HostWorldSnapshotMsg
                {
                    Tick = snapshot.Tick,
                    SessionId=Lobby.MatchId,
                    Remains=snapshot.Remains,Scores=snapshot.Scores,
                    Phase = (byte)snapshot.Phase,
                    Round = snapshot.Round,
                    TotalRounds = snapshot.TotalRounds,
                    WinnerId = snapshot.WinnerId,
                    DraftId = snapshot.DraftId,
                    PhaseTimer = snapshot.PhaseTimer,
                    MapId=snapshot.MapId,StudyDesk=snapshot.StudyDesk,ChairDestroyedRemaining=snapshot.ChairDestroyedRemaining,ChairPosition=snapshot.ChairPosition,ArenaRadius = snapshot.ArenaRadius,
                    Entities = SnapshotArray(snapshot.Entities,ref _sendEntities),
                    Items = SnapshotArray(snapshot.Items,ref _sendItems),
                    SmellZones=SnapshotArray(snapshot.SmellZones,ref _sendZones),
                    BeetleBalls=SnapshotArray(snapshot.BeetleBalls,ref _sendBalls),ActiveProps=snapshot.ActiveProps
                };
                // KCP unreliable packets cannot fragment. Keep normal snapshots fast and let rare
                // ball-heavy frames fragment reliably instead of silently freezing remote clients.
                using(var writer=NetworkWriterPool.Get()){NetworkMessages.Pack(message,writer);LastSnapshotBytes=writer.Position;LastSnapshotChannel=writer.Position<=NetworkMessages.MaxMessageSize(Channels.Unreliable)?Channels.Unreliable:Channels.Reliable;}
                NetworkServer.SendToAll(message,LastSnapshotChannel);
            }
#endif
            if (!IsHost) OnClientReceiveSnapshot?.Invoke(snapshot);
        }

        public void BroadcastCombatCue(CombatCuePacket cue, int targetEntityId = 0)
        {
#if ENABLE_MIRROR
            if (IsHost && IsMultiplayerSession && NetworkServer.active)
            {
                var msg = new HostCombatCueMsg
                {
                    CueType = (byte)cue.CueType,
                    EntityId = cue.EntityId,
                    OtherEntityId = cue.OtherEntityId,
                    IntA = cue.IntA,
                    IntB = cue.IntB,
                    IntC = cue.IntC,
                    FloatA = cue.FloatA,
                    FloatB = cue.FloatB,
                    BoolA = cue.BoolA,
                    Position = cue.Position,
                    Direction = cue.Direction,
                    Text = cue.Text ?? ""
                };
                if (targetEntityId > 0 && _entityToConn.TryGetValue(targetEntityId, out var conn))
                    conn.Send(msg, Channels.Reliable);
                else
                    NetworkServer.SendToAll(msg, Channels.Reliable);
            }
#endif
        }

        public void RequestEmote(int emoteId)
        {
            if (IsHost)
            {
                var pkt = new EmoteBroadcastPacket { EntityId = LocalEntityId, EmoteId = emoteId };
                OnEmoteBroadcastReceived?.Invoke(pkt);
#if ENABLE_MIRROR
                if (IsMultiplayerSession && NetworkServer.active)
                    NetworkServer.SendToAll(new HostEmoteBroadcastMsg { EntityId = LocalEntityId, EmoteId = emoteId }, Channels.Reliable);
#endif
                return;
            }
#if ENABLE_MIRROR
            if (NetworkClient.isConnected)
                NetworkClient.Send(new ClientEmoteMsg { EmoteId = emoteId }, Channels.Reliable);
#endif
        }

        public void SubmitCardDraft(int[] selectedCardIds) => SubmitCardDraft(0, selectedCardIds);

        public void SubmitCardDraft(int draftId, int[] selectedCardIds)
        {
            if (selectedCardIds == null || selectedCardIds.Length == 0) return;
            if (IsHost)
            {
                OnCardDraftSubmitted?.Invoke(new CardDraftSelectionPacket
                {
                    EntityId = LocalEntityId,
                    DraftId = draftId,
                    SelectedCardIds = selectedCardIds
                });
                return;
            }
#if ENABLE_MIRROR
            if (NetworkClient.isConnected)
                NetworkClient.Send(new ClientDraftPickMsg { DraftId = draftId, CardId = selectedCardIds[0] }, Channels.Reliable);
#endif
        }

        public void RequestDraftReroll(int draftId)
        {
            if (IsHost)
            {
                OnCardDraftRerollRequested?.Invoke(new DraftRerollRequestPacket { EntityId = LocalEntityId, DraftId = draftId });
                return;
            }
#if ENABLE_MIRROR
            if (NetworkClient.isConnected)
                NetworkClient.Send(new ClientDraftRerollMsg { DraftId = draftId }, Channels.Reliable);
#endif
        }

        public void ReportSteamMatchResult(bool wonMatch, bool gotChickenDinner)
        {
            SteamAchievementSink.ReportMatchResult(_steam,wonMatch,gotChickenDinner);
        }
    }
}
