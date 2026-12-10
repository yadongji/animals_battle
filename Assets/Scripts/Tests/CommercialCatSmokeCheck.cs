using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Tests
{
    public sealed class CommercialCatSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[COMMERCIAL CAT PASS] "+message);}
        private void OnLog(string message,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(message);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-arenaCommercialCatTest");if(i<0)yield break;_output=args[i+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;yield return new WaitForSeconds(.5f);
            var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static void Stand(AnimalEntity a,Vector3 point)
        {a.GetComponentInChildren<PaperBillboardVisual>()?.ResetComedyPresentation();a.Cat?.CancelBury();a.Cat?.ResetCombatState();a.RestChair?.Leave();a.Carry.DropAll();a.Flight.CancelFlight();a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.Attack.Tick(10);a.SpecialGauge=0;point.y=a.StandingHeight;a.transform.SetPositionAndRotation(point,Quaternion.identity);a.Body.position=point;a.Body.rotation=Quaternion.identity;if(!a.Body.isKinematic)a.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();Camera.main?.GetComponent<ArenaThirdPersonCamera>()?.SnapToTarget();}
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"Solo laboratory remains available");lab.SetSpecies(1004);yield return new WaitForSeconds(.15f);
            var world=ArenaWorld.Instance;GetComponent<ArenaPlayerInput>().enabled=false;foreach(var ai in FindObjectsByType<ArenaAnimals.AI.ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;
            var cameraController=Camera.main.GetComponent<ArenaThirdPersonCamera>();cameraController.FreeOrbitThirdPerson.Distance=3.4f;cameraController.FreeOrbitThirdPerson.LookAtHeight=.8f;cameraController.FreeOrbitThirdPerson.Pitch=25;
            foreach(var actor in world.Animals){ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);Stand(actor,new Vector3(actor.EntityId*2-8,0,8));}
            var cat=world.LocalPlayer;var target=world.Animals[1];Stand(cat,Vector3.zero);Stand(target,new Vector3(0,0,6));
            var paper=cat.GetComponentInChildren<PaperBillboardVisual>();var rig=paper.LayeredRig;var set=rig.Parts;
            Check(rig.IsActive&&!set.Quadruped&&!set.UseArticulatedCat&&set.ArtId=="commercial_cat_1004_cel_v1"&&rig.FullHeadActive,"The default 1004 uses the same single-piece standing LayeredPaperRig pipeline as the panda");
            var heads=new HashSet<Texture2D>{set.FullHeads.Normal,set.FullHeads.AttackOrSmug,set.FullHeads.LaserHypnosis,set.FullHeads.Exhausted,set.FullHeads.Hiss,set.FullHeads.DizzyHollow,set.FullHeads.HeadacheSquint,set.FullHeads.CrushedPeek};
            Check(heads.Count==8&&!heads.Contains(null),"All eight dedicated head expressions are distinct and present");foreach(var head in heads)Check(head.width==1024&&head.height==1024,"Registered 1024 head canvas: "+head.name);
            Check(rig.Head&&rig.Belly&&rig.ArmL&&rig.ArmR&&rig.Tail&&rig.HairTuft&&rig.Root.Find("LegL")&&rig.Root.Find("LegR"),"The head, torso, four articulated legs and tail are independently assembled; legacy tuft node remains compatible");
            Check(rig.QuadrupedUprightBlend==1&&!rig.Articulated,"The default is already standing, with no active elbow/knee rig");Capture("01-low-quadruped.png");
            Check(set.Head.Position.z<set.ArmL.Position.z&&set.Head.Position.z<set.ArmR.Position.z,"The authored head is strictly in front of both forepaws and cannot be covered by a running paw");
            Check(CountRedPixels(set.FullHeads.LaserHypnosis)>4000,"The registered laser head contains unmistakable saturated scarlet target-ring pupils");
            Check(Mathf.Abs(ConfigTables.Tuning.GetMeleeReach(1001)-2.35f)<.001f&&Mathf.Abs(cat.MeleeReach-2.05f)<.001f,"Species melee reach is 2.35m panda > 2.05m cat");
            foreach(int id in new[]{1002,1003,1005})Check(ConfigTables.Tuning.GetMeleeReach(id)>=1.75f&&ConfigTables.Tuning.GetMeleeReach(id)<=1.85f,"Small animal reach remains between 1.75 and 1.85m: "+id);
            yield return new WaitForSeconds(.12f);VerifyArticulated(cat,paper,rig);
            float legacy=ConfigTables.Tuning.MeleeReach;ConfigTables.Tuning.MeleeReach=1;Check(Mathf.Abs(cat.MeleeReach-1.025f)<.001f,"The old global MeleeReach field still scales the new species defaults");ConfigTables.Tuning.MeleeReach=legacy;
            lab.Demo("gait");var gaitStart=rig.LegL.localRotation;float strollSwing=0;for(int sample=0;sample<8;sample++){yield return new WaitForSeconds(.08f);strollSwing=Mathf.Max(strollSwing,Quaternion.Angle(gaitStart,rig.LegL.localRotation));}Check(strollSwing>4&&!rig.Articulated,"The small single-piece legs visibly alternate without extra elbow/knee nodes");Capture("02-four-foot-gait.png");lab.Demo("normal");
            float lowHead=rig.Head.localPosition.y;
            foreach(int itemId in new[]{2001,2102,2204})
            {
                cat.EquipItem(ArenaFactory.CreateItem(itemId,cat.transform.position));yield return new WaitForSeconds(.22f);
                Check(rig.QuadrupedUprightBlend==1&&Mathf.Abs(rig.Head.localPosition.y-lowHead)<.12f,"The standing head remains attached while holding item: "+itemId);
                Check(!rig.Articulated&&Mathf.Abs(Mathf.DeltaAngle(rig.Belly.localEulerAngles.z,0))<.1f,"The single-piece belly never enters the obsolete 68-degree articulated layout: "+itemId);
                Check(Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))<.0005f&&Vector3.Distance(rig.ArmShoulderWorldPosition(true),rig.ArmRestShoulderWorldPosition(true))<.0005f,"Both shoulders remain locked under an overhead hold: "+itemId);
                Check(Mathf.Abs(rig.ArmL.localScale.x-1)<.01f&&rig.ArmL.localScale.y<=1.2801f&&rig.ArmR.localScale.y<=1.2801f,"Arms never inflate and length stretch stays within 1.28: "+itemId);
                VerifyJointAlignment(paper,rig,"upright carrying "+itemId);
                if(itemId==2001)Capture("03-upright-overhead-chair.png");cat.Carry.DropAll();
            }
            yield return new WaitForSeconds(.2f);Check(rig.QuadrupedUprightBlend==1&&!rig.Articulated,"Dropping the item retains the connected standing seven-part character");
            Stand(cat,Vector3.zero);Stand(target,new Vector3(0,0,.9f));target.SetStatus(EAnimalStatus.Stun,2);Check(cat.Carry.TryLift(target),"The cat still uses the existing one-second opponent grab");Check(!cat.Cat.TryAbility()&&cat.CarriedOpponent==target,"Space cannot start a conflicting kick while the cat holds an opponent");yield return new WaitForSeconds(.22f);Check(rig.QuadrupedUprightBlend>.95f&&Mathf.Abs(cat.Carry.HoldDuration-1)<.001f,"Lifting an opponent stands upright without extending the Wesker window");cat.Consume(new PlayerInputCommand{EntityId=cat.EntityId,InteractOrThrowPressed=true,AimDirection=Vector3.forward},.02f);Check(!cat.CarriedOpponent&&!target.IsCarried&&target.HasStatus(EAnimalStatus.Thrown),"The new cat can still immediately throw its opponent with right click inside the one-second window");
            RestChairInteractable rest=null;foreach(var scene in SceneInteractions.Objects)if(scene is RestChairInteractable chair){rest=chair;break;}Check(rest,"The existing rest chair remains present");Stand(cat,rest.transform.position);rest.OnInteract(cat);yield return new WaitForSeconds(.1f);
            Check(cat.IsRestingAtChair&&paper.IsCatRestBallVisible&&paper.CatRestVisual.Standee.CurrentTexture==set.RestBallTexture&&!paper.HasVisibleRestMelon,"Real chair rest displays the complete curled orange cat with no square watermelon");
            for(int part=0;part<rig.RenderPartCount;part++)Check(!rig.PartRenderer(part).Renderer.enabled,"The complete underlying skeletal part is hidden during curled rest: "+part);
            var restingScale=paper.CatRestVisual.Standee.transform.localScale;for(int tick=0;tick<20;tick++)paper.CatRestVisual.TickBreathing(.001f);long restBytes=GC.GetAllocatedBytesForCurrentThread();for(int tick=0;tick<500;tick++)paper.CatRestVisual.TickBreathing(.001f);Check(GC.GetAllocatedBytesForCurrentThread()==restBytes&&Vector3.Distance(restingScale,paper.CatRestVisual.Standee.transform.localScale)>.001f,"The reused curled sprite breathes gently with zero managed allocation across 500 ticks");
            Check(Mathf.Abs(paper.ComedyHeadPosition.y-paper.CatRestVisual.Standee.Renderer.bounds.max.y)<.001f,"The head/name anchor follows the real curled-ball top");Capture("03b-curled-cat-chair-rest.png");
            var chairHit=new DamageContext();chairHit.Reset(target,cat,0,2,EDamageTag.Physical,Vector3.zero,0);chairHit.CanBeBlocked=false;DamagePipeline.Resolve(chairHit);yield return new WaitForSeconds(.1f);Check(!cat.IsRestingAtChair&&!paper.IsCatRestBallVisible&&rig.PartRenderer(0).Renderer.enabled&&rig.PartRenderer(2).Renderer.enabled,"A real hit interrupts the chair and restores the four-footed rig in the next visual update");
            Stand(cat,Vector3.zero);Stand(target,new Vector3(0,0,1.35f));bool instinct=CatCombatTuning.Current.EnableInstinctSlaps;CatCombatTuning.Current.EnableInstinctSlaps=false;float hp=target.CurrentHp;
            for(int hit=0;hit<3;hit++){Check(cat.Attack.TryAttack(),"Rapid empty-paw slap resolves: "+(hit+1));if(hit<2){Check(cat.Attack.RemainingCooldown<=.111f,"Unarmed cat cooldown is the 0.11s input debounce");cat.Attack.Tick(.115f);cat.Cat.TickLab(.115f);}}
            Check(target.CurrentHp<hp&&cat.Cat.IsOverloaded&&cat.HasStatus(EAnimalStatus.Exhausted)&&!cat.CanAct,"The third resolved palm causes 1.8 seconds of immobile exhaustion");Check(cat.Cat.OverloadRemaining>1.79f&&!cat.Attack.TryAttack(),"The overload blocks a fourth slap rather than skipping the third hit");yield return null;
            Check(rig.CurrentHeadExpression==EFaceExpression.Exhausted&&rig.CurrentHeadTexture==set.FullHeads.Exhausted,"Overload switches the entire head to the dedicated white-eyes long-tongue face");Capture("04-three-slaps-exhaustion.png");
            Check(rig.Belly.localScale.y>=.69f&&rig.Belly.localScale.y<=.81f&&rig.Head.localPosition.y<set.Head.Position.y-.08f,"The articulated overload also restores the low sprawled body and drooping head, not only the exhausted face");
            var steamFx=paper.GetComponent<CatCombatPresentation>();for(int tick=0;tick<40;tick++){rig.TickRig(.001f);steamFx.TickPresentation(.001f);}long steamBytes=GC.GetAllocatedBytesForCurrentThread();for(int tick=0;tick<500;tick++){rig.TickRig(.001f);steamFx.TickPresentation(.001f);}Check(steamFx.SteamVisible&&GC.GetAllocatedBytesForCurrentThread()==steamBytes,"Active exhaustion bones and three steam ribbons reuse their pools with zero GC across 500 ticks");
            cat.Tick(1.81f);Check(!cat.Cat.IsOverloaded&&cat.CanAct,"Overload expires and restores normal actions");
            Stand(cat,Vector3.zero);cat.Cat.RecordSlap();cat.Cat.TickLab(1.21f);Check(cat.Cat.SlapsInWindow==0,"A 1.2s pause clears the overload count");
            Stand(target,new Vector3(0,0,1.3f));CatCombatTuning.Current.EnableInstinctSlaps=true;cat.Cat.Tick(.02f);Check(cat.Cat.SlapsInWindow==1,"An enemy within 1.55m provokes the same real instinct slap path");CatCombatTuning.Current.EnableInstinctSlaps=false;
            // Earlier carry/drop and ballistic assertions leave live pickups and gas; isolate the following kick fixture.
            for(int item=world.Items.Count-1;item>=0;item--){var old=world.Items[item];world.UnregisterItem(old);if(old){old.gameObject.SetActive(false);Destroy(old.gameObject);}}foreach(var zone in FindObjectsByType<SmellZone>(FindObjectsSortMode.None))zone.Bury();foreach(var other in world.Animals)if(other!=cat&&other!=target)Stand(other,new Vector3((other.EntityId-3)*3,0,10));target.ApplyHpDelta(1000);
            Stand(cat,Vector3.zero);Stand(target,new Vector3(0,0,4.4f));Check(cat.Cat.TryAbility()&&cat.Cat.KickCooldownRemaining==0&&cat.Body.linearVelocity.y>2,"Outside twice the cat reach, space only startles/hops without spending the long kick cooldown");
            Stand(cat,Vector3.zero);Stand(target,new Vector3(0,0,3.6f));int kicks=cat.Cat.KickHits;hp=target.CurrentHp;Check(cat.Cat.TryAbility()&&cat.Cat.IsKicking&&cat.Cat.KickCooldownRemaining>3.4f,"A target inside 4.1m starts the physical face-kick escape");yield return new WaitForSeconds(.34f);float kickDeadline=Time.time+.7f;while(cat.Cat.KickHits==kicks&&Time.time<kickDeadline)yield return new WaitForFixedUpdate();Debug.Log("[CAT KICK OBSERVATION] hits="+cat.Cat.KickHits+"/"+kicks+" hp="+target.CurrentHp+"/"+hp+" velocity="+target.Body.linearVelocity+" target="+target.CurrentStatus+" cat="+cat.Cat.ActionState+" bury="+cat.Cat.IsBurying+" pos="+cat.transform.position+" targetPos="+target.transform.position);
            Check(cat.Cat.KickHits==kicks+1&&target.CurrentHp<hp&&target.Body.linearVelocity.z>0,"Two hind paws hit through DamagePipeline and knock the victim forward");Check(cat.Body.linearVelocity.z<0,"The cat recoils in the opposite direction through a real backward leap");Check(Quaternion.Angle(paper.PoseRoot.localRotation,Quaternion.identity)>20,"The full paper creature performs the rebound backflip rather than spinning only its torso");Capture("05-face-kick-rebound.png");
            Stand(cat,Vector3.zero);Stand(target,new Vector3(0,0,6));target.ApplyHpDelta(1000);var damage=new DamageContext();damage.Reset(cat,target,2001,20,EDamageTag.Physical,Vector3.zero,0);damage.CanBeBlocked=false;DamagePipeline.Resolve(damage);Check(Mathf.Abs(damage.FinalDamage-15)<.001f,"Lua applies exactly 0.75x damage to the cat's held or thrown item");Check(Mathf.Abs(cat.ItemThrowSpeedMultiplier-.85f)<.001f,"The generated animal table loads the cat throw speed factor 0.85");
            Stand(target,new Vector3(4,0,4));var laser=(LaserPointerItem)ArenaFactory.CreateItem(LaserPointerItem.ConfigId,target.transform.position);target.EquipItem(laser);yield return new WaitForSeconds(.65f);laser.SetAim(true,Vector3.left,new Vector3(2,0,0));
            cat.Cat.TickLab(.01f);Check(cat.Cat.ActionState==1,"A live laser point starts the 0.15s butt-wiggle windup");cat.Cat.TickLab(.16f);cat.Cat.PhysicsAbility(.02f);Check(cat.Cat.ActionState==2&&cat.Body.linearVelocity.x>cat.MoveSpeed*1.3f,"Laser pursuit overrides voluntary movement at 1.35x speed");
            laser.SetAim(true,Vector3.left,new Vector3(-2,0,0));cat.Cat.TickLab(.01f);Check(cat.Cat.IsLaserSkidding&&cat.Cat.LaserSkids>0,"A >75-degree red-dot turn produces a real 0.25s skid");rig.TickRig(.001f);Check(rig.CurrentHeadTexture==set.FullHeads.LaserHypnosis,"The laser chase renders the new scarlet hypnotic-eye head");Capture("06-laser-turn-skid.png");cat.Cat.TickLab(.26f);Check(cat.Cat.ActionState==2,"After the skid the cat accelerates toward the new red point");
            var fx=paper.GetComponent<CatCombatPresentation>();for(int i=0;i<40;i++){rig.TickRig(.001f);cat.Cat.TickLab(0);laser.TickLaser(0);fx.TickPresentation(.001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){rig.TickRig(.001f);cat.Cat.TickLab(0);laser.TickLaser(0);fx.TickPresentation(.001f);}bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed quadruped bones, laser point, pursuit and pooled comic VFX allocate zero managed bytes across 500 ticks");
            cat.SetStatus(EAnimalStatus.Stun,.5f);cat.Cat.TickLab(0);Check(!cat.Cat.IsLaserChasing,"A real stun cancels laser hypnosis");cat.ClearStatus(EAnimalStatus.Stun);cat.SetStatus(EAnimalStatus.Crushed,.5f);cat.Cat.TickLab(0);Check(!cat.Cat.IsLaserChasing,"A flattened cat ignores the laser point");cat.SetStatus(EAnimalStatus.Normal,0);cat.SetStatus(EAnimalStatus.Exhausted,.5f);cat.Cat.TickLab(0);Check(!cat.Cat.IsLaserChasing,"An exhausted cat cannot start hypnosis");cat.SetStatus(EAnimalStatus.Normal,0);
            GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand{EntityId=target.EntityId,AttackHeld=true,HasAimPoint=true,AimWorldPoint=new Vector3(0,0,3),AimDirection=Vector3.back});yield return new WaitForFixedUpdate();yield return null;Check(laser.IsLaserActive&&Vector3.Distance(laser.LaserPoint,new Vector3(0,.045f,3))<.1f,"The new held-left-button command drives a clamped ground point through the real host input path");GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand{EntityId=target.EntityId});yield return new WaitForFixedUpdate();Check(!laser.IsLaserActive,"Releasing left click cleanly turns the pointer off");
            cat.Cat.ResetCombatState();paper.ResetComedyPresentation();cat.StudyStatus.ApplyWeakness(.6f,2.2f);rig.TickRig(.01f);Check(Mathf.Abs(cat.EffectiveSpeed-cat.MoveSpeed*.6f)<.001f&&rig.Head.localPosition.y<set.Head.Position.y-.05f,"The commercial quadruped preserves the existing 60-percent-speed weak head-down drag-leg state");Check(rig.CurrentHeadTexture==set.FullHeads.DizzyHollow,"Weakness swaps the complete green hollow-cheek head rather than overlaying misplaced facial features");Capture("07-hollow-cheek-weak-cat.png");
            var frozen=new GameObject("CatFrozenPodiumFixture");rig.CreateFrozenCopy(frozen.transform,Color.white);Check(frozen.transform.Find("Head")&&frozen.transform.Find("ArmL")&&frozen.transform.Find("LegR")&&frozen.transform.Find("Tail"),"Frozen podium copies preserve the commercial quadruped assembly");Check(frozen.transform.Find("Head").GetComponentInChildren<PaperStandeeRenderer>().CurrentTexture==set.FullHeads.DizzyHollow,"The frozen podium also preserves the chosen commercial weak head");Destroy(frozen);cat.StudyStatus.ApplyWeakness(1,0);
            laser.SetAim(false,Vector3.forward,Vector3.zero);Stand(cat,Vector3.zero);cat.Cat.ApplyRemoteLocomotion(1,0,0,Vector3.right);rig.TickRig(.02f);fx.TickPresentation(.02f);
            Check(fx.ActiveAfterimageLayers==3&&fx.SpeedLinesVisible&&!fx.WheelsVisible&&!rig.WheelLegsVisible,"High gear uses three reused pose afterimages and two straight speed lines, never car-wheel sprites");
            Check(fx.AfterimageTrail.SharedMaterial&&fx.AfterimageTrail.SharedMaterial.shader.name=="ArenaAnimals/PaperAfterimage"&&fx.AfterimageTrail.SharedMaterial.renderQueue==3000,"Afterimages share one alpha-blended material without writing the animal stencil");
            foreach(var line in fx.GetComponentsInChildren<LineRenderer>(true))Check(!line.name.StartsWith("CatWhiteWheel")&&!line.name.StartsWith("CatWheelInk")&&!line.name.StartsWith("CatWheelStreaks"),"No obsolete round wheel geometry is created: "+line.name);
            Check(CatCombatTuning.Current.SprintLegFrequency>=2.6f&&CatCombatTuning.Current.SprintLegFrequency<=3,"Real sprint legs use the requested 2.6 to 3.0 frequency multiplier");
            var pawAngle=rig.ArmL.localRotation;float maxSwing=0;for(int tick=0;tick<6;tick++){rig.TickRig(.02f);maxSwing=Mathf.Max(maxSwing,Quaternion.Angle(pawAngle,rig.ArmL.localRotation));}Check(maxSwing>4,"The actual orange forepaw swings rapidly rather than disappearing behind a wheel");
            for(int tick=0;tick<12;tick++){rig.TickRig(.01f);for(int part=2;part<=5;part++)Check(rig.PartRenderer(part).Renderer.enabled,"A real high-speed limb stays visible: "+part);Check(rig.Head.localPosition.z<rig.ArmL.localPosition.z&&rig.Head.localPosition.z<rig.ArmR.localPosition.z,"Forward paw swing remains behind the face at every sampled sprint pose");}
            Capture("08-four-real-legs-and-afterimages.png");
            for(int tick=0;tick<40;tick++){rig.TickRig(.001f);fx.TickPresentation(.001f);}long sprintBytes=GC.GetAllocatedBytesForCurrentThread();for(int tick=0;tick<500;tick++){rig.TickRig(.001f);fx.TickPresentation(.001f);}Check(GC.GetAllocatedBytesForCurrentThread()==sprintBytes,"The seven-piece standing rig, three pose afterimages, two speed lines and smoke allocate zero bytes across 500 warmed ticks");
            lab.Demo("cat-wheels");yield return new WaitForSeconds(.83f);Check(cat.Cat.IsWheelRunning&&fx.AfterimagesVisible,"The real lab movement demo accelerates into the new live pose trail");Capture("08b-live-high-speed-afterimage-trail.png");lab.Demo("normal");
            cat.ApplyHpDelta(-10000);yield return new WaitForSeconds(.15f);Check(cat.IsRestingSpectator&&paper.IsCatRestBallVisible&&!paper.HasVisibleRestMelon&&!fx.AfterimagesVisible,"Elimination into the spectator bench also uses the breathing cat ball and hides all running trails");Capture("09-curled-cat-spectator-bench.png");
            CatCombatTuning.Current.EnableInstinctSlaps=instinct;Check(Mathf.Abs(Time.timeScale-1)<.001f,"The commercial cat never changes the global simulation time scale");Check(_warnings.Count==0,"The complete cat runtime emits no warnings or errors");
        }
        private void Capture(string name)
        {var camera=Camera.main;var target=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
        private void VerifyArticulated(AnimalEntity cat,PaperBillboardVisual paper,LayeredPaperRig rig)
        {
            var set=rig.Parts;Check(!set.Quadruped&&!set.UseArticulatedCat&&!rig.Articulated&&rig.RenderPartCount==8,"Default cat uses seven visible base parts plus the panda-compatible empty hair slot");
            cat.Chaos.ApplyRemote(2.6f,0,0);cat.Chaos.TickPresentation();Check(cat.Chaos.HeadProp.parent==cat.VisualRig.HeadAttachMount&&cat.VisualRig.HeadAttachMount.parent==rig.Head,"The new smooth crown directly carries the suction cup");var spring=cat.Chaos.HeadSpring;spring.ResetSpring();for(int i=0;i<120;i++)spring.TickSpring(1f/120,Vector3.forward*8);Check(spring.HandleAngles.magnitude>35&&spring.HandleAngles.magnitude<=52.01f,"The wooden plunger handle still leans behind the running standing cat");bool overshoot=false;for(int i=0;i<180;i++){spring.TickSpring(1f/120,Vector3.zero);overshoot|=spring.HandleAngles.x>3;}Check(overshoot&&spring.HandleAngles.magnitude<1,"A sudden stop swings the cached handle forward then settles");cat.Chaos.ResetState();
            int visible=0;for(int i=0;i<8;i++)if(rig.PartRenderer(i).Renderer.enabled)visible++;Check(visible==7&&!set.HairTuft.Texture&&!set.HairTuft.Sprite,"Exactly seven standing parts are visible, with no tuft or lower-joint meshes");
            Check(rig.PartRenderer(8)==null&&!rig.ArmL.Find("NearFrontLower")&&!rig.LegL.Find("NearHindShin"),"The default no longer creates any two-bone elbow or knee children");
            VerifyJointAlignment(paper,rig,"idle");VerifyCollar(paper,rig);
            for(int i=4;i<=5;i++){Check((i==4?set.LegL:set.LegR).ContactHull.Length==16,"Short feet use cached opaque support points");float sole=ReadVisibleSole(rig.PartRenderer(i),rig.Root);Check(sole>=-.01f&&sole<.04f,"The actual short white paw is planted within 4cm: "+i+" / "+sole.ToString("F5"));}
            var mount=cat.VisualRig.HeadAttachMount;Check(mount.parent==rig.Head&&Vector3.Distance(mount.position,rig.Head.TransformPoint(Vector3.up*rig.PartRenderer(0).Height*set.HeadCrownY))<.0001f,"The smooth round crown still owns the exact head attachment mount");
            cat.Cat.ApplyRemoteLocomotion(1,0,0,Vector3.right);var before=rig.LegL.localRotation;float swing=0;for(int n=0;n<24;n++){rig.TickRig(.012f);swing=Mathf.Max(swing,Quaternion.Angle(before,rig.LegL.localRotation));VerifyJointAlignment(paper,rig,"standing sprint "+n);}Check(swing>10,"The single-piece short legs run at high frequency without hidden elbow/knee joints");cat.Cat.ResetCombatState();
            var frozen=new GameObject("StandingCatFrozenFixture");rig.CreateFrozenCopy(frozen.transform,Color.white);Check(frozen.transform.childCount==7&&frozen.transform.Find("Head")&&frozen.transform.Find("Belly")&&!frozen.transform.Find("ArmL/NearFrontLower"),"The podium preserves the exact seven-part standing assembly");Destroy(frozen);
        }
        private void VerifyJointAlignment(PaperBillboardVisual paper,LayeredPaperRig rig,string pose)
        {
            float[] depths={-.014f,-.008f,.004f,.005f,.006f,.007f,.014f};bool layers=true;for(int i=0;i<7;i++)layers&=Mathf.Abs(rig.Root.InverseTransformPoint(rig.PartRenderer(i).Renderer.transform.position).z-depths[i])<.0001f;
            bool locked=Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))<.0002f&&Vector3.Distance(rig.ArmShoulderWorldPosition(true),rig.ArmRestShoulderWorldPosition(true))<.0002f;
            Check(layers&&locked&&!rig.Articulated,"Panda-style standing layers and both locked shoulder joints remain intact: "+pose);
        }
        private static Texture2D ReadTexture(Texture2D source)
        {
            var old=RenderTexture.active;var rt=RenderTexture.GetTemporary(256,256,0,RenderTextureFormat.ARGB32);Graphics.Blit(source,rt);RenderTexture.active=rt;var read=new Texture2D(256,256,TextureFormat.RGBA32,false);read.ReadPixels(new Rect(0,0,256,256),0,0);read.Apply();RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);return read;
        }
        private void VerifyCollar(PaperBillboardVisual paper,LayeredPaperRig rig)
        {
            var head=ReadTexture(rig.CurrentHeadTexture);var body=ReadTexture(rig.PartRenderer(1).CurrentTexture);var hp=head.GetPixels32();var bp=body.GetPixels32();int red=0,gold=0,visibleRed=0,visibleGold=0;
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)
            {
                var c=bp[y*256+x];if(c.a<160)continue;bool r=c.r>100&&c.r>c.g*1.7f&&c.r>c.b*1.7f;bool g=x>256*.38f&&x<256*.62f&&y>256*.58f&&y<256*.85f&&c.r>100&&c.g>c.r*.64f&&c.b<c.g*.68f;if(!r&&!g)continue;
                var world=rig.PartRenderer(1).Renderer.transform.TransformPoint(new Vector3((x+.5f)/256-.5f,(y+.5f)/256,0));var point=rig.PartRenderer(0).Renderer.transform.InverseTransformPoint(world);int hx=Mathf.FloorToInt((point.x+.5f)*256),hy=Mathf.FloorToInt(point.y*256);bool open=hx<0||hy<0||hx>=256||hy>=256||hp[hy*256+hx].a<128;
                if(r){red++;if(open)visibleRed++;}if(g){gold++;if(open)visibleGold++;}
            }
            Check(red>100&&gold>30,"The standing belly contains the authored red collar and gold bell");Check(visibleGold/(float)gold>.97f&&visibleRed/(float)red>.75f,"The real head silhouette leaves the bell and red collar clearly visible: "+visibleGold+"/"+gold+" gold, "+visibleRed+"/"+red+" red");
            int chin=0,collar=255;for(int y=0;y<256;y++)if(hp[y*256+128].a>128){chin=y;break;}for(int y=255;y>=0;y--)if(bp[y*256+128].a>128){collar=y;break;}
            var h=rig.Root.InverseTransformPoint(rig.PartRenderer(0).Renderer.transform.TransformPoint(new Vector3(0,(chin+.5f)/256,0)));var b=rig.Root.InverseTransformPoint(rig.PartRenderer(1).Renderer.transform.TransformPoint(new Vector3(0,(collar+.5f)/256,0)));Check(h.y-b.y<.012f&&h.y-b.y>-Mathf.Max(.04f,rig.PartRenderer(1).Height*.08f),"The actual opaque chin and collar meet with no neck gap: "+(h.y-b.y).ToString("F5"));Destroy(head);Destroy(body);
        }
        private static int CountRedPixels(Texture2D texture)
        {
            var old=RenderTexture.active;var rt=RenderTexture.GetTemporary(texture.width,texture.height,0,RenderTextureFormat.ARGB32);Graphics.Blit(texture,rt);RenderTexture.active=rt;var read=new Texture2D(texture.width,texture.height,TextureFormat.RGBA32,false);read.ReadPixels(new Rect(0,0,texture.width,texture.height),0,0);read.Apply();int red=0;foreach(var p in read.GetPixels32())if(p.a>180&&p.r>120&&p.r>p.g*1.6f&&p.r>p.b*1.25f)red++;Destroy(read);RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);return red;
        }
        private static float ReadVisibleSole(PaperStandeeRenderer source,Transform root)
        {
            var old=RenderTexture.active;var rt=RenderTexture.GetTemporary(256,256,0,RenderTextureFormat.ARGB32);Graphics.Blit(source.CurrentTexture,rt);RenderTexture.active=rt;var read=new Texture2D(256,256,TextureFormat.RGBA32,false);read.ReadPixels(new Rect(0,0,256,256),0,0);read.Apply();var pixels=read.GetPixels32();var matrix=root.worldToLocalMatrix*source.Renderer.transform.localToWorldMatrix;float lowest=float.PositiveInfinity;for(int y=0;y<256;y++)for(int x=0;x<256;x++)if(pixels[y*256+x].a>128)lowest=Mathf.Min(lowest,matrix.MultiplyPoint3x4(new Vector3((x+.5f)/256-.5f,(y+.5f)/256,0)).y);Destroy(read);RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);return lowest;
        }
        private void Complete(bool passed,string error){Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"commercial-cat-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}




