using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
    public sealed class ItemBattleBatch1SmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;public int samples=500;public long hudBytes,statusVfxBytes,worldScanBytes,inputBytes,codecBytes;}
        private readonly List<string> _checks=new(),_warnings=new();private readonly Report _report=new();private string _output;private bool _qSeen;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[ITEM BATTLE PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int f=Array.IndexOf(args,"-arenaItemBattleBatch1Test");if(f<0)yield break;_output=args[f+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool ok,string error){Application.logMessageReceived-=Log;_report.passed=ok&&_warnings.Count==0;_report.error=error;_report.checks=_checks.ToArray();_report.warnings=_warnings.ToArray();File.WriteAllText(Path.Combine(_output,"item-battle-batch1-result.json"),JsonUtility.ToJson(_report,true));Application.Quit(_report.passed?0:1);}
        internal static void ClearItems(){var world=ArenaWorld.Instance;for(int i=world.Items.Count-1;i>=0;i--){var item=world.Items[i];if(item is BasketballWeapon ball&&ball.PooledSignature){ball.ParkSignature();continue;}world.UnregisterItem(item);if(item){item.gameObject.SetActive(false);Destroy(item.gameObject);}}}
        internal static void Reset(AnimalEntity actor,Vector3 point){actor.Beetle?.CancelTransientState();actor.ActiveProp.Tick(30);AllStarCombatSmokeCheck.Stand(actor,point);actor.ApplyHpDelta(10000);actor.SpecialGauge=0;}
        private void Input(PlayerInputCommand c){if(c.UseActivePropPressed)_qSeen=true;}
        private readonly DamageContext _hit=new();
        private void Hit(AnimalEntity attacker,AnimalEntity victim,float damage=1){_hit.Reset(attacker,victim,0,damage,EDamageTag.Physical,Vector3.forward,0);_hit.CanBeBlocked=false;DamagePipeline.Resolve(_hit);}
        private IEnumerator Run()
        {
            var input=GetComponent<ArenaPlayerInput>();input.enabled=false;var entry=GameEntry.Instance;var world=ArenaWorld.Instance;
            Check(ItemBattleRules.Enabled&&!ArenaValidationMode.LegacyItemBattle,"The new acceptance suite runs the real production active-prop ruleset");
            var art=Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");for(int id=2501;id<=2505;id++){var icon=art?art.Find(id):null;Check(icon!=null&&icon.Texture&&icon.Texture.width==512&&icon.Texture.height==512,"Final 512x512 prop icon is registered in the shared ground/HUD/draft catalog: "+id);}
            world.StartRound(1001,4);var match=entry.Match;
            Check(match.CurrentPhase==EMatchPhase.CardDraft&&Array.TrueForAll(match.OfferedCards,ItemBattleRules.IsDraftProp),"Production three-choice draft contains only 3101…3105");
            Check(!match.SetDraftOffer(new[]{3001,3002,3009}),"Production offer validation rejects legacy healing/stat cards");
            XLuaManager.Instance.AutoConfirmDraft();Check(world.InCombat,"One active-prop choice confirms the round");
            CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;Check(a.EquippedCardIds.Count==1&&ItemBattleRules.IsDraftProp(a.EquippedCardIds[0])&&a.ActiveProp.ItemId==a.EquippedCardIds[0]-600,"Every human/AI receives exactly one finite-use Q prop: "+a.EntityId);Reset(a,new Vector3(-9+a.EntityId*3,0,8));}
            var spawner=world.RoundRoot.GetComponent<ArenaItemSpawner>();spawner.enabled=false;var system=ItemBattleWorldController.FindHost();system.enabled=false;ClearItems();
            var panda=world.Animals[0];var dog=world.Animals[1];var squirrel=world.Animals[2];var cat=world.Animals[3];
            Reset(panda,Vector3.zero);Reset(dog,Vector3.forward*1.6f);dog.SetStatus(EAnimalStatus.Stun,2);
            Check(!dog.CanBeLifted&&!panda.Carry.TryLift(dog),"Ordinary stun cannot be converted into an E lift/throw combo in production");dog.SetStatus(EAnimalStatus.Normal,0);dog.SetStatus(EAnimalStatus.Sleep,2);
            Check(dog.CanBeLifted&&panda.Carry.TryLift(dog),"Sleep remains a compatible lift target");panda.Carry.DropAll();dog.SetStatus(EAnimalStatus.Normal,0);dog.SetStatus(EAnimalStatus.Crushed,2);
            Check(dog.CanBeLifted,"Crushed remains a compatible lift target");Reset(dog,Vector3.forward*6);
            foreach(var a in world.Animals)if(a!=panda)Reset(a,new Vector3(-9+a.EntityId*3,0,8));
            var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();camera.Mode=EArenaCameraMode.LowAngleFollow;camera.ReadPlayerCameraInput=false;
            panda.ActiveProp.Equip(2502);entry.NetService.OnHostReceiveInput+=Input;yield return null;
            var keyboard=Keyboard.current??InputSystem.AddDevice<Keyboard>();InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Q));InputSystem.Update();
            var update=(Action)Delegate.CreateDelegate(typeof(Action),input,typeof(ArenaPlayerInput).GetMethod("Update",BindingFlags.NonPublic|BindingFlags.Instance));
            for(int i=0;i<25;i++)update();long start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)update();_report.inputBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            Check(_qSeen&&_report.inputBytes==0,"Real Keyboard Q detection and local-host input aggregation allocate zero bytes over 500 warmed calls");
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.Update();yield return new WaitForFixedUpdate();
            Check(panda.ActiveProp.UsesRemaining==1&&panda.ActiveProp.CooldownRemaining>0,"Repeated reads of one Q edge aggregate into one authoritative activation");entry.NetService.OnHostReceiveInput-=Input;
            int uses=panda.ActiveProp.UsesRemaining;Check(!panda.ActiveProp.TryUse(Vector3.forward)&&panda.ActiveProp.UsesRemaining==uses,"Cooldown veto does not spend a second charge");panda.ActiveProp.Tick(4);Check(panda.ActiveProp.TryUse(Vector3.forward)&&panda.ActiveProp.UsesRemaining==0,"Second charge is usable after cooldown");panda.ActiveProp.Tick(4);Check(!panda.ActiveProp.TryUse(Vector3.forward),"Zero charges remain exhausted even after the cooldown ends");system.TickWorld(1);
            for(int id=2501;id<=2505;id++)
            {
                Reset(cat,Vector3.zero);var pickup=(ActiveBattlePickup)ArenaFactory.CreateItem(id,new Vector3(.65f,.6f,0));
                Check(pickup.CanInteract(cat)&&cat.Carry.SwapItem(pickup)&&cat.HeldItem==null&&cat.ActiveProp.ItemId==id&&cat.ActiveProp.UsesRemaining==ItemBattleTuning.Current.Uses(id),"Cat E equips Q prop without a hand-slot exception: "+id);
            }
            Check(!ArenaFactory.CreateItem(2001,Vector3.right*2).CanInteract(cat),"Cat still cannot hold ordinary weapons");ClearItems();
            Reset(panda,Vector3.zero);var chair=ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(chair);var gluePickup=(ActiveBattlePickup)ArenaFactory.CreateItem(2501,Vector3.right*.5f);
            Check(gluePickup.Claim(panda)&&ReferenceEquals(panda.HeldItem,chair),"Q-slot pickup preserves an existing hand-held weapon");panda.Carry.DropAll();ClearItems();
            foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));Reset(panda,Vector3.zero);Reset(dog,Vector3.forward*1.2f);
            panda.ActiveProp.Equip(2501);Check(panda.ActiveProp.TryUse(Vector3.forward),"Any species can apply glue and place a liquid pool");system.TickWorld(.02f);
            Check(FindFirstObjectByType<WorldCombatTextView>().LastText=="502上胶!","Required new prop callouts remain visible while legacy ambient status text is hidden");
            Check(dog.ActiveProp.SpeedMultiplier==ItemBattleTuning.Current.GlueSpeedFor(dog.AnimalConfigId)&&dog.ActiveProp.BlocksDodge&&!dog.Attack.TryDefend(),"Opponent inside liquid glue uses the configured species multiplier and cannot dodge");system.TickWorld(6);
            Reset(dog,Vector3.zero);Reset(panda,Vector3.forward*1.3f);Check(dog.Beetle.TryBeginBite(panda),"Dog begins the real ordinary bite");dog.ActiveProp.Equip(2501);
            dog.Consume(new PlayerInputCommand{EntityId=dog.EntityId,UseActivePropPressed=true,AimDirection=Vector3.forward},.02f);
            Check(dog.ActiveProp.GlueRemaining>3.9f&&dog.Beetle.BiteEscapeRequired==AllStarCombatTuning.Current.GlueBiteEscapeRequired,"Q while already biting enables four-second glue and configured reinforced escape");
            Hit(squirrel,dog);Hit(squirrel,panda);Check(dog.Beetle.IsBiting,"Damage to dog or third-party damage to its victim does not break glued bite");
            _hit.Reset(squirrel,panda,0,1,EDamageTag.Physical,Vector3.right,6);_hit.CanBeBlocked=false;DamagePipeline.Resolve(_hit);Check(dog.Beetle.IsBiting,"Third-party knockback also preserves the glue bite through ApplyKnockback");
            yield return new WaitForFixedUpdate();
            int gluedClicks=AllStarCombatTuning.Current.GlueBiteEscapeRequired;for(int i=0;i<gluedClicks-1;i++)panda.Consume(new PlayerInputCommand{EntityId=panda.EntityId,AttackPressed=true},.02f);Check(dog.Beetle.IsBiting&&dog.Beetle.BiteEscapeClicks==gluedClicks-1,"Reinforced glue keeps the bite until its configured last click");panda.Consume(new PlayerInputCommand{EntityId=panda.EntityId,AttackPressed=true},.02f);Check(!dog.Beetle.IsBiting,"The configured final click safely throws the glued dog off");
            system.TickWorld(6);Reset(dog,Vector3.zero);Reset(panda,Vector3.forward*1.3f);dog.ActiveProp.ApplyGlue();dog.Beetle.TryBeginBite(panda);dog.ActiveProp.Tick(4.01f);dog.Beetle.Tick(.01f);
            Check(dog.Beetle.BiteEscapeRequired==AllStarCombatTuning.Current.BiteEscapeRequired,"Glue expiry restores the ordinary one-click requirement");Hit(squirrel,panda);Check(!dog.Beetle.IsBiting,"Ordinary third-party hit interruption returns after glue expires");
            Reset(panda,Vector3.zero);Reset(dog,Vector3.forward*3);float hp=dog.CurrentHp;panda.ActiveProp.Equip(2502);Check(panda.ActiveProp.TryUse(Vector3.forward),"Taser accepts Q aim");
            Check(Mathf.Abs(hp-dog.CurrentHp-4)<.01f&&dog.HasStatus(EAnimalStatus.Stun)&&dog.ActiveProp.TaserRemaining==1&&dog.ActiveProp.CharredRemaining==4&&dog.ActiveProp.FrizzedRemaining==4&&!dog.CanBeLifted,"Taser deals four HP, one-second unliftable stun and four-second shared char/frizz");yield return null;
            // The new electric X-ray alternates white/black while shocked. Sample the
            // persistent charred tint after that flash window, retaining the dark-tint assertion.
            dog.ActiveProp.Tick(dog.ActiveProp.TaserRemaining+.01f);yield return null;
            Check(dog.VisualRig.PaperVisual.CurrentBodyTint.r<.5f,"Shared charred MPB tint reaches the paper rig after electric X-ray flashing");system.TickWorld(1);
            Reset(panda,Vector3.zero);Reset(dog,Vector3.forward*4);hp=dog.CurrentHp;panda.ActiveProp.Equip(2503);Check(panda.ActiveProp.TryUse(Vector3.forward),"Rocket launches a real pooled projectile");for(int i=0;i<12&&!dog.ActiveProp.IsRocketRiding;i++)system.TickWorld(.04f);
            Check(dog.ActiveProp.IsRocketRiding&&dog.IsInvulnerable&&!dog.CanAct,"First rocket victim enters protected, uncontrollable lift");dog.ActiveProp.Tick(.55f);Check(dog.transform.position.y>5,"Rocket has physically lifted the animal well above the arena");float protectedHp=dog.CurrentHp;Hit(panda,dog,20);Check(dog.CurrentHp==protectedHp,"DamagePipeline respects the rocket invulnerability window");dog.ActiveProp.Tick(.56f);
            Check(!dog.ActiveProp.IsRocketRiding&&Mathf.Abs(hp-dog.CurrentHp-8)<.01f&&dog.ActiveProp.CharredRemaining==5&&!dog.Body.isKinematic,"Apex fireworks cause only eight HP and restore physical charred falling");bool fireworks=false;var active=system.Snapshot();for(int i=0;i<active.Count;i++)fireworks|=active.Get(i).Kind==7;Check(fireworks,"Rocket apex creates a real pooled multicolour firework in the synchronized world");yield return new WaitForSeconds(1.7f);
            Check(dog.transform.position.y<dog.StandingHeight+.3f&&Vector3.ProjectOnPlane(dog.transform.position,Vector3.up).magnitude<world.Radius-1,"Rocket returns to the current safe disk instead of falling through the wall");system.TickWorld(2);
            foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));Reset(panda,Vector3.zero);Reset(dog,Vector3.forward*2.2f);panda.ActiveProp.Equip(2504);dog.ActiveProp.Equip(2504);hp=panda.CurrentHp;float dogHp=dog.CurrentHp;
            var shortThrow=new PlayerInputCommand{AimDirection=Vector3.forward,HasAimPoint=true,AimWorldPoint=Vector3.forward*1.2f};
            Check(panda.ActiveProp.TryUse(shortThrow)&&system.HasActiveTnt,"TNT starts a landing-triggered grenade");Check(dog.ActiveProp.TryUse(Vector3.forward)&&dog.ActiveProp.UsesRemaining==2,"A different actor can immediately launch its own grenade");
            system.TickWorld(.15f);Check(panda.CurrentHp==hp,"TNT stays harmless while its high arc is still airborne");TntBushSmokeCheck.Advance(system,.7f);
            Check(Mathf.Abs(hp-panda.CurrentHp-22)<.01f&&Mathf.Abs(dogHp-dog.CurrentHp-22)<.01f,"A short throw inflicts the same configured 22 damage on owner and opponent");yield return new WaitForSeconds(.04f);Check(panda.Body.linearVelocity.magnitude>1&&panda.ActiveProp.CharredRemaining>4.8f,"The grenade retains strong self-knockback and five-second charring");system.TickWorld(1);            foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));Reset(panda,Vector3.zero);panda.ActiveProp.Equip(2505);hp=panda.CurrentHp;panda.ActiveProp.TryUse(Vector3.forward);Reset(panda,Vector3.forward*1.1f);system.TickWorld(.59f);Check(panda.CurrentHp==hp&&!panda.ActiveProp.BlocksMovement,"Trap stays harmless during the 0.6-second arming grace");system.TickWorld(.02f);
            Check(Mathf.Abs(hp-panda.CurrentHp-10)<.01f&&panda.ActiveProp.RootedRemaining==1&&!panda.Attack.TryDefend()&&!panda.Movement.TryDodge(),"Armed trap also catches its owner for ten HP and one-second movement/dodge root");panda.Movement.SetInput(Vector2.right,Vector3.forward);panda.Movement.PhysicsTick(.02f);Check(Vector3.ProjectOnPlane(panda.Body.linearVelocity,Vector3.up).sqrMagnitude<.0001f,"Root also stops voluntary drift and already-running dodge motion at the physics boundary");panda.ActiveProp.Tick(1.01f);Check(!panda.ActiveProp.BlocksMovement,"Root expires cleanly");system.TickWorld(20);Check(system.ActiveCount==0,"Traps and transient effects expire without leaving active pool entries");
            Reset(panda,Vector3.zero);panda.ApplyHpDelta(-20);hp=panda.CurrentHp;var food=(FoodItemBase)ArenaFactory.CreateItem(2201,Vector3.right*.3f);Check(food.TryConsumeDirectly(panda),"Native food remains directly consumable in the new ruleset");XLuaManager.Instance.AdvanceGameplay(1.1f);Check(panda.CurrentHp>hp,"Native food keeps its original healing");
            Reset(panda,Vector3.zero);Check(panda.Panda.TryRoll(),"Existing panda roll still starts normally");panda.ActiveProp.ApplySlow(.5f);panda.Panda.PhysicsRoll();Check(Mathf.Abs(Vector3.ProjectOnPlane(panda.Body.linearVelocity,Vector3.up).magnitude-AnimalComedyMotionTuning.Current.PandaRollSpeed*ItemBattleTuning.Current.GlueSpeedFor(panda.AnimalConfigId))<.01f,"Glue slow also applies to voluntary roll velocity without changing wall elasticity");panda.ActiveProp.ApplyRoot(1);panda.Consume(new PlayerInputCommand{EntityId=1,MoveAxis=Vector2.up,AimDirection=Vector3.forward},.02f);Check(Vector3.ProjectOnPlane(panda.Body.linearVelocity,Vector3.up).sqrMagnitude<.0001f,"Root takes priority over an already-running hero movement ability");panda.Panda.TickRoll(3);panda.ActiveProp.Tick(30);
            var rest=world.RoundRoot.GetComponentInChildren<RestChairInteractable>();Reset(panda,rest.transform.position);panda.ApplyHpDelta(-10);hp=panda.CurrentHp;rest.OnInteract(panda);rest.Tick(.51f);Check(panda.CurrentHp>hp,"Rest chair retains its small periodic healing");rest.Leave();
            Reset(panda,Vector3.zero);panda.ActiveProp.ApplyCharred(5);panda.ActiveProp.Equip(2501);panda.ActiveProp.TryUse(Vector3.forward);panda.ActiveProp.Equip(2505);panda.ActiveProp.TryUse(Vector3.forward);
            var hud=FindFirstObjectByType<ActivePropHudView>();var source=GetComponent<ActivePropHudSource>();if(!source)source=GetComponent<ArenaHudView>().GetComponent<ActivePropHudSource>();var fx=panda.ActiveProp.Presentation;
            for(int i=0;i<40;i++){source.TickPresentation();hud.TickPresentation();fx.TickPresentation(i*.001f);system.TickWorld(.00001f);}
            start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){source.TickPresentation();hud.TickPresentation();}_report.hudBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)fx.TickPresentation(i*.001f);_report.statusVfxBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)system.TickWorld(.00001f);_report.worldScanBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            Check(_report.hudBytes==0&&_report.statusVfxBytes==0&&_report.worldScanBytes==0,"Q HUD, active char/frizz VFX and live glue/trap scan each allocate zero bytes over 500 warmed calls");
