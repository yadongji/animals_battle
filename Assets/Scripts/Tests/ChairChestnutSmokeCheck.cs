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
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class ChairChestnutSmokeCheck:MonoBehaviour
    {
        [Serializable]private sealed class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;
        private void Check(bool value,string text){if(!value)throw new Exception(text);_checks.Add(text);Debug.Log("[CHAIR CHESTNUT PASS] "+text);}
        private void Log(string text,string stack,LogType kind){if(kind==LogType.Warning||kind==LogType.Error||kind==LogType.Exception||kind==LogType.Assert)_warnings.Add(text);}
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int f=Array.IndexOf(args,"-arenaChairChestnutTest");if(f<0)yield break;_output=args[f+1];Directory.CreateDirectory(_output);Application.logMessageReceived+=Log;EventBus.Instance.Subscribe<AnimalAbilityCue>(Cue);yield return new WaitForSeconds(.5f);
            var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){bool more;object current;try{more=stack.Peek().MoveNext();current=more?stack.Peek().Current:null;}catch(Exception e){Finish(false,e.ToString());yield break;}if(!more){stack.Pop();continue;}if(current is IEnumerator child){stack.Push(child);continue;}yield return current;}Finish(true,"");
        }
        private void Finish(bool passed,string error){Application.logMessageReceived-=Log;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(Cue);File.WriteAllText(Path.Combine(_output,"chair-chestnut-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Application.Quit(passed?0:1);}
        private static void Stand(AnimalEntity a,Vector3 p)=>AllStarCombatSmokeCheck.Stand(a,p);
        private AnimalAbilityCue _last;private int _chairCues;
        private void Cue(AnimalAbilityCue c){_last=c;if(c.Kind==60)_chairCues++;}
        private readonly DamageContext _hit=new();
        private static void ClearItems(){var items=ArenaWorld.Instance.Items;for(int i=items.Count-1;i>=0;i--){var item=items[i];if(!item)continue;ArenaWorld.Instance.UnregisterItem(item);item.gameObject.SetActive(false);Destroy(item.gameObject);}}
        private static FoodItemBase Nut(Vector3 p){p.y=.18f;var nut=(FoodItemBase)ArenaFactory.CreateItem(2205,p);nut.Body.position=p;nut.Body.linearVelocity=Vector3.zero;return nut;}
        private static void Reset(AnimalEntity actor,Vector3 p){Stand(actor,p);actor.ApplyHpDelta(10000);actor.SpecialGauge=0;actor.ComedyProps.SetBrokenChairRemaining(0);actor.VisualRig.PaperVisual.ResetComedyPresentation();}
        private void Capture(AnimalEntity actor)
        {
            var camera=Camera.main;var controller=camera.GetComponent<ArenaThirdPersonCamera>();controller.ReadPlayerCameraInput=false;controller.Mode=EArenaCameraMode.LowAngleFollow;controller.SetSpectateTarget(actor);controller.SnapToTarget();
            var paper=actor.VisualRig.PaperVisual;typeof(PaperBillboardVisual).GetMethod("LateUpdate",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(paper,null);paper.LayeredRig.TickRig(.001f);
            var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(960,600,24,RenderTextureFormat.ARGB32);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
            var picture=new Texture2D(960,600,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,960,600),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,"chair-laydown.png"),picture.EncodeToPNG());Destroy(picture);camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private IEnumerator Run()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();CatCombatTuning.Current.EnableInstinctSlaps=false;
            foreach(var a in world.Animals){var ai=a.GetComponent<ArenaAnimals.AI.ArenaAIController>();if(ai)ai.enabled=false;ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);Reset(a,new Vector3(-9+a.EntityId*3,0,8));}
            var spawn=world.RoundRoot.GetComponent<ArenaItemSpawner>();spawn.enabled=false;world.ClearInputs();ClearItems();float scale=Time.timeScale;
            var panda=world.Animals.Find(a=>a.AnimalConfigId==1001);var dog=world.Animals.Find(a=>a.AnimalConfigId==1002);var squirrel=world.Animals.Find(a=>a.AnimalConfigId==1003);var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);
            for(int species=1001;species<=1005;species++)
            {
                foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));var victim=world.Animals.Find(a=>a.AnimalConfigId==species);var attacker=victim==panda?dog:panda;
                Reset(attacker,Vector3.zero);Reset(victim,Vector3.forward*1.5f);var chair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,attacker.transform.position);attacker.EquipItem(chair);attacker.Attack.Tick(10);
                int cues=_chairCues;Check(attacker.Attack.TryAttack(),"Real held-chair attack starts for victim "+species);float deadline=Time.unscaledTime+2;while(_chairCues==cues&&Time.unscaledTime<deadline)yield return null;
                Check(_chairCues==cues+1&&victim.HasStatus(EAnimalStatus.Crushed),"Cue60 accompanies the unchanged first-hit Crushed mechanics: "+species);
                yield return new WaitForFixedUpdate();victim.Body.linearVelocity=Vector3.zero;victim.Movement.ResetControl();var grounded=Vector3.forward*1.5f+Vector3.up*victim.StandingHeight;victim.transform.position=grounded;victim.Body.position=grounded;
                yield return new WaitForSeconds(.1f);var paper=victim.VisualRig.PaperVisual;var rig=paper.LayeredRig;
                Check(paper.IsChairLaydown&&!paper.IsPancakePresentation&&paper.PoseRoot.localScale.y>.9f&&rig.Belly.localScale.y>.9f,"Chair shows a full-size lying body rather than a .39 pancake: "+species);
                Check(Mathf.Abs(Vector3.Dot(rig.Belly.forward,Vector3.up))>.9f&&Vector3.Dot(rig.Head.up,Vector3.up)>.8f&&rig.PopEyeballs.IsActive,"Body lies sideways, counter-rotated head stays upright with popping eyes: "+species);
                Check(Vector3.Distance(rig.ArmShoulderWorldPosition(false),rig.ArmRestShoulderWorldPosition(false))<.001f&&Vector3.Distance(rig.ArmShoulderWorldPosition(true),rig.ArmRestShoulderWorldPosition(true))<.001f,"Both shoulder joints remain welded in the lying pose: "+species);
                if(species==1001)
                {
                    Capture(victim);
                    var late=(Action)Delegate.CreateDelegate(typeof(Action),paper,typeof(PaperBillboardVisual).GetMethod("LateUpdate",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic));
                    for(int i=0;i<50;i++){late();rig.TickRig(.001f);}long bytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++){late();rig.TickRig(.001f);}Check(GC.GetAllocatedBytesForCurrentThread()==bytes,"Active lying body, counter-rotated head, eyes and paper loops allocate zero bytes over 500 warmed ticks");
                }
                yield return new WaitForSeconds(.82f);Check(!paper.IsChairLaydown&&!rig.PopEyeballs.IsActive&&Quaternion.Angle(rig.Root.localRotation,Quaternion.identity)<15&&paper.PoseRoot.localScale.y>.85f,"After .8 seconds the actor rebounds upright without becoming a delayed pancake: "+species);
                attacker.Carry.DropAll();ClearItems();
            }
            Reset(panda,Vector3.zero);Reset(dog,Vector3.forward*1.5f);var breaking=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(breaking);
            for(int i=0;i<3;i++){panda.Stamina.Restore(3);panda.Attack.Tick(10);dog.ApplyHpDelta(10000);var p=Vector3.forward*1.5f+Vector3.up*dog.StandingHeight;dog.transform.position=p;dog.Body.position=p;dog.Body.linearVelocity=Vector3.zero;dog.Movement.ResetControl();Physics.SyncTransforms();Check(panda.Attack.TryAttack(),"Chair accepts durability hit "+(i+1));yield return new WaitForSeconds(.16f);}
            Check(!dog.HasStatus(EAnimalStatus.Crushed)&&dog.HasStatus(EAnimalStatus.Stun)&&dog.ComedyProps.BrokenChairRemaining>0&&dog.VisualRig.PaperVisual.IsChairLaydown,"Breaking third hit keeps its upright-body stun and broken collar underneath the short chair presentation");
            _hit.Reset(panda,dog,0,0,EDamageTag.Physical,Vector3.forward,0);_hit.ActionId=12;_hit.CanBeBlocked=false;DamagePipeline.Resolve(_hit);yield return new WaitForSeconds(.1f);
            Check(dog.HasStatus(EAnimalStatus.Crushed)&&!dog.VisualRig.PaperVisual.IsChairLaydown&&dog.VisualRig.PaperVisual.IsPancakePresentation&&dog.VisualRig.PaperVisual.PoseRoot.localScale.y<.5f,"Study-desk book crush overrides an in-flight chair pose and preserves the original pancake presentation");
            dog.SetStatus(EAnimalStatus.Normal,0);dog.SetStatus(EAnimalStatus.Crushed,2);yield return new WaitForSeconds(.08f);Check(dog.VisualRig.PaperVisual.IsPancakePresentation&&dog.VisualRig.PaperVisual.PoseRoot.localScale.y<.5f,"Direct legacy Crushed status still renders the same pancake without requiring a chair cue");
            ClearItems();foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));int ordinary=spawn.GroundCount,foodQuota=spawn.FoodQuotaCount;
            spawn.TickChestnuts(.7f);Check(spawn.ChestnutQuotaCount==4&&spawn.GroundCount==ordinary&&spawn.FoodQuotaCount==foodQuota,"Four initial chestnuts appear with a squirrel without occupying ordinary/food quotas");
            int before=spawn.ChestnutQuotaCount;spawn.TickChestnuts(5.21f);Check(spawn.ChestnutQuotaCount==before+1,"Independent 5.2-second refill adds one chestnut");
            for(int i=0;i<30;i++)spawn.TickChestnuts(5.21f);Check(spawn.ChestnutQuotaCount==7,"Independent chestnut population stops at seven including temporarily airborne nuts");ClearItems();
            Reset(squirrel,Vector3.zero);squirrel.ApplyHpDelta(-10);float hp=squirrel.CurrentHp;var paperSquirrel=squirrel.VisualRig.PaperVisual;var rigSquirrel=paperSquirrel.LayeredRig;var audio=GetComponent<ArenaCombatAudio>();int crunch=audio.ChestnutCrunchCount;
            var first=Nut(Vector3.right*.4f);squirrel.Carry.TickAutoFood();Check(squirrel.Squirrel.StoredNuts==1&&!first.gameObject.activeSelf&&squirrel.HeldItem==null&&squirrel.CurrentHp==hp,"Passing a chestnut stashes it hands-free with exactly zero healing");
            yield return new WaitForSeconds(.1f);rigSquirrel.TickRig(.01f);Check(paperSquirrel.StuffMouthProgress>=0&&rigSquirrel.Head.localScale.x>1+AllStarCombatTuning.Current.HeadGrowthPerNut&&audio.ChestnutCrunchCount==crunch+1,"Reliable cue54 raises the paws, overshoots cheek width and plays a cached stuffing crunch");
            Check(Vector3.Distance(rigSquirrel.ArmShoulderWorldPosition(false),rigSquirrel.ArmRestShoulderWorldPosition(false))<.001f,"Stuffing uses the existing fixed shoulder pivot");
            for(int i=0;i<50;i++)rigSquirrel.TickRig(.001f);long stuffingBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)rigSquirrel.TickRig(.001f);Check(GC.GetAllocatedBytesForCurrentThread()==stuffingBytes,"Active hand-to-mouth and cheek animation allocates zero bytes over 500 warmed ticks");
            for(int i=1;i<5;i++){var nut=Nut(Vector3.right*.4f);squirrel.Carry.TickAutoFood();}var full=Nut(Vector3.right*.4f);squirrel.Carry.TickAutoFood();Check(squirrel.Squirrel.StoredNuts==5&&full.IsAvailable&&squirrel.CurrentHp==hp&&!squirrel.Digestion.IsDigesting,"Full cheeks leave the sixth chestnut on the ground with no digestion or healing");
            int nuts=spawn.ChestnutQuotaCount;_hit.Reset(panda,squirrel,0,1,EDamageTag.Physical,Vector3.forward,0);_hit.FeedbackKind=EHitFeedbackKind.HeavyMelee;DamagePipeline.Resolve(_hit);Check(squirrel.Squirrel.StoredNuts==0&&spawn.ChestnutQuotaCount==nuts+5,"Heavy damage still spills every stored nut back into the physical world");ClearItems();
            foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));Reset(cat,Vector3.zero);var pile=new[]{Nut(new Vector3(.5f,0,0)),Nut(new Vector3(-.4f,0,.35f)),Nut(new Vector3(-.25f,0,-.45f))};cat.Body.linearVelocity=Vector3.forward*3;Physics.SyncTransforms();
            int skid=audio.ChestnutSlipSoundCount;spawn.ScanChestnutSlips();Check(cat.HasStatus(EAnimalStatus.Slipping)&&audio.ChestnutSlipSoundCount==skid+1,"Running through a dense three-nut pile invokes the mature slip and its reliable sound cue");
            foreach(var nut in pile)Check(nut.Body.linearVelocity.y>=2.6f&&Vector3.ProjectOnPlane(nut.Body.linearVelocity,Vector3.up).magnitude>=5.9f&&!nut.CanTriggerChestnutSlip,"Each nut scatters radially into the air and enters its .85-second trap cooldown");
            Reset(dog,Vector3.zero);dog.Body.linearVelocity=Vector3.forward*3;foreach(var nut in pile){var p=nut.transform.position;p.y=.18f;nut.transform.position=p;nut.Body.position=p;nut.Body.linearVelocity=Vector3.zero;}Physics.SyncTransforms();spawn.ScanChestnutSlips();Check(!dog.HasStatus(EAnimalStatus.Slipping),"A second actor cannot retrigger the same just-scattered pile in the same frame");
            foreach(var a in world.Animals)Reset(a,new Vector3(-9+a.EntityId*3,0,8));yield return new WaitForSeconds(.9f);for(int i=0;i<3;i++){var p=new Vector3((i-1)*.4f,.18f,.25f);pile[i].transform.position=p;pile[i].Body.position=p;pile[i].Body.linearVelocity=Vector3.zero;}Reset(squirrel,Vector3.zero);squirrel.Body.linearVelocity=Vector3.forward*3;spawn.ScanChestnutSlips();Check(!squirrel.HasStatus(EAnimalStatus.Slipping),"The squirrel itself is immune to dense chestnut piles");
            Reset(squirrel,new Vector3(8,0,8));Reset(panda,Vector3.zero);panda.Body.linearVelocity=Vector3.forward*3;Physics.SyncTransforms();spawn.ScanChestnutSlips();Check(panda.HasStatus(EAnimalStatus.Stun)&&panda.VisualRig.PaperVisual.IsBananaPerforming,"Panda uses the same classic banana three-beat fall through cue62");
            Reset(cat,new Vector3(5,0,5));cat.Body.linearVelocity=Vector3.forward*3;Physics.SyncTransforms();
            for(int i=0;i<50;i++)spawn.ScanChestnutSlips();long scanBytes=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<500;i++)spawn.ScanChestnutSlips();Check(GC.GetAllocatedBytesForCurrentThread()==scanBytes,"Warmed density scan including the eligible actor and inner nut loop allocates zero managed bytes over 500 calls");
            world.StartRound(1001,0);XLuaManager.Instance.AutoConfirmDraft();var soloSpawn=world.RoundRoot.GetComponent<ArenaItemSpawner>();soloSpawn.enabled=false;ClearItems();soloSpawn.TickChestnuts(.7f);Check(soloSpawn.ChestnutQuotaCount==3,"A roster without a squirrel receives three initial chestnuts rather than four");
            Check(Time.timeScale==scale&&_warnings.Count==0,"Chair and chestnut ecology preserve global time and produce zero runtime warnings");
        }
    }
}
