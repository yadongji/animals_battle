using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Presentation
{
    /// <summary>Explicit solo sandbox. Leaving starts a clean normal match; preview clocks never leak into a session.</summary>
    [DefaultExecutionOrder(-100)]public sealed class ComedyLabController:MonoBehaviour
    {
        public static ComedyLabController Instance{get;private set;}
        public static bool IsActive=>Instance&&Instance._active;
        public static float VisualDeltaTime=>(IsActive?Time.deltaTime:Time.unscaledDeltaTime)*ArenaKoSlowMoController.VisualScale;
        public static float PreviewTime=>IsActive?Time.time:Time.unscaledTime;
        private bool _active,_hideBefore,_flatLoop,_comparison;private int _animalBefore=1001,_opponentsBefore=4;
        private ArenaThirdPersonCamera _camera;private EArenaCameraMode _cameraMode;private bool _autoTarget;
        private ArenaCameraProfile _profileBefore;
        private int _bounces;private float _bounceNext;
        private bool _gaitLoop;private byte _catGaitDemo;private float _catDemoStart;
        private int _catSlapsLeft;private float _catSlapAt;private bool _laserDemo;
        public bool IsLoopingGait=>_active&&_gaitLoop;
        private readonly DamageContext _demoHit=new();
        public int SelectedAnimalId{get;private set;}=1001;
        public AnimalSkinProfile CurrentSkinProfile{get;private set;}
        public AnimalEntity Subject=>ArenaWorld.Instance?ArenaWorld.Instance.LocalPlayer:null;
        public string LastMessage{get;private set;}="";
        private void Awake()=>Instance=this;
        public bool EnterLab()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(_active)return true;
            var entry=GameEntry.Instance;var world=ArenaWorld.Instance;
            if(!Application.isPlaying||!world||!entry||!ArenaWorld.IsAuthoritative||entry.NetService.IsMultiplayerSession){LastMessage="实验室只在单人 Play 模式使用；请先返回单人模式。";return false;}
            _animalBefore=Subject?Subject.AnimalConfigId:1001;_opponentsBefore=Mathf.Clamp(world.Animals.Count-1,1,4);
            _camera=Camera.main?Camera.main.GetComponent<ArenaThirdPersonCamera>():null;
            if(_camera){_cameraMode=_camera.Mode;_autoTarget=_camera.AutoFindLocalPlayer;var p=_camera.FreeOrbitThirdPerson;_profileBefore=new ArenaCameraProfile{Pitch=p.Pitch,Distance=p.Distance,LookAtHeight=p.LookAtHeight,FollowSmoothness=p.FollowSmoothness,FOV=p.FOV,ForwardLookAhead=p.ForwardLookAhead};}
            _hideBefore=ArenaCombatFeedbackTuning.Current.HideStatusTextCues;_active=true;SetPreviewSpeed(1);SetSpecies(_animalBefore);LastMessage="实验室已进入：AI / 回合计时 / 刷物暂停；退出会恢复所选角色的全新正常对局。";return true;
#else
            return false;
#endif
        }
        public void ExitLab()=>ExitLab(true);
        private void ExitLab(bool restart)
        {
            if(!_active)return;
            _active=false;_gaitLoop=false;_flatLoop=false;_bounces=0;
            ArenaDynamicMusicDirector.Instance?.ReturnToAutomatic(false);
            // Only this sandbox owns timeScale writes. Both explicit exit and Play teardown restore 1.
            Time.timeScale=1;
            ArenaCombatFeedbackTuning.Current.HideStatusTextCues=_hideBefore;
            ComedyStatusVfxController.Instance?.Clear();
            if(_camera&&_profileBefore!=null){var p=_camera.FreeOrbitThirdPerson;p.Pitch=_profileBefore.Pitch;p.Distance=_profileBefore.Distance;p.LookAtHeight=_profileBefore.LookAtHeight;p.FollowSmoothness=_profileBefore.FollowSmoothness;p.FOV=_profileBefore.FOV;p.ForwardLookAhead=_profileBefore.ForwardLookAhead;_camera.Mode=_cameraMode;_camera.AutoFindLocalPlayer=_autoTarget;}
            if(restart&&Application.isPlaying&&ArenaWorld.IsAuthoritative&&ArenaWorld.Instance)
            {ArenaWorld.Instance.StartRound(_animalBefore,_opponentsBefore);if(_camera)_camera.Target=Subject?Subject.transform:null;}
            LastMessage="已退出：速度 1.0，AI / 选牌 / 回合倒计时恢复。";
        }
        public void SetPreviewSpeed(float speed)
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(!_active)return;
            Time.timeScale=speed<.375f?.25f:speed<.75f?.5f:1;
#endif
        }
        public void SetHideStatusText(bool hide){if(_active)ArenaCombatFeedbackTuning.Current.HideStatusTextCues=hide;}
        public void SetSpecies(int id)
        {
            if(!_active||id<1001||id>1005)return;SelectedAnimalId=id;_gaitLoop=false;_flatLoop=false;_bounces=0;_comparison=false;
            if(CurrentSkinProfile&&CurrentSkinProfile.AnimalConfigId!=0&&CurrentSkinProfile.AnimalConfigId!=id)CurrentSkinProfile=null;
            var world=ArenaWorld.Instance;world.StartRound(id,4);XLuaManager.Instance.AutoConfirmDraft();
            for(int i=0;i<world.Animals.Count;i++)
            {
                var actor=world.Animals[i];var ai=actor.GetComponent<ArenaAIController>();if(ai)ai.enabled=false;
                ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);actor.SpecialGauge=0;
                Stand(actor,new Vector3((i-2)*3.5f,0,4));
                if(actor.Beetle&&actor.Beetle.Ball)
                {
                    var ball=actor.Beetle.Ball;
                    if(actor.EntityId!=1)ball.gameObject.SetActive(false);
                    else{var point=Quaternion.Euler(0,60,0)*Vector3.forward*(actor.CollisionRadius+.8f);point.y=.65f*ball.Size;ball.Body.position=point;ball.transform.position=point;ball.Body.linearVelocity=Vector3.zero;ball.Body.angularVelocity=Vector3.zero;}
                }
            }
            ClearItems();world.ClearInputs();Stand(Subject,Vector3.zero);
            if(Subject&&Subject.Beetle){var pose=Quaternion.Euler(0,60,0);Subject.transform.rotation=pose;Subject.Body.rotation=pose;Subject.Movement.SetInput(Vector2.zero,pose*Vector3.forward);}
            if(CurrentSkinProfile)ApplySkin(CurrentSkinProfile);
            if(_camera){_camera.Mode=EArenaCameraMode.FreeOrbitThirdPerson;_camera.AutoFindLocalPlayer=true;_camera.Target=Subject.transform;_camera.FreeOrbitThirdPerson.Distance=9.5f;_camera.FreeOrbitThirdPerson.Pitch=25;_camera.FreeOrbitThirdPerson.ForwardLookAhead=0;_camera.SnapToTarget();}
        }
        private static void ClearItems()
        {
            var world=ArenaWorld.Instance;
            for(int i=world.Items.Count-1;i>=0;i--){var item=world.Items[i];if(item is BasketballWeapon ball&&ball.PooledSignature){ball.ParkSignature();continue;}world.UnregisterItem(item);if(item){item.gameObject.SetActive(false);Destroy(item.gameObject);}}
        }
        private static void Stand(AnimalEntity actor,Vector3 point)
        {
            if(!actor)return;
            if(actor.ActiveProp&&actor.ActiveProp.Batch2){actor.ActiveProp.Batch2.BreakCar();actor.ActiveProp.Batch2.ReleaseSnow();}
            actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>()?.ResetComedyPresentation();actor.Chaos?.ResetState();actor.Cat?.CancelBury();actor.Cat?.ResetCombatState();if(actor.GetComponent<AnimalDigestionComp>() is {IsDigesting:true})AnimalEffects.Action(actor,8);actor.Seagull?.Cancel();actor.RestChair?.Leave();actor.Carry.DropAll();actor.Flight.CancelFlight();actor.SetStatus(EAnimalStatus.Normal,0);actor.Movement.ResetControl();actor.Movement.SetInput(Vector2.zero,Vector3.forward);
            actor.ComedyProps?.SetBrokenChairRemaining(0);actor.BeginFoodMorph(0,.1f);actor.ApplyHpDelta(10000);actor.Stamina.Restore(3);point.y=actor.StandingHeight;
            actor.Body.isKinematic=false;actor.Body.useGravity=true;actor.Body.linearVelocity=Vector3.zero;actor.Body.angularVelocity=Vector3.zero;actor.Body.position=point;actor.transform.SetPositionAndRotation(point,Quaternion.identity);Physics.SyncTransforms();
        }
        public void ApplySkin(AnimalSkinProfile skin)
        {
            if(!_active||!Subject||(skin&&skin.AnimalConfigId!=0&&skin.AnimalConfigId!=SelectedAnimalId))return;
            CurrentSkinProfile=skin;
            foreach(var actor in ArenaWorld.Instance.Animals)if(actor&&actor.AnimalConfigId==SelectedAnimalId)actor.GetComponentInChildren<PaperBillboardVisual>()?.ApplySkinProfile(skin);
        }
        private AnimalEntity CloneSlot(int index,Vector3 point)
        {
            var world=ArenaWorld.Instance;var old=world.Animals[index];LuaCombatBridge.UnregisterActor(old);old.gameObject.SetActive(false);Destroy(old.gameObject);
            var actor=ArenaFactory.CreateAnimal(index+1,SelectedAnimalId,point+Vector3.up,world.RoundRoot);world.Animals[index]=actor;
            actor.gameObject.AddComponent<AnimalWorldPresentationSource>().Initialize(actor);LuaCombatBridge.RegisterActor(actor);Stand(actor,point);if(CurrentSkinProfile)actor.GetComponentInChildren<PaperBillboardVisual>()?.ApplySkinProfile(CurrentSkinProfile);return actor;
        }
        public void Compare(EComedyVfxSlot slot)
        {
            if(!_active)return;SetSpecies(slot==EComedyVfxSlot.CatBuryLitter?1004:SelectedAnimalId);
            var world=ArenaWorld.Instance;Stand(Subject,new Vector3(-3.2f,0,0));CloneSlot(1,Vector3.zero);CloneSlot(2,new Vector3(3.2f,0,0));
            for(int i=3;i<world.Animals.Count;i++)world.Animals[i].gameObject.SetActive(false);
            if(_camera){_camera.AutoFindLocalPlayer=false;_camera.Target=world.Animals[1].transform;_camera.FreeOrbitThirdPerson.Distance=13.5f;_camera.SnapToTarget();}
            var entry=ComedyVfxCatalog.Current.Find(slot);int count=entry==null?0:Mathf.Min(3,entry.Candidates.Count);
            for(int i=0;i<count;i++)ComedyStatusVfxController.Instance?.Play(world.Animals[i],slot,i);
            _comparison=true;
            LastMessage="左 A / 中 B / 右 C；同一角色、同一时刻，候选按钮可单独重播。";
        }
        public void Preview(EComedyVfxSlot slot,int index=-1)
        {if(_active&&Subject)ComedyStatusVfxController.Instance?.Play(Subject,slot,index);}
        public void PreviewCandidate(EComedyVfxSlot slot,int index)
        {if(!_active)return;var world=ArenaWorld.Instance;var actor=index>=0&&index<3&&world.Animals[index].AnimalConfigId==SelectedAnimalId?world.Animals[index]:Subject;ComedyStatusVfxController.Instance?.Play(actor,slot,index);}
        public void Demo(string action)
        {
            if(!_active||!Subject)return;foreach(var preview in ArenaWorld.Instance.Animals)preview.Stains?.ApplySnapshot(0,0);_gaitLoop=false;_flatLoop=false;_catSlapsLeft=0;_laserDemo=false;_catGaitDemo=0;
            if(action.StartsWith("cat-",System.StringComparison.Ordinal)&&SelectedAnimalId!=1004)SetSpecies(1004);
            if((action=="bury"||action=="hiss")&&SelectedAnimalId!=1004)SetSpecies(1004);
            if((action.StartsWith("panda-face-")||action.StartsWith("boss-")||action=="panda-roll")&&SelectedAnimalId!=1001)SetSpecies(1001);
            if(action.StartsWith("rooster-",System.StringComparison.Ordinal)&&SelectedAnimalId!=1005)SetSpecies(1005);
            if(action.StartsWith("squirrel-",System.StringComparison.Ordinal)&&SelectedAnimalId!=1003)SetSpecies(1003);
            if(_comparison)SetSpecies(SelectedAnimalId);
            ComedyStatusVfxController.Instance?.Clear();
            var actor=Subject;var world=ArenaWorld.Instance;var enemy=world.Animals[1];
            world.ClearInputs();
            Stand(actor,Vector3.zero);
            var paper=actor.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();if(paper)paper.PreviewFullHeadExpression(EFaceExpression.Normal,0);
            switch(action)
            {
                case "wardrobe-crown":actor.SetHat(1);break;
                case "wardrobe-cap":actor.SetHat(2);break;
                case "wardrobe-bow":actor.SetHat(3);break;
                case "wardrobe-fish":actor.SetHat(4);break;
                case "rooster-kick":Stand(enemy,new Vector3(0,0,1.5f));actor.Carry.DropAll();actor.Attack.Tick(10);actor.Attack.TryAttack();break;
                case "rooster-basketball":Stand(enemy,new Vector3(0,0,1.6f));actor.Seagull.SummonOrEquipBasketball(true);actor.Attack.Tick(10);actor.Attack.TryAttack();break;
                case "rooster-dash":Stand(enemy,new Vector3(0,0,3.2f));actor.Seagull.ResetCooldown();actor.Seagull.SummonOrEquipBasketball(true);actor.Seagull.ResetCooldown();actor.Seagull.TryAbility();break;
                case "rooster-throw":Stand(enemy,new Vector3(0,0,5.2f));actor.Seagull.SummonOrEquipBasketball(true);actor.Carry.TryThrow(Vector3.forward);break;
                case "rooster-reject-chair":var chairObj=ArenaFactory.CreateItem(2001,new Vector3(0,.35f,1.2f));actor.Carry.DropAll();actor.Carry.SwapItem(chairObj);break;
                case "squirrel-hop":_gaitLoop=true;break;
                case "balloon":Stand(enemy,new Vector3(0,0,3));actor.EquipItem(ArenaFactory.CreateItem(2402,actor.transform.position));break;
                case "balloon-boom":Stand(enemy,new Vector3(1.6f,0,0));var balloon=(MagneticBalloonItem)ArenaFactory.CreateItem(2402,actor.transform.position);actor.EquipItem(balloon);balloon.Explode();break;
                case "plunger-face":actor.Chaos.AttachFace();break;
                case "plunger-drag":Stand(enemy,new Vector3(0,0,1.3f));actor.EquipItem(ArenaFactory.CreateItem(2403,actor.transform.position));actor.Attack.Tick(10);actor.Attack.TryAttack();_gaitLoop=true;break;
                case "cat-slaps":Stand(enemy,new Vector3(0,0,1.35f));actor.Attack.Tick(10);_catSlapsLeft=3;_catSlapAt=Time.time;break;
                case "cat-stroll":_catGaitDemo=1;_catDemoStart=Time.time;_gaitLoop=true;break;
                case "cat-wheels":_catGaitDemo=2;_catDemoStart=Time.time;_gaitLoop=true;break;
                case "cat-smug":actor.Cat.CelebrateSlap();break;
                case "cat-fat":actor.SetCatSkin(1);break;
                case "cat-slim":actor.SetCatSkin(0);break;
                case "cat-kick":Stand(enemy,new Vector3(0,0,3.6f));actor.Cat.TryAbility();break;
                case "cat-laser":Stand(enemy,new Vector3(4,0,3));enemy.EquipItem(ArenaFactory.CreateItem(LaserPointerItem.ConfigId,enemy.transform.position));_laserDemo=true;break;
                case "cat-loaf":foreach(var scene in SceneInteractions.Objects)if(scene is RestChairInteractable chair){Stand(actor,chair.transform.position);chair.OnInteract(actor);break;}break;
                case "cat-face-normal":paper.PreviewFullHeadExpression(EFaceExpression.Normal,6);break;
                case "cat-face-attack":paper.PreviewFullHeadExpression(EFaceExpression.AttackOrSmug,6);break;
                case "cat-face-laser":paper.PreviewFullHeadExpression(EFaceExpression.LaserHypnosis,6);break;
                case "cat-face-exhausted":paper.PreviewFullHeadExpression(EFaceExpression.Exhausted,6);break;
                case "cat-face-hiss":paper.PreviewFullHeadExpression(EFaceExpression.Hiss,6);break;
                case "cat-face-stink":paper.PreviewFullHeadExpression(EFaceExpression.WeakStink,6);break;
                case "cat-face-headache":paper.PreviewFullHeadExpression(EFaceExpression.HeadacheSquint,6);break;
                case "cat-face-crushed":actor.SetStatus(EAnimalStatus.Crushed,6);break;
                case "layered-belly":SetSpecies(1001);_gaitLoop=true;break;
                case "boss-reset":AnimalEffects.Cue(actor,35,null,.3f);break;
                case "boss-break":AnimalEffects.Cue(actor,36,null,.35f);break;
                case "panda-face-normal":paper?.PreviewFullHeadExpression(EFaceExpression.Normal,3);break;
                case "panda-face-smug":paper?.PreviewFullHeadExpression(EFaceExpression.AttackOrSmug,3);break;
                case "panda-face-sleep":actor.SetStatus(EAnimalStatus.Sleep,3);break;
                case "panda-face-headache":EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=actor.EntityId,Kind=22,Duration=DurianComedyTuning.Current.BrokenChairDuration});break;
                case "panda-face-stink":AnimalEffects.Cue(actor,3,null,1.2f);break;
                case "panda-face-burp":paper?.PreviewFullHeadExpression(EFaceExpression.Burp,3);break;
                case "panda-face-scared":paper?.PreviewFullHeadExpression(EFaceExpression.ScaredOrLifted,3);break;
                case "panda-face-crushed":actor.SetStatus(EAnimalStatus.Crushed,3600);_flatLoop=true;break;
                case "study-paint":for(int i=0;i<3;i++){_demoHit.Reset(enemy,actor,2302,3,EDamageTag.Physical,Vector3.forward,0);_demoHit.CanBeBlocked=false;DamagePipeline.Resolve(_demoHit);}break;
                case "study-cross":_demoHit.Reset(enemy,actor,2301,6,EDamageTag.Physical,Vector3.forward,0);_demoHit.CanBeBlocked=false;DamagePipeline.Resolve(_demoHit);break;
                case "study-erase":_demoHit.Reset(enemy,actor,2303,7,EDamageTag.Physical,Vector3.forward,0);_demoHit.CanBeBlocked=false;DamagePipeline.Resolve(_demoHit);break;
                case "study-tower":
                    ArenaMapManager.Instance.SelectMap(1,false);var tower=ArenaMapManager.Instance.Towers[0];Stand(actor,tower.transform.position+Vector3.right*2);Stand(enemy,tower.transform.position+Vector3.right*3.5f);for(int i=0;i<3;i++)tower.ReceiveHit(world.Animals[2],Vector3.right);break;
                case "study-vent":ArenaMapManager.Instance.SelectMap(1,false);Stand(actor,ArenaMapManager.Instance.Vent.transform.position);break;
                case "chair-slam":
                    Stand(enemy,new Vector3(0,0,1.6f));actor.EquipItem(ArenaFactory.CreateItem(2001,actor.transform.position));actor.Attack.Tick(10);actor.Attack.TryAttack();break;
                case "chair-idle":ArenaFactory.CreateItem(2001,new Vector3(0,.35f,1.8f));break;
                case "chair-held":actor.EquipItem(ArenaFactory.CreateItem(2001,actor.transform.position));break;
                case "carry-durian":actor.EquipItem(ArenaFactory.CreateItem(2102,actor.transform.position));break;
                case "carry-opponent":Stand(enemy,new Vector3(0,0,.8f));enemy.SetStatus(EAnimalStatus.Stun,3);actor.Carry.TryLift(enemy);break;
                case "chair":
                    Stand(enemy,new Vector3(0,0,-1.6f));enemy.EquipItem(ArenaFactory.CreateItem(2001,enemy.transform.position));enemy.Attack.Tick(10);enemy.Attack.TryAttack();break;
                case "flat":actor.SetStatus(EAnimalStatus.Crushed,3600);_flatLoop=true;break;
                case "frisbee":
                    actor.SetStatus(EAnimalStatus.Crushed,2.6f);_demoHit.Reset(enemy,actor,0,2,EDamageTag.Physical,Vector3.right,12,true);_demoHit.FeedbackKind=EHitFeedbackKind.HeavyMelee;DamagePipeline.Resolve(_demoHit);break;
                case "digest":
                    actor.ApplyHpDelta(-actor.MaxHp*.55f);int foodId=SelectedAnimalId==1005?2104:SelectedAnimalId+1200;
                    var food=(FoodItemBase)ArenaFactory.CreateItem(foodId,actor.transform.position);actor.EquipItem(food);food.TryEat(actor);break;
                case "stink":actor.SetStatus(EAnimalStatus.Stun,1.2f);AnimalEffects.Cue(actor,3,"呕！熏晕了!",1.2f);break;
                case "happy":AnimalEffects.Cue(actor,1,"臭味相投!",.8f);break;
                case "bounce":_bounces=3;_bounceNext=Time.time;break;
                case "sleep":actor.SetStatus(EAnimalStatus.Sleep,20);break;
                case "hiss":AnimalEffects.Cue(actor,2,"哈——!",.8f);break;
                case "bury":SmellZone.Create(actor.transform.position+actor.transform.forward*1.2f,enemy);break;
                case "durian-head":
                    for(int i=world.Items.Count-1;i>=0;i--)if(world.Items[i] is DurianItem prior){prior.gameObject.SetActive(false);Destroy(prior.gameObject);}
                    var fruit=(DurianItem)ArenaFactory.CreateItem(2102,actor.transform.position-Vector3.forward*2);fruit.OnThrown(enemy,Vector3.forward*8);fruit.OnHitEntity(actor,actor.VisualRig.HeadAnchor.position);break;
                case "durian-burst":var burst=(DurianItem)ArenaFactory.CreateItem(2102,actor.transform.position+actor.transform.forward*1.8f);burst.Burst(burst.transform.position);break;
                case "broken-chair":EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=actor.EntityId,Kind=22,Duration=DurianComedyTuning.Current.BrokenChairDuration});_gaitLoop=true;break;
                case "pop-eyeballs":paper?.LayeredRig?.PopEyeballs?.TriggerPop(.42f);break;
                case "normal":paper?.LayeredRig?.PopEyeballs?.Cancel();break;
                case "gait":_gaitLoop=true;break;
                case "space":actor.Attack.TryDefend();break;
                case "panda-roll":actor.Attack.TryDefend();break;
                case "attack":
                    Stand(enemy,new Vector3(0,0,1.55f));actor.Carry.DropAll();actor.Attack.Tick(10);actor.Attack.TryAttack();break;
                case "throw":
                    Stand(enemy,new Vector3(0,0,5.2f));
                    if(SelectedAnimalId==1005){actor.Seagull.SummonOrEquipBasketball(true);actor.Carry.TryThrow(Vector3.forward);}
                    else{var th=ArenaFactory.CreateItem(2001,actor.transform.position);actor.EquipItem(th);actor.Carry.TryThrow(Vector3.forward);}
                    break;
                case "bumper-car":
                    Stand(enemy,new Vector3(0,0,4.5f));actor.ActiveProp?.Equip(2508);actor.ActiveProp?.TryUse(Vector3.forward);break;
                case "snowball":
                    Stand(enemy,new Vector3(0,0,4.0f));actor.ActiveProp?.Equip(2510);actor.ActiveProp?.TryUse(Vector3.forward);break;
                case "prop-glue":
                    actor.ActiveProp?.Equip(2501);actor.ActiveProp?.TryUse(Vector3.forward);_gaitLoop=true;break;
                case "prop-taser":
                    Stand(enemy,new Vector3(0,0,2.8f));enemy.transform.forward=Vector3.back;enemy.ActiveProp?.Equip(2502);enemy.ActiveProp?.TryUse(Vector3.back);break;
                case "prop-rocket":
                    Stand(enemy,new Vector3(0,0,3.2f));enemy.transform.forward=Vector3.back;enemy.ActiveProp?.Equip(2503);enemy.ActiveProp?.TryUse(Vector3.back);break;
                case "prop-smoke":
                    actor.ActiveProp?.Equip(2506);actor.ActiveProp?.TryUse(Vector3.forward);break;
                case "prop-tnt":
                    Stand(enemy,new Vector3(0,0,3.2f));actor.ActiveProp?.Equip(2504);actor.ActiveProp?.TryUse(Vector3.forward);break;
                case "shiba-bite":
                    if(SelectedAnimalId!=1002)SetSpecies(1002);actor=Subject;enemy=world.Animals[1];
                    Stand(actor,Vector3.zero);Stand(enemy,new Vector3(0,0,1.35f));actor.Beetle?.TryBeginBite(enemy);break;
                case "shiba-pounce":
                    if(SelectedAnimalId!=1002)SetSpecies(1002);actor=Subject;enemy=world.Animals[1];
                    Stand(actor,Vector3.zero);Stand(enemy,new Vector3(0,0,4.4f));actor.Attack.TryDefend();break;
                case "squirrel-stuff":
                    if(SelectedAnimalId!=1003)SetSpecies(1003);actor=Subject;Stand(actor,Vector3.zero);
                    for(int k=0;k<4;k++){var nut=(FoodItemBase)ArenaFactory.CreateItem(2205,actor.transform.position);actor.Squirrel?.Collect(nut);}break;
                case "squirrel-swallow":
                    if(SelectedAnimalId!=1003)SetSpecies(1003);actor=Subject;Stand(actor,Vector3.zero);actor.ApplyHpDelta(-35);
                    for(int k=0;k<4;k++){var nut=(FoodItemBase)ArenaFactory.CreateItem(2205,actor.transform.position);actor.Squirrel?.Collect(nut);}
                    actor.Squirrel?.TrySwallow();break;
                case "squirrel-spill":
                    if(SelectedAnimalId!=1003)SetSpecies(1003);actor=Subject;Stand(actor,Vector3.zero);
                    for(int k=0;k<4;k++){var nut=(FoodItemBase)ArenaFactory.CreateItem(2205,actor.transform.position);actor.Squirrel?.Collect(nut);}
                    actor.Squirrel?.Spill();break;
            }
        }
        public void PreviewEmote(int id){if(_active&&Subject)EventBus.Instance.Publish(new AnimalEmoteEvent{EntityId=Subject.EntityId,EmoteId=id});}
        private void Update()
        {
            if(!_active)return;
            if(_catSlapsLeft>0&&Time.time>=_catSlapAt&&Subject){if(Subject.Attack.TryAttack())_catSlapsLeft--;_catSlapAt=Time.time+.12f;}
            if(_laserDemo&&Subject&&ArenaWorld.Instance.Animals.Count>1){var holder=ArenaWorld.Instance.Animals[1];var point=Subject.transform.position+(Mathf.Repeat(Time.time,4)<2?Vector3.right:Vector3.back)*2;GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand{EntityId=holder.EntityId,AttackHeld=true,HasAimPoint=true,AimWorldPoint=point,AimDirection=point-holder.transform.position});}
            if(_bounces>0&&Time.time>=_bounceNext&&Subject)
            {EventBus.Instance.Publish(new HitFeedbackEvent{TargetId=Subject.EntityId,Kind=EHitFeedbackKind.WallSlam,Position=Subject.transform.position+Vector3.right*.5f,Direction=Vector3.left,PhysicalContact=true});_bounces--;_bounceNext=Time.time+.28f;}
        }
        private void FixedUpdate(){if(_active&&(_flatLoop||_gaitLoop)&&Subject){float phase=Time.time*(_gaitLoop?1.5f:.9f);var axis=new Vector2(Mathf.Cos(phase),Mathf.Sin(phase))*(_gaitLoop?.7f:1);if(_catGaitDemo>0){float age=Time.time-_catDemoStart;float cycle=_catGaitDemo==1?.50f:1.40f;bool move=Mathf.Repeat(age,cycle)<(_catGaitDemo==1?.32f:1.02f);float direction=Mathf.FloorToInt(age/cycle)%2==0?1:-1;axis=move?Vector2.right*direction*(_catGaitDemo==1?.55f:1):Vector2.zero;}GameEntry.Instance.NetService.SendInputToHost(new PlayerInputCommand{EntityId=Subject.EntityId,MoveAxis=axis,AimDirection=_gaitLoop?new Vector3(axis.x,0,axis.y):Vector3.forward});}}
        private void OnDisable()=>ExitLab(false);
        private void OnDestroy(){ExitLab(false);if(Instance==this)Instance=null;}
    }
}
