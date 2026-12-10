using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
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
    [DefaultExecutionOrder(1600)]
    public sealed class P0BSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private Keyboard _keyboard;private Mouse _mouse;private AnimalAbilityCue _cue;
        private int _interactions,_aiInputs;private void OnPlayerInput(PlayerInputCommand c){if(c.InteractPressed)_interactions++;if(c.EntityId!=1)_aiInputs++;}
        private sealed class Probe:IInteractable
        {public string PromptText=>"E 场景测试";public int Priority=>999;public Vector3 InteractionPoint=>Vector3.up;public bool CanInteract(AnimalEntity actor)=>actor.CanAct;public void OnInteract(AnimalEntity actor){} }
        private Probe _probe;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaP0BTest");if(flag<0)yield break;
            _output=flag+1<args.Length?args[flag+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
            yield return new WaitForSeconds(.4f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private void OnCue(AnimalAbilityCue cue)=>_cue=cue;
        private void OnLog(string msg,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(msg);}
        private void Check(bool ok,string message){if(!ok)throw new Exception(message);_checks.Add(message);Debug.Log("[P0B PASS] "+message);}
        private void DisableAI()
        {
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;GetComponent<ArenaPlayerInput>().enabled=false;ArenaWorld.Instance.ClearInputs();
            ArenaWorld.Instance.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=false;foreach(var a in ArenaWorld.Instance.Animals)ArenaWorldApi.EquipActorCards(a.EntityId,0,0,0);
            Camera.main.GetComponent<ArenaThirdPersonCamera>().ReadPlayerCameraInput=false;
            Camera.main.GetComponent<ArenaThirdPersonCamera>().Mode=EArenaCameraMode.LowAngleFollow; // Synthetic E/R input does not depend on OS cursor focus.
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString("require('GameMode.ArenaAirdrops').next=100000","P0BFixture");
#endif
        }
        private static void Stand(AnimalEntity a,float x,float z)
        {
            a.Beetle?.CancelTransientState();a.Cat?.CancelBury();a.Cat?.ResetCombatState();a.RestChair?.Leave();a.Carry.DropAll();a.Flight.CancelFlight();a.Seagull?.Cancel();a.SetCarried(false);a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.SpecialGauge=0;
            var p=new Vector3(x,a.StandingHeight,z);a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Body.position=p;a.Body.rotation=Quaternion.identity;a.Body.linearVelocity=Vector3.zero;a.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();
        }
        private static DamageContext Hit(AnimalEntity source,AnimalEntity target,float damage,bool melee=false)
        {var c=new DamageContext();c.Reset(source,target,0,damage,EDamageTag.Physical,Vector3.forward,0,melee);c.CanBeBlocked=false;c.HitPoint=target.transform.position;DamagePipeline.Resolve(c);return c;}
        private IEnumerator KeyPress(Key key)
        {InputSystem.QueueStateEvent(_keyboard,new KeyboardState(key));yield return new WaitForSeconds(.07f);InputSystem.QueueStateEvent(_keyboard,new KeyboardState());yield return new WaitForSeconds(.05f);}
        private IEnumerator MousePress(ushort buttons,float duration=.1f)
        {var p=new Vector2(Screen.width*.6f,Screen.height*.55f);InputSystem.QueueStateEvent(_mouse,new MouseState{position=p,buttons=buttons});yield return new WaitForSeconds(duration);InputSystem.QueueStateEvent(_mouse,new MouseState{position=p});yield return new WaitForSeconds(.05f);}
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;XLuaManager.Instance.AutoConfirmDraft();DisableAI();
            Check(XLuaManager.Instance.IsLuaActive&&world.InCombat&&!ArenaValidationMode.HistoricalRoster,"P0-B uses the native Lua production roster");
            var species=new HashSet<int>();foreach(var a in world.Animals)species.Add(a.AnimalConfigId);
            Check(species.Count==5&&world.Animals.Count==5,"Five-player opening contains all five animals without duplicates");
            var panda=world.Animals.Find(a=>a.AnimalConfigId==1001);var beetle=world.Animals.Find(a=>a.AnimalConfigId==1002);var rat=world.Animals.Find(a=>a.AnimalConfigId==1003);var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);var gull=world.Animals.Find(a=>a.AnimalConfigId==1005);
            Check(panda.Panda&&beetle.Beetle&&cat.Cat&&gull.Seagull,"New species initialize their independent passive components");
            var textures=new HashSet<Texture2D>();bool faces=true;for(int i=0;i<5;i++){var a=world.Animals[i];Stand(a,-6+i*3,4);var paper=a.GetComponentInChildren<PaperBillboardVisual>();textures.Add(paper.BodyTex);faces&=paper.UseModularFace&&paper.FaceExpressions&&paper.FaceLayer;}
            Check(textures.Count==5&&faces,"All five animals have distinct cutout bodies and modular faces");
            var camera=Camera.main.GetComponent<ArenaThirdPersonCamera>();camera.SetBenchOverviewMode(true);yield return new WaitForSeconds(1.2f);yield return Capture("01-five-asymmetric-animals.png");camera.SetBenchOverviewMode(false);camera.SnapToTarget();
            Stand(panda,0,0);Stand(beetle,-11,0);Stand(rat,10,0);Stand(cat,0,-11);Stand(gull,0,11);
            panda.ApplyHpDelta(-60);float hp=panda.CurrentHp;panda.SetStatus(EAnimalStatus.Sleep,3);
            panda.Panda.Tick(.49f);Check(panda.CurrentHp==hp,"Panda sleep regeneration waits for the half-second boundary");panda.Panda.Tick(.01f);
            Check(Mathf.Abs(panda.CurrentHp-hp-panda.MaxHp*.2f/6)<.02f,"Sleep heal pulse resolves through Lua and the damage pipeline");
            panda.Panda.Wake(false);panda.ApplyHpDelta(10000);panda.ApplyHpDelta(-60);hp=panda.CurrentHp;panda.SetStatus(EAnimalStatus.Sleep,3);for(int i=0;i<6;i++)panda.Tick(.5f);
            Check(Mathf.Abs(panda.CurrentHp-hp-panda.MaxHp*.2f)<.04f&&!panda.HasStatus(EAnimalStatus.Sleep),"A full three-second sleep restores twenty percent max HP");
            panda.SetStatus(EAnimalStatus.Sleep,3);Hit(rat,panda,2);hp=panda.CurrentHp;panda.Panda.Tick(1);
            Check(!panda.HasStatus(EAnimalStatus.Sleep)&&panda.CurrentHp==hp,"Effective ranged damage immediately interrupts sleep healing");
            Stand(rat,1.4f,0);panda.SetStatus(EAnimalStatus.Sleep,3);Hit(rat,panda,1,true);yield return new WaitForFixedUpdate();
            Check(!panda.HasStatus(EAnimalStatus.Sleep)&&rat.Body.linearVelocity.magnitude>1,"Melee waking preserves the existing panda wake-up shockwave");
            Stand(rat,1.2f,0);panda.SetStatus(EAnimalStatus.Sleep,3);Check(rat.Carry.TryLift(panda),"Sleeping panda is still a valid one-second grab target");hp=panda.CurrentHp;panda.Panda.Tick(1);
            Check(panda.IsCarried&&!panda.HasStatus(EAnimalStatus.Sleep)&&panda.CurrentHp==hp,"Being lifted immediately cancels sleeping regeneration");rat.Carry.Tick(1.01f);
            Check(!panda.IsCarried&&!panda.Body.isKinematic&&rat.MaxHoldOpponentDuration==1,"Carry timeout still restores free physical control after one second");
            Stand(panda,0,0);Stand(rat,1.8f,0);rat.SetStatus(EAnimalStatus.Stun,4);var chairItem=ArenaFactory.CreateItem(2001,new Vector3(0,.6f,-1.4f));
            _probe=new Probe();SceneInteractions.Register(_probe);Check(ReferenceEquals(panda.Carry.GetInteractionCandidate(),rat),"Scene object Priority 999 cannot override the fixed grab-before-pickup interaction stages");
            _keyboard=InputSystem.AddDevice<Keyboard>();_mouse=InputSystem.AddDevice<Mouse>();GetComponent<ArenaPlayerInput>().enabled=true;
            GameEntry.Instance.NetService.OnHostReceiveInput+=OnPlayerInput;
            yield return MousePress(2);Check(!panda.CarriedOpponent&&panda.HeldItem==null,"Empty-handed right mouse never picks up an item or opponent");
            yield return KeyPress(Key.E);Check(_interactions>0&&panda.CarriedOpponent==rat&&panda.HeldItem==null,"Real E prioritizes a stunned opponent over the closer ground chair");
            yield return MousePress(2,.02f);Check(!panda.CarriedOpponent&&rat.Flight.IsInFlight,"Right mouse immediately throws a carried opponent");
            Stand(rat,1.8f,0);Stand(panda,0,0);rat.SetStatus(EAnimalStatus.Stun,4);yield return KeyPress(Key.E);yield return KeyPress(Key.E);
            Check(!panda.CarriedOpponent&&rat.Flight.IsInFlight,"A second E press can also throw the held opponent immediately");
            SceneInteractions.Unregister(_probe);_probe=null;
            Stand(rat,10,0);Stand(panda,0,0);yield return KeyPress(Key.E);Check(ReferenceEquals(panda.HeldItem,chairItem),"Real E picks up a nearby ground weapon");
            var durian=ArenaFactory.CreateItem(2102,new Vector3(1,.6f,0));yield return KeyPress(Key.E);
            Check(ReferenceEquals(panda.HeldItem,durian)&&chairItem.IsAvailable,"E swaps to a nearby item and drops the old weapon physically");
            panda.Stamina.Restore(3);yield return MousePress(2,.3f);Check(panda.HeldItem==null&&durian.IsFlying,"Held item uses right hold and release for a real ballistic throw");
            panda.ApplyHpDelta(10000);panda.ApplyHpDelta(-40);hp=panda.CurrentHp;var leftFood=(FoodItemBase)ArenaFactory.CreateItem(2201,panda.transform.position);panda.EquipItem(leftFood);yield return MousePress(1);
            Check(panda.HeldItem==null&&Mathf.Abs(panda.CurrentHp-hp)<.02f,"Real left mouse consumes held own food and starts digestion before healing");XLuaManager.Instance.AdvanceGameplay(1.01f);Check(Mathf.Abs(panda.CurrentHp-hp-26)<.02f,"Digestion completion grants the configured bamboo heal");
            GetComponent<ArenaPlayerInput>().enabled=false;world.ClearInputs();Stand(panda,0,0);
            var rest=FindFirstObjectByType<RestChairInteractable>();Stand(panda,rest.transform.position.x+rest.transform.forward.x,rest.transform.position.z+rest.transform.forward.z);panda.ApplyHpDelta(10000);panda.ApplyHpDelta(-20);panda.Stamina.TrySpend(1);
            Check(ReferenceEquals(panda.Carry.GetInteractionCandidate(),rest)&&rest.PromptText.Contains("E"),"Scene interaction is the third-priority world prompt candidate");GetComponent<ArenaPlayerInput>().enabled=true;yield return KeyPress(Key.E);GetComponent<ArenaPlayerInput>().enabled=false;world.ClearInputs();hp=panda.CurrentHp;float stamina=panda.Stamina.CurrentStamina;rest.Tick(.5f);
            Check(panda.RestChair==rest&&panda.Body.isKinematic&&panda.CurrentHp>=hp+2.99f&&panda.Stamina.CurrentStamina>stamina,"Chair rest heals three HP and restores stamina per half second");
            GetComponent<ArenaPlayerInput>().enabled=true;yield return KeyPress(Key.E);GetComponent<ArenaPlayerInput>().enabled=false;world.ClearInputs();Check(!panda.RestChair&&!panda.Body.isKinematic,"Real E sits down and a second E immediately stands up");rest.OnInteract(panda);
            panda.Consume(new PlayerInputCommand{EntityId=1,MoveAxis=Vector2.up},.02f);Check(!panda.RestChair&&!panda.Body.isKinematic,"Movement immediately stands up from the rest chair");
            rest.OnInteract(panda);Hit(rat,panda,1);Check(!panda.RestChair&&panda.HasStatus(EAnimalStatus.Stun)&&rest.CooldownRemaining>4.9f&&_cue.Text=="摸鱼被抓!","A real hit flips the chair, exits rest and stuns for 0.8 seconds");
            yield return new WaitForSeconds(.15f);var fallen=panda.GetComponentInChildren<PaperBillboardVisual>();
            Check(Mathf.Abs(Mathf.DeltaAngle(0,fallen.PoseRoot.localEulerAngles.z))>50&&!fallen.PoseRoot.Find("RestWatermelon").gameObject.activeSelf,"Chair interruption visibly topples the paper animal and clears its resting prop");
            Check(!rest.CanInteract(panda),"Flipped chair rejects interaction during cooldown");rest.Tick(5.01f);panda.Tick(1);Check(rest.CooldownRemaining==0&&rest.CanInteract(panda),"Chair automatically recovers after five seconds");
            Stand(panda,-10,-6);Stand(beetle,0,7);Stand(rat,11,0);beetle.ApplyHpDelta(10000);
            Check(!beetle.Beetle.HasBall()&&!beetle.Beetle.Ball,"The new dog owns no retired physical beetle ball");
            beetle.Stamina.Restore(3);Check(beetle.Attack.TryDefend()&&beetle.Beetle.IsPouncing,"Empty-hand Space starts the low-air pounce");
            hp=beetle.CurrentHp;Hit(rat,beetle,8);Check(Mathf.Abs(hp-beetle.CurrentHp-8)<.02f,"Dog damage no longer inherits the obsolete missing-ball vulnerability");
            ShibaPounceSmokeCheck.FinishMiss(beetle);Check(!beetle.Beetle.IsInflated&&Mathf.Abs(beetle.Beetle.VisualScale-1)<.001f,"Pounce recovery restores the exact base appearance");
            var heavy=Hit(rat,beetle,1);heavy.FeedbackKind=EHitFeedbackKind.HeavyMelee;DamagePipeline.Resolve(heavy);Check(beetle.Beetle.SmirkRemaining>0,"Heavy resolved damage triggers the dog tough-guy grin");
            Stand(cat,5,-5);Stand(rat,5,-3);cat.SpecialGauge=0;cat.Cat.Tick(1);Check(cat.SpecialGauge>30,"Nearby enemy presence increases cat stress");
            float gauge=cat.SpecialGauge;Hit(rat,cat,1);Check(cat.SpecialGauge>gauge,"Taking effective damage increases cat stress");
            var missile=ArenaFactory.CreateItem(2101,cat.transform.position+Vector3.forward*2);missile.OnThrown(rat,Vector3.back*8);cat.SpecialGauge=100;cat.Cat.Tick(.02f);
            Check(cat.Cat.Bursts==1&&cat.SpecialGauge==0&&missile.Body.linearVelocity.z>0,"Full stress automatically hisses and reflects an incoming projectile");yield return new WaitForFixedUpdate();
            Check(cat.Body.linearVelocity.z<0&&rat.Body.linearVelocity.magnitude>1,"Hiss knocks the enemy away and applies obvious opposite recoil to the cat");
            // A bowling sphere survives and ricochets. Isolate the next fixture from those real earlier hazards.
            world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();DisableAI();
            panda=world.Animals.Find(a=>a.AnimalConfigId==1001);beetle=world.Animals.Find(a=>a.AnimalConfigId==1002);rat=world.Animals.Find(a=>a.AnimalConfigId==1003);cat=world.Animals.Find(a=>a.AnimalConfigId==1004);gull=world.Animals.Find(a=>a.AnimalConfigId==1005);
            foreach(var actor in world.Animals){ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);Stand(actor,-10+actor.EntityId*3,-7);}
            Stand(gull,6,0);Stand(rat,6,2.2f);var refused=ArenaFactory.CreateItem(2001,gull.transform.position+Vector3.forward);gull.EquipItem(refused);
            Check(gull.HeldItem==null&&refused.Body.linearVelocity.magnitude>8,"Rooster refuses a non-basketball weapon and physically kicks it away");gull.Stamina.Restore(3);gull.Seagull.ResetCooldown();
            Check(gull.Seagull.SummonOrEquipBasketball(true)&&gull.HeldItem is BasketballWeapon,"Rooster has its automatically equipped signature ball");
            gull.Seagull.ResetCooldown();gull.Stamina.Restore(3);Check(gull.Attack.TryDefend()&&gull.Seagull.IsCasting,"Full Space starts the returning ranged combo");gull.Seagull.Cancel();gull.Carry.DropAll();
            int[] foodIds={2201,2202,2203,2204,2104};float[] heals={26,24,22,24,25};
            for(int i=0;i<5;i++)
            {
                var actor=world.Animals.Find(a=>a.AnimalConfigId==1001+i);Stand(actor,-8+i*4,6);actor.ApplyHpDelta(10000);actor.ApplyHpDelta(-40);actor.SpecialGauge=70;hp=actor.CurrentHp;
                // Full cheeks exercise native cheese healing; empty-cheek collection is covered separately.
                if(actor.Squirrel)actor.Squirrel.ApplyRemote(5);
                var food=(FoodItemBase)ArenaFactory.CreateItem(foodIds[i],actor.transform.position);
                Check(food.TryConsumeDirectly(actor)&&actor.CurrentHp==hp&&actor.HeldItem==null,"Own food "+foodIds[i]+" starts one-second Lua digestion hands-free");XLuaManager.Instance.AdvanceGameplay(1.01f);Check(Mathf.Abs(actor.CurrentHp-hp-heals[i])<.02f,"Own food "+foodIds[i]+" grants its exclusive reward after digestion");
            }
            Check(beetle.SpecialGauge>=89,"The compatibility food benefit adds dog energy without recreating the retired ball");
            Check(panda.SpecialGauge==35&&cat.SpecialGauge==0&&rat.EffectiveSpeed>rat.MoveSpeed&&gull.Seagull.CooldownRemaining==0,"Owned foods apply panda, cat, rat and gull exclusive benefits");
            hp=panda.CurrentHp;var wrong=(FoodItemBase)ArenaFactory.CreateItem(2203,panda.transform.position);panda.EquipItem(wrong);panda.Attack.TryAttack();
            Check(panda.CurrentHp==hp&&_cue.Kind==3&&_cue.Text=="呸！难吃!","Foreign food is destroyed with no healing and a 0.6-second disgust face cue");
            ArenaWorldApi.EquipActorCards(panda.EntityId,3009,0,0);panda.ApplyHpDelta(-20);hp=panda.CurrentHp;panda.Stamina.TrySpend(1);var iron=(FoodItemBase)ArenaFactory.CreateItem(2204,panda.transform.position);panda.EquipItem(iron);panda.Attack.TryAttack();
            Check(Mathf.Abs(panda.CurrentHp-hp-18)<.02f&&panda.Stamina.IsFull,"Ready Iron Stomach steals foreign food for eighteen HP and one stamina");
            panda.ApplyHpDelta(10000);panda.ApplyHpDelta(-40);panda.SpecialGauge=70;hp=panda.CurrentHp;var ownIron=(FoodItemBase)ArenaFactory.CreateItem(2201,panda.transform.position);Check(ownIron.TryConsumeDirectly(panda),"Native bamboo auto-consumes without an extra attack during Iron cooldown");XLuaManager.Instance.AdvanceGameplay(1.01f);
            Check(Mathf.Abs(panda.CurrentHp-hp-26)<.02f&&panda.SpecialGauge==35,"Own bamboo retains its native twenty-six HP and reduced sleep gauge during Iron cooldown");
            foreach(var a in world.Animals){a.Carry.DropAll();Stand(a,-10+a.EntityId*4,9);}
            foreach(var item in world.Items.ToArray())if(item)Destroy(item.gameObject);yield return null;
            foreach(var p in new[]{new Vector3(-1,.6f,0),new Vector3(1,.6f,0),new Vector3(0,.6f,-1),new Vector3(0,.6f,1)})ArenaFactory.CreateItem(2103,p);
            var spawner=world.RoundRoot.GetComponent<ArenaItemSpawner>();spawner.enabled=true;spawner.Tick(9.6f);
            Check(spawner.FoodWarningActive&&spawner.GroundCount==4&&spawner.GroundFoodCount==0,"Food warning schedules independently while four normal item slots are full");spawner.Tick(1.4f);
            Check(spawner.GroundFoodCount==0,"Food cannot drop before the 1.5-second warning completes");spawner.Tick(.11f);Check(spawner.GroundFoodCount==1,"Food warning creates one real dedicated pickup");spawner.Tick(9.6f);spawner.Tick(1.6f);
            Check(spawner.GroundFoodCount==2&&spawner.GroundCount==4,"Two food slots coexist with the independent four normal pickups");spawner.Tick(50);Check(spawner.GroundFoodCount==2&&!spawner.FoodWarningActive,"Full food quota blocks further food warnings and spawns");
            FoodItemBase reserved=null;foreach(var item in world.Items)if(item is FoodItemBase f&&f.ItemConfigId!=2205&&f.IsAvailable){reserved=f;break;}var foodHolder=reserved.PreferredAnimalId==1001?rat:panda;foodHolder.EquipItem(reserved);spawner.Tick(50);
            Check(spawner.GroundFoodCount==1&&spawner.FoodQuotaCount==2&&!spawner.FoodWarningActive,"Held food retains its quota reservation so throwing it back cannot exceed the ground cap");
            for(int id=1001;id<=1005;id++)
            {
                world.StartRound(id,4);XLuaManager.Instance.AutoConfirmDraft();DisableAI();var unique=new HashSet<int>();foreach(var a in world.Animals)unique.Add(a.AnimalConfigId);
                Check(world.LocalPlayer.AnimalConfigId==id&&unique.Count==5,"Selecting animal "+id+" fills all four AI with the remaining species");
            }
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=true;world.RoundRoot.GetComponent<ArenaItemSpawner>().enabled=true;int aiInputs=_aiInputs;
            yield return new WaitForSeconds(13);
            Check(_aiInputs>aiInputs+20,"Four real asymmetric AI continue issuing the shared host input protocol during an autonomous combat run");
            bool finite=true;foreach(var actor in world.Animals){var p=actor.transform.position;finite&=float.IsFinite(p.x)&&float.IsFinite(p.y)&&float.IsFinite(p.z)&&float.IsFinite(actor.CurrentHp)&&float.IsFinite(actor.Body.mass);}
            Check(finite&&world.Animals.Count==5,"Autonomous five-species physics, food scheduling and combat retain valid actor state");
            Check(_warnings.Count==0,"P0-B and E interaction run without warnings or errors");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var old=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);
            foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){Cleanup();File.WriteAllText(Path.Combine(_output,"p0b-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Debug.Log("[P0B] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);}
        private void Cleanup(){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);if(_probe!=null)SceneInteractions.Unregister(_probe);if(GameEntry.Instance?.NetService!=null)GameEntry.Instance.NetService.OnHostReceiveInput-=OnPlayerInput;if(_keyboard!=null){InputSystem.RemoveDevice(_keyboard);_keyboard=null;}if(_mouse!=null){InputSystem.RemoveDevice(_mouse);_mouse=null;}}
        private void OnDestroy()=>Cleanup();
    }
}
