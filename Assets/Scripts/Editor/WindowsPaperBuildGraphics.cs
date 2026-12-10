#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine.Rendering;
namespace ArenaAnimals.Editor
{
    /// <summary>Stable Windows default for the paper/stencil player; restores the artist's Editor settings.</summary>
    internal static class WindowsPaperBuildGraphics
    {
        internal static BuildReport BuildPlayer(BuildPlayerOptions options)
        {
            const BuildTarget target=BuildTarget.StandaloneWindows64;
            bool automatic=PlayerSettings.GetUseDefaultGraphicsAPIs(target);
            var previous=PlayerSettings.GetGraphicsAPIs(target);
            try
            {
                PlayerSettings.SetUseDefaultGraphicsAPIs(target,false);
                PlayerSettings.SetGraphicsAPIs(target,new[]{GraphicsDeviceType.Direct3D11,GraphicsDeviceType.Direct3D12});
                return BuildPipeline.BuildPlayer(options);
            }
            finally{PlayerSettings.SetGraphicsAPIs(target,previous);PlayerSettings.SetUseDefaultGraphicsAPIs(target,automatic);}
        }
    }
}
#endif
