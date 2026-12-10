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
    public sealed class CommercialPandaSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[COMMERCIAL PANDA PASS] "+message);}
        private void OnLog(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaCommercialPandaTest");if(index<0)yield break;_output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;yield return new WaitForSeconds(.5f);
            var run=Run();while(true){bool next;try{next=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!next)break;yield return run.Current;}Complete(true,"");
        }
        private static PaperBillboardVisual Paper(AnimalEntity actor)=>actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
        private void DisableAI(){GetComponent<ArenaPlayerInput>().enabled=false;foreach(var ai in FindObjectsByType<ArenaAnimals.AI.ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;foreach(var actor in ArenaWorld.Instance.Animals)ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);}
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"Existing solo lab enters without changing the normal match protocol");lab.SetSpecies(1001);DisableAI();Application.targetFrameRate=240;QualitySettings.vSyncCount=0;
            var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();camera.ReadPlayerCameraInput=false;camera.FreeOrbitThirdPerson.Distance=5;camera.SnapToTarget();yield return new WaitForSeconds(.2f);
            var actor=lab.Subject;var body=actor.Body;var collider=actor.GetComponent<CapsuleCollider>();float mass=body.mass,height=collider.height,radius=collider.radius;var paper=Paper(actor);var rig=paper.LayeredRig;
            Check(rig&&rig.IsActive&&rig.Parts.ArtId=="commercial_panda_1001_cel_v4","Default animal 1001 loads the commercial cel part set");Check(rig.FullHeadActive&&rig.HairTuft&&rig.HairTuft.parent==rig.Head,"The independent eighth body part is parented to the head");
            Check(rig.Root.GetComponentsInChildren<Rigidbody>(true).Length==0&&rig.Root.GetComponentsInChildren<Collider>(true).Length==0,"Commercial bones, pupils and accessories introduce no physics components");
            var set=rig.Parts;Check(set.Head.Texture.width==1024&&set.FullHeads.Normal.width==1024&&set.FullHeads.CrushedPeek.width==1024,"Blank and expression heads use a common registered 1024-pixel canvas");
            var arcs=rig.BellyArcs;Check(arcs&&set.Belly.Texture.name=="Belly_Clean"&&set.BellyArcUpper&&set.BellyArcLower,"The commercial belly uses the repaired body and real extracted crease textures");
            Check(arcs.Upper.transform.parent==rig.Belly&&arcs.Lower.transform.parent==rig.Belly&&Mathf.Abs(arcs.Upper.transform.localPosition.z+.001f)<.00001f,"Both crease quads share the belly bone and sit only one millimetre in front");
            arcs.TickPresentation(0,0,-4,false,0,Color.white,0,Color.white);Check(arcs.UpperAlpha==0&&arcs.LowerAlpha==1,"Idle and downward movement show only the lower supporting crease");Capture("belly-lower-idle.png");
            arcs.TickPresentation(.04f,0,0,false,0,Color.white,0,Color.white);Check(arcs.UpperAlpha==1&&arcs.LowerAlpha==0,"An upward belly displacement fully replaces the lower crease with the upper one");Capture("belly-upper-lift.png");
            arcs.TickPresentation(.017f,0,0,false,0,Color.white,0,Color.white);Check(Mathf.Abs(arcs.UpperAlpha-.5f)<.001f&&Mathf.Abs(arcs.LowerAlpha-.5f)<.001f,"Threshold normalization creates a true continuous halfway crossfade");
            arcs.TickPresentation(0,0,4,false,0,Color.white,0,Color.white);Check(arcs.UpperAlpha==1,"Actual upward body speed contributes to the crease lift signal");
            arcs.TickPresentation(0,0,0,true,0,Color.white,0,Color.white);Check(arcs.LowerAlpha==arcs.DigestionOpacity,"Digestion softens the crease while the independent belly inflates");
            arcs.TickPresentation(0,0,0,false,0,Color.white,0,Color.white);
            var noCreaseSkin=Instantiate(set);noCreaseSkin.BellyArcUpper=noCreaseSkin.BellyArcLower=null;rig.Configure(paper,noCreaseSkin);
            Check(!rig.BellyArcs.Upper.Renderer.enabled&&!rig.BellyArcs.Lower.Renderer.enabled,"Switching to a part set without crease slots disables old cached overlays instead of leaking the panda lines onto another skin");
            rig.Configure(paper,set);Destroy(noCreaseSkin);arcs=rig.BellyArcs;
            Check(rig.Head.localPosition.z<rig.Belly.localPosition.z&&rig.Belly.localPosition.z<rig.ArmL.localPosition.z&&rig.Belly.localPosition.z<rig.ArmR.localPosition.z,"Idle head and belly render in front of both shoulder roots");
            Check(rig.Belly.localPosition.z<rig.Root.Find("LegL").localPosition.z&&rig.Belly.localPosition.z<rig.Root.Find("LegR").localPosition.z&&rig.Root.Find("LegR").localPosition.z<rig.Tail.localPosition.z,"The belly hides both leg roots and the tail remains the rearmost layer");
            Check(set.Head.Position.y<.85f&&set.Head.Size.x>.9f&&set.Head.Position.y+set.Head.Size.y*.15f<set.Belly.Position.y+set.Belly.Size.y*.9f,"The enlarged lowered cheeks overlap the belly silhouette without a neck gap");
            var hairArt=rig.HairTuft.Find("Art");Check(Mathf.Abs(rig.HairTuft.localPosition.z+rig.Head.localPosition.z+.015f)<.0001f&&set.HairTuft.GripUV.y>.19f&&Mathf.Abs(hairArt.localPosition.y+set.HairTuft.GripUV.y*set.HairTuft.Size.y)<.0001f,"The tuft sits at effective rig Z -0.015 and pivots at its opaque ink root");
            var glasses=rig.Head.Find("BossSunglasses");var cigar=rig.Head.Find("BossCigar");Check(Mathf.Abs(glasses.localPosition.z+rig.Head.localPosition.z+.022f)<.0001f&&Mathf.Abs(cigar.localPosition.z+rig.Head.localPosition.z+.023f)<.0001f,"Head-child accessories resolve to the foremost calibrated rig depths");
            Check(actor.BossAccessories&&actor.BossAccessoryState==1,"A full-health panda begins with intact replaceable sunglasses and cigar");actor.BossAccessories.ShowAccessories=false;
            var expressions=new[]{EFaceExpression.Normal,EFaceExpression.AttackOrSmug,EFaceExpression.Sleep,EFaceExpression.HeadacheSquint,EFaceExpression.Retch,EFaceExpression.Burp,EFaceExpression.ScaredOrLifted,EFaceExpression.CrushedPeek};
            for(int i=0;i<8;i++)
            {
                actor.SetStatus(i==7?EAnimalStatus.Crushed:EAnimalStatus.Normal,i==7?2:0);paper.PreviewFullHeadExpression(expressions[i],3);yield return new WaitForEndOfFrame();
                var expected=i==0&&actor.BossAccessoryState!=0?EFaceExpression.AttackOrSmug:expressions[i];Check(rig.CurrentHeadTexture==set.FullHeads.Resolve(expected),"Full-head sheet cell "+(i+1)+" keeps the boss normal-to-smug override and exceptional expression priority");Check(!paper.FaceLayer.Front.Renderer.enabled&&!paper.FaceLayer.Back.Renderer.enabled,"Legacy face quads stay hidden for full-head cell "+(i+1));
                Check(rig.PeekingPupils.Visible==(i==7),"Only the empty crushed sockets enable independent pupils for cell "+(i+1));Capture("face-"+(i+1)+".png");
            }
            var eye=rig.PeekingPupils.LeftPosition;yield return new WaitForSeconds(.16f);Check((rig.PeekingPupils.LeftPosition-eye).sqrMagnitude>.000001f,"The black peeking pupils move independently inside the empty eye sockets");
            actor.BossAccessories.ShowAccessories=true;
            for(int state=1;state<=2;state++)
            {
                if(state==1)actor.BossAccessories.ResetIntact();else actor.BossAccessories.ApplyRemote(2);
                for(int i=0;i<expressions.Length;i++)
                {
                    actor.SetStatus(i==7?EAnimalStatus.Crushed:EAnimalStatus.Normal,i==7?2:0);paper.PreviewFullHeadExpression(expressions[i],3);yield return new WaitForEndOfFrame();
                    actor.BossAccessories.SetExpression(expressions[i]);actor.BossAccessories.TickPresentation(0,0);
                    float expectedY=set.SunglassesUV.y*rig.Head.Find("Art").GetComponent<PaperStandeeRenderer>().Height-set.SunglassesSize.y*.5f-(state==2?.09f:0);
                    Check(Mathf.Abs(glasses.localPosition.y-expectedY)<.0001f,"Boss state "+state+" keeps sunglasses at eye height for expression "+expressions[i]);
                    Check(Quaternion.Angle(glasses.localRotation,Quaternion.Euler(0,0,state==2?-18:0))<.001f,"Boss state "+state+" retains its intact or broken glasses tilt for expression "+expressions[i]);
                    Check(rig.CurrentHeadTexture==set.FullHeads.Resolve(i==0?EFaceExpression.AttackOrSmug:expressions[i]),"Boss state "+state+" keeps the smug idle and non-Normal face priority for expression "+expressions[i]);
                }
            }
            actor.BossAccessories.ResetIntact();actor.BossAccessories.ShowAccessories=false;
            lab.Demo("gait");yield return new WaitForSeconds(.7f);Check(rig.BellyDisplacement.sqrMagnitude>.00001f&&rig.BellyVelocity.sqrMagnitude>.00001f,"Walking drives a real two-axis second-order belly spring");Check(Mathf.Abs(rig.HairAngle)>.1f||Mathf.Abs(rig.HairVelocity)>1,"Walking and acceleration drive the independent tuft spring");Capture("walk-duang-and-tuft.png");
            float leastUpper=1,mostUpper=0,creaseUntil=Time.unscaledTime+1.2f;
            while(Time.unscaledTime<creaseUntil){leastUpper=Mathf.Min(leastUpper,arcs.UpperAlpha);mostUpper=Mathf.Max(mostUpper,arcs.UpperAlpha);yield return null;}
            Check(leastUpper<.1f&&mostUpper>.9f,"Real walking and the existing spring drive both ends of the crease crossfade without a separate animation clock");
            float hair=rig.HairAngle;lab.Demo("normal");yield return new WaitForSeconds(.18f);Check(Mathf.Abs(rig.HairAngle-hair)>.1f,"Stopping does not instantly reset the tuft: spring inertia settles naturally");
            lab.Demo("digest");yield return new WaitForSeconds(.23f);Check(rig.IsActive&&rig.Belly.localScale.x>1.12f,"The one-second digestion inflates the belly independently of the head");yield return new WaitForSeconds(1.1f);
            lab.Demo("stink");yield return new WaitForSeconds(.35f);Check(rig.CurrentHeadTexture==set.FullHeads.DizzyHollow,"Retching uses the actual concave-cheek head silhouette");yield return new WaitForSeconds(1.1f);Check(actor.StudyStatus.IsWeak&&rig.CurrentHeadTexture==set.FullHeads.DizzyHollow,"The concave head persists during the existing weak sixty-percent gait");
            lab.Demo("normal");yield return new WaitForSeconds(2.4f);lab.Demo("sleep");yield return new WaitForSeconds(.1f);var bubble=rig.SleepBubble;var detailAudio=FindFirstObjectByType<ArenaCombatAudio>();
            Check(bubble&&bubble.IsBreathing&&bubble.transform==rig.Head&&bubble.Bubble.Renderer.enabled,"Real panda sleep displays the single pooled translucent bubble anchored to the nose bone");
            float breath=bubble.BreathScale;yield return new WaitForSeconds(.35f);Check(Mathf.Abs(bubble.BreathScale-breath)>.03f,"The cartoon nose bubble visibly inflates and contracts with breathing");Capture("panda-sleep-nose-bubble.png");
            for(int i=0;i<40;i++)bubble.TickPresentation(.001f,i*.001f,Color.green,0,Color.white);long bubbleBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)bubble.TickPresentation(.001f,i*.001f,Color.green,0,Color.white);
            Check(GC.GetAllocatedBytesForCurrentThread()==bubbleBytes,"An active breathing bubble reuses its renderer and four droplets with zero managed allocation over 500 ticks");
            var bubbleBlock=new MaterialPropertyBlock();bubble.Bubble.Renderer.GetPropertyBlock(bubbleBlock);Check(bubbleBlock.GetColor(Shader.PropertyToID("_BaseColor"))==Color.white,"The white/pale-blue bubble keeps its own cel colour even when the panda body is tinted green");
            int pops=detailAudio.PandaBubblePopCount;var wakeHit=new DamageContext();wakeHit.Reset(ArenaWorld.Instance.Animals[1],actor,0,1,EDamageTag.Physical,Vector3.zero,0,true);wakeHit.FeedbackKind=EHitFeedbackKind.LightMelee;wakeHit.CanBeBlocked=false;DamagePipeline.Resolve(wakeHit);yield return new WaitForEndOfFrame();
            Check(!actor.HasStatus(EAnimalStatus.Sleep)&&!bubble.IsBreathing&&bubble.IsPopping&&bubble.ActiveDropletCount==4&&detailAudio.PandaBubblePopCount==pops+1,"A real waking hit pops the bubble once with four reused droplets and one soft pop sound");Capture("panda-bubble-pop.png");yield return new WaitForSeconds(.3f);Check(bubble.ActiveDropletCount==0,"The short bubble fragments fade away without leaving a persistent effect");
            lab.Demo("normal");var rest=FindFirstObjectByType<RestChairInteractable>();rest.OnInteract(actor);yield return new WaitForEndOfFrame();Check(actor.IsRestingAtChair&&bubble.IsBreathing,"The same nose bubble also follows actual chair rest without requiring Sleep status");
            rest.Leave();yield return new WaitForEndOfFrame();Check(!bubble.IsBreathing&&bubble.IsPopping,"Standing up cleanly pops the chair-rest bubble");
            lab.Demo("normal");yield return new WaitForSeconds(2.5f);actor.BossAccessories.ShowAccessories=true;AnimalEffects.Cue(actor,35,null,.1f);var enemy=ArenaWorld.Instance.Animals[1];var hit=new DamageContext();int sounds=FindFirstObjectByType<ArenaCombatAudio>().BossGlassCount,breaks=actor.BossAccessories.BreakCount;
            hit.Reset(enemy,actor,0,1,EDamageTag.Physical,Vector3.zero,0,true);hit.FeedbackKind=EHitFeedbackKind.LightMelee;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);Check(actor.BossAccessoryState==1,"A normal light hit does not prematurely break boss accessories");
            hit.Reset(enemy,actor,2001,8,EDamageTag.Physical,Vector3.zero,0,true);hit.FeedbackKind=EHitFeedbackKind.Weapon;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);yield return new WaitForEndOfFrame();Check(actor.BossAccessoryState==2&&actor.BossAccessories.BreakCount==breaks+1,"A real chair impact breaks the sunglasses and cigar exactly once");Check(FindFirstObjectByType<ArenaCombatAudio>().BossGlassCount==sounds+1,"The break transition plays one synthesized glass crack");
            hit.Reset(enemy,actor,0,1,EDamageTag.WallSlam,Vector3.zero,0);hit.FeedbackKind=EHitFeedbackKind.WallSlam;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);Check(actor.BossAccessories.BreakCount==breaks+1,"Subsequent wall impacts retain the broken state without repeated break effects");yield return new WaitForSeconds(.4f);Capture("boss-broken.png");
            actor.BossAccessories.ResetIntact();actor.ApplyBossAccessorySnapshot(2);int snapshotBreaks=actor.BossAccessories.BreakCount;int snapshotSounds=FindFirstObjectByType<ArenaCombatAudio>().BossGlassCount;
            hit.Reset(enemy,actor,2001,1,EDamageTag.Physical,Vector3.zero,0,true);hit.FeedbackKind=EHitFeedbackKind.Weapon;hit.CanBeBlocked=false;DamagePipeline.Resolve(hit);DamagePipeline.Resolve(hit);
            Check(actor.BossAccessories.BreakCount==snapshotBreaks&&FindFirstObjectByType<ArenaCombatAudio>().BossGlassCount==snapshotSounds+1,"A snapshot-before-reliable-hit race still plays glass feedback exactly once without breaking the prop twice");
            lab.Demo("normal");yield return new WaitForSeconds(.45f);
            lab.Demo("chair-slam");yield return new WaitForSeconds(.04f);yield return new WaitForEndOfFrame();bool reversed=Mathf.Abs(paper.FlipAngle)>90;Check((rig.ArmShoulderWorldPosition(false)-rig.ArmRestShoulderWorldPosition(false)).sqrMagnitude<.000001f&&(rig.ArmShoulderWorldPosition(true)-rig.ArmRestShoulderWorldPosition(true)).sqrMagnitude<.000001f&&rig.ArmL.localScale.y<=1.2801f&&rig.ArmR.localScale.y<=1.2801f,"Authored shoulders stay attached with restrained arm length during the vertical chair beat");Capture("chair-overhead-grips.png");yield return new WaitForSeconds(.6f);lab.Demo("normal");yield return new WaitForSeconds(.6f);
            Check(body==actor.Body&&body.mass==mass&&collider.height==height&&collider.radius==radius&&actor.transform.localScale==Vector3.one,"All commercial animation retains Rigidbody, capsule, mass and root scale");
            for(int i=0;i<30;i++){paper.PreviewFullHeadExpression(i%2==0?EFaceExpression.Normal:EFaceExpression.CrushedPeek,1);rig.TickRig(.001f);actor.BossAccessories.TickPresentation(.001f,i*.001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){paper.PreviewFullHeadExpression(i%2==0?EFaceExpression.Normal:EFaceExpression.CrushedPeek,1);rig.TickRig(.001f);actor.BossAccessories.TickPresentation(.001f,i*.001f);}bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed full-head switching, eight bones, tuft, belly, pupils and boss smoke allocate zero bytes in 500 ticks");Check(Mathf.Abs(Time.timeScale-1)<.001f,"Commercial animation never changes the global simulation clock");
            lab.ExitLab();GameEntry.Instance.Match.StartNewMatch(true);
            for(int round=1;round<=3;round++)
            {
                XLuaManager.Instance.AutoConfirmDraft();float until=Time.unscaledTime+3;while(GameEntry.Instance.Match.CurrentPhase!=EMatchPhase.Combat&&Time.unscaledTime<until)yield return null;Check(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.Combat,"Commercial panda retains the actual score-round combat flow "+round);DisableAI();actor=ArenaWorld.Instance.LocalPlayer;
                if(round==3)
                {
                    yield return new WaitForEndOfFrame();actor.BossAccessories.ResetIntact();actor.SetStatus(EAnimalStatus.Crushed,6);yield return new WaitForEndOfFrame();
                    var survivor=ArenaWorld.Instance.Animals[1];foreach(var other in ArenaWorld.Instance.Animals)if(other!=actor&&other!=survivor)other.ApplyHpDelta(-10000);actor.ApplyHpDelta(1-actor.CurrentHp);
                    var lethal=new DamageContext();lethal.Reset(survivor,actor,2001,999,EDamageTag.Physical,Vector3.zero,0,true);lethal.FeedbackKind=EHitFeedbackKind.Weapon;lethal.CanBeBlocked=false;DamagePipeline.Resolve(lethal);
                    yield return new WaitForSeconds(.1f);
                    Check(!actor.IsAlive&&GameEntry.Instance.Match.CurrentPhase==EMatchPhase.MatchSummary,"A real first-heavy lethal hit can end the match while preserving its final boss-break feedback");
                    // Exercise reliable feedback arriving after an earlier summary snapshot has hidden its source proxy.
                    actor.BossAccessories.ResetIntact();EventBus.Instance.Publish(new HitFeedbackEvent{TargetId=actor.EntityId,AttackerId=survivor.EntityId,Kind=EHitFeedbackKind.Weapon,PhysicalContact=true,Position=actor.transform.position});
                    Check(MatchPodiumPresenter.Instance.GetRemains(1).BossState==2,"A late reliable boss break updates both the hidden source and its already-created remains record");
                }
                else{actor.ApplyHpDelta(10000);foreach(var other in ArenaWorld.Instance.Animals)if(other!=actor)other.ApplyHpDelta(1-other.CurrentHp);ArenaWorld.Instance.FinishByHealth();GameEntry.Instance.Match.AdvanceRound();}
            }
            yield return new WaitForSeconds(1);var podium=MatchPodiumPresenter.Instance;Check(podium.IsActive&&podium.GetRemains(1).BossState==2,"The real third-round remains snapshot preserves broken boss accessories");
            bool broken=false,tuft=false,emptyHead=false;foreach(var boss in podium.PodiumRoot.GetComponentsInChildren<BossAccessoryLayer>())broken|=boss.State==2;foreach(var t in podium.PodiumRoot.GetComponentsInChildren<Transform>())tuft|=t.name=="HairTuft";foreach(var p in podium.PodiumRoot.GetComponentsInChildren<PaperStandeeRenderer>())emptyHead|=p.CurrentTexture==set.FullHeads.CrushedPeek;
            Check(broken&&tuft&&emptyHead,"The 3D podium actually rebuilds the broken paper props, tuft and selected full-head texture");Check(podium.PodiumRoot.GetComponentsInChildren<Rigidbody>(true).Length==0&&podium.PodiumRoot.GetComponentsInChildren<Collider>(true).Length==0,"Preserved podium cosmetics remain presentation-only");Capture("commercial-preserved-podium.png");
            var frozen=podium.PodiumRoot.Find("Remains_1/PreservedPaperPose");var frozenHead=frozen.Find("Head");var frozenBelly=frozen.Find("Belly");var frozenHair=frozenHead.Find("HairTuft");
            Check(Mathf.Abs(frozenHead.localPosition.y-Paper(actor).LayeredRig.Head.localPosition.y)<.0001f&&frozenHead.localPosition.z<frozenBelly.localPosition.z&&frozenBelly.localPosition.z<frozen.Find("LegL").localPosition.z&&Mathf.Abs(frozenHair.localPosition.z-set.HairTuft.Position.z)<.0001f&&frozenHair.Find("PreservedArt").localPosition.y<0,"The actual podium copies the calibrated head height, depth ordering and ink-root tuft pivot without a second layout");
            Check(frozenBelly.Find("BellyArc_Lower")&&!frozenBelly.Find("BellyArc_Upper"),"The static podium copies a clean belly with only the default lower crease");
            podium.Clear();actor.SetStatus(EAnimalStatus.Normal,0);actor.ComedyProps.SetBrokenChairRemaining(0);actor.BossAccessories.ResetIntact();paper=Paper(actor);paper.ResetComedyPresentation();paper.PreviewFullHeadExpression(EFaceExpression.Normal,3);yield return new WaitForEndOfFrame();
            EventBus.Instance.Publish(new ActorFinalAppearanceEvent{EntityId=1});EventBus.Instance.Publish(new ArenaMatchLifecycleEvent{Starting=false,Round=3});
            var neutralHead=podium.PodiumRoot.Find("Remains_1/PreservedPaperPose/Head/PreservedArt").GetComponent<PaperStandeeRenderer>();
            Check(neutralHead.CurrentTexture==set.FullHeads.AttackOrSmug,"An intact neutral panda freezes on the real podium with the boss smug expression");
            EventBus.Instance.Publish(new HitFeedbackEvent{TargetId=1,AttackerId=2,Kind=EHitFeedbackKind.Weapon,PhysicalContact=true,Position=actor.transform.position});
            Check(podium.GetRemains(1).BossState==2&&podium.GetRemains(1).Expression==(int)EFaceExpression.AttackOrSmug&&neutralHead.CurrentTexture==set.FullHeads.AttackOrSmug,"Late reliable break feedback preserves the actual podium's smug head instead of restoring Normal");Capture("broken-smug-late-feedback-podium.png");
            podium.Clear();actor.ComedyProps.SetBrokenChairRemaining(1.5f);paper.PreviewFullHeadExpression(EFaceExpression.HeadacheSquint,3);yield return new WaitForEndOfFrame();
            EventBus.Instance.Publish(new ActorFinalAppearanceEvent{EntityId=1});EventBus.Instance.Publish(new ArenaMatchLifecycleEvent{Starting=false,Round=3});
            var collarHead=podium.PodiumRoot.Find("Remains_1/PreservedPaperPose/Head/PreservedArt").GetComponent<PaperStandeeRenderer>();
            Check(collarHead.CurrentTexture==set.FullHeads.HeadacheSquint,"The broken boss still gives the podium head-hug expression priority while the collar is present");
            podium.TickPresentation(2);
            Check(collarHead.CurrentTexture==set.FullHeads.AttackOrSmug,"Once the podium collar expires, the broken boss returns to its forced smug idle");
        }
        private void Capture(string name)
        {
            var camera=Camera.main;var target=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);camera.targetTexture=target;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"commercial-panda-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
