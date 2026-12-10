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
    public sealed class SquirrelGreedNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string role,error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted,_cues;private WorldSnapshot _snapshot;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[NUT KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private void Draft(DraftSnapshot s)=>_draft=s;private void Snapshot(WorldSnapshot s)=>_snapshot=s;private void Cue(AnimalAbilityCue c){if(c.Kind==115)_cues++;}
        private IEnumerator Wait(Func<bool> condition,string text){float deadline=Time.unscaledTime+25;while(!condition()&&Time.unscaledTime<deadline){if(!_host&&_draft.Active&&_submitted!=_draft.DraftId&&_draft.OfferA>0){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(condition(),text);}
        private EntitySnapshot Actor(int id){if(_snapshot.Entities!=null)foreach(var a in _snapshot.Entities)if(a.EntityId==id)return a;return default;}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaItemBattleSquirrelNetHost"),c=Array.IndexOf(args,"-arenaItemBattleSquirrelNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool pass,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);File.WriteAllText(Path.Combine(_output,"squirrel-greed-network-result.json"),JsonUtility.ToJson(new Report{passed=pass&&_warnings.Count==0,role=_host?"host":"client",error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(pass&&_warnings.Count==0?0:1);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17808;net.OnClientReceiveSnapshot+=Snapshot;var bars=FindFirstObjectByType<WorldHealthBarView>();
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1001);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1003&&net.Lobby.Slot2.IsReady,"Squirrel client joins the real lobby");Check(net.StartLobbyMatch(),"Host starts the Q-prop match");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both humans complete draft");CatCombatTuning.Current.EnableInstinctSlaps=false;
                foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ItemBattleBatch2SmokeCheck.Reset(a,new Vector3(-9+a.EntityId*3,0,-8));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();ItemBattleBatch1SmokeCheck.ClearItems();var guest=world.Animals[1];var host=world.Animals[0];ItemBattleBatch2SmokeCheck.Reset(guest,Vector3.zero);ItemBattleBatch2SmokeCheck.Reset(host,Vector3.forward*5);guest.ApplyHpDelta(-40);float hp=guest.CurrentHp;
                SquirrelGreedSmokeCheck.Collect(guest,3);Check(guest.Squirrel.StoredNuts==3&&guest.CurrentHp==hp,"Host stash of three nuts does not heal");yield return Wait(()=>Seen("three-client"),"Client sees normal three-nut badge via existing byte");SquirrelGreedSmokeCheck.Collect(guest,1);yield return Wait(()=>Seen("four-client"),"Client sees alarm exactly at four nuts");SquirrelGreedSmokeCheck.Collect(guest,1);var chair=ArenaFactory.CreateItem(2001,guest.transform.position);guest.EquipItem(chair);Signal("eat-ready");
                yield return Wait(()=>guest.Squirrel.StoredNuts==0,"Client E input consumes the host-authoritative stash");Check(Mathf.Abs(guest.CurrentHp-hp-30)<.001f&&ReferenceEquals(guest.HeldItem,chair),"Five nuts heal exactly thirty and preserve the held weapon");yield return Wait(()=>Seen("healed-client"),"Client gets HP, empty cheeks, hidden badge and reliable swallow cue");SquirrelGreedSmokeCheck.Collect(guest,4);yield return Wait(()=>Seen("refill-client"),"Alarm can appear again after refilling");
                var hit=new DamageContext();hit.Reset(host,guest,0,1,EDamageTag.Physical,Vector3.forward,0,true);hit.FeedbackKind=EHitFeedbackKind.HeavyMelee;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);Check(guest.Squirrel.StoredNuts==0,"A real heavy hit still spills all stored chestnuts");yield return Wait(()=>Seen("spill-client"),"Client sees spill pickups and cleared badge");Signal("done");yield return new WaitForSeconds(.3f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Client connects over real KCP");net.PickLobbyAnimal(1003);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five actor proxies enter combat");
                yield return Wait(()=>Actor(2).StoredNuts==3&&bars.NutBadgeVisible(2)&&bars.NutLabel(2).text=="3","StoredNuts=3 drives the client head badge");Check(bars.NutLabel(2).color.r<.9f,"Three nuts are not red alarm");Signal("three-client");yield return Wait(()=>Actor(2).StoredNuts==4&&bars.NutLabel(2).text=="4"&&bars.NutLabel(2).color.r>.99f,"At four the existing byte produces a scarlet alarm");Check(bars.NutLabel(2).rectTransform.parent.localScale.x>1.05f,"Alarm badge scales and shakes on client");Signal("four-client");
                yield return Wait(()=>Seen("eat-ready")&&Actor(2).StoredNuts==5,"Client receives five-nut inventory before E");float before=Actor(2).Hp;Check(!entry.Replicator.GetProxy(2).Squirrel.TrySwallow(),"Client proxy cannot heal itself authoritatively");net.SendInputToHost(new PlayerInputCommand{EntityId=2,InteractPressed=true,AimDirection=Vector3.forward});yield return Wait(()=>Actor(2).StoredNuts==0&&Mathf.Abs(Actor(2).Hp-before-30)<.001f&&!bars.NutBadgeVisible(2)&&_cues>0,"E roundtrip synchronizes thirty HP, empty cheeks and swallow cue115");Signal("healed-client");
                yield return Wait(()=>Actor(2).StoredNuts==4&&bars.NutBadgeVisible(2),"Refill restores client red alarm");Signal("refill-client");yield return Wait(()=>Actor(2).StoredNuts==0&&!bars.NutBadgeVisible(2)&&_snapshot.Items!=null&&_snapshot.Items.Exists(i=>i.ItemConfigId==2205),"Heavy hit keeps the old visible spill flow");Signal("spill-client");yield return Wait(()=>Seen("done"),"Host and client finish feast validation");
            }
            net.OnClientReceiveSnapshot-=Snapshot;Check(_warnings.Count==0,"Squirrel KCP finishes with zero warnings/errors");
#else
            Check(false,"ENABLE_MIRROR required");yield break;
#endif
        }
    }
}
