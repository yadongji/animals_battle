using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    public static class PaperComedyAuthoring
    {
        private const string Faces="Assets/GameAssets/Paper/Faces";
        [MenuItem("ArenaAnimals/Paper/Upgrade Comedy And Modular Faces")]
        public static void UpgradeAssets()
        {
            Directory.CreateDirectory(Faces);
            string[] names={"Panda","Beetle","Rat","Cat","Gull"};
            for(int i=0;i<names.Length;i++)
            {
                string facePath=Faces+"/Face_"+names[i]+".asset";var expressions=AssetDatabase.LoadAssetAtPath<FaceExpressionSet>(facePath);
                if(!expressions)
                {
                    expressions=ScriptableObject.CreateInstance<FaceExpressionSet>();
                    expressions.Normal=PaperComedyArtGenerator.Face(names[i],EFaceExpression.Normal);expressions.DriftPanic=PaperComedyArtGenerator.Face(names[i],EFaceExpression.DriftPanic);
                    expressions.AttackOrSmug=PaperComedyArtGenerator.Face(names[i],EFaceExpression.AttackOrSmug);expressions.ScaredOrLifted=PaperComedyArtGenerator.Face(names[i],EFaceExpression.ScaredOrLifted);
                    expressions.StunOrHurt=PaperComedyArtGenerator.Face(names[i],EFaceExpression.StunOrHurt);expressions.Sleep=PaperComedyArtGenerator.Face(names[i],EFaceExpression.Sleep);
                    AssetDatabase.CreateAsset(expressions,facePath);
                }
                string path=PaperVisualAuthoring.Folder+"/Models/Paper_"+names[i]+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var paper=root.GetComponent<PaperBillboardVisual>();bool first=!paper.UseModularFace;
                    if(!paper.BodyTex)paper.BodyTex=PaperPlaceholderGenerator.Ensure(names[i]+"_Body",1001+i,0,true);
                    if(!paper.FaceExpressions)paper.FaceExpressions=expressions;
                    paper.UseModularFace=true;
                    if(first){paper.FacingDeadZone=.25f;paper.FlipCooldown=.15f;paper.MoveThreshold=.3f;paper.FaceOffset=i==2?new Vector3(.03f,.5f,-.02f):new Vector3(.04f,.72f,-.02f);paper.FaceScale=i==2?new Vector2(.79f,.43f):new Vector2(1.05f,.57f);}
                    paper.ApplyPreview();PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            foreach(string name in new[]{"Panda","Rat"})
            {
                string path=PaperVisualAuthoring.Folder+"/Animals/Animal_"+name+"_Paper.prefab";var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var profile=root.GetComponent<AnimalMovementProfile>();if(!profile){profile=root.AddComponent<AnimalMovementProfile>();profile.ConfigureDefaults(name=="Panda");}
                    root.GetComponent<AnimalModelSwapper>().ApplyModelPreview();PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
            var resources=AssetDatabase.LoadAssetAtPath<PaperComedyResources>("Assets/Resources/PaperComedyResources.asset");
            if(!resources)
            {
                resources=ScriptableObject.CreateInstance<PaperComedyResources>();resources.StarTexture=PaperComedyArtGenerator.Star();
                var catalog=AssetDatabase.LoadAssetAtPath<PaperItemVisualCatalog>("Assets/Resources/PaperItemVisualCatalog.asset");resources.PaperMaterial=catalog.PaperMaterial;resources.QuadMesh=catalog.QuadMesh;
                string materialPath=PaperVisualAuthoring.Folder+"/Materials/FootDust.mat";var dust=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if(!dust){dust=new Material(Shader.Find("ArenaAnimals/PaperDust"));AssetDatabase.CreateAsset(dust,materialPath);}resources.DustMaterial=dust;
                AssetDatabase.CreateAsset(resources,"Assets/Resources/PaperComedyResources.asset");
            }
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
        }
        [MenuItem("ArenaAnimals/Paper/Add Storybook Arena Artwork")]
        public static void UpgradeCurrentScene()
        {
            var root=GameObject.Find("PaperSceneArtwork");if(!root)root=new GameObject("PaperSceneArtwork");
            var style=root.GetComponent<PaperArenaSurfaceStyle>();if(!style)style=root.AddComponent<PaperArenaSurfaceStyle>();
            var ground=GameObject.Find("圆盘_半径14米");if(ground)style.GroundRenderer=ground.GetComponent<Renderer>();
            style.WallRoot=UnityEngine.Object.FindFirstObjectByType<ArenaBoundaryComp>();
            if(!style.GroundTexture)style.GroundTexture=PaperComedyArtGenerator.Surface(false);if(!style.WallTexture)style.WallTexture=PaperComedyArtGenerator.Surface(true);style.ApplyTextures();
            var kinds=new[]{"Lantern","Palm","Books","Fence"};
            for(int i=0;i<8;i++)
            {
                string name="StorybookProp_"+i;var node=root.transform.Find(name);if(node)continue;
                float angle=i*45*Mathf.Deg2Rad;var go=new GameObject(name);go.transform.SetParent(root.transform,false);
                var radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));go.transform.position=radial*16.6f;go.transform.rotation=Quaternion.LookRotation(radial);
                var prop=go.AddComponent<PaperSceneProp>();prop.DecorationTexture=PaperComedyArtGenerator.Prop(kinds[i%4]);prop.Width=i%4==1?3:2.5f;prop.Height=i%4==1?4.2f:2.6f;prop.ApplyPreview();
            }
            EditorSceneManager.MarkSceneDirty(root.scene);AssetDatabase.SaveAssets();
        }
        public static void UpgradeAndBuild()
        {
            UpgradeAssets();EditorSceneManager.OpenScene(Phase1ProjectBuilder.ScenePath);UpgradeCurrentScene();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());Phase1ProjectBuilder.BuildWindows();
        }
    }
}
