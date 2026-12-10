using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    public static class AnimalVisualAuthoring
    {
        public const string CharacterFolder = "Assets/GameAssets/Prefabs/Animals";
        public const string ModelFolder = "Assets/GameAssets/Prefabs/Animals/GreyboxModels";
        public const string CatalogPath = "Assets/Resources/AnimalVisualCatalog.asset";
        [MenuItem("ArenaAnimals/Create Animal Model Templates")]
        public static void CreateTemplates()
        {
            Directory.CreateDirectory(CharacterFolder); Directory.CreateDirectory(ModelFolder);
            Directory.CreateDirectory("Assets/GameAssets/Materials/Animals"); Directory.CreateDirectory("Assets/Resources");
            ConfigTables.Load();
            var catalog = AssetDatabase.LoadAssetAtPath<AnimalVisualCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<AnimalVisualCatalog>();
                catalog.Animals = System.Array.Empty<AnimalVisualCatalog.Entry>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            catalog.Animals = System.Array.FindAll(catalog.Animals ?? System.Array.Empty<AnimalVisualCatalog.Entry>(), entry => entry != null && entry.AnimalConfigId > 0);
            var panda = EnsureCharacter(1001, "Animal_Panda", 1.7f, .72f);
            var rat = EnsureCharacter(1003, "Animal_Rat", 1.25f, .43f);
            EnsureEntry(catalog, 1001, panda); EnsureEntry(catalog, 1003, rat);
            EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            Debug.Log("[Visual] Editable character templates and runtime visual catalog are ready.");
        }
        private static void EnsureEntry(AnimalVisualCatalog catalog, int id, GameObject prefab)
        {
            if (catalog.Animals != null)
                foreach (var entry in catalog.Animals)
                    if (entry != null && entry.AnimalConfigId == id) { if (!entry.AnimalPrefab) entry.AnimalPrefab = prefab; return; }
            var entries = new System.Collections.Generic.List<AnimalVisualCatalog.Entry>(catalog.Animals ?? System.Array.Empty<AnimalVisualCatalog.Entry>());
            entries.RemoveAll(entry => entry == null);
            entries.Add(new AnimalVisualCatalog.Entry { AnimalConfigId = id, AnimalPrefab = prefab }); catalog.Animals = entries.ToArray();
        }
        private static GameObject EnsureCharacter(int id, string name, float height, float radius)
        {
            var path = CharacterFolder + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing) return existing; // Never overwrite an artist's chosen model on repeat runs.
            var fallbackPath = ModelFolder + "/" + name + "_Greybox.prefab";
            var fallback = AssetDatabase.LoadAssetAtPath<GameObject>(fallbackPath);
            if (!fallback)
            {
                var model = new GameObject(name + "_Greybox"); AnimalGreyboxVisuals.Create(model.transform, id); PersistMaterials(model);
                fallback = PrefabUtility.SaveAsPrefabAsset(model, fallbackPath); Object.DestroyImmediate(model);
            }
            var character = new GameObject(name); character.layer = 8;
            character.transform.position = Vector3.up * (height * .5f + Physics.defaultContactOffset);
            var collider = character.AddComponent<CapsuleCollider>(); collider.height = height; collider.radius = radius;
            var body = character.AddComponent<Rigidbody>(); body.mass = ConfigTables.Animals[id].mass;
            body.constraints = RigidbodyConstraints.FreezeRotation; body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            character.AddComponent<AnimalEntity>();
            var rig = character.AddComponent<AnimalVisualRig>(); rig.EnsureHierarchy(ConfigTables.Tuning.CarryHeight);
            var swapper = character.AddComponent<AnimalModelSwapper>();
            swapper.FallbackAnimalConfigId = id; swapper.FallbackModelPrefab = fallback; swapper.TargetHeight = height; swapper.ApplyModel();
            var prefab = PrefabUtility.SaveAsPrefabAsset(character, path); Object.DestroyImmediate(character); return prefab;
        }
        private static void PersistMaterials(GameObject model)
        {
            foreach (var renderer in model.GetComponentsInChildren<Renderer>())
            {
                var material = renderer.sharedMaterial;
                if (!material || AssetDatabase.Contains(material)) continue;
                var path = "Assets/GameAssets/Materials/Animals/Color_" + ColorUtility.ToHtmlStringRGBA(material.color) + ".mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!existing) { AssetDatabase.CreateAsset(material, path); existing = material; }
                renderer.sharedMaterial = existing;
            }
        }
        public static void CreateAndBuild() { CreateTemplates(); Phase1ProjectBuilder.BuildWindows(); }
    }
}
