#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    public static class P0BAuthoring
    {
        [MenuItem("ArenaAnimals/P0B/Prepare Five Animals Food And Bindings")]
        public static void Prepare()
        {
            const string tuningPath="Assets/Resources/P0BGameplayTuning.asset";
            if(!AssetDatabase.LoadAssetAtPath<P0BGameplayTuning>(tuningPath))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<P0BGameplayTuning>(),tuningPath);
            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<P0BGameplayTuning>(tuningPath));
            var catalog=AssetDatabase.LoadAssetAtPath<AnimalVisualCatalog>(AnimalVisualAuthoring.CatalogPath);var entries=new List<AnimalVisualCatalog.Entry>();
            string[] names={"Panda","Beetle","Rat","Cat","Gull"};
            for(int i=0;i<5;i++)
            {
                int id=1001+i;var prefab=catalog.FindPrefab(id);
                if(i==1||i==3||i==4)
                {
                    string modelPath=PaperVisualAuthoring.Folder+"/Models/Paper_"+names[i]+".prefab";var model=PrefabUtility.LoadPrefabContents(modelPath);
                    try
                    {
                        var paper=model.GetComponent<PaperBillboardVisual>();paper.BodyTex=PaperPlaceholderGenerator.Ensure("P0B_"+names[i]+"_Body",id,0,true);paper.UseModularFace=true;
                        var face=ScriptableObject.CreateInstance<FaceExpressionSet>();
                        face.Normal=PaperComedyArtGenerator.Face("P0B_"+names[i],EFaceExpression.Normal);face.AttackOrSmug=PaperComedyArtGenerator.Face("P0B_"+names[i],EFaceExpression.AttackOrSmug);
                        face.DriftPanic=PaperComedyArtGenerator.Face("P0B_"+names[i],EFaceExpression.DriftPanic);face.ScaredOrLifted=PaperComedyArtGenerator.Face("P0B_"+names[i],EFaceExpression.ScaredOrLifted);face.StunOrHurt=PaperComedyArtGenerator.Face("P0B_"+names[i],EFaceExpression.StunOrHurt);face.Sleep=PaperComedyArtGenerator.Face("P0B_"+names[i],EFaceExpression.Sleep);
                        string facePath=PaperVisualAuthoring.Folder+"/Faces/P0B_"+names[i]+".asset";var existing=AssetDatabase.LoadAssetAtPath<FaceExpressionSet>(facePath);if(!existing){AssetDatabase.CreateAsset(face,facePath);existing=face;}else{EditorUtility.CopySerialized(face,existing);UnityEngine.Object.DestroyImmediate(face);}
                        paper.FaceExpressions=existing;paper.ApplyPreview();PrefabUtility.SaveAsPrefabAsset(model,modelPath);
                    }finally{PrefabUtility.UnloadPrefabContents(model);}
                    var go=UnityEngine.Object.Instantiate(catalog.FindPrefab(1001));go.name="Animal_"+names[i]+"_Paper";
                    var capsule=go.GetComponent<CapsuleCollider>();capsule.radius=i==4?.4f:.53f;capsule.height=i==4?1.8f:1.5f;
                    var swap=go.GetComponent<AnimalModelSwapper>();swap.ModelPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);swap.FallbackAnimalConfigId=id;swap.TargetHeight=i==4?1.8f:1.6f;
                    var profile=go.GetComponent<AnimalMovementProfile>();if(profile)profile.ConfigureDefaults(false);swap.ApplyModelPreview();
                    prefab=PrefabUtility.SaveAsPrefabAsset(go,PaperVisualAuthoring.Folder+"/Animals/Animal_"+names[i]+"_Paper.prefab");UnityEngine.Object.DestroyImmediate(go);
                }
                entries.Add(new AnimalVisualCatalog.Entry{AnimalConfigId=id,AnimalPrefab=prefab});
            }
            catalog.Animals=entries.ToArray();EditorUtility.SetDirty(catalog);
            var items=AssetDatabase.LoadAssetAtPath<PaperItemVisualCatalog>("Assets/Resources/PaperItemVisualCatalog.asset");var list=new List<PaperItemVisualCatalog.Entry>(items.Items);
            foreach(int id in new[]{2201,2202,2203,2204,2104})
            {var row=list.Find(x=>x.ItemConfigId==id);if(row==null){row=new PaperItemVisualCatalog.Entry{ItemConfigId=id};list.Add(row);}row.Texture=PaperPlaceholderGenerator.Ensure("P0B_Food_"+id,id);row.Size=Vector2.one*.9f;}
            items.Items=list.ToArray();EditorUtility.SetDirty(items);AssetDatabase.SaveAssets();
#if ENABLE_XLUA
            CSObjectWrapEditor.Generator.GenAll();
#endif
            Phase1ProjectBuilder.PackLua();
        }
        public static void VerifyStubCompilation()
        {
#if ENABLE_XLUA
            throw new Exception("Disable ENABLE_XLUA for stub check");
#else
            System.IO.File.WriteAllText("Artifacts/p0b-stub-compile.txt","PASS: P0-B, E interaction, food and all smoke checks compile without ENABLE_XLUA");
#endif
        }
    }
}
#endif
