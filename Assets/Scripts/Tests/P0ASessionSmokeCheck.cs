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
    // Opt-in built-player integration checks exercise native xLua, UGUI, PhysX and host authority.
    [DefaultExecutionOrder(1000)]
    public sealed class P0ASessionSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private AirdropSnapshot _toast;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-arenaP0ATest");if(index<0)yield break;
            _output=index+1<args.Length?args[index+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);
            Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<AirdropSnapshot>(OnToast);
            yield return new WaitForSeconds(.4f);var run=Run();
            while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}
            Complete(true,"");
        }
        private void OnToast(AirdropSnapshot s)=>_toast=s;
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private void Check(bool value,string message){if(!value)throw new Exception(message);_checks.Add(message);Debug.Log("[P0A PASS] "+message);}
        private static void Lua(string code)
        {
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString(code,"P0AIntegration");
#else
            throw new Exception("Native xLua required for P0A integration");
#endif
        }
        private void FreezeAI()
        {
            GetComponent<ArenaPlayerInput>().enabled=false;
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;
            ArenaWorld.Instance.ClearInputs();Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;
        }
        private static void Stand(AnimalEntity a,float x,float z)
        {
            a.Carry.DropAll();a.SetCarried(false);a.Flight.CancelFlight();a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);
            a.Stamina.Restore(3);a.SpecialGauge=0;a.Body.position=new Vector3(x,a.StandingHeight,z);a.transform.position=a.Body.position;a.Body.linearVelocity=Vector3.zero;a.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();
        }
        private static DamageContext Hit(AnimalEntity source,AnimalEntity target,float damage,int item=0,EDamageTag tag=EDamageTag.Physical)
        {var ctx=new DamageContext();ctx.Reset(source,target,item,damage,tag,Vector3.left,0);ctx.CanBeBlocked=false;DamagePipeline.Resolve(ctx);return ctx;}
        private static void Equip(AnimalEntity a,int first=0,int second=0,int third=0)=>ArenaWorldApi.EquipActorCards(a.EntityId,first,second,third);
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;var match=GameEntry.Instance.Match;var lua=XLuaManager.Instance;var net=GameEntry.Instance.NetService;
            FreezeAI();var view=GetComponent<CardDraftView>();
            Check(lua.IsLuaActive&&!GameEntry.LegacyValidation,"P0A runs with native xLua and the production progression path");
            Check(world.Animals.Count==5&&match.TotalRounds==3&&match.CurrentRound==1,"Default match creates player plus four AI and three rounds");
            Check(match.CurrentPhase==EMatchPhase.CardDraft&&view.IsOpen&&ArenaCameraUiFocus.IsAnyOpen,"A visible draft popup opens and releases the orbit cursor before combat");
            var unique=new HashSet<int>(match.OfferedCards);Check(unique.Count==3&&!unique.Contains(0),"Lua offers three distinct cards from the eight-card pool");
            foreach(var a in world.Animals)if(a.EntityId>1)Check(a.EquippedCardIds.Count==1,"AI "+a.EntityId+" receives one working card before combat");
            Check(world.LocalPlayer.EquippedCardIds.Count==0&&world.LocalPlayer.Body.isKinematic,"Draft freezes physical combat and waits for the player's choice");
            net.SubmitCardDraft(match.DraftId-1,new[]{match.OfferedCards[0],match.OfferedCards[1],match.OfferedCards[2]});
            Check(match.CurrentPhase==EMatchPhase.CardDraft,"Host rejects a stale draft epoch");
            net.SubmitCardDraft(match.DraftId,new[]{3001,3001,3002});net.SubmitCardDraft(match.DraftId,new[]{3003,3004,3016});
            Check(match.CurrentPhase==EMatchPhase.CardDraft,"Host rejects duplicate and unavailable cards");
            var collector=UIManager.Instance.GetLayerRoot(EUILayer.Popup).GetComponentInChildren<UIReferenceCollector>(true);
            Check(collector.Get<Button>("Card0")&&collector.Get<Button>("Card1")&&collector.Get<Button>("Card2"),"The real popup contains exactly three primary choices");
            int chosen=match.OfferedCards[0];yield return Capture("01-three-choose-one.png");
            collector.Get<Button>("Card0").onClick.Invoke();
            Check(world.InCombat&&world.LocalPlayer.EquippedCardIds.Count==1&&world.LocalPlayer.EquippedCardIds.Contains(chosen),"A single real UGUI click immediately equips one card and enters combat");
            Check(!view.IsOpen&&!world.LocalPlayer.Body.isKinematic,"Confirmation closes popup and restores dynamic physical combat");
            for(int i=0;i<world.Animals.Count;i++){Equip(world.Animals[i]);Stand(world.Animals[i],-8+i*4,5);}
            var panda=world.LocalPlayer;var rat=world.Animals[1];Stand(panda,0,0);Stand(rat,6,0);
            Check(panda.GetComponentInChildren<PaperBillboardVisual>()&&panda.transform.localScale==Vector3.one,"Existing modular 2.5D paper visuals retain unit physical roots");
            Equip(panda,3001);float hp=panda.CurrentHp;float size=panda.GameplayScale;Hit(rat,panda,hp*.75f);
            Check(Mathf.Abs(panda.CurrentHp-hp*.5f)<.01f&&Mathf.Abs(panda.GameplayScale-size*.9f)<.01f,"3001 caps a large hit to half current HP and shrinks physical size by 10 percent");
            for(int i=0;i<12;i++)Hit(rat,panda,1000);
            Check(panda.IsAlive&&Mathf.Abs(panda.CurrentHp-1)<.001f&&panda.Roguelike.PddLockRemaining>0,"3001 protects the last HP only inside its active timed window");
            panda.ApplyHpDelta(1000);Equip(panda,3001,3002);hp=panda.CurrentHp;Hit(rat,panda,hp*.45f);
            Check(Mathf.Abs(panda.CurrentHp-hp*.5f)<.01f,"Half-HP defence runs after vampire vulnerability regardless of card order");
            panda.ApplyHpDelta(1000);Equip(panda,3001);Equip(rat,3002);rat.ApplyHpDelta(-40);float ratHp=rat.CurrentHp;hp=panda.CurrentHp;
            Hit(rat,panda,hp*.75f);Check(Mathf.Abs(rat.CurrentHp-Mathf.Min(rat.MaxHp,ratHp+hp*.5f*.6f))<.01f,"3002 leeches 60 percent of damage actually resolved after target shields");
            Equip(panda);Equip(rat);Stand(panda,0,0);Stand(rat,6,0);
            float normal=OpponentThrowBallistics.DistanceFor(rat,panda);Equip(rat,3006);
            Check(normal<12&&Mathf.Abs(rat.MaxHoldOpponentDuration-2)<.01f&&OpponentThrowBallistics.DistanceFor(rat,panda)==12,"3006 extends hold to two seconds and overrides target mass for 12m throws");
            Stand(panda,1.4f,0);Stand(rat,0,0);panda.SetStatus(EAnimalStatus.Stun,3);
            Check(rat.Carry.TryPickup()&&rat.Carry.HoldDuration==2&&rat.Carry.OpponentThrowDistance==12,"Wesker card changes the real carry window and its trajectory preview");
            rat.Carry.Tick(2.01f);Check(!panda.IsCarried&&!panda.Body.isKinematic&&panda.CanAct,"The extended window still forcibly releases a held opponent with full control");
            Equip(rat);Check(rat.MaxHoldOpponentDuration==1&&OpponentThrowBallistics.DistanceFor(rat,panda)<12,"Unequipping Wesker restores the original one-second mass-limited rules");
            Stand(panda,0,0);Stand(rat,7,0);Equip(panda,3009);panda.ApplyHpDelta(1000);panda.ApplyHpDelta(-50);panda.Stamina.TrySpend(2);hp=panda.CurrentHp;
            foreach(int id in new[]{2102,2103,2004})
            {
                var ctx=new DamageContext();ctx.Reset(rat,panda,id,20,EDamageTag.Debt,Vector3.left,12);ctx.CanBeBlocked=false;ctx.StatusToApply=EAnimalStatus.Fear;ctx.StatusDuration=3;DamagePipeline.Resolve(ctx);
                Check(ctx.FinalDamage>0&&ctx.HealTargetAmount==0&&ctx.RestoreTargetStamina==0&&!ctx.SuppressDebt&&panda.Debt.IsActive&&panda.HasStatus(EAnimalStatus.Fear),"3009 no longer permanently cancels negative item "+id+" damage or control");
            }
            Check(panda.CurrentHp<hp&&panda.Stamina.CurrentStamina==1,"Non-food hits consume real HP without granting free stamina through Iron");panda.Debt.Clear();Stand(panda,0,0);panda.ApplyHpDelta(1000);
            Equip(panda,3013);panda.SetStatus(EAnimalStatus.Stun,10);panda.Body.linearVelocity=Vector3.zero;panda.ApplyKnockback(Vector3.right,20);
            Check(panda.Roguelike.PreventKnockback&&panda.Body.linearVelocity.sqrMagnitude<.001f,"3013 blocks physical knockback while stunned");
            int items=world.Items.Count;lua.AdvanceGameplay(1.15f);
            Check(world.Items.Count==items+1,"3013 spawns a real banana or durian after one second incapacitated");
            panda.SetStatus(EAnimalStatus.Normal,0);Check(!panda.Roguelike.PreventKnockback,"Lie-flat knockback immunity clears immediately when control returns");
            Equip(panda,3012);Stand(panda,0,0);items=world.Items.Count;
            Check(panda.Movement.TryDodge(),"Original stamina-driven dodge remains available");
            Check(world.Items.Count==items+1&&world.Items[world.Items.Count-1] is BananaPeelItem,"3012 creates a physical banana on a real dodge");
            LuaCombatBridge.OnDodgeOrKnockback(panda,1);Check(world.Items.Count==items+1,"Dodge and heavy knockback share the same three-second banana cooldown");
            lua.AdvanceGameplay(3.1f);LuaCombatBridge.OnDodgeOrKnockback(panda,1);Check(world.Items.Count==items+2,"Banana escape becomes available again after its Lua cooldown");
            // Keep this knockback fixture alive through four chair hits; eliminated actors now correctly stop all motion on the bench.
            for(int i=world.Items.Count-1;i>=0;i--){var loose=world.Items[i];if(loose&&!loose.IsHeld){world.UnregisterItem(loose);loose.gameObject.SetActive(false);Destroy(loose.gameObject);}}
            yield return new WaitForFixedUpdate();
            Stand(panda,0,0);Stand(rat,3.2f,0);Equip(panda,3005);Equip(rat,3001);rat.ApplyHpDelta(1000);
            var chair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,new Vector3(0,1,0));panda.EquipItem(chair);
            Check(chair.CurrentDurability==5,"3005 adds two durability to the three-hit chair");
            panda.Carry.DropAll();panda.EquipItem(chair);Check(chair.CurrentDurability==5,"Repeatedly dropping and picking up the same chair cannot farm durability");
            int chairUses=chair.CurrentDurability;for(int i=0;i<chairUses;i++){chair.TryMeleeAttack(panda);yield return new WaitForSeconds(.14f);}
            yield return new WaitForFixedUpdate();yield return null;
            Check(panda.HeldItem==null&&rat.IsAlive&&rat.Body.linearVelocity.magnitude>1,"Chair break hits a live target at 3.2m, beyond melee reach but inside its 3.5m shockwave, and releases the weapon");
            Equip(rat);rat.ApplyHpDelta(1000);
            Stand(panda,0,0);Stand(rat,7,0);Equip(panda,3014);hp=panda.CurrentHp;
            var slam=Hit(rat,panda,28,0,EDamageTag.WallSlam);Check(slam.FinalDamage==0&&panda.CurrentHp==hp&&panda.Body.linearVelocity.x< -17,"3014 cancels wall damage and applies a strong inward normal rebound");
            slam=Hit(rat,panda,28,0,EDamageTag.WallSlam);Check(slam.FinalDamage==28,"Wall spring does not retrigger during its ten-second cooldown");
            lua.AdvanceGameplay(10.1f);slam=Hit(rat,panda,28,0,EDamageTag.WallSlam);Check(slam.FinalDamage==0,"Wall spring re-arms after ten seconds");
            // Reset only Lua's scheduler so the warning timing is measured independently.
            Lua("require('GameMode.ArenaAirdrops').Reset()");items=world.Items.Count;
            lua.AdvanceGameplay(15.1f);Check(!_toast.Visible,"Fifteen seconds of combat does not schedule a random airdrop");
            lua.AdvanceGameplay(1.6f);Check(!_toast.Warning,"There is no forced warning without an elimination");
            lua.AdvanceGameplay(.5f);Check(!_toast.Visible,"The removed timer loop stays silent after seventeen seconds");
            // Supplies now respect live quotas. Isolate each legacy diagnostic batch
            // rather than relying on unlimited drops on top of older card projectiles.
            for(int i=world.Items.Count-1;i>=0;i--){var loose=world.Items[i];if(loose&&!loose.IsHeld){world.UnregisterItem(loose);loose.gameObject.SetActive(false);Destroy(loose.gameObject);}}
            Lua("require('GameMode.ArenaAirdrops').Reset();require('GameMode.ArenaAirdrops').Execute(1)");items=world.Items.Count;
            Check(items>=3&&world.Items[items-1].ItemConfigId==2001&&!world.Items[items-3].IsFlying&&world.Items[items-3].Body.linearVelocity.y<0,"Chair sale supplies three falling pickups without marking them as player projectiles");
            int gas=FindObjectsByType<SmellZone>(FindObjectsSortMode.None).Length;
            foreach(var a in world.Animals){Equip(a,3001,3009);a.ApplyHpDelta(1000);}
            for(int i=world.Items.Count-1;i>=0;i--){var loose=world.Items[i];if(loose&&!loose.IsHeld){world.UnregisterItem(loose);loose.gameObject.SetActive(false);Destroy(loose.gameObject);}}items=world.Items.Count;
            Lua("require('GameMode.ArenaAirdrops').Execute(2)");Check(world.Items.Count==items+4,"Durian rain drops four real throwable durians");
            yield return new WaitForSeconds(1.8f);int intact=0;foreach(var item in world.Items)if(item is DurianItem fruit&&!fruit.HasBurst&&fruit.IsAvailable&&fruit.RemainingHits==2)intact++;
            Check(intact>=4&&FindObjectsByType<SmellZone>(FindObjectsSortMode.None).Length==gas,"Four supplied durians land intact and pickable; only genuine player misses burst on the floor");
            Stand(panda,-5,-5);Stand(rat,5,-5);Equip(panda);Equip(rat);panda.ApplyHpDelta(1000);panda.ApplyHpDelta(-40);hp=panda.CurrentHp;
            Lua("require('GameMode.ArenaAirdrops').Execute(3)");var reversed=Hit(rat,panda,20);
            Check(reversed.FinalDamage==0&&panda.CurrentHp>hp&&reversed.KnockbackForce==2,"Damage reversal heals the defender and applies only a small push");
            lua.AdvanceGameplay(5.1f);Check(Hit(rat,panda,10).FinalDamage==10,"Damage reversal expires after five seconds");
            Lua("require('GameMode.ArenaAirdrops').Execute(4)");var ball=FindFirstObjectByType<ArenaBuffPickup>();
            Check(ball&&ball.Root.GetComponent<Rigidbody>()&&!ball.Root.GetComponent<Rigidbody>().isKinematic,"Carnival event creates a dynamic glowing pickup ball");
            Stand(panda,0,0);panda.Body.position=new Vector3(0,1,0);ball.Root.GetComponent<Rigidbody>().position=panda.Body.position;Physics.SyncTransforms();
            yield return new WaitForFixedUpdate();yield return null;
            Check(panda.Roguelike.InfiniteStamina&&panda.Roguelike.CarnivalBuffRemaining>4.8f,"Physical first contact grants the five-second carnival buff through Lua");
            Check(!rat.Roguelike.InfiniteStamina,"Only the first animal to contact the carnival ball receives its buff");
            float stamina=panda.Stamina.CurrentStamina;for(int i=0;i<6;i++)Check(panda.Stamina.TrySpend(2),"Carnival stamina can fund repeated heavy actions #"+i);
            Check(panda.Stamina.CurrentStamina==stamina,"Infinite stamina does not drain the three physical segments");
            hp=panda.CurrentHp;Hit(rat,panda,1000);Check(panda.IsAlive&&Mathf.Abs(panda.CurrentHp-hp*.5f)<.01f,"Carnival ball supplies a temporary half-HP shield without equipping card 3001");
            lua.AdvanceGameplay(6.1f);Check(!panda.Roguelike.InfiniteStamina&&panda.Roguelike.CarnivalBuffRemaining==0,"Carnival buff expires and restores normal stamina rules");
            world.UpdateBoundary(15);Check(Mathf.Abs(world.Radius-11.25f)<.01f,"Final 30-second ring shrinks continuously through its midpoint");
            world.UpdateBoundary(0);Physics.SyncTransforms();int walls=0;var boundary=FindFirstObjectByType<ArenaBoundaryComp>();
            for(int degree=0;degree<360;degree++){var dir=Quaternion.Euler(0,degree,0)*Vector3.forward;if(Physics.Raycast(Vector3.up*2,dir,9.5f,1<<ArenaBoundaryComp.WallLayer))walls++;}
            Check(world.Radius==8.5f&&boundary.Radius==8.5f&&walls==360,"Final 8.5m ring retains uninterrupted physical wall collision in all 360 directions");
            world.StartRound(1001,4);FreezeAI();lua.DraftAction(view,-1);
            Check(match.CurrentRound==1&&world.Animals.TrueForAll(a=>a.IsAlive),"A fresh ranking fixture starts with all five animals alive after hazardous item tests");
            // Elimination order is deterministic; repeated completion must not duplicate points.
            for(int i=world.Animals.Count-1;i>=1;i--)world.Animals[i].ApplyHpDelta(-10000);
            match.NotifyRoundFinished(1);match.NotifyRoundFinished(1);
            Check(match.CurrentPhase==EMatchPhase.RoundEnd&&match.Scores[1]==5&&match.Scores[2]==3&&match.Scores[5]==0,"First-round elimination order awards 5/3/2/1/0 exactly once: "+string.Join(",",match.Scores));
            yield return Capture("02-round-ranking.png");int epoch=match.DraftId;var previous=world.LocalPlayer.EquippedCardIds.ToArray();
            match.Tick(6);FreezeAI();Check(match.CurrentRound==2&&match.CurrentPhase==EMatchPhase.CardDraft&&match.DraftId>epoch,"Round-end timer automatically starts a fresh second draft");
            Check(world.Radius==14&&world.LocalPlayer.CurrentHp==world.LocalPlayer.MaxHp&&match.Scores[1]==5,"Next round resets arena, HP and spawned objects while retaining cumulative scores");
            lua.DraftAction(view,-1);Check(world.InCombat&&world.LocalPlayer.EquippedCardIds.Count==2,"Second round retains its first card and adds one new pick");
            FreezeAI();for(int i=4;i>=1;i--)world.Animals[i].ApplyHpDelta(-10000);match.NotifyRoundFinished(1);match.AdvanceRound();FreezeAI();
            Check(match.CurrentRound==3&&match.CurrentPhase==EMatchPhase.CardDraft,"Third round receives its own three-card progressive draft");
            lua.DraftAction(view,-1);FreezeAI();for(int i=4;i>=1;i--)world.Animals[i].ApplyHpDelta(-10000);match.NotifyRoundFinished(1);
            Check(match.CurrentPhase==EMatchPhase.MatchSummary&&match.Scores[1]==15&&match.Scores[2]==9,"Three completed rounds enter final summary with cumulative scores 15 and 9");
            match.Tick(100);Check(match.CurrentRound==3&&match.CurrentPhase==EMatchPhase.MatchSummary,"Final summary remains stable and never starts a fourth round");
            yield return new WaitForSeconds(.2f);yield return Capture("03-match-summary.png");
            Check(_warnings.Count==0,"P0A native runtime reports no warnings or errors");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();
            camera.targetTexture=rt;foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);
            foreach(var canvas in canvases){canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error)
        {
            Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AirdropSnapshot>(OnToast);
            File.WriteAllText(Path.Combine(_output,"p0a-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));
            Debug.Log("[P0A] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);
        }
        private void OnDestroy(){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AirdropSnapshot>(OnToast);}
    }
}
