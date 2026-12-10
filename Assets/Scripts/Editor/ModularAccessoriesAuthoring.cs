#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    public static class ModularAccessoriesAuthoring
    {
        [MenuItem("ArenaAnimals/Wardrobe/Prepare Four Slots And Build")]
        public static void PrepareAndBuild()
        {
            const string path="Assets/Resources/WardrobeAccessoryCatalog.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<WardrobeAccessoryCatalog>(path);
            if(!catalog){catalog=ScriptableObject.CreateInstance<WardrobeAccessoryCatalog>();catalog.EnsureDefaults();AssetDatabase.CreateAsset(catalog,path);foreach(var entry in catalog.Entries){if(entry.Texture)AssetDatabase.AddObjectToAsset(entry.Texture,catalog);}EditorUtility.SetDirty(catalog);}
            const string pace="Assets/Resources/ArenaPaceTuning.asset";
            if(!AssetDatabase.LoadAssetAtPath<ArenaPaceTuning>(pace))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ArenaPaceTuning>(),pace);
            AssetDatabase.SaveAssets();SteamReleaseValidationBuild.BuildAll();
        }
    }
}
#endif
