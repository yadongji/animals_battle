using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Tests
{
    public sealed class PandaBossRollSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[PANDA BOSS ROLL PASS] "+message);}
        private void OnLog(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaPandaBossRollTest");if(index<0)yield break;_output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;yield return new WaitForSeconds(.5f);
            var run=Run();while(true){bool next;try{next=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!next)break;yield return run.Current;}Complete(true,"");
        }
        private static PaperBillboardVisual Paper(AnimalEntity actor)=>actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
        private void DisableAI(){GetComponent<ArenaPlayerInput>().enabled=false;foreach(var ai in FindObjectsByType<ArenaAnimals.AI.ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;foreach(var actor in ArenaWorld.Instance.Animals)ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);}
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"The original solo laboratory remains available");lab.SetSpecies(1001);DisableAI();QualitySettings.vSyncCount=0;Application.targetFrameRate=240;
            var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();camera.ReadPlayerCameraInput=false;camera.FreeOrbitThirdPerson.Distance=4.5f;camera.SnapToTarget();yield return new WaitForSeconds(.15f);
            var actor=lab.Subject;var paper=Paper(actor);var rig=paper.LayeredRig;var set=rig.Parts;var boss=actor.BossAccessories;var body=actor.Body;var capsule=actor.GetComponent<CapsuleCollider>();float mass=body.mass,height=capsule.height,radius=capsule.radius;
            Check(ArenaAnimals.Config.AnimalComedyMotionTuning.Current.PandaRollCooldown==2f,"Panda roll tuning cooldown is exactly two seconds");
            Check(set.BossBriefcaseIntact&&set.BossBriefcaseBroken&&set.BossCigarIntact.width>300&&set.BossSunglassesIntact.width>300,"Six high-resolution hand-drawn atlas cutouts replace the pixel placeholders");
            Check(set.SunglassesSize==new Vector2(.76f,.25f)&&set.CigarSize==new Vector2(.48f,.14f)&&set.BriefcaseSize==new Vector2(.46f,.40f),"Commercial authoring saves the oversized three-piece dimensions");
            Check(boss.State==1&&rig.CurrentHeadTexture==set.FullHeads.AttackOrSmug,"The intact boss uses the smug head for the ordinary idle expression");
            Check(boss.BriefcaseVisible&&boss.Briefcase.transform.parent==rig.Root&&rig.ArmR.localPosition.x>set.ArmR.Position.x+.10f&&rig.ArmR.localPosition.x<set.ArmR.Position.x+.20f,"The right paw reaches outward and holds the intact briefcase outside the belly");
            Check(rig.Head.localPosition.y>set.Head.Position.y+.01f,"The intact boss has the small raised-head swagger");Capture("boss-intact.png");
            boss.ResetIntact();int dings=FindFirstObjectByType<ArenaCombatAudio>().PandaGlintCount;boss.TickPresentation(4.49f,0);Check(!boss.IsGlinting,"Intact glasses wait for the configured 4.5 second glint interval");boss.TickPresentation(.02f,0);Check(boss.IsGlinting&&FindFirstObjectByType<ArenaCombatAudio>().PandaGlintCount==dings+1,"The intact glasses reuse a masked diagonal sweep and one quiet ding");boss.TickPresentation(.12f,0);Capture("intact-glasses-ding-sweep.png");boss.TickPresentation(.3f,0);Check(!boss.IsGlinting,"The brief white lens sweep fades completely before the next interval");
            boss.ResetIntact();boss.TickPresentation(4.51f,0);boss.TickPresentation(.1f,0);for(int i=0;i<40;i++)boss.TickPresentation(0,0);long glintBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)boss.TickPresentation(0,0);Check(GC.GetAllocatedBytesForCurrentThread()==glintBytes&&boss.IsGlinting,"The active masked glint reuses its property block with zero managed allocation over 500 ticks");
            var grip=boss.Briefcase.transform.TransformPoint(new Vector3(0,set.BriefcaseSize.y*.90f,0));Check((grip-rig.ArmR.position).magnitude<.04f,"The authored briefcase handle stays in the actual right paw instead of floating beside it");
            actor.EquipItem(ArenaFactory.CreateItem(2001,actor.transform.position));yield return new WaitForEndOfFrame();Check(!boss.BriefcaseVisible,"Holding a chair hides the briefcase without hiding the held chair");actor.Carry.DropAll();yield return new WaitForEndOfFrame();Check(boss.BriefcaseVisible,"Empty hands restore the intact briefcase");
            actor.EquipItem(ArenaFactory.CreateItem(2102,actor.transform.position));yield return new WaitForEndOfFrame();Check(!boss.BriefcaseVisible,"The three-dimensional held durian also hides the briefcase");actor.Carry.DropAll();
            lab.Demo("broken-chair");yield return new WaitForEndOfFrame();Check(!boss.BriefcaseVisible&&actor.ComedyProps.PawPose==EPawPose.HeadHug,"The briefcase yields to both trembling head-hug paws");lab.Demo("normal");yield return new WaitForEndOfFrame();
            var enemy=ArenaWorld.Instance.Animals[1];var hit=new DamageContext();hit.Reset(enemy,actor,0,1,EDamageTag.Physical,Vector3.zero,0,true);hit.FeedbackKind=EHitFeedbackKind.HeavyMelee;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);yield return new WaitForEndOfFrame();
            Check(boss.State==2&&boss.ActiveNoteCount==8,"A real heavy hit breaks all three props and starts eight pooled paper notes");
            Check(boss.Briefcase.CurrentTexture==set.BossBriefcaseBroken,"The hand-drawn blown-open briefcase is selected on the same break");Capture("boss-break-papers.png");yield return new WaitForSeconds(1);
            paper.PreviewFullHeadExpression(EFaceExpression.Normal,.5f);yield return new WaitForEndOfFrame();Check(boss.ActiveNoteCount==0&&rig.CurrentHeadTexture==set.FullHeads.AttackOrSmug,"After the paper burst, the broken boss still forces a smug idle behind the cracked glasses");
            boss.TickPresentation(4.6f,0);Check(!boss.IsGlinting,"Cracked glasses disable the periodic sweep even when its interval has elapsed");
            rig.TickRig(0);float brokenHeadY=rig.Head.localPosition.y;var stateProperty=typeof(BossAccessoryLayer).GetProperty("State");stateProperty.SetValue(boss,(byte)1);rig.TickRig(0);float raisedHeadY=rig.Head.localPosition.y;stateProperty.SetValue(boss,(byte)2);rig.TickRig(0);Check(Mathf.Abs(raisedHeadY-brokenHeadY-.015f)<.001f&&Mathf.Abs(rig.Head.localPosition.y-brokenHeadY)<.0001f,"At the same breathing clock, intact swagger adds exactly 1.5cm and breaking it removes only that offset");Capture("boss-broken-still-smug.png");
            var frozen=new GameObject("FrozenBossTest").transform;rig.CreateFrozenCopy(frozen,Color.white);var frozenBoss=frozen.GetComponentInChildren<BossAccessoryLayer>();Check(frozenBoss&&frozenBoss.State==2&&frozenBoss.Briefcase.CurrentTexture==set.BossBriefcaseBroken,"Frozen podium-copy assembly keeps the broken hand-drawn briefcase state");
            var frozenHead=frozen.Find("Head/PreservedArt").GetComponent<PaperStandeeRenderer>();var frozenGlasses=frozen.Find("Head/BossSunglasses");var glasses=rig.Head.Find("BossSunglasses");
            Check(frozenHead.CurrentTexture==set.FullHeads.AttackOrSmug&&Mathf.Abs(frozenGlasses.localPosition.y-glasses.localPosition.y)<.0001f,"The frozen broken boss retains both its forced smug head and its eye-level sunglasses");Destroy(frozen.gameObject);
            for(int i=0;i<40;i++){rig.TickRig(.001f);boss.TickPresentation(.001f,i*.001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){rig.TickRig(.001f);boss.TickPresentation(.001f,i*.001f);}bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed arm swing, briefcase spring and shared accessory material blocks allocate zero bytes in 500 ticks");
            boss.ResetIntact();Check(actor.Panda.TryRoll(),"The unchanged authoritative panda passive starts its real roll");yield return new WaitForEndOfFrame();var roll=paper.RollBallVisual;
            Check(roll&&roll.IsShowing&&!rig.IsActive&&!paper.FlipRoot.GetComponent<PaperStandeeRenderer>().Renderer.enabled,"Rolling shows the precreated 3D meat ball and hides both layered and flat paper bodies");Check(!boss.BriefcaseVisible,"Rolling hides the hand-held briefcase");
            Check(roll.BallRoot.GetComponentsInChildren<Rigidbody>(true).Length==0&&roll.BallRoot.GetComponentsInChildren<Collider>(true).Length==0,"The meat ball, ears, paws, tail, arcs and dust add no physical body or collider");
            Check(roll.SpinRoot.Find("RoundBlackEar")&&roll.SpinRoot.Find("RoundBacksideTail")&&roll.SpinRoot.Find("WideBlackShoulderBand"),"The model has protruding ears, a tail and a broad black shoulder band instead of a flat spinning disc");
            foreach(var renderer in roll.SpinRoot.GetComponentsInChildren<Renderer>())Check(renderer.sharedMaterial.shader.name=="ArenaAnimals/PandaRollCel"||renderer.sharedMaterial.shader.name.Contains("Outline"),"Roll body parts use flat cel colours or the shared black inverted hull");
            var directions=new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back};
            for(int i=0;i<4;i++){var before=roll.CurrentRotation;float angle=8/Mathf.Max(.1f,roll.Radius*Mathf.Abs(paper.transform.lossyScale.x))*Mathf.Rad2Deg*roll.RotationMultiplier*.02f;var axis=Vector3.Cross(Vector3.up,directions[i]);roll.TickPresentation(.02f,directions[i]*8);Check(Vector3.Dot(roll.LastRollAxis,axis)>.999f&&Quaternion.Angle(Quaternion.AngleAxis(angle,axis)*before,roll.CurrentRotation)<.03f,"World-space velocity drives the correct rotation axis and angular speed for direction "+i);Capture("roll-direction-"+i+".png");}
            roll.TickPresentation(.12f,Vector3.forward*8);Capture("roll-quarter-turn.png");roll.TickPresentation(.12f,Vector3.forward*8);Capture("roll-face-front.png");
            roll.PulseImpact();roll.TickPresentation(.001f,Vector3.forward*8);Check(roll.BallRoot.localScale.y<.9f,"A roll impact compresses only the reusable visual ball");
            for(int i=0;i<40;i++)roll.TickPresentation(.001f,Vector3.forward*8);bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)roll.TickPresentation(.001f,Vector3.forward*8);bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed 3D rotation, 54 arc points, pooled dust and material updates allocate zero bytes across 500 ticks");
            actor.Panda.TickRoll(10);paper.ResetComedyPresentation();yield return new WaitForEndOfFrame();yield return null;Check(!roll.IsShowing&&rig.IsActive,"Finishing the unchanged timed passive restores the original layered rig");yield return new WaitForSeconds(.06f);Check(paper.PoseRoot.localScale.y>1.01f,"The restored paper body unfolds with a local jelly bounce");
            Check(actor.Body==body&&body.mass==mass&&capsule.height==height&&capsule.radius==radius&&actor.transform.localScale==Vector3.one,"The authority Rigidbody, capsule, mass and gameplay root scale remain unchanged");Check(Time.timeScale==1,"Boss props and rolling never change the global time scale");
            lab.ExitLab();GameEntry.Instance.Match.StartNewMatch(true);
            for(int round=1;round<=3;round++)
            {
                XLuaManager.Instance.AutoConfirmDraft();float until=Time.unscaledTime+3;while(GameEntry.Instance.Match.CurrentPhase!=EMatchPhase.Combat&&Time.unscaledTime<until)yield return null;Check(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.Combat,"The normal round flow still enters combat "+round);DisableAI();actor=ArenaWorld.Instance.LocalPlayer;
                actor.ApplyHpDelta(10000);foreach(var other in ArenaWorld.Instance.Animals)if(other!=actor)other.ApplyHpDelta(1-other.CurrentHp);
                if(round==3){Check(actor.Panda.TryRoll(),"The real final-round winner may finish while rolling");yield return new WaitForEndOfFrame();}
                ArenaWorld.Instance.FinishByHealth();if(round<3)GameEntry.Instance.Match.AdvanceRound();
            }
            yield return new WaitForEndOfFrame();var podium=MatchPodiumPresenter.Instance;var remains=podium.GetRemains(1);Check(podium.IsActive&&(remains.Flags&32)!=0,"The existing podium remains flag preserves the actual meat-ball pose");
            var podiumBall=podium.PodiumRoot.Find("Remains_1/PreservedPaperPose/PandaRollBallRoot");Check(podiumBall&&podiumBall.GetComponentsInChildren<Renderer>().Length>20,"The visible podium reconstructs the 3D cel meat ball with its frozen world rotation");Check(podium.PodiumRoot.GetComponentsInChildren<Collider>(true).Length==0,"The frozen podium adds no collision or authority simulation");yield return new WaitForSeconds(1);Capture("meat-ball-podium.png");
        }
        private void Capture(string name)
        {
            var camera=Camera.main;var target=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"panda-boss-roll-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
