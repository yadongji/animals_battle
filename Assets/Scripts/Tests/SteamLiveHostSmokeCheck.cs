using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
using ArenaAnimals.UI;
using UnityEngine;
#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
using Steamworks;
#endif
namespace ArenaAnimals.Tests
{
    /// <summary>One real account: validates Valve lobby/Sockets hosting, not two-account cross-network play.</summary>
    public sealed class SteamLiveHostSmokeCheck : MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[STEAM LIVE HOST PASS] "+message);}
        private void Log(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaSteamLiveHost");if(index<0)yield break;
            _output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(_warnings.Count==0,"");
        }
        private IEnumerator Run()
        {
#if ENABLE_MIRROR && ENABLE_STEAMWORKS && ENABLE_FIZZY_STEAMWORKS
            var runtime=GetComponent<SteamRuntimeContext>();var lobby=GetComponent<SteamLobbyCoordinator>();
            var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var view=MultiplayerLobbyView.Instance;
            Check(runtime.IsInitialized&&net.SteamAvailable,"The real Steam client initialized successfully");
            net.SetPreferSteam(false);view.Dispatch("transport");
            Check(net.PreferSteam,"The Lua-driven transport choice selects Steam without changing a live transport");
            view.Dispatch("host");
            float deadline=Time.unscaledTime+30;while(!net.SteamRoomActive&&Time.unscaledTime<deadline)yield return null;
            Check(net.IsConnected&&net.IsHost&&net.SteamRoomActive&&lobby.CurrentLobbyId!=0,"Valve CreateLobby completes and starts a real Mirror Steam Sockets host");
            var steamLobby=new CSteamID(lobby.CurrentLobbyId);
            Check(SteamMatchmaking.GetLobbyData(steamLobby,"HostAddress")==runtime.SteamId,"The actual Valve lobby advertises the host Steam ID");
            Check(SteamMatchmaking.GetLobbyData(steamLobby,"Protocol")==SteamLobbyCoordinator.Protocol&&SteamMatchmaking.GetLobbyData(steamLobby,"Game")=="ArenaAnimals","AppID 480 lobbies are isolated by game/protocol metadata");
            Check(SteamMatchmaking.GetLobbyMemberLimit(steamLobby)==5&&SteamMatchmaking.GetNumLobbyMembers(steamLobby)==1,"The real friends-only lobby has five seats and this one test account");
            Check(net.Lobby.RoomCodeOrAddress==lobby.CurrentLobbyId.ToString()&&net.Lobby.Slot1.DisplayName==runtime.PersonaName,"The prepared lobby shows its real room code and cached Steam persona name");
            var fizzy=Mirror.Transport.active as Mirror.FizzySteam.FizzySteamworks;
            Check(fizzy&&fizzy.UseNextGenSteamNetworking&&fizzy.AllowSteamRelay&&fizzy.ServerActive(),"Mirror uses the modern Steam Sockets transport with relay enabled");
            bool invite=false;foreach(var b in view.GetComponentsInChildren<UnityEngine.UI.Button>(true))if(b.name=="InviteSteamFriends")invite=b.interactable;
            Check(invite,"The Steam friends invitation button is enabled (no invitations are sent by automation)");
            yield return new WaitForEndOfFrame();
            var camera=Camera.main;var previous=camera.targetTexture;var previousActive=RenderTexture.active;
            var canvas=UIManager.Instance.GetLayerRoot(EUILayer.HUD).GetComponentInParent<Canvas>();
            var previousMode=canvas.renderMode;var previousCamera=canvas.worldCamera;float previousDistance=canvas.planeDistance;
            canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.2f;
            var target=RenderTexture.GetTemporary(1600,900,24);camera.targetTexture=target;camera.Render();RenderTexture.active=target;
            var image=new Texture2D(1600,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();
            File.WriteAllBytes(Path.Combine(_output,"steam-ready-lobby.png"),image.EncodeToPNG());Destroy(image);camera.targetTexture=previous;RenderTexture.active=previousActive;RenderTexture.ReleaseTemporary(target);
            canvas.renderMode=previousMode;canvas.worldCamera=previousCamera;canvas.planeDistance=previousDistance;
            for(int i=0;i<100;i++){fizzy.ServerEarlyUpdate();fizzy.ServerLateUpdate();}
            long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<1000;i++){fizzy.ServerEarlyUpdate();fizzy.ServerLateUpdate();}
            Check(GC.GetAllocatedBytesForCurrentThread()==before,"The modern Steam host idle receive/flush path allocates zero bytes over 1000 ticks");
            Check(net.SelectLobbyMap(2)&&net.StartLobbyMatch(),"A Steam host starts the existing Study Desk match with AI filling empty seats");
            ulong original=lobby.CurrentLobbyId;Check(net.ReturnToLobby()&&net.IsConnected&&lobby.CurrentLobbyId==original,"Returning to the ready lobby keeps the Steam lobby and Mirror connection alive");
            new SteamAchievementSink(runtime).UnlockAchievement("ARENA_480_UNDEFINED_TEST");
            Check(net.IsConnected,"An undefined AppID 480 achievement fails silently without affecting the match");
            entry.SwitchToSoloMode();yield return null;
            Check(!net.SteamRoomActive&&!lobby.IsActive&&!net.IsMultiplayerSession,"Leaving the session clears Valve lobby membership and returns to solo");
            net.SetPreferSteam(false);view.Dispatch("host");yield return null;
            Check(Mirror.Transport.active is kcp2k.KcpTransport&&net.IsConnected&&!net.SteamRoomActive,"Even with Steam running, the debug switch starts KCP instead of Steam");
            entry.SwitchToSoloMode();
#else
            Check(false,"The live Steam host test requires all network feature macros");yield break;
#endif
        }
        private void Complete(bool passed,string error){Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(_output,"steam-live-host-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
