using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArenaAnimals.Core
{
    /// <summary>Stable physics indices and identity hierarchy groups. Used at creation, never as a frame scan.</summary>
    public static class ArenaSceneLayers
    {
        public const int LayerGround=0,LayerCharacter=8,LayerInteractable=9,LayerArenaWall=10,LayerEnvironment=11;
        public const string TagEnvironment="Environment",TagCharacter="Character",TagInteractable="Interactable",TagArenaWall="ArenaWall";
        public const string SystemContainer="01_System",EnvironmentContainer="02_Environment",CharacterContainer="03_Characters",InteractableContainer="04_Interactables";
        public const string Characters="Characters",Interactables="Interactables";

        public static Transform FindOrCreateContainer(Transform parent,string name)
        {
            if(!parent)return FindOrCreateSceneContainer(SceneManager.GetActiveScene(),name);
            var found=parent.Find(name);if(found)return found;
            var child=new GameObject(name).transform;child.SetParent(parent,false);return child;
        }
        public static Transform FindOrCreateSceneContainer(Scene scene,string name)
        {
            foreach(var root in scene.GetRootGameObjects())if(root.name==name)return root.transform;
            var created=new GameObject(name);SceneManager.MoveGameObjectToScene(created,scene);return created.transform;
        }
        internal static Transform CreateRoundScope(string name)
        {
            var root=new GameObject(name).transform;root.SetParent(FindOrCreateSceneContainer(SceneManager.GetActiveScene(),CharacterContainer),false);
            FindOrCreateContainer(root,Characters);FindOrCreateContainer(root,Interactables);return root;
        }
        internal static void StampCharacter(GameObject root){root.layer=LayerCharacter;root.tag=TagCharacter;}
        internal static void StampInteractable(GameObject root){root.layer=LayerInteractable;root.tag=TagInteractable;}
        public static void StampEnvironmentTree(Transform root)
        {
            root.gameObject.layer=LayerEnvironment;root.gameObject.tag=TagEnvironment;
            for(int i=0;i<root.childCount;i++)StampEnvironmentTree(root.GetChild(i));
        }
    }
}
