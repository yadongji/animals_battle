using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class SpecializedCombatNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error,role;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[SPECIES COMBAT KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Draft(DraftSnapshot draft)=>_draft=draft;
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private IEnumerator Wait(Func<bool> predicate,string text){float until=Time.unscaledTime+20;while(!predicate()&&Time.unscaledTime<until){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(predicate(),text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaSpecializedCombatNetHost"),c=Array.IndexOf(args,"-arenaSpecializedCombatNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);File.WriteAllText(Path.Combine(_output,"specialized-combat-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,role=_host?"host":"client",checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17798;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1002);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1001&&net.Lobby.Slot2.IsReady,"Two humans prepare dog versus panda in the real KCP lobby");Check(net.StartLobbyMatch(),"Host starts the authoritative match");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Human drafts both complete");
                foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(a,new Vector3(-10+a.EntityId*4,0,8));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;
                var dog=world.Animals[0];var target=world.Animals[1];var rooster=world.Animals[4]; foreach(var actor in world.Animals)Check(actor.transform.parent==world.RoundRoot.Find(ArenaSceneLayers.Characters)&&actor.gameObject.layer==8&&actor.CompareTag(ArenaSceneLayers.TagCharacter),"Host actor is within the shared character group: "+actor.EntityId);foreach(var item in world.Items)Check(item.transform.parent==world.RoundRoot.Find(ArenaSceneLayers.Interactables)&&item.gameObject.layer==9&&item.CompareTag(ArenaSceneLayers.TagInteractable),"Host item is within the shared interactable group");
                AllStarCombatSmokeCheck.Stand(dog,Vector3.zero);AllStarCombatSmokeCheck.Stand(target,Vector3.forward*1.2f);Check(dog.Attack.TryAttack()&&dog.Beetle.IsBiting,"A real authoritative dog attack attaches to the remote human");
                yield return Wait(()=>Seen("attachment-seen.txt")&&dog.Beetle.BiteEscapeClicks==0,"Client observes the one-click bite before the third-party interrupt");
                var hit=new DamageContext();hit.Reset(world.Animals[2],target,0,1,EDamageTag.Physical,Vector3.forward,0,true);DamagePipeline.Resolve(hit);Check(!dog.Beetle.IsBiting,"Third-party hit on victim instantly releases the authoritative dog");yield return Wait(()=>Seen("released-client.txt"),"Release and prompt removal arrive on the guest");
                AllStarCombatSmokeCheck.Stand(dog,Vector3.zero);AllStarCombatSmokeCheck.Stand(target,Vector3.forward*1.2f);dog.Attack.Tick(10);Check(dog.Attack.TryAttack(),"A fresh attack can start a new bite after release");Signal("second-bite.txt");yield return Wait(()=>Seen("single-click.txt")&&!dog.Beetle.IsBiting,"One genuine guest click throw off the dog");
                Check(dog.Beetle.BiteEscapeClicks==1&&!dog.Body.isKinematic,"Host restores the dog's dynamic rigidbody and exact final counter");yield return Wait(()=>Seen("single-release-client.txt"),"Second release arrives on the guest");
                foreach(var a in world.Animals)AllStarCombatSmokeCheck.Stand(a,new Vector3(-10+a.EntityId*4,0,8));AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(target,Vector3.forward*5);AllStarCombatSmokeCheck.Stand(world.Animals[2],Vector3.right*6);rooster.Attack.Tick(10);float hp=target.CurrentHp;rooster.Attack.TryAttack();rooster.Seagull.TriggerRoosterFootKick(2);
                yield return Wait(()=>target.CurrentHp<hp,"Host basketball projectile hits the distant target");yield return Wait(()=>Seen("shoulder-client.txt"),"Guest renders the preserved shoulder channel and afterimages for return-strike presentation");Signal("done.txt");yield return new WaitForSeconds(.3f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Guest joins the KCP lobby");net.PickLobbyAnimal(1001);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five client-only proxies arrive"); var scope=GameObject.Find("客户端同步实体").transform;Check(scope.parent.name==ArenaSceneLayers.CharacterContainer&&scope.Find(ArenaSceneLayers.Characters)&&scope.Find(ArenaSceneLayers.Interactables),"Client keeps both groups in one presentation scope");foreach(var actor in world.Animals)Check(actor.transform.parent==scope.Find(ArenaSceneLayers.Characters)&&actor.gameObject.layer==8&&actor.CompareTag(ArenaSceneLayers.TagCharacter),"Client actor tag/layer and group: "+actor.EntityId);foreach(var item in scope.GetComponentsInChildren<ThrowableItemBase>(true))Check(item.transform.parent==scope.Find(ArenaSceneLayers.Interactables)&&item.gameObject.layer==9&&item.CompareTag(ArenaSceneLayers.TagInteractable),"Client item tag/layer and group");
                var dog=entry.Replicator.GetProxy(1);var target=entry.Replicator.GetProxy(2);Check(!ArenaWorld.IsAuthoritative&&dog.Body.isKinematic,"Guest never runs dog authority or dynamic physics");
                yield return Wait(()=>dog.Beetle.IsBiting&&dog.Beetle.BiteTarget==target,"Appended snapshot resolves the replicated dog and target references");
                yield return Wait(()=>dog.Beetle.BiteTimer>0&&dog.Beetle.BiteEscapeRequired==1,"Finite bite duration and required click count are synchronized");
                Signal("attachment-seen.txt");yield return Wait(()=>!dog.Beetle.IsBiting,"Third-party release arrives through the next world snapshot");yield return null;Check(!FindFirstObjectByType<WorldBiteEscapePromptView>().IsVisible(2),"Guest LMB badge clears on release");Signal("released-client.txt");
                yield return Wait(()=>Seen("second-bite.txt")&&dog.Beetle.IsBiting,"Guest receives a second independent bite");for(int i=1;i<=1;i++){net.SendInputToHost(new PlayerInputCommand{EntityId=2,AttackPressed=true,AimDirection=Vector3.forward});int clicks=i;yield return Wait(()=>dog.Beetle.BiteEscapeClicks==clicks,"Guest clicks reach the finite one-click escape: "+i);}Signal("single-click.txt");yield return Wait(()=>!dog.Beetle.IsBiting,"One-click escape clears the remote target attachment");Signal("single-release-client.txt");
                var rooster=entry.Replicator.GetProxy(5);yield return Wait(()=>rooster.Seagull.IsRoosterKicking,"Existing kick snapshot drives the remote shoulder window");yield return Wait(()=>rooster.GetComponent<RoosterCombatPresentation>().Trail.VisibleLayers==3,"Three pooled remote rooster afterimages become visible");Check(GetComponent<PaperPalmSwingVFX>().LastKind!=PaperPalmSwingVFX.SwingKind.RoosterSidewave,"A ranged shot does not recreate the removed left-side melee fan");Signal("shoulder-client.txt");yield return Wait(()=>Seen("done.txt"),"Host completes the shared combat test");
            }
            Check(_warnings.Count==0,"Specialized combat KCP integration emitted zero warnings");
#else
            Check(false,"ENABLE_MIRROR is required");yield break;
#endif
        }
    }
}
