using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class SquirrelGreedSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;public long hudBytes,promptBytes;}
        private readonly List<string> _checks=new(),_warnings=new();private Report _report=new();private string _output;private float _healed;private int _swallowCues;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[SQUIRREL PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Feedback(HitFeedbackEvent e){if(e.TargetHealing>0)_healed+=e.TargetHealing;}
        private void Cue(AnimalAbilityCue e){if(e.Kind==115)_swallowCues++;}
        internal static void Collect(AnimalEntity actor,int count){for(int i=0;i<count;i++){var food=(FoodItemBase)ArenaFactory.CreateItem(2205,actor.transform.position);actor.Squirrel.Collect(food);}}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-arenaItemBattleSquirrelTest");if(n<0)yield break;_output=args[n+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<HitFeedbackEvent>(Feedback);EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool ok,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<HitFeedbackEvent>(Feedback);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);_report.passed=ok&&_warnings.Count==0;_report.error=error;_report.checks=_checks.ToArray();_report.warnings=_warnings.ToArray();File.WriteAllText(Path.Combine(_output,"squirrel-greed-result.json"),JsonUtility.ToJson(_report,true));Application.Quit(_report.passed?0:1);}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1003,4);XLuaManager.Instance.AutoConfirmDraft();Check(world.InCombat,"Squirrel test runs production combat");world.enabled=false;world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;var props=ItemBattleWorldController.FindHost();props.enabled=false;
            CatCombatTuning.Current.EnableInstinctSlaps=false;foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ItemBattleBatch2SmokeCheck.Reset(a,new Vector3(-8+a.EntityId*3,0,-8));}ItemBattleBatch1SmokeCheck.ClearItems();var actor=world.LocalPlayer;ItemBattleBatch2SmokeCheck.Reset(actor,Vector3.zero);actor.ApplyHpDelta(-40);
            float[] heals={0,4,10,16,22,30};for(int n=1;n<=5;n++){actor.ApplyHpDelta(10000);actor.ApplyHpDelta(-40);float hp=actor.CurrentHp;Collect(actor,n);Check(actor.Squirrel.StoredNuts==n&&actor.CurrentHp==hp,"Auto-stash never heals, count "+n);actor.Consume(new PlayerInputCommand{InteractPressed=true,AimDirection=Vector3.forward},.02f);Check(actor.Squirrel.StoredNuts==0&&actor.SpecialGauge==0&&Mathf.Abs(actor.CurrentHp-hp-heals[n])<.001f,"E consumes all and resolves tier healing through Lua/DamagePipeline: "+n);hp=actor.CurrentHp;actor.Consume(new PlayerInputCommand{InteractPressed=true},.02f);Check(actor.CurrentHp==hp,"Repeated E cannot heal twice from an empty stash");}
            Check(Mathf.Abs(_healed-82)<.001f&&_swallowCues==5,"All tier heals produce real green healing feedback and swallowing cues");
            Collect(actor,5);float before=actor.CurrentHp;var weapon=ArenaFactory.CreateItem(2001,Vector3.right*.5f);Check(ReferenceEquals(actor.Carry.GetInteractionCandidate(),actor.Squirrel),"Stored nuts take priority over nearby ordinary pickups");actor.Consume(new PlayerInputCommand{InteractOrThrowPressed=true},.02f);Check(actor.Squirrel.StoredNuts==5&&actor.CurrentHp==before,"Right click does not consume the stash");
            actor.Consume(new PlayerInputCommand{AttackPressed=true,AimDirection=Vector3.forward},.02f);Check(actor.Squirrel.StoredNuts==5&&actor.CurrentHp==before,"Left click remains attack, not swallowing");actor.ActiveProp.Equip(2501);actor.Consume(new PlayerInputCommand{UseActivePropPressed=true,AimDirection=Vector3.forward},.02f);Check(actor.ActiveProp.UsesRemaining==1&&actor.Squirrel.StoredNuts==5,"Q releases its prop without consuming stored nuts");
            var chair=world.RoundRoot.GetComponentInChildren<RestChairInteractable>();ItemBattleBatch2SmokeCheck.Reset(actor,chair.transform.position);before=actor.CurrentHp;chair.OnInteract(actor);Check(actor.IsRestingAtChair,"Chair rest fixture starts");actor.Consume(new PlayerInputCommand{InteractPressed=true},.02f);Check(!actor.IsRestingAtChair&&actor.Squirrel.StoredNuts==5&&actor.CurrentHp==before,"First E stands up and does not also swallow");
            ItemBattleBatch2SmokeCheck.Reset(actor,Vector3.zero);var enemy=world.Animals[1];ItemBattleBatch2SmokeCheck.Reset(enemy,Vector3.forward*5);var durian=(DurianItem)ArenaFactory.CreateItem(2102,actor.transform.position);durian.OnThrown(enemy,Vector3.forward);durian.OnHitEntity(actor,actor.VisualRig.HeadAnchor.position);yield return new WaitForSeconds(DurianComedyTuning.Current.HeadUnlockDelay+.03f);Check(durian.PinnedTo==actor&&durian.CanPull(actor),"Unlocked head durian fixture remains available before auto-pull");actor.Consume(new PlayerInputCommand{InteractPressed=true},.02f);Check(!durian.PinnedTo&&actor.Squirrel.StoredNuts==5,"E pulls head durian before swallowing nuts");actor.Carry.DropAll();ItemBattleBatch1SmokeCheck.ClearItems();
            ItemBattleBatch2SmokeCheck.Reset(actor,Vector3.zero);float full=actor.CurrentHp;var food=(FoodItemBase)ArenaFactory.CreateItem(2205,actor.transform.position);actor.Squirrel.Collect(food);Check(actor.Squirrel.StoredNuts==5&&food.IsAvailable&&actor.CurrentHp==full,"At five nuts, extra ground chestnuts remain and do not heal");var bars=FindFirstObjectByType<WorldHealthBarView>();yield return null;bars.TickPresentation(Time.unscaledTime);Check(bars.NutBadgeVisible(actor.EntityId)&&bars.NutLabel(actor.EntityId).text=="5"&&bars.NutLabel(actor.EntityId).color.r>.99f,"Five-nut badge is visible in scarlet above the health bar");
            float normal=(actor.transform.position-enemy.transform.position).sqrMagnitude;Check(ArenaAnimals.AI.ArenaAIController.TargetScore(enemy,actor)<normal,"Alarm squirrel gets a modest AI pursuit priority bonus");actor.Consume(new PlayerInputCommand{InteractPressed=true},.02f);yield return null;bars.TickPresentation(Time.unscaledTime);Check(!bars.NutBadgeVisible(actor.EntityId)&&actor.Squirrel.StoredNuts==0,"Swallow removes the badge as the existing byte reaches zero");Collect(actor,3);actor.Squirrel.Spill();Check(actor.Squirrel.StoredNuts==0&&world.Items.Exists(i=>i&&i.ItemConfigId==2205),"Damage spill still scatters retained chestnuts instead of healing");ItemBattleBatch1SmokeCheck.ClearItems();Collect(actor,4);yield return null;
            for(int i=0;i<30;i++){bars.TickPresentation(i*.01f);actor.Carry.GetInteractionCandidate();}long start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)bars.TickPresentation(i*.01f);_report.hudBytes=GC.GetAllocatedBytesForCurrentThread()-start;start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){var c=actor.Carry.GetInteractionCandidate();_ = c?.PromptText;}_report.promptBytes=GC.GetAllocatedBytesForCurrentThread()-start;Check(_report.hudBytes==0&&_report.promptBytes==0,"500 warmed badge animation and E-candidate reads allocate zero bytes");Check(_warnings.Count==0,"Squirrel greedy feast completes without warnings/errors");
        }
    }
}
