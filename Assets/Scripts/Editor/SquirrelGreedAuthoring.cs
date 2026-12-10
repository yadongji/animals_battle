#if UNITY_EDITOR
using UnityEditor;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class SquirrelGreedAuthoring
    {
        public static void BuildValidation(){var t=AssetDatabase.LoadAssetAtPath<AllStarCombatTuning>("Assets/Resources/AllStarCombatTuning.asset");if(t){EditorUtility.SetDirty(t);AssetDatabase.SaveAssets();}Phase1ProjectBuilder.BuildWindows();}
    }
}
#endif
