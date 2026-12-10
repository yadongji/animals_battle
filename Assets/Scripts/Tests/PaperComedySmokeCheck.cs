using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Tests
{
    [DefaultExecutionOrder(1000)]
    public sealed class PaperComedySmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;public int customFaceFrontPixels,customFaceBackPixels;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private int _greenFront,_greenBack;
        private AnimalEntity _walkProbe;private double _speedIntegral;
        private void LateUpdate()
        {
            if(!_walkProbe||!_walkProbe.CanAct||!_walkProbe.Movement.IsGrounded)return;
            float speed=Vector3.ProjectOnPlane(_walkProbe.Body.linearVelocity,Vector3.up).magnitude;
            if(speed>.3f)_speedIntegral+=speed*Time.unscaledDeltaTime;
        }
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaComedyTest");if(index<0)yield break;
            _output=index+1<args.Length?args[index+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            yield return new WaitForSeconds(.4f);var run=Run();
            while(true){bool more;try{more=run.MoveNext();}catch(Exception exception){Complete(false,exception.ToString());yield break;}if(!more)break;yield return run.Current;}
            Complete(true,"");
        }
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[Comedy PASS] "+message);}
        private void Freeze()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;
            foreach(var animal in ArenaWorld.Instance.Animals)Send(animal,Vector2.zero);
        }
        private static void Send(AnimalEntity animal,Vector2 move)=>GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand{EntityId=animal.EntityId,MoveAxis=move,AimDirection=Vector3.forward});
        private static void Stand(AnimalEntity animal,float x,float z)
        {
            Send(animal,Vector2.zero);animal.Carry.DropAll();animal.SetCarried(false);animal.Flight.CancelFlight();animal.SetStatus(EAnimalStatus.Normal,0);animal.Movement.ResetControl();animal.Movement.SetInput(Vector2.zero,Vector3.forward);animal.Stamina.Restore(3);animal.SpecialGauge=0;
            var position=new Vector3(x,animal.StandingHeight,z);animal.Body.position=position;animal.transform.position=position;animal.Body.linearVelocity=Vector3.zero;animal.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();
        }
        private IEnumerator Run()
        {
            Freeze();var world=ArenaWorld.Instance;var panda=world.LocalPlayer;var rat=world.Animals[1];var camera=Camera.main;
            var cameraRig=camera.GetComponent<ArenaThirdPersonCamera>();cameraRig.ReadPlayerCameraInput=false;
            var paper=panda.GetComponentInChildren<PaperBillboardVisual>();var ratPaper=rat.GetComponentInChildren<PaperBillboardVisual>();
            Stand(panda,0,0);Stand(rat,7,4);yield return new WaitForSecondsRealtime(.2f);
            Check(paper.UseModularFace&&paper.BodyTex&&paper.FaceExpressions&&paper.FaceLayer&&paper.Standee.Renderer.name=="BodyQuad",
                "Default actor separates its authored body image and modular face layer");
            Check(paper.FaceLayer.Front.transform.IsChildOf(paper.FlipRoot)&&paper.FaceLayer.Back.transform.IsChildOf(paper.FlipRoot)&&
                Mathf.Abs(paper.FaceLayer.Front.transform.localPosition.z-paper.FaceOffset.z)<.001f&&Mathf.Abs(paper.FaceLayer.Back.transform.localPosition.z+paper.FaceOffset.z)<.001f,
                "Front and reverse face patches share the layered or legacy body's flip/pose with their configured depth separation");
            Check(panda.Movement.Profile.EnableHeavyTurnDrift&&!rat.Movement.Profile.EnableHeavyTurnDrift,
                "Panda enables heavy turn inertia while the light rat profile stays agile");
            var originalNormal=paper.FaceExpressions.Normal;var panic=paper.FaceExpressions.DriftPanic;paper.FaceExpressions.DriftPanic=null;
            Check(paper.FaceExpressions.Resolve(EFaceExpression.DriftPanic)==originalNormal,"Missing face expression safely falls back to Normal");paper.FaceExpressions.DriftPanic=panic;

            int transitions=paper.FlipTransitions;paper.FaceScreenDirection(-.25f);paper.FaceScreenDirection(.24f);
            Check(paper.FlipTransitions==transitions,"Flip requires horizontal speed strictly greater than the 0.25 dead zone");
            paper.FaceScreenDirection(-.26f);for(int i=0;i<20;i++)paper.FaceScreenDirection((i&1)==0?.5f:-.5f);
            Check(paper.FlipTransitions==transitions+1,"Rapid direction chatter cannot restart a flip inside its 0.15s cooldown");
            yield return new WaitForSecondsRealtime(.17f);paper.FaceScreenDirection(.26f);yield return new WaitForSecondsRealtime(.14f);
            Check(paper.FlipTransitions==transitions+2&&Mathf.Abs(paper.FlipAngle)<.1f,"A stable reverse direction flips normally after the cooldown");

            Stand(panda,0,0);panda.Movement.LoseControl(1);panda.Body.linearVelocity=Vector3.right*2;
            _walkProbe=panda;_speedIntegral=0;float phase=paper.WalkPhase;yield return new WaitForSecondsRealtime(.25f);float slow=paper.WalkPhase-phase;double slowDistance=_speedIntegral;
            panda.Body.linearVelocity=Vector3.right*4;phase=paper.WalkPhase;_speedIntegral=0;yield return new WaitForSecondsRealtime(.25f);float fast=paper.WalkPhase-phase;double fastDistance=_speedIntegral;_walkProbe=null;
            double expected=paper.BounceFreq*ArenaAnimals.Config.AnimalComedyMotionTuning.Current.Find(panda.AnimalConfigId).Frequency*Mathf.PI*2/panda.MoveSpeed;
            Check(slowDistance>0&&fastDistance>0&&Math.Abs(slow/slowDistance-expected)<expected*.05&&Math.Abs(fast/fastDistance-expected)<expected*.05,
                "Walk phase is linear in measured horizontal speed at two speeds, including actual friction");
            Stand(panda,0,0);Send(panda,Vector2.up);float until=Time.unscaledTime+1.2f;float minHop=1,minFoot=1,minScale=1;int steps=paper.Effects.StepBursts,maxDust=0;
            while(Time.unscaledTime<until){yield return null;minHop=Mathf.Min(minHop,paper.CurrentHop);minFoot=Mathf.Min(minFoot,paper.Standee.Renderer.bounds.min.y);minScale=Mathf.Min(minScale,paper.PoseRoot.localScale.y);maxDust=Mathf.Max(maxDust,paper.Effects.DustParticleCount);}
            Check(minHop>=0&&minFoot>-.035f,"Walking bounce stays nonnegative and the transformed body feet stay above the floor");
            Check(paper.Effects.StepBursts>steps&&maxDust>0&&minScale<.95f,"Gait valleys emit dust and visibly squash toward Y=0.92");
            Send(panda,Vector2.zero);yield return new WaitForSecondsRealtime(.55f);
            Check(paper.CurrentHop<.005f&&Quaternion.Angle(paper.PoseRoot.localRotation,Quaternion.identity)<2&&Mathf.Abs(paper.PoseRoot.localScale.y-1)<.02f,
                "Movement below 0.3 smoothly returns the paper to a planted neutral pose");
            Stand(panda,-3,0);Stand(rat,3,0);panda.Body.linearVelocity=rat.Body.linearVelocity=Vector3.forward*6;
            yield return new WaitForSecondsRealtime(.12f);
            Check(Vector3.ProjectOnPlane(rat.Body.linearVelocity,Vector3.up).magnitude<.25f&&Vector3.ProjectOnPlane(panda.Body.linearVelocity,Vector3.up).magnitude>.5f,
                "Light animal stops decisively while the heavy profile retains a short braking inertia");

            Stand(panda,0,0);Stand(rat,7,4);panda.Body.linearVelocity=Vector3.forward*(panda.MoveSpeed*.95f);Send(panda,Vector2.down);
            yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();yield return null;
            Check(panda.Movement.IsHeavyDrifting&&panda.Body.linearVelocity.z>0,"High-speed 180-degree input reversal starts forward inertia despite backward input");
            yield return new WaitForSecondsRealtime(.08f);
            Check(paper.FaceLayer.CurrentExpression==EFaceExpression.DriftPanic&&paper.Effects.DriftSmokeActive&&paper.Effects.DustParticleCount>0,
                "Heavy drift drives the panic face and continuous white smoke");
            Check(Quaternion.Angle(paper.PoseRoot.localRotation,Quaternion.identity)>10,"Heavy drift visibly leans the body toward its 25-degree target");
            var capture=Capture("comedy-panda-drift.png");while(capture.MoveNext())yield return capture.Current;
            yield return new WaitForSecondsRealtime(.35f);Check(!panda.Movement.IsHeavyDrifting,"Forced drift expires after its configured 0.35-second interval");
            Stand(rat,7,4);rat.Body.linearVelocity=Vector3.forward*rat.MoveSpeed;Send(rat,Vector2.down);
            yield return new WaitForSecondsRealtime(.2f);
            Check(!rat.Movement.IsHeavyDrifting&&rat.Body.linearVelocity.z<0&&!ratPaper.Effects.DriftSmokeActive,"Light rat reverses direction without heavy drift or drift smoke");
            Stand(panda,0,0);Stand(rat,7,4);yield return new WaitForSecondsRealtime(.4f);

            panda.SetStatus(EAnimalStatus.Sleep,.7f);yield return null;yield return null;
            Check(paper.FaceLayer.CurrentExpression==EFaceExpression.Sleep&&paper.FaceLayer.CurrentTexture==paper.FaceExpressions.Sleep,"Sleep selects the separate drooling face");
            Stand(panda,0,0);Stand(rat,0,1.4f);rat.SetStatus(EAnimalStatus.Stun,3);
            Check(panda.Carry.TryPickup(),"Existing carry path can lift a stunned opponent with the modular model");yield return null;yield return null;
            Check(paper.FaceLayer.CurrentExpression==EFaceExpression.AttackOrSmug&&ratPaper.FaceLayer.CurrentExpression==EFaceExpression.ScaredOrLifted,
                "Holding and being held independently select smug and scared faces");
            panda.Carry.ReleaseOpponent();Stand(panda,0,0);Stand(rat,7,4);yield return new WaitForSecondsRealtime(.4f);

            string customPath=Path.Combine(_output,"custom-face.png");var custom=new Texture2D(64,64,TextureFormat.RGBA32,false);var pixels=new Color32[4096];
            for(int i=0;i<pixels.Length;i++)pixels[i]=new Color(.08f,.9f,.14f,1);custom.SetPixels32(pixels);custom.Apply();File.WriteAllBytes(customPath,custom.EncodeToPNG());Destroy(custom);
            Check(paper.LoadCustomFaceTexture(customPath)&&paper.FaceLayer.CustomTexture.width==64,"Runtime LoadCustomFaceTexture decodes an actual external PNG");
            Check(!paper.LoadCustomFaceTexture(Path.Combine(_output,"missing.png"))&&paper.FaceLayer.CustomTexture,"Failed PNG load keeps the previous custom face intact");
            paper.FaceScreenDirection(1);yield return new WaitForSecondsRealtime(.2f);
            capture=Capture("comedy-custom-face-front.png");while(capture.MoveNext())yield return capture.Current;_greenFront=_lastGreen;
            paper.FaceScreenDirection(-1);yield return new WaitForSecondsRealtime(.2f);
            capture=Capture("comedy-custom-face-back.png");while(capture.MoveNext())yield return capture.Current;_greenBack=_lastGreen;
            Check(_greenFront>30&&_greenBack>30,"GPU capture sees the custom green face from both flip endpoints instead of hiding it behind the body");
            var oldCustom=paper.FaceLayer.CustomTexture;Check(paper.LoadCustomFaceTexture(customPath),"Loading a second custom PNG succeeds");yield return null;
            Check(!oldCustom&&paper.FaceExpressions.Normal==originalNormal,"Replacing a custom face releases the owned texture and leaves the expression asset untouched");
            paper.FaceLayer.ClearCustomFace();yield return null;yield return null;
            Check(paper.FaceLayer.CurrentTexture==originalNormal,"Clearing a custom face returns to the authored Normal expression");

            Stand(panda,0,-1);Stand(rat,7,4);yield return new WaitForSecondsRealtime(.2f);
            var banana=(BananaPeelItem)ArenaFactory.CreateItem(2101,new Vector3(0,.25f,1.2f));until=Time.unscaledTime+1;
            while(banana&&!banana.IsArmed&&Time.unscaledTime<until)yield return null;
            Check(banana&&banana.IsArmed,"Banana test uses a trap armed by actual floor contact");
            float fallAt=-1,fallDuration=0,hp=panda.CurrentHp;int falls=0,pipelineEvents=0;int impactCount=paper.Effects.ImpactBursts;
            Action<PandaBananaFallEvent> onFall=data=>{if(data.EntityId==panda.EntityId){fallAt=Time.unscaledTime;fallDuration=data.Duration;falls++;}};
            Action<DamageResolvedEvent> onDamage=data=>{if(data.TargetId==panda.EntityId)pipelineEvents++;};EventBus.Instance.Subscribe(onFall);EventBus.Instance.Subscribe(onDamage);
            panda.Body.linearVelocity=Vector3.forward*4;Send(panda,Vector2.up);until=Time.unscaledTime+1.5f;
            while(fallAt<0&&Time.unscaledTime<until)yield return null;
            Check(fallAt>=0&&falls==1&&pipelineEvents==1&&panda.HasStatus(EAnimalStatus.Stun)&&Mathf.Abs(fallDuration-1)<.001f&&!banana,
                "Panda banana collision consumes one trap and applies the configured one-second stun through DamagePipeline");
            Check(!panda.HasStatus(EAnimalStatus.Slipping)&&Mathf.Abs(panda.CurrentHp-hp)<.001f,"Panda uses its comic fall instead of the light-animal slip and takes no added HP damage");
            while(Time.unscaledTime-fallAt<.075f)yield return null;
            Check(paper.IsBananaPerforming&&paper.CurrentHop>.1f&&paper.FaceLayer.CurrentExpression==EFaceExpression.ScaredOrLifted,
                "Banana beat one hops upward and selects the scared face");
            capture=Capture("comedy-banana-beat1.png");while(capture.MoveNext())yield return capture.Current;
            while(Time.unscaledTime-fallAt<.3f)yield return null;
            Check(paper.Effects.ImpactBursts==impactCount+1&&paper.Effects.StarsVisible&&paper.FaceLayer.CurrentExpression==EFaceExpression.StunOrHurt&&cameraRig.IsShaking,
                "Banana landing emits one dust ring, changes to the hurt face, orbits stun stars and gives a short camera shake");
            capture=Capture("comedy-banana-beat2.png");while(capture.MoveNext())yield return capture.Current;
            while(Time.unscaledTime-fallAt<.7f)yield return null;
            Check(panda.HasStatus(EAnimalStatus.Stun)&&paper.IsBananaPerforming&&Mathf.Abs(Mathf.Abs(Mathf.DeltaAngle(0,paper.PoseRoot.localEulerAngles.z))-100)<2,
                "Banana beat three remains face-up at about 100 degrees during the stun window");
            capture=Capture("comedy-banana-beat3.png");while(capture.MoveNext())yield return capture.Current;
            while(Time.unscaledTime-fallAt<1.1f)yield return null;
            Send(panda,Vector2.zero);
            Check(!panda.HasStatus(EAnimalStatus.Stun)&&!paper.IsBananaPerforming&&!paper.Effects.StarsVisible&&panda.CanAct,
                "After one second the panda leaves stun and the fall/stars finish without a stuck control state");
            Check(Mathf.Abs(Time.timeScale-1)<.001f&&Mathf.Abs(Time.fixedDeltaTime-.02f)<.001f,"Comedy fall and landing never change global simulation time");
            EventBus.Instance.Unsubscribe(onFall);EventBus.Instance.Unsubscribe(onDamage);

            var props=FindObjectsByType<PaperSceneProp>(FindObjectsSortMode.None);bool scenery=props.Length>=8;
            foreach(var prop in props)scenery&=prop.GetComponentsInChildren<Collider>().Length==0&&prop.GetComponentsInChildren<Rigidbody>().Length==0&&prop.Standee.Renderer.receiveShadows;
            Check(scenery,"Storybook decorations stand outside the arena with lit paper and no gameplay colliders");
            var style=FindFirstObjectByType<PaperArenaSurfaceStyle>();var block=new MaterialPropertyBlock();style.GroundRenderer.GetPropertyBlock(block);
            Check(style.GroundTexture&&style.WallTexture&&block.GetTexture(Shader.PropertyToID("_MainTex"))==style.GroundTexture,
                "Ground and wall artwork are Inspector textures applied through renderer property blocks");
            Check(panda.transform.localScale==Vector3.one&&panda.GetComponent<CapsuleCollider>().height==1.7f&&rat.transform.localScale==Vector3.one,
                "Comedy poses and face replacement preserve the unit physics roots and original capsule dimensions");
            Check(_warnings.Count==0,"Comedy runtime produces no warnings or errors");
        }
        private int _lastGreen;
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();
            camera.targetTexture=rt;foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);
            picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();_lastGreen=0;
            foreach(var pixel in picture.GetPixels32())if(pixel.g>100&&pixel.g>pixel.r*1.8f&&pixel.g>pixel.b*1.8f)_lastGreen++;
            File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}
            camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error)
        {
            Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"comedy-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray(),customFaceFrontPixels=_greenFront,customFaceBackPixels=_greenBack},true));
            Debug.Log("[ComedySmoke] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);
        }
        private void OnDestroy()=>Application.logMessageReceived-=OnLog;
    }
}
