using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Tests
{
    public sealed class AnimalVisualSmokeCheck : MonoBehaviour
    {
        [Serializable] private class Report { public bool passed; public string error; public string[] checks; public string[] warnings; }
        private readonly List<string> _checks = new(), _warnings = new();
        private string _output;
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs(); int index = Array.IndexOf(args, "-arenaVisualTest");
            if (index < 0) yield break;
            _output = index + 1 < args.Length ? args[index + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(_output); Application.logMessageReceived += OnLog;
            yield return new WaitForSeconds(.4f);
            var tests = Run();
            while (true)
            {
                bool next;
                try { next = tests.MoveNext(); }
                catch (Exception exception) { Complete(false, exception.ToString()); yield break; }
                if (!next) break;
                yield return tests.Current;
            }
            Complete(true, "");
        }
        private void OnLog(string text, string stack, LogType type)
        {
            if (type == LogType.Warning || type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _warnings.Add(text);
        }
        private void Check(bool value, string description)
        {
            if (!value) throw new Exception(description);
            _checks.Add(description); Debug.Log("[VisualRuntime PASS] " + description);
        }
        private static void Stand(AnimalEntity animal, float x, float z)
        {
            animal.Carry.DropAll(); animal.Flight.CancelFlight(); animal.SetCarried(false); animal.SetStatus(EAnimalStatus.Normal, 0); animal.Movement.ResetControl(); animal.Stamina.Restore(3);
            var position = new Vector3(x, animal.StandingHeight, z); animal.transform.position = position; animal.Body.position = position; animal.Body.linearVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }
        private void Freeze()
        {
            GetComponent<ArenaPlayerInput>().enabled = false;
            foreach (var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None)) ai.enabled = false;
            foreach (var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None)) spawner.enabled = false;
            foreach (var animal in ArenaWorld.Instance.Animals) GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand { EntityId = animal.EntityId });
        }
        private static void Hit(AnimalEntity source, AnimalEntity target)
        {
            var context = new DamageContext(); context.Reset(source, target, 0, 1, EDamageTag.Physical, Vector3.forward, 0); DamagePipeline.Resolve(context);
        }
        private IEnumerator Run()
        {
            Freeze(); var world = ArenaWorld.Instance; var panda = world.Animals[0]; var rat = world.Animals[1];
            var assets = Resources.Load<AnimalVisualTestAssets>("AnimalVisualTestAssets");
            Check(assets && assets.ImportedFbx && assets.PhysicsModel && assets.SkinnedModel, "Runtime verification loads imported FBX, prefab and skinned fixtures");
            var swapper = panda.GetComponent<AnimalModelSwapper>(); var rig = panda.VisualRig; var visual = panda.GetComponent<AnimalVisualController>();
            var capsule = panda.GetComponent<CapsuleCollider>(); var body = panda.Body;
            int bodyId = body.GetInstanceID(), colliderId = capsule.GetInstanceID(); float mass = body.mass, radius = capsule.radius, height = capsule.height;
            var center = capsule.center; var constraints = body.constraints;
            Check(panda.transform.localScale == Vector3.one && rig.VisualRoot && rig.HeadAnchor && rig.HandAnchor && rig.CarryAnchor,
                "Factory-spawned characters use unit-scale physics roots and four visual/anchor children");
            visual.EnableProceduralMotion = false; Stand(panda, -3, 0); Stand(rat, 4, 0);
            var before = panda.transform.position;
            swapper.ModelPrefab = assets.ImportedFbx; swapper.TargetHeight = 1.6f; swapper.UniformScale = 1; swapper.PositionOffset = Vector3.zero; swapper.RotationOffset = Vector3.zero; swapper.ApplyModel();
            Check(panda.transform.position == before && panda.transform.localScale == Vector3.one && body.GetInstanceID() == bodyId && capsule.GetInstanceID() == colliderId && body.mass == mass && capsule.radius == radius && capsule.height == height && capsule.center == center && body.constraints == constraints,
                "Model replacement leaves root position/scale, Rigidbody identity/settings and main collider unchanged");
            yield return null;
            Check(Mathf.Abs(swapper.FittedBounds.size.y - 1.6f) < .01f && Mathf.Abs(swapper.FittedBounds.min.y) < .01f,
                "Imported FBX fits the requested runtime height and local ground plane");
            Check(rig.VisualRoot.InverseTransformPoint(rig.HeadAnchor.position).y > swapper.FittedBounds.max.y, "HeadAnchor tracks the new model height");
            swapper.ModelPrefab = assets.PhysicsModel; swapper.ApplyModel();
            bool allDisabled = true;
            foreach (var collider in swapper.ModelInstance.GetComponentsInChildren<Collider>(true)) allDisabled &= !collider.enabled;
            Check(allDisabled, "Imported colliders are disabled immediately before deferred destruction");
            yield return null; yield return new WaitForFixedUpdate();
            Check(swapper.ModelInstance.GetComponentsInChildren<Collider>(true).Length == 0 && swapper.ModelInstance.GetComponentsInChildren<Rigidbody>(true).Length == 0 && swapper.ModelInstance.GetComponentsInChildren<Joint>(true).Length == 0,
                "All active/inactive ragdoll colliders, rigidbodies and joints are removed from the model instance");
            Check(assets.PhysicsModel.GetComponentsInChildren<Rigidbody>(true).Length == 2 && panda.Body.mass == mass && capsule.enabled,
                "Source prefab and actor main physics survive ragdoll sanitizing");
            Check(swapper.CachedAnimator && swapper.CachedAnimator == visual.CachedAnimator && !swapper.CachedAnimator.applyRootMotion,
                "Nested Animator is cached and cannot apply root motion");
            visual.EnableProceduralMotion = true;
            visual.AnimatorMapping = new AnimalAnimatorMapping {
                IdleState = "Base Layer.MissingIdle", MoveState = "Base Layer.MissingWalk", AttackState = "Base Layer.MissingAttack", HitState = "Base Layer.MissingHit",
                SleepState = "Base Layer.MissingSleep", CrushedState = "Base Layer.MissingCrush", ThrownState = "Base Layer.MissingThrown"
            };
            visual.RefreshAnimatorBindings();
            EventBus.Instance.Publish(new AnimalAttackEvent { EntityId = panda.EntityId }); Hit(rat, panda);
            yield return new WaitForSeconds(.2f);
            Check(_warnings.Count == 0, "Walk-only Animator safely skips missing parameters and missing states without warnings/errors");

            swapper.ModelPrefab = assets.ImportedFbx; swapper.ApplyModel();
            Stand(panda, -3, 0); panda.Body.linearVelocity = Vector3.forward * 3; panda.Movement.LoseControl(.5f);
            bool hopped = false;
            for (int i = 0; i < 8; i++) { yield return null; hopped |= rig.VisualRoot.localPosition.y > rig.RestVisualPosition.y + .005f; }
            Check(hopped && panda.transform.localScale == Vector3.one, "Movement above 0.2 drives visual-only hopping/sway without scaling the physics root");
            Stand(panda, -3, 0); panda.SetStatus(EAnimalStatus.Sleep, 4);
            yield return new WaitForSeconds(.55f);
            Check(Vector3.Angle(rig.VisualRoot.up, Vector3.up) > 80 && capsule.height == height && capsule.radius == radius && body.mass == mass,
                "Sleep smoothly side-lies near 90 degrees without changing collision or mass");
            var breath = rig.VisualRoot.localScale; yield return new WaitForSeconds(.3f);
            Check((rig.VisualRoot.localScale - breath).sqrMagnitude > .000001f, "Sleeping model breathes with slow visual scale changes");
            panda.SetStatus(EAnimalStatus.Normal, 0); panda.SetStatus(EAnimalStatus.Crushed, 3);
            yield return null;
            Check(Mathf.Abs(rig.VisualRoot.localScale.y / rig.TotalVisualScale - .35f) < .001f && rig.VisualRoot.localScale.x > rig.TotalVisualScale && capsule.height == height,
                "Crushed instantly becomes 0.35Y with wider XZ while the main collider stays full-sized");
            panda.SetStatus(EAnimalStatus.Normal, 0); visual.ResetPose();
            Hit(rat, panda); Check(visual.HasPendingHit, "DamagePipeline hit triggers jelly feedback");
            yield return new WaitForSeconds(.04f);
            Check(Mathf.Abs(rig.VisualRoot.localScale.y - rig.TotalVisualScale) > .005f && panda.transform.localScale == Vector3.one,
                "Hit squash/stretch deforms only VisualRoot");
            yield return new WaitForSeconds(.65f);
            Check(Mathf.Abs(rig.VisualRoot.localScale.y - rig.TotalVisualScale) < .02f, "Jelly feedback returns to the rest scale");
            visual.EnableProceduralMotion = false; panda.SetStatus(EAnimalStatus.Sleep, 2);
            yield return null;
            Check(Quaternion.Angle(rig.VisualRoot.localRotation, Quaternion.identity) < .01f && rig.VisualRoot.localScale == Vector3.one*rig.TotalVisualScale,
                "Procedural motion can be disabled independently");
            panda.SetStatus(EAnimalStatus.Normal, 0); visual.EnableProceduralMotion = true;

            swapper.ModelPrefab = assets.PhysicsModel; swapper.ApplyModel(); yield return null;
            var animator = swapper.CachedAnimator; animator.runtimeAnimatorController = assets.MappedController;
            visual.AnimatorMapping = new AnimalAnimatorMapping { MoveSpeed = "Velocity", AttackTrigger = "Smack", HitTrigger = "Ouch", SleepBool = "Sleeping", CrushedBool = "Flat", NormalizeMoveSpeed = false };
            visual.RefreshAnimatorBindings(); yield return null; yield return null;
            panda.Body.linearVelocity = Vector3.forward * 3; panda.Movement.LoseControl(.4f);
            yield return new WaitForSeconds(.16f);
            Check(animator.GetFloat("Velocity") > .1f, "Custom-mapped movement float receives physical speed");
            Stand(panda, -3, 0); panda.SetStatus(EAnimalStatus.Sleep, 2); yield return null; yield return null;
            Check(animator.GetBool("Sleeping"), "Custom-mapped sleep parameter follows combat status");
            panda.SetStatus(EAnimalStatus.Normal, 0); panda.SetStatus(EAnimalStatus.Crushed, 2); yield return null; yield return null;
            Check(animator.GetBool("Flat"), "Custom-mapped crushed parameter follows combat status");
            panda.SetStatus(EAnimalStatus.Normal, 0); EventBus.Instance.Publish(new AnimalAttackEvent { EntityId = panda.EntityId });
            yield return null; yield return null; yield return null;
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Attack"), "Mapped attack trigger drives an actual Animator state transition");
            Hit(rat, panda); yield return null; yield return null; yield return null;
            Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Base Layer.Hit"), "Mapped hit trigger drives an actual Animator state transition");
            animator.runtimeAnimatorController = assets.WrongTypesController;
            visual.AnimatorMapping = new AnimalAnimatorMapping { AttackState = "Base Layer.DoesNotExist", HitState = "Base Layer.DoesNotExist" }; visual.RefreshAnimatorBindings();
            EventBus.Instance.Publish(new AnimalAttackEvent { EntityId = panda.EntityId }); Hit(rat, panda);
            yield return new WaitForSeconds(.2f);
            Check(_warnings.Count == 0, "Wrong Animator parameter types are skipped safely as well as missing names");

            // Existing Lua card scale effect must still modify mass/collision but may never scale the root transform.
            Stand(panda, -3, 0); panda.ApplyScaleDelta(-.1f);
            Check(panda.transform.localScale == Vector3.one && Mathf.Abs(panda.GameplayScale - .9f) < .001f && Mathf.Abs(body.mass - mass * .9f) < .001f && Mathf.Abs(capsule.height - height * .9f) < .001f,
                "Card-driven size/mass effects preserve old physics while keeping root Scale=1");
            float resizedMass = body.mass, resizedRadius = capsule.radius;
            swapper.TargetHeight = 2.4f; swapper.UniformScale = .7f; swapper.ApplyModel();
            Check(body.mass == resizedMass && capsule.radius == resizedRadius && panda.transform.localScale == Vector3.one && Mathf.Abs(rig.GameplayScale - .9f) < .001f,
                "Re-skinning a card-resized animal cannot reset gameplay scale, collider or mass");
            panda.EquippedCardIds.Add(3001); panda.ApplyHpDelta(40f - panda.CurrentHp);
            var context = new DamageContext(); context.Reset(rat, panda, 0, 30, EDamageTag.Physical, Vector3.forward, 0); DamagePipeline.Resolve(context);
            Check(Mathf.Abs(panda.CurrentHp - 20f) < .01f && Mathf.Abs(panda.GameplayScale - .81f) < .001f && Mathf.Abs(body.mass - mass * .81f) < .001f && panda.transform.localScale == Vector3.one,
                "Real native Lua PddShield still halves HP and shrinks mass/shape without root scaling");
            panda.EquippedCardIds.Clear(); panda.ApplyHpDelta(panda.MaxHp);

            var catalog = Resources.Load<AnimalVisualCatalog>("AnimalVisualCatalog"); AnimalVisualCatalog.Entry catalogEntry = null;
            foreach (var entry in catalog.Animals) if (entry.AnimalConfigId == 1001) catalogEntry = entry;
            var previousPrefab = catalogEntry.AnimalPrefab; catalogEntry.AnimalPrefab = assets.AuthoredCharacter;
            var authored = ArenaFactory.CreateAnimal(3, 1001, new Vector3(5, 1.1f, 0), world.RoundRoot); world.Animals.Add(authored); catalogEntry.AnimalPrefab = previousPrefab;
            yield return null; yield return new WaitForFixedUpdate();
            Check(authored.GetComponent<AnimalModelSwapper>().ModelPrefab == assets.PhysicsModel && authored.GetComponent<AnimalModelSwapper>().CachedAnimator,
                "Factory uses saved authoring-prefab model settings across runtime spawning");
            Check(authored.GetComponentsInChildren<Rigidbody>(true).Length == 1 && authored.GetComponentsInChildren<Collider>(true).Length == 1,
                "Runtime character spawned from an authored ragdoll model still has exactly one physical body/collider");
            authored.VisualRig.HandAnchor.localPosition = new Vector3(.5f, .3f, .4f);
            var chair = ArenaFactory.CreateItem(2001, new Vector3(7, 1, 0)); authored.EquipItem(chair); authored.Tick(.02f);
            Check(Vector3.Distance(chair.transform.position, authored.VisualRig.HandAnchor.position) < .001f, "Held weapons follow HandAnchor");
            authored.Carry.DropAll(); Stand(authored, 5, 0); Stand(rat, 5, 1.4f); rat.SetStatus(EAnimalStatus.Stun, 3);
            authored.VisualRig.CarryAnchor.localPosition += Vector3.right * .2f;
            Check(authored.Carry.TryPickup() && Vector3.Distance(rat.transform.position, authored.VisualRig.CarryAnchor.position) < .001f,
                "Grabbed opponent and ballistic launch origin use CarryAnchor");
            Check(Mathf.Abs(authored.Carry.HoldRemainingTime - 1f) < .001f && authored.Stamina.CurrentStamina >= 2,
                "Visual authoring does not change the one-second hold window or stamina");
            authored.Carry.ReleaseOpponent();
            var debtMark = authored.transform.Find("HeadAnchor/红花债务标记");
            Check(debtMark && authored.transform.Find("HeadAnchor/头顶表情") && authored.transform.Find("HeadAnchor/状态提示"), "Debt, emote and status markers attach to HeadAnchor outside VisualRoot");
            swapper.ModelPrefab = assets.SkinnedModel; swapper.TargetHeight = 1.6f; swapper.UniformScale = 1; swapper.ApplyModel(); yield return null;
            Check(swapper.ModelInstance.GetComponentInChildren<SkinnedMeshRenderer>() && Mathf.Abs(swapper.FittedBounds.size.y - 1.6f) < .02f,
                "Skinned external model replaces and fits correctly at runtime");
            swapper.ModelPrefab = null; swapper.ApplyModel(); yield return null;
            Check(swapper.ModelInstance && !swapper.CachedAnimator && rig.VisualRoot.childCount == 1, "Clearing ModelPrefab restores a single greybox fallback without stale models");
            Check(_warnings.Count == 0, "Entire visual replacement and Animator suite emits zero runtime warnings/errors");

            world.StartRound(1001, 4); yield return null; Freeze();
            var examples = world.Animals;
            examples[1].GetComponent<AnimalModelSwapper>().ModelPrefab = assets.ImportedFbx; examples[1].GetComponent<AnimalModelSwapper>().ApplyModel();
            examples[2].SetStatus(EAnimalStatus.Sleep, 5f); examples[3].SetStatus(EAnimalStatus.Crushed, 5f);
            yield return new WaitForSeconds(.6f);
            var capture = Capture(); while (capture.MoveNext()) yield return capture.Current;
        }
        private IEnumerator Capture()
        {
            var camera = Camera.main; int width = Screen.width, height = Screen.height;
            var texture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32); var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var canvases = GetComponentsInChildren<Canvas>();
            try
            {
                camera.targetTexture = texture;
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = .5f; }
                yield return null; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = texture;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(_output, "visual-preview.png"), image.EncodeToPNG()); Destroy(image);
            }
            finally
            {
                camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
                RenderTexture.ReleaseTemporary(texture);
            }
        }
        private void Complete(bool passed, string error)
        {
            Application.logMessageReceived -= OnLog;
            File.WriteAllText(Path.Combine(_output, "visual-runtime-result.json"), JsonUtility.ToJson(new Report { passed = passed, error = error, checks = _checks.ToArray(), warnings = _warnings.ToArray() }, true));
            Debug.Log("[VisualSmoke] " + (passed ? "PASSED" : "FAILED: " + error)); Application.Quit(passed ? 0 : 1);
        }
        private void OnDestroy() => Application.logMessageReceived -= OnLog;
    }
}
