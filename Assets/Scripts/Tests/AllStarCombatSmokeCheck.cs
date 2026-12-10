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
    public sealed class AllStarCombatSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[ALL STAR PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaAllStarTest");if(index<0)yield break;_output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(_output,"all-star-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        public static void Stand(AnimalEntity a,Vector3 position)
        {a.Seagull?.Cancel();a.Beetle?.CancelTransientState();a.RestChair?.Leave();a.SetCarried(false);a.Flight.CancelFlight();a.Carry.DropAll();a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.Body.isKinematic=false;position.y=a.StandingHeight;a.transform.SetPositionAndRotation(position,Quaternion.identity);a.Body.position=position;a.Body.rotation=Quaternion.identity;a.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();}
        private static DamageContext Hit(AnimalEntity from,AnimalEntity target,float damage,EHitFeedbackKind kind,float force=0)
        {var c=new DamageContext();c.Reset(from,target,0,damage,EDamageTag.Physical,Vector3.forward,force);c.FeedbackKind=kind;c.CanBeBlocked=false;DamagePipeline.Resolve(c);return c;}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var actor in world.Animals){var ai=actor.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);Stand(actor,new Vector3(-10+actor.EntityId*4,0,-7));}world.ClearInputs();
            string[] names={"黑帮大熊猫","嘴硬柴柴","冰河松鼠","圆头耄耋","篮球鸡哥"};for(int i=0;i<5;i++)Check(ConfigTables.Animals[1001+i].display_name==names[i],"Official config name: "+names[i]);
            var roster=FindFirstObjectByType<ArenaAnimals.UI.AnimalRosterView>();roster.Toggle();yield return new WaitForEndOfFrame();var popup=ArenaAnimals.UI.UIManager.Instance.GetLayerRoot(ArenaAnimals.UI.EUILayer.Popup);for(int i=0;i<5;i++)Check(popup.Find("AnimalRoster/RosterCard_"+(1001+i)+"/Roster_"+(1001+i)).GetComponent<UnityEngine.UI.Text>().text.Contains(names[i]),"The native Lua bestiary displays the final species name and skill card: "+names[i]);roster.Toggle();
            var panda=world.Animals.Find(a=>a.AnimalConfigId==1001);var dog=world.Animals.Find(a=>a.AnimalConfigId==1002);var squirrel=world.Animals.Find(a=>a.AnimalConfigId==1003);var rooster=world.Animals.Find(a=>a.AnimalConfigId==1005);
            Check(!dog.Beetle.HasBall()&&!dog.Beetle.Ball&&!dog.Beetle.IsRebuilding,"The production dog spawns no obsolete beetle ball");
            Stand(dog,Vector3.zero);Check(dog.Attack.TryDefend()&&dog.Beetle.IsPouncing&&dog.Beetle.PouncePhase==1,"Space begins the locked-direction pounce windup");
            Check(Mathf.Abs(dog.Beetle.VisualScale-1)<.001f&&dog.transform.localScale==Vector3.one&&!dog.Beetle.IsInflated,"Pounce keeps the base size and the old inflate ABI stays inert");
            var attack=Hit(dog,panda,10,EHitFeedbackKind.LightMelee,4);Check(Mathf.Abs(attack.ActualDamage-10)<.02f&&attack.KnockbackForce==4,"Pounce no longer grants the retired inflation damage/impulse bonus");
            var incoming=new DamageContext();incoming.Reset(panda,dog,0,3,EDamageTag.Physical,Vector3.forward,8);incoming.StatusToApply=EAnimalStatus.Stun;incoming.StatusDuration=1;incoming.CanBeBlocked=false;incoming.FeedbackKind=EHitFeedbackKind.HeavyMelee;DamagePipeline.Resolve(incoming);
            Check(dog.HasStatus(EAnimalStatus.Stun)&&incoming.KnockbackForce>0&&dog.Beetle.SmirkRemaining>0,"An unglued pouncing dog can be interrupted while preserving its tough-guy feedback");
            dog.Beetle.Tick(.01f);Check(!dog.Beetle.IsPouncing&&dog.Beetle.DeflateRemaining==0,"Real hard control cancels the pounce without a retired leak pose");dog.Beetle.Tick(1.1f);Check(Mathf.Abs(dog.Beetle.VisualScale-1)<.001f&&!dog.Beetle.TryAbility(),"Cancelled pounce preserves the cooldown and exact base scale");
            var chair=FindFirstObjectByType<RestChairInteractable>();Stand(dog,chair.transform.position+Vector3.forward);chair.OnInteract(dog);Check(chair.DestroyedRemaining>100&&!chair.Occupant&&!chair.CanInteract(panda),"E on a healing chair demolishes it and disables resting");
            chair.ApplyRemoteDestroyed(0);Stand(dog,chair.transform.position+Vector3.forward);dog.Attack.Tick(10);dog.Attack.TryAttack();Check(chair.DestroyedRemaining>100,"A real melee swing also bites apart nearby rest furniture");
            Stand(dog,Vector3.zero);var bamboo=(FoodItemBase)ArenaFactory.CreateItem(2201,dog.transform.position);dog.EquipItem(bamboo);Check(bamboo.TryEat(dog)&&dog.Beetle.RocketPending>.49f,"Eating stolen bamboo runs the Lua reaction and arms the host rocket");int rockets=dog.Beetle.RocketsFired;dog.Beetle.Tick(.49f);Check(dog.Beetle.RocketsFired==rockets,"The rocket does not fire before the half-second boundary");dog.Beetle.Tick(.02f);Check(dog.Beetle.RocketsFired==rockets+1&&dog.Body.linearVelocity.z>20&&dog.Body.linearVelocity.y>8,"The delayed fart launches the real authoritative rigidbody");Stand(dog,new Vector3(-8,0,0));
            Stand(squirrel,new Vector3(3,0,0));for(int i=0;i<7;i++){var food=(FoodItemBase)ArenaFactory.CreateItem(i%2==0?2205:2203,squirrel.transform.position);squirrel.EquipItem(food);squirrel.Carry.DropAll();}
            Check(squirrel.Squirrel.StoredNuts==5,"Picking up food and chestnuts fills at most five stored nuts");
            var rig=squirrel.GetComponentInChildren<LayeredPaperRig>();var cheeks=squirrel.GetComponent<SquirrelStashVisual>();cheeks.TickPresentation(.1f);if(rig)rig.TickRig(.02f);Check(rig?rig.Head.localScale.x>1.25f:cheeks.HeadWidthMultiplier>1.25f,"Stored nuts widen either the layered head or the cached single-card cheek silhouette");
            int nutsBefore=0;foreach(var item in world.Items)if(item&&item.ItemConfigId==2205)nutsBefore++;Hit(panda,squirrel,2,EHitFeedbackKind.HeavyMelee);int nutsAfter=0;foreach(var item in world.Items)if(item&&item.ItemConfigId==2205)nutsAfter++;
            Check(squirrel.Squirrel.StoredNuts==0&&nutsAfter-nutsBefore==5,"A heavy hit spills exactly the stored number as physical pickable chestnuts");
            // Select the last newly spilled nut; an older overflow meal may also be present.
            FoodItemBase nut=null;foreach(var item in world.Items)if(item is FoodItemBase f&&f.ItemConfigId==2205&&!f.WasStashed)nut=f;
            squirrel.EquipItem(nut);Check(squirrel.Squirrel.StoredNuts==0&&!nut.IsHeld,"Spilled food owner grace prevents immediate self-recollection or hand ownership");
            nut.DelayAutoConsumption(squirrel,0);Check(nut.TryConsumeDirectly(squirrel)&&squirrel.Squirrel.StoredNuts==1&&!nut.IsHeld&&!nut.gameObject.activeSelf,"Spilled chestnuts can be stashed hands-free again after owner grace");squirrel.Carry.DropAll();
            int[] forbidden={2001,2004,2301,2303,2403};Stand(rooster,new Vector3(0,0,5));foreach(int id in forbidden){var weapon=ArenaFactory.CreateItem(id,rooster.transform.position+Vector3.forward);rooster.EquipItem(weapon);Check(rooster.HeldItem==null&&!weapon.IsHeld&&weapon.Body.linearVelocity.magnitude>8,"Rooster kicks away a non-basketball weapon: "+id);}
            var ball=rooster.Seagull.SummonOrEquipBasketball(true);Check(ball&&rooster.HeldItem is BasketballWeapon,"Signature ball equips independently of Space");rooster.Attack.Tick(10);Check(rooster.Attack.TryAttack()&&rooster.Seagull.IsBasketballSlamming,"Left attack launches a ranged basketball with its existing shot timer");
            Stand(panda,new Vector3(0,0,10));rooster.SetStatus(EAnimalStatus.Normal,0);rooster.Stamina.Restore(3);Check(rooster.Attack.TryDefend()&&rooster.Seagull.IsCasting,"Full-stamina Space starts the ranged return combo");var balls=ItemBattleWorldController.FindHost();balls.enabled=false;for(int i=0;i<160&&rooster.Seagull.IsCasting;i++)balls.TickWorld(.01f);Check(!rooster.Seagull.IsCasting&&rooster.Stamina.CurrentStamina==0,"Combo returns and clears stamina");            rooster.Carry.ReleaseItem();ball.transform.position=Vector3.up*4;ball.OnThrown(rooster,Vector3.forward*6);for(int i=0;i<3;i++){ball.BounceOnFloor(Vector3.zero);Check(ball.BouncesRemaining==2-i&&ball.Body.linearVelocity.y>5,"The real floor-bounce handler consumes a bounded charge: "+i);}Check(!ball.IsFlying,"The third bounce ends the damaging flight without infinite pinball hits");
            ball.Body.position=ball.transform.position=new Vector3(0,-9,0);yield return new WaitForSeconds(.12f);Check(!ball.gameObject.activeSelf&&!world.Items.Contains(ball),"A cached signature ball below the disk is parked and unregistered");
            var liveBounce=BasketballWeapon.Create(rooster,new Vector3(5,1.5f,-5));liveBounce.OnThrown(rooster,new Vector3(0,-4,0));float bounceLimit=Time.unscaledTime+5;
            while(liveBounce&&liveBounce.BouncesRemaining>0&&Time.unscaledTime<bounceLimit)yield return new WaitForFixedUpdate();
            Check(liveBounce&&liveBounce.BouncesRemaining==0&&!liveBounce.IsFlying,"Real PhysX floor contacts complete all three bounces without an infinite damaging flight");if(liveBounce)Destroy(liveBounce.gameObject);
            foreach(var actor in world.Animals){var paper=actor.GetComponentInChildren<PaperBillboardVisual>();var layers=paper.LayeredRig;if(!layers)continue;for(int i=0;i<40;i++){layers.TickRig(.013f);Check(Quaternion.Angle(layers.Belly.localRotation,Quaternion.identity)<.001f,"Belly never rotates independently: "+actor.AnimalConfigId);Check(Vector3.Distance(layers.ArmShoulderWorldPosition(false),layers.ArmRestShoulderWorldPosition(false))<.001f&&Vector3.Distance(layers.ArmShoulderWorldPosition(true),layers.ArmRestShoulderWorldPosition(true))<.001f,"Both shoulder anchors remain welded: "+actor.AnimalConfigId);}}
            for(int i=0;i<40;i++){if(rig)rig.TickRig(.001f);cheeks.TickPresentation(.001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){if(rig)rig.TickRig(.001f);cheeks.TickPresentation(.001f);dog.Beetle.TickTimers(.001f);rooster.Seagull.ApplyRemote(0,0,0,0);}Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Warm rig, cheek mesh, timers and replicated state hot loops allocate zero managed bytes across 500 ticks");
            Check(Time.timeScale==1&&_warnings.Count==0,"All-star integration preserves the global clock and emits no warnings");
        }
    }
}
