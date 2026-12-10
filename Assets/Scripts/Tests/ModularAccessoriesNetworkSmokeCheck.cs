using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class ModularAccessoriesNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string role,error;public string[] checks,warnings;}
        private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted,_breakEvents;private readonly List<string> _checks=new(),_warnings=new();
        private static CosmeticLoadout Costume=>new(){HeadTopSlot=2,FaceEyeSlot=1,NeckCollarSlot=2,BackPropSlot=1};
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[WARDROBE KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void OnDraft(DraftSnapshot e)=>_draft=e;private void OnBreak(CosmeticAppearanceEvent e){if(e.PlayBreak&&e.EntityId==2)_breakEvents++;}
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private IEnumerator Wait(Func<bool> predicate,string text,float timeout=25){float until=Time.unscaledTime+timeout;while(!predicate()&&Time.unscaledTime<until){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(predicate(),text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaAccessoriesNetHost"),c=Array.IndexOf(args,"-arenaAccessoriesNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(OnDraft);EventBus.Instance.Subscribe<CosmeticAppearanceEvent>(OnBreak);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){if(!passed){var net=GameEntry.Instance.NetService;var a=_host?ArenaWorld.Instance.Animals.Count>1?ArenaWorld.Instance.Animals[1]:null:GameEntry.Instance.Replicator.GetProxy(2);var b=_host?ArenaWorld.Instance.LocalPlayer:GameEntry.Instance.Replicator.GetProxy(1);error+=" Actor1="+(b?b.Cosmetics.Packed:0)+" Actor2="+(a?a.Cosmetics.Packed:0)+" Lobby1="+net.Lobby.Slot1.Cosmetics.Packed+" Lobby2="+net.Lobby.Slot2.Cosmetics.Packed+" Expected="+Costume.Packed;}Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(OnDraft);EventBus.Instance.Unsubscribe<CosmeticAppearanceEvent>(OnBreak);File.WriteAllText(Path.Combine(_output,"accessories-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,role=_host?"host":"client",error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Calm(ArenaWorld world){foreach(var actor in world.Animals){var ai=actor.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(actor,new Vector3(-10+actor.EntityId*4,0,-7));}world.ClearInputs();}
        private static void Hit(AnimalEntity attacker,AnimalEntity target){var c=new DamageContext();c.Reset(attacker,target,0,1,EDamageTag.Physical,Vector3.right,0);c.CanBeBlocked=false;c.FeedbackKind=EHitFeedbackKind.HeavyMelee;DamagePipeline.Resolve(c);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;CatCombatTuning.Current.EnableInstinctSlaps=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17793;var wardrobe=ArenaWardrobeSystem.Instance;wardrobe.AwardMatch("net-four-slot-a",true,11);wardrobe.AwardMatch("net-four-slot-b",true,11);for(int slot=0;slot<4;slot++)Check(wardrobe.TryPurchaseAndEquipAccessory((ECosmeticSlot)slot,Costume.Get((ECosmeticSlot)slot)),"The real wardrobe unlock/equip action selects network slot "+slot);
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");yield return null;net.PickLobbyCosmetics(Costume);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.Cosmetics.Equals(Costume)&&net.Lobby.Slot2.IsReady,"Reliable client selection fills all four lobby slots");Check(net.Lobby.Slot1.Cosmetics.Equals(Costume),"The host keeps an independent four-slot loadout");Check(net.StartLobbyMatch(),"The equipped room starts normally");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both humans complete the progressive draft");Calm(world);Debug.Log("[WARDROBE TRACE] Host spawn "+world.Animals[0].Cosmetics.Packed+" / "+world.Animals[1].Cosmetics.Packed+" room "+net.Lobby.Slot1.Cosmetics.Packed+" / "+net.Lobby.Slot2.Cosmetics.Packed);yield return Wait(()=>Seen("equipped-client.txt"),"The guest reconstructs every actor accessory from world snapshots");
                var player=world.Animals[1];player.EquipItem(ArenaFactory.CreateItem(2001,player.transform.position));Signal("weapon.txt");yield return Wait(()=>Seen("weapon-client.txt"),"The client HUD derives weapon context from the host item-holder snapshot");Hit(world.Animals[0],player);yield return Wait(()=>Seen("broken-client.txt"),"Reliable break feedback and persistent four-byte damage agree on the client");
                typeof(MatchFlowController).GetField("<PhaseTimer>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(entry.Match,30f);Signal("frenzy.txt");yield return Wait(()=>Seen("frenzy-client.txt"),"The thirty-second warning follows authoritative time on the guest");Check(Mathf.Abs(world.RoundRoot.GetComponent<ArenaItemSpawner>().EffectiveSpawnMultiplier-1.6f)<.001f,"Only the host accelerates the real item spawner");
                for(int round=1;round<=3;round++)
                {
                    if(round==3){entry.Match.Scores[2]=100;Hit(world.Animals[0],world.Animals[1]);Signal("final-break.txt");yield return Wait(()=>Seen("final-break-client.txt"),"The final-round break reaches the guest before podium creation");}
                    world.FinishByHealth();if(round<3){entry.Match.AdvanceRound();XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat&&entry.Match.CurrentRound==round+1,"Round "+(round+1)+" restores intact selections");Calm(world);Check(world.Animals[1].Cosmetics.Equals(Costume),"Round reset repairs all four cosmetics without changing the lobby selection");}
                }
                yield return Wait(()=>Seen("podium-client.txt"),"The actual client podium retains the complete damaged loadout");Check(net.ReturnToLobby(),"The session returns to its lobby without a disconnect");yield return Wait(()=>Seen("lobby-client.txt"),"Both humans keep their four-slot selections for rematch");Signal("done.txt");yield return new WaitForSeconds(.2f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.LocalEntityId==2&&net.Lobby.InLobby,"A real KCP guest joins slot two");net.PickLobbyCosmetics(Costume);net.SetLobbyReady(true);yield return Wait(()=>entry.Match.CurrentPhase==EMatchPhase.Combat&&entry.Replicator.ReplicatedAnimalCount==5,"The guest enters the five-animal round");
                Debug.Log("[WARDROBE TRACE] Client spawn "+entry.Replicator.GetProxy(1).Cosmetics.Packed+" / "+entry.Replicator.GetProxy(2).Cosmetics.Packed+" room "+net.Lobby.Slot1.Cosmetics.Packed+" / "+net.Lobby.Slot2.Cosmetics.Packed);yield return Wait(()=>entry.Replicator.GetProxy(2)&&entry.Replicator.GetProxy(2).Cosmetics.Equals(Costume)&&entry.Replicator.GetProxy(1).Cosmetics.Equals(Costume),"Both human outfits use all four bytes on a pure client");var actor=entry.Replicator.GetProxy(2);Check(actor.Body.isKinematic&&!ArenaWorld.IsAuthoritative,"Cosmetics never give the client physical authority");Signal("equipped-client.txt");
                yield return Wait(()=>Seen("weapon.txt")&&GetComponent<CombatGuidanceView>().HintCaption=="左键拍打 / 右键蓄力扔出","The client sees the actual held-weapon dynamic controls");Signal("weapon-client.txt");yield return Wait(()=>CosmeticLoadout.Damage(actor.Cosmetics.HeadTopSlot)==2&&CosmeticLoadout.Damage(actor.Cosmetics.FaceEyeSlot)==1&&_breakEvents>0,"The reliable event plays the flight while snapshots retain crooked glasses");
                var broken=actor.Cosmetics;actor.SetCosmetics(default);yield return Wait(()=>actor.Cosmetics.Equals(broken),"A subsequent snapshot restores all broken slots without depending on past events");for(int i=0;i<30;i++)actor.Hat.TickPresentation(.001f);long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)actor.Hat.TickPresentation(.001f);Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Warm pure-client attachment and accessory-flight ticks allocate zero managed bytes");Signal("broken-client.txt");
                yield return Wait(()=>Seen("frenzy.txt")&&GetComponent<CombatGuidanceView>().FrenzyActive&&!GetComponent<CombatGuidanceView>().HintVisible,"The guest derives frenzy and expired tutorial state from the host clock");Signal("frenzy-client.txt");yield return Wait(()=>Seen("final-break.txt")&&entry.Match.CurrentRound==3&&CosmeticLoadout.Damage(entry.Replicator.GetProxy(2).Cosmetics.FaceEyeSlot)==1,"The final round receives the same damaged state");Signal("final-break-client.txt");
                yield return Wait(()=>entry.Match.CurrentPhase==EMatchPhase.MatchSummary&&MatchPodiumPresenter.Instance.IsActive,"The remote three-round remains podium opens");var remains=MatchPodiumPresenter.Instance.GetRemains(2);Check(remains.Cosmetics.Packed==broken.Packed,"All four final damage bytes survive the network podium snapshot");bool glasses=false;foreach(var t in MatchPodiumPresenter.Instance.PodiumRoot.GetComponentsInChildren<Transform>())if(t.name=="PodiumAccessory_FaceEyeSlot")glasses=true;Check(glasses,"Crooked accessory patches exist on the real frozen client podium");Signal("podium-client.txt");yield return Wait(()=>net.Lobby.InLobby&&net.IsConnected,"The guest returns without reconnecting");Check(net.Lobby.Slot2.Cosmetics.Equals(Costume),"Lobby selections remain intact after battle damage");Signal("lobby-client.txt");yield return Wait(()=>Seen("done.txt"),"The host completes the equipped rematch loop");
            }
            Check(_warnings.Count==0,"Real four-slot KCP combat emitted no runtime warnings");
#else
            Check(false,"ENABLE_MIRROR is required");yield break;
#endif
        }
    }
}
