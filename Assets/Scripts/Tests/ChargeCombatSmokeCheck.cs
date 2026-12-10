using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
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
    // Native Lua + actual PhysX regression coverage for combat rhythm, charge and thrown feeding.
    [DefaultExecutionOrder(1700)]
    public sealed class ChargeCombatSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private HudSnapshot _hud;private AnimalAbilityCue _cue;
        private void Check(bool ok,string message){if(!ok)throw new Exception(message);_checks.Add(message);Debug.Log("[CHARGE PASS] "+message);}
        private void OnLog(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private void OnHud(HudSnapshot data)=>_hud=data;
        private void OnCue(AnimalAbilityCue data)=>_cue=data;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaChargeTest");if(flag<0)yield break;
            _output=flag+1<args.Length?args[flag+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            EventBus.Instance.Subscribe<HudSnapshot>(OnHud);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
            yield return new WaitForSeconds(.4f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static void Stand(AnimalEntity a,float x,float z)
        {
            a.RestChair?.Leave();a.Carry.DropAll();a.Flight.CancelFlight();a.Seagull?.Cancel();a.SetCarried(false);a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.SpecialGauge=0;
            var p=new Vector3(x,a.StandingHeight,z);a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Body.position=p;a.Body.rotation=Quaternion.identity;a.Body.linearVelocity=Vector3.zero;a.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();
        }
        private static DamageContext Hit(AnimalEntity source,AnimalEntity target,float damage,float force=0)
        {var c=new DamageContext();c.Reset(source,target,0,damage,EDamageTag.Physical,Vector3.forward,force);c.CanBeBlocked=false;DamagePipeline.Resolve(c);return c;}
        private static void Aim(AnimalEntity actor,float dt,bool press=false,Vector3? direction=null)=>actor.Carry.Process(new PlayerInputCommand{EntityId=actor.EntityId,InteractOrThrowPressed=press,InteractOrThrowHeld=true,AimDirection=direction??Vector3.right},dt);
        private static void Ready(AnimalEntity actor){actor.SetStatus(EAnimalStatus.Normal,0);actor.Stamina.Restore(3);actor.Carry.Tick(actor.Carry.ItemThrowCooldownRemaining+.001f);}
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;XLuaManager.Instance.AutoConfirmDraft();foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            GetComponent<ArenaPlayerInput>().enabled=false;world.ClearInputs();world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString("require('GameMode.ArenaAirdrops').next=100000","ChargeFixture");
#endif
            Check(XLuaManager.Instance.IsLuaActive&&world.InCombat&&!ArenaValidationMode.HistoricalRoster,"Charge suite runs native Lua with the real five-species roster");
            // Isolate measured launch impulses from the opening banana and other physical pickups.
            foreach(var item in world.Items.ToArray()){world.UnregisterItem(item);Destroy(item.gameObject);}
            var actors=new AnimalEntity[5];for(int i=0;i<5;i++){actors[i]=world.Animals.Find(a=>a.AnimalConfigId==1001+i);ArenaWorldApi.EquipActorCards(actors[i].EntityId,0,0,0);Stand(actors[i],-10+i*4,-8);}
            var panda=actors[0];var rat=actors[2];actors[1].Beetle.BreakBall();var tuning=ConfigTables.Tuning;var feedback=ArenaCombatFeedbackTuning.Current;
            float clock=Time.timeScale,fixedStep=Time.fixedDeltaTime;float[] melee={2,1.75f,1,1.35f,1.3f},throws={2.6f,2.4f,1.9f,2.2f,2.2f};
            for(int i=0;i<5;i++)Check(Mathf.Abs(actors[i].MeleeAttackCooldown-melee[i])<.001f&&Mathf.Abs(actors[i].ItemThrowCooldown-throws[i])<.001f,"Species "+actors[i].AnimalConfigId+" has its independent melee and item cooldowns");
            Check(tuning.KnockbackUpwardLift==.62f&&tuning.ThirdHitMultiplier==1.5f,"Mass-aware launch lift and slow-combo damage defaults are authored");
            Stand(panda,0,-3);Stand(rat,0,-1.5f);var paper=rat.GetComponentInChildren<PaperBillboardVisual>();rat.ApplyHpDelta(1000);
            for(int i=1;i<=3;i++)
            {
                Stand(panda,0,-3);Stand(rat,0,-1.5f);float hp=rat.CurrentHp;
                Check(panda.Attack.TryAttack(),"Panda real-time combo swing "+i+" succeeds");Check(!panda.Attack.TryAttack(),"Panda spam during swing "+i+" cooldown is rejected");
                Check(Mathf.Abs(hp-rat.CurrentHp-(i==3?30:20))<.05f,"Panda swing "+i+" resolves adjusted slow-attack damage");
                if(i==1)
                {
                    float hitAt=Time.unscaledTime;var hitTuning=ArenaCombatFeedbackTuning.Current;
                    Check(paper.CurrentFlash==1&&paper.IsHurtFaceActive,"Hit immediately starts white flash and the separate pain-face clock");
                    yield return new WaitForSeconds(.065f);Check(paper.CurrentFlash==0&&paper.CurrentRedFlash>.3f,"White flash ends before saturated red fades");
                    var body=new MaterialPropertyBlock();var face=new MaterialPropertyBlock();paper.Standee.Renderer.GetPropertyBlock(body);paper.FaceLayer.Front.Renderer.GetPropertyBlock(face);
                    Check(body.GetColor("_BaseColor")==face.GetColor("_BaseColor")&&body.GetColor("_BaseColor").g<.65f,"Body and independent face receive the same red property-block tint");
                    yield return new WaitForSecondsRealtime(Mathf.Max(0,hitTuning.FlashDuration+hitTuning.RedFlashDuration+.015f-(Time.unscaledTime-hitAt)));
                    Check(paper.CurrentRedFlash==0&&paper.IsHurtFaceActive&&paper.FaceLayer.CurrentExpression==EFaceExpression.StunOrHurt,"Pain expression remains after the red tint has finished");
                    yield return new WaitForSecondsRealtime(Mathf.Max(0,hitTuning.HurtFaceDuration+.02f-(Time.unscaledTime-hitAt)));Check(!paper.IsHurtFaceActive,"Pain expression expires at its independent configured deadline");
                    // Screenshot PNG encoding must not consume the real-time expression assertion window.
                    Hit(panda,rat,1);yield return new WaitForSeconds(.06f);yield return Capture("01-pain-red.png");
                    yield return new WaitForSeconds(Mathf.Max(0,panda.Attack.RemainingCooldown)+.03f);
                }
                else if(i<3)yield return new WaitForSeconds(2.03f);
            }
            Check(rat.HasStatus(EAnimalStatus.Stun)&&Mathf.Abs(panda.Attack.ComboResetWindow-3.1f)<.001f,"Two-second panda attacks still reach the third-hit stun with a 3.1-second combo window");
            yield return new WaitForSeconds(.12f);Check(_hud.AttackCooldownRemaining>1.7f,"HUD snapshot exposes active attack cooldown");
            Stand(panda,-5,-3);Stand(rat,5,-3);rat.ApplyHpDelta(1000);panda.ApplyKnockback(Vector3.forward,10);rat.ApplyKnockback(Vector3.forward,10);yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            Check(panda.Body.linearVelocity.y>.5f&&rat.Body.linearVelocity.y>panda.Body.linearVelocity.y,"Both actors leave the ground and light rat launches higher than heavy panda (vertical velocities "+panda.Body.linearVelocity.y+", "+rat.Body.linearVelocity.y+")");
            Stand(panda,-6,-4);Stand(rat,-10,-8);
            for(int i=0;i<5;i++)
            {
                var actor=actors[i];Stand(actor,-6,-4);Ready(actor);var item=ArenaFactory.CreateItem(actor.AnimalConfigId==1005?2102:2001,actor.transform.position);actor.EquipItem(item);float lastSpeed=0,lastRange=0,lastLift=100;
                for(int step=0;step<=4;step++)
                {
                    Aim(actor,step==0?0:tuning.ThrowChargeTime*.25f,step==0);var v=actor.Carry.LaunchVelocity(Vector3.right);float speed=Vector3.ProjectOnPlane(v,Vector3.up).magnitude;float range=speed*actor.Carry.ItemFlightTime(v.y,actor.Carry.ItemThrowOrigin(v).y);
                    Check(speed>lastSpeed&&range>lastRange&&v.y<lastLift,"Species "+actor.AnimalConfigId+" charge step "+step+" is faster, longer and flatter");lastSpeed=speed;lastRange=range;lastLift=v.y;
                }
                actor.Carry.DropAll();Destroy(item.gameObject);Stand(actor,-10+i*4,-8);
            }
            var bars=FindFirstObjectByType<WorldHealthBarView>();
            for(int tier=1;tier<=3;tier++)
            {
                Stand(panda,-6,-4);Ready(panda);panda.Stamina.TrySpend(3-tier);var item=ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(item);Aim(panda,tuning.ThrowChargeTime*2,true);
                Check(panda.Carry.CurrentChargeTier==tier&&Mathf.Abs(panda.Carry.ChargeNormalized-tier/3f)<.001f,"Available "+tier+" stamina caps charge to tier "+tier);
                yield return null;yield return null;Check(bars.ChargeVisible(1)&&Mathf.Abs(bars.ChargeAmount(1)-tier/3f)<.025f,"WorldHUD renders tier "+tier+" progress and cap");
                if(tier==3)yield return Capture("03-full-charge-world-hud.png");
                float before=panda.Stamina.CurrentStamina;var velocity=panda.Carry.LaunchVelocity(Vector3.right);var origin=panda.Carry.ItemThrowOrigin(velocity);
                panda.Carry.Process(new PlayerInputCommand{EntityId=1,InteractOrThrowReleased=true,AimDirection=Vector3.right},0);
                Check(panda.HeldItem==null&&item.ChargeTier==tier&&item.ChargePowerMultiplier==tuning.PowerForTier(tier)&&Mathf.Abs(before-panda.Stamina.CurrentStamina-tier)<.001f,"Release spends exactly "+tier+" stamina and carries tier power into the projectile");
                Check(Vector3.Distance(item.Body.position,origin)<.001f&&Vector3.Distance(item.Body.linearVelocity,velocity)<.001f,"Tier "+tier+" real launch uses the exact predicted origin and velocity");
                var replacement=ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(replacement);panda.SetStatus(EAnimalStatus.Normal,0);panda.Stamina.Restore(3);float stamina=panda.Stamina.CurrentStamina;
                Check(!panda.Carry.TryThrow(Vector3.right)&&ReferenceEquals(panda.HeldItem,replacement)&&panda.Stamina.CurrentStamina==stamina,"Item cooldown rejects rethrow without dropping the held replacement or spending stamina");
                yield return new WaitForSeconds(.12f);Check(!bars.ChargeVisible(1)&&_hud.ItemThrowCooldownRemaining>0,"Release hides charge bar and exposes item cooldown in the HUD");
                panda.Carry.DropAll();Destroy(replacement.gameObject);Destroy(item.gameObject);
            }
            Stand(panda,-6,-4);Ready(panda);var aimItem=ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(aimItem);
            Stand(rat,-6+Mathf.Sin(44*Mathf.Deg2Rad)*6,-4+Mathf.Cos(44*Mathf.Deg2Rad)*6);Aim(panda,.1f,true,Vector3.forward);
            Check(panda.Carry.LockedTarget==rat,"A live enemy at 44 degrees is inside the configurable 45-degree aim fan");
            Stand(rat,-6+Mathf.Sin(46*Mathf.Deg2Rad)*6,-4+Mathf.Cos(46*Mathf.Deg2Rad)*6);Aim(panda,0,false,Vector3.forward);Check(panda.Carry.LockedTarget==null,"Enemy beyond the aim fan is not locked");
            Stand(rat,-3,-4);Aim(panda,.1f,false,Vector3.right);Check(panda.Carry.LockedTarget==rat,"Charging locks the closest-angle living enemy");
            Hit(rat,panda,1);Check(!panda.Carry.IsCharging,"Effective damage immediately interrupts charge");Aim(panda,.3f);Check(!panda.Carry.IsCharging,"Continued held input cannot restart an interrupted charge");
            panda.Carry.Process(new PlayerInputCommand{InteractOrThrowReleased=true},0);Check(ReferenceEquals(panda.HeldItem,aimItem),"Releasing an interrupted charge never fires a ghost throw");Aim(panda,.1f,true);Check(panda.Carry.IsCharging,"A fresh right press can begin a new charge after interruption");
            panda.Carry.TryThrow(Vector3.right);Stand(rat,-4.5f,-4);rat.SetStatus(EAnimalStatus.Stun,2);panda.Stamina.Restore(3);panda.SetStatus(EAnimalStatus.Normal,0);
            Check(panda.Carry.ItemThrowCooldownRemaining>0&&panda.Carry.TryLift(rat),"Opponent grab remains available during item cooldown");
            Check(panda.Carry.TryThrow(Vector3.right)&&rat.Flight.IsInFlight,"One-second opponent throw completely bypasses the item cooldown");Destroy(aimItem.gameObject);
            Stand(panda,-6,-4);Stand(rat,-4.5f,-4);panda.Stamina.Restore(3);rat.SetStatus(EAnimalStatus.Sleep,2);Check(panda.Carry.TryLift(rat),"Post-charge sleeping opponent remains liftable");panda.Carry.Tick(1.01f);
            Check(!rat.IsCarried&&!rat.Body.isKinematic&&rat.CanAct,"Default one-second hold timeout still restores the victim's free movement");
            Stand(panda,-7,-4);Stand(rat,3,-4);rat.ApplyHpDelta(1000);var damageItem=ArenaFactory.CreateItem(2001,new Vector3(2,1,-4));damageItem.LaunchCharged(panda,Vector3.right*2,3,1.45f);float hpBefore=rat.CurrentHp;damageItem.OnHitEntity(rat,rat.transform.position);
            Check(Mathf.Abs(hpBefore-rat.CurrentHp-damageItem.Definition.base_damage*1.45f)<.01f,"Full-charge physical damage is multiplied inside DamagePipeline");Destroy(damageItem.gameObject);
            int[] foods={2201,2202,2203,2204,2104};float[] heals={26,24,22,24,25};var catalog=Resources.Load<FoodMorphVisualCatalog>("FoodMorphVisualCatalog");var textures=new HashSet<Texture2D>();
            for(int i=0;i<5;i++)
            {
                var actor=actors[i];Stand(actor,-6+i*3,0);actor.ApplyHpDelta(1000);actor.ApplyHpDelta(-40);float hp=actor.CurrentHp;var food=(FoodItemBase)ArenaFactory.CreateItem(foods[i],new Vector3(-10,2,-10));food.LaunchCharged(panda,Vector3.right,3,1.45f);food.OnHitEntity(actor,actor.transform.position);
                Check(Mathf.Abs(actor.CurrentHp-hp-heals[i])<.02f&&!food.gameObject.activeSelf,"Own food "+foods[i]+" heals instead of damaging and is swallowed on hit");
                Check(actor.FoodMorphItemId==foods[i]&&actor.FoodMorphRemaining>2.45f&&_cue.Text.Contains("噎住"),"Full-charge feeding starts a 2.5-second morph and the burp cue");
                var visual=actor.GetComponentInChildren<PaperBillboardVisual>();var entry=catalog.Find(foods[i]);textures.Add(entry.Texture);yield return null;
                Check(visual.CurrentBodyTexture==entry.Texture&&visual.FaceLayer.CurrentTexture&&actor.transform.localScale==Vector3.one,"Food morph "+foods[i]+" replaces only the body texture and keeps face and physical root intact");
            }
            Check(textures.Count==5,"Five generated food-morph bodies are distinct assets");Camera.main.GetComponent<ArenaThirdPersonCamera>().SetBenchOverviewMode(true);yield return new WaitForSeconds(.7f);yield return Capture("02-five-food-morphs.png");Camera.main.GetComponent<ArenaThirdPersonCamera>().SetBenchOverviewMode(false);
            yield return new WaitForSeconds(2.6f);bool restored=true;foreach(var actor in actors)restored&=actor.FoodMorphItemId==0&&actor.GetComponentInChildren<PaperBillboardVisual>().CurrentBodyTexture==actor.GetComponentInChildren<PaperBillboardVisual>().BodyTexture;
            Check(restored,"Every morph expires and restores its original body without changing physics");
            Stand(panda,-3,0);Stand(rat,1,0);Ready(panda);rat.ApplyHpDelta(1000);rat.ApplyHpDelta(-30);float fedHp=rat.CurrentHp;
            var physicalFood=(FoodItemBase)ArenaFactory.CreateItem(2203,panda.transform.position);panda.EquipItem(physicalFood);Aim(panda,tuning.ThrowChargeTime*2,true,Vector3.right);Check(panda.Carry.TryThrow(Vector3.right),"A real full-charge food throw is released through the carry component");
            yield return new WaitForSeconds(.25f);Check(rat.CurrentHp>fedHp+21&&rat.FoodMorphItemId==2203&&!physicalFood,"Actual PhysX food collision heals and transforms the matching animal without homing");
            Stand(panda,-6,-4);Stand(rat,0,-4);rat.ApplyHpDelta(1000);int oldMorph=rat.FoodMorphItemId;var foreign=(FoodItemBase)ArenaFactory.CreateItem(2201,new Vector3(-10,2,-10));foreign.LaunchCharged(panda,Vector3.right,1,.75f);float ratHp=rat.CurrentHp;foreign.OnHitEntity(rat,rat.transform.position);
            Check(rat.CurrentHp<ratHp&&foreign.gameObject.activeSelf&&rat.FoodMorphItemId==oldMorph,"Foreign food without Iron Stomach remains an ordinary damaging projectile");Destroy(foreign.gameObject);
            Stand(rat,0,-4);rat.ApplyHpDelta(1000);rat.ApplyHpDelta(-35);rat.Stamina.TrySpend(1);ratHp=rat.CurrentHp;ArenaWorldApi.EquipActorCards(rat.EntityId,3009,0,0);foreign=(FoodItemBase)ArenaFactory.CreateItem(2201,new Vector3(-10,2,-10));foreign.LaunchCharged(panda,Vector3.right,3,1.45f);foreign.OnHitEntity(rat,rat.transform.position);
            Check(rat.CurrentHp<ratHp&&foreign.gameObject.activeSelf&&rat.FoodMorphItemId==oldMorph,"High-HP Iron Stomach no longer neutralizes or swallows foreign projectiles");Destroy(foreign.gameObject);
            ArenaWorldApi.EquipActorCards(rat.EntityId,3001,3009,0);rat.ApplyHpDelta(1-rat.CurrentHp);foreign=(FoodItemBase)ArenaFactory.CreateItem(2201,new Vector3(-10,2,-10));foreign.LaunchCharged(panda,Vector3.right,3,1.45f);foreign.OnHitEntity(rat,rat.transform.position);
            Check(Mathf.Abs(rat.CurrentHp-19)<.02f&&rat.Roguelike.PddLockRemaining==0,"Critical Iron Stomach heals eighteen at one HP without falsely triggering PDD");
            Ready(panda);panda.Attack.Tick(panda.Attack.RemainingCooldown+.001f);yield return new WaitForSeconds(.12f);
            Check(_hud.AttackCooldownRemaining==0&&_hud.ItemThrowCooldownRemaining==0,"Ready cooldown snapshots return to zero so Lua HUD leaves no idle placeholders");
            Check(Time.timeScale==clock&&Time.fixedDeltaTime==fixedStep,"Pain, launch, charge and morph preserve both global simulation clocks");Check(_warnings.Count==0,"Charge combat native runtime has zero warnings or errors");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){Cleanup();File.WriteAllText(Path.Combine(_output,"charge-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Debug.Log("[CHARGE] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);}
        private void Cleanup(){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);}
        private void OnDestroy()=>Cleanup();
    }
}
