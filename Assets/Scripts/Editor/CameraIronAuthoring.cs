#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    public static class CameraIronAuthoring
    {
        public static void Prepare()
        {
            const string path="Assets/Resources/ArenaWallCameraFade.mat";
            var fade=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!fade){fade=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(fade,path);}
            fade.SetFloat("_Mode",2);fade.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);fade.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);fade.SetInt("_ZWrite",0);
            fade.DisableKeyword("_ALPHATEST_ON");fade.DisableKeyword("_ALPHAPREMULTIPLY_ON");fade.EnableKeyword("_ALPHABLEND_ON");fade.renderQueue=3000;EditorUtility.SetDirty(fade);AssetDatabase.SaveAssets();
            var scene=EditorSceneManager.OpenScene(Phase1ProjectBuilder.ScenePath);
            var camera=Object.FindFirstObjectByType<ArenaThirdPersonCamera>();
            camera.Mode=EArenaCameraMode.FreeOrbitThirdPerson;camera.FreeOrbitThirdPerson.Pitch=25;camera.FreeOrbitThirdPerson.Distance=9.5f;camera.FreeOrbitThirdPerson.ForwardLookAhead=.25f;camera.FadeArenaWallInsteadOfZoom=true;
            EditorUtility.SetDirty(camera);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Phase1ProjectBuilder.PackLua(); // Existing xLua generated wrappers are deliberately untouched.
        }
        public static void VerifyStubCompilation()
        {
#if ENABLE_XLUA
            throw new System.Exception("Disable ENABLE_XLUA for stub compile");
#else
            System.IO.File.WriteAllText("Artifacts/camera-iron-stub-compile.txt","PASS: camera wall fade, causal reactions, critical Iron Stomach and smoke checks compile without ENABLE_XLUA");
#endif
        }
        public static void VerifyNoPluginsCompilation()
        {
#if ENABLE_XLUA || ENABLE_MIRROR
            throw new System.Exception("Disable ENABLE_XLUA and ENABLE_MIRROR for fallback compile");
#else
            System.IO.File.WriteAllText("Artifacts/camera-iron-no-plugins.txt","PASS: camera wall fade, causal reactions, critical Iron Stomach and smoke checks compile without ENABLE_XLUA and ENABLE_MIRROR");
#endif
        }
        public static void PrepareAndBuild(){Prepare();Phase1ProjectBuilder.BuildWindows();}
    }
}
#endif
