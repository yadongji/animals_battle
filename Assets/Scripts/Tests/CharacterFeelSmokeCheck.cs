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
    public sealed class CharacterFeelSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[CHARACTER FEEL PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int f=Array.IndexOf(args,"-arenaCharacterFeelTest");if(f<0)yield break;_output=args[f+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;File.WriteAllText(Path.Combine(_output,"character-feel-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Stand(AnimalEntity a,Vector3 p){AllStarCombatSmokeCheck.Stand(a,p);a.Cat?.ResetCombatState();a.Stains.ApplySnapshot(0,0);a.VisualRig.PaperVisual.ResetComedyPresentation();}
        private static Action Call(object instance,string name)=>(Action)Delegate.CreateDelegate(typeof(Action),instance,instance.GetType().GetMethod(name,BindingFlags.NonPublic|BindingFlags.Instance));
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Stand(a,new Vector3(-9+a.EntityId*3,0,8));}world.ClearInputs();world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;world.enabled=false;
            var rooster=world.Animals.Find(a=>a.AnimalConfigId==1005);var squirrel=world.Animals.Find(a=>a.AnimalConfigId==1003);var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);var panda=world.Animals[0];var dog=world.Animals.Find(a=>a.AnimalConfigId==1002);
            Stand(rooster,Vector3.zero);var ball=BasketballWeapon.Create(rooster,rooster.transform.position);rooster.EquipItem(ball);rooster.Carry.Tick(0);
            var paper=rooster.VisualRig.PaperVisual;var rig=paper.LayeredRig;var paws=Call(rooster.ComedyProps,"TickCarryPaws");paws();ball.TickHeldPresentation(.016f,0);rig.TickRig(.016f);
            float ground=rooster.transform.position.y-rooster.StandingHeight,size=rooster.VisualRig.TotalVisualScale;
            Check(ball.IsHeld&&rooster.ComedyProps.PawPose==EPawPose.Idle,"Basketball bypasses the overhead two-paw held-item pose");
            Check(Vector3.Distance(rooster.Carry.ItemHoldPosition,BasketballWeapon.WaistPosition(rooster))<.001f&&Mathf.Abs(ball.BallVisual.position.y-ground-AllStarCombatTuning.Current.BallWaistHeight*size)<.012f,"Idle ball and carry launch anchor stay at the right waist height");
            Check(ball.BallVisual.position.y<rig.Head.position.y+.08f,"Idle ball stays below the head and never moves to the crown");
            Check(Vector3.Distance(rig.ArmShoulderWorldPosition(true),rig.ArmRestShoulderWorldPosition(true))<.001f,"Right ball-holding shoulder stays welded to the torso");
            float min=100,max=-100,minScale=1,minArm=1000,maxArm=-1000;int sounds=ArenaCombatAudio.Current.DribblePlayCount;rooster.Body.linearVelocity=Vector3.right*2;
            for(int i=0;i<=240;i++){ball.TickHeldPresentation(1f/120,i/120.0);paws();rig.TickRig(1f/120);float h=ball.BallVisual.position.y-ground;min=Mathf.Min(min,h);max=Mathf.Max(max,h);minScale=Mathf.Min(minScale,ball.BallVisual.localScale.y);float arm=Mathf.DeltaAngle(0,rig.ArmR.localEulerAngles.z);minArm=Mathf.Min(minArm,arm);maxArm=Mathf.Max(maxArm,arm);}
            Check(ball.IsDribbling&&min<.29f&&min>.19f&&max>.65f&&max<.83f,"Moving ball travels between floor contact and the right palm instead of bobbing overhead");
            Check(minScale<.48f&&ball.DribbleBounces>=6&&ball.DribbleBounces<=7&&ArenaCombatAudio.Current.DribblePlayCount>sounds,"Each 3.2-Hz floor contact squashes the cached ball and uses the quiet pooled bounce sound");
            Check(maxArm-minArm>15&&Vector3.Distance(rig.ArmShoulderWorldPosition(true),rig.ArmRestShoulderWorldPosition(true))<.001f,"Right paw follows the ball up and down while its shoulder stays fixed");
            for(int i=0;i<50;i++){ball.TickHeldPresentation(.001f,2+i*.001);paws();rig.TickRig(.001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){ball.TickHeldPresentation(.001f,2.1+i*.001);paws();rig.TickRig(.001f);}Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Warmed ball, right-paw and rig loops allocate zero bytes over 500 moving ticks");
            rooster.Body.linearVelocity=Vector3.zero;ball.TickHeldPresentation(.016f,3);Check(!ball.IsDribbling&&Mathf.Abs(ball.BallVisual.position.y-ground-.56f*size)<.012f,"Stopping restores the stable waist hold");
            Stand(rooster,new Vector3(8,0,8));Stand(squirrel,Vector3.zero);var sqPaper=squirrel.VisualRig.PaperVisual;var sqLate=Call(sqPaper,"LateUpdate");var phaseField=typeof(PaperBillboardVisual).GetField("_walkPhase",BindingFlags.NonPublic|BindingFlags.Instance);squirrel.Body.useGravity=false;squirrel.Body.linearVelocity=Vector3.right*squirrel.MoveSpeed;
            for(int i=0;i<70;i++)sqLate();typeof(PaperBillboardVisual).GetField("_walkBlend",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(sqPaper,1f);float rate=sqPaper.BounceFreq*AnimalComedyMotionTuning.Current.Find(1003).Frequency;float hz=rate*.42f*2;int peaks=0;float prev=0,top=0;bool rising=false;
            for(int i=0;i<=240;i++){phaseField.SetValue(sqPaper,i/120f*rate*Mathf.PI*2);sqLate();float h=sqPaper.CurrentHop;top=Mathf.Max(top,h);if(h-prev>.00001f)rising=true;else if(prev-h>.00001f&&rising){peaks++;rising=false;}prev=h;sqPaper.LayeredRig.TickRig(.001f);}
            Check(hz>=3&&hz<=3.5f&&peaks>=6&&peaks<=7,"Actual squirrel pose samples produce 3–3.5 soft hops per second at full walking speed: Hz="+hz+", peaks="+peaks+", max="+top+", grounded="+squirrel.Movement.IsGrounded);
            Check(top>.17f&&top<.205f,"Squirrel hops peak near .19m rather than the old .30m");
            Check(Vector3.Distance(sqPaper.LayeredRig.ArmShoulderWorldPosition(false),sqPaper.LayeredRig.ArmRestShoulderWorldPosition(false))<.001f,"Slower squirrel gait retains the fixed shoulder/torso attachment");
            Stand(squirrel,new Vector3(8,0,-8));Stand(cat,Vector3.zero);Stand(panda,Vector3.forward*1.7f);Stand(dog,Vector3.back*1.85f);panda.ApplyHpDelta(10000);CatCombatTuning.Current.EnableInstinctSlaps=true;cat.Attack.Tick(10);float hp=panda.CurrentHp,dogHp=dog.CurrentHp;
            for(int i=0;i<3;i++){cat.Attack.Tick(.12f);cat.Cat.Tick(.12f);Check((panda.Stains.StainMask&(16<<(i)))!=0,"Automatic empty-paw slap adds the next face/body scratch group: "+(i+1));Check(panda.Body.linearVelocity.sqrMagnitude<.00001f,"Cat slap has zero horizontal and vertical knockback, including combo "+(i+1));}
            Check(panda.CurrentHp<hp&&dog.CurrentHp==dogHp&&cat.Cat.IsOverloaded&&cat.Cat.OverloadRemaining>1.7f,"Nearest-target automatic three-slap combo deals damage, then enters the existing 1.8-second overload");
            float spent=panda.CurrentHp;cat.Attack.Tick(.2f);cat.Cat.Tick(.2f);Check(panda.CurrentHp==spent,"Overloaded cat cannot continue automatic slaps");CatCombatTuning.Current.EnableInstinctSlaps=false;
            panda.Stains.TickPresentation(0);Check(panda.Stains.StainLayer(16).gameObject.activeSelf&&panda.Stains.StainLayer(20).gameObject.activeSelf&&panda.Stains.StainLayer(24).gameObject.activeSelf,"Left cheek, right cheek and chest scratches all have active cached layers");
            for(int mark=28;mark<=31;mark++)panda.Stains.AddMark(mark);Check(panda.Stains.StainMask==127&&panda.Stains.ColourCount==3,"All three scratch bits coexist with the unchanged four original paint/cross bits");
            panda.Stains.ApplySnapshot(255,0);Check(panda.Stains.StainMask==127,"Snapshot application preserves all seven supported bits and masks unrelated bits");
            for(int i=0;i<50;i++)panda.Stains.TickPresentation(.001f);bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)panda.Stains.TickPresentation(.001f);Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"All seven live stencil stains allocate zero bytes over 500 warmed presentation ticks");
            yield return CheckFrozenStencil(panda);
            panda.Stains.AddMark(32);Check(panda.Stains.StainMask==0&&panda.Stains.EraseRemaining==3,"The existing eraser clears scratches, paint and red cross together");
            Stand(cat,Vector3.zero);Stand(panda,Vector3.forward*1.7f);panda.ApplyHpDelta(1-panda.CurrentHp);cat.Attack.Tick(10);Check(cat.Attack.TryAttack()&&!panda.IsAlive,"Manual empty-paw input remains compatible and can land a lethal scratch");Check(MatchPodiumPresenter.Instance.GetRemains(panda.EntityId).StainMask==16,"Lethal scratch is committed before the podium captures eliminated remains");
            Stand(cat,Vector3.zero);Stand(dog,new Vector3(0,3.8f,1.7f));dog.transform.position+=Vector3.up*3.8f;dog.Body.position=dog.transform.position;cat.Attack.Tick(10);CatCombatTuning.Current.EnableInstinctSlaps=true;cat.Cat.Tick(.01f);Check(cat.Attack.RemainingCooldown<=0,"Automatic slaps ignore enemies outside the vertical tolerance");
            for(int i=0;i<50;i++)cat.Cat.Tick(0);bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)cat.Cat.Tick(0);Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Ready automatic slap scan with rejected targets allocates zero bytes over 500 warmed ticks");
            Check(_warnings.Count==0&&Time.timeScale==1,"Character feel checks preserve global time and produce zero runtime warnings");
        }
        private IEnumerator CheckFrozenStencil(AnimalEntity actor)
        {
            int savedMask=actor.Stains.StainMask;Stand(actor,new Vector3(0,0,5));actor.Stains.ApplySnapshot(savedMask,0);var rig=actor.VisualRig.PaperVisual.LayeredRig;rig.TickRig(.001f);var root=new GameObject("FrozenScratchProbe");root.transform.position=Vector3.right*40;rig.CreateFrozenCopy(root.transform,Color.white,0,EFaceExpression.Normal,0);
            var node=new GameObject("ScratchProbeCamera");var cam=node.AddComponent<Camera>();cam.transform.position=root.transform.position+new Vector3(0,.9f,-6);cam.transform.rotation=Quaternion.identity;cam.orthographic=true;cam.orthographicSize=1.25f;cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.clear;cam.cullingMask=1<<31;
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=31;
            var rt=RenderTexture.GetTemporary(256,256,24,RenderTextureFormat.ARGB32);cam.targetTexture=rt;var active=RenderTexture.active;var tex=new Texture2D(256,256,TextureFormat.RGBA32,false);
            cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,256,256),0,0);tex.Apply();var before=tex.GetPixels32();
            PaperStainOverlayComp.CreateFrozen(root.transform,112,null,null,1,1);int layers=0;foreach(var t in root.GetComponentsInChildren<Transform>(true)){t.gameObject.layer=31;if(t.name.StartsWith("PreservedCatScratch_",StringComparison.Ordinal))layers++;}Check(layers==6,"Frozen podium copy retains both sides of all three scratch groups");
            cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,256,256),0,0);tex.Apply();var after=tex.GetPixels32();int escaped=0,changed=0;for(int i=0;i<after.Length;i++){if(before[i].a==0&&after[i].a>0)escaped++;if(before[i].r!=after[i].r||before[i].g!=after[i].g||before[i].b!=after[i].b)changed++;}
            Check(changed>80&&escaped==0,"GPU-rendered scratch pixels stay strictly within the frozen animal silhouette");File.WriteAllBytes(Path.Combine(_output,"scratch-frozen.png"),tex.EncodeToPNG());cam.targetTexture=null;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Destroy(tex);Destroy(node);Destroy(root);yield return null;
        }
    }
}
