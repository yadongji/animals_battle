using System;
using System.IO;
using UnityEditor;
namespace ArenaAnimals.Editor
{
    public static class SteamReleaseValidationBuild
    {
        public static void BuildAll()
        {
            int width=PlayerSettings.defaultScreenWidth,height=PlayerSettings.defaultScreenHeight;
            var mode=PlayerSettings.fullScreenMode;bool background=PlayerSettings.runInBackground;
            try{BuildPlayers();}
            finally{PlayerSettings.defaultScreenWidth=width;PlayerSettings.defaultScreenHeight=height;PlayerSettings.fullScreenMode=mode;PlayerSettings.runInBackground=background;}
        }
        private static void BuildPlayers()
        {
            SteamIntegrationAudit.VerifyCompilation();
            CommercialPandaAssetAudit.Validate();
            Phase1ProjectBuilder.BuildWindows();
            File.Copy("Artifacts/build-result.txt","Artifacts/steam-windows-build-result.txt",true);
            MultiplayerTestBuilder.BuildWindowsMultiplayerTestExe();
            File.Copy("Artifacts/camera-iron-multiplayer-build.txt","Artifacts/steam-multiplayer-build-result.txt",true);
            SteamFriendsTestBuilder.Build();
            foreach(string file in new[]{"Artifacts/steam-windows-build-result.txt","Artifacts/steam-multiplayer-build-result.txt","Artifacts/steam-friends-build.txt"})
            {
                string report=File.ReadAllText(file);
                if(!report.Contains("Succeeded")||!report.Contains("Errors: 0")||!report.Contains("Warnings: 0"))throw new Exception("Build validation failed: "+file);
            }
        }
    }
}
