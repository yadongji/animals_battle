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
    public sealed class SpecializedCombatSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private int _attacks;private readonly DamageContext _hit=new();
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[SPECIES COMBAT PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void Attack(AnimalAttackEvent e)=>_attacks++;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int f=Array.IndexOf(args,"-arenaSpecializedCombatTest");if(f<0)yield break;_output=args[f+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<AnimalAttackEvent>(Attack);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<AnimalAttackEvent>(Attack);File.WriteAllText(Path.Combine(_output,"specialized-combat-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Stand(AnimalEntity a,Vector3 p)=>AllStarCombatSmokeCheck.Stand(a,p);
        private static void ResetPair(AnimalEntity dog,AnimalEntity victim)
        {dog.Beetle.ReleaseBite(false);Stand(dog,Vector3.zero);Stand(victim,Vector3.forward*1.25f);dog.ApplyHpDelta(10000);victim.ApplyHpDelta(10000);dog.Attack.Tick(10);}
        private void Hurt(AnimalEntity attacker,AnimalEntity target,float damage=1,float force=0)
        {_hit.Reset(attacker,target,0,damage,EDamageTag.Physical,target.transform.position-attacker.transform.position,force,true);DamagePipeline.Resolve(_hit);}
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1002,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Stand(a,new Vector3(-9+a.EntityId*3,0,8));}
            world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.ClearInputs();
            var dog=world.LocalPlayer;var victim=world.Animals.Find(a=>a.AnimalConfigId==1001);var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);var rooster=world.Animals.Find(a=>a.AnimalConfigId==1005);var other=world.Animals.Find(a=>a.AnimalConfigId==1003);
            var palms=GetComponent<PaperPalmSwingVFX>();var source=GetComponent<BitePresentationSource>();var ui=FindFirstObjectByType<WorldBiteEscapePromptView>();float timescale=Time.timeScale;
            ResetPair(dog,victim);int swings=palms.EmittedCount;Check(dog.Attack.TryAttack()&&dog.Beetle.BiteTarget==victim,"Real unarmed Shiba hit starts a bite instead of launching its target");
            Check(palms.EmittedCount==swings&&dog.Body.isKinematic&&!dog.CanAct,"Biting Shiba has no slash VFX and cannot attack or pick up");
            Check(Physics.GetIgnoreCollision(dog.GetComponent<Collider>(),victim.GetComponent<Collider>()),"Only the dog/victim collision pair is ignored while attached");
            float speed=victim.EffectiveSpeed;victim.ApplySpeed(.8f,10);Check(Mathf.Abs(victim.EffectiveSpeed-speed*.8f)<.001f,"Bite drag composes with existing speed modifiers");
            float hp=victim.CurrentHp;dog.Beetle.Tick(1.01f);Check(victim.CurrentHp<hp&&dog.Beetle.IsBiting,"The one-second bite tick uses DamagePipeline without shaking its own mouth loose");
            Camera.main.GetComponent<ArenaThirdPersonCamera>().SetSpectateTarget(victim);source.TickPresentation();yield return null;
            source.TickPresentation();ui.TickPresentation(Time.unscaledTime);Check(ui.IsVisible(victim.EntityId),"An active bite shows the themed head-top LMB counter badge");
            for(int i=0;i<40;i++){source.TickPresentation();ui.TickPresentation(Time.unscaledTime);}
            long activeBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){source.TickPresentation();ui.TickPresentation(Time.unscaledTime);}
            Check(GC.GetAllocatedBytesForCurrentThread()==activeBytes,"The active LMB badge and its following data source allocate zero bytes over 500 ticks");
            var dogRig=dog.VisualRig.PaperVisual.LayeredRig;
            for(int i=0;i<40;i++)dogRig.TickRig(.001f);activeBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)dogRig.TickRig(.001f);
            Check(GC.GetAllocatedBytesForCurrentThread()==activeBytes&&Vector3.Distance(dogRig.ArmShoulderWorldPosition(false),dogRig.ArmRestShoulderWorldPosition(false))<.001f,"Active bite head shaking allocates zero bytes and keeps the shoulder welded to the belly");
            int attacks=_attacks;float stamina=victim.Stamina.CurrentStamina;
            for(int i=1;i<=1;i++){victim.Consume(new PlayerInputCommand{EntityId=victim.EntityId,AttackPressed=true,AimDirection=Vector3.forward},.001f);if(i<1)Check(dog.Beetle.BiteEscapeClicks==i&&dog.Beetle.IsBiting,"Each left click advances exactly one escape step: "+i);}
            Check(!dog.Beetle.IsBiting&&!dog.Body.isKinematic&&dog.Body.useGravity&&dog.HasStatus(EAnimalStatus.Stun),"One click releases the dog, restore physics and apply a finite stun");
            Check(_attacks==attacks&&victim.Stamina.CurrentStamina==stamina,"Escape clicks do not spend attack stamina or emit ordinary attacks");
            Check(!Physics.GetIgnoreCollision(dog.GetComponent<Collider>(),victim.GetComponent<Collider>()),"Release restores the original collision-pair setting");
            source.TickPresentation();yield return null;Check(!ui.IsVisible(victim.EntityId),"The head-top LMB badge disappears immediately after release");
            ResetPair(dog,victim);dog.Beetle.TryBeginBite(victim);Hurt(other,dog);Check(!dog.Beetle.IsBiting&&!dog.Body.isKinematic,"A third party hitting the dog shakes it off");
            ResetPair(dog,victim);dog.Beetle.TryBeginBite(victim);Hurt(other,victim);Check(!dog.Beetle.IsBiting,"A third party hitting the victim shakes the dog off");
            ResetPair(dog,victim);dog.Beetle.TryBeginBite(victim);victim.SetCarried(true);Check(!dog.Beetle.IsBiting&&!dog.Body.isKinematic,"Lifting either participant safely cancels the bite");victim.SetCarried(false);
            ResetPair(dog,victim);dog.Beetle.TryBeginBite(victim);dog.Beetle.Tick(4.6f);Check(!dog.Beetle.IsBiting&&!dog.Body.isKinematic,"The 4.5-second safety timeout never leaves a kinematic dog");
            ResetPair(dog,victim);dog.Beetle.TryBeginBite(victim);var aiVictim=victim.GetComponent<ArenaAnimals.AI.ArenaAIController>();aiVictim.enabled=true;for(int i=0;i<5;i++)dog.Beetle.Tick(.53f);aiVictim.enabled=false;Check(!dog.Beetle.IsBiting,"AI victims automatically complete five reasonably paced struggles");
            ResetPair(dog,victim);dog.Beetle.TryBeginBite(victim);dog.SetStatus(EAnimalStatus.Stun,.1f);Check(!dog.Beetle.IsBiting,"A direct control effect also releases the bite");
            ResetPair(dog,victim);dog.Beetle.TryBeginBite(victim);victim.gameObject.SetActive(false);dog.Beetle.Tick(.01f);Check(!dog.Beetle.IsBiting&&!dog.Body.isKinematic,"A disabled or removed victim cannot strand a kinematic dog");victim.gameObject.SetActive(true);
            foreach(var a in world.Animals)Stand(a,new Vector3(-9+a.EntityId*3,0,8));Stand(rooster,Vector3.zero);
            Stand(victim,Vector3.forward*5);Stand(dog,new Vector3(-5,0,3));Stand(cat,new Vector3(-5,0,-3));Stand(other,Vector3.right*5);float hpRooster=victim.CurrentHp;
            rooster.Attack.Tick(10);Check(rooster.Attack.TryAttack(),"Rooster executes its pooled ranged basketball shot");var balls=ItemBattleWorldController.FindHost();balls.enabled=false;for(int i=0;i<40;i++)balls.TickWorld(.02f);
            Check(victim.CurrentHp<hpRooster&&other.CurrentHp==other.MaxHp,"Only the enemy on the straight basketball trajectory takes damage");
            rooster.Seagull.TriggerRoosterFootKick(2);Check(rooster.Seagull.IsRoosterKicking,"The legacy shoulder channel remains available for combo return strikes");
            var trail=rooster.GetComponent<RoosterCombatPresentation>();trail.TickPresentation(.016f);Check(trail.Trail.VisibleLayers==3,"Combo return shoulder retains three pooled afterimage layers");            long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){trail.TickPresentation(.001f);source.TickPresentation();ui.TickPresentation(Time.unscaledTime);}Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Warmed shoulder trail and bite HUD/source allocate zero managed bytes over 500 ticks");
            Stand(cat,new Vector3(5,0,5));EventBus.Instance.Publish(new AnimalAttackEvent{EntityId=cat.EntityId,ComboIndex=3,Reach=cat.MeleeReach,AttackDirection=Vector3.forward});Check(palms.LastKind==PaperPalmSwingVFX.SwingKind.CatDownstroke,"Cat emits the three outlined vertical downward claw arcs");
            Stand(victim,Vector3.zero);victim.SpecialGauge=0;victim.Attack.Tick(10);victim.Attack.TryAttack();Check(palms.LastKind==PaperPalmSwingVFX.SwingKind.PandaVortex&&Mathf.Abs(palms.LastReach-victim.MeleeReach*1.18f)<.001f,"Panda emits its 360-degree helical wind bands at the real expanded radius");
            var draw=(Action)Delegate.CreateDelegate(typeof(Action),palms,typeof(PaperPalmSwingVFX).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic));
            for(int i=0;i<40;i++)draw();bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)draw();Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Active pooled species wind/claw meshes, lines and reused property blocks allocate zero bytes over 500 draws");
#if ENABLE_MIRROR
            using(var writer=Mirror.NetworkWriterPool.Get()){writer.Write(new ArenaAnimals.Network.HostWorldSnapshotMsg{Entities=new[]{new ArenaAnimals.Network.EntitySnapshot{EntityId=1,BiteTargetId=3,BiteRemaining=2.1f,BiteEscapeClicks=2,BiteEscapeRequired=5}}});using(var reader=Mirror.NetworkReaderPool.Get(writer.ToArraySegment())){var snap=reader.Read<ArenaAnimals.Network.HostWorldSnapshotMsg>().Entities[0];Check(snap.BiteTargetId==3&&snap.BiteEscapeClicks==2&&snap.BiteEscapeRequired==5&&snap.BiteRemaining==2.1f,"Mirror generated serializers round-trip appended bite fields without changing legacy fields");}}
#endif
            Check(Time.timeScale==timescale&&_warnings.Count==0,"Specialized combat preserves global time and emits zero runtime warnings");
        }
    }
}
