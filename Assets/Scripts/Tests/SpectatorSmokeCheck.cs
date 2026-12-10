using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;

namespace ArenaAnimals.Tests
{
    [DefaultExecutionOrder(1400)]
    public sealed class SpectatorSmokeCheck : MonoBehaviour
    {
        [Serializable] private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();
        private string _output;private Keyboard _keyboard;private Mouse _mouse;private int _emotes,_inputs;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaSpectatorTest");if(flag<0)yield break;
            _output=flag+1<args.Length?args[flag+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            EventBus.Instance.Subscribe<AnimalEmoteEvent>(OnEmote);yield return new WaitForSeconds(.4f);
            var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private void OnLog(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private void OnEmote(AnimalEmoteEvent e){if(e.EntityId==1)_emotes++;}
        private void OnInput(PlayerInputCommand e){if(e.EntityId==1)_inputs++;}
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[Spectator PASS] "+text);}
        private void DisableAI()
        {
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            GetComponent<ArenaPlayerInput>().enabled=false;ArenaWorld.Instance.ClearInputs();
            foreach(var a in ArenaWorld.Instance.Animals){ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);a.SpecialGauge=0;}
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString("require('GameMode.ArenaAirdrops').next=100000","SpectatorSmoke");
#endif
        }
        private static void Stand(AnimalEntity a,Vector3 p)
        {
            a.Carry.DropAll();a.Flight.CancelFlight();a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);
            p.y=a.StandingHeight;a.Body.position=p;a.transform.position=p;a.Body.linearVelocity=Vector3.zero;a.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();
        }
        private IEnumerator Press(Key key)
        {InputSystem.QueueStateEvent(_keyboard,new KeyboardState(key));yield return null;yield return null;InputSystem.QueueStateEvent(_keyboard,new KeyboardState());yield return null;yield return null;}
        private IEnumerator Click(ushort button)
        {
            var p=new Vector2(Screen.width*.7f,Screen.height*.6f);
            // Probe a genuine empty viewport point; HUD layouts may move as new panels are added.
            var system=UnityEngine.EventSystems.EventSystem.current;
            if(system){var pointer=new UnityEngine.EventSystems.PointerEventData(system);var hits=new List<UnityEngine.EventSystems.RaycastResult>(32);bool found=false;for(int y=0;y<5&&!found;y++)for(int x=0;x<5&&!found;x++){var point=new Vector2(Screen.width*(.3f+x*.1f),Screen.height*(.3f+y*.1f));pointer.position=point;hits.Clear();system.RaycastAll(pointer,hits);bool overUi=false;foreach(var hit in hits)if(hit.module is UnityEngine.UI.GraphicRaycaster)overUi=true;if(!overUi){p=point;found=true;}}Check(found,"Mouse input fixture finds a real viewport point clear of the current HUD");}
            InputSystem.QueueStateEvent(_mouse,new MouseState{position=p});yield return null;yield return null;
            InputSystem.QueueStateEvent(_mouse,new MouseState{position=p,buttons=button});yield return null;yield return null;
            InputSystem.QueueStateEvent(_mouse,new MouseState{position=p});yield return null;yield return null;
        }
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;var match=GameEntry.Instance.Match;XLuaManager.Instance.AutoConfirmDraft();DisableAI();
            var spectator=SpectatorController.Instance;var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();camera.ReadPlayerCameraInput=false;
            var hud=GetComponent<ArenaHudView>();var bench=RestBench.Instance;
            Check(XLuaManager.Instance.IsLuaActive&&world.InCombat&&world.Animals.Count==5,"Native xLua starts the existing five-player three-round session");
            Check(!spectator.IsSpectating&&!hud.SpectatorVisible,"Living local player keeps the normal HUD and combat camera");
            Check(!match.TrySkipSpectatorRound(),"A living player cannot skip the round");
            Check(bench&&bench.Seats.Length==5&&bench.OccupiedCount==0,"Rest bench starts with five independent empty anchors");
            bool outside=true,names=true;for(int i=0;i<5;i++){outside&=Vector3.ProjectOnPlane(bench.Seats[i].position,Vector3.up).magnitude>world.Map.disc_radius+1;names&=bench.Seats[i].name=="BenchSeat_"+i;}
            Check(outside&&names,"BenchSeat_0 through BenchSeat_4 stay outside the original ring");
            bool sceneryClear=true;foreach(var prop in FindObjectsByType<PaperSceneProp>(FindObjectsSortMode.None))if(prop.name.StartsWith("StorybookProp_"))
            {var p=bench.transform.InverseTransformPoint(prop.transform.position);sceneryClear&=Mathf.Abs(p.x)>7||Mathf.Abs(p.z)>3;}
            Check(sceneryClear,"Built-in paper trees and decorations do not intersect the audience platform");
            for(int i=0;i<5;i++)Stand(world.Animals[i],new Vector3(-6+i*3,0,3));
            var local=world.LocalPlayer;Stand(local,new Vector3(0,0,-2));camera.SnapToTarget();yield return null;
            var visible=Camera.main.WorldToViewportPoint(bench.transform.position+Vector3.up*2.2f);
            Check(visible.z>0&&visible.x>0&&visible.x<1&&visible.y>0&&visible.y<1,"Low-angle follow can see the elevated rest bench corner");
            var chair=ArenaFactory.CreateItem(2001,local.transform.position);local.EquipItem(chair);
            Check(ReferenceEquals(local.HeldItem,chair),"Fixture uses a real held folding chair before elimination");
            float timescale=Time.timeScale,step=Time.fixedDeltaTime;
            var hit=new DamageContext();hit.Reset(world.Animals[1],local,0,10000,EDamageTag.Physical,Vector3.forward,3);hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);
            yield return null;yield return null;
            Check(!local.IsAlive&&local.CurrentHp==0&&local.IsRestingSpectator,"Lethal pipeline damage changes the player to eliminated bench state");
            Check(local.Body.isKinematic&&!local.Body.useGravity&&!local.Body.detectCollisions,"Bench spectator has no Rigidbody motion or collision response");
            bool collidersOff=true;foreach(var c in local.GetComponentsInChildren<Collider>(true))collidersOff&=!c.enabled;
            Check(collidersOff&&!local.CanAct&&!local.CanBeLifted,"Eliminated spectator cannot collide, attack or be lifted");
            Check(local.HeldItem==null&&chair&&chair.IsAvailable&&!chair.Body.isKinematic,"Held weapon drops physically inside the arena before seating");
            Check(chair.transform.position.magnitude<world.Map.disc_radius,"Dropped weapon is not teleported to the audience bench");
            var seat=bench.Seats[local.RestSeatIndex];
            Check(Vector3.Distance(local.Body.position,seat.position+Vector3.up*local.StandingHeight)<.02f,"Eliminated animal occupies its fixed seat at the proper foot height");
            Check(Vector3.Dot(local.transform.forward,Vector3.ProjectOnPlane(-local.transform.position,Vector3.up).normalized)>.99f,"Seated physical root faces the arena centre");
            Check(bench.OccupiedCount==1&&match.Ranks[1]==5&&world.InCombat,"Local-first elimination records fifth place and leaves four AI fighting");
            var ignored=new DamageContext();ignored.Reset(world.Animals[1],local,0,10,EDamageTag.Physical,Vector3.forward,1);DamagePipeline.Resolve(ignored);local.ApplyHpDelta(100);
            Check(!ignored.WasResolved&&local.CurrentHp==0,"Bench animal exits both damage resolution and healing resurrection");
            Check(spectator.IsSpectating&&spectator.CurrentTarget&&spectator.CurrentTarget.IsAlive&&spectator.CurrentTarget.EntityId!=1,"Spectator automatically selects a living opponent");
            Check(camera.Target==spectator.CurrentTarget.transform&&camera.IsSpectating,"Camera target follows the selected live observer target");
            camera.Mode=EArenaCameraMode.FreeOrbitThirdPerson;yield return null;
            Check(!camera.WantsLockedCursor(true,true,false)&&Cursor.lockState==CursorLockMode.None&&!camera.GameplayInputAllowed,"Spectating unlocks free-orbit cursor and blocks combat input");
            spectator.Publish();Check(hud.SpectatorVisible&&hud.SpectatorTitle.Contains("正在观战")&&hud.SpectatorTitle.Contains("HP"),"Lua formats the dedicated live target and HP observer strip");
            var paper=local.GetComponentInChildren<PaperBillboardVisual>();var rotation=paper.PoseRoot.localRotation;float sway=0;
            // Two endpoints can coincide on opposite sides of a sine-wave turning point.
            // Observe actual motion across frames without changing the presentation or its amplitude threshold.
            for(int sample=0;sample<12;sample++){yield return new WaitForSeconds(.025f);sway=Mathf.Max(sway,Quaternion.Angle(rotation,paper.PoseRoot.localRotation));}
            Check(paper.PoseRoot.localScale.y<.85f&&sway>.05f,"Resting paper animal sits compressed and gently sways");
            Check(paper.PoseRoot.Find("RestWatermelon")&&local.transform.localScale==Vector3.one,"Bench visual adds a watermelon without scaling the physics root");
            _keyboard=InputSystem.AddDevice<Keyboard>();_mouse=InputSystem.AddDevice<Mouse>();
            GetComponent<ArenaPlayerInput>().enabled=true;GameEntry.Instance.NetService.OnHostReceiveInput+=OnInput;int beforeInputs=_inputs;
            yield return Press(Key.T);Check(_emotes==1,"Real T input still broadcasts the local player's bench emote");
            camera.SetBenchOverviewMode(true);camera.SnapToTarget();yield return null;
            var bubbles=WorldEmoteBubbleView.Instance;var bubbleRoot=bubbles.transform.Find("EmoteBubble_"+local.EntityId);var icon=bubbleRoot.Find("Icon").GetComponent<Image>();
            Check(bubbles.EmittedCount>0&&bubbleRoot.gameObject.activeInHierarchy&&icon.sprite==EmoteArtLibrary.GetSprite(bubbles.LastEmoteId),"P1 pooled cartoon emote remains visible over the seated animal in bench overview");
            camera.SetBenchOverviewMode(false);camera.SnapToTarget();
            Check(_inputs==beforeInputs,"Dead local input emits no movement, melee, carry or throw commands");
            int first=spectator.CurrentTarget.EntityId;spectator.HandleInput(1,false,false);int second=spectator.CurrentTarget.EntityId;
            Check(first!=second&&spectator.CurrentTarget.IsAlive,"Cycle next selects a different living combatant");
            spectator.HandleInput(-1,false,false);Check(spectator.CurrentTarget.EntityId==first,"Cycle previous reverses the target order");
            yield return Press(Key.D);Check(spectator.CurrentTarget.EntityId==second,"Real D key cycles forward");
            yield return Press(Key.A);Check(spectator.CurrentTarget.EntityId==first,"Real A key cycles backward");
            yield return Click(1);Check(spectator.CurrentTarget.EntityId==second,"Real left mouse click cycles forward without attacking");
            for(int i=0;i<4;i++)spectator.HandleInput(1,false,false);
            Check(spectator.CurrentTarget.EntityId==second,"Live target cycle wraps around and always skips the bench");
            yield return Click(2);Check(spectator.IsOverview&&camera.IsBenchOverview,"Real right mouse click switches to bench overview");
            spectator.Publish();Check(hud.SpectatorTitle=="全景吃瓜视角 · 休息席观战中","Overview uses the requested clean Lua HUD title");
            yield return new WaitForSeconds(1.6f);
            bool seatsVisible=true;foreach(var anchor in bench.Seats){var v=Camera.main.WorldToViewportPoint(anchor.position+Vector3.up*.8f);seatsVisible&=v.z>0&&v.x>.02f&&v.x<.98f&&v.y>.03f&&v.y<.97f;}
            Check(seatsVisible&&Camera.main.transform.position.y>15,"Overview frames all five seats above the wall");
            bool arenaVisible=true;foreach(var p in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right}){var v=Camera.main.WorldToViewportPoint(p*world.Map.disc_radius);arenaVisible&=v.z>0&&v.x>0&&v.x<1&&v.y>0&&v.y<1;}
            Check(arenaVisible,"Overview also keeps the entire original disc in frame");yield return Capture("01-bench-overview.png");
            yield return Press(Key.Space);Check(!spectator.IsOverview&&!camera.IsBenchOverview,"Real Space returns from overview to live follow");
            camera.Mode=EArenaCameraMode.LowAngleFollow;yield return new WaitForSeconds(.5f);yield return Capture("02-follow-ai.png");
            var eliminatedTarget=spectator.CurrentTarget;eliminatedTarget.ApplyHpDelta(-10000);spectator.TickSpectator(0);
            Check(spectator.CurrentTarget==eliminatedTarget&&spectator.SwitchDelayRemaining>.7f,"Observed target elimination starts the 0.8-second delay");
            yield return new WaitForSeconds(.35f);Check(spectator.CurrentTarget==eliminatedTarget,"Camera does not prematurely switch during the delay");
            yield return new WaitForSeconds(.55f);Check(spectator.CurrentTarget!=eliminatedTarget&&spectator.CurrentTarget.IsAlive,"Camera automatically selects the next survivor after 0.8 seconds");
            Check(bench.OccupiedCount==2&&local.RestSeatIndex!=eliminatedTarget.RestSeatIndex,"Multiple eliminated animals receive distinct occupied seats");
            var holder=world.Animals[1];var victim=spectator.CurrentTarget;
            if(holder==victim){foreach(var a in world.Animals)if(a.IsAlive&&a!=victim){holder=a;break;}}
            Stand(holder,new Vector3(-2,0,0));Stand(victim,new Vector3(-2,0,1));victim.SetStatus(EAnimalStatus.Stun,3);
            Check(holder.Carry.TryPickup()&&holder.CarriedOpponent==victim&&Mathf.Abs(holder.Carry.HoldDuration-1)<.001f,"Existing one-second opponent carry remains available to live actors");
            victim.ApplyHpDelta(-10000);
            Check(!holder.CarriedOpponent&&!victim.IsCarried&&victim.IsRestingSpectator&&victim.Body.isKinematic,"Death while carried clears the holder without re-enabling spectator physics");
            Check(bench.OccupiedCount==3&&world.InCombat,"Three seated eliminations leave two survivors and an active round");
            var survivors=world.Animals.FindAll(a=>a.IsAlive);survivors.Sort((a,b)=>a.MaxHp.CompareTo(b.MaxHp));
            survivors[0].ApplyHpDelta(survivors[0].MaxHp*.9f-survivors[0].CurrentHp);survivors[1].ApplyHpDelta(survivors[1].MaxHp*.6f-survivors[1].CurrentHp);
            int winner=survivors[0].EntityId;int runner=survivors[1].EntityId;
            Check(survivors[0].CurrentHp<survivors[1].CurrentHp,"Fixture distinguishes HP ratio from absolute HP");
            Check(spectator.CanSkip&&match.IsSolo,"Skip is enabled only for the authoritative solo spectator");
            yield return Press(Key.Enter);
            Check(match.CurrentPhase==EMatchPhase.RoundEnd&&match.WinnerId==winner,"Real Enter immediately settles the round by surviving HP ratio");
            Check(match.Ranks[winner]==1&&match.Ranks[runner]==2&&match.Ranks[1]==5,"Skipping preserves prior elimination ranks and sorts the survivors");
            Check(match.Scores[winner]==5&&match.Scores[runner]==3&&match.Scores[1]==0,"Skip awards the original 5/3/2/1/0 ranking points exactly once");
            int points=match.Scores[winner];Check(!match.TrySkipSpectatorRound()&&match.Scores[winner]==points,"Repeated skip cannot finalize or award points twice");
            yield return null;Check(!spectator.IsSpectating&&!hud.SpectatorVisible,"Round end hides spectator controls normally");
            match.Tick(ArenaSessionTuning.Current.RoundEndDuration+.1f);yield return null;
            Check(match.CurrentRound==2&&match.CurrentPhase==EMatchPhase.CardDraft,"Round end advances into the second five-choose-three draft");
            Check(bench.OccupiedCount==0&&!spectator.CurrentTarget&&!camera.IsSpectating&&!hud.SpectatorVisible,"New round clears seats, camera overrides and observer HUD");
            bool reset=true;foreach(var a in world.Animals)reset&=a.IsAlive&&!a.IsRestingSpectator&&a.RestSeatIndex==-1&&a.Body.detectCollisions&&a.Body.useGravity&&a.GetComponent<Collider>().enabled&&Vector3.ProjectOnPlane(a.transform.position,Vector3.up).magnitude<world.Radius;
            Check(reset,"All animals respawn alive inside the ring with normal collision and gravity");
            XLuaManager.Instance.AutoConfirmDraft();DisableAI();
            Check(world.InCombat&&!world.LocalPlayer.Body.isKinematic&&camera.Target==world.LocalPlayer.transform,"Draft confirmation restores normal local combat and follow camera");
            for(int i=1;i<world.Animals.Count;i++)world.Animals[i].ApplyHpDelta(-10000);yield return new WaitForFixedUpdate();yield return null;
            Check(match.CurrentPhase==EMatchPhase.RoundEnd&&match.WinnerId==1&&!spectator.IsSpectating,"Natural last-survivor victory still ends the second round normally");
            match.Tick(ArenaSessionTuning.Current.RoundEndDuration+.1f);XLuaManager.Instance.AutoConfirmDraft();DisableAI();world.LocalPlayer.ApplyHpDelta(-10000);yield return null;yield return null;
            yield return Press(Key.Enter);Check(match.CurrentRound==3&&match.CurrentPhase==EMatchPhase.MatchSummary,"Third-round spectator skip enters MatchSummary without creating a fourth round");
            match.StartNewMatch(false);XLuaManager.Instance.AutoConfirmDraft();DisableAI();world.LocalPlayer.ApplyHpDelta(-10000);yield return null;yield return null;
            Check(spectator.IsSpectating&&!spectator.CanSkip&&!match.TrySkipSpectatorRound(),"Non-solo host spectator cannot use the single-player skip action");
            yield return Press(Key.Enter);Check(world.InCombat,"Enter cannot settle a multiplayer-labelled round");
            world.StartRound(1001,1);XLuaManager.Instance.AutoConfirmDraft();DisableAI();world.LocalPlayer.ApplyHpDelta(-10000);yield return new WaitForFixedUpdate();yield return null;
            Check(match.CurrentPhase==EMatchPhase.RoundEnd&&!spectator.IsSpectating&&!hud.SpectatorVisible,"Two-player local defeat goes directly to ordinary round settlement");
            Check(Time.timeScale==timescale&&Time.fixedDeltaTime==step,"Spectator and bench transitions never change the global clock or physics step");
            Check(_warnings.Count==0,"Spectator integration produces zero runtime warnings or errors");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error)
        {
            Cleanup();File.WriteAllText(Path.Combine(_output,"spectator-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Debug.Log("[Spectator] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);
        }
        private void Cleanup()
        {
            Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalEmoteEvent>(OnEmote);
            if(GameEntry.Instance?.NetService!=null)GameEntry.Instance.NetService.OnHostReceiveInput-=OnInput;
            if(_keyboard!=null){InputSystem.RemoveDevice(_keyboard);_keyboard=null;}if(_mouse!=null){InputSystem.RemoveDevice(_mouse);_mouse=null;}
        }
        private void OnDestroy()=>Cleanup();
    }
}
