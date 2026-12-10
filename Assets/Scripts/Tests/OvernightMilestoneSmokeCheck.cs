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
using ArenaAnimals.Presentation;
using ArenaAnimals.Network;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class OvernightMilestoneSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error,milestone;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output,_milestone="C";
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[OVERNIGHT PASS] "+message);}
        private void OnLog(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaOvernightTest");if(flag<0)yield break;_output=args[flag+1];int stage=Array.IndexOf(args,"-arenaMilestone");if(stage>=0)_milestone=args[stage+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static PaperBillboardVisual Paper(AnimalEntity a)=>a.GetComponentInChildren<PaperBillboardVisual>();
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"The existing solo comedy laboratory remains available");GetComponent<ArenaPlayerInput>().enabled=false;Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;
            float clock=Time.timeScale;var signatures=new HashSet<Vector3>();
            for(int id=1001;id<=1005;id++)
            {
                lab.SetSpecies(id);lab.Demo("gait");yield return new WaitForSeconds(.4f);var actor=lab.Subject;var paper=Paper(actor);
                Check(actor.Body.linearVelocity.sqrMagnitude>.1f&&paper.ActiveGaitAnimalId==id,"Animal "+id+" drives its dedicated gait through real physical walking (velocity="+actor.Body.linearVelocity+", gait="+paper.ActiveGaitAnimalId+")");
                var profile=AnimalComedyMotionTuning.Current.Find(id);Check(signatures.Add(new Vector3(profile.Frequency,profile.Lean,profile.Sway)),"Animal "+id+" has a distinct cadence, lean and sway profile");
                lab.Demo("normal");Check(actor.Attack.TryDefend(),"Space invokes animal "+id+" ability through the existing attack/defend entry");
                Check(id==1005?actor.Seagull.IsCasting&&actor.Stamina.IsFull:id==1004&&!actor.Cat.IsKicking?actor.Stamina.IsFull:actor.Stamina.CurrentStamina<3,"Animal "+id+" space ability uses its stamina cost; the cat's no-target hop is free");
                if(id==1001)Check(actor.Panda.IsRolling,"Panda space activates the authoritative timed bowling roll");
                if(id==1002)Check(actor.Beetle.IsPouncing,"Shiba Space starts its bounded pounce");
                if(id==1003)Check(actor.Movement.IsInvulnerable,"Rat keeps its brief agile dodge invulnerability");
                if(id==1004)Check((actor.Cat.IsKicking&&actor.Cat.KickCooldownRemaining>0)||(actor.Cat.Bursts>0&&actor.Body.linearVelocity.y>2.5f),"Cat space chooses a target-range face-kick or a no-target startled hop");
                if(id==1005)Check(actor.Seagull.IsCasting,"Rooster Space starts the full-stamina ranged combo");
                yield return new WaitForSeconds(.1f);Check(id==1004?(paper.IsHissPerforming||actor.Cat.IsKicking):(paper.IsSpacePerforming||(actor.Beetle&&actor.Beetle.IsPouncing)||(actor.Seagull&&actor.Seagull.IsCasting)),"Animal "+id+" consumes its replicated presentation cue or snapshotted cat kick");
                yield return Capture("A-space-"+id+".png");
            }
            lab.SetSpecies(1001);var panda=lab.Subject;var world=ArenaWorld.Instance;
            for(int i=1;i<3;i++){var target=world.Animals[i];target.Body.position=new Vector3(i==1?-.7f:.7f,target.StandingHeight,.5f);target.transform.position=target.Body.position;target.Body.linearVelocity=Vector3.zero;}
            Physics.SyncTransforms();Check(panda.Panda.TryRoll(),"Panda roll starts with nearby targets");float hp1=world.Animals[1].CurrentHp,hp2=world.Animals[2].CurrentHp;panda.Panda.TickRoll(.02f);
            Check(panda.Panda.RollHitCount>=2&&world.Animals[1].CurrentHp<hp1&&world.Animals[2].CurrentHp<hp2,"One panda roll deals real pipelined damage and knocks two different opponents");
            panda.Panda.TickRoll(.1f);Check(panda.Panda.RollHitCount==2,"A single roll cannot damage the same opponent repeatedly");
            lab.Demo("flat");float flatUntil=Time.unscaledTime+.5f;while((Paper(panda).ActiveGaitAnimalId!=0||Paper(panda).PoseRoot.localScale.y>=.43f)&&Time.unscaledTime<flatUntil)yield return null;
            Check(Paper(panda).ActiveGaitAnimalId==0&&Paper(panda).PoseRoot.localScale.y<.43f,"Readable flattened biscuit overrides every animal walking gait");
            lab.Demo("normal");lab.Demo("gait");yield return new WaitForSeconds(.1f);var visual=Paper(panda);var tick=(Action)Delegate.CreateDelegate(typeof(Action),visual,typeof(PaperBillboardVisual).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance));for(int i=0;i<30;i++)tick();long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++)tick();bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed animal gait, dust and cached afterimage loops allocate zero managed bytes across 250 calls");
            Check(Time.timeScale==clock,"Animal motion and abilities do not modify the global clock");lab.ExitLab();Check(Time.timeScale==1&&!ComedyLabController.IsActive,"Exiting the laboratory restores the normal existing match");
