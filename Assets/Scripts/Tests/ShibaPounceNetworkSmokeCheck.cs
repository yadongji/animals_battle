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
    public sealed class ShibaPounceNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string role,error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host,_dashSeen;private DraftSnapshot _draft;private int _submitted,_launches,_misses;private WorldSnapshot _snapshot;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[SHIBA KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private void Draft(DraftSnapshot s)=>_draft=s;private void Snapshot(WorldSnapshot s){_snapshot=s;if(Actor(2).ShibaPouncePhase==2)_dashSeen=true;}
        private void Cue(AnimalAbilityCue c){if(c.EntityId==2&&c.Kind==AnimalBeetlePassiveComp.PounceLaunchCue)_launches++;if(c.EntityId==2&&c.Kind==AnimalBeetlePassiveComp.PounceMissCue)_misses++;}
        private IEnumerator Wait(Func<bool> condition,string text){float deadline=Time.unscaledTime+25;while(!condition()&&Time.unscaledTime<deadline){if(!_host&&_draft.Active&&_submitted!=_draft.DraftId&&_draft.OfferA>0){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(condition(),text);}
        private EntitySnapshot Actor(int id){if(_snapshot.Entities!=null)foreach(var a in _snapshot.Entities)if(a.EntityId==id)return a;return default;}
        private static void Reset(AnimalEntity a,Vector3 p){a.Beetle?.CancelTransientState();a.Beetle?.TickTimers(100);a.ActiveProp.Tick(100);AllStarCombatSmokeCheck.Stand(a,p);a.ApplyHpDelta(10000);a.Attack.Tick(100);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaItemBattleShibaNetHost"),c=Array.IndexOf(args,"-arenaItemBattleShibaNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool pass,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);File.WriteAllText(Path.Combine(_output,"shiba-pounce-network-result.json"),JsonUtility.ToJson(new Report{passed=pass&&_warnings.Count==0,role=_host?"host":"client",error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(pass&&_warnings.Count==0?0:1);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17810;net.OnClientReceiveSnapshot+=Snapshot;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1002);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1002&&net.Lobby.Slot2.IsReady,"Two human dogs join the real KCP lobby");Check(net.StartLobbyMatch(),"Host starts production match");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both humans complete Q-prop draft");CatCombatTuning.Current.EnableInstinctSlaps=false;
                foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;Reset(a,new Vector3(-9+a.EntityId*3,0,-8));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();ItemBattleBatch1SmokeCheck.ClearItems();var guest=world.Animals[1];var host=world.Animals[0];Reset(guest,Vector3.zero);Reset(host,Vector3.forward*4);host.Body.constraints|=RigidbodyConstraints.FreezePositionX|RigidbodyConstraints.FreezePositionZ;float hp=host.CurrentHp;Signal("pounce-ready");
                yield return Wait(()=>guest.Beetle.IsPouncing,"Client Space starts the authoritative windup");yield return Wait(()=>guest.Beetle.IsBiting&&guest.Beetle.BiteTarget==host,"Real forward flight attaches to the host dog");Check(Mathf.Abs(hp-host.CurrentHp-6)<.001f,"Pounce resolves one six-point impact without knockback");yield return Wait(()=>Seen("attached-client"),"Client sees dash snapshots, reliable launch cue and bite mount");yield return Wait(()=>host.CurrentHp<=hp-12,"A one-second bite tick deals six to the dog-sized victim");Check(Mathf.Abs(hp-host.CurrentHp-12)<.001f,"One impact plus one real DOT tick totals twelve");net.SendInputToHost(new PlayerInputCommand{EntityId=1,AttackPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>!guest.Beetle.IsBiting,"Host victim escapes with one genuine attack command");yield return Wait(()=>Seen("released-client"),"Client sees the single-click release");
                Reset(guest,Vector3.forward*1.2f);Reset(host,Vector3.zero);host.ActiveProp.Equip(2501);Check(host.ActiveProp.TryUse(Vector3.forward)&&host.Beetle.TryBeginBite(guest),"Host Q coating plus bite uses the configured five-click glue route");var hit=new DamageContext();hit.Reset(world.Animals[2],guest,0,1,EDamageTag.Physical,Vector3.right,3,true);hit.CanBeBlocked=false;hit.StatusToApply=EAnimalStatus.Stun;hit.StatusDuration=.1f;DamagePipeline.Resolve(hit);Check(host.Beetle.IsBiting&&host.Beetle.BiteEscapeRequired==5,"Third-party control does not shake off glued bite");Signal("glue-ready");yield return Wait(()=>Seen("glue-client"),"Client sees the reinforced head badge before clicking");yield return Wait(()=>host.Beetle.BiteEscapeClicks==4&&host.Beetle.IsBiting,"Four genuine guest input messages keep the reinforced bite attached");Signal("four-host");yield return Wait(()=>!host.Beetle.IsBiting,"The fifth guest input safely detaches");yield return Wait(()=>Seen("glue-released-client"),"Guest observes cleared bite and hidden badge");
                // Escape acknowledgements may finish well before the previous glue
                // pool expires on a fast machine. Remove that earlier scenario's
                // dodge veto before testing an otherwise-uncontrolled missed pounce.
                ItemBattleWorldController.FindHost().TickWorld(ItemBattleTuning.Current.GluePoolDuration+.1f);world.ClearInputs();
                foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,-8));Reset(guest,Vector3.zero);Signal("miss-ready");yield return Wait(()=>guest.Beetle.PouncePhase==3,"Untargeted client pounce enters miss recovery");yield return Wait(()=>Seen("miss-client"),"Client receives recovery snapshot and pooled landing cue");yield return Wait(()=>!guest.Beetle.IsPouncing,"Host recovery ends finitely");
                Reset(guest,Vector3.right*(world.Radius-guest.CollisionRadius-.18f));guest.transform.rotation=guest.Body.rotation=Quaternion.LookRotation(Vector3.right);Signal("wall-ready");yield return Wait(()=>guest.Beetle.PouncePhase==3,"Client pounce into actual wall enters recovery");Check(Vector3.ProjectOnPlane(guest.transform.position,Vector3.up).magnitude<world.Radius,"Wall pounce never exits the arena");yield return Wait(()=>Seen("wall-client"),"Wall miss is synchronized to the guest");Signal("done");yield return new WaitForSeconds(.3f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Client connects over KCP");net.PickLobbyAnimal(1002);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five proxies enter combat");
                yield return Wait(()=>Seen("pounce-ready"),"Host prepares the flight lane");net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(2).BiteTargetId==1&&Actor(2).BiteRemaining>0&&_dashSeen&&_launches>0,"Client sees the appended dash phase and reliable cue118 before attachment");var dog=entry.Replicator.GetProxy(2);Check(dog.Body.isKinematic&&!ArenaWorld.IsAuthoritative&&!dog.Beetle.TryAbility(),"Pure client cannot repeat authoritative skill physics or damage");Signal("attached-client");yield return Wait(()=>Actor(2).BiteTargetId==0&&Actor(2).BiteEscapeClicks==1,"One host attack input clears the remote bite");Signal("released-client");
                yield return Wait(()=>Seen("glue-ready")&&Actor(1).BiteTargetId==2&&Actor(1).BiteEscapeRequired==5&&Actor(1).GlueRemaining>0,"Client victim receives five-click glue requirement through the unchanged bite channel");yield return null;Check(FindFirstObjectByType<WorldBiteEscapePromptView>().IsVisible(2),"Reinforced victim head badge is visible on client");Signal("glue-client");for(int i=1;i<=4;i++){net.SendInputToHost(new PlayerInputCommand{EntityId=2,AttackPressed=true,AimDirection=Vector3.forward});int clicks=i;yield return Wait(()=>Actor(1).BiteEscapeClicks==clicks,"Reliable world state acknowledges guest escape click "+i);}yield return Wait(()=>Seen("four-host"),"Host confirms four clicks did not release glue");net.SendInputToHost(new PlayerInputCommand{EntityId=2,AttackPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(1).BiteTargetId==0,"Fifth guest click removes glued attachment");yield return null;Check(!FindFirstObjectByType<WorldBiteEscapePromptView>().IsVisible(2),"Bite badge disappears after the replicated release");Signal("glue-released-client");
                yield return Wait(()=>Seen("miss-ready")&&Actor(2).ShibaPouncePhase==0,"Host prepares a no-target pounce");net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(2).ShibaPouncePhase==3&&_misses>0,"Client sees bounded recovery and cue119 after a miss");Check(!dog.CanAct,"Client recovery presentation also blocks action");Signal("miss-client");
                yield return Wait(()=>Seen("wall-ready")&&Actor(2).ShibaPouncePhase==0,"Host positions the client proxy near the wall");int misses=_misses;net.SendInputToHost(new PlayerInputCommand{EntityId=2,DodgeOrBlockPressed=true,AimDirection=Vector3.right});yield return Wait(()=>Actor(2).ShibaPouncePhase==3&&_misses>misses,"Wall impact reproduces the landing/recovery cue on client");Signal("wall-client");yield return Wait(()=>Seen("done"),"Both real processes finish the pounce/bite scenario");
            }
            net.OnClientReceiveSnapshot-=Snapshot;Check(_warnings.Count==0,"Shiba KCP finishes without runtime warnings/errors");
#else
            Check(false,"ENABLE_MIRROR required");yield break;
#endif
        }
    }
}
