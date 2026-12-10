using System;
namespace ArenaAnimals.Network
{
    public static class NetworkStartupOptions
    {
        public static bool DirectBattleCompatibility{get;}=Detect();
        private static bool Detect()
        {
            var args=Environment.GetCommandLineArgs();
            if(Array.IndexOf(args,"-arenaLobbyNetHost")>=0||Array.IndexOf(args,"-arenaLobbyNetClient")>=0)return false;
            // Existing automation keeps its original host-start behavior. Interactive Host uses the lobby.
            return Array.IndexOf(args,"-arenaDirectBattle")>=0||Array.IndexOf(args,"-arenaOvernightNetHost")>=0||Array.IndexOf(args,"-arenaOvernightNetClient")>=0;
        }
    }
}
