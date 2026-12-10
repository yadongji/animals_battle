#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    public static class ItemBattleBatch1Authoring
    {
        private static readonly (int id, string relPath)[] AllPropArt =
        {
            (2501, "Assets/GameAssets/Paper/ItemBattle/Batch1/Item_2501_SuperGlue.png"),
            (2502, "Assets/GameAssets/Paper/ItemBattle/Batch1/Item_2502_TaserGun.png"),
            (2503, "Assets/GameAssets/Paper/ItemBattle/Batch1/Item_2503_SkyRocket.png"),
            (2504, "Assets/GameAssets/Paper/ItemBattle/Batch1/Item_2504_TNT.png"),
            (2505, "Assets/GameAssets/Paper/ItemBattle/Batch1/Item_2505_Mousetrap.png"),
            (2506, "Assets/GameAssets/Paper/ItemBattle/Batch2/Item_2506_SmokeBomb.png"),
            (2507, "Assets/GameAssets/Paper/ItemBattle/Batch2/Item_2507_FishingNet.png"),
            (2508, "Assets/GameAssets/Paper/ItemBattle/Batch2/Item_2508_BumperCar.png"),
            (2509, "Assets/GameAssets/Paper/ItemBattle/Batch2/Item_2509_WaterGun.png"),
            (2510, "Assets/GameAssets/Paper/ItemBattle/Batch2/Item_2510_Snowball.png"),
            (2511, "Assets/GameAssets/Paper/ItemBattle/Batch3/Item_2511_VacuumBlackHole.png"),
            (2512, "Assets/GameAssets/Paper/ItemBattle/Batch3/Item_2512_Trampoline.png"),
            (2205, "Assets/GameAssets/Paper/Food_2205_Pinecone.png"),
        };

        [MenuItem("ArenaAnimals/Item Battle/Prepare All 12 Prop Art Assets")]
        public static void ApplyAssets()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<PaperItemVisualCatalog>("Assets/Resources/PaperItemVisualCatalog.asset");
            if (!catalog) throw new InvalidOperationException("PaperItemVisualCatalog is required");
            int registered = 0;
            foreach (var (id, path) in AllPropArt)
            {
                if (!File.Exists(path))
                {
                    if (id <= 2505) throw new InvalidOperationException("Missing final prop art: " + path);
                    continue;
                }
                AssetDatabase.ImportAsset(path);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (!importer) continue;
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = true;
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 512;
                importer.SaveAndReimport();

                var entry = catalog.Find(id);
                if (entry == null)
                {
                    entry = new PaperItemVisualCatalog.Entry { ItemConfigId = id };
                    var items = catalog.Items;
                    Array.Resize(ref items, items.Length + 1);
                    items[items.Length - 1] = entry;
                    catalog.Items = items;
                }
                entry.Texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                entry.Size = id == 2205 ? new Vector2(.65f, .72f) : new Vector2(.85f, .85f);
                registered++;
            }
            EditorUtility.SetDirty(catalog);
            if (!AssetDatabase.LoadAssetAtPath<ItemBattleTuning>("Assets/Resources/ItemBattleTuning.asset"))
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ItemBattleTuning>(), "Assets/Resources/ItemBattleTuning.asset");
            AssetDatabase.SaveAssets();
            Debug.Log("[ITEM BATTLE] Registered " + registered + " prop icons and shared tuning ready.");
        }
        public static void BuildValidation() { ApplyAssets(); Phase1ProjectBuilder.BuildWindows(); }
    }
}
#endif
