#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    [InitializeOnLoad]
    public static class AnimalEditPreviewAuthoring
    {
        private static GameObject _root;
        static AnimalEditPreviewAuthoring()
        {
            // 不再自动在场景中央常驻生成 5 只静态预览模型（避免残留在 Play 模式场地上）；
            // 如需手动微调骨骼，可随时点顶部菜单 ArenaAnimals/Refresh Five Animal Edit Previews。
            EditorApplication.delayCall+=DestroyAllEditPreviews;
            EditorSceneManager.sceneOpened+=OnScene;
            EditorApplication.playModeStateChanged+=OnPlay;
        }
        private static void OnScene(Scene scene,OpenSceneMode mode)=>DestroyAllEditPreviews();
        private static void OnPlay(PlayModeStateChange state)
        {
            if(state==PlayModeStateChange.ExitingEditMode||state==PlayModeStateChange.EnteredPlayMode)
            {
                DestroyAllEditPreviews();
            }
        }
        [MenuItem("ArenaAnimals/Clear Five Animal Edit Previews")]
        public static void DestroyAllEditPreviews()
        {
            if(_root)Object.DestroyImmediate(_root);
            _root=null;
            var victims=new System.Collections.Generic.List<GameObject>();
            foreach(var go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if(!go||EditorUtility.IsPersistent(go))continue;
                if(go.name=="FiveAnimal_EditPreview_VisualOnly"||go.name.StartsWith("EditPreview_",System.StringComparison.Ordinal))
                    victims.Add(go);
            }
            for(int i=0;i<victims.Count;i++)
            {
                var go=victims[i];
                if(!go)continue;
                if(go.transform.parent&&go.transform.root&&go.transform.root.name=="FiveAnimal_EditPreview_VisualOnly")continue;
                go.hideFlags=HideFlags.None;
                Object.DestroyImmediate(go);
            }
            for(int i=0;i<victims.Count;i++)
            {
                var go=victims[i];
                if(!go)continue;
                go.hideFlags=HideFlags.None;
                Object.DestroyImmediate(go);
            }
            SceneView.RepaintAll();
        }
        private static void EnsurePreviewsIfMissing()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!="Assets/Scenes/Phase1Greybox.unity"||_root)return;
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
                if(root.name=="FiveAnimal_EditPreview_VisualOnly"){_root=root;return;}
            EnsurePreviews();
        }
        [MenuItem("ArenaAnimals/Refresh Five Animal Edit Previews")]
        public static void EnsurePreviews()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!="Assets/Scenes/Phase1Greybox.unity"||_root)return;
            var catalog=Resources.Load<AnimalVisualCatalog>("AnimalVisualCatalog");if(!catalog)return;
            foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())if(root.name=="FiveAnimal_EditPreview_VisualOnly")Object.DestroyImmediate(root);
            _root=new GameObject("FiveAnimal_EditPreview_VisualOnly");_root.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
            for(int id=1001;id<=1005;id++)
            {
                var prefab=catalog.FindPrefab(id);var source=prefab?prefab.GetComponentInChildren<PaperBillboardVisual>(true):null;if(!source)continue;
                var node=new GameObject("EditPreview_"+id);node.SetActive(false);node.transform.SetParent(_root.transform,false);node.transform.localPosition=new Vector3((id-1003)*2.3f,0,0);
                var paper=node.AddComponent<PaperBillboardVisual>();paper.PaperMaterial=source.PaperMaterial;paper.QuadMesh=source.QuadMesh;paper.Width=source.Width;paper.Height=source.Height;
                paper.UseModularFace=source.UseModularFace;paper.BodyTex=source.BodyTex;paper.IdleTex=source.IdleTex;paper.FaceExpressions=source.FaceExpressions;paper.FaceOffset=source.FaceOffset;paper.FaceScale=source.FaceScale;
                var props=node.AddComponent<AnimalComedyPropAttachComp>();props.PreviewAnimalId=id;node.SetActive(true);paper.ApplyPreview();props.InitializePreview(paper,id);
            }
            foreach(var t in _root.GetComponentsInChildren<Transform>(true))t.gameObject.hideFlags=HideFlags.DontSaveInEditor|HideFlags.DontSaveInBuild;
            SceneView.RepaintAll();
        }
        public static void VerifyAndBuild()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Phase1Greybox.unity");EnsurePreviews();
            if(!_root||_root.GetComponentsInChildren<PaperBillboardVisual>().Length!=5)throw new System.Exception("Five edit previews missing");
            foreach(var props in _root.GetComponentsInChildren<AnimalComedyPropAttachComp>())
                if(!props.CarryHoldPaws||!props.CarryHoldPaws.gameObject.activeSelf||props.CarryHoldPaws.childCount!=2)throw new System.Exception("Edit-mode pair of paws missing");
            if(_root.GetComponentsInChildren<Collider>(true).Length!=0||_root.GetComponentsInChildren<Rigidbody>(true).Length!=0)throw new System.Exception("Edit preview contains physics");
            Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/rainbow-edit-preview.txt","PASS: five animal edit previews have two visible paws each; no Collider/Rigidbody; DontSaveInEditor and DontSaveInBuild");
            Object.DestroyImmediate(_root);_root=null;ComedyLabAuthoring.PrepareAndBuild();
        }
    }
}
#endif
