using System;
namespace ArenaAnimals.Network
{
    /// <summary>Optional capability. Lobby views and gameplay never reference a Steam SDK type.</summary>
    public interface ISteamLobbyService
    {
        bool SteamAvailable { get; }
        bool SteamRoomActive { get; }
        bool PreferSteam { get; }
        string TransportLabel { get; }
        event Action OnSteamStateChanged;
        void SetPreferSteam(bool prefer);
        bool InviteSteamFriends();
    }
}
