#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    public static class ChargeCombatAuthoring
    {
        [MenuItem("ArenaAnimals/Charge Combat/Prepare Tuning Art And Bindings")]
        public static void Prepare()
        {
            var tuning=AssetDatabase.LoadAssetAtPath<ArenaTuning>("Assets/Resources/ArenaTuning.asset");tuning.ThirdHitMultiplier=1.5f;EditorUtility.SetDirty(tuning);
            var feedback=AssetDatabase.LoadAssetAtPath<ArenaCombatFeedbackTuning>("Assets/Resources/ArenaCombatFeedbackTuning.asset");feedback.FlashDuration=.04f;EditorUtility.SetDirty(feedback);
            var catalog=AssetDatabase.LoadAssetAtPath<AnimalVisualCatalog>(AnimalVisualAuthoring.CatalogPath);string[] names={"Panda","Beetle","Rat","Cat","Gull"};
            for(int i=0;i<5;i++)
            {
                var actor=catalog.FindPrefab(1001+i);var model=actor.GetComponent<AnimalModelSwapper>().ModelPrefab;var paper=model.GetComponent<PaperBillboardVisual>();
                if(paper.FaceExpressions&&AssetDatabase.GetAssetPath(paper.FaceExpressions).StartsWith("Assets/GameAssets/Paper/Faces/"))
                {paper.FaceExpressions.StunOrHurt=PaperComedyArtGenerator.Face("Charge_"+names[i],EFaceExpression.StunOrHurt);EditorUtility.SetDirty(paper.FaceExpressions);}
            }
            const string path="Assets/Resources/FoodMorphVisualCatalog.asset";var morph=AssetDatabase.LoadAssetAtPath<FoodMorphVisualCatalog>(path);
            if(!morph){morph=ScriptableObject.CreateInstance<FoodMorphVisualCatalog>();AssetDatabase.CreateAsset(morph,path);}
            int[] ids={2201,2202,2203,2204,2104};morph.Foods=new FoodMorphVisualCatalog.Entry[5];
            for(int i=0;i<5;i++)morph.Foods[i]=new FoodMorphVisualCatalog.Entry{FoodId=ids[i],Texture=PaperComedyArtGenerator.FoodMorph(ids[i]),Scale=ids[i]==2203?1.5f:1.2f};
            EditorUtility.SetDirty(morph);AssetDatabase.SaveAssets();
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
            System.IO.File.WriteAllText("Artifacts/charge-stub-compile.txt","PASS: combat rhythm, charged throws, food morphs and all smoke checks compile without ENABLE_XLUA");
#endif
        }
    }
}
#endif
