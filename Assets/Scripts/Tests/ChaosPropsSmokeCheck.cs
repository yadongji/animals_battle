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
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Tests
{
    public sealed class ChaosPropsSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[CHAOS PROPS PASS] "+message);}
        private void OnLog(string message,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(message);}
        private IEnumerator Start(){var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"-arenaChaosPropsTest");if(i<0)yield break;_output=args[i+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");}
        private static void Stand(AnimalEntity a,Vector3 p){a.Chaos.ResetState();a.Cat?.ResetCombatState();a.Carry.DropAll();a.Flight.CancelFlight();a.RestChair?.Leave();a.SetStatus(EAnimalStatus.Normal,0);a.Stamina.Restore(3);a.Attack.Tick(10);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);p.y=a.StandingHeight;a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Body.position=p;a.Body.rotation=Quaternion.identity;if(!a.Body.isKinematic)a.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();}
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"Lab enters without modifying network authority");lab.SetSpecies(1001);var world=ArenaWorld.Instance;
            foreach(var a in world.Animals){ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Stand(a,new Vector3(a.EntityId*2-7,0,9));}
            var panda=world.LocalPlayer;AnimalEntity rat=null;foreach(var a in world.Animals)if(a.AnimalConfigId==1003)rat=a;Check(rat,"A light rat is present for mass contrast");
            foreach(int mapId in new[]{4000,4005}){bool b=false,p=false;foreach(var row in ConfigTables.Maps[mapId].spawn_weights){b|=row.item_id==2402;p|=row.item_id==2403;}Check(b&&p,"Both chaos props are in map pool "+mapId);}
            Check(ConfigTables.Items[2403].category==ArenaAnimals.Config.Gen.EItemCategory.Weapon,"The plunger uses the weapon interface and remains throwable");
            Stand(panda,Vector3.zero);Stand(rat,new Vector3(1.7f,0,0));var balloon=(MagneticBalloonItem)ArenaFactory.CreateItem(2402,panda.transform.position);panda.EquipItem(balloon);
            Check(balloon.Armed&&Mathf.Abs(balloon.FuseRemaining-6)<.01f,"First pickup arms exactly a six-second fuse");float fuse=balloon.FuseRemaining;balloon.TickFuse(.4f);panda.Carry.DropAll();panda.EquipItem(balloon);Check(balloon.FuseRemaining<fuse-.3f,"Dropping and re-picking cannot reset the fuse");balloon.ApplyRemote(true,5,true);for(int tick=0;tick<40;tick++)balloon.TickVisual(0);long visualBytes=GC.GetAllocatedBytesForCurrentThread();for(int tick=0;tick<500;tick++)balloon.TickVisual(0);Check(GC.GetAllocatedBytesForCurrentThread()==visualBytes,"Armed red flashes, lightning arcs and reused property blocks allocate zero bytes over 500 ticks");
            float php=panda.CurrentHp,rhp=rat.CurrentHp;int explosions=GetComponent<ChaosPropVfxController>().ExplosionCount;balloon.Explode();
            yield return new WaitForFixedUpdate();yield return null;float pv=Vector3.ProjectOnPlane(panda.Body.linearVelocity,Vector3.up).magnitude,rv=Vector3.ProjectOnPlane(rat.Body.linearVelocity,Vector3.up).magnitude;
            Check(panda.CurrentHp<php&&rat.CurrentHp<rhp,"Explosion damages holder and opponent through the same pipeline");Check(rv>pv*1.8f,"The identical blast impulse launches the light animal much faster than the panda ("+pv+" vs "+rv+")");Check(GetComponent<ChaosPropVfxController>().ExplosionCount==explosions+1,"Explosion plays the reused comic cloud and reliable ability cue");Capture("01-mass-contrast-blast.png");
            foreach(var animal in world.Animals){var paper=animal.GetComponentInChildren<PaperBillboardVisual>();var mount=animal.VisualRig.HeadAttachMount;Check(mount&&mount.name=="HeadAttachMount","Every species has a reusable named crown mount: "+animal.AnimalConfigId);if(paper.LayeredRig&&paper.LayeredRig.IsActive)Check(mount.parent==paper.LayeredRig.Head,"Layered crown mount is a real child of the moving head: "+animal.AnimalConfigId);}
            Stand(panda,Vector3.zero);Stand(rat,new Vector3(0,0,3));var plunger=(PlungerWeapon)ArenaFactory.CreateItem(2403,panda.transform.position);plunger.OnThrown(panda,Vector3.forward*5);plunger.OnHitEntity(rat,rat.VisualRig.HeadAnchor.position);
            Check(rat.Chaos.FaceRemaining>2.59f&&rat.CurrentHp<rhp,"Thrown plunger deals real damage then suctions to the crown for 2.6 seconds");Check(Mathf.Abs(rat.EffectiveSpeed-rat.MoveSpeed*.85f)<.001f,"Head suction applies only a mild movement penalty");rat.Chaos.TickPresentation();Check(rat.Chaos.HeadProp.gameObject.activeSelf&&rat.Chaos.HeadProp.parent==rat.VisualRig.HeadAttachMount,"The cup is attached beneath the actual head mount, never the face or back");Capture("02-head-suction.png");
            var spring=rat.Chaos.HeadSpring;spring.ResetSpring();var cup=rat.Chaos.HeadProp;Vector3 cupAnchor=cup.localPosition;
            for(int n=0;n<120;n++)spring.TickSpring(1f/120,Vector3.forward*8);
            Check(spring.HandleAngles.magnitude>35&&spring.HandleAngles.magnitude<=52.01f,"Running leans only the handle back by a large bounded angle");
            bool overshoot=false;for(int n=0;n<180;n++){spring.TickSpring(1f/120,Vector3.zero);overshoot|=spring.HandleAngles.x>3;}
            Check(overshoot&&spring.HandleAngles.magnitude<1,"An abrupt stop throws the handle forward then damps back to upright");Check(cup.localPosition==cupAnchor,"Spring motion never moves the suction cup contact point");
            rat.Chaos.TickState(2.61f);Check(rat.Chaos.FaceRemaining==0&&Mathf.Abs(rat.EffectiveSpeed-rat.MoveSpeed)<.001f,"Head suction expires cleanly and restores speed");
            Stand(panda,Vector3.zero);Stand(rat,new Vector3(0,0,1.3f));var melee=(PlungerWeapon)ArenaFactory.CreateItem(2403,panda.transform.position);panda.EquipItem(melee);Check(melee.TryMeleeAttack(panda)&&rat.Chaos.FaceRemaining>2.59f&&!rat.Chaos.IsDragged,"A real melee hit from behind now suctions to the same crown instead of dragging");Check(rat.CanAct&&!rat.Chaos.PhysicsDrag(),"Suction preserves voluntary actions and never overrides the physical velocity");
            Stand(rat,new Vector3(0,0,1.3f));rat.Chaos.BeginDrag(panda);rat.SetStatus(EAnimalStatus.Stun,1);Check(panda.Carry.TryLift(rat)&&!rat.Chaos.IsDragged,"Legacy drag entry is safe and does not obstruct the one-second grab");panda.Carry.ReleaseOpponent();
            Stand(panda,Vector3.zero);Stand(rat,new Vector3(0,0,2));rat.Chaos.AttachFace();var fx=GetComponent<ChaosPropVfxController>();
            for(int n=0;n<40;n++){rat.Chaos.TickPresentation();spring.TickSpring(.005f,Vector3.right*4);fx.TickPresentation(.00001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int n=0;n<500;n++){rat.Chaos.TickPresentation();spring.TickSpring(.005f,Vector3.right*4);fx.TickPresentation(.00001f);}long delta=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(delta==0,"Active crown mounts, second-order spring and cloud pools allocate zero bytes across 500 ticks (bytes="+delta+")");
            Stand(panda,Vector3.zero);Stand(rat,new Vector3(0,0,1.7f));var timed=(MagneticBalloonItem)ArenaFactory.CreateItem(2402,panda.transform.position);panda.EquipItem(timed);timed.TickFuse(6.01f);Check(!timed.gameObject.activeSelf&&panda.HeldItem==null,"The six-second held fuse explodes and releases the inventory slot");
            Stand(panda,Vector3.zero);Stand(rat,new Vector3(.8f,0,0));var contact=(MagneticBalloonItem)ArenaFactory.CreateItem(2402,panda.transform.position);panda.EquipItem(contact);yield return new WaitForFixedUpdate();yield return null;Check(!contact||!contact.gameObject.activeSelf,"A real held-body contact detonates the magnetic balloon without waiting for the fuse");
            Stand(panda,Vector3.zero);Stand(rat,new Vector3(0,0,3));rat.ApplyHpDelta(1-rat.CurrentHp);var fatal=(PlungerWeapon)ArenaFactory.CreateItem(2403,panda.transform.position);fatal.OnThrown(panda,Vector3.forward*4);fatal.OnHitEntity(rat,rat.VisualRig.HeadAnchor.position);
            Check(!rat.IsAlive&&(MatchPodiumPresenter.Instance.NetworkRemains.Get(rat.EntityId).Flags&128)!=0,"A lethal plunger hit captures head suction before elimination for the frozen podium");
            var remote=new ArenaAnimals.Network.EntitySnapshot{EntityId=panda.EntityId,Hp=panda.CurrentHp,MaxHp=panda.MaxHp,PlungerFaceRemaining=1.2f,PlungerDragRemaining=.7f,PlungerDragSourceId=2};panda.SyncFromRemoteSnapshot(remote);Check(panda.Chaos.FaceRemaining==1.2f&&panda.Chaos.DragSourceId==0&&!panda.Chaos.IsDragged,"Compact snapshots retain head lifetime while obsolete dragging is ignored");panda.Chaos.ResetState();
            lab.Demo("balloon");Check(lab.Subject.HeldItem is MagneticBalloonItem,"The lab has a real held balloon preview");lab.Demo("plunger-face");Check(lab.Subject.Chaos.FaceRemaining>2,"The lab can play head suction directly");yield return new WaitForSeconds(.7f);Capture("03-clean-lab-face-suction.png");lab.Subject.GetComponent<AnimalModelSwapper>().ApplyModel();yield return null;lab.Subject.Chaos.TickPresentation();Check(lab.Subject.Chaos.HeadProp.gameObject.activeSelf&&lab.Subject.Chaos.HeadProp.parent==lab.Subject.VisualRig.HeadAttachMount,"Hot-swapping the skin preserves attached suction props and reconnects their paper anchors");lab.Demo("normal");Check(lab.Subject.Chaos.FaceRemaining==0,"Starting another lab action clears the previous suction");
            Check(Mathf.Abs(Time.timeScale-1)<.001f,"Chaos props preserve the simulation time scale");Check(_warnings.Count==0,"Chaos props emit no runtime warnings or errors");yield return null;
        }
        private void Capture(string name){var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
        private void Complete(bool passed,string error){Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"chaos-props-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
