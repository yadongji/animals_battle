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
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class PickupFoodSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[PICKUP FOOD PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int f=Array.IndexOf(args,"-arenaPickupFoodTest");if(f<0)yield break;_output=args[f+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<InteractionPromptSnapshot>(Prompt);File.WriteAllText(Path.Combine(_output,"pickup-food-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Stand(AnimalEntity a,Vector3 p)=>AllStarCombatSmokeCheck.Stand(a,p);
        private InteractionPromptSnapshot _prompt;
        private void Prompt(InteractionPromptSnapshot state)=>_prompt=state;
        private static void Remove(ThrowableItemBase item){if(!item)return;ArenaWorld.Instance.UnregisterItem(item);item.gameObject.SetActive(false);Destroy(item.gameObject);}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1004,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Stand(a,new Vector3(-9+a.EntityId*3,0,8));}
            world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();
            var cat=world.LocalPlayer;var panda=world.Animals.Find(a=>a.AnimalConfigId==1001);var dog=world.Animals.Find(a=>a.AnimalConfigId==1002);var squirrel=world.Animals.Find(a=>a.AnimalConfigId==1003);var rooster=world.Animals.Find(a=>a.AnimalConfigId==1005);
            var source=GetComponent<InteractionPromptSource>();EventBus.Instance.Subscribe<InteractionPromptSnapshot>(Prompt);Stand(cat,Vector3.zero);float scale=Time.timeScale;
            int[] ids={2001,2004,2005,2101,2102,2103,2104,2201,2202,2203,2204,2205,2301,2302,2303,2401,2402,2403};
            foreach(int id in ids)
            {
                var item=ArenaFactory.CreateItem(id,new Vector3(.65f,.4f,0));Check(item&&!item.CanInteract(cat)&&!cat.Carry.SwapItem(item),"Cat refuses E pickup and swapping: "+id);
                cat.EquipItem(item);item.OnPickedUp(cat);Check(cat.HeldItem==null&&!item.IsHeld,"Equip and direct OnPickedUp cannot bypass the cat restriction: "+id);
                source.TickPresentation();Check(!_prompt.Visible,"Forbidden cat pickup never lights the head-top E badge: "+id);Remove(item);
            }
            var ball=BasketballWeapon.Create(rooster,new Vector3(0,.4f,0));
            foreach(var a in world.Animals)if(a!=rooster){Check(!ball.CanInteract(a)&&!a.Carry.SwapItem(ball),"Non-rooster refuses the signature basketball: "+a.AnimalConfigId);a.EquipItem(ball);ball.OnPickedUp(a);Check(a.HeldItem==null&&!ball.IsHeld,"No hand-slot bypass for non-rooster basketball: "+a.AnimalConfigId);}
            rooster.Carry.DropAll();rooster.EquipItem(ball);Check(ReferenceEquals(rooster.HeldItem,ball)&&ball.IsHeld,"Rooster can still own and hold its signature basketball");
            int[] meals={2201,2202,2204,2104};AnimalEntity[] eaters={panda,dog,cat,rooster};float[] healing={26,24,24,25};
            for(int i=0;i<eaters.Length;i++)
            {
                var actor=eaters[i];Stand(actor,new Vector3(-8+i*5,0,-5));if(actor==rooster)actor.EquipItem(ball);else if(actor!=cat)actor.EquipItem(ArenaFactory.CreateItem(2001,actor.transform.position));
                var held=actor.HeldItem;actor.ApplyHpDelta(-35);float hp=actor.CurrentHp;var food=(FoodItemBase)ArenaFactory.CreateItem(meals[i],actor.transform.position+Vector3.right*.6f);Check(!food.CanInteract(actor),"Preferred meal has no manual E pickup: "+meals[i]);
                actor.Carry.TickAutoFood();Check(!food.gameObject.activeSelf&&actor.HeldItem==held&&actor.Digestion.IsDigesting,"Approach consumes the preferred meal hands-free and starts Lua digestion: "+meals[i]);
                Check(!food.TryConsumeDirectly(actor),"The retired meal cannot be consumed twice: "+meals[i]);XLuaManager.Instance.AdvanceGameplay(1.01f);
                Check(Mathf.Abs(actor.CurrentHp-hp-healing[i])<.03f&&actor.HeldItem==held,"Existing Lua food reward preserves the held weapon/ball: "+meals[i]);actor.Carry.DropAll();
            }
            Stand(squirrel,Vector3.zero);int cap=Mathf.Clamp(AllStarCombatTuning.Current.MaxNuts,1,5);
            var approachFood=(FoodItemBase)ArenaFactory.CreateItem(2205,squirrel.transform.position+Vector3.right*2);
            Check(ArenaAnimals.AI.ArenaAIController.FoodApproachStopDistance(squirrel,approachFood)<squirrel.CollisionRadius+P0BGameplayTuning.Current.AutoFoodExtraRadius,"AI walks inside the automatic meal radius instead of stopping at the old E pickup distance");Remove(approachFood);
            for(int i=0;i<cap;i++){var food=(FoodItemBase)ArenaFactory.CreateItem(i%2==0?2205:2203,squirrel.transform.position+Vector3.right*.4f);squirrel.Carry.TickAutoFood();Check(squirrel.Squirrel.StoredNuts==i+1&&!food.gameObject.activeSelf&&squirrel.HeldItem==null,"Chestnut/cheese goes directly into bounded cheek storage: "+(i+1));}
            squirrel.ApplyHpDelta(-10);float squirrelHp=squirrel.CurrentHp;var fullNut=(FoodItemBase)ArenaFactory.CreateItem(2205,squirrel.transform.position);squirrel.Carry.TickAutoFood();Check(fullNut.IsAvailable&&squirrel.CurrentHp==squirrelHp&&squirrel.HeldItem==null,"Full cheeks leave chestnuts on the ground without healing or holding them");Remove(fullNut);var extra=(FoodItemBase)ArenaFactory.CreateItem(2203,squirrel.transform.position);squirrel.Carry.TickAutoFood();XLuaManager.Instance.AdvanceGameplay(1.01f);Check(squirrel.Squirrel.StoredNuts==cap&&squirrel.HeldItem==null&&!extra.gameObject.activeSelf&&squirrel.CurrentHp>squirrelHp,"Full cheeks still digest cheese without holding it");
            Stand(dog,new Vector3(5,0,4));Stand(panda,new Vector3(5,0,5.2f));Check(dog.Beetle.TryBeginBite(panda),"Dog starts its unchanged authoritative bite");var dogFood=(FoodItemBase)ArenaFactory.CreateItem(2202,dog.transform.position);dog.Carry.TickAutoFood();Check(dogFood.IsAvailable&&!dog.Digestion.IsDigesting,"A biting dog never automatically absorbs food");dog.Beetle.ReleaseBite(false);dog.Carry.TickAutoFood();Check(!dogFood.gameObject.activeSelf,"Released dog can eat its preferred food normally");XLuaManager.Instance.AdvanceGameplay(1.01f);
            Stand(cat,Vector3.zero);var fish=(FoodItemBase)ArenaFactory.CreateItem(2204,cat.transform.position+Vector3.right*(cat.CollisionRadius+P0BGameplayTuning.Current.AutoFoodExtraRadius+.02f));cat.Carry.TickAutoFood();Check(fish.IsAvailable,"Food outside the configured planar radius is ignored");fish.transform.position=cat.transform.position+Vector3.up*2;cat.Carry.TickAutoFood();Check(fish.IsAvailable,"Food outside the height tolerance is ignored");fish.transform.position=cat.transform.position;fish.OnThrown(panda,Vector3.zero);cat.Carry.TickAutoFood();Check(fish.IsFlying&&fish.gameObject.activeSelf,"Flying food is never consumed by the proximity scanner");fish.OnDropped(cat.transform.position);cat.SetStatus(EAnimalStatus.Stun,.2f);cat.Carry.TickAutoFood();Check(fish.IsAvailable,"Stunned actors cannot auto-eat");cat.ClearStatus(EAnimalStatus.Stun);cat.SetCarried(true);cat.Carry.TickAutoFood();Check(fish.IsAvailable,"Carried actors cannot auto-eat");cat.SetCarried(false);cat.Carry.TickAutoFood();Check(!fish.gameObject.activeSelf&&cat.HeldItem==null,"Cat eats landed fish without any E input or hand ownership");XLuaManager.Instance.AdvanceGameplay(1.01f);
            var foreign=(FoodItemBase)ArenaFactory.CreateItem(2204,panda.transform.position);panda.Carry.DropAll();Check(foreign.CanInteract(panda)&&panda.Carry.SwapItem(foreign)&&ReferenceEquals(panda.HeldItem,foreign),"Non-cat actors can still pick up another species' food for throwing");Check(panda.Carry.TryThrow(Vector3.forward)&&foreign.IsFlying,"Foreign food preserves the original physical throw path");Remove(foreign);
            var bamboo=(FoodItemBase)ArenaFactory.CreateItem(2201,dog.transform.position);dog.Carry.DropAll();Check(dog.Carry.SwapItem(bamboo)&&bamboo.TryEat(dog)&&dog.Beetle.RocketPending>0,"Dog retains manual stolen-bamboo eating and the delayed fart-rocket reaction");dog.Beetle.CancelTransientState();
            Stand(cat,Vector3.zero);Stand(panda,Vector3.forward*1.3f);panda.SetStatus(EAnimalStatus.Stun,2);Check(ReferenceEquals(cat.Carry.GetInteractionCandidate(),panda)&&cat.Carry.TryLift(panda),"Cat keeps E lifting and the existing one-second carry window");cat.Carry.Tick(1.01f);Check(!panda.IsCarried&&!panda.Body.isKinematic,"Cat carry timeout still restores opponent physics");
            var durian=(DurianItem)ArenaFactory.CreateItem(2102,cat.transform.position);durian.OnThrown(dog,Vector3.forward);durian.OnHitEntity(cat,cat.VisualRig.HeadAnchor.position);durian.ApplyRemotePinnedAge(1);
            Check(durian.PinnedTo==cat&&durian.CanInteract(cat),"Pinned durian remains an explicit cat E interaction");durian.Pull(cat);Check(!durian.PinnedTo&&cat.HeldItem==null&&!durian.IsHeld,"Cat pulls the durian off its head and drops it instead of holding it");Remove(durian);
            Stand(cat,Vector3.zero);Stand(panda,new Vector3(0,0,8));var rest=FindFirstObjectByType<RestChairInteractable>();Stand(cat,rest.transform.position+rest.transform.forward);Check(rest.CanInteract(cat),"Cat retains its rest-chair interaction");rest.OnInteract(cat);var restingFish=(FoodItemBase)ArenaFactory.CreateItem(2204,cat.transform.position);cat.Carry.TickAutoFood();Check(cat.IsRestingAtChair&&restingFish.IsAvailable,"Resting actors do not absorb nearby food");rest.Leave();Remove(restingFish);
            var inaccessible=(FoodItemBase)ArenaFactory.CreateItem(2201,new Vector3(20,0,20));for(int i=0;i<60;i++){cat.Carry.TickAutoFood();source.TickPresentation();}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){cat.Carry.TickAutoFood();source.TickPresentation();}Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Warmed auto-food scan and E-prompt source allocate zero bytes across 500 ticks");Remove(inaccessible);
            EventBus.Instance.Unsubscribe<InteractionPromptSnapshot>(Prompt);Check(Time.timeScale==scale&&_warnings.Count==0,"Pickup and auto-food integration preserve global time with zero runtime warnings");yield return null;
        }
    }
}
