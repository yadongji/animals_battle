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
    public sealed class RainbowPawsSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[RAINBOW PAWS PASS] "+message);}
        private void OnLog(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-arenaRainbowPawsTest");if(n<0)yield break;_output=args[n+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static PaperBillboardVisual Paper(AnimalEntity a)=>a.GetComponentInChildren<PaperBillboardVisual>();
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"The existing laboratory opens");GetComponent<ArenaPlayerInput>().enabled=false;Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;Application.targetFrameRate=240;QualitySettings.vSyncCount=0;
            var tuning=DurianComedyTuning.Current;Check(tuning.HeadPinOffset.Length==5&&tuning.HeadPinScale.Length==5&&tuning.MaximumHeadStay<=1.5f,"Five separate crown profiles and the 1.5 second ceiling are saved");
            for(int id=1001;id<=1005;id++)
            {
                lab.SetSpecies(id);lab.Demo("normal");var actor=lab.Subject;yield return new WaitForEndOfFrame();var props=actor.ComedyProps;
                Check(props.PawPose==EPawPose.Idle&&props.CarryHoldPaws.gameObject.activeSelf,"Animal "+id+" has two visible idle paws");
                Check(props.CarryHoldPaws.IsChildOf(actor.VisualRig.VisualRoot)&&props.CarryHoldPaws.GetComponentsInChildren<Collider>(true).Length==0,"Animal "+id+" paws live in the visual hierarchy without collision");
                lab.Demo("durian-head");var fruit=FindFirstObjectByType<DurianItem>();float started=Time.time;yield return new WaitForSeconds(.3f);
                Check(fruit&&fruit.PinnedTo==actor&&fruit.RemainingHits==1,"Animal "+id+" first hit remains pinned with one use left");
                Check(Mathf.Abs(fruit.VisualRoot.localScale.x-tuning.DurianVisualScale*tuning.GetHeadPinScale(id)*actor.VisualRig.TotalVisualScale)<.001f,"Animal "+id+" uses its own saved fruit scale");
                Check(actor.GetComponent<AnimalWorldPresentationSource>().HeadHudPosition.y>fruit.VisualTopY,"Animal "+id+" head fruit stays below its HP bar");Capture("head-fit-"+id+".png");
                actor.EquipItem(ArenaFactory.CreateItem(2201,actor.transform.position));var old=actor.HeldItem;
                while(Time.time-started<1.02f)yield return null;yield return new WaitForEndOfFrame();
                Check(fruit.PinnedTo==actor&&fruit.IsPulling&&props.PawPose==EPawPose.PullingDurian,"Animal "+id+" pulls with both paws during the 0.9 to 1.5 second effort beat");
                int audio=FindFirstObjectByType<ArenaCombatAudio>().DurianPopCount;
                while(fruit.PinnedTo&&Time.time-started<2)yield return null;yield return new WaitForEndOfFrame();
                Check(Time.time-started<1.65f&&ReferenceEquals(actor.HeldItem,fruit)&&!fruit.PinnedTo,"Animal "+id+" automatically pulls and holds the same fruit by 1.5 seconds");
                // This legacy fixture manually equips native bamboo. Report the intentional
                // hands-free rule change before dereferencing the now-empty old hand slot.
                Check(old!=null,"Legacy hand-swap fixture requires held native bamboo; preferred food now consumes without occupying the hand");
                Check(old!=actor.HeldItem&&!old.GameObject.GetComponent<ThrowableItemBase>().IsHeld,"Animal "+id+" drops its old held item before the automatic swap");
                old.OnDropped(actor.transform.position+Vector3.right*2.5f);
                Check(fruit.RemainingHits==1&&props.BandageRemaining>2&&props.ForeheadBandage.gameObject.activeSelf,"Animal "+id+" retains one fruit hit and a 2.5 second forehead plaster");
                Check(FindFirstObjectByType<ArenaCombatAudio>().DurianPopCount>audio&&ComedyStatusVfxController.Instance.LastSlot==EComedyVfxSlot.DurianPullPop,"Animal "+id+" pull emits the pop/spritz sound and cartoon red droplets");yield return new WaitForSeconds(.12f);yield return new WaitForEndOfFrame();
                Check(Vector3.Distance((props.CarryPawLeft.position+props.CarryPawRight.position)*.5f,fruit.VisualRoot.position)<.22f,"Animal "+id+" paws follow the moving fruit through the final upward pluck");Capture("pull-pop-"+id+".png");
                actor.SetStatus(EAnimalStatus.Normal,0);actor.Stamina.Restore(3);Check(actor.Carry.TryThrow(Vector3.forward),"Animal "+id+" may retaliate through the unchanged throw path");
                var target=ArenaWorld.Instance.Animals[1];target.ApplyHpDelta(10000);target.SetStatus(EAnimalStatus.Normal,0);fruit.OnHitEntity(target,target.VisualRig.HeadAnchor.position);
                Check(fruit.HasBurst&&fruit.RemainingHits==0,"Animal "+id+" still bursts on the second physical hit");
                yield return null;
            }
            lab.SetSpecies(1001);lab.Demo("durian-head");yield return new WaitForSeconds(.98f);var panda=lab.Subject;var pinned=FindFirstObjectByType<DurianItem>();
            Check(pinned&&pinned.CanPull(panda),"E remains available before automatic completion");panda.Consume(new PlayerInputCommand{EntityId=panda.EntityId,InteractPressed=true},.02f);
            Check(ReferenceEquals(panda.HeldItem,pinned)&&panda.ComedyProps.BandageRemaining>2,"A real E input immediately pulls and leaves the same bandage");
            yield return new WaitForSeconds(2.6f);Check(!panda.ComedyProps.ForeheadBandage.gameObject.activeSelf,"The plaster disappears cleanly after 2.5 seconds");
            var vfx=ComedyStatusVfxController.Instance;var catalog=ComedyVfxCatalog.Current;
            for(int variant=0;variant<3;variant++)
            {
                lab.Demo("normal");vfx.Clear();vfx.Play(panda,EComedyVfxSlot.StinkStun,variant);yield return new WaitForSeconds(.18f);
                RainbowVomitVisual active=null;foreach(var r in vfx.GetComponentsInChildren<RainbowVomitVisual>())if(r.IsVisible){active=r;break;}
                Check(active&&active.BandCount==7,"Rainbow candidate "+variant+" renders seven real moving mesh ribbons");
                var colors=active.GetComponent<MeshFilter>().sharedMesh.colors32;var unique=new HashSet<Color32>(colors);Check(unique.Count==7,"Rainbow candidate "+variant+" contains seven distinct saturated vertex colours");
                Check(Paper(panda).IsRetchPerforming&&Paper(panda).FaceLayer.CurrentExpression==EFaceExpression.Retch,"Rainbow candidate "+variant+" preserves the bowed green retching performance");Capture("rainbow-"+variant+".png");
                for(int i=0;i<20;i++)vfx.TickEffects(.0001f);long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)vfx.TickEffects(.0001f);bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
                Check(bytes==0,"Rainbow candidate "+variant+" mesh, particles and reused property blocks allocate zero managed bytes in 500 warmed ticks");
            }
            lab.Demo("normal");yield return new WaitForEndOfFrame();var tick=(Action)Delegate.CreateDelegate(typeof(Action),panda.ComedyProps,typeof(AnimalComedyPropAttachComp).GetMethod("LateUpdate",BindingFlags.NonPublic|BindingFlags.Instance));
            for(int i=0;i<20;i++)tick();long pawsBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)tick();pawsBytes=GC.GetAllocatedBytesForCurrentThread()-pawsBytes;
            Check(pawsBytes==0,"Permanent idle paw tracking allocates zero bytes in 500 warmed ticks");Check(Mathf.Abs(Time.timeScale-1)<.001f,"All new animations preserve the global clock");
        }
        private void Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"rainbow-paws-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
