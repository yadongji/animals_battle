using UnityEditor;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class ChaosPropAuthoring
    {
        [MenuItem("ArenaAnimals/Chaos Props/Prepare Tuning and Build")]
        public static void PrepareAndBuild()
        {
            const string path="Assets/Resources/ChaosPropTuning.asset";
            if(!AssetDatabase.LoadAssetAtPath<ChaosPropTuning>(path))AssetDatabase.CreateAsset(UnityEngine.ScriptableObject.CreateInstance<ChaosPropTuning>(),path);
            AssetDatabase.SaveAssets();SteamReleaseValidationBuild.BuildAll();
        }
    }
}
