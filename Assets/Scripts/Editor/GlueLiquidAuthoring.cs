#if UNITY_EDITOR
using UnityEditor;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class GlueLiquidAuthoring
    {
        public static void BuildValidation()
        {
            var t=AssetDatabase.LoadAssetAtPath<ItemBattleTuning>("Assets/Resources/ItemBattleTuning.asset");
            if(!t||t.GlueRadius<=0||t.GluePoolDuration<=0||t.GlueSlowMaxDuration<=0||t.GlueUnstickDuration<=0)
                throw new System.InvalidOperationException("Liquid glue tuning asset is missing or contains nonpositive durations/radius.");
            // Preserve the designer's Inspector adjustments on subsequent builds.
            Phase1ProjectBuilder.BuildWindows();
        }
        public static void BuildRelease()
        {
            // Compile/package this change independently of unrelated art diagnostics.
            int width=PlayerSettings.defaultScreenWidth,height=PlayerSettings.defaultScreenHeight;
            var mode=PlayerSettings.fullScreenMode;bool background=PlayerSettings.runInBackground;
            try
            {
                SteamIntegrationAudit.VerifyCompilation();BuildValidation();
                MultiplayerTestBuilder.BuildWindowsMultiplayerTestExe();SteamFriendsTestBuilder.Build();
                foreach(string path in new[]{"Artifacts/build-result.txt","Artifacts/camera-iron-multiplayer-build.txt","Artifacts/steam-friends-build.txt"})
                {
                    string result=System.IO.File.ReadAllText(path);
                    if(!result.Contains("Succeeded")||!result.Contains("Errors: 0")||!result.Contains("Warnings: 0"))
                        throw new System.InvalidOperationException("Build validation failed: "+path);
                }
            }
            finally{PlayerSettings.defaultScreenWidth=width;PlayerSettings.defaultScreenHeight=height;PlayerSettings.fullScreenMode=mode;PlayerSettings.runInBackground=background;}
        }
    }
}
#endif
