using System;

namespace ArenaAnimals.Tests
{
    public static class ArenaValidationMode
    {
        // Explicit command-line fixtures only; the production rules never depend
        // on build type, Editor presence, or whether another test component exists.
        public static bool LegacyItemBattle{get;}=DetectLegacyItemBattle();
        private static bool DetectLegacyItemBattle()
        {
            foreach(var arg in Environment.GetCommandLineArgs())
            {
                if(arg=="-arenaLegacyRogue")return true;
                if(arg.StartsWith("-arenaItemBattle",StringComparison.Ordinal))continue;
                if(arg.StartsWith("-arena",StringComparison.Ordinal)&&(arg.EndsWith("Test",StringComparison.Ordinal)||arg.EndsWith("Host",StringComparison.Ordinal)||arg.EndsWith("Client",StringComparison.Ordinal)||arg=="-arenaP0ASoak"))return true;
            }
            return false;
        }
        public static bool HistoricalRoster{get;}=Historical();
        private static bool Historical()
        {
            foreach(var flag in new[]{"-arenaSmokeTest","-arenaV11Test","-arenaVisualTest","-arenaCameraTest","-arenaPaperTest","-arenaComedyTest","-arenaP0ATest","-arenaJuiceTest","-arenaPddPalmTest","-arenaSpectatorTest"})
                if(Array.IndexOf(Environment.GetCommandLineArgs(),flag)>=0)return true;
            return false;
        }
        public static bool IsLegacySuite {get;} = Detect();
        private static bool Detect()
        {
                var args=Environment.GetCommandLineArgs();
                foreach(var flag in new[]{"-arenaSmokeTest","-arenaV11Test","-arenaVisualTest","-arenaCameraTest","-arenaPaperTest","-arenaComedyTest"})
                    if(Array.IndexOf(args,flag)>=0)return true;
                return false;
        }
    }
}
