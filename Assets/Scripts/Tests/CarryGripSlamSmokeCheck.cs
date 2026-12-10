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

namespace ArenaAnimals.Tests
{
    public sealed class CarryGripSlamSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[CARRY SLAM PASS] "+message);}
        private void OnLog(string message,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(message);}
        private static PaperBillboardVisual Paper(AnimalEntity actor)=>actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
        private static float VisibleSoleY(PaperStandeeRenderer source)
        {
            var rt=RenderTexture.GetTemporary(256,256,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var previous=RenderTexture.active;Graphics.Blit(source.CurrentTexture,rt);RenderTexture.active=rt;var texture=new Texture2D(256,256,TextureFormat.RGBA32,false,true);texture.ReadPixels(new Rect(0,0,256,256),0,0);texture.Apply();var pixels=texture.GetPixels32();var matrix=source.Renderer.transform.localToWorldMatrix;float minimum=float.PositiveInfinity;
            for(int y=0;y<256;y++)for(int x=0;x<256;x++)if(pixels[y*256+x].a>128)minimum=Mathf.Min(minimum,matrix.MultiplyPoint3x4(new Vector3((x+.5f)/256-.5f,(y+.5f)/256,0)).y);
            Destroy(texture);RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);return minimum;
        }
        private void CheckShoulders(AnimalEntity actor,string phase)
        {
            var rig=Paper(actor).LayeredRig;if(!rig||!rig.IsActive)return;
            var l=rig.ArmL.Find("Art").GetComponent<PaperStandeeRenderer>().Renderer.transform;var r=rig.ArmR.Find("Art").GetComponent<PaperStandeeRenderer>().Renderer.transform;var luv=rig.Parts.ArmL.ShoulderUV;var ruv=rig.Parts.ArmR.ShoulderUV;
            Check((l.TransformPoint(new Vector3(luv.x-.5f,luv.y,0))-rig.ArmRestShoulderWorldPosition(false)).sqrMagnitude<.000001f&&(r.TransformPoint(new Vector3(ruv.x-.5f,ruv.y,0))-rig.ArmRestShoulderWorldPosition(true)).sqrMagnitude<.000001f,"Both actual rendered shoulder UV points remain fixed during "+phase);
            Check(rig.ArmL.localScale.x>=.92f&&rig.ArmL.localScale.x<=1.05f&&rig.ArmR.localScale.x>=.92f&&rig.ArmR.localScale.x<=1.05f&&rig.ArmL.localScale.y<=1.2801f&&rig.ArmR.localScale.y<=1.2801f,"Arm width stays slim and length never exceeds 1.28 during "+phase);
        }
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaCarryGripSlamTest");if(index<0)yield break;
            _output=args[index+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            yield return new WaitForSeconds(.5f);var run=Run();
            while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}
            Complete(true,"");
        }
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"Existing laboratory opens");
            GetComponent<ArenaPlayerInput>().enabled=false;Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;
            QualitySettings.vSyncCount=0;Application.targetFrameRate=240;
            Check(Mathf.Abs(DurianComedyTuning.Current.DurianVisualScale-.54f)<.001f,"Saved durian visual scale is 0.54");
            Check(Vector3.Distance(DurianComedyTuning.Current.HeadInsertOffset,new Vector3(.22f,.14f,.02f))<.001f,"Saved crown insertion offset is centred and low");
            for(int id=1001;id<=1005;id++)
            {
                lab.SetSpecies(id);lab.Demo("normal");yield return new WaitForEndOfFrame();
                var actor=lab.Subject;var props=actor.ComedyProps;
                var visual=actor.VisualRig;visual.RefreshAnchors();var capsule=actor.GetComponent<CapsuleCollider>();float mass=actor.Body.mass,height=capsule.height,bodyRadius=capsule.radius;
                var footPaper=Paper(actor);var footMesh=footPaper.LayeredRig&&footPaper.LayeredRig.IsActive?footPaper.LayeredRig.Root.Find("LegL/Art").GetComponent<PaperStandeeRenderer>().Renderer:footPaper.Standee.Renderer;
                if(footPaper.LayeredRig&&footPaper.LayeredRig.Articulated)footMesh=footPaper.LayeredRig.Articulated.LowerRenderer(2).Renderer;
                float sole=footPaper.LayeredRig&&footPaper.LayeredRig.Articulated?VisibleSoleY(footPaper.LayeredRig.Articulated.LowerRenderer(2)):footMesh.bounds.min.y;
                Check(Mathf.Abs(sole-visual.VisualRoot.position.y)<.04f*visual.TotalVisualScale,"Animal "+id+" opaque visible feet remain on the physical ground plane; transparent rotated corners are excluded (delta="+(sole-visual.VisualRoot.position.y)+")");
                Check(Mathf.Abs(visual.TotalVisualScale-AnimalVisualRig.SpeciesVisualScale(id))<.001f,"Animal "+id+" uses its independent species display scale");
                Check(Mathf.Abs(visual.HandAnchor.position.y-visual.HeadTopPosition.y-.14f)<.002f&&Mathf.Abs(visual.HeadAnchor.position.y-visual.HeadTopPosition.y-.10f)<.002f,"Animal "+id+" head HUD and carrying anchors follow its real scaled crown");
                visual.VisualScaleMultiplier=1.05f;visual.ResetVisualPose();visual.RefreshAnchors();Check(actor.Body.mass==mass&&capsule.height==height&&capsule.radius==bodyRadius&&actor.transform.localScale==Vector3.one,"Animal "+id+" display tuning leaves rigidbody mass and capsule dimensions untouched");visual.VisualScaleMultiplier=1;visual.ResetVisualPose();
                Check(props.CarryHoldPaws.gameObject.activeSelf&&props.PawPose==EPawPose.Idle,"Animal "+id+" has permanent idle paws");
                Check(props.CarryHoldPaws.childCount==2&&props.CarryHoldPaws.GetComponentsInChildren<Collider>(true).Length==0&&props.CarryHoldPaws.GetComponentsInChildren<Rigidbody>(true).Length==0,"Animal "+id+" has exactly two purely visual rounded paws");
                var rootScale=actor.transform.localScale;if(id==1005){var rejected=ArenaFactory.CreateItem(2001,actor.transform.position);actor.EquipItem(rejected);Check(actor.HeldItem==null&&!rejected.IsHeld,"The rooster refuses the chair instead of entering the retired overhead-chair pose");Destroy(rejected.gameObject);}else{
                var chair=ArenaFactory.CreateItem(2001,actor.transform.position);actor.EquipItem(chair);yield return new WaitForEndOfFrame();
                var orbit=chair.GetComponent<PaperWeaponOrbit>();
                var gripCentre=(orbit.GripPosition(-1)+orbit.GripPosition(1))*.5f;Check(gripCentre.y>visual.HeadTopPosition.y+.06f&&gripCentre.y<visual.HeadTopPosition.y+.20f,"Animal "+id+" holds the chair lower rail immediately above its crown");CheckShoulders(actor,"overhead chair "+id);Capture("overhead-chair-"+id+".png");
                Check(props.CarryHoldPaws.gameObject.activeSelf,"Animal "+id+" grips its held chair");
                Check(Vector3.Distance(props.CarryPawLeft.position,orbit.GripPosition(-1))<.002f&&Vector3.Distance(props.CarryPawRight.position,orbit.GripPosition(1))<.002f,"Animal "+id+" paws follow the visible handles after the weapon update");
                lab.Demo("broken-chair");actor.EquipItem(ArenaFactory.CreateItem(2001,actor.transform.position));yield return new WaitForEndOfFrame();
                Check(!props.CarryHoldPaws.gameObject.activeSelf&&actor.transform.Find("HeadHugPaws_VisualOnly").gameObject.activeSelf,"Animal "+id+" retains head-hug paws without duplicate gripping hands");
                Check(Paper(actor).FaceLayer.CurrentExpression==EFaceExpression.HeadacheSquint,"Animal "+id+" preserves the >~~~< headache face");
                props.SetBrokenChairRemaining(0);}
                lab.Demo("carry-durian");yield return new WaitForEndOfFrame();
                var durian=(DurianItem)actor.HeldItem;
                Check(props.CarryHoldPaws.gameObject.activeSelf&&!durian.GetComponent<PaperWeaponOrbit>(),"Animal "+id+" holds a genuinely 3D durian with both paws");
                Check(Vector3.Distance(props.CarryPawRight.position,durian.VisualRoot.TransformPoint(props.DurianGripOffset))<.002f,"Animal "+id+" durian grip follows the actual scaled 3D mesh");
                CheckShoulders(actor,"durian "+id);
                actor.Carry.DropAll();actor.EquipItem(ArenaFactory.CreateItem(2201,actor.transform.position));yield return new WaitForEndOfFrame();
                Check(props.CarryHoldPaws.gameObject.activeSelf,"Animal "+id+" also grips food");
                CheckShoulders(actor,"food "+id);
                lab.Demo("carry-opponent");yield return new WaitForEndOfFrame();
                Check(actor.CarriedOpponent&&props.CarryHoldPaws.gameObject.activeSelf,"Animal "+id+" raises both paws to support a lifted opponent");
                Check(Mathf.Abs(props.CarryPawLeft.position.y-actor.VisualRig.HandAnchor.position.y)<.2f,"Animal "+id+" lift handles support the victim at its feet instead of at its physical centre");CheckShoulders(actor,"opponent "+id);
                actor.Carry.Tick(1.1f);yield return new WaitForEndOfFrame();
                Check(!actor.CarriedOpponent&&props.PawPose==EPawPose.Idle,"Animal "+id+" keeps the one-second release and hides lift paws");
                Check(actor.transform.localScale==rootScale,"Animal "+id+" grip visuals never scale its physics root");
                if(id==1001){lab.Demo("carry-durian");EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=actor.EntityId,Kind=23,Duration=.5f});yield return new WaitForEndOfFrame();Check(!props.CarryHoldPaws.gameObject.activeSelf,"Panda bowling pose hides the grip paws");}
            }
            lab.SetSpecies(1001);lab.Demo("durian-head");yield return new WaitForEndOfFrame();
            var panda=lab.Subject;var pinned=FindFirstObjectByType<DurianItem>();
            Check(pinned&&pinned.PinnedTo==panda&&Vector3.Distance(pinned.transform.position,Paper(panda).ComedyHeadPosition)<.32f*panda.VisualRig.TotalVisualScale,"Pinned fruit stays close to the scaled crown with its original two-hit logic");
            yield return new WaitForSeconds(.5f);Capture("01-compact-head-durian.png");Destroy(pinned.gameObject);
            lab.Demo("normal");yield return new WaitForSeconds(.2f);lab.SetPreviewSpeed(.5f);lab.Demo("chair-slam");
            panda=lab.Subject;var paper=Paper(panda);var weapon=((ThrowableItemBase)panda.HeldItem).GetComponent<PaperWeaponOrbit>();
            Check(weapon.IsVerticalChairSwing,"The laboratory chair button makes the selected actor swing");
            paper.EvaluateChairBodyPose(weapon,weapon.WindupDuration,out var stretch,out float hop,out float lean);
            Check(stretch.y>=1.36f&&stretch.y<=1.4f&&stretch.x<.9f&&Mathf.Abs(hop-.2f)<.001f&&Mathf.Abs(lean+14)<.001f,"Windup reaches 1.38 stretch, narrow waist, 0.20 hop and -14 degree lean");
            float impactAge=weapon.WindupDuration+weapon.SweepDuration;
            paper.EvaluateChairBodyPose(weapon,impactAge,out var squash,out hop,out lean);
            Check(squash.y>=.62f&&squash.y<=.66f&&Mathf.Abs(squash.x-1.35f)<.001f&&Mathf.Abs(hop)<.0001f&&Mathf.Abs(lean-22)<.001f,"Slam reaches 0.64 height, 1.35 width, ground contact and +22 degree lean: "+squash+" hop="+hop+" lean="+lean);
            paper.EvaluateChairBodyPose(weapon,impactAge+weapon.ReturnDuration,out var rest,out hop,out lean);
            Check(rest==Vector3.one&&hop==0&&lean==0,"Return resolves exactly to the neutral pose");
            var chairMeshes=weapon.FoldedChairVisual.GetComponentsInChildren<MeshRenderer>();bool tall=false,flat=false;float deadline=Time.realtimeSinceStartup+5;
            while(weapon.IsVerticalChairSwing&&Time.realtimeSinceStartup<deadline)
            {
                yield return new WaitForEndOfFrame();
                var props=panda.ComedyProps;
                CheckShoulders(panda,"live swing");
                float lowest=float.PositiveInfinity;foreach(var mesh in chairMeshes)lowest=Mathf.Min(lowest,mesh.bounds.min.y);Check(lowest>=panda.VisualRig.VisualRoot.position.y-.04f,"The actual folded chair geometry stops on the ground during the vertical slam");
                Check(Vector3.Distance(props.CarryPawRight.position,weapon.GripPosition(1))<.002f,"Live slow-motion swing keeps the paw on its moving handle");
                if(paper.PoseRoot.localScale.y>1.32f&&!tall){tall=true;Capture("02-chair-windup.png");}
                if(paper.PoseRoot.localScale.y<.72f&&!flat){flat=true;Capture("03-chair-impact.png");}
            }
            Check(tall&&flat,"Rendered 0.5x playback visibly contains both the stretched windup and flattened impact");
            yield return new WaitForSeconds(.35f);
            Check(Mathf.Abs(paper.PoseRoot.localScale.y-1)<.03f,"Rendered actor returns smoothly to standing after the swing");
            var tick=(Action)Delegate.CreateDelegate(typeof(Action),panda.ComedyProps,typeof(AnimalComedyPropAttachComp).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance));
            for(int i=0;i<20;i++)tick();long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)tick();bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
            Check(bytes==0,"Warmed grip tracking allocates zero managed bytes over 500 updates");
            long poseBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)paper.EvaluateChairBodyPose(weapon,(i%100)*.002f,out rest,out hop,out lean);poseBytes=GC.GetAllocatedBytesForCurrentThread()-poseBytes;
            Check(poseBytes==0,"Shared chair body sampling allocates zero managed bytes");
            Check(Mathf.Abs(Time.timeScale-.5f)<.001f,"Only the existing laboratory slow-motion control owns the global clock");
            lab.SetPreviewSpeed(1);lab.Demo("normal");
            // Snapshot-only binding exercises remote hands without equipping an authoritative item.
            var remote=ArenaFactory.CreateItem(2001,panda.transform.position);var remoteOrbit=remote.GetComponent<PaperWeaponOrbit>();
            remoteOrbit.ApplyRemotePresentation(panda,false);panda.ComedyProps.SetRemoteHeldItem(remote);yield return new WaitForEndOfFrame();
            Check(panda.HeldItem==null&&panda.ComedyProps.CarryHoldPaws.gameObject.activeSelf,"Remote holder presentation never mutates the authoritative carry component");
            EventBus.Instance.Publish(new AnimalAttackEvent{EntityId=panda.EntityId,IsWeapon=true,ComboIndex=1,AttackDirection=Vector3.forward});yield return new WaitForEndOfFrame();
            Check(remoteOrbit.IsVerticalChairSwing,"Remote reliable attack cues drive the same chair swing clock");
            remoteOrbit.ApplyRemotePresentation(null,false);panda.ComedyProps.SetRemoteHeldItem(null);yield return new WaitForEndOfFrame();
            Check(panda.ComedyProps.PawPose==EPawPose.Idle,"Remote release returns the permanent paws to idle");
            var rig=Paper(panda).LayeredRig;var aim=(Action<int,Vector3>)Delegate.CreateDelegate(typeof(Action<int,Vector3>),rig,typeof(LayeredPaperRig).GetMethod("AimArm",BindingFlags.NonPublic|BindingFlags.Instance));
            foreach(var target in new[]{new Vector3(-15,30,0),new Vector3(15,30,0),new Vector3(0,-10,0)}){aim(2,rig.Root.TransformPoint(target));aim(3,rig.Root.TransformPoint(target));CheckShoulders(panda,"far unreachable target");}
            lab.SetSpecies(1001);var lineup=ArenaWorld.Instance.Animals;var view=Camera.main.GetComponent<ArenaThirdPersonCamera>();view.AutoFindLocalPlayer=false;view.Target=lineup[2].transform;view.FreeOrbitThirdPerson.Distance=12.5f;
            for(int i=0;i<lineup.Count;i++){var actor=lineup[i];var point=new Vector3((i-2)*2.4f,actor.StandingHeight,0);actor.Body.position=point;actor.transform.position=point;actor.Body.linearVelocity=Vector3.zero;}
            view.SnapToTarget();yield return new WaitForSeconds(.12f);yield return new WaitForEndOfFrame();
            float pandaHeight=lineup[0].VisualRig.HeadTopPosition.y-lineup[0].VisualRig.VisualRoot.position.y;
            for(int i=1;i<lineup.Count;i++){float h=lineup[i].VisualRig.HeadTopPosition.y-lineup[i].VisualRig.VisualRoot.position.y;Check(pandaHeight>h*(lineup[i].AnimalConfigId==1005?1.2f:1.3f),"Same-depth lineup preserves panda size dominance over the current species silhouette "+lineup[i].AnimalConfigId+" (panda="+pandaHeight+", other="+h+")");}
            Capture("00-five-animal-scale-lineup.png");
        }
        private void Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);
            camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error)
        {ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"carry-grip-slam-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
