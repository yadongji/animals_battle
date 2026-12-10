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
    public sealed class PandaSpinSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private AnimalAbilityCue _cue;private AnimalAttackEvent _attack;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[PANDA SPIN PASS] "+text);}
        private void OnLog(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void OnCue(AnimalAbilityCue cue){if(cue.Kind==49)_cue=cue;}
        private void OnAttack(AnimalAttackEvent attack)=>_attack=attack;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaPandaSpinTest");if(flag<0)yield break;_output=args[flag+1];Directory.CreateDirectory(_output);
            Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack);File.WriteAllText(Path.Combine(_output,"panda-spin-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Stand(AnimalEntity a,Vector3 p)=>AllStarCombatSmokeCheck.Stand(a,p);
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);}world.ClearInputs();world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;
            var panda=world.LocalPlayer;var paper=panda.GetComponentInChildren<PaperBillboardVisual>();var rig=paper.LayeredRig;var effect=GetComponent<AnimalAbilityPresentation>();var audio=GetComponent<ArenaCombatAudio>();var palms=GetComponent<PaperPalmSwingVFX>();
            int rings=effect.SpinRingCount,sounds=audio.PandaSpinPlayCount,fans=palms.EmittedCount;float lightDamage=0,lightImpulse=0;
            var directions=new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right};float scale=Time.timeScale;var body=panda.Body;var collider=panda.GetComponent<CapsuleCollider>();float mass=body.mass,height=collider.height;
            var controller=Camera.main.GetComponent<ArenaThirdPersonCamera>();controller.ReadPlayerCameraInput=false;controller.Mode=EArenaCameraMode.LowAngleFollow;
            for(int combo=1;combo<=3;combo++)
            {
                Stand(panda,Vector3.zero);panda.SpecialGauge=0;paper.ResetComedyPresentation();panda.Attack.Tick(panda.Attack.RemainingCooldown+.001f);
                for(int i=0;i<4;i++){var victim=world.Animals[i+1];Stand(victim,directions[i]*2.65f);victim.ApplyHpDelta(10000);}
                float hp=world.Animals[1].CurrentHp;var orientation=paper.FlipRoot.localRotation;
                Check(panda.Attack.TryAttack(),"The real unarmed attack executes windmill combo "+combo);
                float reach=panda.MeleeReach*(combo==3?1.28f:1.18f);
                Check(_attack.ComboIndex==combo&&!_attack.IsWeapon&&Mathf.Abs(_attack.Reach-reach)<.001f,"The original attack event exposes the exact expanded radius: "+combo);
                Check(panda.Panda.IsSpinAttacking&&panda.Panda.SpinCombo==combo&&_cue.Text==(combo==3?"老板旋风!":"")&&Mathf.Abs(_cue.Duration-(combo==3?.38f:.28f))<.001f,"Cue 49 carries the finite duration and heavy-only caption: "+combo);
                for(int i=0;i<4;i++)Check(world.Animals[i+1].CurrentHp<world.Animals[i+1].MaxHp,"Front/back/left/right victim receives pipelined damage: "+combo+" / "+i);
                float damage=hp-world.Animals[1].CurrentHp;if(combo==1)lightDamage=damage;else Check(Mathf.Abs(damage-lightDamage*(combo==3?ConfigTables.Tuning.ThirdHitMultiplier:1))<.02f,"Damage keeps the original light/heavy multipliers: "+combo);
                Check(Mathf.Abs(effect.LastSpinRadius-reach)<.001f&&effect.SpinRingCount==rings+combo&&audio.PandaSpinPlayCount==sounds+combo&&palms.EmittedCount==fans+combo&&palms.LastKind==PaperPalmSwingVFX.SwingKind.PandaVortex,"The full ring matches hit radius and one cached wind sound and helical bands replace the palm fan: "+combo);
                yield return new WaitForFixedUpdate();
                for(int i=0;i<4;i++){var v=Vector3.ProjectOnPlane(world.Animals[i+1].Body.linearVelocity,Vector3.up);Check(Vector3.Dot(v,directions[i])>0,"PhysX flings each victim radially outward: "+combo+" / "+i);}
                if(combo==1)lightImpulse=world.Animals[1].Body.linearVelocity.magnitude;
                if(combo==3)Check(world.Animals[1].Body.linearVelocity.magnitude>lightImpulse&&world.Animals[1].HasStatus(EAnimalStatus.Stun),"The heavy spin preserves extra impulse and third-hit stun");
                float until=Time.unscaledTime+1.3f,maxDegrees=0;bool changed=false;
                while((paper.IsPandaSpinVisual||Time.unscaledTime<until-.8f)&&Time.unscaledTime<until)
                {
                    maxDegrees=Mathf.Max(maxDegrees,paper.PandaSpinVisualDegrees);changed|=Quaternion.Angle(orientation,paper.FlipRoot.localRotation)>20;rig.TickRig(.001f);
                    if(Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))>.001f||Vector3.Distance(rig.ArmShoulderWorldPosition(true),rig.ArmRestShoulderWorldPosition(true))>.001f)throw new Exception("A spin shoulder detached");
                    yield return null;
                }
                Check(changed&&maxDegrees>(combo==3?715:355)&&Quaternion.Angle(orientation,paper.FlipRoot.localRotation)<.1f,"The paper completes exactly one/two turns and restores its original facing: "+combo);
                Check(Quaternion.Angle(rig.Belly.localRotation,Quaternion.identity)<.001f&&paper.CurrentAttackLunge==0,"Only the visual flip spins; belly and shoulders stay connected: "+combo);
                Check(!rig.BossAccessories||rig.BossAccessories.BriefcaseVisible,"The boss briefcase remains visible and attached while empty handed");
            }
            Check(panda.Body==body&&panda.transform.localScale==Vector3.one&&body.mass==mass&&collider.height==height,"Windmill never rotates/scales the physical root or changes its collider/mass");
            foreach(var a in world.Animals)if(a!=panda)Stand(a,new Vector3(-9+a.EntityId*3,0,9));Stand(panda,Vector3.zero);panda.SpecialGauge=0;
            panda.Panda.TriggerSpinAttack(1);Check(panda.Panda.TryRoll()&&panda.Panda.IsRolling&&!panda.Panda.IsSpinAttacking,"Space can interrupt windmill and keeps the original rolling ability");
            panda.Attack.Tick(10);Check(!panda.Attack.TryAttack()&&panda.Panda.IsRolling&&!panda.Panda.IsSpinAttacking,"Active rolling keeps its original ordinary-attack block and cannot add a hidden windmill hitbox");
            panda.Panda.TickRoll(10);Stand(panda,Vector3.zero);paper.ResetComedyPresentation();var chair=ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(chair);panda.Attack.Tick(10);
            Check(panda.Attack.TryAttack()&&_attack.IsWeapon&&!panda.Panda.IsSpinAttacking,"Held-chair attacks keep the weapon path and never begin windmill");panda.Carry.DropAll();
            Stand(panda,Vector3.zero);panda.SetStatus(EAnimalStatus.Crushed,1);panda.Attack.Tick(10);Check(panda.Attack.TryAttack()&&panda.Panda.IsSpinAttacking,"Flattened empty-hand attacks retain their original permission and still emit the windmill cue");yield return null;Check(panda.HasStatus(EAnimalStatus.Crushed)&&paper.IsPandaSpinVisual,"Windmill preserves the flattened body state instead of erasing it");
            Stand(panda,Vector3.zero);panda.SpecialGauge=panda.Definition.special_gauge_max-1;panda.Attack.Tick(10);panda.Attack.TryAttack();Check(panda.HasStatus(EAnimalStatus.Sleep),"Spinning still adds the original attack sleep gauge and can make the boss fall asleep");panda.Panda.Wake(false);Stand(panda,Vector3.zero);panda.SpecialGauge=0;paper.ResetComedyPresentation();
            var tick=(Action)Delegate.CreateDelegate(typeof(Action),paper,typeof(PaperBillboardVisual).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic));
            panda.Panda.ApplySpinCue(3,1000);EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=panda.EntityId,Kind=49,Duration=1000,Text="老板旋风!"});
            for(int i=0;i<60;i++){tick();rig.TickRig(.001f);}long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){tick();rig.TickRig(.001f);}Check(GC.GetAllocatedBytesForCurrentThread()==before,"Warmed active spin, paper, bones and briefcase allocate zero bytes across 500 ticks");
            Check(Time.timeScale==scale&&_warnings.Count==0,"Windmill preserves global time and produces zero warnings");
        }
    }
}
