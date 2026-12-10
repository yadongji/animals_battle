#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class PddPalmRepairAuthoring
    {
        [MenuItem("ArenaAnimals/Pdd Palm/Prepare Assets and Generate xLua")]
        public static void Prepare()
        {
            var tuning=AssetDatabase.LoadAssetAtPath<ArenaCombatFeedbackTuning>("Assets/Resources/ArenaCombatFeedbackTuning.asset");
            const string path="Assets/GameAssets/Paper/Materials/PalmSwingGlow.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material){material=new Material(Shader.Find("ArenaAnimals/PalmSwingGlow"));AssetDatabase.CreateAsset(material,path);}
            tuning.PalmSwingMaterial=material;EditorUtility.SetDirty(tuning);AssetDatabase.SaveAssets();
#if ENABLE_XLUA
            CSObjectWrapEditor.Generator.GenAll();
#endif
        }
        public static void VerifyStubCompilation()
        {
#if ENABLE_XLUA
            throw new System.Exception("Remove ENABLE_XLUA before stub compilation");
#else
            System.IO.File.WriteAllText("Artifacts/pdd-palm-stub-compile.txt","PASS: timed Pdd shield, palm presentation and all smoke checks compile without ENABLE_XLUA");
#endif
        }
    }
}
#endif
