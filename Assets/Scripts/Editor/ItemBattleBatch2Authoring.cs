#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    public static class ItemBattleBatch2Authoring
    {
        [MenuItem("ArenaAnimals/Item Battle/Prepare Batch 2 Assets")]
        public static void ApplyAssets()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<PaperItemVisualCatalog>("Assets/Resources/PaperItemVisualCatalog.asset");
            if(!catalog)throw new InvalidOperationException("PaperItemVisualCatalog is required");
            string[] names={"SmokeBomb","FishingNet","BumperCar","WaterGun","Snowball"};
            for(int i=0;i<5;i++)
            {
                string path="Assets/GameAssets/Paper/ItemBattle/Batch2/Item_"+(2506+i)+"_"+names[i]+".png";
                AssetDatabase.ImportAsset(path);var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(!importer)throw new InvalidOperationException("Missing final prop art: "+path);
                importer.textureType=TextureImporterType.Default;importer.sRGBTexture=true;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=512;importer.SaveAndReimport();
                var entry=catalog.Find(2506+i);if(entry==null){entry=new PaperItemVisualCatalog.Entry{ItemConfigId=2506+i};var items=catalog.Items;Array.Resize(ref items,items.Length+1);items[items.Length-1]=entry;catalog.Items=items;}
                entry.Texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);entry.Size=new Vector2(.85f,.85f);
            }
            EditorUtility.SetDirty(catalog);
            if(!AssetDatabase.LoadAssetAtPath<ItemBattleTuning>("Assets/Resources/ItemBattleTuning.asset"))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ItemBattleTuning>(),"Assets/Resources/ItemBattleTuning.asset");
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<ItemBattleTuning>("Assets/Resources/ItemBattleTuning.asset"));AssetDatabase.SaveAssets();Debug.Log("[ITEM BATTLE] Batch2 five icons and shared tuning ready.");
        }
        public static void BuildValidation(){ApplyAssets();Phase1ProjectBuilder.BuildWindows();}
    }
}
#endif
