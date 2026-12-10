using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.SceneManagement;
using ArenaAnimals.Config;
using ArenaAnimals.Core;

namespace ArenaAnimals.Editor
{
    public static class Phase1ProjectBuilder
    {
        public const string ScenePath = "Assets/Scenes/Phase1Greybox.unity";
        [MenuItem("ArenaAnimals/Create Phase1 Greybox Scene")]
        public static void CreateScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Directory.CreateDirectory("Assets/Scenes"); Directory.CreateDirectory("Assets/Resources");
            if (!AssetDatabase.LoadAssetAtPath<ArenaTuning>("Assets/Resources/ArenaTuning.asset"))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ArenaTuning>(), "Assets/Resources/ArenaTuning.asset");
            ConfigTables.Load();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientLight = new Color(.47f, .53f, .65f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder); ground.name = "圆盘_半径14米";
            float radius = ConfigTables.Maps[4000].disc_radius;
            ground.transform.position = new Vector3(0, -.5f, 0); ground.transform.localScale = new Vector3(radius * 2, .5f, radius * 2);
            // Unity's cylinder primitive has a CapsuleCollider. Scaling it into a disc creates a huge curved collider.
            UnityEngine.Object.DestroyImmediate(ground.GetComponent<Collider>());
            ground.AddComponent<MeshCollider>().sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;
            Directory.CreateDirectory("Assets/GameAssets/Materials");
            var discMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/GameAssets/Materials/Disc.mat");
            if (!discMaterial)
            {
                discMaterial = new Material(Shader.Find("Standard"));
                discMaterial.SetFloat("_Glossiness", .18f);
                AssetDatabase.CreateAsset(discMaterial, "Assets/GameAssets/Materials/Disc.mat");
            }
            discMaterial.color = new Color(.055f, .075f, .1f);
            EditorUtility.SetDirty(discMaterial);
            ground.GetComponent<Renderer>().sharedMaterial = discMaterial;
            var edge = ArenaVisuals.Line("圆盘边界", ground.transform, new Color(.55f, .68f, .77f), .12f);
            ArenaVisuals.SetCircle(edge, new Vector3(0, .03f, 0), radius - .08f);
            // Persist the otherwise runtime-created line material in the scene asset.
            var rimMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/GameAssets/Materials/Rim.mat");
            if (!rimMaterial) { rimMaterial = new Material(Shader.Find("Sprites/Default")); AssetDatabase.CreateAsset(rimMaterial, "Assets/GameAssets/Materials/Rim.mat"); }
            edge.sharedMaterial = rimMaterial;
            var center = ArenaVisuals.Line("圆心", null, new Color(.36f, .43f, .52f), .07f);
            ArenaVisuals.SetCircle(center, new Vector3(0, .035f, 0), 2.2f); center.sharedMaterial = rimMaterial;
            var light = new GameObject("主光源").AddComponent<Light>(); light.type = LightType.Directional;
            light.intensity = 1.5f; light.shadows = LightShadows.Soft; light.transform.rotation = Quaternion.Euler(50, -25, 0);
            var camera = new GameObject("Main Camera").AddComponent<Camera>(); camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 7.2f, -9.3f); camera.transform.rotation = Quaternion.Euler(32, 0, 0);
            camera.orthographic = false; camera.fieldOfView = 55; camera.nearClipPlane = .1f; camera.farClipPlane = 150;
            camera.gameObject.AddComponent<ArenaAnimals.Presentation.ArenaThirdPersonCamera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.035f, .055f, .085f);
            camera.gameObject.AddComponent<AudioListener>();
            new GameObject("GameEntry").AddComponent<GameEntry>();
            V11ProjectUpgrader.AddOrUpdateWalls(scene);
            Phase1SceneHierarchyOrganizer.OrganizeScene(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "ArenaAnimals"; PlayerSettings.productName = "大乱斗";
            PlayerSettings.applicationIdentifier = "com.arenaanimals.brawl";
            PlayerSettings.defaultScreenWidth = 1440; PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.allowUnsafeCode = true;
            QualitySettings.vSyncCount = 1; QualitySettings.shadows = ShadowQuality.All;
            Time.fixedDeltaTime = .02f; Physics.gravity = new Vector3(0, -18f, 0);
            AssetDatabase.SaveAssets(); PackLua();
            Debug.Log("[Phase1] Greybox scene created: " + ScenePath);
        }
        [MenuItem("ArenaAnimals/Pack Lua For Build")]
        public static void PackLua()
        {
            var source = Path.GetFullPath("Assets/LuaScripts");
            var output = Path.GetFullPath("Assets/Resources/LuaScripts");
            Directory.CreateDirectory(output);
            foreach (var file in Directory.GetFiles(source, "*.lua", SearchOption.AllDirectories))
            {
                var relative = Path.GetRelativePath(source, file);
                var destination = Path.Combine(output, relative + ".txt");
                Directory.CreateDirectory(Path.GetDirectoryName(destination)); File.Copy(file, destination, true);
            }
            AssetDatabase.Refresh();
        }
        public static void BuildWindows()
        {
            PackLua();
            Directory.CreateDirectory("Builds/Windows");
            var result = WindowsPaperBuildGraphics.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { ScenePath }, locationPathName = "Builds/Windows/大乱斗.exe",
                target = BuildTarget.StandaloneWindows64, options = BuildOptions.Development
            });
            File.WriteAllText("Artifacts/build-result.txt", $"{result.summary.result}\nErrors: {result.summary.totalErrors}\nWarnings: {result.summary.totalWarnings}\nSize: {result.summary.totalSize}\n");
            if (result.summary.result != BuildResult.Succeeded) throw new Exception("Windows build failed");
        }
        public static void PrepareAndBuild() { CreateScene(); BuildWindows(); }
    }
}
