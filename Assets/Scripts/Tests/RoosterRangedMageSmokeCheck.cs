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
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Tests
{
    public sealed class RoosterRangedMageSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;public long physicsBytes,presentationBytes,shotCycleBytes;}
        private readonly List<string> _checks=new(),_warnings=new();private readonly Report _report=new();private string _output;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[ROOSTER MAGE PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-arenaItemBattleRoosterMageTest");if(n<0)yield break;_output=args[n+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool ok,string error){Application.logMessageReceived-=Log;_report.passed=ok&&_warnings.Count==0;_report.error=error;_report.checks=_checks.ToArray();_report.warnings=_warnings.ToArray();File.WriteAllText(Path.Combine(_output,"rooster-ranged-mage-result.json"),JsonUtility.ToJson(_report,true));Application.Quit(_report.passed?0:1);}
        internal static int BallKind(ItemBattleWorldController system,int ownerId){var set=system.Snapshot();for(int i=0;i<set.Count;i++){var s=set.Get(i);if(s.OwnerId==ownerId&&s.Kind>=20&&s.Kind<=26)return s.Kind;}return 0;}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1005,4);XLuaManager.Instance.AutoConfirmDraft();world.enabled=false;world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);AllStarCombatSmokeCheck.Stand(a,new Vector3(-9+a.EntityId*3,0,-8));}
            ItemBattleBatch1SmokeCheck.ClearItems();var rooster=world.LocalPlayer;var victim=world.Animals.Find(a=>a.AnimalConfigId==1001);var system=ItemBattleWorldController.FindHost();system.enabled=false;var t=AllStarCombatTuning.Current;
            Check(AnimalComedyMotionTuning.Current.PandaRollCooldown==2,"Panda roll cooldown asset is exactly two seconds");AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);rooster.Seagull.Tick(.1f);var signature=rooster.HeldItem;
            Check(signature is BasketballWeapon,"A prewarmed signature basketball equips without a Space summon");var chair=ArenaFactory.CreateItem(2001,Vector3.right);rooster.EquipItem(chair);Check(ReferenceEquals(rooster.HeldItem,signature)&&chair.Body.linearVelocity.magnitude>8,"Refusal kick preserves the held signature ball");
            AllStarCombatSmokeCheck.Stand(victim,new Vector3(-8,0,-8));victim.Panda.TickRoll(100);victim.SpecialGauge=0;
            Check(victim.Panda.TryRoll(),"The original authoritative panda meat-ball roll still starts");var roll= victim.VisualRig.PaperVisual.RollBallVisual;roll.TickPresentation(.01f,Vector3.forward*5);Check(roll.IsShowing,"Panda rolling still selects the existing 3D outlined meat-ball visual");
            float rollTime=AnimalComedyMotionTuning.Current.PandaRollDuration+.01f;victim.Panda.TickRoll(rollTime);Check(!victim.Panda.IsRolling&&!victim.Panda.TryRoll(),"Ending the roll does not bypass its two-second cooldown");victim.Panda.TickRoll(2.01f-rollTime);victim.Stamina.Restore(3);Check(victim.Panda.TryRoll(),"The original roll becomes available after two seconds");victim.Panda.TickRoll(2.01f);
            AllStarCombatSmokeCheck.Stand(victim,Vector3.forward*6);float hp=victim.CurrentHp;rooster.Attack.Tick(10);Check(rooster.Attack.TryAttack()&&Mathf.Abs(rooster.Attack.RemainingCooldown-.45f)<.001f,"Left attack launches a pooled 0.45-second ranged shot");Check(!rooster.Attack.TryAttack(),"Repeated input respects the ranged debounce");Check(!((BasketballWeapon)signature).TryMeleeAttack(rooster),"The legacy weapon entry also respects the shared ranged cooldown");for(int i=0;i<45;i++)system.TickWorld(.02f);Check(Mathf.Abs(hp-victim.CurrentHp-9)<.001f,"A target six metres away takes nine physical damage");
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);rooster.Stamina.TrySpend(1);Check(!rooster.Attack.TryDefend()&&!rooster.Seagull.IsCasting,"Space cannot start below full stamina");
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(victim,Vector3.forward*5);hp=victim.CurrentHp;Check(rooster.Attack.TryDefend()&&rooster.Seagull.IsCasting,"Full stamina launches stage one using the unchanged ActiveProps wire");rooster.Stamina.Tick(10);Check(rooster.Stamina.CurrentStamina==3&&!rooster.Attack.TryAttack(),"Casting freezes auto recovery and prevents interleaved basic shots");
            bool second=false,third=false,stun=false;for(int i=0;i<150&&rooster.Seagull.IsCasting;i++){system.TickWorld(.01f);int kind=BallKind(system,rooster.EntityId);second|=kind==22;third|=kind==23;stun|=victim.HasStatus(EAnimalStatus.Stun);}
            Check(second&&third&&Mathf.Abs(hp-victim.CurrentHp-39)<.001f&&stun,"Stationary target receives exactly 9 + 12 + 18, with finisher stun");Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0&&system.ActiveCount==0,"Absorption returns the ball, releases its pool slot and drains stamina to zero");
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(victim,Vector3.forward*5);hp=victim.CurrentHp;Check(rooster.Attack.TryDefend(),"Start sidestep scenario at leg 1");
            victim.Body.position=victim.transform.position=new Vector3(5,victim.StandingHeight,5);for(int i=0;i<150&&rooster.Seagull.IsCasting;i++)system.TickWorld(.01f);
            Check(Mathf.Abs(hp-victim.CurrentHp)<.001f&&rooster.Stamina.CurrentStamina==0&&!rooster.Seagull.IsCasting,"Sidestepped leg 1 misses, bounces back to rooster hand and ends without damage");
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(victim,Vector3.forward*5);hp=victim.CurrentHp;Check(rooster.Attack.TryDefend(),"Start locked follow-up scenario at leg 2");
            for(int i=0;i<100&&BallKind(system,rooster.EntityId)!=22;i++)system.TickWorld(.01f);Check(BallKind(system,rooster.EntityId)==22,"Second leg launches after its 0.30-second return and iron shoulder");
            victim.Body.position=victim.transform.position=new Vector3(4,victim.StandingHeight,4);for(int i=0;i<220&&rooster.Seagull.IsCasting;i++)system.TickWorld(.01f);
            Check(Mathf.Abs(hp-victim.CurrentHp-39)<.001f&&rooster.Stamina.CurrentStamina==0&&!rooster.Seagull.IsCasting,"Once leg 1 hits, both iron-shoulder follow-ups lock onto the target for full 9+12+18 damage");
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.right*(world.Radius-1.1f));AllStarCombatSmokeCheck.Stand(victim,Vector3.left*8);rooster.transform.rotation=Quaternion.LookRotation(Vector3.right);Physics.SyncTransforms();rooster.Attack.TryDefend();for(int i=0;i<100&&rooster.Seagull.IsCasting;i++)system.TickWorld(.01f);Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0,"Wall contact turns into absorption without editing wall physics");
            foreach(var status in new[]{EAnimalStatus.Stun,EAnimalStatus.Sleep,EAnimalStatus.Thrown}){AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);rooster.Attack.TryDefend();rooster.SetStatus(status,1);Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0&&system.ActiveCount==0,"Hard control cancels and drains without orphan balls: "+status);}
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);rooster.Seagull.Tick(.1f);var ball=(BasketballWeapon)rooster.HeldItem;rooster.Carry.ReleaseItem();ball.OnThrown(rooster,Vector3.forward*8+Vector3.up*4);rooster.Seagull.Tick(.1f);Check(rooster.HeldItem is BasketballWeapon&&!ReferenceEquals(rooster.HeldItem,ball)&&ball.BouncesRemaining==3,"Charged physical ball retains three bounces while a different cached ball refills the hand");ball.ParkSignature();
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);AllStarCombatSmokeCheck.Stand(victim,new Vector3(8,0,8));rooster.Attack.TryDefend();var visuals=system.GetComponentsInChildren<BasketballProjectileVisual>(true);var state=system.Snapshot().Get(0);for(int i=0;i<40;i++){system.TickWorld(.000001f);rooster.Seagull.Tick(.000001f);visuals[0].TickPresentation(state);}
            long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){system.TickWorld(.000001f);rooster.Seagull.Tick(.000001f);rooster.Stamina.Tick(.000001f);}_report.physicsBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)visuals[0].TickPresentation(state);_report.presentationBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Check(_report.physicsBytes==0&&_report.presentationBytes==0,"500 warmed physics/state and pooled basketball presentation samples allocate zero managed bytes");rooster.Seagull.Cancel();
            AllStarCombatSmokeCheck.Stand(rooster,Vector3.zero);rooster.Roguelike.InfiniteStamina=true;
            for(int i=0;i<40;i++){rooster.Stamina.Restore(3);rooster.Attack.Tick(1);rooster.Attack.TryAttack();system.TickWorld(1);system.TickWorld(1);}
            bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){rooster.Stamina.Restore(3);rooster.Attack.Tick(1);rooster.Attack.TryAttack();system.TickWorld(1);system.TickWorld(1);}_report.shotCycleBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Check(_report.shotCycleBytes==0,"500 complete warmed basic-shot launch, sound/event, wall/range expiry and recycle cycles allocate zero bytes");
            rooster.Stamina.Restore(3);rooster.Attack.TryDefend();rooster.SetCarried(true);Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0,"Grab cancels immediately and drains even an infinite-stamina buff");rooster.SetCarried(false);rooster.Roguelike.InfiniteStamina=false;
            rooster.SetStatus(EAnimalStatus.Normal,0);rooster.Stamina.Restore(3);rooster.Attack.TryDefend();rooster.ApplyHpDelta(-10000);Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0&&system.ActiveCount==0,"Elimination cancels the combo immediately without a wild skill ball");
            world.StartRound(1005,4);XLuaManager.Instance.AutoConfirmDraft();rooster=world.LocalPlayer;system=ItemBattleWorldController.FindHost();Check(rooster.Attack.TryDefend(),"Start a cast just before the round ends");world.FinishByHealth();system.TickWorld(.02f);Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0&&system.ActiveCount==0,"Round completion also retires all basketball flight slots and drains an unfinished combo");
            Check(Time.timeScale==1&&_warnings.Count==0,"Global clock and warning-free runtime remain intact");yield return null;
        }
    }
}
