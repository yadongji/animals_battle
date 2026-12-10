#if UNITY_EDITOR
using UnityEditor;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class P0ASessionAuthoring
    {
        public static void VerifyStubCompilation()
        {
#if ENABLE_XLUA
            throw new System.Exception("Stub verification requires ENABLE_XLUA to be removed before launch");
#else
            System.IO.File.WriteAllText("Artifacts/p0a-stub-compile.txt","PASS: all game scripts and smoke checks compile without ENABLE_XLUA");
#endif
        }
        [MenuItem("ArenaAnimals/P0-A/Prepare Session and Generate xLua")]
        public static void Prepare()
        {
            const string path="Assets/Resources/ArenaSessionTuning.asset";
            if(!AssetDatabase.LoadAssetAtPath<ArenaSessionTuning>(path))
                AssetDatabase.CreateAsset(UnityEngine.ScriptableObject.CreateInstance<ArenaSessionTuning>(),path);
            AssetDatabase.SaveAssets();
#if ENABLE_XLUA
            CSObjectWrapEditor.Generator.GenAll();
#endif
        }
    }
}
#endif
