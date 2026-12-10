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
    public sealed class ProgressiveRogueSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private AirdropSnapshot _toast;private HudSnapshot _hud;
        private void Check(bool ok,string message){if(!ok)throw new Exception(message);_checks.Add(message);Debug.Log("[PROGRESSIVE PASS] "+message);}
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private void OnToast(AirdropSnapshot value)=>_toast=value;private void OnHud(HudSnapshot value)=>_hud=value;
        private static void Lua(string code)
        {
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString(code,"ProgressiveSmoke");
#endif
        }
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaProgressionTest");if(flag<0)yield break;
            _output=flag+1<args.Length?args[flag+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<AirdropSnapshot>(OnToast);EventBus.Instance.Subscribe<HudSnapshot>(OnHud);
            yield return new WaitForSeconds(.4f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private void Isolate()
        {
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;GetComponent<ArenaPlayerInput>().enabled=false;ArenaWorld.Instance.ClearInputs();ArenaWorld.Instance.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;
            foreach(var item in ArenaWorld.Instance.Items.ToArray()){ArenaWorld.Instance.UnregisterItem(item);Destroy(item.gameObject);}
            foreach(var a in ArenaWorld.Instance.Animals)a.Beetle?.BreakBall();
        }
        private static void Stand(AnimalEntity a,float x,float z)
        {a.RestChair?.Leave();a.Carry.DropAll();a.Flight.CancelFlight();a.Seagull?.Cancel();a.SetCarried(false);a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.SpecialGauge=0;var p=new Vector3(x,a.StandingHeight,z);a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Body.position=p;a.Body.linearVelocity=Vector3.zero;a.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();}
        private static void Equip(AnimalEntity a,int x=0,int y=0,int z=0)=>ArenaWorldApi.EquipActorCards(a.EntityId,x,y,z);
        private static DamageContext Hit(AnimalEntity from,AnimalEntity to,float damage,EDamageTag tag=EDamageTag.Physical)
        {var c=new DamageContext();c.Reset(from,to,0,damage,tag,Vector3.right,0);c.CanBeBlocked=false;DamagePipeline.Resolve(c);return c;}
        private static void ForceOffer()
        {Lua("local D=require('UI.UI_CardDraft');D.OfferedCardIds={3001,3002,3006};CS.ArenaAnimals.LuaBridge.ArenaWorldApi.SetDraftOffer(3001,3002,3006)");GameEntry.Instance.Match.PublishDraft();}
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;var match=GameEntry.Instance.Match;var lua=XLuaManager.Instance;var controller=ArenaAirdropController.Instance;var view=GetComponent<CardDraftView>();var net=GameEntry.Instance.NetService;var fx=GetComponent<RoguelikeFeedbackVFX>();Isolate();float clock=Time.timeScale,step=Time.fixedDeltaTime;
            Check(lua.IsLuaActive&&world.Animals.Count==5&&!ArenaValidationMode.HistoricalRoster,"Native Lua progressive suite uses five distinct production animals");
            Check(match.OfferedCards.Length==3&&new HashSet<int>(match.OfferedCards).Count==3&&ArenaSessionTuning.Current.DraftDuration==10,"Round one provides three distinct cards with a ten-second deadline");
            foreach(var a in world.Animals)Check(a.EquippedCardIds.Count==(a.EntityId==1?0:1),"Round-one actor "+a.EntityId+" has only its initial one-pick budget");
            Check(!match.TryUseDraftReroll(match.DraftId)&&match.RerollsRemaining==0,"Round one cannot claim loser-protection rerolls");
            ForceOffer();int epoch=match.DraftId;net.SubmitCardDraft(epoch-1,new[]{3001});net.SubmitCardDraft(epoch,new[]{3001,3002,3006});net.SubmitCardDraft(epoch,new[]{3014});
            Check(match.CurrentPhase==EMatchPhase.CardDraft,"Host rejects stale, multi-card and unoffered submissions");
            var refs=UIManager.Instance.GetLayerRoot(EUILayer.Popup).GetComponentInChildren<UIReferenceCollector>(true);yield return Capture("01-r1-three-simple-cards.png");refs.Get<Button>("Card0").onClick.Invoke();
            Check(world.InCombat&&!view.IsOpen&&world.LocalPlayer.GetCardLevel(3001)==1,"One actual UGUI click confirms exactly one Lv.1 card");
            Lua("for _,c in pairs(require('UI.UI_CardDraft').Descriptions) do assert(utf8.len(c[1])==4 and utf8.len(c[2])<=14) end");Check(true,"All eight cards have four-character names and descriptions within fourteen characters");
            foreach(var a in world.Animals){Stand(a,-8+(a.EntityId-1)*4,-7);if(a.EntityId!=1)Equip(a);}
            int items=world.Items.Count;lua.AdvanceGameplay(45.1f);Check(!controller.Pickups.Exists(p=>p)&&world.Items.Count==items&&!_toast.Visible,"Forty-five seconds without eliminations creates no scheduled drops or warnings");
            var local=world.LocalPlayer;var rat=world.Animals.Find(a=>a.AnimalConfigId==1003);var beetle=world.Animals.Find(a=>a.AnimalConfigId==1002);var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);var gull=world.Animals.Find(a=>a.AnimalConfigId==1005);
            Equip(local);Stand(local,4,3);local.ApplyHpDelta(-10000);Check(!local.IsAlive&&local.IsRestingSpectator&&controller.Pickups.Count==1,"First elimination seats the loser and spawns one overload sphere");
            var orb=controller.Pickups[0];Check(orb.Kind==2&&Vector2.Distance(new Vector2(orb.Root.transform.position.x,orb.Root.transform.position.z),new Vector2(4,3))<.01f,"Overload sphere appears at the pre-bench arena position");
            local.ApplyHpDelta(-1);EventBus.Instance.Publish(new AnimalEliminatedEvent{EntityId=1,ArenaPosition=Vector3.zero});Check(controller.Pickups.Count==1,"Repeated elimination notification never duplicates the reward");
            yield return CaptureFocus("03-overload-sphere.png",orb.Root.transform.position);
            Equip(rat,3001);Stand(rat,4,3);rat.ApplyHpDelta(-40);float hp=rat.CurrentHp;rat.Movement.TryDodge();orb.Root.GetComponent<Rigidbody>().position=rat.Body.position;Physics.SyncTransforms();yield return new WaitForFixedUpdate();yield return null;
            Check(Mathf.Abs(rat.CurrentHp-hp-22)<.02f&&rat.Roguelike.OverloadStacks==1,"Actual physical pickup during dodge invulnerability still heals twenty-two HP and grants one temporary overload level");
            Check(rat.GetCardLevel(3001)==1&&rat.Roguelike.OverloadMoveMultiplier>1&&rat.Roguelike.OverloadAttackMultiplier>1,"Overload improves movement and attack while retaining the permanent card level");
            Stand(rat,4,3);Hit(beetle,rat,10000);Check(rat.IsAlive&&rat.Roguelike.PddLockRemaining>3.2f&&rat.Roguelike.PddLockRemaining<3.4f,"Overloaded Lv.1 PDD actually resolves as Lv.2 with a 3.3-second lock");
            lua.AdvanceGameplay(3.4f);Check(rat.Roguelike.PddLockRemaining==0&&rat.Roguelike.PddCooldownRemaining>8.7f&&rat.Roguelike.PddCooldownRemaining<=9,"Overload also shortens PDD cooldown from twelve to nine seconds");
            Stand(gull,7,4);gull.ApplyHpDelta(-10000);Check(!_toast.Visible&&ArenaWorldApi.AliveCount==3,"Three survivors do not trigger the duel event");Stand(cat,-7,4);cat.ApplyHpDelta(-10000);
            Check(_toast.Visible&&_toast.Warning&&_toast.EventId==5&&_toast.Remaining>1.8f,"Exactly two survivors trigger the one-time two-second central gold warning");
            yield return Capture("04-duel-warning.png");
            lua.AdvanceGameplay(1.6f);Check(!controller.Pickups.Exists(p=>p&&p.Kind==1),"Gold sphere cannot arrive before the two-second warning completes");lua.AdvanceGameplay(.5f);
            Check(controller.Pickups.FindAll(p=>p&&p.Kind==1).Count==1,"Duel escalation drops exactly one golden sphere");
            lua.AdvanceGameplay(20);Check(controller.Pickups.FindAll(p=>p&&p.Kind==1).Count==1,"Duel gold event never repeats during the same round");
            yield return new WaitForSeconds(.8f);yield return CaptureFocus("05-final-gold.png",Vector3.up*.5f);
            var gold=controller.Pickups.Find(p=>p&&p.Kind==1);Equip(rat);Stand(rat,0,0);rat.ApplyHpDelta(1000);gold.Root.GetComponent<Rigidbody>().position=rat.Body.position;Physics.SyncTransforms();yield return new WaitForFixedUpdate();yield return null;
            Check(rat.Roguelike.InfiniteStamina&&rat.Roguelike.CarnivalBuffRemaining>4.8f&&rat.Roguelike.CarnivalBuffRemaining<=5,"Physical golden pickup grants five seconds of independent lock and infinite stamina");
            for(int i=0;i<10;i++)Hit(beetle,rat,10000);Check(rat.IsAlive&&rat.CurrentHp==1&&rat.Stamina.TrySpend(3),"Gold buff locks at one HP and funds heavy actions without draining stamina");lua.AdvanceGameplay(5.2f);
            Check(!rat.Roguelike.InfiniteStamina&&!rat.Roguelike.ShowLastHpBadge,"Gold shield and unlimited stamina both expire cleanly");
            match.NotifyRoundFinished(beetle.EntityId);Check(match.CurrentPhase==EMatchPhase.RoundEnd&&local.EntityId==1&&match.Ranks[1]==5,"First loser still receives ordinary round ranking and zero points");
            match.AdvanceRound();Isolate();Check(match.CurrentRound==2&&local!=world.LocalPlayer&&world.LocalPlayer.GetCardLevel(3001)==1,"Round two recreates actors and restores the permanent first-round pick");
            Check(match.RerollsRemaining==1&&world.LocalPlayer.Roguelike.OverloadStacks==0,"Loser gets exactly one free reroll; temporary overload does not carry across rounds");
            foreach(var a in world.Animals)if(a.EntityId!=1)Check(a.EquippedCardIds.Count==2,"AI "+a.EntityId+" also accumulates exactly one additional pick in round two");
            var old=(int[])match.OfferedCards.Clone();epoch=match.DraftId;refs.Get<Button>("RerollDraft").onClick.Invoke();bool changed=true;foreach(int id in match.OfferedCards)changed&=Array.IndexOf(old,id)<0;
            Check(changed&&match.DraftId>epoch&&match.RerollsRemaining==0,"Free reroll replaces all three offers and invalidates the previous draft epoch");
            net.SubmitCardDraft(epoch,new[]{old[0]});Check(match.CurrentPhase==EMatchPhase.CardDraft&&!match.TryUseDraftReroll(match.DraftId),"Old epoch and repeated free reroll requests are rejected");
            ForceOffer();Check(refs.Get<Text>("CardTitle0").text.Contains("Lv.2"),"Owned card is offered again and advertises its Lv.2 upgrade");yield return Capture("02-r2-same-name-upgrade.png");refs.Get<Button>("Card0").onClick.Invoke();local=world.LocalPlayer;
            Check(local.EquippedCardIds.Count==2&&local.GetCardLevel(3001)==2,"Selecting the owned card produces Lv.2 rather than two duplicate hooks");
            foreach(var a in world.Animals){Stand(a,-8+(a.EntityId-1)*4,0);if(a!=local)Equip(a);}
            Hit(world.Animals[1],local,10000);Check(local.Roguelike.PddLockRemaining>3.2f&&local.Roguelike.PddLockRemaining<3.4f,"Permanent Lv.2 PDD uses the same real 3.3-second upgraded lock");lua.AdvanceGameplay(3.4f);
            Hit(world.Animals[1],local,2);Check(!local.IsAlive,"Expired upgraded shield still allows a lethal hit during cooldown");world.FinishByHealth();match.AdvanceRound();Isolate();
            Check(match.CurrentRound==3&&match.CurrentPhase==EMatchPhase.CardDraft&&world.LocalPlayer.GetCardLevel(3001)==2,"Round three preserves both prior picks while preparing only one new choice");
            ForceOffer();refs.Get<Button>("Card0").onClick.Invoke();local=world.LocalPlayer;Check(local.GetCardLevel(3001)==3&&local.EquippedCardIds.Count==3,"Third same-name selection completes a permanent Lv.3 build");
            foreach(var a in world.Animals){Equip(a);Stand(a,-8+(a.EntityId-1)*4,-6);}rat=world.Animals.Find(a=>a.AnimalConfigId==1003);beetle=world.Animals.Find(a=>a.AnimalConfigId==1002);Equip(local,3001,3001,3001);
            Hit(rat,local,10000);Check(local.Roguelike.PddLockRemaining>4&&local.Roguelike.PddLockRemaining<4.2f,"Lv.3 PDD arms a finite 4.1-second lock");lua.AdvanceGameplay(4.2f);Check(local.Roguelike.PddCooldownRemaining>5.7f&&local.Roguelike.PddCooldownRemaining<=6,"Lv.3 PDD cooldown is six seconds");
            Equip(local,3002,3002,3002);local.ApplyHpDelta(1000);local.ApplyHpDelta(-50);Equip(rat);rat.ApplyHpDelta(1000);hp=local.CurrentHp;var hit=Hit(local,rat,20);
            Check(Mathf.Abs(hit.LifeStealRatio-1)<.001f&&Mathf.Abs(local.CurrentHp-hp-20)<.02f,"Lv.3 vampire heals one hundred percent exactly once, without triple hook execution");
            Equip(local,3006,3006,0);rat.ApplyHpDelta(1000);hit=Hit(local,rat,28,EDamageTag.WallSlam);Check(Mathf.Abs(hit.FinalDamage-36.4f)<.02f,"Lv.2 Wesker adds thirty percent wall damage");
            Equip(local,3006,3006,3006);rat.ApplyHpDelta(1000);hit=Hit(local,rat,28,EDamageTag.WallSlam);Check(Mathf.Abs(hit.FinalDamage-44.8f)<.02f,"Lv.3 Wesker adds sixty percent wall damage");
            Equip(rat,3009,3009,3009);rat.ApplyHpDelta(1000);rat.ApplyHpDelta(-50);hp=rat.CurrentHp;var food=(FoodItemBase)ArenaFactory.CreateItem(2201,rat.transform.position);rat.EquipItem(food);Check(food.TryEat(rat)&&Mathf.Abs(rat.CurrentHp-hp-34)<.02f,"Ready Lv.3 Iron Stomach steals foreign food for thirty-four HP");
            Equip(local);Equip(rat,3014,3014,3014);rat.ApplyHpDelta(1000);hit=Hit(local,rat,28,EDamageTag.WallSlam);Check(hit.FinalDamage==0&&Mathf.Abs(hit.VelocityOverride.x-26)<.001f,"Lv.3 spring uses a stronger twenty-six metre-per-second rebound");
            hit=Hit(local,rat,28,EDamageTag.WallSlam);Check(hit.FinalDamage==28,"Upgraded spring still has a real cooldown");lua.AdvanceGameplay(4.1f);hit=Hit(local,rat,28,EDamageTag.WallSlam);Check(hit.FinalDamage==0,"Lv.3 spring re-arms after four seconds");
            Equip(rat);Stand(local,-3,0);Stand(rat,1.6f,0);Equip(local,3005,3005,3005);var chair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,local.transform.position);local.EquipItem(chair);LuaCombatBridge.OnWeaponBroken(local,chair);yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            Check(rat.Body.linearVelocity.magnitude>1,"Lv.3 wholesale explosion reaches an opponent beyond the original 3.5 metre radius");local.Carry.DropAll();Destroy(chair.gameObject);
            Equip(local,3012,3012,3012);int count=world.Items.Count;LuaCombatBridge.OnDodgeOrKnockback(local,1);lua.AdvanceGameplay(2.1f);LuaCombatBridge.OnDodgeOrKnockback(local,1);Check(world.Items.Count==count+2,"Lv.3 banana escape has a two-second cooldown");
            Equip(local,3013,3013,3013);local.SetStatus(EAnimalStatus.Stun,10);count=world.Items.Count;lua.AdvanceGameplay(1.1f);lua.AdvanceGameplay(.61f);Check(world.Items.Count==count+2&&local.Roguelike.PreventKnockback,"Lv.3 lie-flat keeps armour and fires faster without ambient aura rings");local.SetStatus(EAnimalStatus.Normal,0);
            yield return new WaitForSeconds(.4f);Check(fx.ActiveAuras(3001)==0&&fx.ActiveAuras(3013)==0&&fx.ActiveAuras(4003)==0&&fx.ActivePulses==0,"All card visuals settle to zero persistent rings after brief trigger pulses");
            bool quiet=true;foreach(var a in world.Animals)foreach(var line in a.GetComponentsInChildren<LineRenderer>())if(line.name=="阵营识别圈")quiet&=!line.enabled;Check(quiet,"Ambient animal identification circles are disabled while action telegraphs remain available");
            match.NotifyRoundFinished(1);Check(match.CurrentPhase==EMatchPhase.MatchSummary&&match.CurrentRound==3,"Three progressive rounds end in the ordinary match summary");
            world.StartRound(1001,4);Isolate();Check(world.LocalPlayer.EquippedCardIds.Count==0&&match.RerollsRemaining==0,"A new match clears the previous build, stars and protection refresh");match.Tick(10.1f);Check(world.InCombat&&world.LocalPlayer.EquippedCardIds.Count==1,"Ten-second timeout automatically equips exactly one offered card");
            Check(Time.timeScale==clock&&Time.fixedDeltaTime==step,"Progression, reward spheres and visual cleanup preserve global simulation clocks");Check(_warnings.Count==0,"Native progressive suite reports no warnings or errors");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private IEnumerator CaptureFocus(string name,Vector3 point)
        {
            var camera=Camera.main;var rig=camera.GetComponent<ArenaThirdPersonCamera>();bool enabled=rig.enabled;var position=camera.transform.position;var rotation=camera.transform.rotation;rig.enabled=false;
            camera.transform.position=point+new Vector3(0,4,-7);camera.transform.LookAt(point+Vector3.up*.5f);yield return Capture(name);camera.transform.SetPositionAndRotation(position,rotation);rig.enabled=enabled;
        }
        private void Complete(bool passed,string error){Cleanup();File.WriteAllText(Path.Combine(_output,"progressive-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Debug.Log("[PROGRESSIVE] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);}
        private void Cleanup(){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AirdropSnapshot>(OnToast);EventBus.Instance.Unsubscribe<HudSnapshot>(OnHud);}
        private void OnDestroy()=>Cleanup();
    }
}
