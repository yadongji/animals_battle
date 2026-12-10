#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using ArenaAnimals.Core;

namespace ArenaAnimals.Editor
{
    public static class Phase1SceneHierarchyOrganizer
    {
        [MenuItem("ArenaAnimals/Scene/Organize Phase1Greybox Hierarchy")]
        public static void OrganizePhase1Greybox()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Organize the saved scene outside Play mode.");
            EnsureTagsAndLayers();
            var scene=SceneManager.GetSceneByPath(Phase1ProjectBuilder.ScenePath);
            if(!scene.IsValid()||!scene.isLoaded)scene=EditorSceneManager.OpenScene(Phase1ProjectBuilder.ScenePath,OpenSceneMode.Additive);
            OrganizeScene(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
        public static void EnsureTagsAndLayers()
        {
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var tags=settings.FindProperty("tags");
            foreach(string tag in new[]{ArenaSceneLayers.TagArenaWall,ArenaSceneLayers.TagEnvironment,ArenaSceneLayers.TagCharacter,ArenaSceneLayers.TagInteractable})
            {
                bool found=false;for(int i=0;i<tags.arraySize;i++)if(tags.GetArrayElementAtIndex(i).stringValue==tag){found=true;break;}
                if(!found){tags.InsertArrayElementAtIndex(tags.arraySize);tags.GetArrayElementAtIndex(tags.arraySize-1).stringValue=tag;}
            }
            var layers=settings.FindProperty("layers");
            EnsureLayer(layers,0,"Default");EnsureLayer(layers,8,"Character");EnsureLayer(layers,9,"Interactable");EnsureLayer(layers,10,"ArenaWall");EnsureLayer(layers,11,"Environment");
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void EnsureLayer(SerializedProperty layers,int index,string name)
        {
            var slot=layers.GetArrayElementAtIndex(index);
            if(!string.IsNullOrEmpty(slot.stringValue)&&slot.stringValue!=name)throw new InvalidOperationException("Refusing to replace occupied layer "+index+": "+slot.stringValue);
            slot.stringValue=name;
        }
        public static void OrganizeScene(Scene scene)
        {
            EnsureTagsAndLayers();
            var system=ArenaSceneLayers.FindOrCreateSceneContainer(scene,ArenaSceneLayers.SystemContainer);
            var environment=ArenaSceneLayers.FindOrCreateSceneContainer(scene,ArenaSceneLayers.EnvironmentContainer);
            var characters=ArenaSceneLayers.FindOrCreateSceneContainer(scene,ArenaSceneLayers.CharacterContainer);
            var items=ArenaSceneLayers.FindOrCreateSceneContainer(scene,ArenaSceneLayers.InteractableContainer);
            var containers=new[]{system,environment,characters,items};
            for(int i=0;i<containers.Length;i++){Normalize(containers[i]);containers[i].SetSiblingIndex(i);}
            foreach(var go in scene.GetRootGameObjects())
            {
                if(Array.IndexOf(containers,go.transform)>=0||IsTemporaryPreview(go))continue;
                bool isSystem=go.name=="GameEntry"||go.name=="Main Camera"||go.name=="主光源"||go.GetComponent<Camera>()||go.GetComponent<Light>()||go.GetComponent<UnityEngine.EventSystems.EventSystem>();
                Undo.SetTransformParent(go.transform,isSystem?system:environment,"Organize arena hierarchy");
            }
            var ground=environment.Find("圆盘_半径14米");if(ground){ground.gameObject.layer=ArenaSceneLayers.LayerGround;ground.gameObject.tag=ArenaSceneLayers.TagEnvironment;}
            var centre=environment.Find("圆心");if(centre)centre.gameObject.tag=ArenaSceneLayers.TagEnvironment;
            var wall=environment.Find("ArenaWall");if(wall){wall.gameObject.layer=ArenaSceneLayers.LayerArenaWall;wall.gameObject.tag=ArenaSceneLayers.TagArenaWall;}
            var artwork=environment.Find("PaperSceneArtwork");if(artwork)ArenaSceneLayers.StampEnvironmentTree(artwork);
            foreach(var camera in system.GetComponentsInChildren<Camera>(true))camera.cullingMask|=(1<<ArenaSceneLayers.LayerGround)|(1<<ArenaSceneLayers.LayerCharacter)|(1<<ArenaSceneLayers.LayerInteractable)|(1<<ArenaSceneLayers.LayerArenaWall)|(1<<ArenaSceneLayers.LayerEnvironment);
            EditorSceneManager.MarkSceneDirty(scene);
        }
        internal static bool IsTemporaryPreview(GameObject go)=>go.name=="FiveAnimal_EditPreview_VisualOnly"||(go.hideFlags&HideFlags.DontSaveInEditor)!=0;
        private static void Normalize(Transform root)
        {
            if(root.position==Vector3.zero&&root.rotation==Quaternion.identity&&root.localScale==Vector3.one)return;
            var children=new Transform[root.childCount];for(int i=0;i<children.Length;i++)children[i]=root.GetChild(i);
            foreach(var child in children)Undo.SetTransformParent(child,null,"Keep arena world pose");
            Undo.RecordObject(root,"Normalize arena container");root.SetPositionAndRotation(Vector3.zero,Quaternion.identity);root.localScale=Vector3.one;
            foreach(var child in children)Undo.SetTransformParent(child,root,"Restore arena children");
        }
    }
}
#endif
