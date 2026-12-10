using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;
namespace ArenaAnimals.Tests
{
    public sealed class CameraIronSmokeCheck:MonoBehaviour
    {
        [Serializable]private class Report{public bool passed;public string error;public string[] checks,warnings;}
        private readonly List<string> _checks=new(),_warnings=new();private string _output;private AnimalAbilityCue _cue;private CardTriggeredEvent _card;private int _abilityCount;
        private void Check(bool ok,string message){if(!ok)throw new Exception(message);_checks.Add(message);Debug.Log("[CAMERA IRON PASS] "+message);}
        private void OnLog(string text,string stack,LogType type){if(type==LogType.Warning||type==LogType.Error||type==LogType.Exception||type==LogType.Assert)_warnings.Add(text);}
        private void OnCue(AnimalAbilityCue value){_cue=value;_abilityCount++;}private void OnCard(CardTriggeredEvent value)=>_card=value;
        private IEnumerator Start()
        {
            var args=Environment.GetCommandLineArgs();int flag=Array.IndexOf(args,"-arenaCameraIronTest");if(flag<0)yield break;
            _output=flag+1<args.Length?args[flag+1]:Application.persistentDataPath;Directory.CreateDirectory(_output);Application.logMessageReceived+=OnLog;EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Subscribe<CardTriggeredEvent>(OnCard);
            yield return new WaitForSeconds(.4f);var run=Run();while(true){bool more;try{more=run.MoveNext();}catch(Exception e){Complete(false,e.ToString());yield break;}if(!more)break;yield return run.Current;}Complete(true,"");
        }
        private static void Lua(string code)
        {
#if ENABLE_XLUA
            XLuaManager.Instance.Env.DoString(code,"CameraIronSmoke");
#endif
        }
        private static void Equip(AnimalEntity a,int x=0,int y=0,int z=0)=>ArenaWorldApi.EquipActorCards(a.EntityId,x,y,z);
        private static void Hp(AnimalEntity a,float hp){a.ApplyHpDelta(10000);a.ApplyHpDelta(hp-a.CurrentHp);}
        private static void Stand(AnimalEntity a,float x,float z)
        {a.RestChair?.Leave();a.Carry.DropAll();a.Flight.CancelFlight();a.Seagull?.Cancel();a.SetCarried(false);a.SetStatus(EAnimalStatus.Normal,0);a.Movement.ResetControl();a.Movement.SetInput(Vector2.zero,Vector3.forward);a.Stamina.Restore(3);a.SpecialGauge=0;var p=new Vector3(x,a.StandingHeight,z);a.transform.SetPositionAndRotation(p,Quaternion.identity);a.Body.position=p;a.Body.linearVelocity=Vector3.zero;a.Body.angularVelocity=Vector3.zero;Physics.SyncTransforms();}
        private static DamageContext Reaction(AnimalEntity from,AnimalEntity to,int id,float damage=10)
        {var c=new DamageContext();c.Reset(from,to,id,damage,EDamageTag.Physical|EDamageTag.Smelly,Vector3.right,0);c.CanBeBlocked=false;DamagePipeline.Resolve(c);return c;}
        private static DamageContext Food(AnimalEntity from,AnimalEntity to,float damage=10,int id=2201)
        {var c=new DamageContext();c.Reset(from,to,id,damage,EDamageTag.Food|EDamageTag.Physical,Vector3.right,8);c.CanBeBlocked=false;c.ActionId=4;c.ChargeTier=3;DamagePipeline.Resolve(c);return c;}
        private IEnumerator Run()
        {
            var world=ArenaWorld.Instance;var lua=XLuaManager.Instance;lua.AutoConfirmDraft();foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;GetComponent<ArenaPlayerInput>().enabled=false;world.ClearInputs();
            foreach(var item in world.Items.ToArray()){world.UnregisterItem(item);Destroy(item.gameObject);}
            foreach(var a in world.Animals){Equip(a);Stand(a,-8+(a.EntityId-1)*4,8);}
            var panda=world.Animals.Find(a=>a.AnimalConfigId==1001);var beetle=world.Animals.Find(a=>a.AnimalConfigId==1002);var rat=world.Animals.Find(a=>a.AnimalConfigId==1003);var cat=world.Animals.Find(a=>a.AnimalConfigId==1004);var gull=world.Animals.Find(a=>a.AnimalConfigId==1005);
            var rig=Camera.main.GetComponent<ArenaThirdPersonCamera>();rig.ReadPlayerCameraInput=false;var boundary=ArenaBoundaryComp.Instance;float clock=Time.timeScale,step=Time.fixedDeltaTime;
            Check(lua.IsLuaActive&&world.InCombat&&world.Animals.Count==5,"Native Lua and all five production animals initialize with the existing Mirror-capable project");
            Check(rig.Mode==EArenaCameraMode.FreeOrbitThirdPerson&&rig.FreeOrbitThirdPerson.Pitch==25&&rig.FreeOrbitThirdPerson.Distance==9.5f&&rig.FreeOrbitThirdPerson.ForwardLookAhead==.25f&&rig.FadeArenaWallInsteadOfZoom,"Saved scene starts in free orbit with the 25 degree / 9.5m profile and wall fade enabled");
            Check(rig.WantsLockedCursor(true,true,false)&&!rig.WantsLockedCursor(true,true,true)&&!rig.WantsLockedCursor(true,false,false),"Orbit locks only in focused combat and releases for card/summary/UI phases");
            var editorFocus=FindFirstObjectByType<ArenaCameraUiFocusOnSelect>();editorFocus.OnSelect(null);Check(ArenaCameraUiFocus.IsAnyOpen&&!rig.GameplayInputAllowed,"Selecting the multiplayer IP field releases cursor and blocks gameplay input");editorFocus.OnDeselect(null);Check(!ArenaCameraUiFocus.IsAnyOpen,"Leaving the IP field releases its focus token without blocking the persistent toolbar");
            var colliders=boundary.GetComponentsInChildren<BoxCollider>();var sizes=new Vector3[colliders.Length];var centers=new Vector3[colliders.Length];var materials=new PhysicsMaterial[colliders.Length];var bounce=new float[colliders.Length];
            for(int i=0;i<colliders.Length;i++){sizes[i]=colliders[i].size;centers[i]=colliders[i].center;materials[i]=colliders[i].sharedMaterial;bounce[i]=materials[i].bounciness;}
            Stand(panda,0,-12.6f);rig.SnapToTarget();yield return new WaitForSecondsRealtime(.6f);
            var focus=rig.LookAnchor+Vector3.ProjectOnPlane(panda.transform.forward,Vector3.up).normalized*.25f;
            Check(!rig.IsOccluded&&Mathf.Abs(Vector3.Distance(Camera.main.transform.position,focus)-9.5f)<.1f,"At the arena edge the camera retains the complete follow distance");
            Check(Physics.Linecast(rig.LookAnchor,Camera.main.transform.position,1<<ArenaBoundaryComp.WallLayer,QueryTriggerInteraction.Ignore),"The same sightline still intersects the untouched physical wall");
            Check(boundary.FadedSegmentCount>0&&boundary.FadedSegmentCount<colliders.Length&&boundary.MinimumSegmentAlpha<.24f,"Only near-side/sightline segments smoothly fade toward 0.2 alpha");
            var renderers=boundary.GetComponentsInChildren<Renderer>();int transparent=0;bool correct=true;
            foreach(var r in renderers)if(r.name=="可视围墙"&&r.sharedMaterial.renderQueue==3000){transparent++;correct&=r.sharedMaterial.GetFloat("_Mode")==2&&r.sharedMaterial.GetInt("_ZWrite")==0&&r.sharedMaterial.IsKeywordEnabled("_ALPHABLEND_ON")&&r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off;}
            Check(transparent>0&&correct,"Standard Fade uses the prebuilt alpha-blend variant and disables faded segment shadows");yield return Capture("01-edge-no-zoom-transparent-wall.png");
            rig.ApplyOrbitDelta(new Vector2(180/rig.MouseSensitivity,0));rig.SnapToTarget();yield return new WaitForSecondsRealtime(.85f);Check(boundary.FadedSegmentCount==0&&boundary.MinimumSegmentAlpha==1,"Moving the camera away smoothly restores opaque segments and their original shadows");
            rig.ApplyOrbitDelta(new Vector2(-180/rig.MouseSensitivity,0));rig.FadeArenaWallInsteadOfZoom=false;rig.SnapToTarget();Check(rig.IsOccluded&&boundary.FadedSegmentCount==0,"Disabling wall fade restores the optional physical collision/zoom behavior");rig.FadeArenaWallInsteadOfZoom=true;rig.SnapToTarget();
            for(int i=0;i<30;i++)rig.SnapToTarget();long before=GC.GetAllocatedBytesForCurrentThread();for(int i=0;i<250;i++){rig.SnapToTarget();boundary.UpdateCameraWallFade(Camera.main.transform.position,focus);}long allocated=GC.GetAllocatedBytesForCurrentThread()-before;
            Check(allocated==0,"Warm camera and wall-fade loops allocate zero managed bytes (250 synchronous iterations)");
            bool physics=true;for(int i=0;i<colliders.Length;i++)physics&=colliders[i].enabled&&colliders[i].size==sizes[i]&&colliders[i].center==centers[i]&&colliders[i].sharedMaterial==materials[i]&&materials[i].bounciness==bounce[i];
            Check(physics,"Fading leaves every BoxCollider size, centre, physical material and bounciness unchanged");
            world.enabled=false;var chair=ArenaFactory.CreateItem(2001,new Vector3(0,2.5f,0));chair.OnThrown(panda,Vector3.right*45);chair.Body.useGravity=false;int sign=1,reversals=0;
            for(int i=0;i<140;i++){yield return new WaitForFixedUpdate();int next=chair.Body.linearVelocity.x>=0?1:-1;if(next!=sign){reversals++;sign=next;}}
            Check(chair&&reversals>=2,"A real thrown chair still repeatedly ricochets between the unchanged physical arena walls");Destroy(chair.gameObject);world.enabled=true;Stand(panda,0,0);rig.SnapToTarget();
            Hp(rat,40);var c=Reaction(panda,rat,2102);Check(c.HealTargetAmount==0&&Mathf.Abs(c.FinalDamage-10)<.001f,"A physical durian hurts the rat normally; healing is reserved for ground gas");
            Hp(beetle,70);float size=beetle.SpecialGauge;c=Reaction(panda,beetle,2102);Check(c.FinalDamage==10&&c.HealTargetAmount==0&&beetle.SpecialGauge==size,"Beetle affinity does not reduce physical durian damage or heal a body hit");
            Hp(cat,cat.MaxHp);Equip(cat,3009);int count=_abilityCount;c=Reaction(panda,cat,2102);Check(Mathf.Abs(c.FinalDamage-10)<.001f&&!cat.HasStatus(EAnimalStatus.Stun)&&cat.Cat.IsBurying&&_abilityCount>=count+1&&string.IsNullOrEmpty(_cue.Text),"Cat durian impact keeps one-times physical damage, starts litter burial and emits no status subtitle");cat.Cat.CancelBury();
            Hp(gull,gull.MaxHp);c=Reaction(panda,gull,2102);Check(c.FinalDamage==10&&c.StatusToApply==EAnimalStatus.Normal,"Seagull durian body hits have normal physical damage; gas disables new glides");
            cat.SetStatus(EAnimalStatus.Normal,0);Hp(cat,cat.MaxHp);Reaction(panda,cat,2105);Check(_cue.Text=="讨厌碰水!","Cat coffee/water reaction gains an explicit cause");
            Stand(rat,7,0);Equip(rat,3009);Hp(rat,rat.MaxHp);c=Food(panda,rat);Check(c.FinalDamage==10&&c.HealTargetAmount==0&&!c.FoodOverride,"Full-health Iron provides no permanent immunity to foreign thrown food");
            Hp(rat,5);rat.Stamina.TrySpend(1);count=_abilityCount;c=Food(panda,rat);Check(rat.CurrentHp==23&&rat.Stamina.IsFull&&c.FinalDamage==0&&c.KnockbackForce==0&&c.FoodOverride&&c.FoodMorphItemId==2201,"At five HP a foreign food hit heals eighteen, restores one stamina, cancels damage/control and retains food morph");
            Check(_card.ShortText=="残血铁胃·真香!"&&_abilityCount==count,"Critical rescue emits the named Iron card cue without a duplicate native gulp/reaction cue");
            Hp(rat,60);c=Food(panda,rat);Check(c.FinalDamage==10&&!c.FoodOverride,"Even inside the short window a non-critical high-health hit still deals normal damage");
            Hp(rat,6);c=Food(panda,rat);Check(c.FinalDamage==0&&rat.CurrentHp==24,"The active window can rescue another genuinely critical incoming hit");lua.AdvanceGameplay(2.6f);Hp(rat,5);c=Food(panda,rat,1);Check(c.FinalDamage==1&&rat.CurrentHp==4&&!c.FoodOverride,"After the window ends, cooldown does not protect a four-HP survivor from real damage");
            Lua("local R=require('Combat.CardRuntime');local s=R.State(CS.ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor("+rat.EntityId+"));assert(s.ironCooldownUntil-R.time>9.7 and s.ironCooldownUntil-R.time<10)");Check(true,"Lv.1 has a full ten-second cooldown measured from the window end");lua.AdvanceGameplay(10.1f);Hp(rat,5);c=Food(panda,rat);Check(c.FoodOverride,"Critical rescue re-arms after its finite cooldown");
            for(int level=2;level<=3;level++)
            {
                Equip(rat,3009,3009,level==3?3009:0);Hp(rat,5);c=Food(panda,rat);Check(c.HealTargetAmount==18+8*(level-1),"Iron Lv."+level+" uses its eight-HP-per-level heal bonus");
                lua.AdvanceGameplay(2.6f);Lua("local R=require('Combat.CardRuntime');local s=R.State(CS.ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor("+rat.EntityId+"));assert(math.abs(s.ironCooldownUntil-R.time-"+(10-2*(level-1)-.1f).ToString(System.Globalization.CultureInfo.InvariantCulture)+")<.12)");Check(true,"Iron Lv."+level+" shortens cooldown by two seconds per level");
            }
            Equip(rat,3009);Hp(rat,12);c=Food(panda,rat,8);Check(c.FoodOverride&&rat.CurrentHp==30,"A hit projected to cross five HP arms the rescue before lethal damage can skip the threshold");
            Equip(rat,3009,3002);Hp(rat,13);c=Food(panda,rat,6);Check(c.FoodOverride&&rat.CurrentHp==31,"Critical check sees vampire vulnerability even when Iron appears earlier in the equipped list");
            Equip(rat,3001,3009);Hp(rat,1);c=Food(panda,rat);Check(rat.CurrentHp==19&&rat.Roguelike.PddLockRemaining==0,"A real Iron rescue is settled before PDD and never falsely starts a lethal shield");
            Equip(rat,3009);Stand(rat,7,0);Hp(rat,30);var food=(FoodItemBase)ArenaFactory.CreateItem(2201,rat.transform.position);rat.EquipItem(food);Check(food.TryEat(rat)&&rat.CurrentHp==48&&_card.ShortText=="铁胃偷吃·真香!","Ready voluntary foreign-food theft heals and names the card as its cause");
            float hp=rat.CurrentHp;food=(FoodItemBase)ArenaFactory.CreateItem(2204,rat.transform.position);rat.EquipItem(food);Check(food.TryEat(rat)&&rat.CurrentHp==hp&&_cue.Text=="呸！难吃!","Repeated foreign-food theft during the shared window/cooldown is bad food again");
            lua.AdvanceGameplay(2.6f);food=(FoodItemBase)ArenaFactory.CreateItem(2204,rat.transform.position);rat.EquipItem(food);Check(food.TryEat(rat)&&rat.CurrentHp==hp&&_cue.Text=="呸！难吃!","Foreign food stays non-healing during the actual cooldown");
            // Native food no longer enters the hand. Full cheeks keep this fixture on
            // the native-cheese digestion branch rather than the newer stash branch.
            int capacity=Mathf.Clamp(AllStarCombatTuning.Current.MaxNuts,1,5);for(int i=0;i<capacity&&rat.Squirrel.StoredNuts<capacity;i++)rat.Squirrel.Collect((FoodItemBase)ArenaFactory.CreateItem(2205,rat.transform.position));
            food=(FoodItemBase)ArenaFactory.CreateItem(2203,rat.transform.position);Check(food.TryConsumeDirectly(rat)&&rat.CurrentHp==hp,"Full-cheek native cheese starts hands-free digestion without instant healing while Iron is cooling down");lua.AdvanceGameplay(1.01f);Check(rat.CurrentHp>hp,"Own cheese grants its native healing after one second despite Iron cooldown");
            Equip(cat,3009);Hp(cat,cat.MaxHp);int[] negatives={2102,2103,2004};foreach(int id in negatives){cat.SetStatus(EAnimalStatus.Normal,0);c=Reaction(panda,cat,id,5);Check(c.FinalDamage>0&&!c.FoodOverride&&c.HealTargetAmount==0,"Non-food negative item "+id+" is never passively immunized by Iron");}
            var originalNet=GameEntry.Instance.NetService;var property=typeof(GameEntry).GetProperty("NetService");try
            {
                property.SetValue(GameEntry.Instance,new LocalLoopbackNetService());var method=typeof(ClientWorldReplicator).GetMethod("OnCombatCue",BindingFlags.Instance|BindingFlags.NonPublic);
                method.Invoke(GameEntry.Instance.Replicator,new object[]{new CombatCuePacket{CueType=ECombatCueType.AbilityReaction,EntityId=cat.EntityId,IntA=8,FloatA=.75f,Position=cat.transform.position,Text="呕！熏晕了!"}});
                Check(_cue.EntityId==cat.EntityId&&_cue.Text=="呕！熏晕了!","Existing client combat-cue consumer republishes causal reactions without any new Lua delegate");
            }finally{property.SetValue(GameEntry.Instance,originalNet);}
            Check(P1MultiplayerAndEmoteSmokeCheck.RunSelfCheck(),"Existing P1 emote art, wheel sectors and cooldown self-check still passes");
            Check(Time.timeScale==clock&&Time.fixedDeltaTime==step,"Camera fade, causes and Iron timers leave both global simulation clocks unchanged");Check(_warnings.Count==0,"Camera/Iron native runtime reports zero warnings or errors");
        }
        private IEnumerator Capture(string name)
        {
            var camera=Camera.main;var previous=camera.targetTexture;var active=RenderTexture.active;var rt=RenderTexture.GetTemporary(1440,900,24,RenderTextureFormat.ARGB32);var canvases=GetComponentsInChildren<Canvas>();camera.targetTexture=rt;foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceCamera;c.worldCamera=camera;c.planeDistance=.5f;}
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;var picture=new Texture2D(1440,900,TextureFormat.RGBA32,false);picture.ReadPixels(new Rect(0,0,1440,900),0,0);picture.Apply();File.WriteAllBytes(Path.Combine(_output,name),picture.EncodeToPNG());Destroy(picture);foreach(var c in canvases){c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;}camera.targetTexture=previous;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);
        }
        private void Complete(bool passed,string error){Cleanup();File.WriteAllText(Path.Combine(_output,"camera-iron-runtime-result.json"),JsonUtility.ToJson(new Report{passed=passed,error=error,checks=_checks.ToArray(),warnings=_warnings.ToArray()},true));Debug.Log("[CAMERA IRON] "+(passed?"PASSED":"FAILED: "+error));Application.Quit(passed?0:1);}
        private void Cleanup(){Application.logMessageReceived-=OnLog;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Unsubscribe<CardTriggeredEvent>(OnCard);}
        private void OnDestroy()=>Cleanup();
    }
}
