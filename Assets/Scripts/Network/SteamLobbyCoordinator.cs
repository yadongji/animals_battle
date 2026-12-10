using System;
using UnityEngine;
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
using Steamworks;
#endif

namespace ArenaAnimals.Network
{
    /// <summary>Steam matchmaking only. Physics, draft, scoring and Mirror message flow stay in the service.</summary>
    public sealed class SteamLobbyCoordinator : MonoBehaviour
    {
        public const string Protocol = "arena-steam-v1";
        private SteamRuntimeContext _runtime;
        private MirrorSteamNetService _service;
        private bool _initialized;
        private ulong _launchLobby;
        public ulong CurrentLobbyId { get; private set; }
        public bool IsActive => CurrentLobbyId != 0;
        public bool IsBusy { get; private set; }
        public event Action Changed;
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
        private CallResult<LobbyCreated_t> _created;
        private CallResult<LobbyEnter_t> _entered;
        private Callback<GameLobbyJoinRequested_t> _joinRequested;
        private Callback<LobbyDataUpdate_t> _dataUpdated;
        private ulong _requestedLobby;
        private bool _cancelled, _waitingForAddress;
        private float _deadline;
#endif
        public void Initialize(SteamRuntimeContext runtime, MirrorSteamNetService service)
        {
            if (_initialized) return;
            _initialized = true; _runtime = runtime; _service = service;
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
            if (!_runtime.IsInitialized) return;
            _created = CallResult<LobbyCreated_t>.Create(OnCreated);
            _entered = CallResult<LobbyEnter_t>.Create(OnEntered);
            _joinRequested = Callback<GameLobbyJoinRequested_t>.Create(OnJoinRequested);
            _dataUpdated = Callback<LobbyDataUpdate_t>.Create(OnDataUpdated);
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i + 1 < args.Length; i++)
                if (args[i] == "+connect_lobby" && TryParseLobby(args[i + 1], out _launchLobby)) break;
#endif
        }
        public static bool TryParseLobby(string address, out ulong lobbyId)
        {
            lobbyId = 0;
            if (string.IsNullOrWhiteSpace(address)) return false;
            string value = address.Trim();
            const string prefix = "steam://joinlobby/480/";
            if (value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            { int end = value.IndexOf('/', prefix.Length); value = end < 0 ? value.Substring(prefix.Length) : value.Substring(prefix.Length, end - prefix.Length); }
            return ulong.TryParse(value, out lobbyId) && lobbyId > 0;
        }
        public bool CreateRoom()
        {
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
            if (!_runtime.IsInitialized || IsBusy) return false;
            Leave(); _cancelled = false; IsBusy = true; _deadline = Time.unscaledTime + 20;
            _created.Set(SteamMatchmaking.CreateLobby(ELobbyType.k_ELobbyTypeFriendsOnly, 5));
            Changed?.Invoke(); return true;
#else
            return false;
#endif
        }
        public bool JoinRoom(ulong lobbyId)
        {
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
            if (!_runtime.IsInitialized || IsBusy || lobbyId == 0) return false;
            Leave(); _cancelled = false; IsBusy = true; _requestedLobby = lobbyId; _deadline = Time.unscaledTime + 20;
            _entered.Set(SteamMatchmaking.JoinLobby(new CSteamID(lobbyId)));
            Changed?.Invoke(); return true;
#else
            return false;
#endif
        }
        public bool InviteFriends()
        {
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
            if (!_runtime.IsInitialized || !IsActive || !_service.IsHost || !SteamUtils.IsOverlayEnabled()) return false;
            SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(CurrentLobbyId)); return true;
#else
            return false;
#endif
        }
        public void Tick()
        {
            // Deferred until GameEntry has built the world/session controller and all views.
            if (_launchLobby != 0) { ulong id = _launchLobby; _launchLobby = 0; _service.JoinRoom(id.ToString()); }
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
            if (IsBusy && !_cancelled && Time.unscaledTime >= _deadline)
            { _cancelled = true; if (_waitingForAddress) IsBusy=false; if (IsActive) Leave(); _service.SteamOperationFailed("Steam 房间响应超时，可切换 KCP 重试。", false); }
#endif
        }
        public void Leave()
        {
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
            // Keep pending CallResults alive: a late success must leave its lobby, not leak membership.
            if (_waitingForAddress) IsBusy = false;
            _cancelled = true; _waitingForAddress = false;
            if (_runtime && _runtime.IsInitialized && CurrentLobbyId != 0)
                SteamMatchmaking.LeaveLobby(new CSteamID(CurrentLobbyId));
#endif
            CurrentLobbyId = 0; Changed?.Invoke();
        }
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
        private void OnCreated(LobbyCreated_t result, bool ioFailure)
        {
            IsBusy = false;
            if (_cancelled) { if (!ioFailure && result.m_eResult == EResult.k_EResultOK) SteamMatchmaking.LeaveLobby(new CSteamID(result.m_ulSteamIDLobby)); return; }
            if (ioFailure || result.m_eResult != EResult.k_EResultOK) { _service.SteamOperationFailed("Steam 建房暂不可用，已回退 KCP。", true); return; }
            CurrentLobbyId = result.m_ulSteamIDLobby;
            var lobby = new CSteamID(CurrentLobbyId);
            bool ok = SteamMatchmaking.SetLobbyData(lobby, "HostAddress", _runtime.SteamId);
            ok &= SteamMatchmaking.SetLobbyData(lobby, "Game", "ArenaAnimals");
            ok &= SteamMatchmaking.SetLobbyData(lobby, "Protocol", Protocol);
            if (!ok) { Leave(); _service.SteamOperationFailed("Steam 房间信息发布失败，已回退 KCP。", true); return; }
            _service.StartSteamHost(CurrentLobbyId.ToString()); Changed?.Invoke();
        }
        private void OnEntered(LobbyEnter_t result, bool ioFailure)
        {
            IsBusy = false;
            if (_cancelled) { if (!ioFailure && result.m_EChatRoomEnterResponse == (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess) SteamMatchmaking.LeaveLobby(new CSteamID(result.m_ulSteamIDLobby)); return; }
            if (ioFailure || result.m_EChatRoomEnterResponse != (uint)EChatRoomEnterResponse.k_EChatRoomEnterResponseSuccess || result.m_ulSteamIDLobby != _requestedLobby)
            { _service.SteamOperationFailed("无法加入 Steam 好友房间，请检查邀请是否已过期。", false); return; }
            CurrentLobbyId = result.m_ulSteamIDLobby; _waitingForAddress = true;
            if (!TryConnectEnteredRoom()) { IsBusy = true; SteamMatchmaking.RequestLobbyData(new CSteamID(CurrentLobbyId)); }
            Changed?.Invoke();
        }
        private bool TryConnectEnteredRoom()
        {
            var lobby = new CSteamID(CurrentLobbyId);
            string host = SteamMatchmaking.GetLobbyData(lobby, "HostAddress");
            string game = SteamMatchmaking.GetLobbyData(lobby, "Game");
            string protocol = SteamMatchmaking.GetLobbyData(lobby, "Protocol");
            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(game) || string.IsNullOrEmpty(protocol)) return false;
            IsBusy = false; _waitingForAddress = false;
            if (game != "ArenaAnimals" || protocol != Protocol || !ulong.TryParse(host, out ulong hostId) || hostId != SteamMatchmaking.GetLobbyOwner(lobby).m_SteamID || host == _runtime.SteamId)
            { Leave(); _service.SteamOperationFailed("邀请的房间版本不匹配，或正在加入自己的房间。", false); return true; }
            _service.StartSteamClient(host, CurrentLobbyId.ToString()); return true;
        }
        private void OnDataUpdated(LobbyDataUpdate_t update)
        { if (_waitingForAddress && !_cancelled && update.m_ulSteamIDLobby == CurrentLobbyId && update.m_bSuccess != 0) TryConnectEnteredRoom(); }
        private void OnJoinRequested(GameLobbyJoinRequested_t request) => _service.JoinRoom(request.m_steamIDLobby.m_SteamID.ToString());
#endif
        public void Shutdown()
        {
            Leave(); IsBusy = false;
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS && ENABLE_MIRROR
            _created?.Dispose(); _entered?.Dispose(); _joinRequested?.Dispose(); _dataUpdated?.Dispose();
            _created = null; _entered = null; _joinRequested = null; _dataUpdated = null;
#endif
        }
        private void OnDestroy() => Shutdown();
    }
}
