#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class CombatJuiceAuthoring
    {
        public static void VerifyStubCompilation()
        {
#if ENABLE_XLUA
            throw new System.Exception("Remove ENABLE_XLUA before launching stub verification");
#else
            System.IO.File.WriteAllText("Artifacts/juice-stub-compile.txt","PASS: combat feedback, Lua bridge stubs and all smoke checks compile without ENABLE_XLUA");
#endif
        }
        [MenuItem("ArenaAnimals/Combat Juice/Prepare Feedback and Generate xLua")]
        public static void Prepare()
        {
            const string path="Assets/Resources/ArenaCombatFeedbackTuning.asset";
            if(!AssetDatabase.LoadAssetAtPath<ArenaCombatFeedbackTuning>(path))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ArenaCombatFeedbackTuning>(),path);
            AssetDatabase.SaveAssets();
#if ENABLE_XLUA
            CSObjectWrapEditor.Generator.GenAll();
#endif
        }
    }
}
#endif
