using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Tests
{
    [DefaultExecutionOrder(1000)]
    public sealed class PaperVisualSmokeCheck : MonoBehaviour
    {
        [Serializable] private class Report { public bool passed; public string error; public string[] checks, warnings; public long propertyBlockAllocatedBytes; public int cutoutShadowPixels, rectangleShadowPixels; }
        private readonly List<string> _checks = new(), _warnings = new();
        private string _output; private long _allocated; private int _cutoutPixels, _rectanglePixels;
        private PaperBillboardVisual _probePaper; private AnimalEntity _probeAnimal;
        private Vector3 _renderedPaperPosition, _renderedBodyPosition;
        private void LateUpdate()
        {
            if (!_probePaper || !_probeAnimal) return;
            _renderedPaperPosition = _probePaper.FacingRoot.position; _renderedBodyPosition = _probeAnimal.Body.position;
        }
        private IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs(); int flag = Array.IndexOf(args, "-arenaPaperTest");
            if (flag < 0) yield break;
            _output = flag + 1 < args.Length ? args[flag + 1] : Application.persistentDataPath;
            Directory.CreateDirectory(_output); Application.logMessageReceived += OnLog;
            yield return new WaitForSeconds(.4f); var run = Run();
            while (true)
            {
                bool more;
                try { more = run.MoveNext(); } catch (Exception exception) { Complete(false, exception.ToString()); yield break; }
                if (!more) break; yield return run.Current;
            }
            Complete(true, "");
        }
        private void OnLog(string message, string stack, LogType type)
        { if (type == LogType.Warning || type == LogType.Error || type == LogType.Exception || type == LogType.Assert) _warnings.Add(message); }
        private void Check(bool condition, string message)
        { if (!condition) throw new Exception(message); _checks.Add(message); Debug.Log("[Paper PASS] " + message); }
        private void Freeze()
        {
            GetComponent<ArenaPlayerInput>().enabled = false;
            foreach (var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None)) ai.enabled = false;
            foreach (var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None)) spawner.enabled = false;
            foreach (var animal in ArenaWorld.Instance.Animals) GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand { EntityId = animal.EntityId });
        }
        private static void Stand(AnimalEntity animal, float x, float z)
        {
            animal.Carry.DropAll(); animal.SetCarried(false); animal.Flight.CancelFlight(); animal.SetStatus(EAnimalStatus.Normal, 0); animal.Movement.ResetControl(); animal.Stamina.Restore(3);
            var position = new Vector3(x, animal.StandingHeight, z); animal.Body.position = position; animal.transform.position = position;
            animal.Body.linearVelocity = Vector3.zero; animal.Body.angularVelocity = Vector3.zero; Physics.SyncTransforms();
        }
        private IEnumerator Run()
        {
            Freeze(); var world = ArenaWorld.Instance; var panda = world.LocalPlayer; var rat = world.Animals[1];
            var camera = Camera.main; var cameraRig = camera.GetComponent<ArenaThirdPersonCamera>(); cameraRig.ReadPlayerCameraInput = false;
            var paper = panda.GetComponentInChildren<PaperBillboardVisual>(); var ratPaper = rat.GetComponentInChildren<PaperBillboardVisual>();
            Check(paper && ratPaper && paper.transform.IsChildOf(panda.VisualRig.VisualRoot), "Default player and opponent load paper prefabs under VisualRoot");
            var body = panda.Body; var capsule = panda.GetComponent<CapsuleCollider>(); float mass = body.mass, radius = capsule.radius, height = capsule.height;
            Check(panda.transform.localScale == Vector3.one && paper.GetComponentsInChildren<Collider>().Length == 0 && paper.GetComponentsInChildren<Rigidbody>().Length == 0,
                "Paper hierarchy has no physics components and actor root retains unit scale");
            var standee = paper.Standee; var renderer = standee.Renderer; var mesh = renderer.GetComponent<MeshFilter>().sharedMesh;
            Check(mesh.vertexCount == 4 && Mathf.Abs(mesh.bounds.min.y) < .00001f && renderer.shadowCastingMode == ShadowCastingMode.TwoSided && renderer.receiveShadows,
                "Foot-pivot mesh uses four vertices, two-sided shadow casting and shadow receiving");
            Check(renderer.sharedMaterial.shader.name == "ArenaAnimals/PaperStandee" && renderer.sharedMaterial.FindPass("ShadowCaster") >= 0,
                "Paper uses the custom lit alpha-cutout shader with a real ShadowCaster pass");
            Check(paper.ResolveTexture(EAnimalStatus.Sleep,false,false,0) == paper.SleepTex && paper.ResolveTexture(EAnimalStatus.Crushed,false,false,0) == paper.CrushedTex &&
                paper.ResolveTexture(EAnimalStatus.Thrown,false,false,0) == paper.HurtOrStunTex && paper.ResolveTexture(EAnimalStatus.Fear,false,false,0) == paper.HurtOrStunTex,
                "Sleep, Crushed, Thrown and Fear resolve their authored state textures");
            var sleep = paper.SleepTex; paper.SleepTex = null;
            Check(paper.ResolveTexture(EAnimalStatus.Sleep,false,false,0) == paper.IdleTex, "Missing state texture safely falls back to Idle"); paper.SleepTex = sleep;
            Check(paper.ResolveTexture(EAnimalStatus.Normal,true,false,.13f) == paper.WalkTex && paper.ResolveTexture(EAnimalStatus.Normal,true,false,.01f) == paper.IdleTex,
                "Movement alternates Idle and Walk using WalkFrameRate");
            for (int i=0;i<32;i++) standee.SetAppearance(paper.IdleTex,Color.white,.5f,Color.white);
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i=0;i<1000;i++) standee.SetAppearance(paper.IdleTex,Color.white,.5f,Color.white);
            _allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Check(_allocated == 0, "1000 reused MaterialPropertyBlock texture/tint/flash updates allocate zero managed bytes");
            standee.SetAppearance(paper.IdleTex,Color.white,0,Color.white);
            var renderTest = VerifyDoubleSidedGpu(standee); while (renderTest.MoveNext()) yield return renderTest.Current;

            Stand(panda,0,0); Stand(rat,5,2); panda.SetStatus(EAnimalStatus.Stun, 1);
            var screenRight = Vector3.ProjectOnPlane(camera.transform.right, Vector3.up).normalized;
            panda.Body.rotation = Quaternion.LookRotation(-screenRight); panda.transform.rotation = panda.Body.rotation;
            panda.Body.linearVelocity=-screenRight; panda.Movement.LoseControl(.5f);
            yield return new WaitForSecondsRealtime(.04f);
            Check(Mathf.Abs(paper.FlipAngle) > 1 && Mathf.Abs(paper.FlipAngle) < 179, "Left-facing paper passes through an intermediate 3D angle instead of instantly mirroring");
            yield return new WaitForSecondsRealtime(.16f);
            Check(Mathf.Abs(Mathf.Abs(paper.FlipAngle) - 180) < .1f, "Paper flip reaches its 180-degree endpoint after the configured window");
            panda.Body.rotation = Quaternion.LookRotation(screenRight); panda.transform.rotation = panda.Body.rotation;
            panda.Body.linearVelocity=screenRight; panda.Movement.LoseControl(.5f);
            yield return new WaitForSecondsRealtime(.18f);
            Check(Mathf.Abs(paper.FlipAngle) < .1f, "Returning right smoothly completes the reverse flip");
            Stand(panda,0,0); panda.SetStatus(EAnimalStatus.Sleep, 2);
            yield return new WaitForSecondsRealtime(.35f);
            Check(Quaternion.Angle(paper.PoseRoot.localRotation, Quaternion.Euler(0,0,90)) < 3 && standee.CurrentTexture == (paper.UseModularFace&&paper.BodyTex?paper.BodyTex:paper.SleepTex),
                "Sleep selects its texture and smoothly lies the paper down by 90 degrees");
            Check(renderer.bounds.min.y > -.03f, "Sleeping paper is lifted by its transformed corners to stay above the ground");
            Stand(panda,0,0); panda.SetStatus(EAnimalStatus.Crushed,1);
            yield return null; yield return null;
            Check(Mathf.Abs(paper.PoseRoot.localScale.y - ArenaAnimals.Config.ArenaCombatFeedbackTuning.Current.FlattenY) < .01f && standee.CurrentTexture == (paper.UseModularFace&&paper.BodyTex?paper.BodyTex:paper.CrushedTex),
                "Crushed state immediately uses the tuned pancake height and selects its expression");
            Stand(panda,0,0);
            var damage = new DamageContext(); damage.Reset(rat,panda,0,1,EDamageTag.Physical,Vector3.forward,0); DamagePipeline.Resolve(damage);
            yield return null;
            Check(standee.CurrentFlash > 0 || paper.CurrentRedFlash > 0, "Actual DamagePipeline hit drives the white-to-red property-block flash");
            yield return new WaitForSecondsRealtime(.4f);
            paper.SteppedFPS = true; paper.VisualFPS = 12; panda.Body.linearVelocity = Vector3.right * 3; panda.Movement.LoseControl(1);
            float until = Time.unscaledTime + .5f; int changes = 0; var previous = paper.PoseRoot.localPosition;
            while (Time.unscaledTime < until)
            { yield return null; var current = paper.PoseRoot.localPosition; if ((current-previous).sqrMagnitude > .0000001f) changes++; previous = current; }
            Check(changes >= 3 && changes <= 8, "12 FPS stepping samples the body bounce while simulation continues each frame");
            paper.SteppedFPS = false; Stand(panda,0,0); Stand(rat,5,2);
            paper.EnableProceduralMotion = false; ratPaper.EnableProceduralMotion = false;
            yield return new WaitForSecondsRealtime(.3f); cameraRig.SnapToTarget();
            var shadows = VerifyShadows(paper); while (shadows.MoveNext()) yield return shadows.Current;
            paper.EnableProceduralMotion = true; ratPaper.EnableProceduralMotion = true;

            var chair = ArenaFactory.CreateItem(2001,new Vector3(-5,.6f,0)); var orbit = chair.GetComponent<PaperWeaponOrbit>();
            float itemMass = chair.Body.mass; var itemCollider = chair.GetComponent<BoxCollider>(); var itemSize = itemCollider.size;
            Check(orbit && orbit.ExaggeratedScale == 1.2f && orbit.Standee.Renderer.receiveShadows, "Factory item has an exaggerated paper visual and shadow receiving");
            panda.Carry.Equip(chair); yield return new WaitForSecondsRealtime(.08f);
            Check(panda.transform.Find("WeaponOrbitPivot") && ((orbit.GripPosition(-1)+orbit.GripPosition(1))*.5f).y>panda.VisualRig.HeadTopPosition.y+.06f,
                "Held folded chair lower handles sit over the real crown while its physics item remains independent");
            Check(orbit.EvaluateSwing(.035f) < 0 && orbit.EvaluateSwing(.14f) > 50 && Mathf.Abs(orbit.EvaluateSwing(.3f)) < .001f,
                "Swing curve has reverse windup, fast 160-degree sweep and inertial return");
            Check(panda.Attack.TryAttack(), "Existing attack path accepts the held chair without changes");
            bool trailSeen = false; until = Time.unscaledTime + .31f;
            while (Time.unscaledTime < until) { yield return null; trailSeen |= orbit.Trail.emitting; }
            Check(trailSeen && !orbit.Trail.emitting && chair.Body.mass == itemMass && itemCollider.size == itemSize,
                "Actual attack emits a comic TrailRenderer only during the sweep and leaves item physics settings intact");
            Check(chair is FoldingChairWeapon weapon && weapon.CurrentDurability == 2 && panda.Stamina.CurrentStamina < 2.5f,
                "Paper swing preserves original weapon durability and stamina spending");
            var shot = Capture("paper-arena-preview.png"); while (shot.MoveNext()) yield return shot.Current;
            panda.Stamina.Restore(3); var expectedVelocity = panda.Carry.LaunchVelocity(Vector3.forward);
            Check(panda.Carry.TryThrow(Vector3.forward) && Vector3.Distance(chair.Body.linearVelocity, expectedVelocity) < .001f,
                "Right-click throw keeps exactly the original ballistic launch velocity");
            yield return new WaitForSecondsRealtime(.08f);
            Check(chair.IsFlying && Mathf.Abs(orbit.Standee.transform.eulerAngles.z) > 1, "Flying item spins its paper display while the original Rigidbody remains in flight");
            Destroy(chair.gameObject);

            Stand(panda,0,10); Stand(rat,0,11.4f); rat.SetStatus(EAnimalStatus.Stun,3); float ratHp = rat.CurrentHp;
            bool wall = false; Action<DamageResolvedEvent> onDamage = data => { if(data.TargetId == rat.EntityId && (data.Tags & EDamageTag.WallSlam)!=0) wall=true; };
            EventBus.Instance.Subscribe(onDamage);
            Check(panda.Carry.TryPickup() && panda.Carry.TryThrow(Vector3.forward), "Actual one-second grab and finite-distance throw remain operational");
            until = Time.unscaledTime + 1.5f; while (!wall && Time.unscaledTime < until) yield return null;
            yield return null;
            Check(wall && ratPaper.IsWallPaused && Mathf.Abs(Time.timeScale-1)<.001f && Mathf.Abs(Time.fixedDeltaTime-.02f)<.001f,
                "Real WallSlam freezes only the struck paper; global time and PhysX step remain unchanged");
            // Sample after presentation LateUpdate; before that point child transforms still follow this frame's parent motion.
            _probePaper=ratPaper; _probeAnimal=rat; yield return null;
            var frozen = _renderedPaperPosition; var physical = _renderedBodyPosition;
            yield return new WaitForSecondsRealtime(.045f);
            Check(ratPaper.IsWallPaused && Vector3.Distance(frozen,_renderedPaperPosition)<.001f && Vector3.Distance(physical,_renderedBodyPosition)>.02f,
                "Wall paper stays pinned while its physical animal already rebounds away");
            Check(Mathf.Abs(ratHp-rat.CurrentHp-28)<.01f && rat.HasStatus(EAnimalStatus.Stun), "WallSlam still deals the pipeline's original 28 damage and stun");
            shot = Capture("paper-wall-splat.png"); while (shot.MoveNext()) yield return shot.Current;
            yield return new WaitForSecondsRealtime(.5f);
            Check(!ratPaper.IsWallPaused && Vector3.Distance(ratPaper.FacingRoot.position,ratPaper.transform.position)<.05f,
                "Paper unpins after 0.15 seconds and springs back to its physical actor");
            EventBus.Instance.Unsubscribe(onDamage);
            Check(body == panda.Body && body.mass == mass && capsule.radius == radius && capsule.height == height && panda.transform.localScale == Vector3.one,
                "All paper actions preserve the animal Rigidbody identity, mass, capsule and root scale");
            Check(_warnings.Count == 0, "Paper runtime has no warnings, missing texture errors or shader errors");
        }
        private IEnumerator VerifyDoubleSidedGpu(PaperStandeeRenderer source)
        {
            var go = new GameObject("PaperGPUFixture"); go.transform.position = new Vector3(100,20,0);
            var standee = go.AddComponent<PaperStandeeRenderer>(); standee.PaperMaterial = source.PaperMaterial; standee.QuadMesh = source.QuadMesh;
            standee.Width = standee.Height = 1; standee.Texture = source.Texture; standee.EnsureGeometry(); standee.SetAppearance(source.Texture,Color.white,0,Color.white);
            var cameraGo = new GameObject("PaperGPUCamera"); var cam = cameraGo.AddComponent<Camera>(); cam.enabled=false;
            cameraGo.transform.position = new Vector3(100,20.5f,-3); cam.orthographic=true; cam.orthographicSize=.7f;
            cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=Color.clear;
            var rt=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32); cam.targetTexture=rt;
            yield return null;
            var front = Read(cam); go.transform.rotation = Quaternion.Euler(0,180,0); var back = Read(cam);
            int frontCount=0,backCount=0; foreach(var p in front) if(p.a>128)frontCount++; foreach(var p in back)if(p.a>128)backCount++;
            Check(frontCount>3000 && backCount>3000 && Mathf.Abs(frontCount-backCount)<100,
                "GPU renders the textured paper from both sides with matching silhouette area");
            Check(frontCount < 30000, "GPU alpha cutoff removes transparent corners instead of rendering a solid rectangle");
            cam.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Destroy(cameraGo); Destroy(go);
        }
        private static Color32[] Read(Camera camera)
        {
            var active=RenderTexture.active; camera.Render(); RenderTexture.active=camera.targetTexture;
            var texture=new Texture2D(camera.targetTexture.width,camera.targetTexture.height,TextureFormat.RGBA32,false);
            texture.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0); texture.Apply(); var pixels=texture.GetPixels32(); Destroy(texture); RenderTexture.active=active; return pixels;
        }
        private static int ShadowDifference(Color32[] shadow, Color32[] clear)
        {
            int count=0; for(int i=0;i<shadow.Length;i++) if((int)clear[i].r+clear[i].g+clear[i].b-(int)shadow[i].r-shadow[i].g-shadow[i].b>25)count++; return count;
        }
        private IEnumerator VerifyShadows(PaperBillboardVisual paper)
        {
            // Top-down measurement keeps the visible quad from hiding its own ground shadow.
            var cameraNode = new GameObject("PaperShadowProofCamera"); var camera=cameraNode.AddComponent<Camera>(); camera.enabled=false;
            cameraNode.transform.position=paper.transform.position+Vector3.up*12; cameraNode.transform.rotation=Quaternion.Euler(90,0,0);
            camera.orthographic=true; camera.orthographicSize=3; camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.black;
            var rt=RenderTexture.GetTemporary(640,640,24,RenderTextureFormat.ARGB32); camera.targetTexture=rt;
            yield return null;
            var standee=paper.Standee; var renderer=standee.Renderer;
            var parts=paper.FlipRoot.GetComponentsInChildren<Renderer>(true);var enabledParts=new bool[parts.Length];var shadowModes=new ShadowCastingMode[parts.Length];
            for(int i=0;i<parts.Length;i++){enabledParts[i]=parts[i].enabled;shadowModes[i]=parts[i].shadowCastingMode;}
            var cut=Read(camera);foreach(var part in parts)part.shadowCastingMode=ShadowCastingMode.Off;var clear=Read(camera);_cutoutPixels=ShadowDifference(cut,clear);
            foreach(var part in parts)part.enabled=false;renderer.enabled=true;
            standee.SetAppearance(Texture2D.whiteTexture,Color.white,0,Color.white); renderer.shadowCastingMode=ShadowCastingMode.TwoSided;
            var rectangle=Read(camera); renderer.shadowCastingMode=ShadowCastingMode.Off; var rectangleClear=Read(camera); _rectanglePixels=ShadowDifference(rectangle,rectangleClear);
            standee.SetAppearance(paper.IdleTex,Color.white,0,Color.white);for(int i=0;i<parts.Length;i++){parts[i].enabled=enabledParts[i];parts[i].shadowCastingMode=shadowModes[i];}
            camera.targetTexture=null; RenderTexture.ReleaseTemporary(rt); Destroy(cameraNode);
            Check(_cutoutPixels>40, "GPU shadow-on / shadow-off comparison detects a real paper shadow on the 3D ground");
            Check(_rectanglePixels>_cutoutPixels*1.05f, "Alpha-cutout shadow follows the sticker silhouette and is smaller than an opaque quad shadow");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main; var old=camera.targetTexture; var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32); var canvases=GetComponentsInChildren<Canvas>();
            camera.targetTexture=rt;
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;}
            yield return null; Canvas.ForceUpdateCanvases();
            var pixels=Read(camera); var image=new Texture2D(1440,900,TextureFormat.RGBA32,false);image.SetPixels32(pixels);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}
            camera.targetTexture=old;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error)
        {
            Application.logMessageReceived-=OnLog;
            File.WriteAllText(Path.Combine(_output,"paper-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray(),propertyBlockAllocatedBytes=_allocated,cutoutShadowPixels=_cutoutPixels,rectangleShadowPixels=_rectanglePixels},true));
            Debug.Log("[PaperSmoke] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);
        }
        private void OnDestroy()=>Application.logMessageReceived-=OnLog;
    }
}
