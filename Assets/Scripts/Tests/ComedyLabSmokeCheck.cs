using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class ComedyLabSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private AnimalAbilityCue _cue;
        private void Check(bool ok,string text){if(!ok)throw new Exception(text);_checks.Add(text);Debug.Log("[COMEDY LAB PASS] "+text);}
        private void OnLog(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private void OnCue(AnimalAbilityCue e)=>_cue=e;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaComedyLabTest");if(index<0)yield break;
            _output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
            yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static PaperBillboardVisual Paper(AnimalEntity a)=>a.GetComponentInChildren<PaperBillboardVisual>();
        private static bool HasCrushedVoicePitch(int id,float expected)
        {
            var channels=(Array)typeof(AnimalVoiceSystem).GetField("_channels",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(AnimalVoiceSystem.Instance);
            foreach(var channel in channels){if(channel==null)continue;var type=channel.GetType();if((int)type.GetField("EntityId").GetValue(channel)!=id)continue;var source=(AudioSource)type.GetField("Source").GetValue(channel);float basis=(float)type.GetField("BasePitch").GetValue(channel);if(Mathf.Abs(source.pitch/basis-expected)<.01f)return true;}return false;
        }
        private static void Hp(AnimalEntity a,float hp){a.ApplyHpDelta(10000);a.ApplyHpDelta(hp-a.CurrentHp);}
        private static void Position(AnimalEntity a,Vector3 p){p.y=a.StandingHeight;a.Body.position=p;a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Body.linearVelocity=Vector3.zero;a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);Physics.SyncTransforms();}
        private static DamageContext Hit(AnimalEntity from,AnimalEntity target,int item,float damage,float force=0,EHitFeedbackKind kind=EHitFeedbackKind.Item)
        {var c=new DamageContext();c.Reset(from,target,item,damage,EDamageTag.Physical|(item==2102?EDamageTag.Smelly:EDamageTag.None),Vector3.right,force);c.CanBeBlocked=false;c.FeedbackKind=kind;DamagePipeline.Resolve(c);return c;}
        private IEnumerator Run()
        {
            var catalog=ComedyVfxCatalog.Current;Check(catalog&&catalog.Slots.Count==ComedyVfxCatalog.SlotCount,"All comedy VFX slots, including cat litter burial, load from a persistent Resources catalog");
            bool defaults=true;foreach(var e in catalog.Slots)defaults&=e.Candidates.Count>=3&&e.ActiveIndex==0;
            Check(defaults&&Array.TrueForAll(catalog.FallbackTextures,t=>t),"Every slot has A/B/C candidates and an imported bold paper fallback icon");
            Check(Resources.Load<AnimalSkinProfile>("Skins/Default_1003"),"Default skin profiles are generated for future appearance swaps");
            var lab=ComedyLabController.Instance;var world=ArenaWorld.Instance;var feedback=ArenaCombatFeedbackTuning.Current;var vfx=ComedyStatusVfxController.Instance;
            Check(feedback.HideStatusTextCues,"HideStatusTextCues is enabled in the saved feedback asset");
            Check(lab.EnterLab()&&ComedyLabController.IsActive&&world.InCombat,"One click enters an authoritative solo laboratory combat fixture");
            GetComponent<ArenaPlayerInput>().enabled=false;world.ClearInputs();float timer=GameEntry.Instance.Match.PhaseTimer;
            yield return new WaitForSeconds(.25f);Check(GameEntry.Instance.Match.PhaseTimer==timer,"The round countdown stays frozen while lab animation and physics continue");
            bool aiOff=true;foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAIController>();aiOff&=!ai||!ai.enabled;}
            Check(aiOff&&world.Items.Count==0,"Lab freezes every AI and clears pickups without periodic spawner refill");
            var texts=FindFirstObjectByType<WorldCombatTextView>();var actor=lab.Subject;int emitted=texts.EmittedCount,plays=vfx.PlayCount;
            AnimalEffects.Cue(actor,3,"呕！熏晕了!",.8f);
            Check(texts.EmittedCount==emitted&&vfx.PlayCount==plays+1,"Hiding Chinese status subtitles leaves the corresponding VFX event alive");
            feedback.HideStatusTextCues=false;AnimalEffects.Cue(actor,1,"臭味相投!",.8f);Check(texts.EmittedCount==emitted+1&&texts.LastText=="臭味相投!","The live comparison switch restores status subtitles immediately");feedback.HideStatusTextCues=true;
            emitted=texts.EmittedCount;EventBus.Instance.Publish(new CardTriggeredEvent{EntityId=actor.EntityId,CardId=0,TextOnly=true,ShortText="F9 语音包重载完成"});Check(texts.EmittedCount==emitted+1,"Critical system messages such as F9 voice reload survive text filtering");
            emitted=texts.EmittedCount;EventBus.Instance.Publish(new HitFeedbackEvent{TargetId=actor.EntityId,Kind=EHitFeedbackKind.None,TargetHealing=12,Position=actor.transform.position});Check(texts.EmittedCount==emitted+1&&texts.LastText=="+12","Numeric healing remains readable in text-free mode");
            lab.SetSpecies(1003);actor=lab.Subject;var paper=Paper(actor);float mass=actor.Mass;var capsule=actor.GetComponent<CapsuleCollider>();var capsuleSize=new Vector2(capsule.radius,capsule.height);
            var baseBody=paper.BodyTex;float baseBounce=paper.BounceHeight;var skin=ScriptableObject.CreateInstance<AnimalSkinProfile>();skin.AnimalConfigId=1003;skin.OverrideBodyTex=catalog.FallbackTextures[3];skin.WalkBounceScale=1.4f;skin.SquashScale=1.1f;
            paper.ApplySkinProfile(skin);yield return null;Check(paper.CurrentBodyTexture==skin.OverrideBodyTex&&Mathf.Abs(paper.BounceHeight-baseBounce*1.4f)<.0001f,"Runtime skin swap replaces body art and motion multipliers");
            Check(actor.transform.localScale==Vector3.one&&actor.Mass==mass&&new Vector2(capsule.radius,capsule.height)==capsuleSize,"Skin changes never resize the physical root or main collider");
            var faces=ScriptableObject.CreateInstance<FaceExpressionSet>();faces.Normal=catalog.FallbackTextures[0];skin.OverrideFaces=faces;paper.ApplySkinProfile(skin);Check(paper.FaceExpressions==faces,"Skin profiles can replace the independent face expression set");
            var model=GameObject.CreatePrimitive(PrimitiveType.Cube);model.name="LabSkinModelSource";model.SetActive(false);model.AddComponent<Rigidbody>();skin.Override3DModelPrefab=model;paper.ApplySkinProfile(skin);yield return null;
            var modelClone=paper.transform.Find("Skin3DModel_VisualOnly");Check(modelClone&&modelClone.gameObject.activeSelf&&!modelClone.GetComponent<Collider>().enabled&&modelClone.GetComponent<Rigidbody>().isKinematic&&actor.Mass==mass,"Optional 3D skin models are fitted as visual children with internal physics disabled");
            paper.ApplySkinProfile(null);Check(paper.BodyTex==baseBody&&paper.BounceHeight==baseBounce&&paper.FacingRoot.gameObject.activeSelf,"Clearing a skin restores the original appearance and motion values");Destroy(model);Destroy(faces);Destroy(skin);
            var custom=new GameObject("LabParticlePrefab");custom.SetActive(false);custom.AddComponent<ParticleSystem>();var selected=catalog.Resolve(EComedyVfxSlot.WallBounceSpark,0);selected.CustomPrefab=custom;vfx.Play(actor,EComedyVfxSlot.WallBounceSpark);Check(vfx.ActiveCount>0,"An optional particle prefab is warmed and played from the reusable candidate pool");vfx.TickEffects(5);Check(vfx.ActiveCount==0,"Expired custom effects return to their pool instead of being destroyed");selected.CustomPrefab=null;Destroy(custom);
            foreach(var slot in (EComedyVfxSlot[])Enum.GetValues(typeof(EComedyVfxSlot))){vfx.Play(actor,slot);Check(vfx.LastSlot==slot,"Built-in pool can play "+slot+" without a custom prefab");}
            vfx.Clear();vfx.Play(actor,EComedyVfxSlot.SleepBubble);vfx.Clear();vfx.Play(actor,EComedyVfxSlot.CatHissSpike);
            bool pooledInk=true;int symbols=0;foreach(var symbol in vfx.GetComponentsInChildren<PaperStandeeRenderer>()){symbols++;pooledInk&=symbol.CurrentTexture==catalog.FallbackTextures[(int)EComedyVfxSlot.CatHissSpike*3]&&symbol.Renderer.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off;}
            Check(symbols==4&&pooledInk,"A pooled nose bubble can become four inked hiss spikes without white quads or unwanted shadows");
            vfx.Play(actor,EComedyVfxSlot.SmellGoodHeal);EventBus.Instance.Publish(new HitFeedbackEvent{TargetId=actor.EntityId,Kind=EHitFeedbackKind.LightMelee,Damage=1,PhysicalContact=true,Direction=Vector3.right,Position=actor.transform.position});yield return null;
            Check(paper.FaceLayer.CurrentExpression==EFaceExpression.StunOrHurt,"A real hit-face clock takes priority over a lingering happy food effect");
            vfx.Clear();vfx.Play(actor,EComedyVfxSlot.StinkStun);yield return new WaitForSeconds(.1f);Check(paper.Standee.CurrentTexture&&vfx.ActiveCount>0,"Green stink paper performance keeps the modular body/face renderers active");
            var tick=(Action)Delegate.CreateDelegate(typeof(Action),paper,typeof(PaperBillboardVisual).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance));
            for(int i=0;i<25;i++){vfx.TickEffects(.001f);tick();}long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++){vfx.TickEffects(.001f);tick();}long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Check(allocated==0,"Warmed paper pose + comedy VFX loops allocate zero managed bytes over 250 iterations");
            lab.Compare(EComedyVfxSlot.StinkStun);Check(world.Animals[0].AnimalConfigId==1003&&world.Animals[1].AnimalConfigId==1003&&world.Animals[2].AnimalConfigId==1003&&vfx.ActiveCount==3,"A/B/C comparison places three identical characters with simultaneous distinct candidates");
            yield return new WaitForSeconds(.1f);yield return Capture("01-abc-stink.png");
            lab.SetSpecies(1003);actor=lab.Subject;paper=Paper(actor);lab.Demo("chair");var enemy=world.Animals[1];var chair=(FoldingChairWeapon)enemy.HeldItem;
            Check(chair&&chair.GetComponent<PaperWeaponOrbit>().IsVerticalChairSwing&&!actor.HasStatus(EAnimalStatus.Crushed),"Chair rises overhead before its delayed downward impact");
            yield return new WaitForSeconds(.165f);Check(actor.HasStatus(EAnimalStatus.Crushed)&&actor.CanAct&&actor.CanBeLifted,"Chair presentation preserves the 2.6-second mobile, grabbable Crushed combat state");
            Check(HasCrushedVoicePitch(actor.EntityId,feedback.CrushedVoicePitch),"A crushed animal's actual voice channel uses the 1.42 helium pitch multiplier");
            actor.Movement.ResetControl();actor.Movement.SetInput(Vector2.right,Vector3.forward);actor.Movement.PhysicsTick(.1f);Check(actor.Body.linearVelocity.x>0,"A crushed animal still accepts WASD horizontal movement");
            yield return null;Check(paper.IsChairLaydown&&paper.PoseRoot.localScale.y>.9f&&Mathf.Abs(Vector3.Dot(paper.LayeredRig.Belly.forward,Vector3.up))>.9f&&paper.LayeredRig.PopEyeballs.IsActive,"Chair-only presentation lies full size on the floor with popping eyes while its physical capsule stays upright");
            actor.SetStatus(EAnimalStatus.Crushed,2.6f);yield return new WaitForSeconds(.1f);
            Check(!paper.IsChairLaydown&&paper.PoseRoot.localScale.y>.35f&&paper.PoseRoot.localScale.y<.43f,"A later non-chair/book crush remains a readable 0.39Y biscuit while its physical capsule stays upright");
            enemy.SetStatus(EAnimalStatus.Stun,2);Check(!actor.Carry.TryLift(enemy),"A mobile pancake cannot lift an opponent");enemy.SetStatus(EAnimalStatus.Normal,0);
            actor.EquipItem(ArenaFactory.CreateItem(2001,actor.transform.position));var swapFood=(FoodItemBase)ArenaFactory.CreateItem(2203,actor.transform.position+Vector3.right*.4f);actor.Carry.Process(new PlayerInputCommand{EntityId=actor.EntityId,InteractPressed=true,AimDirection=Vector3.forward},.02f);Check(ReferenceEquals(actor.HeldItem,swapFood),"Crushed heavy-weapon restrictions still allow E to swap that weapon for a nearby food");
            var c=Hit(enemy,actor,0,1,10,EHitFeedbackKind.HeavyMelee);Check(Mathf.Abs(c.KnockbackForce-15.5f)<.001f&&paper.IsFrisbeeVisual,"A second hit amplifies launch by 1.55 and starts a horizontal frisbee pose");
            yield return new WaitForSeconds(.1f);yield return Capture("02-flat-frisbee.png");
            c.Reset(enemy,actor,0,1,EDamageTag.BodySlam,Vector3.right,0);c.HasVelocityOverride=true;c.VelocityOverride=new Vector3(8,1,0);c.CanBeBlocked=false;DamagePipeline.Resolve(c);
            Check(Mathf.Abs(c.VelocityOverride.x-12.4f)<.001f,"A body-slam collision also amplifies a pre-flattened pancake launch");
            c.Reset(enemy,actor,0,1,EDamageTag.WallSlam,Vector3.left,0);c.HasVelocityOverride=true;c.VelocityOverride=new Vector3(-8,1,0);c.CanBeBlocked=false;DamagePipeline.Resolve(c);
            Check(c.VelocityOverride==new Vector3(-8,1,0),"Existing wall-rebound velocity is excluded from the new flatten multiplier");
            lab.SetSpecies(1003);actor=lab.Subject;paper=Paper(actor);enemy=world.Animals[1];Position(enemy,new Vector3(1.7f,0,0));lab.Demo("digest");float hp=actor.CurrentHp;int burps=GetComponent<ArenaCombatAudio>().BurpCount;
            Check(actor.GetComponent<AnimalDigestionComp>().IsDigesting&&actor.FoodMorphItemId==2203&&actor.HeldItem==null,"Eating cheese immediately consumes it and enters a movable food-morph digestion");
            yield return new WaitForSeconds(.45f);Check(actor.CurrentHp==hp&&actor.CanAct,"At 0.45 seconds digestion has not prematurely granted HP or stopped movement");yield return Capture("03-cheese-digest.png");
            float wait=0;while(GetComponent<ArenaCombatAudio>().BurpCount==burps&&wait<2){wait+=Time.deltaTime;yield return null;}
            Check(Mathf.Abs(actor.CurrentHp-hp-22)<.02f&&actor.FoodMorphItemId==0&&!actor.GetComponent<AnimalDigestionComp>().IsDigesting,"After one second the cheese morph pops back and grants exactly twenty-two HP");
            Check(GetComponent<ArenaCombatAudio>().BurpCount==burps+1,"Digestion completion emits exactly one synthesized burp cue");yield return new WaitForFixedUpdate();
            Check(enemy.Body.linearVelocity.sqrMagnitude>.1f,"The next physics step applies the nearby non-damaging burp impulse");
            Hp(actor,25);var food=(FoodItemBase)ArenaFactory.CreateItem(2203,actor.transform.position);actor.EquipItem(food);Check(food.TryEat(actor),"A new meal can start after the previous digestion finishes");yield return new WaitForSeconds(.2f);
            actor.SetStatus(EAnimalStatus.Stun,.3f);yield return new WaitForSeconds(1.05f);Check(actor.CurrentHp==25&&!actor.GetComponent<AnimalDigestionComp>().IsDigesting&&actor.FoodMorphItemId==0,"A stun interrupts digestion and never awards a delayed phantom heal");
            lab.SetSpecies(1004);actor=lab.Subject;enemy=world.Animals[1];Hit(enemy,actor,2102,5);Check(_cue.Kind==16&&actor.Cat.IsBurying&&string.IsNullOrEmpty(_cue.Text),"Cat durian reaction now starts silent-caption litter burial rather than the old stun reaction");
            lab.SetSpecies(1003);actor=lab.Subject;enemy=world.Animals[1];Hp(actor,25);var gasHit=new DamageContext();gasHit.Reset(enemy,actor,2102,0,EDamageTag.Smelly,Vector3.zero,0);gasHit.FeedbackKind=EHitFeedbackKind.None;DamagePipeline.Resolve(gasHit);Check(_cue.Kind==1,"Rat ground-gas affinity uses positive EatGood kind one");
            var impact=GetComponent<ArenaImpactPresentation>();var audio=GetComponent<ArenaCombatAudio>();impact.PresentWallBounce(actor.EntityId,actor.transform.position);float pitch=audio.LastPitch;yield return new WaitForSeconds(.12f);impact.PresentWallBounce(actor.EntityId,actor.transform.position);Check(Mathf.Abs(audio.LastPitch-pitch-.14f)<.001f,"Observed wall ricochets raise pitch by 0.14 without touching physical rebound");
            yield return new WaitForSeconds(.12f);impact.PresentWallBounce(actor.EntityId,actor.transform.position);Check(impact.WallBounceCount(actor.EntityId)==3&&vfx.LastSlot==EComedyVfxSlot.WallBounceSpark,"Three short-window contacts produce a rising three-hit spark sequence");
            lab.Demo("sleep");AnimalEffects.Cue(actor,1,"· zZ ·",.5f);yield return new WaitForSeconds(.55f);Check(actor.HasStatus(EAnimalStatus.Sleep)&&vfx.ActiveCount>0&&Paper(actor).FaceLayer.CurrentExpression==EFaceExpression.Sleep,"Sleep healing keeps its nose bubble and sleepy face instead of replacing it with a food grin");yield return Capture("04-sleep-nose-bubble.png");actor.SetStatus(EAnimalStatus.Normal,0);
            var remote=new ArenaAnimals.Network.EntitySnapshot{EntityId=actor.EntityId,AnimalConfigId=1003,Hp=actor.MaxHp,MaxHp=actor.MaxHp,Status=EAnimalStatus.Crushed};actor.SyncFromRemoteSnapshot(remote);
            remote.Status=EAnimalStatus.Stun;actor.SyncFromRemoteSnapshot(remote);Check(actor.HasStatus(EAnimalStatus.Stun)&&actor.HasStatus(EAnimalStatus.Crushed),"Remote wall stun can coexist with the recently replicated flattened visual state");
            remote.Status=EAnimalStatus.Normal;remote.IsRestingChair=true;actor.SyncFromRemoteSnapshot(remote);Check(!actor.HasStatus(EAnimalStatus.Crushed)&&actor.IsRestingAtChair,"Remote snapshots clear a finished pancake and preserve seated-rest presentation");remote.IsRestingChair=false;actor.SyncFromRemoteSnapshot(remote);
            lab.SetPreviewSpeed(.25f);timer=GameEntry.Instance.Match.PhaseTimer;yield return new WaitForSecondsRealtime(.25f);Check(Time.timeScale==.25f&&GameEntry.Instance.Match.PhaseTimer==timer,"Quarter-speed preview is restricted to active lab mode with the round clock frozen");
            lab.ExitLab();Check(!ComedyLabController.IsActive&&Time.timeScale==1&&GameEntry.Instance.Match.CurrentPhase==EMatchPhase.CardDraft,"Exit restores timeScale one and a clean normal card-draft match");
            Check(FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None).Length>=4,"Normal AI slots return after preview actors are discarded");
            var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();Check(camera.Mode==EArenaCameraMode.FreeOrbitThirdPerson&&camera.FadeArenaWallInsteadOfZoom&&Mathf.Abs(camera.FreeOrbitThirdPerson.Distance-9.5f)<.001f,"Exit preserves the default free camera, full follow distance and wall-fade mode");
            Check(!ArenaWorld.Instance.LocalPlayer.GetComponentInChildren<PaperBillboardVisual>().CurrentSkin,"Preview skin state does not leak into the restarted normal match");
            Check(_warnings.Count==0,"Comedy lab and combat presentation complete with no runtime warnings or errors");
        }
        private IEnumerator Capture(string file)
        {
            var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,file),image.EncodeToPNG());Destroy(image);
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);File.WriteAllText(Path.Combine(_output,"comedy-lab-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
