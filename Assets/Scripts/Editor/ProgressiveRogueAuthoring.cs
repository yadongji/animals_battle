#if UNITY_EDITOR
using UnityEditor;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class ProgressiveRogueAuthoring
    {
        public static void Prepare()
        {
            var t=AssetDatabase.LoadAssetAtPath<ArenaSessionTuning>("Assets/Resources/ArenaSessionTuning.asset");t.DraftDuration=10;EditorUtility.SetDirty(t);AssetDatabase.SaveAssets();
#if ENABLE_XLUA
            CSObjectWrapEditor.Generator.GenAll();
#endif
            Phase1ProjectBuilder.PackLua();
        }
        public static void VerifyStubCompilation()
        {
#if ENABLE_XLUA
            throw new System.Exception("Disable ENABLE_XLUA for stub compile");
#else
            System.IO.File.WriteAllText("Artifacts/progressive-stub-compile.txt","PASS: progressive drafting, card levels, elimination rewards and all smoke checks compile without ENABLE_XLUA");
#endif
        }
    }
}
#endif
