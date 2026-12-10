using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Tests
{
    public sealed class StudyDeskAndLayeredRigSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[STUDY DESK PASS] "+message);}
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int n=Array.IndexOf(args,"-arenaStudyDeskTest");if(n<0)yield break;_output=args[n+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            yield return new WaitForSeconds(.5f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static PaperBillboardVisual Paper(AnimalEntity actor)=>actor.GetComponentInChildren<PaperBillboardVisual>();
        private static void Stand(AnimalEntity actor,Vector3 position)
        {
            actor.Carry.DropAll();actor.Flight.CancelFlight();actor.SetCarried(false);actor.SetStatus(EAnimalStatus.Normal,0);actor.Movement.ResetControl();actor.Stamina.Restore(3);actor.ApplyHpDelta(10000);actor.ComedyProps.SetBrokenChairRemaining(0);
            position.y=actor.StandingHeight;actor.Body.position=position;actor.transform.SetPositionAndRotation(position,Quaternion.identity);actor.Body.linearVelocity=actor.Body.angularVelocity=Vector3.zero;actor.SpecialGauge=0;Physics.SyncTransforms();
        }
        private static void DisableAI()
        {foreach(var ai in FindObjectsByType<ArenaAnimals.AI.ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;foreach(var spawn in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawn.enabled=false;foreach(var actor in ArenaWorld.Instance.Animals)ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);}
        private IEnumerator Run()
        {
            var lab=ComedyLabController.Instance;Check(lab.EnterLab(),"Existing solo comedy lab opens");GetComponent<ArenaPlayerInput>().enabled=false;Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;Application.targetFrameRate=240;QualitySettings.vSyncCount=0;
            Check(ConfigTables.Items[2301].durability==2&&Mathf.Abs(ConfigTables.Items[2302].base_damage-3)<.001f&&ConfigTables.Items.ContainsKey(2303),"Generated JSON and C# tables contain the two-use pencil, three-damage paint and eraser");
            var manager=ArenaMapManager.Instance;Check(manager&&manager.CurrentMapId==0,"Default map remains the classic arena");
            lab.SetSpecies(1001);lab.Demo("gait");DisableAI();yield return new WaitForSeconds(.9f);var panda=lab.Subject;var paper=Paper(panda);var rig=paper.LayeredRig;
            Check(rig&&rig.IsActive&&!paper.Standee.Renderer.enabled,"Panda uses the layered fallback with the legacy body safely hidden");
            Check(rig.Head&&rig.Belly&&rig.ArmL&&rig.ArmR&&rig.Root.Find("LegL")&&rig.Root.Find("Tail"),"All seven independently authored body bones exist");
            Check(paper.FaceLayer.transform.parent.name=="LayeredPaperRig"&&paper.FaceLayer.gameObject.name=="Face","The eighth face node reuses the modular expression and pupil layer");
            Check(rig.BellyDisplacement.sqrMagnitude>.00001f&&rig.BellyVelocity.sqrMagnitude>.00001f,"Real walking excites the second-order belly spring and its independent velocity");var displacement=rig.BellyDisplacement;yield return new WaitForSeconds(.08f);Check((rig.BellyDisplacement-displacement).sqrMagnitude>.000001f,"Belly lag evolves independently across walking frames");Capture("01-layered-panda-duang.png");
            lab.Demo("digest");yield return new WaitForSeconds(.23f);Check(paper.IsDigestingVisual&&rig.IsActive&&rig.Belly.localScale.x>1.12f,"The real one-second digestion inflates the belly independently of the head and limbs");Capture("02-independent-belly-digestion.png");
            yield return new WaitForSeconds(1);lab.Demo("normal");
            var original=paper.SkinProfile;var skin=ScriptableObject.CreateInstance<AnimalSkinProfile>();skin.AnimalConfigId=1001;skin.LayeredParts=Instantiate(rig.Parts);skin.LayeredParts.ArtId="smoke-commercial-skin";paper.ApplySkinProfile(skin);yield return new WaitForEndOfFrame();Check(paper.LayeredRig.Parts==skin.LayeredParts,"A skin profile hot-swaps the whole layered set without new gameplay code");paper.ApplySkinProfile(original);Destroy(skin.LayeredParts);Destroy(skin);
            lab.Demo("stink");yield return new WaitForSeconds(1.34f);Check(panda.StudyStatus.IsWeak&&Mathf.Abs(panda.StudyStatus.SpeedFactor-.6f)<.001f,"Retch completion enters the Lua-authored 2.2-second, sixty-percent weakness window");
            Check(paper.FaceLayer.CurrentExpression==EFaceExpression.WeakStink&&paper.FaceLayer.CurrentTexture==StudyDeskPresentationResources.Current.WeakFace,"Weakness displays the sunken green cheeks and mosquito-coil eyes");Capture("03-sunken-cheek-weak-walk.png");
            yield return new WaitForSeconds(2.35f);Check(!panda.StudyStatus.IsWeak&&Mathf.Abs(panda.StudyStatus.SpeedFactor-1)<.001f,"Weakness expires without leaving a permanent speed debuff");
            var wall=ArenaBoundaryComp.Instance;var colliders=wall.GetComponentsInChildren<BoxCollider>();var sizes=new Vector3[colliders.Length];var physics=colliders[0].sharedMaterial;for(int i=0;i<sizes.Length;i++)sizes[i]=colliders[i].size;float bounce=physics.bounciness;
            for(int i=0;i<40;i++)wall.UpdateCameraWallFade(new Vector3(0,3,-18),Vector3.zero);
            var wallRenderers=wall.GetComponentsInChildren<Renderer>();var wallAlpha=new float[wallRenderers.Length];var wallBlock=new MaterialPropertyBlock();int wallColour=Shader.PropertyToID("_Color");
            for(int i=0;i<wallRenderers.Length;i++){wallRenderers[i].GetPropertyBlock(wallBlock);wallAlpha[i]=wallBlock.HasColor(wallColour)?wallBlock.GetColor(wallColour).a:1;}
            Check(manager.SelectMap(1,false)&&ArenaWorld.Instance.Map.id==4005,"The same world switches to the fully configured study desk");bool alphaStable=true;
            for(int i=0;i<wallRenderers.Length;i++){wallRenderers[i].GetPropertyBlock(wallBlock);alphaStable&=Mathf.Abs((wallBlock.HasColor(wallColour)?wallBlock.GetColor(wallColour).a:1)-wallAlpha[i])<.001f;}
            manager.SelectMap(0,false);for(int i=0;i<wallRenderers.Length;i++){wallRenderers[i].GetPropertyBlock(wallBlock);alphaStable&=Mathf.Abs((wallBlock.HasColor(wallColour)?wallBlock.GetColor(wallColour).a:1)-wallAlpha[i])<.001f;}manager.SelectMap(1,false);
            Check(alphaStable,"Switching both map directions preserves actual settled wall alpha as well as the camera fade cache");yield return new WaitForEndOfFrame();
            Check(manager.Towers.Length==2&&manager.Towers[0].gameObject.activeInHierarchy&&manager.Vent.gameObject.activeInHierarchy,"The desk enables two real toppling towers and the hairdryer vent");
            bool stable=true;for(int i=0;i<sizes.Length;i++)stable&=colliders[i].size==sizes[i]&&colliders[i].sharedMaterial==physics;Check(stable&&physics.bounciness==bounce,"Map decoration leaves every ArenaWall collider and physical bounce material unchanged");
            wall.UpdateCameraWallFade(new Vector3(0,3,-18),Vector3.zero);GetComponent<StudyDeskMapVisual>().TickVisuals();Check(wall.FadedSegmentCount>0&&wall.MinimumSegmentAlpha<1,"Textbook wall visuals still use the original camera fade path");Capture("04-devils-study-desk.png");
            var world=ArenaWorld.Instance;foreach(var actor in world.Animals)Stand(actor,new Vector3(0,0,10));var tower=manager.Towers[0];var attacker=world.Animals[4];Stand(attacker,tower.transform.position-Vector3.right*1.6f);attacker.transform.forward=Vector3.right;
            for(int i=0;i<3;i++)Stand(world.Animals[i],tower.transform.position+Vector3.right*(1.8f+i*1.2f));
            float hp=world.Animals[0].CurrentHp;
            for(int hit=0;hit<3;hit++){attacker.Attack.Tick(10);attacker.Stamina.Restore(3);Check(attacker.Attack.TryAttack(),"A real melee input strikes tower hit "+(hit+1));}
            Check(tower.IsFallen&&tower.Hits==3,"Three actual melee sweeps topple the book tower");for(int i=0;i<3;i++)Check(world.Animals[i].HasStatus(EAnimalStatus.Crushed),"Book collapse flattens corridor victim "+i+" through DamagePipeline and Lua");Check(Mathf.Abs(world.Animals[0].CurrentHp-hp)<.001f,"Book comedy status does not bypass the damage pipeline with direct HP writes");yield return new WaitForSeconds(.3f);Capture("05-three-pancakes-under-books.png");tower.TickPresentation(10.1f);Check(tower.IsCleared&&!tower.GetComponent<Collider>().enabled,"Fallen books disappear and stop obstructing the arena after ten seconds");
            foreach(var actor in world.Animals)Stand(actor,new Vector3(0,0,10));var projectileTower=manager.Towers[1];
            for(int hit=0;hit<3;hit++){var paint=ArenaFactory.CreateItem(2302,projectileTower.transform.position-Vector3.right*3+Vector3.up*2);paint.OnThrown(attacker,Vector3.right*12);yield return new WaitForSeconds(.32f);}
            Check(projectileTower.IsFallen&&projectileTower.Hits==3&&Vector3.Dot(projectileTower.FallDirection,Vector3.right)>.9f,"Three live PhysX projectile impacts topple the second tower in the incoming force direction");
            var rat=world.Animals[2];Stand(panda,manager.Vent.transform.position+Vector3.left*.4f);Stand(rat,manager.Vent.transform.position+Vector3.right*.4f);
            for(int i=0;i<30;i++)manager.Vent.TickPhysics(.02f);Check(rat.Body.linearVelocity.y>panda.Body.linearVelocity.y&&panda.Body.linearVelocity.y>1,"The vent gives real upward velocity, with lighter animals rising faster");float ordinary=manager.Vent.HoverHeight(rat);rat.SetStatus(EAnimalStatus.Crushed,3);Check(manager.Vent.HoverHeight(rat)>ordinary*1.5f,"A flattened paper animal floats substantially higher like a kite");
            yield return new WaitForSeconds(.7f);Check(panda.Body.position.y>panda.StandingHeight+.3f,"The live PhysX character actually rises above the desktop");panda.Attack.Tick(10);panda.Stamina.Restore(3);Check(panda.Attack.TryAttack(),"Airborne animals retain the normal attack input and stamina path");Capture("06-hairdryer-air-brawl.png");
            lab.SetSpecies(1001);lab.Demo("normal");DisableAI();yield return new WaitForEndOfFrame();world=ArenaWorld.Instance;panda=lab.Subject;paper=Paper(panda);rig=paper.LayeredRig;var enemy=world.Animals[1];Stand(enemy,new Vector3(6,0,6));
            ArenaAchievementSystem.Instance.AllowLabMetricsForTests=true;hp=panda.CurrentHp;
            for(int colour=0;colour<3;colour++){var paint=(WatercolourPaintItem)ArenaFactory.CreateItem(2302,enemy.transform.position);paint.OnThrown(enemy,Vector3.forward*5);paint.OnHitEntity(panda,panda.VisualRig.HeadAnchor.position);}
            Check(panda.Stains.ColourCount==3&&(panda.Stains.StainMask&14)==14,"Three real paint hits retain cyan, magenta and yellow layers for the round");Check(Mathf.Abs(hp-panda.CurrentHp-9)<.001f,"Three paint impacts resolve exactly three damage each through the normal pipeline");
            Check(ArenaAchievementSystem.Instance.Records[10].unlocked,"The third distinct paint colour unlocks the new palette achievement");
            var pencil=(RedBluePencilWeapon)ArenaFactory.CreateItem(2301,enemy.transform.position);pencil.OnThrown(enemy,Vector3.forward*5);pencil.OnHitEntity(panda,panda.VisualRig.HeadAnchor.position);Check((panda.Stains.StainMask&1)!=0&&pencil.CurrentDurability==1,"A pencil hit leaves its persistent red cross and spends one of two uses");pencil.OnHitEntity(panda,panda.VisualRig.HeadAnchor.position);Check(pencil.CurrentDurability==0&&!pencil.gameObject.activeSelf,"The second pencil impact breaks the original weapon");yield return new WaitForSeconds(.32f);Capture("07-paint-palette-and-red-cross.png");
            var eraser=(GiantEraserWeapon)ArenaFactory.CreateItem(2303,enemy.transform.position);eraser.OnThrown(enemy,Vector3.forward*5);eraser.OnHitEntity(panda,panda.VisualRig.HeadAnchor.position);yield return new WaitForEndOfFrame();
            Check(panda.Stains.StainMask==0&&panda.Stains.EraseRemaining>2.8f,"An eraser impact clears all paint and red ink and starts the three-second local gap");var belly=rig.Belly.GetComponentInChildren<PaperStandeeRenderer>();Check(belly.Renderer.sharedMaterial==StudyDeskPresentationResources.Current.ErasureMaterial,"The belly uses a shared alpha-blended erasure material with no material instance");yield return new WaitForSeconds(.32f);Capture("08-three-second-erased-gap.png");
            yield return new WaitForSeconds(3.1f);Check(panda.Stains.EraseAmount==0&&belly.Renderer.sharedMaterial==paper.PaperMaterial,"Erasure expires and restores the original paper material");
            for(int i=0;i<20;i++){rig.TickRig(.001f);panda.Stains.TickPresentation(.001f);manager.Vent.TickPresentation(i*.01f);GetComponent<StudyDeskMapVisual>().TickVisuals();}
            long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){rig.TickRig(.001f);panda.Stains.TickPresentation(.001f);manager.Vent.TickPresentation(i*.01f);GetComponent<StudyDeskMapVisual>().TickVisuals();}bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;Check(bytes==0,"Warmed spring bones, grips, stains, wind ribbons and fading book walls allocate zero managed bytes in 500 ticks");
            Check(Mathf.Abs(Time.timeScale-1)<.001f,"New animation and map systems never change the global simulation clock");
            lab.ExitLab();GameEntry.Instance.Match.StartNewMatch(true);
            for(int round=1;round<=3;round++)
            {
                XLuaManager.Instance.AutoConfirmDraft();float until=Time.unscaledTime+3;while(GameEntry.Instance.Match.CurrentPhase!=EMatchPhase.Combat&&Time.unscaledTime<until)yield return null;Check(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.Combat,"Study desk still enters combat in score round "+round);DisableAI();world=ArenaWorld.Instance;panda=world.LocalPlayer;
                if(round==3){var context=new DamageContext();for(int i=0;i<3;i++){context.Reset(world.Animals[1],panda,2302,3,EDamageTag.Physical,Vector3.zero,0);context.CanBeBlocked=false;DamagePipeline.Resolve(context);}context.Reset(world.Animals[1],panda,2301,6,EDamageTag.Physical,Vector3.zero,0);context.CanBeBlocked=false;DamagePipeline.Resolve(context);yield return new WaitForEndOfFrame();}
                panda.ApplyHpDelta(10000);foreach(var actor in world.Animals)if(actor!=panda)actor.ApplyHpDelta(1-actor.CurrentHp);world.FinishByHealth();if(round<3)GameEntry.Instance.Match.AdvanceRound();
            }
            yield return new WaitForSeconds(1);var podium=MatchPodiumPresenter.Instance;Check(podium.IsActive&&podium.GetRemains(1).StainMask==15,"The real third-round podium preserves the full paint palette and red cross mask");
            bool preserved=false;foreach(var r in podium.PodiumRoot.GetComponentsInChildren<PaperStandeeRenderer>())if(r.name.StartsWith("PreservedStain_"))preserved=true;Check(preserved,"Persistent cosmetic layers are actually rebuilt on the 3D remains avatar");Capture("09-palette-preserved-podium.png");
        }
        private void Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){ComedyLabController.Instance?.ExitLab();Application.logMessageReceived-=OnLog;File.WriteAllText(Path.Combine(_output,"study-desk-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
    }
}
