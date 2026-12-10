using ArenaAnimals.Core;
#if ENABLE_STEAMWORKS
using Steamworks;
#endif

namespace ArenaAnimals.Network
{
    /// <summary>Unknown AppID 480 achievement/stat names are expected; failures leave local awards intact.</summary>
    public sealed class SteamAchievementSink : ISteamAchievementSink
    {
        private readonly SteamRuntimeContext _runtime;
        public SteamAchievementSink(SteamRuntimeContext runtime) => _runtime=runtime;
        public void UnlockAchievement(string id)
        {
#if ENABLE_STEAMWORKS
            if(!_runtime || !_runtime.IsInitialized || string.IsNullOrEmpty(id))return;
            // Steamworks.NET 2025: current stats are synchronized by the Steam client before launch.
            if(SteamUserStats.SetAchievement(id))SteamUserStats.StoreStats();
#endif
        }
        internal static void ReportMatchResult(SteamRuntimeContext runtime,bool won,bool chicken)
        {
#if ENABLE_STEAMWORKS
            if(!runtime || !runtime.IsInitialized)return;
            bool changed=false;
            if(won&&SteamUserStats.GetStat("STAT_TOTAL_WINS",out int wins))changed=SteamUserStats.SetStat("STAT_TOTAL_WINS",wins+1);
            if(chicken)changed|=SteamUserStats.SetAchievement("ACH_FIRST_CHICKEN_DINNER");
            if(changed)SteamUserStats.StoreStats();
#endif
        }
    }
}
