using System;
using UnityEngine;
using ArenaAnimals.Combat;

namespace ArenaAnimals.Network
{
    /// <summary>
    /// 零依赖本地回环通信服务：
    /// 1. 支撑单人模式（SoloHost + 4 个 AI）100% 复用权威 Host 逻辑；
    /// 2. 支撑无插件或单机场景下所有 SmokeCheck 稳定运行。
    /// </summary>
    public sealed class LocalLoopbackNetService : INetService
    {
        public bool IsHost { get; private set; }
        public bool IsConnected { get; private set; }
        public bool IsMultiplayerSession => false;
        public int LocalEntityId { get; private set; } = 1;
        public int ConnectedHumanCount => IsConnected ? 1 : 0;
        public string StatusLabel => "单人模式 (SoloHost)";
        public int CurrentPingMs=>0;
        public LobbyState Lobby=>default;
        public event Action<LobbyState> OnLobbyStateChanged{add{}remove{}}
        public event Action<LobbyState> OnLobbyMatchStarted{add{}remove{}}
        public event Action<LobbyState> OnLobbyReturned{add{}remove{}}
        public event Action<string> OnDisconnected{add{}remove{}}
        public void PickLobbyAnimal(int animalConfigId){}
        public void SetLobbyReady(bool ready){}
        public bool SelectLobbyMap(int mapId)=>false;
        public bool StartLobbyMatch()=>false;
        public bool ReturnToLobby()=>false;
        public bool UpdateAdvertisedRoomAddress(string address)=>false;

        public event Action<PlayerInputCommand> OnHostReceiveInput;
        public event Action<WorldSnapshot> OnClientReceiveSnapshot;
        public event Action<EmoteBroadcastPacket> OnEmoteBroadcastReceived;
        public event Action<CardDraftSelectionPacket> OnCardDraftSubmitted;
        public event Action<DraftRerollRequestPacket> OnCardDraftRerollRequested;
        public event Action<CombatCuePacket> OnCombatCueReceived;
        public event Action<int> OnLocalSlotAssigned;
        public event Action<int, bool> OnHumanSlotChanged{add{}remove{}}

        public bool IsHumanSlot(int entityId) => entityId == LocalEntityId;

        public void Initialize()
        {
            Debug.Log("[LocalLoopbackNetService] 本地回环通信已就绪（SoloHost 模式）。");
        }

        public void StartSoloHost()
        {
            IsHost = true;
            IsConnected = true;
            LocalEntityId = 1;
            OnLocalSlotAssigned?.Invoke(1);
        }

        public void StartListenServer(int maxPlayers = 5) => StartSoloHost();

        public void JoinRoom(string roomAddressOrSteamId) => StartSoloHost();

        public void Tick(float deltaTime) { }

        public void Shutdown()
        {
            IsConnected = false;
            IsHost = false;
        }

        public void SendInputToHost(PlayerInputCommand input)
        {
            OnHostReceiveInput?.Invoke(input);
        }

        public void BroadcastWorldSnapshot(WorldSnapshot snapshot)
        {
            OnClientReceiveSnapshot?.Invoke(snapshot);
        }

        public void BroadcastCombatCue(CombatCuePacket cue, int targetEntityId = 0)
        {
            if (targetEntityId == 0 || targetEntityId == LocalEntityId)
            {
                OnCombatCueReceived?.Invoke(cue);
            }
        }

        public void RequestEmote(int emoteId)
        {
            OnEmoteBroadcastReceived?.Invoke(new EmoteBroadcastPacket
            {
                EntityId = LocalEntityId,
                EmoteId = emoteId
            });
        }

        public void SubmitCardDraft(int[] selectedCardIds) => SubmitCardDraft(0, selectedCardIds);

        public void SubmitCardDraft(int draftId, int[] selectedCardIds)
        {
            OnCardDraftSubmitted?.Invoke(new CardDraftSelectionPacket
            {
                EntityId = LocalEntityId,
                DraftId = draftId,
                SelectedCardIds = selectedCardIds
            });
        }

        public void RequestDraftReroll(int draftId)
        {
            OnCardDraftRerollRequested?.Invoke(new DraftRerollRequestPacket
            {
                EntityId = LocalEntityId,
                DraftId = draftId
            });
        }

        public void ReportSteamMatchResult(bool wonMatch, bool gotChickenDinner)
        {
            Debug.Log($"[LocalLoopbackNetService] 模拟上报 Steam 战绩：won={wonMatch}, chicken={gotChickenDinner}");
        }
    }
}
