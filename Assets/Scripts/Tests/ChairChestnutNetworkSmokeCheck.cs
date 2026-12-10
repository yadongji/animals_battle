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
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class ChairChestnutNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error,role;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[CHAIR CHESTNUT KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Draft(DraftSnapshot draft)=>_draft=draft;
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private IEnumerator Wait(Func<bool> predicate,string text){float until=Time.unscaledTime+20;while(!predicate()&&Time.unscaledTime<until){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(predicate(),text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaChairChestnutNetHost"),c=Array.IndexOf(args,"-arenaChairChestnutNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);File.WriteAllText(Path.Combine(_output,"chair-chestnut-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,role=_host?"host":"client",checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private WorldSnapshot _snapshot;private int _stuffCues,_slipCues;
        private void Snapshot(WorldSnapshot value)=>_snapshot=value;
        private void Cue(AnimalAbilityCue value){if(value.Kind==54)_stuffCues++;if(value.Kind==62)_slipCues++;}
        private int NutCount{get{int count=0;if(_snapshot.Items!=null)foreach(var item in _snapshot.Items)if(item.ItemConfigId==2205)count++;return count;}}
        private ItemSnapshot FruitState{get{if(_snapshot.Items!=null)foreach(var item in _snapshot.Items)if(item.ItemConfigId==2102)return item;return default;}}
        private float NutRadius{get{float sum=0;int count=0;if(_snapshot.Items!=null)foreach(var item in _snapshot.Items)if(item.ItemConfigId==2205){sum+=Vector3.ProjectOnPlane(item.Position,Vector3.up).magnitude;count++;}return count>0?sum/count:0;}}
        private static void ClearItems(){var items=ArenaWorld.Instance.Items;for(int i=items.Count-1;i>=0;i--){var item=items[i];if(!item)continue;ArenaWorld.Instance.UnregisterItem(item);item.gameObject.SetActive(false);Destroy(item.gameObject);}}
        private static void Reset(AnimalEntity a,Vector3 p){AllStarCombatSmokeCheck.Stand(a,p);a.ApplyHpDelta(10000);a.SpecialGauge=0;a.ComedyProps.SetBrokenChairRemaining(0);a.VisualRig.PaperVisual.ResetComedyPresentation();}
        private static void Nut(Vector3 p){p.y=.18f;var item=ArenaFactory.CreateItem(2205,p);item.Body.position=p;item.Body.linearVelocity=Vector3.zero;}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17802;
            net.OnClientReceiveSnapshot+=Snapshot;EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1001);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1002&&net.Lobby.Slot2.IsReady,"Real panda host and dog guest prepare in the unchanged lobby");Check(net.StartLobbyMatch(),"Host starts the shared match");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both players finish draft");
                CatCombatTuning.Current.EnableInstinctSlaps=false;foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Reset(a,new Vector3(-9+a.EntityId*3,0,8));}var spawn=world.RoundRoot.GetComponent<ArenaItemSpawner>();spawn.enabled=false;ClearItems();
                var panda=world.Animals[0];var dog=world.Animals[1];var squirrel=world.Animals[2];var cat=world.Animals[3];Reset(panda,Vector3.zero);Reset(dog,Vector3.forward*1.5f);panda.EquipItem(ArenaFactory.CreateItem(2001,panda.transform.position));panda.Attack.Tick(10);
                yield return Wait(()=>Seen("chair-ready.txt"),"Guest is ready to receive the chair event");Check(panda.Attack.TryAttack(),"Authoritative held chair performs its real delayed strike");yield return Wait(()=>Seen("chair-client.txt"),"Guest sees full-size lying body, upright head and trembling pop eyes");
                var hit=new DamageContext();hit.Reset(panda,dog,0,0,EDamageTag.Physical,Vector3.forward,0);hit.ActionId=12;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);yield return Wait(()=>Seen("book-client.txt"),"Book crush cancels the guest chair pose and restores the legacy pancake");
                ClearItems();foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));spawn.TickChestnuts(.7f);Check(spawn.ChestnutQuotaCount==4,"Host independently seeds four physical chestnuts");yield return Wait(()=>Seen("seed-client.txt"),"Four ordinary item snapshots reach the guest without a new network field");
                ClearItems();Reset(squirrel,Vector3.zero);squirrel.ApplyHpDelta(-10);Nut(Vector3.right*.4f);squirrel.Carry.TickAutoFood();Check(squirrel.Squirrel.StoredNuts==1&&squirrel.CurrentHp==squirrel.MaxHp-10&&squirrel.HeldItem==null,"Host collects one nut without health gain or hand ownership");yield return Wait(()=>Seen("stuff-client.txt"),"Guest sees stuffing animation, enlarged cheeks and cue54 crunch");
                hit.Reset(panda,squirrel,0,1,EDamageTag.Physical,Vector3.forward,0);hit.FeedbackKind=EHitFeedbackKind.HeavyMelee;DamagePipeline.Resolve(hit);yield return Wait(()=>Seen("spill-client.txt"),"Stored-nut loss and physical spilled nut are synchronized");
                ClearItems();foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));Reset(cat,Vector3.zero);Nut(new Vector3(.5f,0,0));Nut(new Vector3(-.4f,0,.35f));Nut(new Vector3(-.25f,0,-.45f));Signal("pile-created.txt");yield return Wait(()=>Seen("pile-client.txt"),"Guest first sees the dense ground pile");
                cat.Body.linearVelocity=Vector3.forward*3;Physics.SyncTransforms();spawn.ScanChestnutSlips();Check(cat.HasStatus(EAnimalStatus.Slipping),"Host alone decides the dense-pile slip");yield return Wait(()=>Seen("slip-client.txt"),"Guest receives slip status, cue62 audio and outward-moving chestnut positions");
                ClearItems();foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));
                ArenaWorldApi.DropItem(2102,4,-4,5);var fruit=(DurianItem)world.Items[0];Signal("airdrop-created.txt");yield return new WaitForSeconds(2);
                Check(fruit&&!fruit.HasBurst&&fruit.IsAvailable&&fruit.Body.IsSleeping(),"Real host airdrop settles intact instead of bursting");Signal("airdrop-landed.txt");
                yield return Wait(()=>Seen("airdrop-client.txt"),"Guest sees the settled supply durian on the unchanged item channel");
                fruit.OnThrown(panda,Vector3.forward*5);fruit.OnHitEntity(dog,dog.VisualRig.HeadAnchor.position);
                Check(fruit.PinnedTo==dog&&fruit.RemainingHits==1,"First genuine host throw still pins the landed supply");yield return Wait(()=>Seen("pin-client.txt"),"Guest receives the same fruit pinned with one hit left");
                typeof(DurianItem).GetField("_pinAge",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(fruit,1.01f);fruit.Pull(dog);
                Check(ReferenceEquals(dog.HeldItem,fruit),"Host pulls the original supply fruit into the victim hand");yield return Wait(()=>Seen("pull-client.txt"),"Guest receives pull/hand ownership without a new protocol field");
                dog.Carry.ReleaseItem();fruit.OnThrown(dog,Vector3.forward*5);fruit.OnHitEntity(panda,panda.VisualRig.HeadAnchor.position);
                Check(fruit.HasBurst&&!world.Items.Contains(fruit),"Second host hit bursts and immediately removes the registry entry");yield return Wait(()=>Seen("burst-client.txt"),"Guest removes the old fruit and receives the new gas zone");
                Signal("done.txt");yield return new WaitForSeconds(.25f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Guest joins KCP");net.PickLobbyAnimal(1002);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five pure-client proxies arrive");var dog=entry.Replicator.GetProxy(2);var paper=dog.VisualRig.PaperVisual;var rig=paper.LayeredRig;Signal("chair-ready.txt");
                yield return Wait(()=>paper.IsChairLaydown&&rig.PopEyeballs.IsActive&&Mathf.Abs(Vector3.Dot(rig.Belly.forward,Vector3.up))>.9f,"Reliable cue60 drives the remote lying body and popping eyes");
                Check(dog.Body.isKinematic&&!ArenaWorld.IsAuthoritative&&paper.PoseRoot.localScale.y>.9f&&!paper.IsPancakePresentation&&Vector3.Dot(rig.Head.up,Vector3.up)>.8f,"Remote pose stays full size, head faces forward and physics remains non-authoritative");Check(Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))<.001f,"Remote shoulder remains welded while the body lies down");Signal("chair-client.txt");
                yield return Wait(()=>paper.IsPancakePresentation&&!paper.IsChairLaydown&&paper.PoseRoot.localScale.y<.5f,"Reliable generic-crush cue preserves book flattening on the same remote victim");Signal("book-client.txt");
                yield return Wait(()=>NutCount==4,"Guest receives all four initial chestnuts");Signal("seed-client.txt");var squirrel=entry.Replicator.GetProxy(3);var ps=squirrel.VisualRig.PaperVisual;var rs=ps.LayeredRig;
                yield return Wait(()=>_stuffCues>0&&squirrel.Squirrel.StoredNuts==1&&ps.StuffMouthProgress>=0&&rs.Head.localScale.x>1.055f,"Existing StoredNuts byte plus cue54 animate remote hands and cheek overshoot");Check(squirrel.HeldItem==null&&squirrel.CurrentHp==squirrel.MaxHp-10&&GetComponent<ArenaCombatAudio>().ChestnutCrunchCount>0,"Guest sees no instant healing, no held nut and a cached stuffing sound");Signal("stuff-client.txt");
                yield return Wait(()=>squirrel.Squirrel.StoredNuts==0&&NutCount>=1,"Heavy hit spills the synchronized stored nut back into the item world");Signal("spill-client.txt");
                yield return Wait(()=>Seen("pile-created.txt")&&NutCount==3,"Guest sees three ready ground chestnuts");Signal("pile-client.txt");var cat=entry.Replicator.GetProxy(4);
                yield return Wait(()=>cat.HasStatus(EAnimalStatus.Slipping)&&_slipCues>0&&NutRadius>.8f,"Host slip decision, reliable sound and outward scatter all arrive at the guest");Check(GetComponent<ArenaCombatAudio>().ChestnutSlipSoundCount>0&&cat.Body.isKinematic,"Guest plays the slip sound and keeps physics disabled");Signal("slip-client.txt");
                yield return Wait(()=>Seen("airdrop-landed.txt")&&FruitState.ItemRuntimeId>0&&!FruitState.IsFlying&&FruitState.Position.y<.6f,"Guest sees a natural durian resting on the floor with both hits intact");
                Check(FruitState.Durability==2&&FruitState.PinnedToEntityId==0&&FruitState.HeldByEntityId==0&&(_snapshot.SmellZones==null||_snapshot.SmellZones.Count==0),"Natural supply causes no remote damage, hand ownership or gas");Signal("airdrop-client.txt");
                yield return Wait(()=>FruitState.PinnedToEntityId==2&&FruitState.Durability==1,"Guest receives the original first-hit pin and reduced durability");Signal("pin-client.txt");
                yield return Wait(()=>FruitState.PinnedToEntityId==0&&FruitState.HeldByEntityId==2,"Guest receives the original fruit after the victim pulls it");Signal("pull-client.txt");
                yield return Wait(()=>FruitState.ItemRuntimeId==0&&_snapshot.SmellZones!=null&&_snapshot.SmellZones.Count>0,"Second hit removes the supply fruit and synchronizes its gas zone");
                Check(!ArenaWorld.IsAuthoritative&&dog.Body.isKinematic,"All client supply transitions remain presentation-only");Signal("burst-client.txt");
                yield return Wait(()=>Seen("done.txt"),"Host completes the shared chair/chestnut/supply test");
            }
            net.OnClientReceiveSnapshot-=Snapshot;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);Check(_warnings.Count==0,"Chair/chestnut KCP produced zero runtime warnings");
#else
            Check(false,"ENABLE_MIRROR is required");yield break;
#endif
        }
    }
}




