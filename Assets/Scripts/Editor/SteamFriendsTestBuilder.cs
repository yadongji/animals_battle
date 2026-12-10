using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArenaAnimals.Editor
{
    /// <summary>Used by every Windows build, including the existing single-player and KCP build menus.</summary>
    public sealed class SteamWindowsBuildPackaging : IPostprocessBuildWithReport
    {
        public int callbackOrder => 100;
        public void OnPostprocessBuild(BuildReport report)
        {
            if(report.summary.platform!=BuildTarget.StandaloneWindows64)return;
            CopyRuntime(Path.GetDirectoryName(report.summary.outputPath));
        }
        internal static void CopyRuntime(string folder)
        {
            const string dll="Assets/ThirdParty/Steamworks.NET/Plugins/steam_api64.dll";
            if(!File.Exists(dll))
            {
#if ENABLE_STEAMWORKS
                throw new BuildFailedException("Steamworks.NET matching native DLL is missing: "+dll);
#else
                return;
#endif
            }
            File.Copy(dll,Path.Combine(folder,"steam_api64.dll"),true);
            File.WriteAllText(Path.Combine(folder,"steam_appid.txt"),"480",new System.Text.UTF8Encoding(false));
        }
    }
    public static class SteamFriendsTestBuilder
    {
        [MenuItem("ArenaAnimals/Build Windows Steam Friends Test ZIP (AppID 480)")]
        public static void Build()
        {
            int width=PlayerSettings.defaultScreenWidth,height=PlayerSettings.defaultScreenHeight;
            var mode=PlayerSettings.fullScreenMode;bool background=PlayerSettings.runInBackground;
            try{BuildPackage();}
            finally{PlayerSettings.defaultScreenWidth=width;PlayerSettings.defaultScreenHeight=height;PlayerSettings.fullScreenMode=mode;PlayerSettings.runInBackground=background;}
        }
        private static void BuildPackage()
        {
#if !(ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS)
            throw new BuildFailedException("Enable ENABLE_MIRROR, ENABLE_STEAMWORKS and ENABLE_FIZZY_STEAMWORKS before building the friends package.");
#else
            Phase1ProjectBuilder.PackLua();
            string folder=Path.GetFullPath("Builds/SteamFriendsTest");Directory.CreateDirectory(folder);
            PlayerSettings.runInBackground=true;PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            var report=WindowsPaperBuildGraphics.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Phase1Greybox.unity"},locationPathName=Path.Combine(folder,"ArenaAnimals.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/steam-friends-build.txt",$"{report.summary.result}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\n");
            if(report.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Steam friends build failed.");
            File.WriteAllText(Path.Combine(folder,"好友联机说明.txt"),"测试 AppID 480\n1. 每位好友先启动 Steam，并使用不同的已登录账号。\n2. 房主点击创建联机房间，保持建房模式为 Steam 好友 P2P；在准备大厅点击邀请 Steam 好友。\n3. 好友接受邀请，选动物并准备；房主开始。战后返回大厅不断线。\n\n覆盖界面不可用时，复制大厅数字房间码，好友填入加入栏。\n本机双开请点击建房模式切换 KCP，客机填写 127.0.0.1。\n没有运行 Steam 会自动使用 KCP；互联网好友 P2P 需要双方 Steam 均已登录。\n测试成就保存在游戏本地；480 不提供本游戏专属成就。\n");
            const string zip="Builds/SteamFriendsTest-480.zip";
            // Keep exactly one current friends package; validation evidence lives in Artifacts.
            if(File.Exists(zip))File.Delete(zip);
            ZipFile.CreateFromDirectory(folder,zip,System.IO.Compression.CompressionLevel.Optimal,false);
            Debug.Log("[SteamFriendsTestBuilder] Ready: "+Path.GetFullPath(zip));
            if(!Application.isBatchMode)EditorUtility.RevealInFinder(Path.GetFullPath(zip));
#endif
        }
    }
}
