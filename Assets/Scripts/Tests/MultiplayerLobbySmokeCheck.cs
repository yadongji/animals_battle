using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
using ArenaAnimals.Combat;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Tests
{
    public sealed class MultiplayerLobbySmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string role,error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[LOBBY PASS] "+message);}
        private void OnLog(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private void OnDraft(DraftSnapshot draft)=>_draft=draft;
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");
        private bool Signaled(string name)=>File.Exists(Path.Combine(_shared,name));
        private IEnumerator Wait(Func<bool> predicate,string reason,float timeout=25)
        {float deadline=Time.unscaledTime+timeout;while(!predicate()&&Time.unscaledTime<deadline){AutoDraft();yield return null;}Check(predicate(),reason);}
        private void AutoDraft(){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId&&GameEntry.Instance.NetService.IsConnected){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}}
        private void DisableAI(){foreach(var actor in ArenaWorld.Instance.Animals){var ai=actor.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;}ArenaWorld.Instance.ClearInputs();}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int host=Array.IndexOf(args,"-arenaLobbyNetHost"),client=Array.IndexOf(args,"-arenaLobbyNetClient");if(host<0&&client<0)yield break;
            _host=host>=0;_output=args[(_host?host:client)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);
            Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<DraftSnapshot>(OnDraft);Application.runInBackground=true;
            yield return new WaitForSeconds(.5f);var run=Run();var stack=new Stack<IEnumerator>();stack.Push(run);
            while(stack.Count>0){object current;bool more;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}
            Complete(true,"");
        }
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var view=MultiplayerLobbyView.Instance;
            bool steamNames=Array.IndexOf(Environment.GetCommandLineArgs(),"-arenaExpectSteamNames")>=0;
            if(steamNames)Check(GetComponent<SteamRuntimeContext>().IsInitialized,"The real Steam runtime is initialized while this test still explicitly uses KCP");
            var transport=FindFirstObjectByType<kcp2k.KcpTransport>();Check(transport,"The default transport adapter installed a real KCP transport");transport.port=17781;
            Check(!net.DirectBattleCompatibility,"The new lobby smoke uses the interactive prepared-room flow");
            var room=new LobbyRoomState();room.Create("test",true);Check(!room.Pick(0,1001)&&!room.Pick(2,9999),"Room validation rejects invalid/unowned animal picks");room.Connect(2,91);room.Pick(2,1001);Check(room.State.Slot1.AnimalConfigId==room.State.Slot2.AnimalConfigId,"The transport-independent room allows duplicate pandas");Check(!room.StartMatch(),"An unready connected human blocks start");room.Ready(2,true);room.SelectMap(2);Check(!room.State.Slot2.IsReady,"A map change invalidates guest readiness");room.Ready(2,true);room.StartMatch();Check(!room.Pick(2,1003)&&!room.SelectMap(1),"Picks and maps cannot mutate a running match");room.Return();Check(room.State.InLobby&&!room.State.Slot2.IsReady,"Returning resets readiness without discarding the chosen roster");
            if(_host)
            {
                view.Dispatch("host");yield return null;
                Check(net.IsConnected&&net.Lobby.InLobby&&entry.Match.CurrentPhase==EMatchPhase.Lobby&&ArenaWorld.Instance.Animals.Count==0,"Creating a host opens the lobby without running a battle");
                Check(view.IsLobbyVisible&&ArenaCameraUiFocus.IsAnyOpen&&Cursor.lockState==CursorLockMode.None,"The Chinese ready lobby opens with an unlocked cursor");Check(net.CurrentPingMs==0,"Host-local RTT is zero");yield return Capture("01-host-lobby.png");Signal("host-ready.txt");
                EventBus.Instance.Publish(new ArenaControlRequest{AnimalId=1003,OpponentCount=4});Check(entry.Match.CurrentPhase==EMatchPhase.Lobby&&ArenaWorld.Instance.Animals.Count==0,"Old battle HUD controls cannot bypass the prepared lobby");
                Check(net.Lobby.RoomCodeOrAddress.EndsWith(":17781"),"The copied connection address reflects the active transport's actual listening port");
                yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1001,"A real KCP guest owns slot two and selects a second panda");
                if(steamNames){Check(net.Lobby.Slot1.DisplayName==GetComponent<SteamRuntimeContext>().PersonaName,"The host's Steam name is bound to its own slot");yield return Wait(()=>net.Lobby.Slot2.DisplayName!="玩家 2","The host receives the guest Steam name through the connection-owned reliable identity message");}
                Check(!net.StartLobbyMatch(),"Host cannot bypass the guest's not-ready state");view.Dispatch("map",2);
                yield return Wait(()=>net.Lobby.Slot2.IsReady,"The guest confirms readiness for Devil's Study Desk");
                Check(net.Lobby.SelectedMapId==2&&net.Lobby.Slot2.ConnectionId>0,"The authoritative room retains the selected map and guest connection ID");yield return Capture("02-two-pandas-ready.png");view.Dispatch("start");
                Check(ArenaMapManager.Instance.CurrentMapId==1&&ArenaWorld.Instance.Map.id==4005,"Lobby map 2 translates to the existing Study Desk map without changing internal IDs");
                Check(ArenaWorld.Instance.Animals.Count==5&&ArenaWorld.Instance.Animals[0].AnimalConfigId==1001&&ArenaWorld.Instance.Animals[1].AnimalConfigId==1001,"The host creates two independent pandas and three remaining animals");
                int aiCount=0;foreach(var animal in ArenaWorld.Instance.Animals)if(animal.GetComponent<ArenaAnimals.AI.ArenaAIController>())aiCount++;Check(aiCount==3,"Two human slots disable their AI while exactly three AI fill the room");
                Check(ArenaWorld.Instance.Animals[0].VisualRig.VisualRoot!=ArenaWorld.Instance.Animals[1].VisualRig.VisualRoot,"Duplicate pandas own separate visual rigs and accessory instances");
                for(int round=1;round<=3;round++)
                {
                    XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>entry.Match.CurrentPhase==EMatchPhase.Combat,"Both humans confirm the round "+round+" draft");DisableAI();
                    if(round==1)
                    {
                        var a=ArenaWorld.Instance.Animals[0];var b=ArenaWorld.Instance.Animals[1];
                        Check(a.Panda!=b.Panda&&a.BossAccessories!=b.BossAccessories&&a.GetComponentInChildren<PaperBillboardVisual>().RollBallVisual!=b.GetComponentInChildren<PaperBillboardVisual>().RollBallVisual,"Same-species humans own separate panda passives, boss props and 3D roll balls");
                        var hit=new DamageContext();hit.Reset(a,b,0,2,EDamageTag.Physical,Vector3.forward,0,true);hit.FeedbackKind=EHitFeedbackKind.HeavyMelee;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);
                        Check(a.BossAccessoryState==1&&b.BossAccessoryState==2,"A heavy hit breaks only the target panda's boss accessories");
                    }
                    yield return Wait(()=>Signaled("combat-"+round+".txt"),"The client renders combat round "+round);
                    ArenaWorld.Instance.FinishByHealth();if(round<3)entry.Match.AdvanceRound();
                }
                Check(entry.Match.CurrentPhase==EMatchPhase.MatchSummary&&MatchPodiumPresenter.Instance.IsActive,"The real third round finishes on the preserved 3D podium");yield return Wait(()=>Signaled("summary.txt"),"The client also receives the final podium");yield return new WaitForSeconds(.2f);
                Button replay=null;foreach(var button in UIManager.Instance.GetLayerRoot(EUILayer.Window).GetComponentsInChildren<Button>(true))if(button.name=="ReplayButton")replay=button;
                Check(replay&&replay.GetComponentInChildren<Text>().text=="返回准备大厅","The actual result button is labelled return-to-lobby in multiplayer");replay.onClick.Invoke();
                Check(net.IsConnected&&net.ConnectedHumanCount==2&&net.Lobby.InLobby&&entry.Match.CurrentRound==0&&entry.Match.Scores[1]==0,"The podium button resets match state and returns both humans without stopping Mirror");
                yield return Wait(()=>Signaled("returned.txt"),"The client returns to the same live room with readiness reset");
                view.Dispatch("pick",1002);view.Dispatch("map",1);yield return Wait(()=>net.Lobby.Slot2.IsReady&&net.Lobby.Slot2.AnimalConfigId==1005,"The second room round accepts fresh animal choices and readiness");view.Dispatch("start");
                Check(net.Lobby.MatchId==2&&ArenaMapManager.Instance.CurrentMapId==0&&ArenaWorld.Instance.Animals[0].AnimalConfigId==1002&&ArenaWorld.Instance.Animals[1].AnimalConfigId==1005,"Reopening creates the new map and roster under a new session ID");
                XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>entry.Match.CurrentPhase==EMatchPhase.Combat,"The reopened session starts a fresh draft and combat");DisableAI();Signal("second-started.txt");
                yield return Wait(()=>net.ConnectedHumanCount==1&&!net.Lobby.Slot2.IsHuman,"A disconnected client releases slot two back to AI");
                Check(net.Lobby.Slot2.ConnectionId==-1&&ArenaWorld.Instance.Animals[1].GetComponent<ArenaAnimals.AI.ArenaAIController>(),"The host adds a replacement AI and clears the old connection ownership");Signal("host-done.txt");
            }
            else
            {
                view.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.LocalEntityId==2&&net.Lobby.InLobby&&net.Lobby.Slot2.IsHuman,"A real KCP client receives its slot and the full reliable lobby state");
                if(steamNames)yield return Wait(()=>net.Lobby.Slot2.DisplayName==GetComponent<SteamRuntimeContext>().PersonaName,"The host rebroadcasts this client's real Steam persona name into slot two");
                Check(!net.SelectLobbyMap(2)&&!net.StartLobbyMatch()&&!net.ReturnToLobby()&&!net.UpdateAdvertisedRoomAddress("spoof"),"A guest cannot change the map, start/return the host's match or overwrite its connection address");
                view.Dispatch("pick",1001);yield return Wait(()=>net.Lobby.Slot2.AnimalConfigId==1001&&net.Lobby.SelectedMapId==2,"The host and guest receive the same panda pick and Study Desk selection");view.Dispatch("ready");
                for(int round=1;round<=3;round++)
                {
                    yield return Wait(()=>entry.Match.CurrentPhase==EMatchPhase.Combat&&entry.Match.CurrentRound==round,"Client receives round "+round+" combat snapshots");
                    Check(!ArenaWorld.IsAuthoritative&&entry.Replicator.ReplicatedAnimalCount==5,"Client renders five proxies without authoritative simulation in round "+round);
                    Check(entry.Replicator.GetProxy(1).AnimalConfigId==1001&&entry.Replicator.GetProxy(2).AnimalConfigId==1001&&ArenaMapManager.Instance.CurrentMapId==1,"The client sees two pandas and Study Desk in round "+round);Signal("combat-"+round+".txt");
                }
                yield return Wait(()=>entry.Match.CurrentPhase==EMatchPhase.MatchSummary&&MatchPodiumPresenter.Instance.IsActive,"Client receives the real three-round final podium");yield return Capture("03-client-podium.png");Signal("summary.txt");
                yield return Wait(()=>net.Lobby.InLobby&&view.IsLobbyVisible,"Reliable return-to-lobby restores the client's ready panel");
                Check(net.IsConnected&&net.LocalEntityId==2&&net.ConnectedHumanCount==2&&!net.Lobby.Slot2.IsReady&&entry.Replicator.ReplicatedAnimalCount==0&&entry.Match.Scores[1]==0,"Return keeps the connection and seat while clearing proxies, scores and readiness");
                // Old unreliable packets may arrive after the reliable return message.
                var stale=new HostWorldSnapshotMsg{SessionId=1,Tick=999999,Entities=new[]{new EntitySnapshot{EntityId=1,AnimalConfigId=1001,Hp=140}}};
                typeof(MirrorSteamNetService).GetMethod("OnClientWorldSnapshot",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(net,new object[]{stale});
                Check(entry.Replicator.ReplicatedAnimalCount==0&&entry.Match.CurrentPhase==EMatchPhase.Lobby,"A stale combat snapshot cannot respawn actors in the lobby");yield return Capture("04-client-returned-lobby.png");Signal("returned.txt");
                view.Dispatch("pick",1005);yield return Wait(()=>net.Lobby.SelectedMapId==1&&net.Lobby.Slot1.AnimalConfigId==1002,"The reopened lobby replicates the host's new animal and classic map");view.Dispatch("ready");
                yield return Wait(()=>Signaled("second-started.txt")&&entry.Match.CurrentPhase==EMatchPhase.Combat&&net.Lobby.MatchId==2,"The same client connection joins the second match");
                Check(ArenaMapManager.Instance.CurrentMapId==0&&entry.Replicator.GetProxy(2).AnimalConfigId==1005&&entry.Match.CurrentRound==1,"The second match resets the round and uses the new local seagull on the classic map");
                uint tick=entry.Replicator.LastAppliedTick;typeof(MirrorSteamNetService).GetMethod("OnClientWorldSnapshot",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(net,new object[]{stale});Check(entry.Replicator.LastAppliedTick==tick,"A previous match's packet is also rejected after the next match starts");
                var hud=GetComponent<NetworkStatusHudView>();hud.TickPresentation();Check(hud.IsVisible&&hud.DisplayedPing.StartsWith("Ping ")&&net.CurrentPingMs>=0,"The client displays live Mirror RTT in the multiplayer-only network HUD");
                for(int i=0;i<30;i++)hud.TickPresentation();long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++)hud.TickPresentation();bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"The cached RTT HUD performs 250 steady updates with zero managed allocation");
                Mirror.NetworkClient.Disconnect();yield return Wait(()=>!net.IsMultiplayerSession&&entry.Match.CurrentPhase==EMatchPhase.Lobby&&view.DisconnectNoticeVisible,"An unexpected transport disconnect returns safely to the entry with a clear notice");
                Check(entry.Replicator.ReplicatedAnimalCount==0&&ArenaWorld.Instance.Animals.Count==0,"The disconnected entry retains no combat proxies or local physical actors");yield return Capture("05-client-disconnected-entry.png");yield return Wait(()=>Signaled("host-done.txt"),"The host acknowledges AI replacement after the client leaves");
            }
            Check(_warnings.Count==0,"The complete real KCP lobby lifecycle has no runtime warnings or errors");