#if ENABLE_MIRROR
            using(var writer=Mirror.NetworkWriterPool.Get()){writer.Write(new HostWorldSnapshotMsg{Entities=new[]{new EntitySnapshot{EntityId=1,Velocity=Vector3.right*4}}});using(var reader=Mirror.NetworkReaderPool.Get(writer.ToArraySegment()))Check(reader.Read<HostWorldSnapshotMsg>().Entities[0].Velocity==Vector3.right*4,"Mirror snapshots preserve the authoritative visual velocity");}
#endif
            var originalNet=GameEntry.Instance.NetService;var property=typeof(GameEntry).GetProperty("NetService");
            try
            {
                property.SetValue(GameEntry.Instance,new LocalLoopbackNetService());var replicator=GameEntry.Instance.Replicator;
                replicator.ApplySnapshotExternal(new WorldSnapshot{Tick=900,Round=1,Phase=EMatchPhase.Combat,ArenaRadius=14,PhaseTimer=50,Entities=new List<EntitySnapshot>{new(){EntityId=1,AnimalConfigId=1001,Hp=100,MaxHp=140,Stamina=3,Position=new Vector3(0,1,0),Rotation=Quaternion.identity,Velocity=Vector3.right*4}}});
                yield return new WaitForSeconds(.12f);var proxy=replicator.GetProxy(1);Check(proxy&&proxy.Body.isKinematic&&Paper(proxy).ActiveGaitAnimalId==1001,"A pure client kinematic proxy animates its dedicated gait from host velocity without local physics");replicator.ClearAll();
            }
            finally{property.SetValue(GameEntry.Instance,originalNet);}
            if(_milestone!="A"){var b=RunB();while(b.MoveNext())yield return b.Current;}
            if(_milestone=="C"){var c=RunC();while(c.MoveNext())yield return c.Current;}
            Check(_warnings.Count==0,"Milestone runtime reports no warnings or errors");
        }
        private void StartMatch(int animal)
        {
            // These fixtures script every combat hit. Autonomous cat proximity slaps
            // otherwise start unrelated NPC Hurt voices during the music duck/release probe.
            CatCombatTuning.Current.EnableInstinctSlaps=false;
            ArenaWorld.Instance.StartRound(animal,4);XLuaManager.Instance.AutoConfirmDraft();GetComponent<ArenaPlayerInput>().enabled=false;ArenaWorld.Instance.ClearInputs();
            foreach(var ai in FindObjectsByType<ArenaAnimals.AI.ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;
            foreach(var actor in ArenaWorld.Instance.Animals){ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);Stand(actor,actor.EntityId==1?Vector3.zero:new Vector3(actor.EntityId*2,0,6));}
        }
        private static void Stand(AnimalEntity actor,Vector3 point){actor.gameObject.SetActive(true);actor.Carry.DropAll();actor.SetCarried(false);actor.Flight.CancelFlight();actor.SetStatus(EAnimalStatus.Normal,0);actor.Movement.ResetControl();actor.SpecialGauge=0;actor.Stamina.Restore(3);point.y=actor.StandingHeight;actor.Body.isKinematic=false;actor.Body.position=point;actor.transform.SetPositionAndRotation(point,Quaternion.identity);actor.Body.linearVelocity=actor.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();}
        private IEnumerator RunB()
        {
            var achievements=ArenaAchievementSystem.Instance;Check(achievements&&achievements.PersistencePath.StartsWith(_output,StringComparison.OrdinalIgnoreCase),"Smoke achievements use an isolated JSON file, never the player's real save");
            StartMatch(1001);var world=ArenaWorld.Instance;var player=world.LocalPlayer;var target=world.Animals[1];Stand(target,Vector3.forward);var damage=new DamageContext();
            damage.Reset(player,target,2001,4,EDamageTag.Physical,Vector3.forward,0,true);damage.CanBeBlocked=false;DamagePipeline.Resolve(damage);Check(achievements.Records[0].unlocked,"A real chair hit applies flattening and unlocks chair master");
            damage.Reset(player,target,0,2,EDamageTag.Physical,Vector3.forward,12,true);damage.CanBeBlocked=false;DamagePipeline.Resolve(damage);Check(achievements.Records[4].unlocked,"A real second hit on a biscuit unlocks the frisbee achievement");
            Stand(target,Vector3.forward);player.GetComponent<AnimalDigestionComp>().Burp();Check(achievements.Records[5].unlocked,"The actual burp pipeline counts an enemy that was physically repelled");
            Stand(target,new Vector3(-.6f,0,.5f));Stand(world.Animals[2],new Vector3(.6f,0,.5f));player.Panda.TryRoll();player.Panda.TickRoll(.02f);Check(achievements.Records[6].unlocked,"One real two-target panda roll unlocks bulldozer");
            StartMatch(1004);player=world.LocalPlayer;var zone=SmellZone.Create(player.transform.position+Vector3.forward,world.Animals[1]);Check(player.Cat.TryBeginBury(zone,zone.transform.position),"The cat begins a real litter-bury action");player.Cat.TickBury(1.51f);bool credited=achievements.Records[1].unlocked;float totalBuried=achievements.LifetimeTotals[1];player.Cat.TryBeginBury(null,player.transform.position);player.Cat.TickBury(1.51f);Check(credited&&totalBuried==achievements.LifetimeTotals[1],"Only completing burial of an actual smell zone credits the janitor achievement");
            StartMatch(1003);player=world.LocalPlayer;target=world.Animals[1];var fruit=(DurianItem)ArenaFactory.CreateItem(2102,player.transform.position);fruit.OnThrown(target,Vector3.forward*8);fruit.OnHitEntity(player,player.VisualRig.HeadAnchor.position);yield return new WaitForSeconds(1.06f);Check(fruit.CanPull(player),"The existing one-second durian lock expires normally");fruit.Pull(player);player.ReleaseHeldItem();fruit.OnThrown(player,Vector3.forward*8);fruit.OnHitEntity(target,target.transform.position);Check(achievements.Records[2].unlocked,"Pulling a head durian and really hitting another animal unlocks durian pass");
            StartMatch(1002);player=world.LocalPlayer;for(int i=0;i<3;i++){ShibaPounceSmokeCheck.FinishMiss(player);player.Beetle.Tick(11.5f);player.Stamina.Restore(3);Check(player.Beetle.TryAbility(),"The real bounded Shiba pounce "+(i+1)+" succeeds after cooldown");}Check(achievements.Records[7].unlocked,"Three real pounces unlock the migrated tough-guy achievement without changing its persistent ID");
            StartMatch(1001);player=world.LocalPlayer;target=world.Animals[1];player.ApplyHpDelta(-45);var chair=FindFirstObjectByType<RestChairInteractable>();Stand(player,chair.transform.position);chair.OnInteract(player);for(int i=0;i<7;i++)chair.Tick(.5f);Check(achievements.Records[8].unlocked,"At least twenty actual uninterrupted chair healing credits slacker");chair.Leave();
            ArenaWorldApi.EquipActorCards(1,3009,0,0);player.SetStatus(EAnimalStatus.Normal,0);player.ApplyHpDelta(4-player.CurrentHp);var food=(FoodItemBase)ArenaFactory.CreateItem(2203,player.transform.position);food.OnThrown(target,Vector3.forward*8);food.OnHitEntity(player,player.transform.position);Check(achievements.Records[9].unlocked,"An actual low-HP iron stomach rescue unlocks miracle");
            EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=1,TargetId=2,Kind=EComedyMetric.WallBounce,Value=2});Check(!achievements.Records[3].unlocked,"Two contact counts are below the pinball threshold");EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=1,TargetId=2,Kind=EComedyMetric.WallBounce,Value=3});Check(achievements.Records[3].unlocked&&achievements.UnlockedCount==10,"The third counted bounce completes all ten distinct achievement rules");
            achievements.Save();achievements.Records[0].unlocked=false;achievements.Reload();Check(achievements.UnlockedCount==10&&File.Exists(achievements.PersistencePath)&&achievements.LifetimeTotals[0]>0,"All ten unlocks and cumulative statistics survive a JSON save/reload roundtrip");
            AchievementWallView.Instance.Toggle();Check(AchievementWallView.IsOpen&&ArenaCameraUiFocus.IsAnyOpen,"Achievement wall opens on the popup layer and releases gameplay focus");yield return Capture("B-achievement-wall.png");AchievementWallView.Instance.Close();Check(!AchievementWallView.IsOpen,"Closing the wall clears its focus claim");
            for(int round=1;round<=2;round++){player=world.LocalPlayer;player.ApplyHpDelta(1000);world.FinishByHealth();GameEntry.Instance.Match.AdvanceRound();XLuaManager.Instance.AutoConfirmDraft();foreach(var actor in world.Animals)ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);}
            player=world.LocalPlayer;foreach(var actor in world.Animals){Stand(actor,actor.EntityId==1?Vector3.zero:new Vector3(actor.EntityId*2,0,6));if(actor.EntityId!=1)actor.ApplyHpDelta(-actor.MaxHp*.5f);}var finalFruit=(DurianItem)ArenaFactory.CreateItem(2102,player.transform.position);finalFruit.OnThrown(world.Animals[1],Vector3.forward*8);finalFruit.OnHitEntity(player,player.VisualRig.HeadAnchor.position);player.SetStatus(EAnimalStatus.Crushed,8);EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=1,Kind=22,Duration=DurianComedyTuning.Current.BrokenChairDuration});AnimalEffects.Cue(player,3,"",1.2f);yield return new WaitForSeconds(.1f);float hp=player.CurrentHp;world.FinishByHealth();
            var podium=MatchPodiumPresenter.Instance;Check(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.MatchSummary&&podium.IsActive,"The actual third round enters summary and raises the 3D podium");Check((podium.GetRemains(1).Flags&15)==15,"Podium preserves head durian, chair frame/bump, flattened body and green retching tint together");Check(player.CurrentHp==hp&&player.HasStatus(EAnimalStatus.Crushed),"Presentation never cleans up HP or the physical actor's final biscuit state");yield return null;Check(podium.PodiumRoot.GetComponentsInChildren<Rigidbody>(true).Length==0&&podium.PodiumRoot.GetComponentsInChildren<Collider>(true).Length==0,"The podium and remains avatars contain no combat physics");Check(Camera.main.GetComponent<ArenaThirdPersonCamera>().IsPodiumView,"Summary smoothly selects the close podium camera");yield return new WaitForSeconds(1);yield return Capture("B-preserved-podium.png");
            var neckRemains=podium.PodiumRoot.Find("Remains_1");var neckPose=neckRemains.Find("PreservedPaperPose");var neckHead=neckPose.Find("Head");var neckChair=neckRemains.Find("BrokenChairFrame_VisualOnly");
            Check(neckHead&&neckChair&&(neckChair.position-neckHead.position-Vector3.up*.04f).sqrMagnitude<.0001f,"The real layered podium collar uses the preserved head/shoulder junction instead of a belly-height estimate");
            var neckTilt=Quaternion.Inverse(neckPose.rotation)*neckChair.rotation;Check(Mathf.Abs(Mathf.DeltaAngle(0,neckTilt.eulerAngles.x)-14)<.01f&&Mathf.Abs(neckChair.localScale.x-1.06f)<.001f,"Podium and live collar share the same forward tilt and tightened scale without applying GameplayScale twice");
            var podiumBump=neckRemains.Find("CartoonBump_VisualOnly");Check((podiumBump.Find("RosySwelling").localScale-new Vector3(.21f,.26f,.20f)).sqrMagnitude<.000001f&&podiumBump.localScale.y>=.94f&&podiumBump.localScale.y<=1.06f,"Preserved remains reuse the restrained fully grown bump rather than the old oversized swelling");
            Check(podiumBump.Find("BumpStar_0")&&podiumBump.Find("BumpStar_1")&&podiumBump.Find("BumpStar_2")&&!podiumBump.Find("BumpStar_3"),"The actual podium reuses exactly three small orbiting gold stars");
            for(int i=0;i<25;i++)podium.TickPresentation(.01f);long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++)podium.TickPresentation(.01f);bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed podium, counter-scaled eyes and orbiting stars allocate zero managed bytes");
            var timedRemains=podium.PodiumRoot.Find("Remains_1");var timedChair=timedRemains.Find("BrokenChairFrame_VisualOnly");var timedBump=timedRemains.Find("CartoonBump_VisualOnly");var timedHands=timedRemains.Find("HeadHugPaws_VisualOnly");
            Check(timedChair&&!timedChair.gameObject.activeSelf&&timedBump&&!timedBump.gameObject.activeSelf&&timedHands&&!timedHands.gameObject.activeSelf,"The actual podium expires its punched wooden collar, bump/stars and head-hug hands together after 1.5 seconds");
            Check(timedChair.Find("JaggedOrangeWoodCollar")&&!timedChair.Find("DanglingLeg")&&!timedChair.Find("CrookedBackrest"),"Preserved podium geometry uses the same leg-free punched wooden collar");
