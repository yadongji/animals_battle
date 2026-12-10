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
    public sealed class PickupFoodNetworkSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error,role;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_shared;private bool _host;private DraftSnapshot _draft;private int _submitted;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[PICKUP FOOD KCP PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Draft(DraftSnapshot draft)=>_draft=draft;
        private void Signal(string name)=>File.WriteAllText(Path.Combine(_shared,name),"ready");private bool Seen(string name)=>File.Exists(Path.Combine(_shared,name));
        private IEnumerator Wait(Func<bool> predicate,string text){float until=Time.unscaledTime+20;while(!predicate()&&Time.unscaledTime<until){if(!_host&&_draft.Active&&_draft.OfferA>0&&_submitted!=_draft.DraftId){_submitted=_draft.DraftId;GameEntry.Instance.NetService.SubmitCardDraft(_draft.DraftId,new[]{_draft.OfferA});}yield return null;}Check(predicate(),text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int h=Array.IndexOf(args,"-arenaPickupFoodNetHost"),c=Array.IndexOf(args,"-arenaPickupFoodNetClient");if(h<0&&c<0)yield break;_host=h>=0;_output=args[(_host?h:c)+1];_shared=Directory.GetParent(_output).FullName;Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<DraftSnapshot>(Draft);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<DraftSnapshot>(Draft);File.WriteAllText(Path.Combine(_output,"pickup-food-network-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,role=_host?"host":"client",checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private WorldSnapshot _snapshot;private InteractionPromptSnapshot _prompt;private int _mealCues;
        private bool _guestInteract;
        private void Input(PlayerInputCommand command){if(command.EntityId==2&&command.InteractPressed)_guestInteract=true;}
        private void Snapshot(WorldSnapshot s)=>_snapshot=s;private void Prompt(InteractionPromptSnapshot s)=>_prompt=s;private void Cue(AnimalAbilityCue c){if(c.Kind==9)_mealCues++;}
        private bool HasItem(int id,int held){if(_snapshot.Items==null)return false;foreach(var item in _snapshot.Items)if(item.ItemConfigId==id&&item.HeldByEntityId==held)return true;return false;}
        private bool HasHeldFood(){if(_snapshot.Items==null)return false;foreach(var item in _snapshot.Items)if(FoodItemBase.IsFoodId(item.ItemConfigId)&&item.HeldByEntityId!=0)return true;return false;}
        private static void Move(AnimalEntity a,Vector3 p){p.y=a.StandingHeight;a.transform.position=p;a.Body.position=p;a.Body.linearVelocity=Vector3.zero;}
        private IEnumerator Run()
        {
#if ENABLE_MIRROR
            GetComponent<ArenaPlayerInput>().enabled=false;var entry=GameEntry.Instance;var net=(MirrorSteamNetService)entry.NetService;var world=ArenaWorld.Instance;FindFirstObjectByType<kcp2k.KcpTransport>().port=17800;
            net.OnClientReceiveSnapshot+=Snapshot;EventBus.Instance.Subscribe<InteractionPromptSnapshot>(Prompt);EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);
            net.OnHostReceiveInput+=Input;
            if(_host)
            {
                MultiplayerLobbyView.Instance.Dispatch("host");net.PickLobbyAnimal(1001);Signal("host-ready.txt");yield return Wait(()=>net.ConnectedHumanCount==2&&net.Lobby.Slot2.AnimalConfigId==1004&&net.Lobby.Slot2.IsReady,"Host panda and real guest cat prepare in the KCP lobby");Check(net.StartLobbyMatch(),"Host starts the five-player match");XLuaManager.Instance.AutoConfirmDraft();yield return Wait(()=>world.InCombat,"Both human drafts finish");
                CatCombatTuning.Current.EnableInstinctSlaps=false;
                foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(a,new Vector3(-10+a.EntityId*4,0,9));}world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;
                var panda=world.Animals[0];var cat=world.Animals[1];var rooster=world.Animals[4];AllStarCombatSmokeCheck.Stand(panda,Vector3.left*4);AllStarCombatSmokeCheck.Stand(cat,Vector3.right*4);AllStarCombatSmokeCheck.Stand(rooster,Vector3.back*5);
                var ball=BasketballWeapon.Create(rooster,cat.transform.position+Vector3.right*.65f);var chair=ArenaFactory.CreateItem(2001,cat.transform.position+Vector3.forward*.65f);panda.EquipItem(ArenaFactory.CreateItem(2001,panda.transform.position));
                Check(!cat.Carry.SwapItem(ball)&&!cat.Carry.SwapItem(chair)&&cat.HeldItem==null,"Host rejects the guest cat's basketball and chair pickups");Signal("forbidden-items.txt");yield return Wait(()=>Seen("forbidden-client.txt")&&_guestInteract,"Guest sees forbidden objects and sends a real E input");
                Check(cat.HeldItem==null&&!ball.IsHeld&&!chair.IsHeld,"Host rejects the real guest E command without changing either item's ownership");
                panda.ApplyHpDelta(-30);cat.ApplyHpDelta(-30);rooster.ApplyHpDelta(-30);var held=panda.HeldItem;var heldBall=rooster.Seagull.SummonOrEquipBasketball(true);
                ArenaFactory.CreateItem(2201,new Vector3(-1.8f,.4f,0));ArenaFactory.CreateItem(2204,new Vector3(1.8f,.4f,0));ArenaFactory.CreateItem(2104,new Vector3(0,.4f,-2.8f));Signal("food-spawned.txt");yield return Wait(()=>Seen("food-seen-client.txt"),"Guest first receives all three ground-food proxies");
                Move(panda,Vector3.left*1.8f);Move(cat,Vector3.right*1.8f);Move(rooster,Vector3.back*2.8f);
                yield return Wait(()=>panda.Digestion.IsDigesting&&cat.Digestion.IsDigesting&&rooster.Digestion.IsDigesting,"Approach alone starts all authoritative Lua meals");Check(panda.HeldItem==held&&ReferenceEquals(rooster.HeldItem,heldBall)&&cat.HeldItem==null,"Host keeps the original chair and signature ball while cat stays empty-handed");
                yield return Wait(()=>Seen("food-removed-client.txt"),"Guest removes consumed foods and renders digestion cues");yield return Wait(()=>panda.CurrentHp>panda.MaxHp-10&&cat.CurrentHp>cat.MaxHp-10&&rooster.CurrentHp>rooster.MaxHp-10,"Lua food rewards heal all three actors after the original digestion delay");Signal("healed.txt");yield return Wait(()=>Seen("healed-client.txt"),"Guest receives health rewards and unchanged hand ownership");Signal("done.txt");yield return new WaitForSeconds(.25f);
            }
            else
            {
                MultiplayerLobbyView.Instance.Dispatch("join");yield return Wait(()=>net.IsConnected&&net.Lobby.InLobby,"Guest joins the unchanged lobby protocol");net.PickLobbyAnimal(1004);net.SetLobbyReady(true);yield return Wait(()=>entry.Replicator.ReplicatedAnimalCount==5&&world.InCombat,"Five non-authoritative proxies arrive");
                yield return Wait(()=>Seen("forbidden-items.txt")&&HasItem(2005,0)&&HasItem(2001,0),"Guest receives forbidden basketball/chair ground items");var cat=entry.Replicator.GetProxy(2);Check(!ArenaWorld.IsAuthoritative&&cat.Body.isKinematic,"Client only renders state and never runs the auto-food authority");
                foreach(var item in world.Items)if(item&&item.IsAvailable&&(item.ItemConfigId==2001||item.ItemConfigId==2005))Check(!item.CanInteract(cat),"Client candidate filtering applies the same cat ownership rule: "+item.ItemConfigId);
                GetComponent<InteractionPromptSource>().TickPresentation();Check(!_prompt.Visible,"Guest cat's head-top E badge stays hidden beside forbidden pickups");
                net.SendInputToHost(new PlayerInputCommand{EntityId=2,InteractPressed=true,AimDirection=Vector3.forward});yield return new WaitForSeconds(.12f);
                Check(!HasItem(2001,2)&&!HasItem(2005,2),"A real guest E press cannot put a forbidden chair or basketball in the guest hand slot");Signal("forbidden-client.txt");
                yield return Wait(()=>Seen("food-spawned.txt")&&HasItem(2201,0)&&HasItem(2204,0)&&HasItem(2104,0),"All three ground foods are visible before anyone approaches");
                foreach(var item in world.Items)if(item is FoodItemBase food&&food.ItemConfigId==2204)Check(!food.TryConsumeDirectly(cat)&&food.gameObject.activeSelf,"Pure client cannot directly consume a food proxy");Signal("food-seen-client.txt");
                yield return Wait(()=>!HasItem(2201,0)&&!HasItem(2204,0)&&!HasItem(2104,0)&&_mealCues>=3,"Host removal and three reliable digestion cues reach the guest");
                Check(HasItem(2001,1)&&HasItem(2005,5)&&!HasHeldFood(),"Snapshot keeps panda's chair and rooster's basketball; no meal ever occupies a hand slot");Signal("food-removed-client.txt");yield return Wait(()=>Seen("healed.txt")&&entry.Replicator.GetProxy(1).CurrentHp>entry.Replicator.GetProxy(1).MaxHp-10&&cat.CurrentHp>cat.MaxHp-10,"Delayed HP rewards synchronize to both host and guest animals");Check(cat.HeldItem==null&&HasItem(2005,5),"Cat remains hands-free and rooster still dribbles its own basketball");Signal("healed-client.txt");yield return Wait(()=>Seen("done.txt"),"Host completes the shared test");
            }
            net.OnClientReceiveSnapshot-=Snapshot;net.OnHostReceiveInput-=Input;EventBus.Instance.Unsubscribe<InteractionPromptSnapshot>(Prompt);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);
            Check(_warnings.Count==0,"Pickup-food KCP integration emitted zero warnings");
#else
            Check(false,"ENABLE_MIRROR is required");yield break;
#endif
        }
    }
}


