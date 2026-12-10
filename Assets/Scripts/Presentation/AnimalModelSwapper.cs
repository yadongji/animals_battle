using UnityEngine;
using ArenaAnimals.Combat;

namespace ArenaAnimals.Presentation
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(AnimalVisualRig), typeof(AnimalVisualController))]
    public sealed class AnimalModelSwapper : MonoBehaviour
    {
        public GameObject ModelPrefab;
        public Vector3 PositionOffset;
        public Vector3 RotationOffset;
        [Min(.0001f)] public float UniformScale = 1f;
        public bool AutoFitHeight = true;
        [Min(.01f)] public float TargetHeight = 1.6f;
        [Min(0)] public float HeadPadding = .25f;
        [Tooltip("使用模型自身 Animator Controller；根运动始终关闭。")]
        public bool DriveAnimator = true;
        [HideInInspector] public GameObject FallbackModelPrefab;
        [HideInInspector] public int FallbackAnimalConfigId = 1001;
        [SerializeField, HideInInspector] private GameObject modelInstance;
        [SerializeField, HideInInspector] private Bounds fittedBounds;
        [SerializeField, HideInInspector] private string fitStatus;
        private bool _applyPending;
        public GameObject ModelInstance => modelInstance;
        public Bounds FittedBounds => fittedBounds;
        public string FitStatus => fitStatus;
        public Animator CachedAnimator { get; private set; }

        private void OnValidate() { if (Application.isPlaying) _applyPending = true; }
        private void Update()
        {
            if (!_applyPending) return;
            var owner = GetComponent<AnimalEntity>();
            if (owner && owner.EntityId == 0) return;
            _applyPending = false; ApplyModel();
        }
        [ContextMenu("Apply Model Preview")]
        public void ApplyModelPreview()
        {
#if UNITY_EDITOR
            if (!Application.isPlaying && UnityEditor.EditorUtility.IsPersistent(gameObject)) return; // Open the character prefab before editing its hierarchy.
            int undo = UnityEditor.Undo.GetCurrentGroup();
            UnityEditor.Undo.SetCurrentGroupName("Apply Animal Model Preview");
            UnityEditor.Undo.RegisterFullObjectHierarchyUndo(gameObject, "Apply Animal Model Preview");
#endif
            ApplyModel();
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                UnityEditor.EditorUtility.SetDirty(this);
                UnityEditor.EditorUtility.SetDirty(GetComponent<AnimalVisualRig>());
                UnityEditor.PrefabUtility.RecordPrefabInstancePropertyModifications(this);
                if (gameObject.scene.IsValid()) UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
                UnityEditor.Undo.CollapseUndoOperations(undo);
            }
#endif
        }
        public void ApplyModel()
        {
            _applyPending = false;
            var rig = GetComponent<AnimalVisualRig>(); rig.ConfigureSpecies(FallbackAnimalConfigId);rig.EnsureHierarchy(); rig.ResetVisualPose();
            rig.DetachHeadAttachments();
            var legacy = transform.Find("白模表现");
            if (legacy && legacy != rig.VisualRoot) Remove(legacy.gameObject);
            for (int i = rig.VisualRoot.childCount - 1; i >= 0; i--) Remove(rig.VisualRoot.GetChild(i).gameObject);
            var pivot = new GameObject("ModelPivot"); pivot.transform.SetParent(rig.VisualRoot, false);
#if UNITY_EDITOR
            if (!Application.isPlaying) UnityEditor.Undo.RegisterCreatedObjectUndo(pivot, "Create Animal Model Preview");
#endif
            pivot.SetActive(false); // Imported scripts/physics do not get an active frame before sanitizing.
            var source = IsSafeModelSource(ModelPrefab) ? ModelPrefab : FallbackModelPrefab;
            if (source)
            {
                modelInstance = Instantiate(source, pivot.transform, false); modelInstance.name = source.name;
            }
            else
            {
                modelInstance = new GameObject("GreyboxFallback"); modelInstance.transform.SetParent(pivot.transform, false);
                AnimalGreyboxVisuals.Create(modelInstance.transform, FallbackAnimalConfigId);
            }
            SanitizeModel(modelInstance);
            pivot.transform.localRotation = Quaternion.Euler(RotationOffset);
            pivot.transform.localScale = Vector3.one;
            pivot.SetActive(true);
            CachedAnimator = modelInstance.GetComponentInChildren<Animator>(true);
            if (CachedAnimator) { CachedAnimator.applyRootMotion = false; CachedAnimator.logWarnings = false; }
            if (TryGetRendererBounds(modelInstance, rig.VisualRoot, out var initial))
            {
                float scale = Mathf.Max(.0001f, UniformScale);
                if (AutoFitHeight && initial.size.y > .00001f) scale *= Mathf.Max(.01f, TargetHeight) / initial.size.y;
                pivot.transform.localScale = Vector3.one * scale;
                if (TryGetRendererBounds(modelInstance, rig.VisualRoot, out var scaled))
                    pivot.transform.localPosition = PositionOffset + (AutoFitHeight ? Vector3.up * -scaled.min.y : Vector3.zero);
                TryGetRendererBounds(modelInstance, rig.VisualRoot, out fittedBounds);
                fitStatus = $"高度 {fittedBounds.size.y:F3} m；脚底 VisualRoot.Y {fittedBounds.min.y:F3} m";
            }
            else
            {
                pivot.transform.localScale = Vector3.one * Mathf.Max(.0001f, UniformScale);
                pivot.transform.localPosition = PositionOffset;
                fittedBounds = new Bounds(PositionOffset + Vector3.up * TargetHeight * .5f, new Vector3(.6f, TargetHeight, .6f));
                fitStatus = "未找到可用 Renderer，已应用手动偏移和缩放。";
            }
            Transform headParent=modelInstance.transform;
            if(CachedAnimator&&CachedAnimator.isHuman&&CachedAnimator.avatar&&CachedAnimator.avatar.isValid){var headBone=CachedAnimator.GetBoneTransform(HumanBodyBones.Head);if(headBone)headParent=headBone;}
            rig.BindModelHeadParent(headParent);
            rig.UpdateHeadAnchor(fittedBounds, HeadPadding);
            GetComponent<AnimalVisualController>().BindModel(CachedAnimator, fittedBounds, DriveAnimator);
        }
        private bool IsSafeModelSource(GameObject source)
        {
            if (!source) return false;
            // A gameplay character prefab is not a model: instantiating it here would recursively create more swappers.
            if (source == gameObject || source.transform.IsChildOf(transform) || transform.IsChildOf(source.transform) ||
                source.GetComponentInChildren<AnimalModelSwapper>(true) || source.GetComponentInChildren<AnimalEntity>(true))
            { fitStatus = "请使用纯模型 FBX / Prefab，不要把整个战斗角色拖入 ModelPrefab。"; return false; }
            return true;
        }
        private static void SanitizeModel(GameObject model)
        {
            foreach (var collider in model.GetComponentsInChildren<Collider>(true)) { collider.enabled = false; Remove(collider); }
            foreach (var joint in model.GetComponentsInChildren<Joint>(true)) { joint.connectedBody = null; joint.enableCollision = false; Remove(joint); }
            foreach (var body in model.GetComponentsInChildren<Rigidbody>(true))
            {
                if (!body.isKinematic) { body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
                body.detectCollisions = false; body.useGravity = false; body.isKinematic = true; body.constraints = RigidbodyConstraints.FreezeAll;
                Remove(body);
            }
            foreach (var animator in model.GetComponentsInChildren<Animator>(true)) { animator.applyRootMotion = false; animator.logWarnings = false; }
        }
        private static void Remove(Object instance)
        {
            if (instance is GameObject go) go.SetActive(false);
            if (Application.isPlaying) Destroy(instance);
#if UNITY_EDITOR
            else UnityEditor.Undo.DestroyObjectImmediate(instance);
#else
            else DestroyImmediate(instance);
#endif
        }
        public static bool TryGetRendererBounds(GameObject model, Transform relativeTo, out Bounds bounds)
        {
            bounds = default; bool found = false;
            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || renderer is LineRenderer || renderer is TrailRenderer || renderer.GetType().Name == "ParticleSystemRenderer") continue;
                var world = renderer.bounds;
                if (world.size.sqrMagnitude < .0000001f || !float.IsFinite(world.size.y)) continue;
                for (int corner = 0; corner < 8; corner++)
                {
                    var point = relativeTo.InverseTransformPoint(world.center + Vector3.Scale(world.extents,
                        new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1)));
                    if (!found) { bounds = new Bounds(point, Vector3.zero); found = true; } else bounds.Encapsulate(point);
                }
            }
            return found;
        }
    }
}