#if ENABLE_MIRROR
            using(var writer=Mirror.NetworkWriterPool.Get()){writer.Write(new HostWorldSnapshotMsg{Remains=podium.NetworkRemains,Scores=new MatchScoreSet{A=15,B=9}});using(var reader=Mirror.NetworkReaderPool.Get(writer.ToArraySegment())){var result=reader.Read<HostWorldSnapshotMsg>();Check(result.Remains.Ready&&(result.Remains.A.Flags&15)==15&&result.Scores.A==15,"Mirror snapshots preserve final cosmetics and cumulative podium scores");}}
#endif
            world.StartRound(1001,4);Check(!podium.IsActive&&!Camera.main.GetComponent<ArenaThirdPersonCamera>().IsPodiumView,"Replay destroys podium cosmetics and restores the normal camera");
        }
        private IEnumerator RunC()
        {
            // Isolate the measured voice from random idle chatter by other living animals.
            var voices=AnimalVoiceSystem.Instance;bool idleBefore=voices.EnableIdleChatter;voices.EnableIdleChatter=false;
            for(int id=1;id<=5;id++)voices.StopVoiceEvent(id,EVoiceEvent.Idle);
            StartMatch(1001);var music=ArenaDynamicMusicDirector.Instance;var world=ArenaWorld.Instance;var player=world.LocalPlayer;float clock=Time.timeScale,fixedStep=Time.fixedDeltaTime;
            Check(music&&music.TrackA&&music.TrackB&&music.TrackA!=music.TrackB,"Dynamic music owns two reusable independent loop sources");Check(Resources.Load<ArenaAudioMixProfile>("ArenaAudioMixProfile")&&Mathf.Abs(music.Profile.BaseVolume-.34f)<.001f,"A saved Inspector mix profile supplies the 0.34 baseline");
            var hashes=new HashSet<int>();for(int i=0;i<6;i++)
            {
                var state=(EArenaMusicState)i;var clip=music.FallbackClip(state);Check(clip&&clip.samples>10000&&clip.channels==1,"State "+state+" has a pre-baked looping cartoon score");var samples=new float[8192];clip.GetData(samples,0);int hash=17;float peak=0;for(int j=0;j<samples.Length;j++){hash=unchecked(hash*31+Mathf.RoundToInt(samples[j]*100000));peak=Mathf.Max(peak,Mathf.Abs(samples[j]));}
                Check(peak>.03f&&peak<.86f&&hashes.Add(hash),"State "+state+" has distinct audible sample content without clipping");music.PreviewState(state);yield return new WaitForSecondsRealtime(.35f);Check(music.CurrentState==state&&music.CrossfadeProgress>.98f,"The two sources finish a smooth crossfade into "+state);
                WriteWav(Path.Combine(_output,"music_"+ArenaDynamicMusicDirector.Folders[i]+".wav"),clip);
            }
            music.ReturnToAutomatic(false);yield return new WaitForSecondsRealtime(.12f);Check(music.CurrentState==EArenaMusicState.Normal,"Returning from the mixer restores the live normal battle mood");
            var chair=FindFirstObjectByType<RestChairInteractable>();Stand(player,chair.transform.position);chair.OnInteract(player);yield return new WaitForSecondsRealtime(.3f);Check(music.CurrentState==EArenaMusicState.ChillSlack&&GetComponent<ChillWarmOverlayView>().WarmAlpha>.03f,"A real rest-chair interaction automatically adds elevator music and faint warm HUD edges");Check(Mathf.Abs(music.CombatGain(player.transform.position+Vector3.right*10)-.55f)<.001f,"Chill softly attenuates distant combat by forty-five percent");yield return Capture("C-chair-warm-music.png");
            int scratches=music.ScratchCount;var damage=new DamageContext();damage.Reset(world.Animals[1],player,0,3,EDamageTag.Physical,Vector3.right,7,true);damage.CanBeBlocked=false;DamagePipeline.Resolve(damage);yield return new WaitForSecondsRealtime(.12f);Check(!player.RestChair&&music.ScratchCount>scratches&&music.CurrentState==EArenaMusicState.Intense,"A real hit interrupts the chair, scratches the record and immediately restores intense combat");Check(music.CombatGain(player.transform.position+Vector3.right*10)==1,"Interrupted rest restores distant combat effects to full volume");
            player.SetStatus(EAnimalStatus.Normal,0);player.SetStatus(EAnimalStatus.Sleep,3);music.ReturnToAutomatic(false);yield return new WaitForSecondsRealtime(.2f);Check(music.CurrentState==EArenaMusicState.ChillSlack,"A real sleeping panda also chooses the gentle music state");player.ClearStatus(EAnimalStatus.Sleep);music.PreviewState(EArenaMusicState.Normal);
            AchievementWallView.Instance.Toggle();yield return new WaitForSecondsRealtime(.35f);Check(music.LowPassFrequency<1800,"The achievement wall muffles both music tracks toward 1200 Hz");AchievementWallView.Instance.Close();yield return new WaitForSecondsRealtime(.35f);Check(music.LowPassFrequency>20000,"Closing the wall restores the bright full-band music filter");
            music.NotifyAccent(.22f);yield return new WaitForSecondsRealtime(.09f);Check(music.DuckFactor<.72f,"A heavy accent ducks the music within the 0.06-second attack window");yield return new WaitForSecondsRealtime(.8f);Check(music.DuckFactor>.94f,"Music recovers smoothly after the accent or voice ends");
            AnimalVoiceSystem.Instance.StopVoiceEvent(player.EntityId,EVoiceEvent.Hurt);AnimalVoiceSystem.Instance.StopVoiceEvent(player.EntityId,EVoiceEvent.Sleep);bool spoke=AnimalVoiceSystem.Instance.TryPlayVoice(player,EVoiceEvent.Hurt);yield return new WaitForSecondsRealtime(.09f);Check(spoke&&AnimalVoiceSystem.Instance.IsAnyVoicePlaying&&music.DuckFactor<.72f,"A real pooled animal voice also automatically ducks the score");AnimalVoiceSystem.Instance.StopVoiceEvent(player.EntityId,EVoiceEvent.Hurt);yield return new WaitForSecondsRealtime(.55f);Check(music.DuckFactor>.94f,"Stopping the real voice releases the duck envelope back to baseline");
            float volume=music.Profile.BaseVolume;music.Profile.BaseVolume=.21f;music.TickMusic(.02f);Check(Mathf.Abs(music.CurrentGain-.21f*music.DuckFactor)<.001f,"Live profile volume changes immediately drive the playing sources");music.Profile.BaseVolume=volume;
            EventBus.Instance.Publish(new HudSnapshot{Phase=(int)EMatchPhase.Combat,Round=1,Total=5,Alive=5,Remaining=100,LocalLifted=true});music.ReturnToAutomatic(false);music.TickMusic(.02f);Check(music.CurrentState==EArenaMusicState.BossThreat,"A replicated lifted-player HUD state selects boss pressure music");
            EventBus.Instance.Publish(new HudSnapshot{Phase=(int)EMatchPhase.Combat,Round=1,Total=5,Alive=5,Remaining=100,BuffRemaining=5});music.TickMusic(.02f);Check(music.CurrentState==EArenaMusicState.Carnival,"A replicated temporary gold-ball buff selects carnival music");
            EventBus.Instance.Publish(new HudSnapshot{Phase=(int)EMatchPhase.Combat,Round=1,Total=5,Alive=2,Remaining=100});music.TickMusic(.02f);Check(music.CurrentState==EArenaMusicState.Intense,"A two-survivor final selects the faster chase score");
#if ENABLE_MIRROR
            using(var writer=Mirror.NetworkWriterPool.Get()){writer.Write(new HostWorldSnapshotMsg{Entities=new[]{new EntitySnapshot{EntityId=1,IsCarried=true,PddLockRemaining=2.5f,CarnivalBuffRemaining=5}}});using(var reader=Mirror.NetworkReaderPool.Get(writer.ToArraySegment())){var state=reader.Read<HostWorldSnapshotMsg>().Entities[0];Check(state.IsCarried&&state.PddLockRemaining==2.5f&&state.CarnivalBuffRemaining==5,"Mirror preserves lifted, shield and carnival music conditions for pure clients");}}
#endif
            music.PreviewState(EArenaMusicState.Normal);string root=Path.Combine(_output,"external_music");Directory.CreateDirectory(Path.Combine(root,"normal"));WriteTestTone(Path.Combine(root,"normal","smoke.wav"));music.ReloadMusic(root);float until=Time.unscaledTime+10;while(music.IsReloading&&Time.unscaledTime<until)yield return null;Check(!music.IsReloading&&music.LoadedExternalClipCount==1&&music.HasExternalTrack(EArenaMusicState.Normal),"The real WAV loader hot-loads a state directory and replaces its fallback");music.ReloadMusic();until=Time.unscaledTime+10;while(music.IsReloading&&Time.unscaledTime<until)yield return null;Check(!music.IsReloading&&music.LoadedExternalClipCount==0,"Reloading the empty shipped music pack returns safely to all procedural scores");
            yield return new WaitForSecondsRealtime(.4f);for(int i=0;i<30;i++){music.TickMusic(.01f);GetComponent<ChillWarmOverlayView>().TickOverlay(.01f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++){music.TickMusic(.01f);GetComponent<ChillWarmOverlayView>().TickOverlay(.01f);}bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed music, dual-source fading, ducking, low-pass and warm edges allocate zero managed bytes across 250 calls");
            Check(Time.timeScale==clock&&Time.fixedDeltaTime==fixedStep,"Dynamic music and its visual atmosphere never change global simulation clocks");music.ReturnToAutomatic(false);Check(P1MultiplayerAndEmoteSmokeCheck.RunSelfCheck(),"The existing P1 emote art, wheel and cooldown self-check remains green");voices.EnableIdleChatter=idleBefore;
        }
        private static void WriteWav(string path,AudioClip clip)
        {var data=new float[clip.samples*clip.channels];clip.GetData(data,0);using var writer=new BinaryWriter(File.Create(path));WriteWavHeader(writer,data.Length,clip.frequency,clip.channels);for(int i=0;i<data.Length;i++)writer.Write((short)(Mathf.Clamp(data[i],-1,1)*32760));}
        private static void WriteTestTone(string path)
        {const int rate=22050,count=5512;using var writer=new BinaryWriter(File.Create(path));WriteWavHeader(writer,count,rate,1);for(int i=0;i<count;i++)writer.Write((short)(Mathf.Sin(i*2*Mathf.PI*440/rate)*Mathf.Sin(i/(float)count*Mathf.PI)*6000));}
        private static void WriteWavHeader(BinaryWriter writer,int samples,int rate,int channels)
        {writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+samples*2);writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);writer.Write((short)channels);writer.Write(rate);writer.Write(rate*channels*2);writer.Write((short)(channels*2));writer.Write((short)16);writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));writer.Write(samples*2);}
        private IEnumerator Capture(string file)
        {
            yield return null;var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);var canvases=FindObjectsByType<Canvas>(FindObjectsSortMode.None);foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;}Canvas.ForceUpdateCanvases();camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,file),picture.EncodeToPNG());Destroy(picture);foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"overnight-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,milestone=_milestone,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
