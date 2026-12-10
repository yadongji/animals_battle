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
    public sealed class ItemBattleBatch2SmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;public long worldBytes,visualBytes,motorBytes,scatterBytes;}
        private readonly List<string> _checks=new(),_warnings=new();private readonly Report _report=new();private string _output;
        private ArenaWorld _world;private ItemBattleWorldController _system;private readonly DamageContext _hit=new();
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[BATCH2 PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-arenaItemBattleBatch2Test");if(n<0)yield break;_output=args[n+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool ok,string error){Application.logMessageReceived-=Log;_report.passed=ok&&_warnings.Count==0;_report.error=error;_report.checks=_checks.ToArray();_report.warnings=_warnings.ToArray();File.WriteAllText(Path.Combine(_output,"item-battle-batch2-result.json"),JsonUtility.ToJson(_report,true));Application.Quit(_report.passed?0:1);}
        internal static void Reset(AnimalEntity actor,Vector3 point){actor.ActiveProp.Batch2.ReleaseSnow();ItemBattleBatch1SmokeCheck.Reset(actor,point);}
        private void Clear(){foreach(var a in _world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,-8));_system.TickWorld(50);_system.TickWorld(50);ItemBattleBatch1SmokeCheck.ClearItems();}
        private ArenaAnimals.Network.ActivePropSnapshot Effect(byte kind){var s=_system.Snapshot();for(int i=0;i<s.Count;i++)if(s.Get(i).Kind==kind)return s.Get(i);return default;}
        private void Hit(AnimalEntity source,AnimalEntity target,int item,bool melee,float damage=5){_hit.Reset(source,target,item,damage,EDamageTag.Physical,target.transform.position-source.transform.position,0,melee);_hit.CanBeBlocked=false;_hit.ActionId=18;DamagePipeline.Resolve(_hit);}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;_world=ArenaWorld.Instance;_world.StartRound(1001,4);
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString("local P=require('Combat.ItemBattleProps'); assert(#P.Pool==10 and P.Pool[10]==3110 and P.Descriptions[3106] and P.Descriptions[3110])");
#endif
            Check(Array.TrueForAll(GameEntry.Instance.Match.OfferedCards,ItemBattleRules.IsDraftProp),"Live Lua draft uses the ten-prop pool and existing UI API");XLuaManager.Instance.AutoConfirmDraft();_world.enabled=false;
            Check(ItemBattleRules.Enabled&&!ArenaValidationMode.LegacyItemBattle&&_world.InCombat,"Batch2 acceptance exercises real production rules");
            foreach(var a in _world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;}CatCombatTuning.Current.EnableInstinctSlaps=false;
            _world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;_system=ItemBattleWorldController.FindHost();_system.enabled=false;Clear();
            var a0=_world.Animals[0];var a1=_world.Animals[1];var a2=_world.Animals[2];var cat=_world.Animals[3];var t=ItemBattleTuning.Current;var catalog=Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");
            for(int id=2506;id<=2510;id++){Check(ItemBattleRules.IsProp(id)&&ItemBattleRules.IsDraftProp(id+600)&&catalog.Find(id)?.Texture&&catalog.Find(id).Texture.width==512,"Registered final Batch2 art and production IDs: "+id);Reset(cat,Vector3.zero);var item=(ActiveBattlePickup)ArenaFactory.CreateItem(id,Vector3.right*.4f);Check(item.CanInteract(cat)&&cat.Carry.SwapItem(item)&&cat.HeldItem==null&&cat.ActiveProp.ItemId==id,"Cat E equips new Q without a hand slot: "+id);}
            Clear();Reset(a0,Vector3.zero);a0.ActiveProp.Equip(2506);Check(a0.ActiveProp.TryUse(Vector3.forward)&&ItemBattleWorldController.SmokeActive&&a0.ActiveProp.UsesRemaining==0,"Smoke consumes one Q and activates the synchronized global cloud");
            for(int i=0;i<32;i++){var v=ItemBattleWorldController.ScatterLaunch(Vector3.forward*10+Vector3.up*3);float angle=Vector3.Angle(Vector3.forward,Vector3.ProjectOnPlane(v,Vector3.up));Check(angle>=34.99f&&angle<=65.01f&&Mathf.Abs(v.y-3)<.001f,"Smoke scatters 35..65 degrees horizontally without changing the arc: "+i);}
            var chair=ArenaFactory.CreateItem(2001,a0.transform.position);a0.EquipItem(chair);a0.Carry.Process(new PlayerInputCommand{InteractOrThrowPressed=true,InteractOrThrowHeld=true,AimDirection=Vector3.forward},.1f);
            bool anyPreview=false;foreach(var line in a0.GetComponentsInChildren<LineRenderer>())if(line.name=="有限扔人落点"||line.name=="投掷轨迹"||line.name=="蓄力角度锁定")anyPreview|=line.enabled;
            Check(!anyPreview&&a0.Carry.IsCharging,"Smoke hides prediction/landing/lock visuals while retaining the throw charge");
            var durian=ArenaFactory.CreateItem(2102,Vector3.up);durian.OnThrown(a0,Vector3.forward*10);Check(Vector3.Angle(Vector3.forward,durian.Body.linearVelocity)>=34.99f,"Real durian launch passes through the same smoke scatter point");
            a0.ActiveProp.Equip(2503);a0.ActiveProp.TryUse(Vector3.forward);Check(Vector3.Angle(Vector3.forward,Effect(3).Direction)>=34.99f,"Rocket launch is also scattered");a0.ActiveProp.Equip(2504);ItemBattleBatch1SmokeCheck.ClearItems();a0.ActiveProp.TryUse(Vector3.forward);Check(Vector3.Angle(Vector3.forward,Effect(4).Direction)>=34.99f,"TNT launch is also scattered");
            _system.TickWorld(6);Check(!ItemBattleWorldController.SmokeActive,"Global smoke and trajectory restriction expire");Clear();
            Reset(a0,Vector3.zero);Reset(a1,Vector3.forward*2);a0.ActiveProp.Equip(2507);Check(a0.ActiveProp.TryUse(Vector3.forward),"Net launches a real pooled projectile");_system.TickWorld(.1f);_system.TickWorld(.1f);
            Check(a0.ActiveProp.Batch2.NettedRemaining>0&&a1.ActiveProp.Batch2.NettedRemaining>0&&!a0.CanAct&&!a1.CanAct,"Near net catches both caster and enemy, blocking attacks/actions");
            a0.ActiveProp.Batch2.PhysicsDrive(Vector2.down,.02f);Check(a0.Body.linearVelocity.z>0&&!a0.Movement.TryDodge()&&!a0.Attack.TryAttack(),"Net actively gathers the caster toward center and prevents dodge/attack");float hp=a1.CurrentHp;Hit(a0,a1,0,true);Check(a1.CurrentHp<hp,"Netted targets remain damageable");a0.ActiveProp.Tick(3);a1.ActiveProp.Tick(3);_system.TickWorld(3);Check(a0.CanAct&&a1.CanAct,"Net releases control at 2.5 seconds");Clear();
            Reset(a0,Vector3.zero);Reset(a1,Vector3.forward*2);a0.ActiveProp.Equip(2508);Check(a0.ActiveProp.TryUse(Vector3.forward),"Q enters the nine-second bumper car");var car=a0.ActiveProp.Batch2;car.PhysicsDrive(Vector2.down,.1f);Check(Vector3.Angle(Vector3.forward,car.DriveDirection)<=14.51f,"Car max angular velocity prevents an instant U turn");car.SetDirection(Vector3.forward);hp=a0.CurrentHp;Hit(a1,a0,0,true);Check(a0.CurrentHp==hp&&car.CarRemaining>0,"Frontal melee in the 65-degree cone cannot hit the driver");
            Reset(a1,Vector3.right*2);Hit(a1,a0,2001,true);Check(a0.CurrentHp==hp-5&&car.CarRemaining<=0,"Side chair attack breaks the car and damages the driver");a0.ActiveProp.Equip(2508);a0.ActiveProp.TryUse(Vector3.forward);Reset(a1,Vector3.forward*2);Hit(a1,a0,2102,false);Check(car.CarRemaining<=0,"A frontal ranged projectile also breaks the car");
            a0.ActiveProp.Equip(2508);a0.ActiveProp.TryUse(Vector3.forward);Reset(a1,Vector3.forward*1.6f);hp=a1.CurrentHp;car.PhysicsDrive(Vector2.zero,.02f);Check(a1.CurrentHp==hp-12,"Front bumper contact inflicts twelve damage");car.Tick(9.1f);Check(car.CarRemaining<=0,"Fuel expiry breaks the shell and ends the motor");Clear();
            Reset(a0,Vector3.zero);Reset(a1,Vector3.forward*2.2f);a0.ActiveProp.Equip(2509);hp=a1.CurrentHp;Check(a0.ActiveProp.TryUse(Vector3.forward)&&a0.ActiveProp.UsesRemaining==2,"Water uses one of three charges and leaves a real blue pool");for(int i=0;i<6;i++){a1.Movement.TickTimers(.02f);a1.Movement.PhysicsTick(.02f);_system.TickWorld(.02f);yield return new WaitForFixedUpdate();}Check(a1.Body.linearVelocity.z>5&&a1.CurrentHp<hp&&hp-a1.CurrentHp<.5f,"Water overcomes normal movement braking across actual PhysX steps, with tiny damage");
            Clear();Reset(a0,Vector3.zero);Reset(a1,Vector3.forward*2.4f);Reset(a2,Vector3.forward*3.7f);a0.ActiveProp.Equip(2509);a0.ActiveProp.TryUse(Vector3.forward);Reset(a0,Vector3.forward*1.2f);a0.ActiveProp.Equip(2502);Check(a0.ActiveProp.TryUse(Vector3.forward),"Taser fires into an existing water pool");
            Check(a0.ActiveProp.TaserRemaining==1&&a1.ActiveProp.TaserRemaining==1&&a2.ActiveProp.TaserRemaining==1&&Effect(19).RuntimeId>0,"Lua water-electric reaction stuns all animals in the pool, including the shooter");Check(a2.ActiveProp.CharredRemaining==t.WaterCharredDuration&&a2.ActiveProp.FrizzedRemaining>0,"Non-primary victims also receive charred/frizzed snapshots");Clear();
            Reset(a0,Vector3.zero);Reset(a1,Vector3.forward*2);a0.ActiveProp.Equip(2510);Check(a0.ActiveProp.TryUse(Vector3.forward),"Caster enters a controllable giant snowball");var snow=a0.ActiveProp.Batch2;snow.PhysicsDrive(Vector2.left,.1f);Check(Vector3.Angle(Vector3.forward,snow.DriveDirection)<=10.01f,"Snowball steering is smooth and limited");snow.SetDirection(Vector3.forward);_system.TickWorld(.1f);_system.TickWorld(.1f);
            Check(a1.ActiveProp.Batch2.SnowDriverId==a0.EntityId&&!a1.CanAct&&a1.Body.isKinematic&&snow.SnowRadius>t.SnowMinRadius,"Growing snowball captures enemies and carries them without local control");hp=a0.CurrentHp;float hp1=a1.CurrentHp;_system.TickWorld(5);
            Check(a0.ActiveProp.Batch2.SnowDriverId==0&&a1.ActiveProp.Batch2.SnowDriverId==0&&!a1.Body.isKinematic&&a0.CurrentHp<=hp-24&&a1.CurrentHp<=hp1-24,"Timeout bursts and damages every occupant, restoring physical bodies");Clear();
            Reset(a0,Vector3.forward*(_world.Radius-3));Reset(a1,Vector3.forward*(_world.Radius-2.4f));a0.ActiveProp.Equip(2510);hp=a0.CurrentHp;a0.ActiveProp.TryUse(Vector3.forward);for(int i=0;i<20&&snow.SnowDriverId!=0;i++)_system.TickWorld(.1f);
            Check(snow.SnowDriverId==0&&a0.CurrentHp<=hp-t.SnowDamage-t.SnowWallDamageBonus&&Effect(17).RuntimeId>0,"Real ArenaWall contact bursts the snowball with its wall bonus and pooled snowflakes");Clear();
            Reset(a0,Vector3.zero);a0.ActiveProp.Equip(2510);a0.ActiveProp.TryUse(Vector3.forward);var startBall=Effect(16);a0.ActiveProp.ApplyRoot(1);_system.TickWorld(.1f);Check(Vector3.ProjectOnPlane(Effect(16).Position-startBall.Position,Vector3.up).magnitude<.001f,"Root also stops the new snowball motor");a0.ActiveProp.Tick(1.1f);a0.ActiveProp.ApplySlow(1);var slowStart=Effect(16);_system.TickWorld(.1f);Check(Mathf.Abs(Vector3.ProjectOnPlane(Effect(16).Position-slowStart.Position,Vector3.up).magnitude-t.SnowSpeed*t.GlueSpeedFor(a0.AnimalConfigId)*.1f)<.001f,"Glue scales the snowball motor by its configured species multiplier");var snowSample=Effect(16);Clear();
            Reset(a0,Vector3.zero);a0.ActiveProp.Equip(2507);a0.ActiveProp.TryUse(Vector3.forward);_system.TickWorld(1);a0.ActiveProp.Equip(2506);a0.ActiveProp.TryUse(Vector3.forward);a0.ActiveProp.Equip(2509);a0.ActiveProp.TryUse(Vector3.forward);a0.ActiveProp.Equip(2508);a0.ActiveProp.TryUse(Vector3.forward);
            var visuals=_system.GetComponentsInChildren<ItemBattleBatch2Visual>(true);var states=_system.Snapshot();states.Set(states.Count++,snowSample);for(int i=0;i<40;i++){_system.TickWorld(.000001f);car.PhysicsDrive(Vector2.right,.000001f);for(int j=0;j<states.Count;j++)visuals[j].TickPresentation(states.Get(j));ItemBattleWorldController.ScatterLaunch(Vector3.forward);}
            long start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)_system.TickWorld(.000001f);_report.worldBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)car.PhysicsDrive(Vector2.right,.000001f);_report.motorBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)for(int j=0;j<states.Count;j++)visuals[j].TickPresentation(states.Get(j));_report.visualBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)ItemBattleWorldController.ScatterLaunch(Vector3.forward);_report.scatterBytes=GC.GetAllocatedBytesForCurrentThread()-start;
            Check(_report.worldBytes==0&&_report.motorBytes==0&&_report.visualBytes==0&&_report.scatterBytes==0,"500 warmed world/motor/visual/scatter calls each allocate zero managed bytes");
            foreach(var node in _system.GetComponentsInChildren<Transform>(true))if(node.gameObject.layer!=9||!node.CompareTag(ArenaSceneLayers.TagInteractable))throw new Exception("Wrong pooled hierarchy tag/layer: "+node.name);Check(_system.transform.parent==_world.InteractableGroup,"All pooled descendants belong to Interactables and carry layer9/tag");
            _world.enabled=true;var old=_world.RoundRoot;_world.FinishByHealth();GameEntry.Instance.Match.AdvanceRound();yield return null;Check(!old&&!ItemBattleWorldController.SmokeActive,"Round replacement destroys smoke, net, vehicle, water and snow state");Check(_warnings.Count==0,"Batch2 completed with zero runtime warnings/errors");
        }
    }
}
