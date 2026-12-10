using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ArenaAnimals.Editor
{
    /// <summary>
    /// 一键打包 Windows 联机双开测试客户端，方便本机“Editor 当 Host + EXE 当 Client”直连 127.0.0.1 实测联机吃鸡。
    /// </summary>
    public static class MultiplayerTestBuilder
    {
        [MenuItem("ArenaAnimals/Build Windows Multiplayer Test EXE")]
        public static void BuildWindowsMultiplayerTestExe()
        {
            Phase1ProjectBuilder.PackLua();
            const string scenePath = "Assets/Scenes/Phase1Greybox.unity";
            if (!File.Exists(scenePath))
            {
                Debug.LogError("[MultiplayerTestBuilder] 未找到场景: " + scenePath);
                return;
            }

            string outDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "MultiplayerTest"));
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "ArenaAnimals.exe");

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.runInBackground = true; // 关键：双开窗口切焦点时后台窗口绝不暂停网络同步！

            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            };

            var report = WindowsPaperBuildGraphics.BuildPlayer(options);
            Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/camera-iron-multiplayer-build.txt",$"{report.summary.result}\nErrors: {report.summary.totalErrors}\nWarnings: {report.summary.totalWarnings}\n");
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[MultiplayerTestBuilder] 联机测试 EXE 构建成功！路径：{exePath}");
                if(!Application.isBatchMode)EditorUtility.RevealInFinder(exePath);
            }
            else
            {
                Debug.LogError($"[MultiplayerTestBuilder] 构建失败：{report.summary.result}");
            }
        }
    }
}
