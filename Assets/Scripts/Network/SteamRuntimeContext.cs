using System;
using UnityEngine;
#if ENABLE_STEAMWORKS
using Steamworks;
#endif

namespace ArenaAnimals.Network
{
    public enum ESteamStartupStatus { DisabledByMacro, DisabledByCommandLine, ClientNotRunning, InitRejected, NotLoggedOn, NativeLibraryUnavailable, Ready, Stopped }
    /// <summary>One API owner. The service pumps callbacks; a failed init never pumps or shuts down Steam.</summary>
    public sealed class SteamRuntimeContext : MonoBehaviour
    {
        public const uint TestAppId = 480;
        public bool IsInitialized { get; private set; }
        public ESteamStartupStatus StartupStatus { get; private set; }
        public string PersonaName { get; private set; } = "";
        public string SteamId { get; private set; } = "";
#if ENABLE_STEAMWORKS
        public event Action PersonaChanged;
#else
        public event Action PersonaChanged { add { } remove { } }
#endif
        private bool _attempted;
#if ENABLE_STEAMWORKS
        private Callback<PersonaStateChange_t> _personaChanged;
#endif
        public bool Initialize()
        {
            if (_attempted) return IsInitialized;
            _attempted = true;
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-arenaNoSteam") >= 0) {StartupStatus=ESteamStartupStatus.DisabledByCommandLine;return false;}
#if ENABLE_STEAMWORKS
            try
            {
                // Do not start Steam or restart the game. Offline/LAN is a first class mode.
                if (!SteamAPI.IsSteamRunning()) {StartupStatus=ESteamStartupStatus.ClientNotRunning;return false;}
                if (!SteamAPI.Init()) {StartupStatus=ESteamStartupStatus.InitRejected;return false;}
                IsInitialized = true;
                if (!SteamUser.BLoggedOn()) { Shutdown();StartupStatus=ESteamStartupStatus.NotLoggedOn; return false; }
                SteamId = SteamUser.GetSteamID().ToString();
                PersonaName = SteamFriends.GetPersonaName();
                _personaChanged = Callback<PersonaStateChange_t>.Create(OnPersonaChanged);
                StartupStatus=ESteamStartupStatus.Ready;
                return true;
            }
            catch (DllNotFoundException) { StartupStatus=ESteamStartupStatus.NativeLibraryUnavailable; }
            catch (EntryPointNotFoundException) { StartupStatus=ESteamStartupStatus.NativeLibraryUnavailable; }
            catch (BadImageFormatException) { StartupStatus=ESteamStartupStatus.NativeLibraryUnavailable; }
            catch (InvalidOperationException) { StartupStatus=ESteamStartupStatus.InitRejected; }
            Shutdown();
#endif
            return false;
        }
#if ENABLE_STEAMWORKS
        private void OnPersonaChanged(PersonaStateChange_t change)
        {
            if (!IsInitialized || change.m_ulSteamID != SteamUser.GetSteamID().m_SteamID) return;
            var name = SteamFriends.GetPersonaName();
            if (name == PersonaName) return;
            PersonaName = name;
            PersonaChanged?.Invoke();
        }
#endif
        public void PumpCallbacks()
        {
#if ENABLE_STEAMWORKS
            if (IsInitialized) SteamAPI.RunCallbacks();
#endif
        }
        public void Shutdown()
        {
#if ENABLE_STEAMWORKS
            _personaChanged?.Dispose(); _personaChanged = null;
            if (IsInitialized) { IsInitialized = false; SteamAPI.Shutdown(); }
#endif
            IsInitialized = false;
            if(StartupStatus==ESteamStartupStatus.Ready)StartupStatus=ESteamStartupStatus.Stopped;
        }
        private void OnDestroy() => Shutdown();
    }
}
