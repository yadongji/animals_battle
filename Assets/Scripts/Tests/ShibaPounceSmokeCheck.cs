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
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class ShibaPounceSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;public long physicsBytes,presentationBytes;}
        private readonly List<string> _checks=new(),_warnings=new();private readonly Report _report=new();private string _output;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[SHIBA POUNCE PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        internal static void FinishMiss(AnimalEntity dog){if(!dog.Beetle.IsPouncing)return;dog.Beetle.Tick(AllStarCombatTuning.Current.PounceWindup+.01f);dog.Beetle.Tick(AllStarCombatTuning.Current.PounceDuration+.01f);dog.Beetle.Tick(AllStarCombatTuning.Current.PounceMissRecovery+.01f);}
        private static void Reset(AnimalEntity a,Vector3 p){a.Beetle?.CancelTransientState();a.Beetle?.TickTimers(100);a.ActiveProp.Tick(100);a.Cat?.ResetCombatState();AllStarCombatSmokeCheck.Stand(a,p);a.ApplyHpDelta(10000);a.Attack.Tick(100);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-arenaItemBattleShibaTest");if(n<0)yield break;_output=args[n+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool ok,string error){Application.logMessageReceived-=Log;_report.passed=ok&&_warnings.Count==0;_report.error=error;_report.checks=_checks.ToArray();_report.warnings=_warnings.ToArray();File.WriteAllText(Path.Combine(_output,"shiba-pounce-result.json"),JsonUtility.ToJson(_report,true));Application.Quit(_report.passed?0:1);}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1002,4);XLuaManager.Instance.AutoConfirmDraft();world.enabled=false;world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Reset(a,new Vector3(-9+a.EntityId*3,0,-8));}ItemBattleBatch1SmokeCheck.ClearItems();
            var dog=world.LocalPlayer;var panda=world.Animals.Find(a=>a.AnimalConfigId==1001);var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);var t=AllStarCombatTuning.Current;
            Check(ConfigTables.Animals[1004].melee_damage==6&&CatCombatTuning.Current.KickDamage==7,"Runtime JSON cat base damage is six and face-kick damage is seven");
            Reset(cat,Vector3.zero);Reset(panda,Vector3.forward);float hp=panda.CurrentHp;for(int i=0;i<3;i++){cat.Attack.Tick(.12f);Check(cat.Attack.TryAttack(),"Real manual cat slap "+(i+1));}
            Check(Mathf.Abs(hp-panda.CurrentHp-21)<.001f&&panda.IsAlive,"Bare three-slap damage is exactly 6+6+9, without a hidden 1.25 rhythm bonus");Check(cat.Cat.IsOverloaded&&panda.Stains.StainMask==112,"Three-slap overload and the three face/body scratch decals remain");
            Check(t.BiteTickInterval==1&&t.BiteEscapeRequired==1&&t.GlueBiteEscapeRequired==5,"One-second DOT and one-click / five-click glue defaults ship in the asset");
            int[] ids={1003,1005,1004,1002,1001};float[] damage={10,9,8,6,4};for(int i=0;i<ids.Length;i++)Check(t.BiteDamageFor(ids[i],ConfigTables.Animals[ids[i]].mass)==damage[i],"Size-graded bite damage: "+ids[i]);
            Check(t.BiteDamageFor(9999,.1f)==10&&t.BiteDamageFor(9999,5)==4&&t.BiteDamageFor(9999,1)<t.BiteDamageFor(9999,.8f),"Unknown masses use a clamped decreasing interpolation");
            foreach(var target in world.Animals)
            {
                if(target==dog)continue;Reset(dog,Vector3.zero);Reset(target,Vector3.forward*1.2f);hp=target.CurrentHp;Check(dog.Beetle.TryBeginBite(target),"Begin physical bite for species "+target.AnimalConfigId);dog.Beetle.Tick(.99f);Check(target.CurrentHp==hp,"No DOT before the exact one-second boundary");dog.Beetle.Tick(.01f);Check(Mathf.Abs(hp-target.CurrentHp-t.BiteDamageFor(target.AnimalConfigId,target.Mass))<.001f,"One second resolves the configured damage through the pipeline");dog.Beetle.Tick(1.2f);Check(Mathf.Abs(hp-target.CurrentHp-2*t.BiteDamageFor(target.AnimalConfigId,target.Mass))<.001f,"DOT catch-up keeps its fractional remainder");dog.Beetle.ReleaseBite(false);
            }
            Reset(dog,new Vector3(-1.1f,0,0));Reset(panda,Vector3.zero);dog.Beetle.TryBeginBite(panda);dog.Beetle.Tick(.001f);yield return new WaitForFixedUpdate();var local=Quaternion.Inverse(panda.Body.rotation)*(dog.Body.position-panda.Body.position);panda.Body.rotation=Quaternion.Euler(0,90,0);panda.transform.rotation=panda.Body.rotation;dog.Beetle.Tick(.001f);yield return new WaitForFixedUpdate();var turned=Quaternion.Inverse(panda.Body.rotation)*(dog.Body.position-panda.Body.position);Check(Vector3.Distance(Vector3.ProjectOnPlane(local,Vector3.up),Vector3.ProjectOnPlane(turned,Vector3.up))<.025f,"Contact-side local mount remains fixed while the victim rotates");
            panda.Consume(new PlayerInputCommand{EntityId=panda.EntityId,AttackPressed=true},.02f);Check(!dog.Beetle.IsBiting&&dog.HasStatus(EAnimalStatus.Stun)&&!dog.Body.isKinematic,"One real attack input releases and recoils the ordinary dog");
            Reset(dog,Vector3.zero);Reset(panda,Vector3.forward*1.2f);dog.ActiveProp.ApplyGlue();dog.Beetle.TryBeginBite(panda);var hit=new DamageContext();hit.Reset(cat,panda,0,1,EDamageTag.Physical,Vector3.right,3,true);hit.CanBeBlocked=false;hit.StatusToApply=EAnimalStatus.Stun;hit.StatusDuration=.1f;DamagePipeline.Resolve(hit);Check(dog.Beetle.IsBiting&&dog.Beetle.BiteEscapeRequired==5,"Glue still protects the attached bite from third-party heavy control");for(int i=0;i<4;i++)panda.Consume(new PlayerInputCommand{EntityId=panda.EntityId,AttackPressed=true},.02f);Check(dog.Beetle.IsBiting&&dog.Beetle.BiteEscapeClicks==4,"Four clicks do not bypass five-click reinforced glue");panda.Consume(new PlayerInputCommand{EntityId=panda.EntityId,AttackPressed=true},.02f);Check(!dog.Beetle.IsBiting,"The fifth reinforced click safely detaches");
            Reset(dog,Vector3.zero);Reset(panda,Vector3.forward*4);hp=panda.CurrentHp;Check(dog.Attack.TryDefend()&&dog.Beetle.PouncePhase==1&&!dog.CanAct,"Space consumes stamina and locks windup actions");Check(dog.Stamina.CurrentStamina==2&&!dog.Beetle.IsInflated&&dog.Beetle.InflateRemaining==0&&dog.Beetle.DeflateRemaining==0,"Legacy xLua inflate members stay inert without a scale or damage buff");dog.Beetle.Tick(t.PounceWindup+.001f);Check(dog.Beetle.IsPounceDashing&&Mathf.Abs(dog.Body.linearVelocity.z-t.PounceSpeed)<.01f&&dog.Body.linearVelocity.y==t.PounceJumpLift,"Launch applies the configured forward speed and low jump impulse");
            for(int i=0;i<20&&dog.Beetle.IsPounceDashing;i++){dog.Beetle.PhysicsPounce(.02f);dog.Beetle.Tick(.02f);yield return new WaitForFixedUpdate();}Check(dog.Beetle.IsBiting&&dog.Beetle.BiteTarget==panda&&Mathf.Abs(hp-panda.CurrentHp-t.PounceImpactDamage)<.001f,"A real forward flight hits once for six, stops and seamlessly attaches");Check(!dog.Beetle.IsPouncing&&dog.Body.isKinematic,"Impact exits the dynamic dash and switches to the kinematic bite mount");dog.Beetle.ReleaseBite(false);
            foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,-8));Reset(dog,Vector3.zero);dog.Beetle.TryAbility();dog.Beetle.Tick(t.PounceWindup+.001f);dog.Beetle.Tick(t.PounceDuration+.001f);Check(dog.Beetle.PouncePhase==3&&!dog.CanAct&&!dog.Attack.TryAttack(),"Miss enters a finite movement/attack recovery");dog.Beetle.Tick(t.PounceMissRecovery+.001f);Check(!dog.Beetle.IsPouncing&&dog.CanAct&&!dog.Beetle.TryAbility(),"Recovery ends while the 4.2-second cooldown remains");
            Reset(dog,Vector3.right*(world.Radius-dog.CollisionRadius-.18f));dog.transform.rotation=dog.Body.rotation=Quaternion.LookRotation(Vector3.right);Physics.SyncTransforms();dog.Beetle.TryAbility();dog.Beetle.Tick(t.PounceWindup+.001f);dog.Beetle.PhysicsPounce(.02f);Check(dog.Beetle.PouncePhase==3&&!dog.Beetle.IsBiting&&dog.Body.linearVelocity.sqrMagnitude<.001f,"Wall sweep stops before penetration and starts miss recovery");
            Reset(dog,Vector3.zero);Reset(panda,Vector3.forward*1.2f);dog.Stamina.TrySpend(2);dog.Beetle.TryAbility();dog.Beetle.Tick(t.PounceWindup+.001f);dog.Beetle.PhysicsPounce(.02f);Check(dog.Beetle.IsBiting&&dog.Stamina.CurrentStamina==0,"The last stamina segment still permits impact-to-bite despite expenditure exhaustion");dog.Beetle.ReleaseBite(false);Reset(panda,new Vector3(0,0,-8));
            Reset(dog,Vector3.zero);dog.Beetle.TryAbility();dog.Beetle.Tick(t.PounceWindup+.001f);var fx=dog.GetComponent<ShibaPouncePresentation>();var rig=dog.VisualRig.PaperVisual.LayeredRig;for(int i=0;i<40;i++){dog.Beetle.Tick(.000001f);dog.Beetle.PhysicsPounce(.000001f);fx.TickPresentation(.000001f,i*.001f);rig.TickRig(.000001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){dog.Beetle.Tick(.000001f);dog.Beetle.PhysicsPounce(.000001f);}_report.physicsBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){fx.TickPresentation(.000001f,i*.001f);rig.TickRig(.000001f);}_report.presentationBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(_report.physicsBytes==0&&_report.presentationBytes==0,"500 warmed pounce physics/timer and pooled VFX/rig updates allocate zero bytes");Check(Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))<.001f,"Pounce keeps its shoulder welded through SyncAttachmentsToBelly");for(int round=0;round<3;round++)
            {
                world.StartRound(1002,4);XLuaManager.Instance.AutoConfirmDraft();foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;}
                yield return null;dog=world.LocalPlayer;panda=world.Animals.Find(a=>a.AnimalConfigId==1001);Reset(dog,Vector3.zero);Reset(panda,Vector3.forward*1.2f);dog.Beetle.TryBeginBite(panda);panda.Consume(new PlayerInputCommand{EntityId=panda.EntityId,AttackPressed=true},.02f);Check(!dog.Beetle.IsBiting,"Deferred cleanup from the previous round does not erase the new bite index: "+round);
            }
            Check(_warnings.Count==0,"Cat/shiba acceptance has no runtime warnings/errors");
        }
    }
}
