using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using UnityEditor.SceneManagement;
using ArenaAnimals.Config;
using ArenaAnimals.Combat;

namespace ArenaAnimals.Editor
{
    public static class V11ProjectUpgrader
    {
        public const string WallPrefabPath = "Assets/GameAssets/Prefabs/Greybox/ArenaWall.prefab";
        public static void EnsureWallTagAndLayer()
        {
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags = settings.FindProperty("tags"); bool exists = false;
            for (int i = 0; i < tags.arraySize; i++) if (tags.GetArrayElementAtIndex(i).stringValue == ArenaBoundaryComp.WallTag) exists = true;
            if (!exists) { tags.InsertArrayElementAtIndex(tags.arraySize); tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = ArenaBoundaryComp.WallTag; }
            var layer = settings.FindProperty("layers").GetArrayElementAtIndex(ArenaBoundaryComp.WallLayer);
            if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != ArenaBoundaryComp.WallTag)
                throw new System.InvalidOperationException("Layer 10 is already used; refusing to overwrite it.");
            layer.stringValue = ArenaBoundaryComp.WallTag; settings.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void AddOrUpdateWalls(Scene scene)
        {
            EnsureWallTagAndLayer(); ConfigTables.Load();
            var tuning = ConfigTables.Tuning;
            Directory.CreateDirectory("Assets/GameAssets/Materials"); Directory.CreateDirectory("Assets/GameAssets/Prefabs/Greybox");
            const string materialPath = "Assets/GameAssets/Materials/ArenaWallBouncy.physicMaterial";
            var physicsMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(materialPath);
            if (!physicsMaterial) { physicsMaterial = new PhysicsMaterial("ArenaWallBouncy"); AssetDatabase.CreateAsset(physicsMaterial, materialPath); }
            physicsMaterial.bounciness = tuning.WallBounciness;
            physicsMaterial.dynamicFriction = physicsMaterial.staticFriction = tuning.WallFriction;
            physicsMaterial.bounceCombine = PhysicsMaterialCombine.Maximum; physicsMaterial.frictionCombine = PhysicsMaterialCombine.Minimum;
            EditorUtility.SetDirty(physicsMaterial);
            const string visualPath = "Assets/GameAssets/Materials/ArenaWall.mat";
            var visualMaterial = AssetDatabase.LoadAssetAtPath<Material>(visualPath);
            if (!visualMaterial)
            {
                visualMaterial = new Material(Shader.Find("Standard")) { color = new Color(.1f, .14f, .2f) };
                visualMaterial.SetFloat("_Glossiness", .15f); AssetDatabase.CreateAsset(visualMaterial, visualPath);
            }
            string sceneWallName="ArenaWall";
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach(var existing in root.GetComponentsInChildren<ArenaBoundaryComp>(true))
                    if(existing){sceneWallName=existing.name;if(Application.isBatchMode)Object.DestroyImmediate(existing.gameObject);else Undo.DestroyObjectImmediate(existing.gameObject);}
            }
            var temporary = new GameObject("ArenaWall_环形围墙");
            temporary.AddComponent<ArenaBoundaryComp>().Build(ConfigTables.Maps[4000].disc_radius, tuning, physicsMaterial, visualMaterial);
            var prefab = PrefabUtility.SaveAsPrefabAsset(temporary, WallPrefabPath);
            Object.DestroyImmediate(temporary);
            var wall = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            wall.name=sceneWallName;
            if (!Application.isBatchMode) Undo.RegisterCreatedObjectUndo(wall, "Upgrade arena walls");
            Phase1SceneHierarchyOrganizer.OrganizeScene(scene);
            EditorUtility.SetDirty(tuning); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene);
        }
        [MenuItem("ArenaAnimals/Upgrade Current Scene to v1.1 Walls")]
        public static void UpgradeScene()
        {
            var scene = Application.isBatchMode
                ? EditorSceneManager.OpenScene(Phase1ProjectBuilder.ScenePath) : SceneManager.GetActiveScene();
            AddOrUpdateWalls(scene);
            if (!string.IsNullOrEmpty(scene.path)) EditorSceneManager.SaveScene(scene);
            Phase1ProjectBuilder.PackLua();
            Debug.Log("[v1.1] Upgraded ring wall additively; existing scene objects and combat tuning preserved.");
        }
        public static void UpgradeAndBuild() { UpgradeScene(); Phase1ProjectBuilder.BuildWindows(); }
    }
}
