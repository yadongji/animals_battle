using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;

namespace ArenaAnimals.Tests
{
    // Opt-in Windows-player integration checks, including actual ring colliders and throw events.
    public sealed class ArenaCameraSmokeCheck : MonoBehaviour
    {
        [Serializable] private class Report { public bool passed; public string error; public string[] checks, warnings; }
        private readonly List<string> _checks = new(), _warnings = new();
        private string _output;
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs(); int flag = Array.IndexOf(args, "-arenaCameraTest");
            if (flag < 0) yield break;
            _output = flag + 1 < args.Length ? args[flag + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(_output); Application.logMessageReceived += OnLog;
            yield return new WaitForSeconds(.4f);
            var run = Run();
            while (true)
            {
                bool next;
                try { next = run.MoveNext(); }
                catch (Exception exception) { Complete(false, exception.ToString()); yield break; }
                if (!next) break;
                yield return run.Current;
            }
            Complete(true, "");
        }
        private void Check(bool value, string description)
        {
            if (!value) throw new Exception(description);
            _checks.Add(description); Debug.Log("[Camera PASS] " + description);
        }
        private void OnLog(string message, string stack, LogType type)
        {
            if (type == LogType.Warning || type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _warnings.Add(message);
        }
        private void Freeze()
        {
            GetComponent<ArenaPlayerInput>().enabled = false;
            foreach (var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None)) ai.enabled = false;
            foreach (var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None)) spawner.enabled = false;
            foreach (var animal in ArenaWorld.Instance.Animals) GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand { EntityId = animal.EntityId });
        }
        private static void Stand(AnimalEntity animal, float x, float z)
        {
            animal.Carry.DropAll(); animal.Flight.CancelFlight(); animal.SetCarried(false); animal.SetStatus(EAnimalStatus.Normal, 0);
            animal.Movement.ResetControl(); animal.Stamina.Restore(3);
            var position = new Vector3(x, animal.StandingHeight, z); animal.Body.position = position; animal.transform.position = position;
            animal.Body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
        }
        private IEnumerator Run()
        {
            Freeze();
            var world = ArenaWorld.Instance; var panda = world.LocalPlayer; var rat = world.Animals[1];
            var camera = Camera.main; var rig = camera.GetComponent<ArenaThirdPersonCamera>();
            rig.ReadPlayerCameraInput = false;
            Stand(panda, 0, 0); Stand(rat, 5, 2);
            Check(rig && rig.enabled && !camera.orthographic && rig.Mode == EArenaCameraMode.FreeOrbitThirdPerson,
                "Main Camera starts with the default perspective FreeOrbitThirdPerson component");
            Check(rig.LowAngleFollow.Pitch == 32 && rig.LowAngleFollow.Distance == 11 && rig.LowAngleFollow.LookAtHeight == 1.4f && rig.LowAngleFollow.FOV == 55,
                "Low-angle defaults are 32 degrees / 11m / upper-body 1.4m / FOV 55");
            Check(rig.FreeOrbitThirdPerson.Pitch == 25 && rig.FreeOrbitThirdPerson.Distance == 9.5f,
                "Free-orbit profile independently starts at 25 degrees / 9.5m");
            rig.SnapToTarget();
            Check(Mathf.Abs(rig.LookAnchor.y - 1.4f) < .01f && rig.WantsLockedCursor(true, true, false),
                "Look-at height is measured from feet; default orbit locks the mouse during focused combat");
            rig.Mode=EArenaCameraMode.LowAngleFollow;yield return null;rig.SnapToTarget();
            var body = panda.Body; var collider = panda.GetComponent<CapsuleCollider>();
            float mass = body.mass, height = collider.height; Vector3 scale = panda.transform.localScale;
            var capture = Capture("camera-low-angle.png"); while (capture.MoveNext()) yield return capture.Current;

            rig.Mode = EArenaCameraMode.FreeOrbitThirdPerson; yield return null;
            rig.ApplyOrbitDelta(new Vector2(90 / rig.MouseSensitivity, 10000));
            Check(Mathf.Abs(rig.FreeOrbitThirdPerson.Pitch - 10) < .01f && rig.MapMovement(Vector2.up).x > .99f && Vector3.Dot(rig.PlanarForward, Vector3.right) > .99f,
                "90-degree mouse yaw maps W and throw heading to camera right; pitch clamps at 10 degrees");
            rig.ApplyOrbitDelta(new Vector2(0, -10000));
            Check(rig.FreeOrbitThirdPerson.Pitch == 50, "Orbit upward pitch clamps at 50 degrees");
            Check(rig.WantsLockedCursor(true, true, false) && !rig.WantsLockedCursor(true, true, true) &&
                !rig.WantsLockedCursor(false, true, false) && !rig.WantsLockedCursor(true, false, false),
                "Orbit cursor locks only during focused combat with no popup");
            rig.FreeOrbitThirdPerson.Pitch = 22; rig.SnapToTarget();
            capture = Capture("camera-free-orbit.png"); while (capture.MoveNext()) yield return capture.Current;

            var first = new GameObject("Draft popup test").AddComponent<UIPanelBase>(); first.Layer = EUILayer.Popup; first.OnOpen();
            var second = new GameObject("Emote popup test").AddComponent<ArenaCameraUiFocus>();
            Check(ArenaCameraUiFocus.IsAnyOpen && !rig.GameplayInputAllowed, "Draft and emote popup containers release orbit and block gameplay input");
            first.OnClose();
            Check(ArenaCameraUiFocus.IsAnyOpen, "Closing one of two popups does not prematurely restore mouse capture");
            second.gameObject.SetActive(false);
            Check(!ArenaCameraUiFocus.IsAnyOpen, "Closing the final popup restores camera cursor policy");
            Destroy(first.gameObject); Destroy(second.gameObject);

            // Real input -> network boundary: opening UI must clear the previously cached W movement.
            rig.Mode = EArenaCameraMode.LowAngleFollow; yield return null;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            PlayerInputCommand received = default;
            Action<PlayerInputCommand> listener = command => { if (command.EntityId == panda.EntityId) received = command; };
            GameEntry.Instance.NetService.OnHostReceiveInput += listener;
            GetComponent<ArenaPlayerInput>().enabled = true;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            yield return null; yield return null;
            Check(received.MoveAxis.y > .99f, "Low-angle W input still reaches the existing host movement command");
            ArenaCameraUiFocus.SetFocus(1234567, true); yield return null; yield return null;
            Check(received.MoveAxis == Vector2.zero && !received.AttackPressed && !received.InteractPressed && !received.InteractOrThrowHeld && !received.InteractOrThrowReleased,
                "Opening UI sends a neutral command instead of leaving movement or throws latched");
            ArenaCameraUiFocus.SetFocus(1234567, false);
            GetComponent<ArenaPlayerInput>().enabled = false; InputSystem.RemoveDevice(keyboard);
            GameEntry.Instance.NetService.OnHostReceiveInput -= listener;
            Freeze(); Stand(panda, 0, 0);

            // Full 360-degree sweep at two distances using the real ring, not a mock wall.
            rig.FadeArenaWallInsteadOfZoom=false; // The legacy collision/zoom option remains explicitly covered.
            bool clear = true, retracts = false, outside = false;
            foreach (float z in new[] { -9f, -12.7f })
            {
                Stand(panda, 0, z);
                for (int yaw = 0; yaw < 360; yaw += 5)
                {
                    rig.LowAngleYaw = yaw; rig.SnapToTarget();
                    clear &= !Physics.Linecast(rig.LookAnchor, camera.transform.position, rig.ObstructionMask, QueryTriggerInteraction.Ignore);
                    outside |= Physics.CheckSphere(camera.transform.position, rig.CollisionRadius * .95f, rig.ObstructionMask, QueryTriggerInteraction.Ignore);
                    retracts |= rig.IsOccluded;
                }
            }
            Check(retracts && clear && !outside, "144 ring-edge poses retract the camera with clear target sightlines and no sphere penetration");
            rig.LowAngleYaw = 0; Stand(panda, 0, -11); rig.SnapToTarget();
            capture = Capture("camera-wall-occlusion.png"); while (capture.MoveNext()) yield return capture.Current;
            Stand(panda, 0, 0); yield return new WaitForSecondsRealtime(1.2f);
            Check(!rig.IsOccluded && Vector3.Distance(camera.transform.position, rig.LookAnchor) > 10,
                "Camera smoothly restores the requested distance after leaving a wall");
            rig.LowAngleFollow.Pitch = 40; rig.LowAngleFollow.Distance = 7; rig.LowAngleFollow.LookAtHeight = 1.8f; rig.LowAngleFollow.FOV = 65;
            yield return new WaitForSecondsRealtime(.6f);
            Check(Mathf.Abs(camera.fieldOfView - 65) < .1f && Mathf.Abs(rig.LookAnchor.y - 1.8f) < .02f && Mathf.Abs(camera.transform.eulerAngles.x - 40) < .5f,
                "Live pitch, distance, height and FOV changes take effect without restarting");
            rig.LowAngleFollow.Pitch = 32; rig.LowAngleFollow.Distance = 11; rig.LowAngleFollow.LookAtHeight = 1.4f; rig.LowAngleFollow.FOV = 55;
            Stand(panda, 0, 0); Stand(rat, 0, 1.4f); rat.SetStatus(EAnimalStatus.Stun, 3);
            Check(panda.Carry.TryPickup() && rig.IsHoldingOpponent, "Actual opponent grab event starts camera hold tension");
            yield return new WaitForSecondsRealtime(.3f);
            Check(camera.fieldOfView < 50.5f && panda.Carry.CarriedOpponent, "FOV converges from 55 to 50 inside the one-second hold window");
            yield return new WaitForSecondsRealtime(.9f);
            Check(!panda.Carry.CarriedOpponent && !rig.IsHoldingOpponent && camera.fieldOfView > 53,
                "Automatic hold timeout releases the opponent and restores normal FOV");

            Stand(panda, 0, 10); Stand(rat, 0, 11.4f); rat.SetStatus(EAnimalStatus.Stun, 3);
            bool thrown = false, slammed = false, shook = false, hitStopped = false;
            Action<OpponentThrownEvent> onThrow = data => { thrown = data.ThrowerId == panda.EntityId && data.TargetId == rat.EntityId && data.Velocity.z > 0; };
            Action<DamageResolvedEvent> onDamage = data => { if ((data.Tags & EDamageTag.WallSlam) != 0) { slammed = data.AttackerId == panda.EntityId; shook = rig.IsShaking; } };
            Action<WallSlamFeedbackEvent> onFeedback = data => {
                var paper = rat.GetComponentInChildren<PaperBillboardVisual>();
                hitStopped |= Mathf.Abs(Time.timeScale-1)<.001f&&(!paper||paper.IsWallPaused);
            };
            EventBus.Instance.Subscribe(onThrow); EventBus.Instance.Subscribe(onDamage); EventBus.Instance.Subscribe(onFeedback);
            Check(panda.Carry.TryPickup() && panda.Carry.TryThrow(Vector3.forward) && thrown && !rig.IsHoldingOpponent,
                "Actual throw publishes launch data and immediately clears camera hold tension");
            yield return new WaitForSecondsRealtime(1.2f);
            Check(slammed && shook && hitStopped, "Real wall contact resolves damage, camera shake and paper-local pause with unchanged global time");
            Check(!rig.IsShaking && Mathf.Abs(Time.timeScale - 1) < .001f && Mathf.Abs(Time.fixedDeltaTime - .02f) < .001f,
                "Short camera shake and local hitstop restore completely");
            EventBus.Instance.Unsubscribe(onThrow); EventBus.Instance.Unsubscribe(onDamage); EventBus.Instance.Unsubscribe(onFeedback);
            Check(panda.Body == body && body.mass == mass && collider.height == height && panda.transform.localScale == scale,
                "Camera modes and impacts preserve actor Rigidbody, collider, mass and root scale");
            var oldTarget = rig.Target;
            world.StartRound(1003, 1); Freeze(); yield return null;
            Check(rig.Target == world.LocalPlayer.transform && rig.Target != oldTarget && !rig.IsHoldingOpponent,
                "Restart and character replacement automatically rebind the new local player");
            Check(_warnings.Count == 0, "Camera integration produces no runtime warnings or errors");
        }
        private IEnumerator Capture(string fileName)
        {
            var camera = Camera.main; int width = Screen.width, height = Screen.height;
            var texture = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            var oldTarget = camera.targetTexture; var oldActive = RenderTexture.active; var canvases = GetComponentsInChildren<Canvas>();
            try
            {
                camera.targetTexture = texture;
                foreach (var canvas in canvases) { canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = .5f; }
                yield return null; Canvas.ForceUpdateCanvases(); camera.Render(); RenderTexture.active = texture;
                var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
                picture.ReadPixels(new Rect(0, 0, width, height), 0, 0); picture.Apply();
                File.WriteAllBytes(Path.Combine(_output, fileName), picture.EncodeToPNG()); Destroy(picture);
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
            File.WriteAllText(Path.Combine(_output, "camera-runtime-result.json"), JsonUtility.ToJson(new Report { passed = passed, error = error, checks = _checks.ToArray(), warnings = _warnings.ToArray() }, true));
            Debug.Log("[CameraSmoke] " + (passed ? "PASSED" : "FAILED: " + error)); Application.Quit(passed ? 0 : 1);
        }
        private void OnDestroy() => Application.logMessageReceived -= OnLog;
    }
}