#else
            Check(false,"ENABLE_MIRROR is required for this real KCP test");yield break;
#endif
        }
        private IEnumerator Capture(string name)
        {
            yield return new WaitForSecondsRealtime(.2f);yield return new WaitForEndOfFrame();var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;
            var canvas=UIManager.Instance.GetLayerRoot(EUILayer.HUD).GetComponentInParent<Canvas>();var mode=canvas.renderMode;var previousCamera=canvas.worldCamera;float distance=canvas.planeDistance;
            var rt=RenderTexture.GetTemporary(1600,900,24,RenderTextureFormat.ARGB32);camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.5f;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var shot=new Texture2D(1600,900,TextureFormat.RGBA32,false);shot.ReadPixels(new Rect(0,0,1600,900),0,0);shot.Apply();File.WriteAllBytes(Path.Combine(_output,name),shot.EncodeToPNG());Destroy(shot);
            if(MultiplayerLobbyView.Instance.IsLobbyVisible)
            {
                int visible=0;foreach(var text in UIManager.Instance.GetLayerRoot(EUILayer.Window).GetComponentsInChildren<Text>())if(text.name=="SlotText"&&text.text.Length>0&&text.cachedTextGenerator.vertexCount>4)visible++;
                Check(visible==5,"All five lobby cards contain generated visible nickname/animal/readiness text");
            }
            camera.targetTexture=previous;RenderTexture.active=active;canvas.renderMode=mode;canvas.worldCamera=previousCamera;canvas.planeDistance=distance;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<DraftSnapshot>(OnDraft);File.WriteAllText(Path.Combine(_output,"lobby-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,role=_host?"host":"client",error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
