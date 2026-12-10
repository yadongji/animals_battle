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
using ArenaAnimals.Network;
namespace ArenaAnimals.Tests
{
    public sealed class GlueLiquidSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;public long logicBytes,visualBytes;}
        private readonly List<string> _checks=new(),_warnings=new();private Report _report=new();private string _output;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[LIQUID GLUE PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-arenaItemBattleGlueTest");if(n<0)yield break;_output=args[n+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool ok,string error){Application.logMessageReceived-=Log;_report.passed=ok&&_warnings.Count==0;_report.error=error;_report.checks=_checks.ToArray();_report.warnings=_warnings.ToArray();File.WriteAllText(Path.Combine(_output,"glue-liquid-result.json"),JsonUtility.ToJson(_report,true));Application.Quit(_report.passed?0:1);}
        private static ActivePropSnapshot Pool(ItemBattleWorldController system){var states=system.Snapshot();for(int i=0;i<states.Count;i++)if(states.Get(i).Kind==1)return states.Get(i);return default;}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();world.enabled=false;world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;var system=ItemBattleWorldController.FindHost();system.enabled=false;CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ItemBattleBatch2SmokeCheck.Reset(a,new Vector3(-9+a.EntityId*3,0,-8));}ItemBattleBatch1SmokeCheck.ClearItems();var t=ItemBattleTuning.Current;var owner=world.Animals[0];var dog=world.Animals[1];
            Check(t.GlueRadius==1.45f&&t.GluePoolDuration==4&&t.GlueDuration==4&&t.GlueSlowMaxDuration==2&&t.GlueUnstickDuration==1.5f,"Liquid glue ships the requested radius/lifetimes/cap/protection");
            float[] expected={.32f,.42f,.72f,.52f,.52f};for(int i=0;i<world.Animals.Count;i++)
            {
                var a=world.Animals[i];a.ActiveProp.ApplySlow(10);Check(a.ActiveProp.SpeedMultiplier==expected[i]&&a.ActiveProp.GlueSlowRemaining==2,"Species slow multiplier and a clamped single application: "+a.AnimalConfigId);a.ActiveProp.Tick(2);Check(a.ActiveProp.GlueProtectionRemaining>1.49f&&a.ActiveProp.GlueSlowRemaining==0&&a.ActiveProp.SpeedMultiplier==1&&!a.ActiveProp.BlocksDodge,"Two-second budget ejects the target and unlocks dodge");a.ActiveProp.ApplySlow(20);Check(a.ActiveProp.GlueSlowRemaining==0,"Protection rejects all incoming slow sources");a.ActiveProp.Tick(1.49f);a.ActiveProp.ApplySlow(.18f);Check(a.ActiveProp.GlueSlowRemaining==0,"A nearly finished protection window is not refreshed");a.ActiveProp.Tick(.02f);a.ActiveProp.ApplySlow(.18f);Check(a.ActiveProp.GlueSlowRemaining>0,"New adhesion becomes possible after protection expires");a.ActiveProp.Tick(100);
            }
            ItemBattleBatch2SmokeCheck.Reset(owner,Vector3.zero);owner.ActiveProp.Equip(2501);Check(owner.ActiveProp.TryUse(Vector3.forward),"Q creates the reusable liquid pool");var pool=Pool(system);ItemBattleBatch2SmokeCheck.Reset(owner,Vector3.left*8);ItemBattleBatch2SmokeCheck.Reset(dog,pool.Position+Vector3.right*(t.GlueRadius+.08f));system.TickWorld(.01f);Check(dog.ActiveProp.GlueSlowRemaining==0,"An actor just outside 1.45m is not slowed");ItemBattleBatch2SmokeCheck.Reset(dog,pool.Position);system.TickWorld(.01f);Check(dog.ActiveProp.SpeedMultiplier==t.GlueSpeedFor(dog.AnimalConfigId),"An actor inside the real pool uses its species tuning");
            ItemBattleBatch2SmokeCheck.Reset(owner,pool.Position+Vector3.back*.8f);owner.ActiveProp.ApplyGlue();for(int i=0;i<220;i++){dog.ActiveProp.Tick(.01f);owner.ActiveProp.Tick(.01f);system.TickWorld(.01f);dog.ActiveProp.ApplySlow(.18f);}Check(dog.ActiveProp.GlueProtectionRemaining>1.2f&&dog.ActiveProp.GlueSlowRemaining==0,"Pool, contact aura and duplicate applications share one real-time two-second budget");dog.ActiveProp.Tick(1.51f);owner.ActiveProp.Tick(1.51f);system.TickWorld(.01f);Check(dog.ActiveProp.GlueSlowRemaining>0,"Still-live pool can reapply only after a complete unstick period");system.TickWorld(5);owner.ActiveProp.Tick(100);dog.ActiveProp.Tick(100);
            ItemBattleBatch2SmokeCheck.Reset(owner,Vector3.zero);ItemBattleBatch2SmokeCheck.Reset(dog,Vector3.forward*.9f);owner.ActiveProp.ApplyGlue();owner.ActiveProp.Tick(.01f);Check(dog.ActiveProp.GlueSlowRemaining>0&&system.ActiveCount==0,"Coating alone, without a pool, makes close body contact sticky");ItemBattleBatch2SmokeCheck.Reset(dog,Vector3.forward*5);owner.ActiveProp.Tick(.01f);Check(dog.ActiveProp.GlueSlowRemaining==0,"Distant opponents are not affected by contact coating");
            dog.ActiveProp.ApplySlow(.5f);dog.ActiveProp.Tick(.5f);dog.ActiveProp.Tick(.5f);dog.ActiveProp.ApplySlow(5);Check(Mathf.Abs(dog.ActiveProp.GlueSlowRemaining-1.5f)<.001f,"Short separation does not reset the shared exposure budget");dog.ActiveProp.Tick(100);
            ItemBattleBatch2SmokeCheck.Reset(dog,Vector3.zero);ItemBattleBatch2SmokeCheck.Reset(owner,Vector3.forward*1.2f);dog.ActiveProp.ApplyGlue();Check(dog.Beetle.TryBeginBite(owner),"Coated dog can start its original bite");var hit=new DamageContext();hit.Reset(world.Animals[2],owner,0,1,EDamageTag.Physical,Vector3.right,3,true);hit.StatusToApply=EAnimalStatus.Stun;hit.StatusDuration=.2f;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);Check(dog.Beetle.IsBiting&&dog.Beetle.BiteEscapeRequired==AllStarCombatTuning.Current.GlueBiteEscapeRequired,"Third-party heavy control preserves coated bite and double escape requirement");dog.Beetle.CancelTransientState();ItemBattleBatch2SmokeCheck.Reset(owner,Vector3.zero);ItemBattleBatch2SmokeCheck.Reset(dog,Vector3.forward*.9f);owner.ActiveProp.Equip(2501);owner.ActiveProp.TryUse(Vector3.forward);yield return null;
            var visuals=system.GetComponentsInChildren<ItemBattlePropVisual>(true);var state=Pool(system);var liquid=system.transform.Find("ActiveProp_Pooled_0/TransparentLiquidGluePuddle");Check(liquid&&liquid.GetComponent<Renderer>().sharedMaterial.renderQueue==3000&&liquid.GetComponent<Renderer>().sharedMaterial.GetFloat("_Mode")==2,"Liquid uses one actual Standard Fade transparent material");var block=new MaterialPropertyBlock();liquid.GetComponent<Renderer>().GetPropertyBlock(block);Check(block.GetColor("_Color").a>0&&block.GetColor("_Color").a<.5f,"Pool opacity is translucent and not a yellow opaque block");
            for(int i=0;i<30;i++){owner.ActiveProp.Tick(.00001f);dog.ActiveProp.Tick(.00001f);system.TickWorld(.00001f);visuals[0].TickPresentation(state);}long start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){dog.ActiveProp.Tick(.00001f);owner.ActiveProp.Tick(.00001f);system.TickWorld(.00001f);}_report.logicBytes=GC.GetAllocatedBytesForCurrentThread()-start;start=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)visuals[0].TickPresentation(state);_report.visualBytes=GC.GetAllocatedBytesForCurrentThread()-start;Check(_report.logicBytes==0&&_report.visualBytes==0,"500 warmed pool/contact/budget and transparent visual updates each allocate zero managed bytes");Check(_warnings.Count==0,"Liquid glue acceptance finishes without warnings/errors");
        }
    }
}
