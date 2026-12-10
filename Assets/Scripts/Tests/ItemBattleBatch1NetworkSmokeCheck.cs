using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
    public sealed class ItemBattleBatch1NetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string role,error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private readonly int[] _cues=new int[106];private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;private WorldSnapshot _snapshot;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[ITEM BATTLE KCP PASS] "+text);}
        private void Log(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private void Draft(DraftSnapshot s)=>_draft=s;private void Snapshot(WorldSnapshot s)=>_snapshot=s;private void Cue(AnimalAbilityCue c){if(c.Kind>=100&&c.Kind<_cues.Length)_cues[c.Kind]++;}
        private IEnumerator Wait(Func<bool> condition,string text)
        {
            float deadline=Time.unscaledTime+25;while(!condition()&&Time.unscaledTime<deadline)
            {if(!_host&&_draft.Active&&_submitted!=_draft.DraftId&&_draft.OfferA>0){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(condition(),text);
        }
        private EntitySnapshot Actor(int id){if(_snapshot.Entities!=null)foreach(var s in _snapshot.Entities)if(s.EntityId==id)return s;return default;}
        private ActivePropSnapshot Effect(byte kind){for(int i=0;i<_snapshot.ActiveProps.Count;i++){var s=_snapshot.ActiveProps.Get(i);if(s.Kind==kind)return s;}return default;}
        private void Use()=>GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand{EntityId=GameEntry.Instance.NetService.LocalEntityId,AimDirection=Vector3.forward,UseActivePropPressed=true});
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaItemBattleBatch1NetHost"),c=Array.IndexOf(args,"-arenaItemBattleBatch1NetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool pass,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);File.WriteAllText(Path.Combine(_output,"item-battle-batch1-network-result.json"),JsonUtility.ToJson(new Report{passed=pass&&_warnings.Count==0,role=_host?"host":"client",error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(pass&&_warnings.Count==0?0:1);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17806;
            Check(ItemBattleRules.Enabled,"This KCP pair runs production rules without the legacy fixture switch");net.OnClientReceiveSnapshot+=Snapshot;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1001);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1004&&net.Lobby.Slot2.IsReady,"Cat guest joins and readies through the real KCP lobby");Check(net.StartLobbyMatch(),"Host starts item-battle match");
                Check(Array.TrueForAll(entry.Match.OfferedCards,ItemBattleRules.IsDraftProp),"Host only offers active props to all humans");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both humans finish the new draft");
                CatCombatTuning.Current.EnableInstinctSlaps=false;foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ItemBattleBatch1SmokeCheck.Reset(a,new Vector3(-9+a.EntityId*3,0,8));}
                world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();ItemBattleBatch1SmokeCheck.ClearItems();var system=ItemBattleWorldController.FindHost();var host=world.Animals[0];var guest=world.Animals[1];
                ItemBattleBatch1SmokeCheck.Reset(guest,Vector3.zero);ItemBattleBatch1SmokeCheck.Reset(host,Vector3.forward*1.5f);ArenaFactory.CreateItem(2501,new Vector3(.65f,.7f,0));Signal("pickup-ready.txt");
                yield return Wait(()=>guest.ActiveProp.ItemId==2501&&guest.HeldItem==null&&!world.Items.Exists(item=>item&&item.ItemConfigId==2501),"Guest E command equips glue into Q and retires the ground icon");
                yield return Wait(()=>guest.ActiveProp.UsesRemaining==1&&guest.ActiveProp.GlueRemaining>0&&host.ActiveProp.GlueSlowRemaining>0,"Guest Q travels through ClientInputMsg and starts authoritative glue/slow");Check(guest.ActiveProp.CooldownRemaining>0,"Authoritative glue CD begins");yield return Wait(()=>Seen("glue-client.txt"),"Guest sees Q count, cooldown, liquid pool and slow state");
                system.TickWorld(6);ItemBattleBatch1SmokeCheck.Reset(guest,Vector3.zero);ItemBattleBatch1SmokeCheck.Reset(host,Vector3.forward*3);guest.ActiveProp.Equip(2502);float hp=host.CurrentHp;Signal("taser-ready.txt");
                yield return Wait(()=>host.ActiveProp.TaserRemaining>0,"Guest Q hits with the real taser");Check(Mathf.Abs(hp-host.CurrentHp-4)<.01f&&!host.CanBeLifted,"Host receives four HP and unliftable stun");yield return Wait(()=>Seen("taser-client.txt"),"Guest receives electric stun and char/frizz snapshots plus reliable cue");
                system.TickWorld(2);ItemBattleBatch1SmokeCheck.Reset(guest,Vector3.zero);ItemBattleBatch1SmokeCheck.Reset(host,Vector3.forward*4);guest.ActiveProp.Equip(2503);hp=host.CurrentHp;Signal("rocket-ready.txt");
                yield return Wait(()=>host.ActiveProp.IsRocketRiding,"Guest rocket projectile hits the host animal");Check(host.IsInvulnerable&&!host.CanAct,"Host owns the protected rocket flight");yield return Wait(()=>Seen("rocket-client.txt"),"Guest sees synchronized rising animal and protected flight");
                yield return Wait(()=>!host.ActiveProp.IsRocketRiding&&host.ActiveProp.CharredRemaining>0,"Rocket explodes at apex and restores falling physics");Check(Mathf.Abs(hp-host.CurrentHp-8)<.01f,"Network rocket deals exactly eight damage");yield return Wait(()=>Seen("firework-client.txt"),"Guest receives reliable fireworks and five-second charred state");yield return new WaitForSeconds(1.7f);
                system.TickWorld(2);ItemBattleBatch1SmokeCheck.Reset(guest,Vector3.zero);ItemBattleBatch1SmokeCheck.Reset(host,Vector3.forward*2.2f);guest.ActiveProp.Equip(2504);hp=host.CurrentHp;float selfHp=guest.CurrentHp;Signal("tnt-ready.txt");
                yield return Wait(()=>system.HasActiveTnt,"Guest Q launches the authoritative landing grenade");
                yield return Wait(()=>Seen("tnt-client.txt"),"Guest renders the airborne grenade, landing warning and remaining Q charges");yield return Wait(()=>guest.ActiveProp.CharredRemaining>0&&host.ActiveProp.CharredRemaining>0&&!system.HasActiveTnt,"The landing grenade detonates and hits both caster and enemy");
                Check(Mathf.Abs(hp-host.CurrentHp-22)<.01f&&Mathf.Abs(selfHp-guest.CurrentHp-22)<.01f,"Network TNT retains full friendly-fire 22 damage");yield return Wait(()=>Seen("explosion-client.txt"),"Guest sees TNT explosion, HP loss, char/frizz and reliable impact cue");
                system.TickWorld(2);ItemBattleBatch1SmokeCheck.Reset(guest,Vector3.zero);ItemBattleBatch1SmokeCheck.Reset(host,Vector3.forward*5);guest.ActiveProp.Equip(2505);hp=guest.CurrentHp;Signal("trap-ready.txt");
                yield return Wait(()=>Seen("trap-armed-client.txt"),"Guest observes the same armed ground trap");ItemBattleBatch1SmokeCheck.Reset(guest,Vector3.forward*1.1f);yield return Wait(()=>guest.ActiveProp.RootedRemaining>0,"Host trap scanning catches its own caster");
                Check(Mathf.Abs(hp-guest.CurrentHp-10)<.01f&&!guest.Attack.TryDefend(),"Trap applies ten self-damage and forbids dodge on host");yield return Wait(()=>Seen("root-client.txt"),"Guest receives rooted self and trap removal");yield return Wait(()=>guest.ActiveProp.RootedRemaining<=0,"Host root expires");Signal("done.txt");yield return new WaitForSeconds(.3f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Client connects over KCP");net.PickLobbyAnimal(1004);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Client finishes active-prop draft and receives five proxies");
                Check(ItemBattleRules.IsDraftProp(_draft.OfferA)&&ItemBattleRules.IsDraftProp(_draft.OfferB)&&ItemBattleRules.IsDraftProp(_draft.OfferC),"Client offer packet contains only 3101…3105");
                yield return Wait(()=>Seen("pickup-ready.txt")&&_snapshot.Items!=null&&_snapshot.Items.Exists(item=>item.ItemConfigId==2501),"Client sees the single ground glue icon");net.SendInputToHost(new PlayerInputCommand{EntityId=net.LocalEntityId,InteractPressed=true,AimDirection=Vector3.forward});
                yield return Wait(()=>Actor(2).ActivePropId==2501&&Actor(2).ActivePropUses==2&&!_snapshot.Items.Exists(item=>item.ItemConfigId==2501),"Cat client E updates Q without holding an item");Use();
                yield return Wait(()=>Actor(2).GlueRemaining>0&&Actor(2).ActivePropUses==1&&Actor(2).ActivePropCooldown>0&&Effect(1).RuntimeId>0&&Actor(1).GlueSlowRemaining>0,"Glue pool, slow, charges and cooldown synchronize to client");Signal("glue-client.txt");
                yield return Wait(()=>Seen("taser-ready.txt")&&Actor(2).ActivePropId==2502,"Client receives taser Q loadout");Use();yield return Wait(()=>Actor(1).TaserRemaining>0&&Actor(1).CharredRemaining>0&&Actor(1).FrizzedRemaining>0&&_cues[101]>0,"Client receives one-second electrical action plus shared char/frizz and reliable cue101");Signal("taser-client.txt");
                yield return Wait(()=>Seen("rocket-ready.txt")&&Actor(2).ActivePropId==2503,"Client receives rocket Q loadout");Use();yield return Wait(()=>Actor(1).RocketRemaining>.1f&&Actor(1).Position.y>2,"Client sees authoritative rocket ascension");Check(entry.Replicator.GetProxy(1).Body.isKinematic&&!ArenaWorld.IsAuthoritative,"Client keeps proxy physics disabled during rocket flight");Signal("rocket-client.txt");
                yield return Wait(()=>Actor(1).RocketRemaining<=0&&Actor(1).CharredRemaining>0&&_cues[103]>0&&Effect(7).RuntimeId>0,"Client sees actual pooled multicolour apex fireworks plus cue103 and charred fall");Signal("firework-client.txt");
                yield return Wait(()=>Seen("tnt-ready.txt")&&Actor(2).ActivePropId==2504,"Client receives TNT Q loadout");float before=Actor(2).Hp;net.SendInputToHost(new PlayerInputCommand{EntityId=2,UseActivePropPressed=true,AimDirection=Vector3.forward,HasAimPoint=true,AimWorldPoint=Vector3.forward*1.2f});yield return Wait(()=>Effect(4).RuntimeId>0&&Effect(4).Remaining>0&&Actor(2).ActivePropUses==2,"Client renders a landing-point grenade and two remaining zero-CD charges");Signal("tnt-client.txt");
                yield return Wait(()=>Actor(2).Hp<=before-ItemBattleTuning.Current.TntDamage&&Actor(2).CharredRemaining>0&&Actor(1).FrizzedRemaining>0&&_cues[104]>0,"Client sees owner-inclusive 22 damage, explosion and charred/frizzed actors");Signal("explosion-client.txt");
                yield return Wait(()=>Seen("trap-ready.txt")&&Actor(2).ActivePropId==2505,"Client receives trap Q loadout");Use();yield return Wait(()=>Effect(5).RuntimeId>0&&Effect(5).Age>=ItemBattleTuning.Current.TrapArmDelay,"Client receives trap armed after the same 0.6-second grace");Signal("trap-armed-client.txt");
                yield return Wait(()=>Actor(2).RootedRemaining>0&&Effect(5).RuntimeId==0&&_cues[105]>0,"Client sees self-root, closed trap removal and cue105");Check(entry.Replicator.GetProxy(2).ActiveProp.BlocksDodge,"Client presentation reports the same dodge lock");Signal("root-client.txt");yield return Wait(()=>Seen("done.txt")&&Actor(2).RootedRemaining<=0,"Client root clears with host timer");
                var pools=FindObjectsByType<ItemBattleWorldController>(FindObjectsSortMode.None);Check(pools.Length==1&&pools[0].transform.parent.name==ArenaSceneLayers.Interactables,"All client active effects stay under the client Interactables cleanup scope");
            }
            net.OnClientReceiveSnapshot-=Snapshot;Check(_warnings.Count==0,"Production KCP batch1 completed without runtime warnings/errors");
#else
            Check(false,"ENABLE_MIRROR required");yield break;
#endif
        }
    }
}
