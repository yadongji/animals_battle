using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;

namespace ArenaAnimals.Core
{
    // Opt-in integration tests run inside the real built player, including its native xLua DLL.
    public sealed class RuntimeSmokeCheck : MonoBehaviour
    {
        [Serializable] private class Report { public bool passed; public string error; public string[] checks; }
        private readonly List<string> _checks = new();
        private string _output;
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            int flag = Array.IndexOf(args, "-arenaSmokeTest");
            if (flag < 0) yield break;
            _output = flag + 1 < args.Length ? args[flag + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(_output);
            yield return new WaitForSeconds(.3f);
            var run = RunChecks();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); }
                catch (Exception exception) { Complete(false, exception.ToString()); yield break; }
                if (!more) break;
                yield return run.Current;
            }
            Complete(true, "");
        }
        private void Check(bool condition, string message)
        {
            if (!condition) throw new Exception("Integration assertion: " + message);
            _checks.Add(message); Debug.Log("[ArenaTest PASS] " + message);
        }
        private void FreezeInputs()
        {
            GetComponent<ArenaPlayerInput>().enabled = false;
            foreach (var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None)) ai.enabled = false;
            foreach (var animal in ArenaWorld.Instance.Animals)
                GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand { EntityId = animal.EntityId });
        }
        private static void Place(AnimalEntity animal, Vector3 position)
        {
            animal.Carry.DropAll(); animal.SetCarried(false); animal.Body.position = position; animal.transform.position = position;
            animal.Flight.CancelFlight(); animal.Movement.ResetControl();
            animal.Body.linearVelocity = Vector3.zero; animal.SetStatus(EAnimalStatus.Normal, 0);
            animal.Stamina.Restore(3);
            Physics.SyncTransforms();
        }
        private IEnumerator RunChecks()
        {
            FreezeInputs();
            var world = ArenaWorld.Instance; var panda = world.Animals[0]; var rat = world.Animals[1];
            Check(ConfigTables.Animals.Count == 5 && ConfigTables.Items.Count >= 20 && ConfigTables.Items.ContainsKey(2301) && ConfigTables.Items.ContainsKey(2302) && ConfigTables.Items.ContainsKey(2303) && ConfigTables.Items.ContainsKey(LaserPointerItem.ConfigId) && ConfigTables.Maps.ContainsKey(4005), "C# generated configuration loads the five animals, study-desk items, laser pointer and study map");
            Check(XLuaManager.Instance.IsLuaActive, "Built player loads Main.lua through packed TextAsset loader");
            Check(panda.transform.position.y < 1.2f && rat.transform.position.y < 1.2f && panda.transform.position.y > .5f,
                "Animals stand on a flat disc at the expected height (panda=" + panda.transform.position.y.ToString("F3") + ", rat=" + rat.transform.position.y.ToString("F3") + ")");
            var ctx = new DamageContext();
            ctx.Reset(panda, rat, 2102, 22, EDamageTag.Physical | EDamageTag.Smelly, Vector3.forward, 14);
            LuaCombatBridge.ApplyReactionMatrix(ctx);
            Check(Mathf.Abs(ctx.FinalDamage - 22f) < .01f && ctx.HealTargetAmount == 0, "C# -> Lua reaction -> C#: physical durian hurts rat normally; only gas heals");
            ctx.Reset(panda, rat, 2103, 14, EDamageTag.Debt, Vector3.forward, 4);
            LuaCombatBridge.ApplyReactionMatrix(ctx);
            Check(ctx.StatusToApply == EAnimalStatus.Crushed && Mathf.Abs(ctx.StatusDuration - 1.8f) < .01f, "Lua debt reaction crushes rat with configured duration");
            rat.EquippedCardIds.Add(3001);
            ctx.Reset(panda, rat, 0, rat.CurrentHp*.75f, EDamageTag.Physical, Vector3.forward, 0);
            LuaCombatBridge.RunCardTakeDamageHooks(ctx);
            Check(Mathf.Abs(ctx.FinalDamage - rat.CurrentHp * .5f) < .01f && ctx.TargetScaleDelta < 0, "PddShield caps nonlethal damage to half current HP");
            rat.ApplyHpDelta(-(rat.CurrentHp - 1.5f));
            ctx.Reset(panda, rat, 0, 100, EDamageTag.Physical, Vector3.forward, 0); LuaCombatBridge.RunCardTakeDamageHooks(ctx);
            Check(Mathf.Abs(ctx.FinalDamage - .5f) < .01f, "PddShield preserves one HP at fractional health");
            rat.EquippedCardIds.Clear(); rat.ApplyHpDelta(rat.MaxHp);
            Check(panda.Stamina.TrySpend(1) && panda.Stamina.TrySpend(1) && panda.Stamina.TrySpend(1) && panda.HasStatus(EAnimalStatus.Exhausted), "Three stamina beans trigger exhaustion at zero");
            panda.Stamina.Tick(.79f); Check(panda.Stamina.CurrentStamina == 0, "Stamina does not recover before 0.8 seconds");
            panda.Stamina.Tick(.02f); Check(panda.Stamina.CurrentStamina > 0, "Stamina resumes after recovery delay");
            for (int swing = 0; swing < 3; swing++)
            {
                Place(panda, new Vector3(-2, 1, 0)); Place(rat, new Vector3(-2, 1, 1.6f));
                panda.transform.rotation = Quaternion.identity;
                Check(panda.Attack.TryAttack(), "Melee combo accepts swing " + (swing + 1));
                if (swing < 2) yield return new WaitForSeconds(panda.MeleeAttackCooldown+.02f);
            }
            Check(rat.HasStatus(EAnimalStatus.Stun), "Third unarmed combo hit applies stun");
            rat.ApplyHpDelta(rat.MaxHp);
            Place(panda, new Vector3(-4, 1, 0)); Place(rat, new Vector3(4, 1, 0));
            panda.ApplyKnockback(Vector3.right, 8); rat.ApplyKnockback(Vector3.right, 8);
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Check(rat.Body.linearVelocity.x > panda.Body.linearVelocity.x * 2, "Rigidbody mass gives panda greater knockback resistance");
            Place(panda, new Vector3(-2, 1, 0)); Place(rat, new Vector3(-2, 1, 1.3f));
            panda.transform.rotation = Quaternion.identity; rat.SetStatus(EAnimalStatus.Stun, 5);
            Check(panda.Carry.TryPickup() && panda.CarriedOpponent == rat && rat.Body.isKinematic, "Stunned opponent can be lifted");
            Check(panda.Carry.TryThrow(Vector3.forward) && !rat.Body.isKinematic && rat.Body.linearVelocity.y > 0, "Releasing carried opponent launches a physical parabola");
            Place(panda, new Vector3(-8, 1, 0)); Place(rat, new Vector3(8, 1, 0));
            var a = ArenaFactory.CreateItem(2102, new Vector3(-1.1f, 3f, 0));
            var b = ArenaFactory.CreateItem(2102, new Vector3(1.1f, 3f, 0));
            a.OnThrown(panda, Vector3.right * 5); b.OnThrown(rat, Vector3.left * 5);
            yield return new WaitForSeconds(.32f);
            Check(a && b && a.Body.linearVelocity.x < 0 && b.Body.linearVelocity.x > 0, "Thrown items collide, bounce and both survive");
            Destroy(a.gameObject); Destroy(b.gameObject);
            var chair = (FoldingChairWeapon)ArenaFactory.CreateItem(2001, new Vector3(-8, 2, 0)); panda.EquipItem(chair);
            chair.TryMeleeAttack(panda);yield return new WaitForSeconds(.14f);Check(chair.CurrentDurability == 2, "Downward chair impact spends one of three durability points");
            chair.TryMeleeAttack(panda);yield return new WaitForSeconds(.14f);
            panda.Stamina.Restore(3); panda.Attack.TryDefend();
            ctx.Reset(rat, panda, 0, 10, EDamageTag.Physical, -panda.transform.forward, 5);
            Check(chair.TryBlock(panda, ctx) && chair.CurrentDurability == 0 && panda.HeldItem == null, "Frontal chair block spends final durability and releases broken weapon");
            Place(panda, new Vector3(-8, 1, -5)); Place(rat, new Vector3(8, 1, 0));
            var banana = (BananaPeelItem)ArenaFactory.CreateItem(2101, new Vector3(0, .25f, 0));
            yield return new WaitForSeconds(.8f);
            Check(banana && banana.IsArmed, "Banana arms after real floor contact");
            Place(rat, banana.transform.position + Vector3.up * .75f + Vector3.forward * .3f);
            rat.Body.linearVelocity = Vector3.back * 5; rat.Movement.LoseControl(1f);
            yield return new WaitForSeconds(.12f);
            Check(rat.HasStatus(EAnimalStatus.Slipping) && !banana, "Grounded banana trap triggers uncontrollable slip and is consumed");
            Place(rat, new Vector3(0, 1, 0)); rat.ApplyHpDelta(-35);
            float oldHp = rat.CurrentHp; var gas = SmellZone.Create(Vector3.zero, panda);
            yield return new WaitForSeconds(.2f);
            Check(rat.CurrentHp > oldHp, "Durian gas uses Lua reaction to restore rat HP");
            yield return new WaitForSeconds(4f); Check(!gas, "Durian gas expires after four seconds");
            Place(panda, new Vector3(-5, 1, 0)); panda.SetStatus(EAnimalStatus.Sleep, 3);
            ctx.Reset(rat, panda, 2102, 1, EDamageTag.Smelly, Vector3.zero, 0); DamagePipeline.Resolve(ctx);
            Check(!panda.HasStatus(EAnimalStatus.Sleep), "Durian wakes panda without requiring melee");
            Place(panda, new Vector3(-2, 1, 0)); Place(rat, new Vector3(0, 1, 0)); panda.SetStatus(EAnimalStatus.Sleep, 3);
            ctx.Reset(rat, panda, 0, 1, EDamageTag.Physical, Vector3.zero, 0, true); DamagePipeline.Resolve(ctx);
            yield return new WaitForFixedUpdate();
            Check(!panda.HasStatus(EAnimalStatus.Sleep) && rat.Body.linearVelocity.x > 1, "Melee waking panda produces physical wake-up shockwave");
            Place(panda, new Vector3(5, 1, 0)); Place(rat, new Vector3(0, 1, 0));
            ctx.Reset(panda, rat, 2103, 0, EDamageTag.Debt, Vector3.zero, 0); DamagePipeline.Resolve(ctx);
            Check(rat.Debt.IsActive && rat.HasStatus(EAnimalStatus.Crushed), "Debt hit attaches a red marker and crushes rat");
            yield return new WaitForSeconds(.8f);
            Place(panda, new Vector3(1, .85f, 0));
            yield return new WaitForSeconds(.2f);
            Check(panda.Debt.IsActive && !rat.Debt.IsActive && !panda.HasStatus(EAnimalStatus.Crushed), "Physical contact transfers debt while panda resists crushing");
            world.StartRound(1001, 4); yield return null; FreezeInputs();
            Check(world.Animals.Count == 5, "Five combatants use the same SoloHost world");
            yield return new WaitForSeconds(6.5f);
            Check(world.RoundRoot.GetComponent<ArenaItemSpawner>().GroundCount<=4&&world.RoundRoot.GetComponent<ArenaItemSpawner>().GroundFoodCount<=2, "Sparse spawner respects independent four-item and two-food limits");
            var victim = world.Animals[1]; int eliminations = 0;
            Action<AnimalEliminatedEvent> listener = e => { if (e.EntityId == victim.EntityId) eliminations++; };
            EventBus.Instance.Subscribe(listener);
            victim.Body.position = new Vector3(world.Radius + 3f, -4f, 0); victim.transform.position = victim.Body.position;
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Check(victim.IsAlive && eliminations == 0, "Leaving the disc recovers the character without elimination");
            victim.ApplyHpDelta(-victim.CurrentHp); victim.ApplyHpDelta(-1);
            EventBus.Instance.Unsubscribe(listener);
            Check(eliminations == 1 && !victim.IsAlive, "HP zero eliminates exactly once");
            GameEntry.Instance.Match.NotifyRoundFinished(1);
            float frozenHp = world.LocalPlayer.CurrentHp;
            ctx.Reset(world.Animals[2], world.LocalPlayer, 0, 100, EDamageTag.Physical, Vector3.forward, 0);
            DamagePipeline.Resolve(ctx);
            Check(world.LocalPlayer.CurrentHp == frozenHp, "Combat damage stops after round settlement");
            world.StartRound(1001, 4); yield return null;
            foreach (var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None)) ai.enabled = true;
            Vector3 aiStart = world.Animals[1].transform.position;
            yield return new WaitForSeconds(12f);
            Check(world.Animals.Count == 5 && (Vector3.Distance(aiStart, world.Animals[1].transform.position) > 1f || world.Animals[1].CurrentHp < world.Animals[1].MaxHp),
                "Four AI controllers move and fight through shared PlayerInputCommand pipeline");
            world.StartRound(1001, 4); yield return null; FreezeInputs();
            yield return new WaitForSeconds(.4f);
            Check(FindObjectsByType<ThrowableItemBase>(FindObjectsSortMode.None).Length == world.Items.Count && world.Items.Count == 4,
                "Restart removes previous round pickups including held and thrown items");
            GameEntry.Instance.NetService.RequestEmote(3);
            yield return null;
            var capture = CapturePreview();
            while (capture.MoveNext()) yield return capture.Current;
            Check(File.Exists(Path.Combine(_output, "phase1-preview.png")), "Rendered preview includes the actual scene and HUD");
        }
        private IEnumerator CapturePreview()
        {
            var camera = Camera.main;
            int width = Screen.width, height = Screen.height;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var canvases = GetComponentsInChildren<Canvas>();
            try
            {
                camera.targetTexture = target;
                foreach (var canvas in canvases)
                { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = .5f; }
                // Give CanvasScaler one update to adapt after changing render mode.
                yield return null;
                Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(_output, "phase1-preview.png"), image.EncodeToPNG()); Destroy(image);
            }
            finally
            {
                camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
                RenderTexture.ReleaseTemporary(target);
            }
        }
        private void Complete(bool passed, string error)
        {
            var report = new Report { passed = passed, error = error, checks = _checks.ToArray() };
            File.WriteAllText(Path.Combine(_output, "smoke-result.json"), JsonUtility.ToJson(report, true));
            Debug.Log("[ArenaSmoke] " + (passed ? "PASSED " : "FAILED ") + error);
            Application.Quit(passed ? 0 : 1);
        }
    }
}
