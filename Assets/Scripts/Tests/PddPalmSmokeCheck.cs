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
    [DefaultExecutionOrder(1200)]
    public sealed class PddPalmSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;public int fanPixels;public float maxLunge,maxLean,maxHeavyScale;}
        private readonly List<string> _checks=new(),_warnings=new();private readonly List<CardTriggeredEvent> _cues=new();private string _output;
        private AnimalAttackEvent _attack;private int _hits,_fanPixels;private float _maxLunge,_maxLean,_maxHeavy;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaPddPalmTest");if(flag<0)yield break;
            _output=flag+1<args.Length?args[flag+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;
            EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Subscribe<CardTriggeredEvent>(OnCue);
            yield return new WaitForSeconds(.4f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private void OnLog(string message,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(message);}
        private void OnAttack(AnimalAttackEvent e)=>_attack=e;private void OnHit(HitFeedbackEvent e)=>_hits++;private void OnCue(CardTriggeredEvent e)=>_cues.Add(e);
        private void Check(bool condition,string message){if(!condition)throw new Exception(message);_checks.Add(message);Debug.Log("[PddPalm PASS] "+message);}
        private static void Equip(AnimalEntity actor,int a=0,int b=0,int c=0)=>ArenaWorldApi.EquipActorCards(actor.EntityId,a,b,c);
        private static DamageContext Hit(AnimalEntity source,AnimalEntity target,float amount)
        {var context=new DamageContext();context.Reset(source,target,0,amount,EDamageTag.Physical,Vector3.forward,0);context.CanBeBlocked=false;context.HitPoint=target.transform.position;DamagePipeline.Resolve(context);return context;}
        private static void Lua(string code)
        {
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString(code,"PddPalmIntegration");
#else
            throw new Exception("Native xLua required");
#endif
        }
        private void DisableInputs()
        {GetComponent<ArenaPlayerInput>().enabled=false;foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;foreach(var spawner in FindObjectsByType<ArenaItemSpawner>(FindObjectsSortMode.None))spawner.enabled=false;ArenaWorld.Instance.ClearInputs();Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;Lua("require('GameMode.ArenaAirdrops').next=100000");}
        private static void Stand(AnimalEntity a,float x,float z)
        {a.Carry.DropAll();a.SetCarried(false);a.Flight.CancelFlight();a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.SpecialGauge=0;a.Body.position=new Vector3(x,a.StandingHeight,z);a.transform.position=a.Body.position;a.Body.linearVelocity=Vector3.zero;a.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();}
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;var lua=XLuaManager.Instance;lua.AutoConfirmDraft();DisableInputs();
            Check(lua.IsLuaActive&&world.InCombat&&world.Animals.Count==5,"Production native xLua draft starts the existing five-player session");
            for(int i=0;i<5;i++){Equip(world.Animals[i]);Stand(world.Animals[i],-6+i*3,5);}
            var panda=world.LocalPlayer;var rat=world.Animals[1];var ballOwner=world.Animals[2];var stacked=world.Animals[3];
            Stand(panda,0,0);Stand(rat,2,2);Camera.main.GetComponent<ArenaThirdPersonCamera>().SnapToTarget();yield return null;yield return null;
            var rogue=GetComponent<RoguelikeFeedbackVFX>();var bars=UIManager.Instance.GetLayerRoot(EUILayer.WorldHUD).GetComponent<WorldHealthBarView>();
            float timeScale=Time.timeScale,fixedStep=Time.fixedDeltaTime;
            Equip(panda,3001);panda.ApplyHpDelta(1000);float hp=panda.CurrentHp;Hit(rat,panda,hp*.75f);
            Check(Mathf.Abs(panda.CurrentHp-hp*.5f)<.001f&&panda.Roguelike.PddLockRemaining==0,"Nonlethal damage retains the half-current-HP cap without starting a lock window");
            for(int i=0;i<20;i++){panda.ApplyHpDelta(1000);Hit(rat,panda,panda.CurrentHp*.75f);}
            Check(Mathf.Abs(panda.GameplayScale-.65f)<.0001f&&panda.transform.localScale==Vector3.one,"Repeated Pdd caps stop shrinking at 0.65x while the physical root stays unit scale");
            Check(Mathf.Abs(panda.Body.mass-panda.Definition.mass*.65f)<.001f,"Minimum Pdd size preserves the existing mass and capsule scaling path");

            Equip(rat,3001);rat.ApplyHpDelta(1000);Hit(panda,rat,10000);
            Check(rat.IsAlive&&rat.CurrentHp==1&&rat.Roguelike.PddLockRemaining>2.4f&&rat.Roguelike.PddCooldownRemaining==0,"An originally lethal hit starts a 2.5-second window before applying a half-HP cap");
            Check(rogue.ActiveAuras(3001)==0&&rat.Roguelike.ShowLastHpBadge,"Active window starts its shield badge without persistent rings and last-HP badge");
            for(int i=0;i<12;i++)Hit(panda,rat,10000);
            Check(rat.CurrentHp==1&&rat.GameplayScale>=.65f-.0001f,"Repeated lethal hits during the active window neither kill nor shrink below 0.65x");
            yield return null;yield return null;Check(bars.BadgeVisible(2),"The enemy head bar shows the 0.01-percent badge during timed protection");
            lua.AdvanceGameplay(2.2f);Hit(panda,rat,10000);Check(rat.IsAlive&&rat.CurrentHp==1&&rat.Roguelike.PddLockRemaining>0,"The shield still protects before the 2.5-second deadline");
            lua.AdvanceGameplay(.4f);Check(rat.Roguelike.PddLockRemaining==0&&rat.Roguelike.PddCooldownRemaining>11.5f,"Window expiry immediately starts the twelve-second cooldown");
            Check(!rat.Roguelike.ShowLastHpBadge&&rogue.ActiveAuras(3001)==0&&_cues.Exists(c=>c.EntityId==rat.EntityId&&c.TextOnly&&c.ShortText=="砍成了!"),"Breaking the shield removes its aura/badge and emits text-only 砍成了 without re-spawning a shield pulse");
            yield return null;Check(!bars.BadgeVisible(2),"Head HUD clears the lock badge after expiry even while HP remains one");
            yield return Capture("01-shield-broken.png");Hit(panda,rat,1);Check(!rat.IsAlive&&rat.CurrentHp==0,"A normal follow-up hit kills the former one-HP target during cooldown");

            Equip(panda,3001,3002);panda.ApplyHpDelta(1000);hp=panda.CurrentHp;Hit(ballOwner,panda,hp*.45f);
            Check(Mathf.Abs(panda.CurrentHp-hp*.5f)<.001f,"Nonlethal Pdd cap still runs after vampire incoming vulnerability");
            Hit(ballOwner,panda,10000);Check(panda.CurrentHp==1&&panda.Roguelike.PddLockRemaining>2.4f,"Lethal vampire-amplified damage activates timed protection instead of being permanently halved");
            lua.AdvanceGameplay(2.6f);panda.ApplyHpDelta(1000);hp=panda.CurrentHp;Hit(ballOwner,panda,hp*.45f);
            Check(Mathf.Abs(panda.CurrentHp-hp*.5f)<.001f&&panda.Roguelike.PddLockRemaining==0,"Cooldown disables the lethal safety floor while retaining nonlethal half-price defence");
            lua.AdvanceGameplay(11.6f);Check(panda.Roguelike.PddCooldownRemaining>0,"The twelve-second cooldown is measured from shield end, not from activation");
            lua.AdvanceGameplay(.5f);panda.ApplyHpDelta(1000);Hit(ballOwner,panda,10000);
            Check(panda.IsAlive&&panda.CurrentHp==1&&panda.Roguelike.PddLockRemaining>2.4f,"Protection can re-arm after the full cooldown and remains a finite new window");

            Equip(ballOwner);LuaCombatBridge.OnBuffPickedUp(ballOwner,1);
            for(int i=0;i<12;i++)Hit(panda,ballOwner,10000);
            Check(ballOwner.CurrentHp==1&&ballOwner.Roguelike.InfiniteStamina&&ballOwner.Roguelike.PddLockRemaining==0,"Carnival ball has an independent five-second shield and never creates a card window");
            lua.AdvanceGameplay(4.8f);Hit(panda,ballOwner,10000);Check(ballOwner.IsAlive&&ballOwner.Roguelike.CarnivalBuffRemaining>0,"The temporary ball protects only while its own timer is active");
            lua.AdvanceGameplay(.4f);Check(!ballOwner.Roguelike.InfiniteStamina&&ballOwner.Roguelike.CarnivalBuffRemaining==0&&!ballOwner.Roguelike.ShowLastHpBadge,"Ball expiry clears infinite stamina, shield state and last-HP presentation");
            Hit(panda,ballOwner,1);Check(!ballOwner.IsAlive,"A ball-only animal can be killed immediately after its buff expires");

            Equip(stacked,3001);Hit(panda,stacked,10000);LuaCombatBridge.OnBuffPickedUp(stacked,1);lua.AdvanceGameplay(2.6f);
            Check(stacked.Roguelike.PddLockRemaining==0&&stacked.Roguelike.PddCooldownRemaining>0&&stacked.Roguelike.InfiniteStamina,"Overlapping card and ball timers expire independently without restarting the card window");
            lua.AdvanceGameplay(3.6f);Hit(panda,stacked,1);Check(!stacked.IsAlive&&!stacked.Roguelike.ShowLastHpBadge,"After both protection sources expire the stacked target has no residual immunity");

            // Generic palm coverage uses squirrel; panda windmill has its own radial/rotation regression.
            world.StartRound(1003,4);lua.AutoConfirmDraft();DisableInputs();
            for(int i=0;i<5;i++){Equip(world.Animals[i]);Stand(world.Animals[i],i==0?0:8,i==0?0:3+i);}
            panda=world.LocalPlayer;rat=world.Animals[2];var paper=panda.GetComponentInChildren<PaperBillboardVisual>();var audio=GetComponent<ArenaCombatAudio>();var palms=GetComponent<PaperPalmSwingVFX>();
            Check(panda.Roguelike.PddLockRemaining==0&&panda.Roguelike.PddCooldownRemaining==0&&rogue.ActiveAuras(3001)==0,"Round restart clears old shield windows, cooldowns and persistent visuals");
            Camera.main.GetComponent<ArenaThirdPersonCamera>().SnapToTarget();yield return new WaitForSeconds(.1f);
            // Warm the first palm draw/audio before sampling a 40 ms windup. Cold shader/audio
            // work can consume that entire window on a batch-mode graphics device.
            QualitySettings.vSyncCount=0;Application.targetFrameRate=120;
            EventBus.Instance.Publish(new AnimalAttackEvent{EntityId=panda.EntityId,ComboIndex=1,AttackDirection=panda.transform.forward,Reach=ConfigTables.Tuning.MeleeReach});
            yield return new WaitForSeconds(.45f);
            var root=panda.transform;var body=panda.Body;var collider=panda.GetComponent<CapsuleCollider>();float mass=body.mass,height=collider.height;var origin=body.position;
            int whooshes=audio.WhooshCount,swings=palms.EmittedCount,hits=_hits;float firstPitch=0;
            for(int combo=1;combo<=3;combo++)
            {
                Check(panda.Attack.TryAttack(),"Reference actor accepts unarmed combo swing "+combo);
                Check(_attack.ComboIndex==combo&&!_attack.IsWeapon&&Mathf.Abs(_attack.Reach-panda.MeleeReach)<.001f&&Vector3.Dot(_attack.AttackDirection,panda.transform.forward)>.99f,"Attack event carries the actual direction, combo and species reach for swing "+combo);
                Check(audio.WhooshCount==whooshes+combo&&palms.EmittedCount==swings+combo,"A missed swing immediately emits chest palm VFX and whoosh #"+combo);
                if(combo==1)firstPitch=audio.LastWhooshPitch;else Check(audio.LastWhooshPitch>firstPitch,"Generic whoosh pitch rises across the combo #"+combo);
                float start=Time.unscaledTime;float minLunge=0,maxLunge=0,maxLean=0,maxScale=0;bool captured=false;
                while(Time.unscaledTime-start<.34f)
                {
                    yield return null;minLunge=Mathf.Min(minLunge,paper.CurrentAttackLunge);maxLunge=Mathf.Max(maxLunge,paper.CurrentAttackLunge);
                    maxLean=Mathf.Max(maxLean,Mathf.Abs(Mathf.DeltaAngle(0,paper.PoseRoot.localEulerAngles.z)));maxScale=Mathf.Max(maxScale,paper.PoseRoot.localScale.y);
                    if(!captured&&Time.unscaledTime-start>.12f){captured=true;_fanPixels=Mathf.Max(_fanPixels,MeasureFanPixels(palms));if(combo==3){var capture=Capture("02-panda-third-palm.png");while(capture.MoveNext())yield return capture.Current;}}
                }
                _maxLunge=Mathf.Max(_maxLunge,maxLunge);_maxLean=Mathf.Max(_maxLean,maxLean);if(combo==3)_maxHeavy=maxScale;
                Check(minLunge<-.015f&&maxLunge>.40f,"Swing "+combo+" visibly anticipates backwards then lunges about 0.45m (min="+minLunge+", max="+maxLunge+")");
                Check(maxLean>22&&maxLean<=29,"Swing "+combo+" reaches a large 22-to-28-degree paper slap");
                if(combo==3)Check(maxScale>1.17f,"Third slap reaches its extra 1.2x visual enlargement");
                if(combo<3)panda.Attack.Tick(panda.Attack.RemainingCooldown+.001f); // Advance only the attack clock; stamina and visual clocks stay independently tested.
            }
            Check(_hits==hits&&_fanPixels>120,"Palm fans visibly render over the fat body even on complete misses");
            Check(panda.Stamina.CurrentStamina<.01f&&panda.HasStatus(EAnimalStatus.Exhausted),"Three real swings still consume exactly three stamina segments");
            Check(panda.Body==body&&Mathf.Abs(body.mass-mass)<.001f&&collider.height==height&&root.localScale==Vector3.one&&Vector3.ProjectOnPlane(body.position-origin,Vector3.up).magnitude<.02f,"Lunge and heavy enlargement move only the visual hierarchy, preserving Rigidbody and collider");
            Stand(rat,6,-4);Check(rat.Attack.TryAttack()&&audio.LastWhooshPitch<firstPitch,"Panda air swing remains lower pitched than the squirrel reference");
            var pcm=new float[audio.WhooshClip.samples];audio.WhooshClip.GetData(pcm,0);double energy=0;foreach(float value in pcm)energy+=value*value;
            Check(energy>.01,"Air-swing whoosh contains real procedural PCM rather than a placeholder clip");
            yield return new WaitForSeconds(.9f);Stand(panda,0,0);var chair=(FoldingChairWeapon)ArenaFactory.CreateItem(2001,panda.transform.position);panda.EquipItem(chair);swings=palms.EmittedCount;whooshes=audio.WhooshCount;
            panda.Attack.Tick(panda.Attack.RemainingCooldown+.001f);
            Check(panda.Attack.TryAttack()&&_attack.IsWeapon,"Weapon attacks preserve their explicit event flag");
            Check(palms.EmittedCount==swings&&audio.WhooshCount==whooshes,"Weapon swings retain their separate weapon presentation without fake unarmed palm effects");
            Check(Time.timeScale==timeScale&&Time.fixedDeltaTime==fixedStep,"Shield, palm anticipation, fan and whoosh never change global simulation clocks");
            world.StartRound(1001,1);DisableInputs();yield return null;
            Check(palms.ActiveCount==0&&world.Animals.Count==2,"Two-player restart cleans pooled palm fans and preserves the existing match entry");
            lua.AutoConfirmDraft();DisableInputs();panda=world.LocalPlayer;Equip(panda,3001);Hit(world.Animals[1],panda,10000);LuaCombatBridge.OnBuffPickedUp(panda,1);GameEntry.Instance.Match.NotifyRoundFinished(1);
            Check(panda.Roguelike.PddLockRemaining==0&&panda.Roguelike.CarnivalBuffRemaining==0&&!panda.Roguelike.InfiniteStamina&&!panda.Roguelike.ShowLastHpBadge&&rogue.ActiveAuras(3001)==0,"Round settlement also clears active card and carnival shields when combat ticking stops");
            Check(_warnings.Count==0,"Timed shield and palm runtime produces no warnings or errors");
        }
        private int MeasureFanPixels(PaperPalmSwingVFX palms)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(960,600,24,RenderTextureFormat.ARGB32);camera.targetTexture=rt;
            var picture=new Texture2D(960,600,TextureFormat.RGBA32,false);var renderers=palms.PoolRoot.GetComponentsInChildren<Renderer>();
            var enabled=new bool[renderers.Length];for(int i=0;i<renderers.Length;i++)enabled[i]=renderers[i].enabled;
            try
            {
                camera.Render();RenderTexture.active=rt;picture.ReadPixels(new Rect(0,0,960,600),0,0);picture.Apply();var withFan=picture.GetPixels32();
                foreach(var r in renderers)r.enabled=false;camera.Render();picture.ReadPixels(new Rect(0,0,960,600),0,0);picture.Apply();var withoutFan=picture.GetPixels32();int changed=0;
                for(int i=0;i<withFan.Length;i++){var a=withFan[i];var b=withoutFan[i];if(Mathf.Abs(a.r-b.r)+Mathf.Abs(a.g-b.g)+Mathf.Abs(a.b-b.b)>65)changed++;}return changed;
            }
            finally{for(int i=0;i<renderers.Length;i++)renderers[i].enabled=enabled[i];Destroy(picture);camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error)
        {
            Unsubscribe();File.WriteAllText(Path.Combine(_output,"pdd-palm-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray(),fanPixels=_fanPixels,maxLunge=_maxLunge,maxLean=_maxLean,maxHeavyScale=_maxHeavy},true));Debug.Log("[PddPalm] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);
        }
        private void Unsubscribe(){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);EventBus.Instance.Unsubscribe<CardTriggeredEvent>(OnCue);}
        private void OnDestroy()=>Unsubscribe();
    }
}
