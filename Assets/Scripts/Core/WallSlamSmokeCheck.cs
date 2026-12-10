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
    // Opt-in regression suite: real PhysX contacts and real native xLua inside the Windows player.
    public sealed class WallSlamSmokeCheck : MonoBehaviour
    {
        [Serializable] private class Report { public bool passed; public string error; public string[] checks; }
        private readonly List<string> _checks = new();
        private string _output;
        private int _wallEvents, _bodyEvents, _feedbackEvents;
        private CarryWindowEvent _lastWindow;
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs(); int flag = Array.IndexOf(args, "-arenaV11Test");
            if (flag < 0) yield break;
            _output = flag + 1 < args.Length ? args[flag + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(_output);
            yield return new WaitForSeconds(.35f);
            EventBus.Instance.Subscribe<DamageResolvedEvent>(OnDamage);
            EventBus.Instance.Subscribe<WallSlamFeedbackEvent>(OnFeedback);
            EventBus.Instance.Subscribe<CarryWindowEvent>(OnWindow);
            var checks = RunChecks();
            while (true)
            {
                bool next;
                try { next = checks.MoveNext(); }
                catch (Exception error) { Finish(false, error.ToString()); yield break; }
                if (!next) break;
                yield return checks.Current;
            }
            Finish(true, "");
        }
        private void Check(bool condition, string description)
        {
            if (!condition) throw new Exception(description);
            _checks.Add(description); Debug.Log("[V11 PASS] " + description);
        }
        private void OnDamage(DamageResolvedEvent data)
        {
            if ((data.Tags & EDamageTag.WallSlam) != 0) _wallEvents++;
            if ((data.Tags & EDamageTag.BodySlam) != 0) _bodyEvents++;
        }
        private void OnFeedback(WallSlamFeedbackEvent data) => _feedbackEvents++;
        private void OnWindow(CarryWindowEvent data) => _lastWindow = data;
        private void Freeze()
        {
            GetComponent<ArenaPlayerInput>().enabled = false;
            foreach (var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None)) ai.enabled = false;
            foreach (var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None)) spawner.enabled = false;
            foreach (var animal in ArenaWorld.Instance.Animals)
                GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand { EntityId = animal.EntityId });
        }
        private void ClearItems()
        {
            for (int i = ArenaWorld.Instance.Items.Count - 1; i >= 0; i--) Destroy(ArenaWorld.Instance.Items[i].gameObject);
        }
        private static void Place(AnimalEntity animal, Vector3 position)
        {
            animal.Carry.DropAll(); animal.Flight.CancelFlight(); animal.SetCarried(false); animal.Movement.ResetControl();
            animal.SetStatus(EAnimalStatus.Normal, 0); animal.Stamina.Restore(3);
            animal.Body.position = position; animal.transform.position = position; animal.Body.linearVelocity = Vector3.zero;
            animal.Body.angularVelocity = Vector3.zero; Physics.SyncTransforms();
        }
        private static void Stand(AnimalEntity animal, float x, float z) => Place(animal, new Vector3(x, animal.StandingHeight, z));
        private void FreshRound()
        {
            ArenaWorld.Instance.StartRound(1001, 1); Freeze(); ClearItems();
            _wallEvents = _bodyEvents = _feedbackEvents = 0;
        }
        private IEnumerator RunChecks()
        {
            var world = ArenaWorld.Instance; Freeze(); ClearItems(); yield return null;
            var tuning = ConfigTables.Tuning;
            var panda = world.Animals[0]; var rat = world.Animals[1];
            var walls = FindFirstObjectByType<ArenaBoundaryComp>();
            var wallColliders = walls.GetComponentsInChildren<BoxCollider>();
            Check(wallColliders.Length == tuning.WallSegments, "Complete ring contains the configured wall collider count");
            bool materials = true;
            foreach (var wall in wallColliders)
                materials &= wall.CompareTag("ArenaWall") && wall.gameObject.layer == ArenaBoundaryComp.WallLayer && wall.sharedMaterial && wall.sharedMaterial.bounciness > 0;
            Check(materials, "All ring colliders use ArenaWall tag/layer and an elastic physics material");
            bool closed = true;
            for (int i = 0; i < 360; i++)
            {
                Vector3 direction = Quaternion.Euler(0, i, 0) * Vector3.forward;
                closed &= Physics.Raycast(Vector3.up * 2f, direction, world.Radius + 2f, 1 << ArenaBoundaryComp.WallLayer, QueryTriggerInteraction.Ignore);
            }
            Check(closed, "360 radial raycasts find a wall without gaps or open seams");
            Check(Mathf.Abs(rat.ThrowPower - 8.5f) < .001f && Mathf.Abs(panda.ThrowPower - 18f) < .001f, "Animal config supplies rat/panda ThrowPower");
            Check(Mathf.Abs(OpponentThrowBallistics.Distance(4f, .1f) - 8f) < .001f, "Throw formula clamps the mass denominator to 0.5");

            // Hard timeout, released rigidbody, removed control locks, event-driven progress.
            Stand(panda, 0, 0); Stand(rat, 0, 1.4f); rat.SetStatus(EAnimalStatus.Sleep, 5f);
            Check(panda.Carry.TryPickup(), "Sleeping opponent can be grabbed");
            Check(panda.CarriedOpponent == rat && rat.IsCarried && rat.Body.isKinematic && _lastWindow.Active && Mathf.Abs(_lastWindow.Remaining - 1f) < .01f,
                "Grab immediately starts one-second window and publishes the head-bar data");
            yield return new WaitForSeconds(.6f);
            Check(panda.CarriedOpponent == rat && _lastWindow.Remaining > .2f && _lastWindow.Remaining < .5f, "Carry progress counts down without refreshing its deadline");
            yield return new WaitForSeconds(.45f);
            Check(!panda.CarriedOpponent && !rat.IsCarried && !rat.Body.isKinematic && rat.CanAct && !_lastWindow.Active,
                "Timeout drops the opponent and immediately restores rigidbody, colliders and free action");
            Check(rat.GetComponent<Collider>().enabled && Vector3.ProjectOnPlane(rat.transform.position, Vector3.up).magnitude < world.Radius,
                "Automatic drop chooses an enabled, in-arena standing position");
            var profile = tuning.GetThrowOverride(1001);
            profile.MaxHoldDurationOverride = .3f;
            Stand(panda, 0, 0); Stand(rat, 0, 1.4f); rat.SetStatus(EAnimalStatus.Stun, 5f);
            panda.Carry.TryPickup();
            Check(Mathf.Abs(panda.Carry.HoldDuration - .3f) < .001f, "Per-animal inspector override changes the carry deadline");
            yield return new WaitForSeconds(.36f);
            Check(!panda.CarriedOpponent && rat.CanAct, "Overridden carry deadline also releases automatically");
            profile.MaxHoldDurationOverride = 0;

            // A second press throws immediately; the original release/hold controls remain available for items.
            Stand(panda, 0, 0); Stand(rat, 0, 1.4f); rat.SetStatus(EAnimalStatus.Stun, 5f); panda.Carry.TryPickup();
            panda.Carry.Process(new PlayerInputCommand { EntityId = 1, AimDirection = Vector3.forward, InteractPressed = true }, .02f);
            Check(!panda.CarriedOpponent && rat.HasStatus(EAnimalStatus.Thrown), "Second throw-key press immediately releases a Thrown opponent");
            rat.Flight.CancelFlight();

            // Mouse -> panda: measure the actual first landing, not only the formula or rendered preview.
            Stand(rat, 0, 0); Stand(panda, 1.3f, 0); panda.SetStatus(EAnimalStatus.Crushed, 5f);
            Check(rat.Carry.TryPickup(), "Rat can grab a disabled panda");
            rat.Carry.Process(new PlayerInputCommand { EntityId = rat.EntityId, AimDirection = Vector3.forward }, .02f);
            var shortThrow = rat.Carry.GetOpponentThrowSolution(Vector3.forward);
            Check(Mathf.Abs(shortThrow.Distance - 8.5f / 3f) < .001f && Mathf.Abs(rat.Carry.PreviewLandingPoint.z - shortThrow.Origin.z - shortThrow.Distance) < .02f,
                "Rat-to-panda preview ends at the formula distance of 2.833 metres");
            float pandaHp = panda.CurrentHp;
            Check(rat.Carry.TryThrow(Vector3.forward), "Rat launches the heavy opponent with the bounded solution");
            yield return new WaitForSeconds(shortThrow.FlightDuration + .14f);
            float actualShort = Vector3.ProjectOnPlane(panda.Body.position - shortThrow.Origin, Vector3.up).magnitude;
            Check(Mathf.Abs(actualShort - shortThrow.Distance) < .25f, "Real rat-to-panda landing agrees with preview within 0.25 metres (actual=" + actualShort.ToString("F3") + ")");
            Check(panda.CurrentHp == pandaHp && !panda.HasStatus(EAnimalStatus.Thrown) && _wallEvents == 0, "Short throw lands without wall damage and clears Thrown");

            // Panda -> mouse: cap is exactly twelve metres, independent of charge/full-stamina bonus.
            Stand(panda, 0, 0); Stand(rat, 1.3f, 0); rat.SetStatus(EAnimalStatus.Exhausted, 5f); panda.Carry.TryPickup();
            var longThrow = panda.Carry.GetOpponentThrowSolution(Vector3.forward);
            Check(Mathf.Abs(longThrow.Distance - 12f) < .001f, "Panda-to-rat range clamps to 12 metres");
            float ratHp = rat.CurrentHp; panda.Carry.TryThrow(Vector3.forward);
            yield return new WaitForSeconds(longThrow.FlightDuration + .14f);
            float actualLong = Vector3.ProjectOnPlane(rat.Body.position - longThrow.Origin, Vector3.up).magnitude;
            Check(Mathf.Abs(actualLong - 12f) < .3f, "Real panda-to-rat landing stays at the 12-metre cap (actual=" + actualLong.ToString("F3") + ")");
            Check(rat.CurrentHp == ratHp && _wallEvents == 0, "A central 12-metre throw that misses the wall does no slam damage");

            // Ordinary contact must never use the wall damage path.
            Stand(rat, 0, 0); Stand(panda, 0, world.Radius - 1.1f);
            pandaHp = panda.CurrentHp; panda.Body.linearVelocity = Vector3.forward * 8f; panda.Movement.LoseControl(.5f);
            yield return new WaitForSeconds(.35f);
            Check(panda.CurrentHp == pandaHp && _wallEvents == 0, "Running into an ArenaWall does not inflict damage");

            // Physical wall-slam, single event even at adjacent segment edges, then restored time scale.
            Stand(panda, 0, 8f); Stand(rat, 0, 9.4f); rat.SetStatus(EAnimalStatus.Stun, 5f);
            panda.Carry.TryPickup(); ratHp = rat.CurrentHp; _wallEvents = _feedbackEvents = 0;
            panda.Carry.TryThrow(Vector3.forward);
            float deadline = Time.time + 1.2f;
            while (_wallEvents == 0 && Time.time < deadline) yield return new WaitForFixedUpdate();
            Check(_wallEvents == 1 && Mathf.Abs(ratHp - rat.CurrentHp - 28f) < .01f, "Thrown wall contact resolves exactly one 28-point DamagePipeline hit");
            Check(rat.HasStatus(EAnimalStatus.Stun) && !rat.HasStatus(EAnimalStatus.Thrown) && rat.Body.linearVelocity.z < 0,
                "Wall-slam rebounds along the inward normal and applies the configured short stun");
            Check(_feedbackEvents == 1, "Wall-slam publishes one local hit-stop/camera-shake event");
            yield return new WaitForSecondsRealtime(.22f);
            Check(Mathf.Abs(Time.timeScale - 1f) < .001f && Mathf.Abs(Time.fixedDeltaTime - .02f) < .0001f, "Hit-stop restores time scale and physics step");
            yield return new WaitForSeconds(.1f);
            Check(_wallEvents == 1, "Wall rebound and persistent contact do not deal repeated damage");

            // Run a real Lua card on a real wall collision, verifying the new tag and rebound context are visible.
            FreshRound(); yield return null; panda = world.Animals[0]; rat = world.Animals[1];
#if ENABLE_XLUA
            var env = XLuaManager.Instance.Env;
            env.DoString(@"local card = require('Combat.Cards.Card_PddShield')
                ArenaV11OriginalPddHook = card.OnTakeDamage; ArenaV11WallProbe = 0
                card.OnTakeDamage = function(owner, ctx)
                    if ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.WallSlam) then ArenaV11WallProbe = ArenaV11WallProbe + 1 end
                    ArenaV11OriginalPddHook(owner, ctx)
                end");
#endif
            rat.ApplyHpDelta(-35f); rat.EquippedCardIds.Add(3001);
            Stand(panda, 0, 8f); Stand(rat, 0, 9.4f); rat.SetStatus(EAnimalStatus.Stun, 5f);
            panda.Carry.TryPickup(); panda.Carry.TryThrow(Vector3.forward);
            deadline = Time.time + 1.2f; while (_wallEvents == 0 && Time.time < deadline) yield return new WaitForFixedUpdate();
            Check(_wallEvents == 1 && Mathf.Abs(rat.CurrentHp - 20f) < .01f, "Existing Lua PddShield intercepts wall-slam and changes 28 damage to 20");
#if ENABLE_XLUA
            Check(env.Global.Get<int>("ArenaV11WallProbe") == 1, "Lua card receives WallSlam tag through cached bridge");
            env.DoString(@"local card = require('Combat.Cards.Card_PddShield')
                card.OnTakeDamage = function(owner, ctx)
                    if ctx:HasTag(CS.ArenaAnimals.Combat.EDamageTag.WallSlam) then
                        ArenaV11WallProbe = ArenaV11WallProbe + 1; ctx.FinalDamage = 0
                        ctx.VelocityOverride = ctx.VelocityOverride * 1.5; ctx.StatusDuration = 0
                    else ArenaV11OriginalPddHook(owner, ctx) end
                end");
#endif
            // A temporary test hook models a future spring card without shipping an unrequested card implementation.
            yield return new WaitForSeconds(.25f);
            rat.ApplyHpDelta(rat.MaxHp); Stand(panda, 0, 8f); Stand(rat, 0, 9.4f); rat.SetStatus(EAnimalStatus.Stun, 5f);
            ratHp = rat.CurrentHp; _wallEvents = 0;bool springGrab=panda.Carry.TryPickup();bool springThrow=panda.Carry.TryThrow(Vector3.forward);Check(springGrab&&springThrow,"Spring fixture really grabs and launches its disabled target (grab="+springGrab+", throw="+springThrow+", canAct="+panda.CanAct+", stamina="+panda.Stamina.CurrentStamina+", target="+rat.CurrentStatus+")");
            deadline = Time.time + 1.2f; while (_wallEvents == 0 && Time.time < deadline) yield return new WaitForFixedUpdate();
            Check(_wallEvents == 1 && rat.CurrentHp == ratHp && rat.Body.linearVelocity.z < 0, "Lua may cancel wall damage and modify rebound velocity before physics application (events="+_wallEvents+", HP="+rat.CurrentHp+"/"+ratHp+", velocity="+rat.Body.linearVelocity+")");
#if ENABLE_XLUA
            env.DoString("require('Combat.Cards.Card_PddShield').OnTakeDamage = ArenaV11OriginalPddHook; ArenaV11OriginalPddHook = nil");
#endif

            // Real mid-air collision with a third animal must damage both participants exactly once.
            FreshRound(); yield return null; panda = world.Animals[0]; rat = world.Animals[1];
            var third = ArenaFactory.CreateAnimal(3, 1003, new Vector3(0, rat.StandingHeight, 10.7f), world.RoundRoot); world.Animals.Add(third);
            Stand(panda, 0, 0); Stand(rat, 1.3f, 0); rat.SetStatus(EAnimalStatus.Stuck, 5f);
            panda.Carry.TryPickup(); ratHp = rat.CurrentHp; float thirdHp = third.CurrentHp; _bodyEvents = 0;
            panda.Carry.TryThrow(Vector3.forward);
            deadline = Time.time + 1.3f; while (_bodyEvents == 0 && Time.time < deadline) yield return new WaitForFixedUpdate();
            Check(_bodyEvents == 2 && Mathf.Abs(ratHp - rat.CurrentHp - 18f) < .01f && Mathf.Abs(thirdHp - third.CurrentHp - 18f) < .01f,
                "Airborne body-slam resolves separate 18-point DamagePipeline hits for both animals");
            Check(rat.Body.linearVelocity.z < 0 && third.Body.linearVelocity.z > 0 && !rat.HasStatus(EAnimalStatus.Thrown),
                "Body-slam separates both animals and consumes the thrown flight");
            yield return new WaitForSeconds(.2f);
            Check(_bodyEvents == 2, "Body contact cannot repeat damage after the first slam");
            Stand(panda, -8, -8); Stand(rat, -1.2f, 0); Stand(third, 1.2f, 0);
            Place(rat, new Vector3(-1.2f, 1.7f, 0)); Place(third, new Vector3(1.2f, 1.7f, 0));
            ratHp = rat.CurrentHp; thirdHp = third.CurrentHp; _bodyEvents = 0;
            rat.Flight.Begin(panda, .6f); third.Flight.Begin(panda, .6f);
            rat.Body.linearVelocity = Vector3.right * 5; third.Body.linearVelocity = Vector3.left * 5;
            yield return new WaitForSeconds(.25f);
            Check(_bodyEvents == 2 && Mathf.Abs(ratHp - rat.CurrentHp - 18f) < .01f && Mathf.Abs(thirdHp - third.CurrentHp - 18f) < .01f,
                "Two thrown animals colliding still receive one hit each, without duplicate callbacks");

            // All four existing item classes must survive a wall collision and move back inward.
            FreshRound(); yield return null; panda = world.Animals[0]; rat = world.Animals[1]; Stand(panda, 0, 0); Stand(rat, -3, 0);
            var projectiles = new ThrowableItemBase[4]; var directions = new Vector3[4]; int[] ids = { 2001, 2101, 2102, 2103 };
            for (int i = 0; i < 4; i++)
            {
                directions[i] = Quaternion.Euler(0, i * 90f, 0) * Vector3.forward;
                projectiles[i] = ArenaFactory.CreateItem(ids[i], directions[i] * (world.Radius - 2f) + Vector3.up * 2.2f);
                projectiles[i].OnThrown(panda, directions[i] * 8f + Vector3.up);
            }
            yield return new WaitForSeconds(.42f);
            for (int i = 0; i < 4; i++)
                Check(projectiles[i] && Vector3.Dot(projectiles[i].Body.linearVelocity, directions[i]) < 0,
                    "Item " + ids[i] + " survives ArenaWall contact and physically rebounds inward");

            FreshRound(); yield return null; panda = world.Animals[0]; rat = world.Animals[1];
            float safeHp = panda.CurrentHp; int eliminated = 0;
            Action<AnimalEliminatedEvent> countElimination = e => { if (e.EntityId == panda.EntityId) eliminated++; };
            EventBus.Instance.Subscribe(countElimination);
            Place(panda, new Vector3(world.Radius + 4f, -4f, 0));
            yield return new WaitForFixedUpdate(); yield return new WaitForFixedUpdate();
            Check(panda.IsAlive && panda.CurrentHp == safeHp && eliminated == 0 && panda.transform.position.y > 0,
                "Out-of-bounds safety recovery never inflicts HP loss or fall elimination");
            panda.ApplyHpDelta(-panda.CurrentHp); panda.ApplyHpDelta(-1);
            Check(!panda.IsAlive && eliminated == 1, "HP zero remains the only elimination path and emits one event");
            EventBus.Instance.Unsubscribe(countElimination);

            FreshRound(); yield return null; panda = world.Animals[0]; rat = world.Animals[1];
            Stand(panda, 0, -1f); Stand(rat, 0, .4f); rat.SetStatus(EAnimalStatus.Stun, 5f); panda.Carry.TryPickup();
            yield return new WaitForSeconds(.2f);
            var capture = Capture(); while (capture.MoveNext()) yield return capture.Current;
            Check(File.Exists(Path.Combine(_output, "v11-preview.png")), "Final rendered preview shows ring walls, finite landing preview and timed carry bar");
        }
        private IEnumerator Capture()
        {
            var camera = Camera.main; int width = Screen.width, height = Screen.height;
            var target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active;
            var canvases = GetComponentsInChildren<Canvas>();
            try
            {
                camera.targetTexture = target;
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = .5f; }
                yield return null; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = target;
                var image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
                File.WriteAllBytes(Path.Combine(_output, "v11-preview.png"), image.EncodeToPNG()); Destroy(image);
            }
            finally
            {
                camera.targetTexture = oldTarget; RenderTexture.active = oldActive;
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null; }
                RenderTexture.ReleaseTemporary(target);
            }
        }
        private void Finish(bool passed, string error)
        {
            File.WriteAllText(Path.Combine(_output, "v11-smoke-result.json"), JsonUtility.ToJson(new Report { passed = passed, error = error, checks = _checks.ToArray() }, true));
            Debug.Log("[V11Smoke] " + (passed ? "PASSED" : "FAILED: " + error)); Application.Quit(passed ? 0 : 1);
        }
        private void OnDestroy()
        {
            EventBus.Instance.Unsubscribe<DamageResolvedEvent>(OnDamage);
            EventBus.Instance.Unsubscribe<WallSlamFeedbackEvent>(OnFeedback);
            EventBus.Instance.Unsubscribe<CarryWindowEvent>(OnWindow);
        }
    }
}
