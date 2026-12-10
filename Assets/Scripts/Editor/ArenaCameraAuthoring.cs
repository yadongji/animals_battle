using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    public static class ArenaCameraAuthoring
    {
        [MenuItem("ArenaAnimals/Upgrade Main Camera To Third Person")]
        public static void UpgradeCurrentScene()
        {
            var camera = Camera.main;
            if (!camera) { Debug.LogError("No tagged MainCamera in the current scene."); return; }
            Undo.RecordObject(camera, "Arena third person camera");
            var controller = camera.GetComponent<ArenaThirdPersonCamera>();
            if (!controller) controller = Undo.AddComponent<ArenaThirdPersonCamera>(camera.gameObject);
            Undo.RecordObject(controller, "Enable arena camera"); controller.enabled = true;
            camera.orthographic = false; camera.fieldOfView = controller.ActiveProfile.FOV;
            camera.nearClipPlane = .1f;
            camera.transform.SetPositionAndRotation(new Vector3(0, 7.2f, -9.3f), Quaternion.Euler(32, 0, 0));
            EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
            Selection.activeGameObject = camera.gameObject;
        }
        public static void UpgradeSceneAndBuild()
        {
            EditorSceneManager.OpenScene(Phase1ProjectBuilder.ScenePath);
            UpgradeCurrentScene();
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Phase1ProjectBuilder.BuildWindows();
        }
    }
}
