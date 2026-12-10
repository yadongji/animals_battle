using UnityEditor;
using UnityEngine;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    [CustomEditor(typeof(AnimalModelSwapper))]
    public sealed class AnimalModelSwapperEditor : UnityEditor.Editor
    {
        public override void OnInspectorGUI()
        {
            serializedObject.Update(); DrawDefaultInspector(); serializedObject.ApplyModifiedProperties();
            var swapper = (AnimalModelSwapper)target;
            if (EditorUtility.IsPersistent(swapper.gameObject))
                EditorGUILayout.HelpBox("双击打开角色 Prefab 后即可预览；请把纯模型 FBX/Prefab 拖入 ModelPrefab。", MessageType.Info);
            using (new EditorGUI.DisabledScope(EditorUtility.IsPersistent(swapper.gameObject)))
                if (GUILayout.Button("Apply Model Preview", GUILayout.Height(32))) swapper.ApplyModelPreview();
            if (!string.IsNullOrEmpty(swapper.FitStatus)) EditorGUILayout.HelpBox(swapper.FitStatus, MessageType.Info);
            EditorGUILayout.HelpBox("只调整本组件的 UniformScale / Offset。VisualRoot 的 Y=0 为脚底基准；物理根节点与主碰撞体不参与模型适配。动画参数和喜剧动作在同根节点 AnimalVisualController 中设置。", MessageType.None);
        }
        private void OnSceneGUI()
        {
            var rig = ((AnimalModelSwapper)target).GetComponent<AnimalVisualRig>();
            if (!rig) return;
            DrawAnchor(rig.HeadAnchor, Color.yellow, "HeadAnchor");
            DrawAnchor(rig.HandAnchor, Color.cyan, "HandAnchor");
            DrawAnchor(rig.CarryAnchor, new Color(1f, .4f, .5f), "CarryAnchor");
        }
        private static void DrawAnchor(Transform anchor, Color color, string label)
        {
            if (!anchor) return;
            Handles.color = color; Handles.DrawWireDisc(anchor.position, Vector3.up, .12f); Handles.Label(anchor.position + Vector3.up * .12f, label);
        }
    }
}
