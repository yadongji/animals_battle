using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Tests
{
    // Explicit opt-in, real PhysX landings plus allocation measurements of live paths.
    public sealed class DropAirdropSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report
        {
            public bool passed;public string error;public string[] checks,warnings;
            public int samples=500;public long promptBytes,sourceBytes,spawnerBytes,slipScanBytes,warningCountdownBytes,warningTransitionBytes;
        }
        private readonly List<string> _checks=new(),_warnings=new();private readonly Report _report=new();private string _output;
        private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[DROP AIRDROP PASS] "+text);}
        private void Log(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaDropAirdropTest");if(flag<0)yield break;
            _output=args[flag+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());
            while(stack.Count>0)
            {
                bool more;object current;
                try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}
                catch(Exception e){Finish(false,e.ToString());yield break;}
                if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;
            }
            Finish(true,"");
        }
        private void Finish(bool pass,string error)
        {
            Application.logMessageReceived-=Log;_report.passed=pass&&_warnings.Count==0;_report.error=error;
            _report.checks=_checks.ToArray();_report.warnings=_warnings.ToArray();
            File.WriteAllText(Path.Combine(_output,"drop-airdrop-result.json"),JsonUtility.ToJson(_report,true));Application.Quit(_report.passed?0:1);
        }
        private static void ClearItems()
        {
            var world=ArenaWorld.Instance;for(int i=world.Items.Count-1;i>=0;i--){var item=world.Items[i];world.UnregisterItem(item);if(item){item.gameObject.SetActive(false);Destroy(item.gameObject);}}
        }
        private static void Stand(AnimalEntity actor,Vector3 position)=>AllStarCombatSmokeCheck.Stand(actor,position);
        private static T Field<T>(object target,string name)=>(T)target.GetType().GetField(name,Private).GetValue(target);
        private static void Set(object target,string name,object value)
        {var type=target.GetType();while(type!=null){var field=type.GetField(name,Private);if(field!=null){field.SetValue(target,value);return;}type=type.BaseType;}throw new MissingFieldException(name);}
        private static Action<float> FoodTick(ArenaItemSpawner spawn)=>(Action<float>)Delegate.CreateDelegate(typeof(Action<float>),spawn,typeof(ArenaItemSpawner).GetMethod("TickFood",Private));
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Stand(a,new Vector3(-9+a.EntityId*3,0,8));}
            var spawn=world.RoundRoot.GetComponent<ArenaItemSpawner>();spawn.enabled=false;world.ClearInputs();ClearItems();
            var panda=world.Animals[0];var dog=world.Animals[1];var cat=world.Animals[3];
            ArenaWorldApi.DropItem(2102,-5,-4,5);var air=world.Items[0] as DurianItem;
            Check(air&&!air.IsFlying&&!air.IsHeld&&air.RemainingHits==2,"Lua airdrop creates a natural, non-projectile durian with two hits");
            yield return new WaitForSeconds(2);
            Check(air&&!air.HasBurst&&air.IsAvailable&&air.transform.position.y<.6f&&air.Body.IsSleeping(),"Real five-metre airdrop lands intact and settles on the Default-layer floor");
            Check(!SmellZone.FindAt(air.transform.position),"Natural supply landing emits no gas zone");
            var natural=(DurianItem)ArenaFactory.CreateItem(2102,new Vector3(4,1.5f,-4));yield return new WaitForSeconds(1.1f);
            Check(natural&&natural.IsAvailable&&!natural.HasBurst,"Ordinary refreshed durians also remain pickable after real landing");
            Stand(panda,new Vector3(-5,0,-4));Check(panda.Carry.SwapItem(air)&&ReferenceEquals(panda.HeldItem,air),"A landed airdrop can enter a legal hand slot");
            panda.Carry.ReleaseItem();air.OnThrown(panda,Vector3.forward*5);Stand(dog,new Vector3(-5,0,-1));air.OnHitEntity(dog,dog.VisualRig.HeadAnchor.position);
            Check(air.PinnedTo==dog&&air.RemainingHits==1&&!air.HasBurst,"A supplied durian still pins on its first genuine player hit");
            Set(air,"_pinAge",1.01f);Stand(panda,new Vector3(9,0,8));air.Pull(dog);
            Check(ReferenceEquals(dog.HeldItem,air)&&air.RemainingHits==1,"The same fruit pulls back into hand and preserves the remaining hit");
            dog.Carry.ReleaseItem();air.OnThrown(dog,Vector3.forward*5);air.OnHitEntity(panda,panda.VisualRig.HeadAnchor.position);
            Check(air.HasBurst&&!world.Items.Contains(air),"Second physical hit bursts once and unregisters immediately before delayed destruction");yield return null;
            foreach(var zone in FindObjectsByType<SmellZone>(FindObjectsSortMode.None))Destroy(zone.gameObject);
            ClearItems();foreach(var a in world.Animals)Stand(a,new Vector3(-9+a.EntityId*3,0,8));
            var missed=(DurianItem)ArenaFactory.CreateItem(2102,new Vector3(4,3,-4));missed.OnThrown(panda,Vector3.down*5);yield return new WaitForSeconds(1);
            Check(!missed&&SmellZone.FindAt(new Vector3(4,0,-4)),"A genuine player miss still bursts on the floor");
            var stale=(DurianItem)ArenaFactory.CreateItem(2102,new Vector3(-4,2,-4));stale.OnThrown(panda,Vector3.forward);stale.OnDropped(new Vector3(-4,2,-4));yield return new WaitForSeconds(1.1f);
            Check(stale&&!stale.HasBurst&&stale.IsAvailable,"Placing down an old throw clears stale throw intent and does not explode");
            var anonymous=(DurianItem)ArenaFactory.CreateItem(2102,new Vector3(6,2,-4));anonymous.OnThrown(null,Vector3.down*2);yield return new WaitForSeconds(1);
            Check(anonymous&&!anonymous.HasBurst,"Anonymous legacy OnThrown cannot impersonate a character throw for ground bursting");
            var detached=(DurianItem)ArenaFactory.CreateItem(2102,new Vector3(4,2,-5));detached.OnThrown(panda,Vector3.forward*3);detached.OnHitEntity(dog,dog.VisualRig.HeadAnchor.position);
            typeof(DurianItem).GetMethod("DropPinned",Private).Invoke(detached,new object[]{new Vector3(4,2,-5)});yield return new WaitForSeconds(1.1f);
            Check(detached&&!detached.HasBurst&&detached.RemainingHits==1&&detached.IsAvailable&&detached.Body.IsSleeping(),"Detached head fruit lands naturally and retains its one remaining hit instead of bursting without a player throw");
            ClearItems();foreach(var z in FindObjectsByType<SmellZone>(FindObjectsSortMode.None))Destroy(z.gameObject);yield return null;
            var t=AllStarCombatTuning.Current;
            Check(t.ChestnutInitialCount==3&&t.ChestnutInitialWithSquirrel==4&&t.ChestnutGroundCap==7&&t.ChestnutSpawnInterval==5.2f&&t.ChestnutSpawnMax==1,"Serialized and code tuning agree on restrained 3/4 initial, seven cap and one per 5.2 seconds");
            spawn.TickChestnuts(.7f);Check(spawn.ChestnutQuotaCount==4&&spawn.GroundCount==0&&spawn.GroundFoodCount==0,"Four nuts use an independent quota without consuming weapon/food slots");
            for(int i=0;i<20;i++)spawn.TickChestnuts(5.21f);Check(spawn.ChestnutQuotaCount==7,"Refill stops at seven live nuts, including nuts still dropping");
            bool separated=true;foreach(var a in world.Items)foreach(var b in world.Items)if(a!=b)separated&=Vector3.ProjectOnPlane(a.transform.position-b.transform.position,Vector3.up).sqrMagnitude>=t.ChestnutMinSpacing*t.ChestnutMinSpacing-.001f;
            Check(separated,"New chestnuts do not overlap one another's physical pickup volume");ClearItems();
            // Repeated warnings must retain the exact same GameObject, mesh and renderer.
            var tickFood=FoodTick(spawn);var foodT=P0BGameplayTuning.Current;int foodCap=foodT.FoodGroundCap;
            var warning=Field<GameObject>(spawn,"_foodWarning");int warningId=warning.GetInstanceID();var warningPaper=warning.GetComponent<PaperSceneProp>();int meshId=warningPaper.Standee.Renderer.GetComponent<MeshFilter>().sharedMesh.GetInstanceID();
            for(int i=0;i<12;i++)
            {
                Set(spawn,"_foodTimer",0f);tickFood(0);Check(spawn.FoodWarningActive&&warning.activeSelf,"Reused food warning begins cycle "+i);
                foodT.FoodGroundCap=0;tickFood(foodT.FoodTelegraph+.01f);foodT.FoodGroundCap=foodCap;
                Check(!spawn.FoodWarningActive&&!warning.activeSelf&&warning.GetInstanceID()==warningId&&warningPaper.Standee.Renderer.GetComponent<MeshFilter>().sharedMesh.GetInstanceID()==meshId,"Warning expiry hides the same object/mesh without respawning, cycle "+i);
            }
            // Fixture resets/reflection are deliberately outside each measured call.
            // Quota veto at expiry isolates warning reuse from physical-item creation.
            for(int i=0;i<500;i++)
            {
                Set(spawn,"_foodTimer",0f);long begin=GC.GetAllocatedBytesForCurrentThread();tickFood(0);_report.warningTransitionBytes+=GC.GetAllocatedBytesForCurrentThread()-begin;
                foodT.FoodGroundCap=0;begin=GC.GetAllocatedBytesForCurrentThread();tickFood(foodT.FoodTelegraph+.01f);_report.warningTransitionBytes+=GC.GetAllocatedBytesForCurrentThread()-begin;foodT.FoodGroundCap=foodCap;
            }
            Check(_report.warningTransitionBytes==0,"Five hundred warning activation/expiry pairs reuse their existing objects with zero managed bytes (physical spawn vetoed by quota)");
            Set(spawn,"_foodTimer",0f);tickFood(0);
            for(int i=0;i<32;i++)tickFood(.00001f);long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)tickFood(.00001f);_report.warningCountdownBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Check(_report.warningCountdownBytes==0,"Active reusable food-warning countdown allocates zero managed bytes across 500 calls");
            foodT.FoodGroundCap=0;tickFood(2);foodT.FoodGroundCap=foodCap;
            for(int i=0;i<2;i++){Set(spawn,"_foodTimer",0f);tickFood(0);tickFood(foodT.FoodTelegraph+.01f);}
            Check(spawn.FoodQuotaCount==2&&!spawn.FoodWarningActive,"Real completed warnings create exactly two spaced food pickups and release their reservation");ClearItems();
            Stand(panda,Vector3.zero);var probe=ArenaFactory.CreateItem(2001,Vector3.right*.8f+Vector3.up*.55f);Physics.SyncTransforms();
            var prompt=GetComponent<InteractionPromptSource>();prompt.TickPresentation();string text=probe.PromptText;
            for(int i=0;i<32;i++){_ = probe.PromptText;prompt.TickPresentation();}
            bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)if(!ReferenceEquals(text,probe.PromptText))throw new Exception("Prompt cache identity changed");_report.promptBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)prompt.TickPresentation();_report.sourceBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Check(_report.promptBytes==0&&_report.sourceBytes==0,"Visible real pickup candidate, cached item text and subscribed interaction UI allocate zero bytes over 500 calls");
            spawn.enabled=true;Set(spawn,"_timer",100f);Set(spawn,"_chestnutTimer",100f);Set(spawn,"_foodTimer",100f);
            for(int i=0;i<32;i++)spawn.Tick(.00001f);bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)spawn.Tick(.00001f);_report.spawnerBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Check(_report.spawnerBytes==0,"Enabled in-combat spawner countdowns and quota paths allocate zero bytes over 500 calls");spawn.enabled=false;
            ClearItems();Stand(cat,Vector3.zero);cat.Body.linearVelocity=Vector3.forward*3;
            for(int i=0;i<2;i++){var nut=(FoodItemBase)ArenaFactory.CreateItem(2205,new Vector3(.45f+i*.4f,.18f,0));nut.Body.linearVelocity=Vector3.zero;}
            Physics.SyncTransforms();for(int i=0;i<32;i++)spawn.ScanChestnutSlips();bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)spawn.ScanChestnutSlips();_report.slipScanBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Check(_report.slipScanBytes==0&&!cat.HasStatus(EAnimalStatus.Slipping),"Live inner nut scan with a moving eligible actor and subthreshold pile allocates zero bytes over 500 calls");
            var third=(FoodItemBase)ArenaFactory.CreateItem(2205,new Vector3(-.4f,.18f,0));third.Body.linearVelocity=Vector3.zero;spawn.ScanChestnutSlips();Check(cat.HasStatus(EAnimalStatus.Slipping),"A third nut still triggers the original slip threshold");
            foreach(var item in world.Items)if(item is FoodItemBase nut)Check(!nut.CanTriggerChestnutSlip&&nut.Body.linearVelocity.y>=t.ChestnutScatterLift.x,"Slipping scatters nuts upward and grants the unchanged anti-retrigger cooldown");
            foreach(var a in world.Animals)Stand(a,new Vector3(-9+a.EntityId*3,0,8));ClearItems();
            spawn.enabled=true;for(int i=0;i<120;i++)spawn.Tick(.5f);spawn.enabled=false;
            Check(spawn.GroundCount<=4&&spawn.GroundFoodCount<=2&&spawn.ChestnutQuotaCount<=7,"Accelerated supply scheduling respects independent 4/2/7 live quotas");
            for(int i=0;i<16;i++)ArenaWorldApi.DropItem(2102,-5,-5,4);
            Check(spawn.GroundCount<=4,"Repeated scripted airdrops share the ordinary ground cap instead of stacking an unlimited rain");
            ClearItems();for(int i=0;i<4;i++)ArenaFactory.CreateItem(2001,new Vector3(-6+i*4,1,-6));var flying=world.Items[0];flying.OnThrown(panda,Vector3.forward*5);
            spawn.enabled=true;Set(spawn,"_timer",0f);spawn.Tick(0);spawn.enabled=false;ArenaWorldApi.DropItem(2102,6,-4,3);
            Check(world.Items.Count==4&&spawn.GroundCount==3&&spawn.UnheldItemQuotaCount==4,"A flying weapon reserves its ground slot so normal refill and airdrop cannot overbook its later landing");
            var expired=ArenaFactory.CreateItem(2102,new Vector3(5,1,-4));Set(expired,"_lifetime",.001f);yield return null;yield return null;
            Check(!expired&&!world.Items.Contains(expired),"Idle expiry removes both the physical pickup and registry entry");
            var gas=SmellZone.CreatePreview(new Vector3(5,0,-5),2);var filters=gas.GetComponentsInChildren<MeshFilter>();var owned=new List<Mesh>();
            foreach(var f in filters)if(f.sharedMesh&&f.sharedMesh.name=="CachedWavyOdourRibbon")owned.Add(f.sharedMesh);
            Check(owned.Count==5,"Each procedural gas zone owns exactly five dynamic ribbon meshes");gas.Bury();yield return null;
            Check(!gas&&owned.TrueForAll(mesh=>!mesh),"Burying a zone releases all five owned native meshes");
            var drops=ArenaAirdropController.Instance;drops.DropBall(2,new Vector3(-6,5,-6));var pickup=drops.Pickups[drops.Pickups.Count-1];var ownedMaterial=pickup.OwnedMaterial;
            pickup.Root.SetActive(false);Destroy(pickup.Root);yield return null;
            Check(!ownedMaterial&&!drops.Pickups.Contains(pickup),"Removing an airdrop reward releases its owned material and live pickup registration");
            var old=world.RoundRoot;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();yield return null;
            Check(!old&&world.Items.FindAll(item=>item is not BasketballWeapon).Count==4&&world.Items.TrueForAll(item=>item&&item.transform.IsChildOf(world.RoundRoot)),"Round replacement retains only the four new pickups without stale item references");
            Check(_warnings.Count==0,"Drop, warning, scatter and cleanup paths produced no runtime warnings/errors");
        }
    }
}
