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
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Tests
{
    public sealed class DurianChairSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool pass,string text){if(!pass)throw new Exception(text);_checks.Add(text);Debug.Log("[DURIAN CHAIR PASS] "+text);}
        private void OnLog(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaDurianChairTest");if(flag<0)yield break;_output=args[flag+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static void Stand(AnimalEntity a,Vector3 point)
        {a.Cat?.CancelBury();a.Carry.DropAll();a.Flight.CancelFlight();a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.SpecialGauge=0;point.y=a.StandingHeight;a.Body.position=point;a.transform.SetPositionAndRotation(point,Quaternion.identity);if(!a.Body.isKinematic)a.Body.linearVelocity=Vector3.zero;Physics.SyncTransforms();}
        private static void Park(){foreach(var a in ArenaWorld.Instance.Animals){ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Stand(a,new Vector3(-10+a.EntityId*3,0,-8));}}
        private static DurianItem Fruit(AnimalEntity from,AnimalEntity to)
        {var f=(DurianItem)ArenaFactory.CreateItem(2102,to.transform.position-Vector3.forward*2);f.OnThrown(from,Vector3.forward*8);f.OnHitEntity(to,to.VisualRig.HeadAnchor.position);return f;}
        private static void ClearZones(){foreach(var z in FindObjectsByType<SmellZone>(FindObjectsSortMode.None)){z.gameObject.SetActive(false);Destroy(z.gameObject);}}
        private void CheckBumpAnimation(AnimalEntity actor)
        {
            var props=actor.ComedyProps;float scale=actor.VisualRig.TotalVisualScale;
            props.SetBrokenChairRemaining(1.5f);props.TickPresentation(0);
            var bump=props.CartoonBump;var swelling=bump.Find("RosySwelling");
            Check((swelling.localScale-new Vector3(.21f,.26f,.20f)).sqrMagnitude<.000001f,"The rosy swelling uses the restrained 0.21 by 0.26 by 0.20 silhouette");
            Check(Mathf.Abs(swelling.localPosition.y-swelling.localScale.y*.5f)<.0001f,"The swelling grows from a bottom pivot touching the scalp");
            Check((bump.localScale/scale-new Vector3(.35f,.05f,.35f)).sqrMagnitude<.000001f,"A new bonk begins with a nearly flat bump pressed against the scalp");
            var stars=new Transform[3];for(int i=0;i<3;i++)
            {
                stars[i]=bump.Find("BumpStar_"+i);var paper=stars[i].GetComponent<PaperStandeeRenderer>();
                Check(paper&&Mathf.Abs(paper.Width-.13f)<.0001f&&stars[i].localScale==Vector3.zero,"Gold star "+i+" is a prebuilt 0.13m sticker hidden during the first 0.15 seconds");
            }
            Check(!bump.Find("BumpStar_3"),"The swelling has exactly three orbiting stars");
            props.TickPresentation(.14f);Check(stars[0].localScale==Vector3.zero&&bump.localScale.y/scale<.4f,"Before the 0.15-second beat the stars stay hidden and the bump is still slowly growing rather than popping full-sized");
            float earlyHeight=bump.localScale.y;props.TickPresentation(.11f);
            Check(bump.localScale.y>earlyHeight&&bump.localScale.y<scale&&stars[0].localScale.x>.99f,"The bump visibly inflates while all three stars pop out after the delay");
            props.TickPresentation(.23f);Check((bump.localScale/scale-Vector3.one).sqrMagnitude<.000001f,"At 0.48 seconds the bump reaches its restrained completed size");
            for(int i=0;i<3;i++)
            {
                var p=stars[i].localPosition;Check(Mathf.Abs(p.x*p.x/(.25f*.25f)+p.z*p.z/(.135f*.135f)-1)<.001f&&Mathf.Abs((p.y-.26f)-p.z*(.066f/.135f))<.0001f,"Star "+i+" follows the same tilted three-dimensional ellipse");
            }
            Check((stars[0].localPosition+stars[1].localPosition+stars[2].localPosition-new Vector3(0,.78f,0)).sqrMagnitude<.000001f,"Three stars stay evenly spaced by 120 degrees around the bump");
            props.TickPresentation(.32f);Check(bump.localScale.x/scale>=.94f&&bump.localScale.x/scale<=1.06f,"The held bump pulses only within six percent of its completed size");
            // Simulate a late/repeated network snapshot: remaining time must not restart the growth.
            props.SetBrokenChairRemaining(.7f);props.TickPresentation(0);Check(bump.localScale.y/scale>.93f,"A refreshed remaining-time snapshot preserves elapsed inflation instead of restarting it");
            props.TickPresentation(.6f);Check(bump.localScale.y/scale>.45f&&bump.localScale.y/scale<.56f,"The last 0.20 seconds smoothly shrink the bump and its child stars away");
            props.TickPresentation(.11f);Check(!bump.gameObject.activeSelf&&!props.BrokenChairFrame.gameObject.activeSelf,"The shared 1.5-second deadline hides every reusable bonk prop");
        }
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab&&lab.EnterLab(),"The existing isolated comedy lab starts");
            Check(ConfigTables.Items[2001].durability==3&&ConfigTables.Items[2102].durability==2,"Generated C# item config has three chair uses and two durian body hits");
            Check(Mathf.Abs(DurianComedyTuning.Current.BrokenChairDuration-1.5f)<.001f,"The chair collar, bump, hands and face share the configured 1.5-second window");
            CheckBumpAnimation(lab.Subject);
            for(int species=1001;species<=1005;species++)
            {
                lab.SetSpecies(species);Park();var subject=lab.Subject;Stand(subject,Vector3.zero);var paper=subject.GetComponentInChildren<PaperBillboardVisual>();var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();camera.ReadPlayerCameraInput=false;camera.FreeOrbitThirdPerson.Distance=5;camera.SnapToTarget();
                for(int flat=0;flat<2;flat++)
                {
                    subject.SetStatus(flat==0?EAnimalStatus.Normal:EAnimalStatus.Crushed,flat==0?0:3);subject.ComedyProps.SetBrokenChairRemaining(1.5f);yield return new WaitForSeconds(.06f);yield return new WaitForEndOfFrame();
                    var frame=subject.ComedyProps.BrokenChairFrame;var neck=paper.LayeredRig&&paper.LayeredRig.IsActive?paper.LayeredRig.Head.position+Vector3.up*.04f:paper.PoseRoot.TransformPoint(Vector3.up*paper.Height*.56f);
                    Check((frame.position-neck).sqrMagnitude<.0001f,"Species "+species+" collar follows the actual neck joint, including biscuit pose "+flat);
                    var relative=Quaternion.Inverse(paper.FacingRoot.rotation)*frame.rotation;Check(Mathf.Abs(Mathf.DeltaAngle(0,relative.eulerAngles.x)-14)<.01f&&Mathf.Abs(frame.localScale.x-subject.VisualRig.TotalVisualScale*1.06f)<.001f,"Species "+species+" uses the tightened collar and shared fourteen-degree forward tilt "+flat);
                    var vertices=frame.Find("JaggedOrangeWoodCollar").GetComponent<MeshFilter>().sharedMesh.vertices;Check(Mathf.Abs(vertices[16].x-.36f*1.13f)<.0001f&&Mathf.Abs(vertices[20].z-.24f*1.13f)<.0001f,"The jagged neck opening retains the tightened X/Z radii for species "+species+" pose "+flat);
                    yield return Capture("neck-fit-"+species+"-"+flat+".png");subject.ComedyProps.SetBrokenChairRemaining(0);
                }
            }
            lab.SetSpecies(1001);
            Park();var formActor=lab.Subject;Stand(formActor,Vector3.zero);var formChair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,new Vector3(2,.2f,0));var form=formChair.GetComponent<PaperWeaponOrbit>();var formCollider=formChair.GetComponent<BoxCollider>();var formMass=formChair.Body.mass;var formSize=formCollider.size;yield return new WaitForEndOfFrame();
            Check(form.ChairForm==EChairVisualForm.StandingOpen&&form.OpenChairVisual.gameObject.activeSelf&&!form.FoldedChairVisual.gameObject.activeSelf,"An idle ground chair displays its unfolded orange seat and backrest");
            for(int i=0;i<4;i++)Check(form.OpenChairVisual.Find("OpenMetalLeg_"+i),"The standing chair has independent splayed metal support "+i);yield return Capture("00a-chair-standing-open.png");
            formActor.EquipItem(formChair);yield return new WaitForEndOfFrame();Check(form.ChairForm==EChairVisualForm.FoldedBoard&&form.FoldedChairVisual.gameObject.activeSelf&&!form.OpenChairVisual.gameObject.activeSelf,"Picking up the same chair switches to the thin folded board without changing its physics");yield return Capture("00b-chair-folded-held.png");
            for(int i=0;i<20;i++)form.TickPresentation(.001f);long formBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++)form.TickPresentation(.001f);formBytes=GC.GetAllocatedBytesForCurrentThread()-formBytes;Check(formBytes==0,"Prewarmed held-chair state, grip orbit and visual updates allocate zero bytes");
            formActor.Carry.ReleaseItem();formChair.OnThrown(formActor,Vector3.forward*4);yield return new WaitForEndOfFrame();Check(formChair.IsFlying&&form.ChairForm==EChairVisualForm.FoldedBoard,"The real flying chair keeps its folded board form");formChair.OnDropped(new Vector3(3,.2f,0));yield return new WaitForEndOfFrame();Check(form.ChairForm==EChairVisualForm.StandingOpen&&formChair.Body.mass==formMass&&formCollider.size==formSize,"Dropping or landing restores the open form and preserves the original Rigidbody and BoxCollider");Destroy(formChair.gameObject);
            Check(ComedyVfxCatalog.Current.Find(EComedyVfxSlot.DurianStinkCloud).Candidates.Count==3,"The new ground cloud slot has three persistent A/B/C candidates");
            for(int species=1001;species<=1005;species++)
            {
                lab.SetSpecies(species);Park();var animal=lab.Subject;var from=ArenaWorld.Instance.Animals[1];Stand(animal,Vector3.zero);float hp=animal.CurrentHp;var fruit=Fruit(from,animal);
                Check(Mathf.Abs(hp-animal.CurrentHp-fruit.Definition.base_damage)<.001f,"Physical durian applies full pipeline base damage to species "+species);
                Check(fruit.RemainingHits==1&&fruit.PinnedTo==animal&&fruit.Body.isKinematic&&!fruit.Body.useGravity,"First hit pins a single remaining-use durian to species "+species);
                Check(!fruit.CanPull(animal)&&!fruit.HasBurst&&FindObjectsByType<SmellZone>(FindObjectsSortMode.None).Length==0,"Species "+species+" cannot pull during the initial lock and does not explode on a body");
                Check(!fruit.GetComponent<PaperWeaponOrbit>()&&fruit.GetComponentInChildren<MeshRenderer>().enabled,"Species "+species+" sees the real 3D durian rather than a paper conversion");
                typeof(DurianItem).GetField("_pinAge",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(fruit,1.01f);animal.Consume(new PlayerInputCommand{EntityId=animal.EntityId,InteractPressed=true},.02f);Check(species==1004?!fruit.PinnedTo&&!fruit.IsHeld&&animal.HeldItem==null:ReferenceEquals(animal.HeldItem,fruit),"An unlocked head fruit is pulled by E; the no-item cat drops it instead of equipping, species "+species);animal.Carry.ReleaseItem();Destroy(fruit.gameObject);
            }
            lab.SetSpecies(1004);Park();var digging=lab.Subject;Stand(digging,Vector3.zero);var stuckFruit=Fruit(ArenaWorld.Instance.Animals[1],digging);yield return new WaitForSeconds(1.05f);
            Check(digging.Cat.IsBurying&&stuckFruit.CanPull(digging),"The one-second pull gate also opens for a cat still finishing its litter instinct");digging.Consume(new PlayerInputCommand{EntityId=digging.EntityId,InteractPressed=true},.02f);Check(!stuckFruit.PinnedTo&&!stuckFruit.IsHeld&&digging.HeldItem==null&&!digging.Cat.IsBurying,"E removes the cat head fruit to the ground without violating the cat hand-slot restriction");
            lab.SetSpecies(1001);Park();var world=ArenaWorld.Instance;var actor=lab.Subject;var other=world.Animals[1];Stand(actor,Vector3.zero);var durian=Fruit(other,actor);var original=durian.RuntimeId;
            actor.Consume(new PlayerInputCommand{EntityId=actor.EntityId,InteractPressed=true},.02f);Check(actor.HeldItem==null,"An actual E command cannot bypass the one-second head lock");
            yield return new WaitForSeconds(1.08f);Stand(other,new Vector3(8,0,-7));actor.Movement.ResetControl();actor.SetStatus(EAnimalStatus.Normal,0);actor.Stamina.Restore(3);
            Check(durian.UnlockRemaining==0&&durian.CanPull(actor),"The victim may pull after one second");actor.Consume(new PlayerInputCommand{EntityId=actor.EntityId,InteractPressed=true},.02f);
            Check(ReferenceEquals(actor.HeldItem,durian)&&!durian.PinnedTo&&durian.RemainingHits==1&&durian.RuntimeId==original,"E transfers the same original durian and preserves its remaining hit");
            actor.Stamina.Restore(3);Check(actor.Carry.TryThrow(Vector3.forward)&&durian.IsFlying,"A pulled durian uses the unchanged real ballistic throw path");Stand(other,new Vector3(0,0,5));float before=other.CurrentHp;durian.OnHitEntity(other,other.VisualRig.HeadAnchor.position);
            Check(durian.HasBurst&&durian.RemainingHits==0&&!durian.gameObject.activeSelf&&other.CurrentHp<before,"The second body hit hurts, explodes immediately and consumes the original durian");yield return null;
            Check(FindObjectsByType<SmellZone>(FindObjectsSortMode.None).Length==1,"A second-hit burst creates one ground cloud");yield return Capture("01-3d-durian-burst.png");ClearZones();
            Stand(actor,Vector3.zero);Stand(other,new Vector3(1.5f,0,0));durian=Fruit(other,actor);yield return new WaitForSeconds(1.06f);actor.Movement.ResetControl();other.Movement.ResetControl();other.SetStatus(EAnimalStatus.Normal,0);Stand(other,actor.transform.position+Vector3.right*1.1f);
            other.Consume(new PlayerInputCommand{EntityId=other.EntityId,InteractPressed=true},.02f);Check(ReferenceEquals(other.HeldItem,durian)&&!durian.PinnedTo,"A nearby empty-handed actor can pull and steal the unlocked fruit");other.Carry.ReleaseItem();Destroy(durian.gameObject);
            Stand(actor,Vector3.zero);durian=Fruit(other,actor);typeof(DurianItem).GetField("_pinAge",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(durian,1.49f);yield return new WaitForSeconds(.06f);
            Check(!durian.PinnedTo&&durian.Body.isKinematic&&ReferenceEquals(actor.HeldItem,durian),"The 1.5-second expiry automatically pulls the fruit into the victim hands");Destroy(durian.gameObject);
            Stand(actor,Vector3.zero);durian=Fruit(other,actor);var deathPoint=actor.transform.position;actor.ApplyHpDelta(-10000);Check(!durian.PinnedTo&&!durian.Body.isKinematic&&(durian.transform.position-deathPoint).sqrMagnitude<10,"Elimination drops the fruit at the arena death point before the rest bench can carry it away");Destroy(durian.gameObject);
            lab.SetSpecies(1001);Park();actor=lab.Subject;other=ArenaWorld.Instance.Animals[1];durian=(DurianItem)ArenaFactory.CreateItem(2102,new Vector3(4,4,3));durian.OnThrown(actor,Vector3.down*6);yield return new WaitForSeconds(.7f);
            Check(!durian&&FindObjectsByType<SmellZone>(FindObjectsSortMode.None).Length==1,"A real missed PhysX throw explodes on the floor even before its first body hit");
            var zone=FindFirstObjectByType<SmellZone>();var cloud=zone.GetComponent<DurianStinkCloudVisual>();Check(cloud&&cloud.RibbonCount==5&&zone.transform.Find("SplitRind")&&zone.transform.Find("GroundPulp"),"Ground burst has two rinds, gold pulp, curved translucent odour and steam");
            for(int i=0;i<20;i++)cloud.TickPresentation(.001f);long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++)cloud.TickPresentation(.001f);bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed curved cloud mesh updates allocate zero managed bytes across 250 calls");ClearZones();
            lab.SetSpecies(1003);Park();actor=lab.Subject;Stand(actor,Vector3.zero);actor.ApplyHpDelta(25-actor.CurrentHp);before=actor.CurrentHp;zone=SmellZone.Create(actor.transform.position,null);yield return new WaitForSeconds(.12f);
            Check(actor.CurrentHp==before+DurianComedyTuning.Current.RatGasHeal,"Rat ground-gas affinity heals six HP per actual tick without physical damage");ClearZones();
            lab.SetSpecies(1002);Park();actor=lab.Subject;Stand(actor,Vector3.zero);zone=SmellZone.Create(actor.transform.position,null);yield return new WaitForSeconds(.12f);
            Check(actor.Beetle.NoCooldownRemaining>1.5f&&!actor.Beetle.IsRebuilding,"Beetle cloud exposure grants a two-second no-cooldown window and clears rebuilding");
            Check(actor.Beetle.TryAbility()&&actor.Beetle.IsPouncing&&!actor.Beetle.Ball,"The compatibility gas bridge starts the dog pounce without creating old balls");Check(!actor.Beetle.TryAbility(),"The dog ability retains its cooldown during pounce");ClearZones();actor.Beetle.TickTimers(2.1f);Check(actor.Beetle.NoCooldownRemaining==0,"The temporary gas benefit expires without an infinite ability buff");
            lab.SetSpecies(1001);Park();actor=lab.Subject;Stand(actor,Vector3.zero);actor.SetStatus(EAnimalStatus.Sleep,3);before=actor.CurrentHp;zone=SmellZone.Create(actor.transform.position,null);yield return new WaitForSeconds(.12f);Check(!actor.HasStatus(EAnimalStatus.Sleep)&&actor.CurrentHp==before,"Panda gas exposure wakes sleep without poison damage");ClearZones();
            lab.SetSpecies(1005);Park();actor=lab.Subject;Stand(actor,Vector3.zero);before=actor.CurrentHp;zone=SmellZone.Create(actor.transform.position,null);yield return new WaitForSeconds(.12f);Check(actor.CurrentHp==before&&actor.Seagull.SmellBlockRemaining>0&&!actor.Seagull.TryAbility(),"Ground gas temporarily blocks gull takeoff and deals no damage");ClearZones();actor.Seagull.Tick(2.1f);Check(actor.Seagull.TryAbility(),"The gull can glide again after leaving the temporary smell block");actor.Seagull.Cancel();
            lab.SetSpecies(1003);Park();actor=lab.Subject;var target=ArenaWorld.Instance.Animals.Find(a=>a.AnimalConfigId==1001);Stand(actor,Vector3.zero);var chair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,actor.transform.position);actor.EquipItem(chair);
            for(int hit=1;hit<=3;hit++)
            {
                Stand(target,new Vector3(0,0,1.7f));if(hit==3)target.SetStatus(EAnimalStatus.Crushed,3);
                actor.Attack.Tick(10);actor.Stamina.Restore(3);Check(actor.Attack.TryAttack(),"Actual weapon input accepts chair hit "+hit);yield return new WaitForSeconds(.16f);
                Check(hit<3?chair&&chair.CurrentDurability==3-hit&&target.ComedyProps.BrokenChairRemaining==0:target.ComedyProps.BrokenChairRemaining>1.25f&&target.ComedyProps.BrokenChairRemaining<=1.5f,"Only the third successful chair impact creates a broken frame (hit "+hit+")");
                Check(hit<3?target.HasStatus(EAnimalStatus.Crushed):!target.HasStatus(EAnimalStatus.Crushed)&&target.HasStatus(EAnimalStatus.Stun),"Hits one and two flatten, while the last durability bonk clears an existing pancake and briefly stuns (hit "+hit+")");
            }
            Check(!chair&&actor.HeldItem==null&&!target.HasStatus(EAnimalStatus.Crushed)&&!target.CanAct,"The breaking hit consumes the chair and replaces flattening with a short stun");yield return null;
            Check(target.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>().CurrentFaceExpression==EFaceExpression.HeadacheSquint,"The upright broken-collar victim keeps the crying squint and head-hug expression");
            bool visualOnly=true;foreach(var c in target.ComedyProps.BrokenChairFrame.GetComponentsInChildren<Collider>(true))visualOnly&=!c.enabled;Check(visualOnly,"The open chair frame has no enabled collision and cannot trap a player");
            Check(target.ComedyProps.BrokenChairFrame.Find("JaggedOrangeWoodCollar")&&!target.ComedyProps.BrokenChairFrame.Find("DanglingLeg")&&!target.ComedyProps.BrokenChairFrame.Find("CrookedBackrest"),"The broken collar is an open jagged orange plank with no dangling legs or face-covering backrest");Check(target.ComedyProps.BrokenChairDebrisActive,"The final blow emits cached snapped metal rods to the sides");yield return Capture("02-broken-chair-upright.png");
            yield return new WaitForSeconds(.72f);Check(target.CanAct&&!target.HasStatus(EAnimalStatus.Crushed)&&target.ComedyProps.BrokenChairRemaining>0,"After the short stun the victim walks upright while still wearing the neck plank and hugging its head");yield return Capture("02b-bump-grown-three-stars.png");
            target.ComedyProps.TickPresentation(1.51f);Check(target.ComedyProps.BrokenChairRemaining==0&&!target.ComedyProps.BrokenChairFrame.gameObject.activeSelf&&!target.ComedyProps.CartoonBump.gameObject.activeSelf&&target.ComedyProps.PawPose!=EPawPose.HeadHug&&!target.ComedyProps.BrokenChairDebrisActive,"At 1.5 seconds the plank, bump, stars, head-hug pose and rod debris all return to their hidden reusable state");
            var oldNet=GameEntry.Instance.NetService;var prop=typeof(GameEntry).GetProperty("NetService");
            try
            {
                prop.SetValue(GameEntry.Instance,new LocalLoopbackNetService());var snapshot=new WorldSnapshot{Tick=901,Round=1,Phase=EMatchPhase.Combat,ArenaRadius=14,PhaseTimer=50,Entities=new List<EntitySnapshot>{new(){EntityId=1,AnimalConfigId=1002,Hp=60,MaxHp=70,Stamina=3,Rotation=Quaternion.identity},new(){EntityId=2,AnimalConfigId=1001,Position=Vector3.forward*4,Rotation=Quaternion.identity,Hp=100,MaxHp=140,Stamina=3,BrokenChairRemaining=1.2f}},Items=new List<ItemSnapshot>{new(){ItemRuntimeId=901,ItemConfigId=2102,Durability=1,PinnedToEntityId=2,HeadUnlockRemaining=.5f,HeldByEntityId=2,Rotation=Quaternion.identity}},SmellZones=new List<SmellZoneSnapshot>{new(){RuntimeId=44,Position=Vector3.right*5,Remaining=2}}};
                snapshot.BeetleBalls=new List<BeetleBallSnapshot>{new(){RuntimeId=77,Position=Vector3.right*3,Rotation=Quaternion.identity,Size=1.4f}};var replica=GameEntry.Instance.Replicator;replica.ApplySnapshotExternal(snapshot);var proxy=replica.GetProxy(2);bool pinned=false;foreach(var f in FindObjectsByType<DurianItem>(FindObjectsSortMode.None))pinned|=f.PinnedTo==proxy&&f.RemainingHits==1&&Mathf.Abs(f.UnlockRemaining-.5f)<.01f;
#if ENABLE_MIRROR
                using(var writer=Mirror.NetworkWriterPool.Get())
                {writer.Write(new HostWorldSnapshotMsg{Items=snapshot.Items.ToArray(),Entities=snapshot.Entities.ToArray(),SmellZones=snapshot.SmellZones.ToArray(),BeetleBalls=snapshot.BeetleBalls.ToArray()});using(var reader=Mirror.NetworkReaderPool.Get(writer.ToArraySegment())){var wire=reader.Read<HostWorldSnapshotMsg>();Check(wire.Items[0].PinnedToEntityId==2&&wire.Items[0].Durability==1&&wire.Entities[1].BrokenChairRemaining==1.2f&&wire.SmellZones[0].RuntimeId==44&&wire.BeetleBalls[0].RuntimeId==77,"Mirror's generated binary writer and reader round-trip every new comedy snapshot field");}}
#endif
                Check(replica.ReplicatedBallCount==1&&!replica.GetProxy(1).Beetle.Ball,"Client snapshots render rapid bowling balls without spawning local physical gameplay balls");Check(pinned&&proxy.ComedyProps.BrokenChairRemaining>1,"A late snapshot restores the client head durian, remaining hit and broken chair");Check(FindObjectsByType<SmellZone>(FindObjectsSortMode.None).Length>0,"Client snapshots reconstruct existing ground clouds without authoritative gas damage");
                var remote=snapshot.Entities[1];remote.Status=EAnimalStatus.Crushed;remote.BrokenChairRemaining=0;proxy.SyncFromRemoteSnapshot(remote);Check(proxy.HasStatus(EAnimalStatus.Crushed),"A client proxy initially renders the host's flattened victim");
                remote.Status=EAnimalStatus.Stun;remote.BrokenChairRemaining=1.4f;proxy.SyncFromRemoteSnapshot(remote);Check(proxy.HasStatus(EAnimalStatus.Stun)&&!proxy.HasStatus(EAnimalStatus.Crushed),"A final-chair stun snapshot removes previously cached client flattening without a protocol or Wrap change");
                replica.ClearAll();
            }
            finally{prop.SetValue(GameEntry.Instance,oldNet);}
            lab.SetSpecies(1001);lab.Demo("durian-head");yield return null;Check(FindFirstObjectByType<DurianItem>().PinnedTo==lab.Subject,"The head-durian laboratory button exercises the real attachment mechanic");yield return Capture("03-head-durian.png");lab.Compare(EComedyVfxSlot.DurianStinkCloud);yield return null;Check(FindObjectsByType<DurianStinkCloudVisual>(FindObjectsSortMode.None).Length==3,"The lab displays three ground-cloud candidates side by side");yield return Capture("04-cloud-abc.png");lab.SetSpecies(1002);lab.SetSpecies(1001);lab.Demo("broken-chair");Check(lab.Subject.ComedyProps.BrokenChairRemaining>1.4f,"The broken-chair lab button starts the shared 1.5-second attachment");yield return new WaitForSeconds(.1f);var labProps=lab.Subject.ComedyProps;labProps.TickPresentation(.001f);var labPaper=lab.Subject.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();Check(labProps.PawPose==EPawPose.HeadHug&&labPaper.CurrentFaceExpression==EFaceExpression.HeadacheSquint,"The active collar drives synchronized head-hug hands and the crying squint face: "+labProps.PawPose+" / "+labPaper.CurrentFaceExpression+" / "+labProps.BrokenChairRemaining);
            for(int i=0;i<20;i++)labProps.TickPresentation(.0001f);long rodBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++)labProps.TickPresentation(.0001f);rodBytes=GC.GetAllocatedBytesForCurrentThread()-rodBytes;Check(rodBytes==0,"The warmed live wood collar, swelling, stars, hug hands and flying rods allocate zero bytes");yield return new WaitForSeconds(1.5f);Check(labProps.PawPose!=EPawPose.HeadHug&&labPaper.CurrentFaceExpression!=EFaceExpression.HeadacheSquint&&!labProps.CartoonBump.gameObject.activeSelf&&!labProps.BrokenChairFrame.gameObject.activeSelf,"Real elapsed time clears the collar, bump and crying expression together without a forced gameplay status change");yield return Capture("05-chair-clean-expiry.png");lab.ExitLab();Check(Time.timeScale==1&&!ComedyLabController.IsActive,"Lab exit restores the normal match and global clock");Check(_warnings.Count==0,"The whole durian/chair run has no warnings or errors");
        }
        private IEnumerator Capture(string file)
        {
            var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);camera.targetTexture=rt;yield return new WaitForEndOfFrame();camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,file),image.EncodeToPNG());Destroy(image);camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"durian-chair-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