#if ENABLE_MIRROR
            using(var writer=Mirror.NetworkWriterPool.Get())
            {
                var state=system.Snapshot();for(int i=0;i<20;i++){writer.Reset();ActivePropSnapshotCodec.WriteActivePropSet(writer,state);}start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){writer.Reset();ActivePropSnapshotCodec.WriteActivePropSet(writer,state);}_report.codecBytes=GC.GetAllocatedBytesForCurrentThread()-start;
                using(var reader=Mirror.NetworkReaderPool.Get(writer.ToArraySegment())){var decoded=ActivePropSnapshotCodec.ReadActivePropSet(reader);Check(decoded.Count==state.Count&&decoded.Get(0).ItemId==state.Get(0).ItemId,"Compact Mirror codec round-trips the bounded active-prop set");}
                writer.Reset();writer.Write(state);Check(writer.Position==1+61*state.Count,"Mirror's actual generated dispatch uses the compact codec rather than serializing 32 unused entries");
            }
            Check(_report.codecBytes==0,"The warmed compact active-prop writer allocates zero bytes for 500 snapshots");
#endif
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString("require('GameMode.ArenaAirdrops').Execute(3)");XLuaManager.Instance.AdvanceGameplay(5.1f);Reset(dog,Vector3.forward*5);dog.ApplyHpDelta(-10);float diagnosticHp=dog.CurrentHp;Hit(panda,dog);Check(dog.CurrentHp==diagnosticHp-1,"Retained manual legacy airdrop diagnostic expires normally instead of becoming permanent in production mode");
#endif
            foreach(var t in system.GetComponentsInChildren<Transform>(true))Check(t.gameObject.layer==9&&t.CompareTag(ArenaSceneLayers.TagInteractable),"Pooled prop/VFX obeys Interactables layer/tag: "+t.name);
            system.TickWorld(20);Reset(dog,Vector3.forward*5);dog.ApplyHpDelta(4-dog.CurrentHp);dog.ActiveProp.BeginRocket(panda);dog.ActiveProp.Tick(1.2f);var fatalFireworks=system.Snapshot();bool atApex=false;for(int i=0;i<fatalFireworks.Count;i++){var f=fatalFireworks.Get(i);atApex|=f.Kind==7&&f.Position.y>6;}Check(!dog.IsAlive&&dog.IsRestingSpectator&&atApex,"A lethal low-damage rocket keeps fireworks at the sky apex instead of moving them to the victim's bench seat");
            system.TickWorld(20);Reset(squirrel,new Vector3(-5,0,-5));squirrel.ApplyHpDelta(20-squirrel.CurrentHp);squirrel.ActiveProp.Equip(2504);Check(squirrel.ActiveProp.TryUse(new PlayerInputCommand{AimDirection=Vector3.forward,HasAimPoint=true,AimWorldPoint=squirrel.transform.position+Vector3.forward*1.2f}),"Low-HP caster can take the explicit TNT self-destruction risk");TntBushSmokeCheck.Advance(system,.7f);Check(!squirrel.IsAlive&&squirrel.IsRestingSpectator,"TNT can actually eliminate its own caster and use the unchanged rest-bench flow");
            var old=world.RoundRoot;world.FinishByHealth();match.AdvanceRound();Check(match.CurrentRound==2&&match.CurrentPhase==EMatchPhase.CardDraft&&Array.TrueForAll(match.OfferedCards,ItemBattleRules.IsDraftProp),"Round two offers only new active props instead of accumulating passive levels");XLuaManager.Instance.AutoConfirmDraft();yield return null;
            Check(!old&&world.Animals.TrueForAll(a=>a.EquippedCardIds.Count==1&&a.ActiveProp.UsesRemaining==ItemBattleTuning.Current.Uses(a.ActiveProp.ItemId)),"Round replacement destroys all old effects and refills exactly one selected Q prop per actor");
            Check(_warnings.Count==0,"Production active-prop acceptance completed with zero runtime warnings/errors");
        }
    }
}
