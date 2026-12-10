using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    [DefaultExecutionOrder(1100)]
    public sealed class CombatJuiceSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;public float maxTrajectoryError;}
        private readonly List<string> _checks=new(),_warnings=new();private readonly List<CardTriggeredEvent> _cards=new();
        private HitFeedbackEvent _lastHit;private string _output;private float _trajectoryError;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaJuiceTest");if(index<0)yield break;
            _output=index+1<args.Length?args[index+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);
            Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Subscribe<CardTriggeredEvent>(OnCard);
            yield return new WaitForSeconds(.4f);var run=Run();
            while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private void OnHit(HitFeedbackEvent data)=>_lastHit=data;
        private void OnCard(CardTriggeredEvent data)=>_cards.Add(data);
        private int CardCount(int id)=>_cards.FindAll(c=>c.CardId==id).Count;
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[Juice PASS] "+message);}
        private static void Equip(AnimalEntity actor,int a=0,int b=0,int c=0)=>ArenaWorldApi.EquipActorCards(actor.EntityId,a,b,c);
        private static void Stand(AnimalEntity actor,float x,float z)
        {
            actor.Carry.DropAll();actor.SetCarried(false);actor.Flight.CancelFlight();actor.SetStatus(EAnimalStatus.Normal,0);actor.Movement.ResetControl();actor.Movement.SetInput(Vector2.zero,Vector3.forward);actor.Stamina.Restore(3);actor.SpecialGauge=0;
            actor.Body.position=new Vector3(x,actor.StandingHeight,z);actor.transform.position=actor.Body.position;actor.Body.linearVelocity=Vector3.zero;actor.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();
        }
        private static DamageContext Hit(AnimalEntity source,AnimalEntity target,float amount,EHitFeedbackKind kind=EHitFeedbackKind.LightMelee,int item=0,EDamageTag tag=EDamageTag.Physical)
        {
            var context=new DamageContext();context.Reset(source,target,item,amount,tag,Vector3.right,0);context.CanBeBlocked=false;context.FeedbackKind=kind;context.HitPoint=target.transform.position;context.ComboIndex=1;DamagePipeline.Resolve(context);return context;
        }
        private static void Lua(string code)
        {
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString(code,"CombatJuiceIntegration");
#else
            throw new Exception("Native xLua required");
#endif
        }
        private void DisableInputs()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;ArenaWorld.Instance.ClearInputs();
            Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;
        }
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;var lua=XLuaManager.Instance;DisableInputs();lua.DraftAction(GetComponent<CardDraftView>(),-1);
            Check(lua.IsLuaActive&&world.InCombat&&world.Animals.Count==5,"Native xLua production draft enters five-player combat");
            for(int i=0;i<5;i++){Equip(world.Animals[i]);Stand(world.Animals[i],-4+i*2,3);}
            var panda=world.LocalPlayer;var rat=world.Animals[1];var other=world.Animals[2];Stand(panda,0,0);Stand(rat,1.8f,1.5f);
            var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();camera.SnapToTarget();
            var layer=UIManager.Instance.GetLayerRoot(EUILayer.WorldHUD);var bars=layer.GetComponent<WorldHealthBarView>();var texts=layer.GetComponent<WorldCombatTextView>();
            UIReferenceCollector refs=null;foreach(var collector in layer.GetComponents<UIReferenceCollector>())if(collector.GetRaw("HpFill1"))refs=collector;
            var feedback=ArenaCombatFeedbackTuning.Current;var audio=GetComponent<ArenaCombatAudio>();var particles=GetComponent<CombatParticlePool>();var rogue=GetComponent<RoguelikeFeedbackVFX>();
            yield return null;yield return null;
            Check(bars&&texts&&bars.VisibleBars==5,"Layer_WorldHUD renders five pooled head bars from value snapshots");
            Check(refs.Get<Image>("HpFill1").color.g>refs.Get<Image>("HpFill1").color.r&&refs.Get<Image>("HpFill2").color.r>refs.Get<Image>("HpFill2").color.g,"Local health is emerald and enemy health is crimson");
            Check(!refs.Get<Image>("WhiteFill1").enabled&&refs.Get<Image>("WhiteFill2").enabled,"Only enemy bars show the delayed white damage buffer");
            Check(refs.Get<Text>("Name1").text==panda.Definition.display_name,"Head bar displays the configured animal name");
            foreach(var field in typeof(WorldHealthBarView).GetFields(System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public))
                Check(!typeof(AnimalEntity).IsAssignableFrom(field.FieldType),"World HUD field "+field.Name+" holds no AnimalEntity reference");
            Check(feedback.LightHitstop==.04f&&feedback.HeavyHitstop==.07f&&feedback.WallHitstop==.10f&&feedback.FlashDuration==.04f,"Shared Inspector defaults match local pauses and the new 0.04-second white flash");
            Check(panda.ItemThrowSpeedMultiplier==1.35f&&panda.ItemThrowArcMultiplier==.72f&&rat.ItemThrowSpeedMultiplier==.78f&&rat.ItemThrowArcMultiplier==1.25f,"Panda and rat load their asymmetric throw multipliers from generated animal configuration");
            Check(ConfigTables.Animals[1002].item_throw_speed_multiplier==1.12f&&ConfigTables.Animals[1004].item_throw_arc_multiplier==1.05f&&ConfigTables.Animals[1005].item_throw_speed_multiplier==.78f,"Beetle, cat and gull balance values exist in the generated configuration");

            var pandaPaper=panda.GetComponentInChildren<PaperBillboardVisual>();var ratPaper=rat.GetComponentInChildren<PaperBillboardVisual>();var otherPaper=other.GetComponentInChildren<PaperBillboardVisual>();
            float baseTime=Time.timeScale,baseFixed=Time.fixedDeltaTime;feedback.LightHitstop=.12f;
            float attackClock=pandaPaper.PoseClock,targetClock=ratPaper.PoseClock,thirdClock=otherPaper.PoseClock;
            var position=rat.Body.position;rat.Movement.LoseControl(.4f);rat.Body.linearVelocity=Vector3.forward*2;
            int sparks=particles.BurstCount,emitted=texts.EmittedCount;Hit(panda,rat,18);
            Check(pandaPaper.IsVisualHitStopped&&ratPaper.IsVisualHitStopped&&!otherPaper.IsVisualHitStopped,"Only attacker and victim enter local paper hitstop");
            Check(_lastHit.Kind==EHitFeedbackKind.LightMelee&&_lastHit.Damage==18&&camera.IsShaking,"Resolved light hit publishes its actual damage and starts the third-person shake");
            Check(particles.BurstCount>sparks&&texts.EmittedCount>emitted,"Actual impact emits pooled sparks and a damage number");
            yield return new WaitForSecondsRealtime(.04f);
            Check(pandaPaper.PoseClock==attackClock&&ratPaper.PoseClock==targetClock&&otherPaper.PoseClock>thirdClock,"Both struck pose clocks freeze while an unrelated paper clock continues");
            Check(Vector3.Distance(position,rat.Body.position)>.015f&&Time.timeScale==baseTime&&Time.fixedDeltaTime==baseFixed,"PhysX motion and the global clocks continue during local hitstop");
            Check((ratPaper.Standee.CurrentFlash>0||ratPaper.CurrentRedFlash>0)&&ratPaper.PoseRoot.localScale.y<1,"Victim receives the white-to-red property-block flash and directionally squashes");
            float ratio=rat.CurrentHp/rat.MaxHp;Check(Mathf.Abs(bars.BufferedRatio(2)-1)<.001f&&refs.Get<Image>("HpFill2").fillAmount<1,"Enemy red bar drops immediately while the white bar waits 0.15 seconds");
            yield return Capture("01-impact-health-sparks.png");yield return new WaitForSecondsRealtime(.18f);
            Check(!pandaPaper.IsVisualHitStopped&&!ratPaper.IsVisualHitStopped&&ratPaper.PoseClock>targetClock,"Pose clocks resume after their local pause");
            Check(ratPaper.CurrentFlash==0&&bars.BufferedRatio(2)<1&&bars.BufferedRatio(2)>=ratio,"White buffer then eases toward HP and the real-time flash has expired");feedback.LightHitstop=.04f;
            var generic=new DamageContext();generic.Reset(rat,panda,0,1,EDamageTag.Physical,Vector3.forward,0);DamagePipeline.Resolve(generic);
            Check(_lastHit.Kind==EHitFeedbackKind.LightMelee&&pandaPaper.CurrentFlash>0,"Existing generic physical DamageContext calls retain their white-hit feedback without new metadata");
            pandaPaper.SteppedFPS=true;pandaPaper.VisualFPS=12;Hit(rat,panda,1);yield return new WaitForSecondsRealtime(.11f);
            var flashBlock=new MaterialPropertyBlock();pandaPaper.Standee.Renderer.GetPropertyBlock(flashBlock);
            Check(flashBlock.GetFloat("_FlashAmount")==0,"12 FPS pose sampling still expires the actual material flash after its real-time window");pandaPaper.SteppedFPS=false;

            Stand(panda,0,0);Stand(rat,0,1.5f);for(int i=2;i<5;i++)Stand(world.Animals[i],5+i,5);
            for(int swing=1;swing<=3;swing++)
            {
                Stand(panda,0,0);Stand(rat,0,1.5f);rat.ApplyHpDelta(1000);panda.transform.rotation=Quaternion.identity;panda.Attack.Tick(panda.Attack.RemainingCooldown+.001f);
                Check(panda.Attack.TryAttack(),"Original stamina attack accepts combo swing "+swing);
                Check(_lastHit.ComboIndex==swing&&_lastHit.Kind==(swing==3?EHitFeedbackKind.HeavyMelee:EHitFeedbackKind.LightMelee),"Hit event identifies real combo swing "+swing);
                float pitch=swing==1?.92f:swing==2?1.08f:1.28f;Check(Mathf.Abs(audio.LastPitch-pitch)<.001f,"Procedural combo audio pitch is "+pitch);
            }
            var clipData=new float[audio.BodyClip.samples];audio.BodyClip.GetData(clipData,0);double energy=0;foreach(float value in clipData)energy+=value*value;
            Check(energy>.01&&audio.BodyClip.frequency==22050,"Procedural hit clip contains real non-silent PCM samples");
            yield return new WaitForFixedUpdate();Stand(panda,0,0);Stand(rat,0,1.5f);rat.ApplyHpDelta(1000);var chair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(chair);panda.transform.rotation=Quaternion.identity;chair.TryMeleeAttack(panda);yield return new WaitForSeconds(.14f);
            Check(_lastHit.Kind==EHitFeedbackKind.Weapon&&audio.LastPitch==feedback.ChairPitch,"Held chair slam has its own heavy event and a lower clang pitch");panda.Carry.DropAll();Destroy(chair.gameObject);
            var durian=ArenaFactory.CreateItem(2102,new Vector3(0,3,0));panda.ApplyHpDelta(1000);durian.OnHitEntity(panda,panda.transform.position);
            Check(_lastHit.Kind==EHitFeedbackKind.Item&&audio.LastPitch==feedback.ItemPitch,"Thrown-item collision has its own event and sound");Destroy(durian.gameObject);

            Stand(panda,0,0);Stand(rat,7,5);Equip(panda,3001);int count=CardCount(3001);Hit(rat,panda,1);
            Check(CardCount(3001)==count,"Small damage below the shield cap does not report a fake card trigger");
            for(int i=0;i<14;i++)Hit(rat,panda,10000);
            yield return null;Check(panda.CurrentHp==1&&bars.BadgeVisible(1)&&refs.Get<Text>("LastHp1").text=="0.01%","Equipped 3001 at its last HP flashes the 0.01-percent head-bar badge");
            Check(CardCount(3001)>count&&rogue.LastCardId==3001,"Real shield caps notify Lua's red-white shield cue");
            int impacts=audio.PlayCount;Hit(rat,panda,1000);
            Check(panda.CurrentHp==1&&audio.PlayCount==impacts+1&&_lastHit.HasImpact&&_lastHit.Damage==0,"A real shielded last-HP contact keeps impact feedback without inventing damage");
            yield return Capture("02-pdd-last-hp-shield.png");panda.ApplyHpDelta(1000);Equip(panda,3002);Equip(rat);rat.ApplyHpDelta(1000);panda.ApplyHpDelta(-40);
            count=CardCount(3002);Hit(panda,rat,10);
            Check(CardCount(3002)==count+1&&_lastHit.AttackerHealing>0,"Vampire cue fires only after actual post-defence HP restoration");
            panda.ApplyHpDelta(1000);count=CardCount(3002);Hit(panda,rat,1);Check(CardCount(3002)==count,"Vampire at full HP does not produce a fake healing cue");
            Equip(panda,3005);Stand(panda,0,0);Stand(rat,7,5);chair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(chair);
            int chairUses=chair.CurrentDurability;for(int i=0;i<chairUses;i++){chair.TryMeleeAttack(panda);yield return new WaitForSeconds(.14f);}Check(CardCount(3005)>0,"Chair break reports its actual orange-red explosion cue");
            Equip(panda,3006);Stand(panda,0,0);Stand(rat,1.4f,0);rat.SetStatus(EAnimalStatus.Stun,3);
            Check(panda.Carry.TryPickup()&&CardCount(3006)>0&&panda.Carry.HoldDuration==2,"Actual empowered grab triggers the purple Wesker cue and two-second window");
            yield return null;Check(refs.Get<Text>("CarryTimer1").gameObject.activeInHierarchy&&refs.Get<Text>("CarryTimer1").color.r>.9f,"World HUD shows the gold empowered carry countdown");panda.Carry.ReleaseOpponent();
            Stand(panda,0,0);Stand(rat,7,5);Equip(panda,3009);panda.ApplyHpDelta(4-panda.CurrentHp);var ironFood=(FoodItemBase)ArenaFactory.CreateItem(2203,rat.transform.position);ironFood.LaunchCharged(rat,Vector3.right,1,.75f);ironFood.OnHitEntity(panda,panda.transform.position);
            Check(CardCount(3009)>0&&texts.LastText.StartsWith("+"),"Critical food rescue reports its Iron cue and actual green healing number");panda.ApplyHpDelta(1000);
            Equip(panda,3012);Stand(panda,0,0);panda.Movement.TryDodge();Check(CardCount(3012)>0,"Successful banana escape emits its yellow foot-flash cue");
            Equip(panda,3013);Stand(panda,0,0);panda.SetStatus(EAnimalStatus.Sleep,10);Check(rogue.ActiveAuras(3013)==0,"Lie-flat armour remains a logical effect without permanent line rings");
            lua.AdvanceGameplay(1.1f);Check(CardCount(3013)>0,"Actual lie-flat projectile emission produces its spark cue");panda.SetStatus(EAnimalStatus.Normal,0);
            Check(rogue.ActiveAuras(3013)==0,"Gold armour aura is removed as soon as the qualifying status ends");
            Equip(panda,3014);Stand(panda,0,0);float hp=panda.CurrentHp;Hit(rat,panda,28,EHitFeedbackKind.WallSlam,0,EDamageTag.WallSlam);
            Check(CardCount(3014)>0&&panda.CurrentHp==hp&&ratPaper.IsVisualHitStopped,"Spring immunity still resolves a real wall impact and cyan rebound cue");
            Check(audio.LastPitch==feedback.WallPitch&&Time.timeScale==baseTime,"Wall impact uses the lowest thud pitch without changing global time");
            Lua("require('GameMode.ArenaAirdrops').Execute(3)");Check(rogue.ActiveAuras(4003)==0,"Developer reversal remains functional without ambient purple auras");
            yield return Capture("03-reversal-card-auras.png");lua.AdvanceGameplay(5.1f);Check(rogue.ActiveAuras(4003)==0,"All reversal auras clear when the five-second Lua event expires");

            // Compare preview initial velocities and actual PhysX flight for both asymmetric roles.
            Equip(panda);Equip(rat);Stand(panda,-3,-4);Stand(rat,7,6);
            foreach(var actor in new[]{panda,rat})
            {
                Stand(actor,-3,-4);var item=ArenaFactory.CreateItem(2102,actor.transform.position);actor.EquipItem(item);
                var velocity=actor.Carry.LaunchVelocity(Vector3.right);var t=ConfigTables.Tuning;float lift=t.ThrowLift*t.ChargeLightLiftMultiplier*actor.ItemThrowArcMultiplier;
                float expected=t.ChargeLightRange*actor.ItemThrowSpeedMultiplier*t.ThrowSpeed/t.ChargeReferenceSpeed/actor.Carry.ItemFlightTime(lift,actor.Carry.ItemThrowOrigin(Vector3.right).y);
                Check(Mathf.Abs(Vector3.ProjectOnPlane(velocity,Vector3.up).magnitude-expected)<.001f&&Mathf.Abs(velocity.y-lift)<.001f,"Role "+actor.AnimalConfigId+" charged launch preserves its speed and arc multipliers with the wider aim fan");
                var origin=actor.Carry.ItemThrowOrigin(velocity);var expectedPoint=actor.Carry.ItemTrajectoryPoint(velocity,.2f);
                Check(Vector3.Distance(expectedPoint,origin+velocity*.2f+Physics.gravity*.02f)<.001f,"Role "+actor.AnimalConfigId+" preview shares the exact origin, velocity and gravity equation");
                Check(actor.Carry.TryThrow(Vector3.right)&&Vector3.Distance(item.Body.linearVelocity,velocity)<.001f&&Vector3.Distance(item.Body.position,origin)<.001f,"Role "+actor.AnimalConfigId+" actual throw uses the preview's initial velocity and origin");
                int frames=10;for(int i=0;i<frames;i++)yield return new WaitForFixedUpdate();
                float elapsed=frames*Time.fixedDeltaTime;float error=Vector3.Distance(item.Body.position,origin+velocity*elapsed+.5f*Physics.gravity*elapsed*elapsed);_trajectoryError=Mathf.Max(_trajectoryError,error);
                Check(error<.18f,"Role "+actor.AnimalConfigId+" real unimpeded PhysX flight follows the preview within fixed-step tolerance");Destroy(item.gameObject);
            }
            Check(Time.timeScale==baseTime&&Time.fixedDeltaTime==baseFixed,"Every ordinary, weapon, item and wall feedback preserves both simulation clocks");
            int children=layer.childCount;world.StartRound(1001,1);DisableInputs();yield return null;yield return null;
            Check(world.Animals.Count==2&&bars.VisibleBars==2&&layer.childCount==children,"Two-player restart reuses the same WorldHUD pool and removes stale five-player bars");
            Check(texts.ActiveCount==0&&rogue.ActiveAuras(3013)==0&&rogue.ActiveAuras(4003)==0,"Round restart clears floating text and persistent card effects");
            Check(_warnings.Count==0,"Combat juice runtime reports no warnings or errors");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var image=new Texture2D(1440,900,TextureFormat.RGBA32,false);image.ReadPixels(new Rect(0,0,1440,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(_output,name),image.EncodeToPNG());Destroy(image);
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error)
        {
            Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<CardTriggeredEvent>(OnCard);
            File.WriteAllText(Path.Combine(_output,"juice-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray(),maxTrajectoryError=_trajectoryError},true));Debug.Log("[Juice] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);
        }
        private void OnDestroy(){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<CardTriggeredEvent>(OnCard);}
    }
}
