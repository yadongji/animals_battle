using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class GlueLiquidNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string role,error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;private WorldSnapshot _snapshot;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[GLUE KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private void Draft(DraftSnapshot s)=>_draft=s;private void Snapshot(WorldSnapshot s)=>_snapshot=s;
        private IEnumerator Wait(Func<bool> condition,string text){float deadline=Time.unscaledTime+25;while(!condition()&&Time.unscaledTime<deadline){if(!_host&&_draft.Active&&_submitted!=_draft.DraftId&&_draft.OfferA>0){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(condition(),text);}
        private EntitySnapshot Actor(int id){if(_snapshot.Entities!=null)foreach(var a in _snapshot.Entities)if(a.EntityId==id)return a;return default;}
        private bool HasPool(){for(int i=0;i<_snapshot.ActiveProps.Count;i++)if(_snapshot.ActiveProps.Get(i).Kind==1)return true;return false;}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaItemBattleGlueNetHost"),c=Array.IndexOf(args,"-arenaItemBattleGlueNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool pass,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);File.WriteAllText(Path.Combine(_output,"glue-liquid-network-result.json"),JsonUtility.ToJson(new Report{passed=pass&&_warnings.Count==0,role=_host?"host":"client",error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(pass&&_warnings.Count==0?0:1);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17809;net.OnClientReceiveSnapshot+=Snapshot;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1001);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1004&&net.Lobby.Slot2.IsReady,"Cat client joins the real KCP lobby");Check(net.StartLobbyMatch(),"Host starts production match");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both humans complete Q-prop draft");CatCombatTuning.Current.EnableInstinctSlaps=false;
                foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ItemBattleBatch2SmokeCheck.Reset(a,new Vector3(-9+a.EntityId*3,0,-8));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();ItemBattleBatch1SmokeCheck.ClearItems();var guest=world.Animals[1];var host=world.Animals[0];ItemBattleBatch2SmokeCheck.Reset(guest,Vector3.zero);ItemBattleBatch2SmokeCheck.Reset(host,Vector3.forward*1.5f);
                // Keep both feet in the actual pool while clocks and network run normally.
                host.Body.constraints|=RigidbodyConstraints.FreezePositionX|RigidbodyConstraints.FreezePositionZ;guest.Body.constraints|=RigidbodyConstraints.FreezePositionX|RigidbodyConstraints.FreezePositionZ;guest.ActiveProp.Equip(2501);Signal("use-ready");
                yield return Wait(()=>guest.ActiveProp.GlueRemaining>0&&host.ActiveProp.GlueSlowRemaining>0,"Client Q creates authoritative coating and pool slow");Check(host.ActiveProp.SpeedMultiplier==ItemBattleTuning.Current.GluePandaSlow,"Host panda uses configured 0.32 speed");yield return Wait(()=>Seen("slow-client"),"Client observes initial sticky movement state");
                yield return Wait(()=>host.ActiveProp.GlueProtectionRemaining>0,"Real two-second exposure starts the unstick window");Check(host.ActiveProp.GlueSlowRemaining==0&&!host.ActiveProp.BlocksDodge,"Protection releases movement and dodge immediately");yield return Wait(()=>Seen("free-client"),"Client sees released slow while pool is still alive");
                yield return Wait(()=>host.ActiveProp.GlueSlowRemaining>0,"Same pool reapplies only after full protection duration");Check(host.ActiveProp.GlueProtectionRemaining==0,"Protection clock expires before reattachment");yield return Wait(()=>Seen("reapply-client"),"Client sees reattachment through unchanged snapshot fields");
                yield return Wait(()=>guest.ActiveProp.GlueRemaining<=0&&host.ActiveProp.GlueSlowRemaining<=0,"Pool and coating expire without permanent sticking");yield return Wait(()=>Seen("clear-client"),"Client removes expired liquid pool and body coating");Signal("done");yield return new WaitForSeconds(.3f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Client connects over KCP");net.PickLobbyAnimal(1004);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five replicated animals enter combat");
                yield return Wait(()=>Seen("use-ready")&&Actor(2).ActivePropId==2501,"Client receives the glue Q loadout");net.SendInputToHost(new PlayerInputCommand{EntityId=2,UseActivePropPressed=true,AimDirection=Vector3.forward});
                yield return Wait(()=>Actor(1).GlueSlowRemaining>0&&Actor(2).GlueRemaining>0&&HasPool(),"Pool, coating and slow replicate after real Q input");var proxy=entry.Replicator.GetProxy(1);Check(proxy.ActiveProp.SpeedMultiplier==ItemBattleTuning.Current.GluePandaSlow,"Client presentation reads the same species multiplier");Check(!ArenaWorld.IsAuthoritative&&proxy.Body.isKinematic,"Client keeps damage and movement non-authoritative");Signal("slow-client");
                yield return Wait(()=>Actor(1).GlueSlowRemaining<=0&&HasPool()&&Actor(2).GlueRemaining>0,"Client sees temporary unstick even inside a live pool");Check(proxy.ActiveProp.SpeedMultiplier==1&&!proxy.ActiveProp.BlocksDodge,"Unstick uses existing snapshot channel to release slow and dodge");Signal("free-client");
                yield return Wait(()=>Actor(1).GlueSlowRemaining>0&&HasPool(),"Client sees permitted reattachment after protection");Signal("reapply-client");yield return Wait(()=>Actor(2).GlueRemaining<=0&&Actor(1).GlueSlowRemaining<=0&&!HasPool(),"Client cleanly removes all expired glue");Signal("clear-client");yield return Wait(()=>Seen("done"),"Host and client complete glue lifecycle");
            }
            net.OnClientReceiveSnapshot-=Snapshot;Check(_warnings.Count==0,"Glue KCP finishes without runtime warnings/errors");
#else
            Check(false,"ENABLE_MIRROR required");yield break;
#endif
        }
    }
}
