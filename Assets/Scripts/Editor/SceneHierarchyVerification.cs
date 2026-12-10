#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;

namespace ArenaAnimals.Editor
{
    public static class SceneHierarchyVerification
    {
        [Serializable]private sealed class Report{public bool passed;public string[] roots,checks;public int wallColliders,decorationRenderers;}
        private sealed class PhysicalState
        {
            internal Collider Collider;internal Matrix4x4 Matrix;internal PhysicsMaterial Material;
            internal Vector3 Size,Center;internal float Bounce;internal int Layer;internal string Tag;
        }
        private static void Check(bool ok,string message,List<string> checks){if(!ok)throw new Exception(message);checks.Add(message);}
        public static void OrganizeVerifyAndBuild()
        {
            var checks=new List<string>();var scene=EditorSceneManager.OpenScene(Phase1ProjectBuilder.ScenePath,OpenSceneMode.Single);AnimalEditPreviewAuthoring.EnsurePreviews();
            var names=new[]{"GameEntry","Main Camera","主光源","圆盘_半径14米","圆心","ArenaWall","PaperSceneArtwork"};var objects=new GameObject[names.Length];
            for(int i=0;i<names.Length;i++)objects[i]=GameObject.Find(names[i]);
            var physical=new List<PhysicalState>();
            foreach(var root in scene.GetRootGameObjects())foreach(var c in root.GetComponentsInChildren<Collider>(true))
                physical.Add(new PhysicalState{Collider=c,Matrix=c.transform.localToWorldMatrix,Material=c.sharedMaterial,Size=c is BoxCollider b?b.size:c.bounds.size,Center=c is BoxCollider box?box.center:c.bounds.center,Bounce=c.sharedMaterial?c.sharedMaterial.bounciness:0,Layer=c.gameObject.layer,Tag=c.tag});
            var preview=GameObject.Find("FiveAnimal_EditPreview_VisualOnly");var previewFlags=preview?preview.hideFlags:HideFlags.None;
            Phase1SceneHierarchyOrganizer.OrganizeScene(scene);Phase1SceneHierarchyOrganizer.OrganizeScene(scene);
            var roots=new List<string>();foreach(var root in scene.GetRootGameObjects())if(!Phase1SceneHierarchyOrganizer.IsTemporaryPreview(root))roots.Add(root.name);
            Check(roots.Count==4&&roots[0]==ArenaSceneLayers.SystemContainer&&roots[1]==ArenaSceneLayers.EnvironmentContainer&&roots[2]==ArenaSceneLayers.CharacterContainer&&roots[3]==ArenaSceneLayers.InteractableContainer,"Saved roots are exactly the four ordered containers; organizing twice is idempotent",checks);
            foreach(string root in roots){var t=GameObject.Find(root).transform;Check(t.position==Vector3.zero&&t.rotation==Quaternion.identity&&t.localScale==Vector3.one,"Identity static container: "+root,checks);}
            for(int i=0;i<names.Length;i++)Check(objects[i]&&GameObject.Find(names[i])==objects[i],"GameObject.Find retains the original object/name: "+names[i],checks);
            var ground=GameObject.Find("圆盘_半径14米");Check(ground.layer==0&&ground.CompareTag(ArenaSceneLayers.TagEnvironment),"Ground collider stays on Default layer 0 with Environment tag",checks);
            int walls=0;foreach(var state in physical)
            {
                var c=state.Collider;bool equal=c&&c.transform.localToWorldMatrix==state.Matrix&&c.sharedMaterial==state.Material&&c.gameObject.layer==state.Layer;
                if(c is BoxCollider box)equal&=box.size==state.Size&&box.center==state.Center;
                if(c&&c.sharedMaterial)equal&=c.sharedMaterial.bounciness==state.Bounce;
                Check(equal,"Physical collider pose, size, layer and shared elasticity preserved: "+c.name,checks);if(c.gameObject.layer==10){walls++;Check(c.CompareTag(ArenaSceneLayers.TagArenaWall),"ArenaWall collision tag retained",checks);}
            }
            int rendered=0;foreach(var r in GameObject.Find("PaperSceneArtwork").GetComponentsInChildren<Renderer>(true)){rendered++;Check(r.gameObject.layer==11&&r.CompareTag(ArenaSceneLayers.TagEnvironment),"Decorative renderer uses Environment 11: "+r.name,checks);}
            Check(rendered>0&&(Camera.main.cullingMask&(1<<11))!=0,"The main camera renders the complete decoration layer",checks);
            Check(preview&&preview.hideFlags==previewFlags&&preview.transform.parent==null&&preview.GetComponentsInChildren<ArenaAnimals.Presentation.PaperBillboardVisual>(true).Length==5,"All five transient edit previews remain untouched outside the saved four roots",checks);
            EditorSceneManager.SaveScene(scene);Directory.CreateDirectory("Artifacts/scene-hierarchy-20261209");File.WriteAllText("Artifacts/scene-hierarchy-20261209/editor-result.json",JsonUtility.ToJson(new Report{passed=true,roots=roots.ToArray(),checks=checks.ToArray(),wallColliders=walls,decorationRenderers=rendered},true));
            Phase1ProjectBuilder.BuildWindows();
        }
    }
}
#endif
