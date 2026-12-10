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
    public sealed class CatBurySmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private AnimalAbilityCue _cue;
        private void OnCue(AnimalAbilityCue e)=>_cue=e;
        private void Check(bool condition,string text){if(!condition)throw new Exception(text);_checks.Add(text);Debug.Log("[CAT BURY PASS] "+text);}
        private void OnLog(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaCatBuryTest");if(flag<0)yield break;_output=args[flag+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
            yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static void Stand(AnimalEntity a,Vector3 p)
        {a.Cat?.CancelBury();a.Carry.DropAll();a.SetCarried(false);a.Flight.CancelFlight();a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.SpecialGauge=0;p.y=a.StandingHeight;a.Body.position=p;a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();}
        private static DamageContext Hit(AnimalEntity attacker,AnimalEntity cat,int item,float damage,EDamageTag tags,float force=0,bool gas=false)
        {var c=new DamageContext();c.Reset(attacker,cat,item,damage,tags,Vector3.right,force);c.CanBeBlocked=false;c.HitPoint=cat.transform.position+Vector3.forward*.6f;if(gas)c.FeedbackKind=EHitFeedbackKind.None;DamagePipeline.Resolve(c);return c;}
        private static void ClearGas(){foreach(var zone in FindObjectsByType<SmellZone>(FindObjectsSortMode.None)){zone.gameObject.SetActive(false);Destroy(zone.gameObject);}}
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"The solo lab fixture starts without changing multiplayer authority");lab.SetSpecies(1004);GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.ClearInputs();
            var cat=lab.Subject;var enemy=world.Animals[1];foreach(var a in world.Animals)if(a!=cat)Stand(a,new Vector3(7+a.EntityId*.4f,0,-6));
            var vfx=ComedyStatusVfxController.Instance;var audio=GetComponent<ArenaCombatAudio>();var paper=cat.GetComponentInChildren<PaperBillboardVisual>();
            Check(ComedyVfxCatalog.Current.Find(EComedyVfxSlot.CatBuryLitter).Candidates.Count==3&&ComedyVfxCatalog.Current.CatLitterMoundTexture,"The ninth VFX slot has A/B/C sand candidates and a separate mound texture");
            Check(paper.FaceExpressions.BuryLitter&&Mathf.Abs(P0BGameplayTuning.Current.CatBuryDuration-1.5f)<.001f,"Cat-specific focused art and the 1.5-second timing load from saved assets");
            float hp=cat.CurrentHp;var zone=SmellZone.Create(cat.transform.position+Vector3.forward*.7f,enemy);yield return new WaitForSeconds(.12f);
            Check(cat.Cat.IsBurying&&!cat.HasStatus(EAnimalStatus.Stun)&&cat.CurrentHp==hp,"Real gas starts litter burial with exactly zero damage and no stun");
            Check(zone.HasTriggeredFor(cat)&&!cat.CanAct&&cat.CanBeLifted,"A zone remembers this cat, locks voluntary actions and leaves the cat grabbable");
            Check(Vector3.Dot(cat.transform.forward,Vector3.ProjectOnPlane(zone.transform.position-cat.transform.position,Vector3.up).normalized)>.95f,"The physical root faces the smell source while digging");
            float stamina=cat.Stamina.CurrentStamina;var before=cat.transform.position;cat.Consume(new PlayerInputCommand{EntityId=cat.EntityId,MoveAxis=Vector2.right,AttackPressed=true,AimDirection=Vector3.right},.02f);yield return new WaitForSeconds(.12f);
            Check(Vector3.ProjectOnPlane(cat.transform.position-before,Vector3.up).magnitude<.15f&&cat.Stamina.CurrentStamina==stamina,"WASD and attacks cannot escape the active digging lock");
            Check(cat.TryTriggerEmote(5001),"T emotes still work while the cat's paws are busy");
            Check(paper.IsBuryLitterPerforming&&paper.FaceLayer.CurrentExpression==EFaceExpression.BuryLitter&&vfx.LastSlot==EComedyVfxSlot.CatBuryLitter,"The paper crouches and uses the focused face with backward sand VFX");
            Check(audio.BuryPlayCount>0&&audio.IsBuryAudioPlaying(cat.EntityId),"Digging starts a cached rhythmic scratch voice");
            yield return Capture("01-cat-digging-sand.png");
            float waited=0;while(cat.Cat.IsBurying&&waited<2){yield return null;waited+=Time.deltaTime;}
            Check(cat.Cat.BuryCompletions==1&&!cat.Cat.IsBurying&&cat.CanAct&&cat.CurrentHp==hp,"An uninterrupted complete dig restores control without gas chip damage");
            Check((!zone||zone.IsBuried)&&vfx.ActiveMoundCount==1&&!audio.IsBuryAudioPlaying(cat.EntityId),"Completion removes the real zone, leaves one mound and stops the scratch sound");
            bool noPhysics=true;for(int i=0;i<8;i++){var mound=vfx.transform.Find("CatLitterMound_VisualOnly_"+i);noPhysics&=mound&&mound.GetComponentsInChildren<Collider>(true).Length==0&&!mound.GetComponent<Rigidbody>();}
            Check(noPhysics,"Pooled litter mounds have no Collider or Rigidbody and cannot obstruct combat");yield return Capture("02-buried-zone-mound.png");vfx.TickEffects(3.1f);Check(vfx.ActiveMoundCount==0,"The three-second decorative mound returns to its pool");
            Stand(cat,Vector3.zero);zone=SmellZone.Create(cat.transform.position,enemy);typeof(SmellZone).GetField("_remaining",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(zone,7f);yield return new WaitForSeconds(.12f);int starts=cat.Cat.BuryStarts;int mounds=vfx.MoundCount;
            var c=Hit(enemy,cat,0,4,EDamageTag.Physical);hp=cat.CurrentHp;Check(c.ActualDamage==4&&!cat.Cat.IsBurying&&cat.CanAct,"A real physical hit interrupts burial and preserves its actual damage");
            yield return new WaitForSeconds(5.15f);Check(cat.CurrentHp==hp&&cat.Cat.BuryStarts==starts&&zone&&zone.HasTriggeredFor(cat),"An interrupted cat remains immune to this seven-second test zone for more than five seconds");
            Check(vfx.MoundCount==mounds&&!audio.IsBuryAudioPlaying(cat.EntityId),"Interrupted digging never produces a reward mound or lingering audio");ClearGas();yield return null;
            Stand(cat,Vector3.zero);zone=SmellZone.Create(cat.transform.position,enemy);yield return new WaitForSeconds(.1f);Check(cat.Cat.BuryStarts==starts+1,"A different smell zone can trigger a new instinct");
            Stand(enemy,new Vector3(1.1f,0,0));Check(enemy.Carry.TryLift(cat)&&cat.IsCarried&&!cat.Cat.IsBurying,"E grabs a digging cat and immediately cancels the instinct");Check(Mathf.Abs(enemy.Carry.HoldDuration-1)<.001f,"The normal one-second Wesker window is unchanged");enemy.Carry.Tick(1.01f);Check(!cat.IsCarried&&!cat.Body.isKinematic,"An expired carry window still releases the cat with a dynamic body");ClearGas();yield return null;
            Stand(cat,Vector3.zero);zone=SmellZone.Create(cat.transform.position,enemy);yield return new WaitForSeconds(.1f);cat.ApplyKnockback(Vector3.right,8);yield return new WaitForFixedUpdate();Check(!cat.Cat.IsBurying&&cat.Body.linearVelocity.x>1,"A genuine knockback interrupts digging without damping its physical launch");ClearGas();yield return new WaitForFixedUpdate();Stand(cat,Vector3.zero);Stand(enemy,new Vector3(6,0,0));
            hp=cat.CurrentHp;c=Hit(enemy,cat,2102,10,EDamageTag.Physical|EDamageTag.Smelly);Check(c.FinalDamage==10&&cat.CurrentHp==hp-10&&!cat.HasStatus(EAnimalStatus.Stun)&&cat.Cat.IsBurying,"A durian body hit keeps one-times physical damage and starts digging without toxic bonus damage");
            Check(string.IsNullOrEmpty(_cue.Text)&&_cue.Kind==16,"The new instinct is expressed without Chinese status text");starts=cat.Cat.BuryStarts;c=Hit(enemy,cat,2102,5,EDamageTag.Physical|EDamageTag.Smelly);Check(!cat.Cat.IsBurying&&cat.Cat.BuryStarts==starts&&c.FinalDamage==5,"A second physical durian interrupts the current dig rather than immediately re-locking the victim");
            hp=cat.CurrentHp;c=Hit(enemy,cat,2102,8,EDamageTag.Smelly,0,true);Check(c.FinalDamage==0&&c.RawDamage==0&&cat.CurrentHp==hp&&cat.Cat.IsBurying&&!cat.HasStatus(EAnimalStatus.Stun),"The Lua reaction also neutralizes synthetic None/Smelly gas contexts");cat.Cat.CancelBury();
            c=Hit(enemy,cat,2102,8,EDamageTag.Smelly);Check(c.FinalDamage==0&&cat.Cat.IsBurying,"Smelly-only contexts are gas even if their caller omitted FeedbackKind.None");cat.Cat.CancelBury();
            var data=new float[audio.BuryClip.samples];audio.BuryClip.GetData(data,0);double energy=0;foreach(float sample in data)energy+=sample*sample;Check(energy>1&&audio.BuryClip.frequency==22050,"The fallback scratch clip contains real non-silent rhythmic PCM");
            var parse=typeof(AnimalVoiceSystem).GetMethod("TryParseEventFromFileName",BindingFlags.NonPublic|BindingFlags.Static);var args=new object[]{"bury_custom.ogg",EVoiceEvent.Idle};Check((bool)parse.Invoke(null,args)&&(EVoiceEvent)args[1]==EVoiceEvent.Bury,"External cat/bury_*.wav, ogg and mp3 names route to the burial voice event");
            ClearGas();Stand(cat,Vector3.zero);zone=SmellZone.Create(cat.transform.position,enemy);yield return new WaitForSeconds(.1f);var tick=(Action)Delegate.CreateDelegate(typeof(Action),paper,typeof(PaperBillboardVisual).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance));
            for(int i=0;i<20;i++){cat.Cat.TickBury(0);vfx.TickEffects(.001f);tick();}long allocated=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++){cat.Cat.TickBury(0);vfx.TickEffects(.001f);tick();}allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;Check(allocated==0,"Warmed burial control, paper and sand VFX loops allocate zero managed bytes across 250 calls");cat.Cat.CancelBury();ClearGas();
            var originalNet=GameEntry.Instance.NetService;var netProperty=typeof(GameEntry).GetProperty("NetService");
            try
            {
                netProperty.SetValue(GameEntry.Instance,new ArenaAnimals.Network.LocalLoopbackNetService());var receive=typeof(ArenaAnimals.Network.ClientWorldReplicator).GetMethod("OnCombatCue",BindingFlags.NonPublic|BindingFlags.Instance);hp=cat.CurrentHp;
                receive.Invoke(GameEntry.Instance.Replicator,new object[]{new ArenaAnimals.Network.CombatCuePacket{CueType=ArenaAnimals.Network.ECombatCueType.AbilityReaction,EntityId=cat.EntityId,IntA=16,FloatA=1.5f,Position=cat.transform.position+Vector3.forward}});
                Check(cat.Cat.IsBurying&&!cat.CanAct&&paper.IsBuryLitterPerforming&&cat.CurrentHp==hp,"The existing client cue receiver starts proxy burial without authoritative damage or a new network message");
                receive.Invoke(GameEntry.Instance.Replicator,new object[]{new ArenaAnimals.Network.CombatCuePacket{CueType=ArenaAnimals.Network.ECombatCueType.AbilityReaction,EntityId=cat.EntityId,IntA=17}});
                Check(!cat.Cat.IsBurying&&!audio.IsBuryAudioPlaying(cat.EntityId),"Reliable proxy interruption releases the paper action and its sound");
            }
            finally{netProperty.SetValue(GameEntry.Instance,originalNet);}
            var rat=world.Animals.Find(a=>a.AnimalConfigId==1003);Stand(cat,new Vector3(-8,0,-5));Stand(rat,Vector3.zero);rat.ApplyHpDelta(25-rat.CurrentHp);hp=rat.CurrentHp;zone=SmellZone.Create(rat.transform.position,cat);yield return new WaitForSeconds(.12f);Check(rat.CurrentHp>hp,"Rat gas affinity keeps its existing healing behavior");ClearGas();
            lab.Demo("bury");yield return new WaitForSeconds(.1f);Check(lab.SelectedAnimalId==1004&&lab.Subject.Cat.IsBurying,"The lab's new burial button plays the real one-and-a-half-second mechanic");lab.Compare(EComedyVfxSlot.CatBuryLitter);Check(world.Animals[0].AnimalConfigId==1004&&world.Animals[1].AnimalConfigId==1004&&world.Animals[2].AnimalConfigId==1004&&vfx.ActiveCount==3,"Cat litter A/B/C comparison uses three cats and three simultaneous candidates");yield return new WaitForSeconds(.12f);yield return Capture("03-cat-bury-abc.png");
            lab.ExitLab();Check(!ComedyLabController.IsActive&&Time.timeScale==1,"Leaving the lab restores the normal match and global clock");Check(_warnings.Count==0,"The complete cat burial run has no runtime warnings or errors");
        }
        private IEnumerator Capture(string file)
        {
            var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,file),image.EncodeToPNG());Destroy(image);foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);File.WriteAllText(Path.Combine(_output,"cat-bury-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
