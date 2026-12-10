using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    public static class PaperVisualAuthoring
    {
        public const string Folder = "Assets/GameAssets/Paper";
        private static T Asset<T>(string path, Func<T> create) where T : UnityEngine.Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset) return asset;
            asset = create(); AssetDatabase.CreateAsset(asset, path); return asset;
        }
        [MenuItem("ArenaAnimals/Paper/Create Assets And Activate Paper Visuals")]
        public static void CreateAndActivate()
        {
            Directory.CreateDirectory(Folder + "/Materials"); Directory.CreateDirectory(Folder + "/Models"); Directory.CreateDirectory(Folder + "/Animals");
            var shader = Shader.Find("ArenaAnimals/PaperStandee");
            if (!shader) throw new Exception("Paper shader not imported");
            var material = Asset(Folder + "/Materials/PaperCutout.mat", () => new Material(shader));
            var trail = Asset(Folder + "/Materials/ComicTrail.mat", () => new Material(Shader.Find("ArenaAnimals/PaperTrail")));
            var mesh = Asset(Folder + "/PaperQuad.asset", PaperStandeeRenderer.CreateFootQuad);
            var models = new GameObject[5]; var names = new[] { "Panda", "Beetle", "Rat", "Cat", "Gull" };
            var states = new[] { "Idle", "Walk", "Attack", "Sleep", "Crushed", "Hurt" };
            for (int i = 0; i < 5; i++)
            {
                var textures = new Texture2D[6];
                for (int j = 0; j < 6; j++) textures[j] = PaperPlaceholderGenerator.Ensure(names[i] + "_" + states[j], 1001 + i, j);
                string path = Folder + "/Models/Paper_" + names[i] + ".prefab";
                models[i] = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (models[i]) continue;
                var go = new GameObject("Paper_" + names[i]); var paper = go.AddComponent<PaperBillboardVisual>();
                paper.PaperMaterial = material; paper.QuadMesh = mesh;
                paper.IdleTex = textures[0]; paper.WalkTex = textures[1]; paper.AttackTex = textures[2]; paper.SleepTex = textures[3]; paper.CrushedTex = textures[4]; paper.HurtOrStunTex = textures[5];
                paper.Height = i == 2 ? 1.25f : 1.7f; paper.Width = i == 2 ? 1.25f : 1.65f;
                paper.BounceFreq = i == 0 ? 2.6f : i == 2 ? 3.5f : 3.4f; paper.BounceHeight = i == 0 ? .045f : i == 2 ? .1f : .07f;
                paper.SwayAngle = i == 0 ? 3 : i == 2 ? 8 : 5; paper.ApplyPreview();
                models[i] = PrefabUtility.SaveAsPrefabAsset(go, path); UnityEngine.Object.DestroyImmediate(go);
            }
            var itemCatalog = Asset("Assets/Resources/PaperItemVisualCatalog.asset", ScriptableObject.CreateInstance<PaperItemVisualCatalog>);
            if (itemCatalog.Items.Length == 0)
            {
                var ids = new[] { 2001, 2002, 2003, 2004, 2101, 2102, 2103 };
                var itemNames = new[] { "FoldingChair", "Pan", "Duster", "Book", "Banana", "Durian", "RedFlower" };
                itemCatalog.Items = new PaperItemVisualCatalog.Entry[ids.Length];
                for (int i = 0; i < ids.Length; i++) itemCatalog.Items[i] = new PaperItemVisualCatalog.Entry {
                    ItemConfigId = ids[i], Texture = PaperPlaceholderGenerator.Ensure(itemNames[i], ids[i]),
                    Size = ids[i] == 2101 ? new Vector2(.85f, .5f) : ids[i] == 2102 ? new Vector2(.85f, .85f) : Vector2.one };
                itemCatalog.PaperMaterial = material; itemCatalog.TrailMaterial = trail; itemCatalog.QuadMesh = mesh;
                EditorUtility.SetDirty(itemCatalog);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<AnimalVisualCatalog>(AnimalVisualAuthoring.CatalogPath);
            foreach (int index in new[] { 0, 2 })
            {
                int id = 1001 + index; string path = Folder + "/Animals/Animal_" + names[index] + "_Paper.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab)
                {
                    // Copy the existing character: keep every Rigidbody/collider/throw setting and anchor value.
                    var source = catalog.FindPrefab(id); var go = UnityEngine.Object.Instantiate(source);
                    go.name = "Animal_" + names[index] + "_Paper";
                    var swapper = go.GetComponent<AnimalModelSwapper>(); swapper.ModelPrefab = models[index];
                    swapper.ApplyModelPreview(); prefab = PrefabUtility.SaveAsPrefabAsset(go, path); UnityEngine.Object.DestroyImmediate(go);
                }
                foreach (var entry in catalog.Animals) if (entry.AnimalConfigId == id) entry.AnimalPrefab = prefab;
            }
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[Paper] Cutout material, foot mesh, 37 white-border textures, 5 paper models and 2 unchanged-physics characters ready.");
        }
        public static void CreateAndBuild() { CreateAndActivate(); Phase1ProjectBuilder.BuildWindows(); }
    }
}
