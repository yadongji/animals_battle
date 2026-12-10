using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
using ArenaAnimals.UI;
using UnityEngine;

namespace ArenaAnimals.Tests
{
    public sealed class SteamP2PFallbackSmokeCheck : MonoBehaviour
    {
        [Serializable] private sealed class Report { public bool passed; public string error; public string[] checks,warnings; }
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[STEAM FALLBACK PASS] "+text);}
        private void Log(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaSteamFallbackSmoke");if(index<0)yield break;
            _output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(_warnings.Count==0,"");
        }
        private IEnumerator Run()
        {
            Check(SteamLobbyCoordinator.TryParseLobby("109775244073254221",out ulong id)&&id==109775244073254221UL,"A copied Steam lobby code parses without an SDK dependency");
            Check(SteamLobbyCoordinator.TryParseLobby("steam://joinlobby/480/109775244073254221/76561198000000000",out id),"A Steam join-lobby URI parses the same lobby code");
            foreach(var invalid in new[]{"127.0.0.1","192.168.1.2:7777","0","-1","x","steam://joinlobby/999/123/1"})Check(!SteamLobbyCoordinator.TryParseLobby(invalid,out _),"Invalid or IP address is not mistaken for a Steam lobby: "+invalid);
            var room=new LobbyRoomState();room.Create("test",true);room.Connect(2,91);
            Check(room.SetDisplayName(2,"好友 熊猫🐼")&&room.State.Slot2.DisplayName=="好友 熊猫🐼","Chinese and Unicode Steam persona names survive lobby replication");
            Check(!room.SetDisplayName(3,"spoof")&&!room.SetDisplayName(2,"<size=80>bad</size>")&&!room.SetDisplayName(2,"bad\nname"),"AI slots, markup and control characters cannot overwrite lobby captions");
            Check(room.SetDisplayName(2,new string('名',60))&&room.State.Slot2.DisplayName.Length==40,"Persona names have a bounded wire/UI length");
            Check(room.State.Slot1.DisplayName=="房主","A guest identity does not overwrite another slot");
            var entry=GameEntry.Instance;var runtime=GetComponent<SteamRuntimeContext>();
#if ENABLE_MIRROR
            var net=(MirrorSteamNetService)entry.NetService;
            Check(!runtime.IsInitialized&&!net.SteamAvailable,"This offline regression really runs without an initialized Steam API");
            Check(runtime.StartupStatus!=ESteamStartupStatus.Ready,"Fallback startup reason: "+runtime.StartupStatus);
#if ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
            var coordinator=GetComponent<SteamLobbyCoordinator>();
            var fields=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            typeof(SteamLobbyCoordinator).GetField("_waitingForAddress",fields).SetValue(coordinator,true);
            typeof(SteamLobbyCoordinator).GetField("<IsBusy>k__BackingField",fields).SetValue(coordinator,true);
            coordinator.Leave();
            Check(!coordinator.IsBusy,"Leaving while awaiting lobby metadata releases the pending state for a future Steam room");
#endif
            var bootstrap=GetComponent<ArenaTransportBootstrap>();net.SetPreferSteam(true);
            Check(net.PreferSteam,"Steam preference is on before exercising runtime fallback");
            MultiplayerLobbyView.Instance.Dispatch("host");yield return null;
            Check(net.IsHost&&net.IsConnected&&net.IsMultiplayerSession&&net.Lobby.InLobby,"Steam unavailable falls back to a real KCP host and ready lobby");
            Check(Mirror.Transport.active is kcp2k.KcpTransport&&net.TransportLabel=="KCP"&&!net.SteamRoomActive,"Fallback installs KCP without leaving an active Steam membership");
            Check(!net.InviteSteamFriends(),"Steam invitation is disabled in a KCP room");
            Check(net.Lobby.RoomCodeOrAddress.EndsWith(":"+bootstrap.KcpPort),"The fallback advertises its real KCP port");
            var button=MultiplayerLobbyView.Instance.GetComponentsInChildren<UnityEngine.UI.Button>(true);
            bool disabled=false;foreach(var b in button)if(b.name=="InviteSteamFriends")disabled=!b.interactable;
            Check(disabled,"The Steam invite button is visibly disabled without a Steam room");
            for(int i=0;i<100;i++)net.Tick(0);
            long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<1000;i++)net.Tick(0);
            Check(GC.GetAllocatedBytesForCurrentThread()==before,"The added offline Steam callback/lobby pump allocates zero bytes over 1000 ticks");
            Check(net.SelectLobbyMap(2)&&net.StartLobbyMatch(),"The existing prepared match starts on the selected Study Desk map");
            Check(net.ReturnToLobby()&&net.IsConnected&&net.Lobby.InLobby,"Returning from a match preserves the KCP connection and ready lobby");
            entry.SwitchToSoloMode();yield return null;
            Check(!net.IsMultiplayerSession&&net.IsConnected&&!net.SteamRoomActive,"Leaving the room restores solo play with no Steam membership");
            net.SetPreferSteam(false);MultiplayerLobbyView.Instance.Dispatch("host");yield return null;
            Check(net.IsConnected&&net.TransportLabel=="KCP","The explicit KCP debug switch reopens a clean room");
            entry.SwitchToSoloMode();
#else
            Check(entry.NetService is LocalLoopbackNetService,"Without Mirror the original zero-dependency solo service remains selected");
#endif
            runtime?.PumpCallbacks();runtime?.Shutdown();runtime?.Shutdown();
            Check(!runtime||!runtime.IsInitialized,"Callbacks and repeated shutdown are safe after failed/skipped initialization");
            yield break;
        }
        private void Complete(bool passed,string error)
        {Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(_output,"steam-fallback-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
