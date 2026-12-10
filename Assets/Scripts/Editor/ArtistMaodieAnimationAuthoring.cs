#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    /// <summary>
    /// 1004 画师版耄耋 · Unity 原生可编辑动画工作台生成器：
    /// 自动用官方 API 生成 4 套 Q 弹关键帧 .anim 动画（Idle / Run / Attack / Hit）、AnimatorController 以及可直接在 Ctrl+6 Animation 窗口拖帧编辑的 Prefab。
    /// </summary>
    [InitializeOnLoad]
    public static class ArtistMaodieAnimationAuthoring
    {
        private const string AnimDir = "Assets/GameAssets/Animations/ArtistMaodie_V2";
        private const string PrefabDir = "Assets/GameAssets/Prefabs";
        private const string ControllerPath = AnimDir + "/MaodieArtist.controller";
        private const string WorkbenchPrefabPath = PrefabDir + "/ArtistMaodie_AnimWorkbench.prefab";
        private const string PartsAssetPath = "Assets/Resources/CommercialCatParts.asset";

        static ArtistMaodieAnimationAuthoring()
        {
            EditorApplication.delayCall += EnsureGeneratedOnce;
        }

        private static void EnsureGeneratedOnce()
        {
            if (Application.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            var parts = AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(PartsAssetPath);
            if (!parts || parts.ArtId != "artist_maodie_1004_v2") return;
            bool needBuild = !File.Exists(ControllerPath) || !File.Exists(WorkbenchPrefabPath) || !parts.CustomAnimatorController;
            if (needBuild) GenerateAllAssets(silent: true);
        }

        [MenuItem("圆盘大乱斗/动画工作台/1. 生成或重置耄耋 4 套可编辑动画 (.anim + Controller)", priority = 10)]
        public static void MenuGenerateAll() => GenerateAllAssets(silent: false);

        [MenuItem("圆盘大乱斗/动画工作台/2. 打开耄耋 Animation 调帧窗口 (Ctrl+6)", priority = 11)]
        public static void OpenAnimationWorkbench()
        {
            if (!File.Exists(ControllerPath) || !File.Exists(WorkbenchPrefabPath))
                GenerateAllAssets(silent: true);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(WorkbenchPrefabPath);
            if (!prefab)
            {
                Debug.LogWarning("[ArtistMaodieAnim] 未找到工作台 Prefab，请先执行「1. 生成或重置耄耋 4 套可编辑动画」。");
                return;
            }
            AssetDatabase.OpenAsset(prefab);
            EditorApplication.delayCall += () =>
            {
                var stage = PrefabStageUtility.GetCurrentPrefabStage();
                if (stage != null && stage.prefabContentsRoot)
                    Selection.activeGameObject = stage.prefabContentsRoot;
                EditorApplication.ExecuteMenuItem("Window/Animation/Animation");
            };
        }

        public static void GenerateAllAssets(bool silent)
        {
            var parts = AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(PartsAssetPath);
            if (!parts)
            {
                if (!silent) Debug.LogError("[ArtistMaodieAnim] 找不到 " + PartsAssetPath);
                return;
            }

            Directory.CreateDirectory(AnimDir);
            Directory.CreateDirectory(PrefabDir);

            // Compute exact rest transforms matching LayeredPaperRig.Configure
            var headPos = parts.Head.Position;
            var bellyPos = parts.Belly.Position;
            var armLPos = parts.ArmL.Position;
            var armRPos = parts.ArmR.Position;
            var legLPos = parts.LegL.Position;
            var legRPos = parts.LegR.Position;
            var tailPos = parts.Tail.Position;

            // 1. Build 4 editable Q-bouncy Cult-of-the-Lamb style AnimationClips
            var idleClip = CreateOrReplaceClip(AnimDir + "/Maodie_Idle.anim", loop: true);
            BuildIdleClip(idleClip, headPos, bellyPos, armLPos, armRPos, legLPos, legRPos, tailPos);

            var runClip = CreateOrReplaceClip(AnimDir + "/Maodie_Run.anim", loop: true);
            BuildRunClip(runClip, headPos, bellyPos, armLPos, armRPos, legLPos, legRPos, tailPos);

            var attackClip = CreateOrReplaceClip(AnimDir + "/Maodie_Attack.anim", loop: false);
            BuildAttackClip(attackClip, headPos, bellyPos, armLPos, armRPos, legLPos, legRPos, tailPos);

            var hitClip = CreateOrReplaceClip(AnimDir + "/Maodie_Hit.anim", loop: false);
            BuildHitClip(hitClip, headPos, bellyPos, armLPos, armRPos, legLPos, legRPos, tailPos);

            // 2. Build AnimatorController with Idle / Run / Attack / Hit state machine
            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            var controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            controller.AddParameter("Hit", AnimatorControllerParameterType.Trigger);

            var sm = controller.layers[0].stateMachine;
            var sIdle = sm.AddState("Idle", new Vector3(240, 40, 0)); sIdle.motion = idleClip;
            var sRun = sm.AddState("Run", new Vector3(520, 40, 0)); sRun.motion = runClip;
            var sAttack = sm.AddState("Attack", new Vector3(380, 170, 0)); sAttack.motion = attackClip;
            var sHit = sm.AddState("Hit", new Vector3(380, -90, 0)); sHit.motion = hitClip;
            sm.defaultState = sIdle;

            // Idle <-> Run
            var tIdleToRun = sIdle.AddTransition(sRun);
            tIdleToRun.hasExitTime = false; tIdleToRun.duration = 0.08f;
            tIdleToRun.AddCondition(AnimatorConditionMode.Greater, 0.12f, "Speed");

            var tRunToIdle = sRun.AddTransition(sIdle);
            tRunToIdle.hasExitTime = false; tRunToIdle.duration = 0.10f;
            tRunToIdle.AddCondition(AnimatorConditionMode.Less, 0.10f, "Speed");

            // Any -> Attack -> Idle
            var tAnyAttack = sm.AddAnyStateTransition(sAttack);
            tAnyAttack.hasExitTime = false; tAnyAttack.duration = 0.03f; tAnyAttack.canTransitionToSelf = true;
            tAnyAttack.AddCondition(AnimatorConditionMode.If, 0f, "Attack");
            var tAttackExit = sAttack.AddTransition(sIdle);
            tAttackExit.hasExitTime = true; tAttackExit.exitTime = 0.96f; tAttackExit.duration = 0.06f;

            // Any -> Hit -> Idle
            var tAnyHit = sm.AddAnyStateTransition(sHit);
            tAnyHit.hasExitTime = false; tAnyHit.duration = 0.02f; tAnyHit.canTransitionToSelf = true;
            tAnyHit.AddCondition(AnimatorConditionMode.If, 0f, "Hit");
            var tHitExit = sHit.AddTransition(sIdle);
            tHitExit.hasExitTime = true; tHitExit.exitTime = 0.94f; tHitExit.duration = 0.06f;

            EditorUtility.SetDirty(controller);

            // 3. Bind controller to CommercialCatParts.asset
            parts.CustomAnimatorController = controller;
            EditorUtility.SetDirty(parts);

            // 4. Build editable Workbench Prefab matching exact LayeredPaperRig bone hierarchy
            BuildWorkbenchPrefab(parts, controller);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (!silent)
                Debug.Log("[ArtistMaodieAnim] 已生成 4 套可编辑动画 (.anim)、MaodieArtist.controller 与调帧工作台 Prefab！点菜单「2. 打开耄耋 Animation 调帧窗口」即可直接拖拽关键帧。");
        }

        private static AnimationClip CreateOrReplaceClip(string path, bool loop)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip)
            {
                clip = new AnimationClip { frameRate = 60f };
                AssetDatabase.CreateAsset(clip, path);
            }
            else
            {
                clip.ClearCurves();
                clip.frameRate = 60f;
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return clip;
        }

        private static void SetPos(AnimationClip clip, string path, float[] t, Vector3[] v)
        {
            var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cz = new AnimationCurve();
            for (int i = 0; i < t.Length; i++) { cx.AddKey(t[i], v[i].x); cy.AddKey(t[i], v[i].y); cz.AddKey(t[i], v[i].z); }
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.x", cx);
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.y", cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalPosition.z", cz);
        }

        private static void SetRotZ(AnimationClip clip, string path, float[] t, float[] z)
        {
            var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cz = new AnimationCurve();
            for (int i = 0; i < t.Length; i++) { cx.AddKey(t[i], 0f); cy.AddKey(t[i], 0f); cz.AddKey(t[i], z[i]); }
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.x", cx);
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.y", cy);
            clip.SetCurve(path, typeof(Transform), "localEulerAnglesRaw.z", cz);
        }

        private static void SetScale(AnimationClip clip, string path, float[] t, Vector3[] s)
        {
            var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cz = new AnimationCurve();
            for (int i = 0; i < t.Length; i++) { cx.AddKey(t[i], s[i].x); cy.AddKey(t[i], s[i].y); cz.AddKey(t[i], s[i].z); }
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.x", cx);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.y", cy);
            clip.SetCurve(path, typeof(Transform), "m_LocalScale.z", cz);
        }

        private static void BuildIdleClip(AnimationClip clip, Vector3 head, Vector3 belly, Vector3 armL, Vector3 armR, Vector3 legL, Vector3 legR, Vector3 tail)
        {
            float[] t = { 0f, 0.30f, 0.60f, 0.90f, 1.20f };
            SetPos(clip, "Belly", t, new[] { belly, belly + Vector3.up * 0.014f, belly, belly - Vector3.up * 0.010f, belly });
            SetScale(clip, "Belly", t, new[] { Vector3.one, new Vector3(0.97f, 1.035f, 1f), Vector3.one, new Vector3(1.035f, 0.965f, 1f), Vector3.one });
            SetPos(clip, "Head", t, new[] { head, head + Vector3.up * 0.022f, head + Vector3.up * 0.005f, head - Vector3.up * 0.014f, head });
            SetRotZ(clip, "Head", t, new[] { 0f, 2.8f, 0f, -2.5f, 0f });
            SetScale(clip, "Head", t, new[] { Vector3.one, new Vector3(0.99f, 1.015f, 1f), Vector3.one, new Vector3(1.015f, 0.985f, 1f), Vector3.one });
            SetPos(clip, "ArmL", t, new[] { armL, armL + Vector3.up * 0.014f, armL, armL - Vector3.up * 0.010f, armL });
            SetRotZ(clip, "ArmL", t, new[] { -4f, -9f, -4f, 1f, -4f });
            SetPos(clip, "ArmR", t, new[] { armR, armR + Vector3.up * 0.014f, armR, armR - Vector3.up * 0.010f, armR });
            SetRotZ(clip, "ArmR", t, new[] { 4f, 9f, 4f, -1f, 4f });
            SetPos(clip, "LegL", t, new[] { legL, legL, legL, legL, legL });
            SetRotZ(clip, "LegL", t, new[] { 0f, 0f, 0f, 0f, 0f });
            SetPos(clip, "LegR", t, new[] { legR, legR, legR, legR, legR });
            SetRotZ(clip, "LegR", t, new[] { 0f, 0f, 0f, 0f, 0f });
            SetPos(clip, "Tail", t, new[] { tail, tail + Vector3.up * 0.01f, tail, tail - Vector3.up * 0.008f, tail });
            SetRotZ(clip, "Tail", t, new[] { 0f, 11f, 0f, -9f, 0f });
            EditorUtility.SetDirty(clip);
        }

        private static void BuildRunClip(AnimationClip clip, Vector3 head, Vector3 belly, Vector3 armL, Vector3 armR, Vector3 legL, Vector3 legR, Vector3 tail)
        {
            // Bouncy Cult-of-the-Lamb 2-step hop-run cycle (0.44s)
            float[] t = { 0f, 0.11f, 0.22f, 0.33f, 0.44f };
            SetPos(clip, "Belly", t, new[] { belly - Vector3.up * 0.02f, belly + Vector3.up * 0.095f, belly - Vector3.up * 0.02f, belly + Vector3.up * 0.095f, belly - Vector3.up * 0.02f });
            SetRotZ(clip, "Belly", t, new[] { 5f, -3f, -5f, 3f, 5f });
            SetScale(clip, "Belly", t, new[] { new Vector3(1.08f, 0.91f, 1f), new Vector3(0.93f, 1.09f, 1f), new Vector3(1.08f, 0.91f, 1f), new Vector3(0.93f, 1.09f, 1f), new Vector3(1.08f, 0.91f, 1f) });
            SetPos(clip, "Head", t, new[] { head - Vector3.up * 0.03f, head + Vector3.up * 0.11f, head - Vector3.up * 0.03f, head + Vector3.up * 0.11f, head - Vector3.up * 0.03f });
            SetRotZ(clip, "Head", t, new[] { -6f, 5f, 6f, -5f, -6f });
            SetScale(clip, "Head", t, new[] { new Vector3(1.04f, 0.96f, 1f), new Vector3(0.97f, 1.04f, 1f), new Vector3(1.04f, 0.96f, 1f), new Vector3(0.97f, 1.04f, 1f), new Vector3(1.04f, 0.96f, 1f) });
            SetPos(clip, "ArmL", t, new[] { armL + new Vector3(-0.02f, 0.02f, 0), armL + new Vector3(0.03f, 0.10f, 0), armL + new Vector3(0.02f, 0.01f, 0), armL + new Vector3(-0.03f, 0.09f, 0), armL + new Vector3(-0.02f, 0.02f, 0) });
            SetRotZ(clip, "ArmL", t, new[] { -26f, 18f, 22f, -18f, -26f });
            SetPos(clip, "ArmR", t, new[] { armR + new Vector3(0.02f, 0.01f, 0), armR + new Vector3(-0.03f, 0.09f, 0), armR + new Vector3(-0.02f, 0.02f, 0), armR + new Vector3(0.03f, 0.10f, 0), armR + new Vector3(0.02f, 0.01f, 0) });
            SetRotZ(clip, "ArmR", t, new[] { 22f, -18f, -26f, 18f, 22f });
            SetPos(clip, "LegL", t, new[] { legL, legL + Vector3.up * 0.085f, legL, legL + Vector3.up * 0.015f, legL });
            SetRotZ(clip, "LegL", t, new[] { -18f, 28f, 16f, -20f, -18f });
            SetPos(clip, "LegR", t, new[] { legR, legR + Vector3.up * 0.015f, legR, legR + Vector3.up * 0.085f, legR });
            SetRotZ(clip, "LegR", t, new[] { 16f, -20f, -18f, 28f, 16f });
            SetPos(clip, "Tail", t, new[] { tail, tail + Vector3.up * 0.08f, tail, tail + Vector3.up * 0.08f, tail });
            SetRotZ(clip, "Tail", t, new[] { -16f, 22f, -12f, 20f, -16f });
            EditorUtility.SetDirty(clip);
        }

        private static void BuildAttackClip(AnimationClip clip, Vector3 head, Vector3 belly, Vector3 armL, Vector3 armR, Vector3 legL, Vector3 legR, Vector3 tail)
        {
            // Snappy 3-beat vicious cat slap: Anticipation (0.06s) -> Explosive Whip-Slap (0.13s) -> Elastic Recovery (0.30s)
            float[] t = { 0f, 0.06f, 0.12f, 0.19f, 0.30f };
            SetPos(clip, "Belly", t, new[] { belly, belly + new Vector3(-0.06f, -0.05f, 0), belly + new Vector3(0.11f, 0.05f, 0), belly + new Vector3(0.04f, -0.02f, 0), belly });
            SetRotZ(clip, "Belly", t, new[] { 0f, 14f, -16f, -6f, 0f });
            SetScale(clip, "Belly", t, new[] { Vector3.one, new Vector3(1.13f, 0.86f, 1f), new Vector3(0.90f, 1.12f, 1f), new Vector3(1.04f, 0.96f, 1f), Vector3.one });
            SetPos(clip, "Head", t, new[] { head, head + new Vector3(-0.08f, -0.07f, 0), head + new Vector3(0.14f, 0.04f, 0), head + new Vector3(0.05f, -0.02f, 0), head });
            SetRotZ(clip, "Head", t, new[] { 0f, 15f, -14f, -4f, 0f });
            SetScale(clip, "Head", t, new[] { Vector3.one, new Vector3(1.06f, 0.94f, 1f), new Vector3(1.08f, 0.95f, 1f), Vector3.one, Vector3.one });
            SetPos(clip, "ArmL", t, new[] { armL, armL + new Vector3(-0.08f, 0.02f, 0), armL + new Vector3(-0.06f, 0.08f, 0), armL, armL });
            SetRotZ(clip, "ArmL", t, new[] { 0f, -32f, -48f, -18f, 0f });
            // Right paw swings high back then whips forward massively!
            SetPos(clip, "ArmR", t, new[] { armR, armR + new Vector3(-0.05f, 0.14f, 0), armR + new Vector3(0.24f, 0.06f, 0), armR + new Vector3(0.10f, -0.04f, 0), armR });
            SetRotZ(clip, "ArmR", t, new[] { 0f, 118f, -42f, -16f, 0f });
            SetScale(clip, "ArmR", t, new[] { Vector3.one, new Vector3(1.05f, 1.08f, 1f), new Vector3(1.16f, 1.32f, 1f), new Vector3(1.04f, 1.06f, 1f), Vector3.one });
            SetPos(clip, "LegL", t, new[] { legL, legL, legL + new Vector3(0.04f, 0.03f, 0), legL, legL });
            SetRotZ(clip, "LegL", t, new[] { 0f, 10f, -18f, -5f, 0f });
            SetPos(clip, "LegR", t, new[] { legR, legR, legR + new Vector3(0.08f, 0.06f, 0), legR, legR });
            SetRotZ(clip, "LegR", t, new[] { 0f, 10f, 22f, 8f, 0f });
            SetPos(clip, "Tail", t, new[] { tail, tail + new Vector3(-0.06f, -0.03f, 0), tail + new Vector3(0.08f, 0.06f, 0), tail, tail });
            SetRotZ(clip, "Tail", t, new[] { 0f, -26f, 34f, 10f, 0f });
            EditorUtility.SetDirty(clip);
        }

        private static void BuildHitClip(AnimationClip clip, Vector3 head, Vector3 belly, Vector3 armL, Vector3 armR, Vector3 legL, Vector3 legR, Vector3 tail)
        {
            float[] t = { 0f, 0.05f, 0.14f, 0.28f };
            SetPos(clip, "Belly", t, new[] { belly, belly + new Vector3(-0.10f, -0.05f, 0), belly + new Vector3(-0.04f, 0.03f, 0), belly });
            SetRotZ(clip, "Belly", t, new[] { 0f, 18f, -6f, 0f });
            SetScale(clip, "Belly", t, new[] { Vector3.one, new Vector3(1.18f, 0.82f, 1f), new Vector3(0.95f, 1.06f, 1f), Vector3.one });
            SetPos(clip, "Head", t, new[] { head, head + new Vector3(-0.14f, -0.08f, 0), head + new Vector3(-0.04f, 0.04f, 0), head });
            SetRotZ(clip, "Head", t, new[] { 0f, 22f, -8f, 0f });
            SetScale(clip, "Head", t, new[] { Vector3.one, new Vector3(1.10f, 0.88f, 1f), new Vector3(0.97f, 1.04f, 1f), Vector3.one });
            SetPos(clip, "ArmL", t, new[] { armL, armL + new Vector3(-0.10f, 0.10f, 0), armL, armL });
            SetRotZ(clip, "ArmL", t, new[] { 0f, -72f, -15f, 0f });
            SetPos(clip, "ArmR", t, new[] { armR, armR + new Vector3(0.08f, 0.10f, 0), armR, armR });
            SetRotZ(clip, "ArmR", t, new[] { 0f, 72f, 15f, 0f });
            SetPos(clip, "LegL", t, new[] { legL, legL + Vector3.up * 0.05f, legL, legL });
            SetRotZ(clip, "LegL", t, new[] { 0f, -24f, 6f, 0f });
            SetPos(clip, "LegR", t, new[] { legR, legR + Vector3.up * 0.05f, legR, legR });
            SetRotZ(clip, "LegR", t, new[] { 0f, 24f, -6f, 0f });
            SetPos(clip, "Tail", t, new[] { tail, tail + new Vector3(-0.08f, 0.04f, 0), tail, tail });
            SetRotZ(clip, "Tail", t, new[] { 0f, -35f, 12f, 0f });
            EditorUtility.SetDirty(clip);
        }

        private static void BuildWorkbenchPrefab(LayeredPaperPartSet parts, RuntimeAnimatorController controller)
        {
            var root = new GameObject("ArtistMaodie_AnimWorkbench");
            try
            {
                var anim = root.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
                anim.applyRootMotion = false;

                var res = Resources.Load<PaperComedyResources>("PaperComedyResources");
                var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Transparent");
                var quad = res && res.QuadMesh ? res.QuadMesh : Resources.GetBuiltinResource<Mesh>("Quad.fbx");
                var baseMat = res && res.PaperMaterial ? res.PaperMaterial : new Material(shader);

                LayeredPaperPart[] list = { parts.Head, parts.Belly, parts.ArmL, parts.ArmR, parts.LegL, parts.LegR, parts.Tail };
                string[] names = { "Head", "Belly", "ArmL", "ArmR", "LegL", "LegR", "Tail" };

                for (int i = 0; i < list.Length; i++)
                {
                    var p = list[i];
                    var bone = new GameObject(names[i]).transform;
                    bone.SetParent(root.transform, false);
                    bone.localPosition = p.Position;
                    bone.localRotation = Quaternion.Euler(0, 0, p.RotationZ);
                    bone.localScale = Vector3.one;

                    var art = new GameObject("Art").AddComponent<PaperStandeeRenderer>();
                    art.transform.SetParent(bone, false);
                    bool anchored = parts.UseAuthoredLimbAnchors && (i == 2 || i == 3);
                    art.transform.localPosition = anchored ? new Vector3((0.5f - p.GripUV.x) * p.Size.x, -p.GripUV.y * p.Size.y, 0f) : Vector3.zero;
                    art.PaperMaterial = baseMat ? baseMat : new Material(shader);
                    art.QuadMesh = quad;
                    art.Texture = p.ResolvedTexture;
                    art.Width = p.Size.x;
                    art.Height = p.Size.y;
                    art.EnsureGeometry();
                    art.SetAppearance(p.ResolvedTexture, Color.white, 0f, Color.white);
                }

                PrefabUtility.SaveAsPrefabAsset(root, WorkbenchPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
