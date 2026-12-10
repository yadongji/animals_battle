using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.Config;

namespace ArenaAnimals.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent, DefaultExecutionOrder(100)]
    public sealed class PaperBillboardVisual : MonoBehaviour
    {
        [Header("RGBA state textures (empty slots fall back to Idle)")]
        public Texture2D IdleTex, WalkTex, AttackTex, SleepTex, CrushedTex, HurtOrStunTex;
        [Header("Modular body and face (legacy state images remain as fallback)")]
        public bool UseModularFace;
        public Texture2D BodyTex;
        public FaceExpressionSet FaceExpressions;
        public AnimalSkinProfile SkinProfile;
        public AnimalSkinProfile CurrentSkin{get;private set;}
        private LayeredPaperRig _layeredRig;private LayeredPaperPartSet _defaultParts;private Color _presentationTint=Color.white;
        public LayeredPaperRig LayeredRig=>_layeredRig;private LayeredPaperPartSet _catParts;public LayeredPaperPartSet CatLayeredParts=>_catParts;public void SetCatLayeredParts(LayeredPaperPartSet parts){if(_catParts==parts)return;_catParts=parts;UpdateLayeredRig();}
        public bool Uses3DModel=>_skinModel;
        private PandaRollBallVisual _rollBall;private float _rollUnfoldStart=-100;
        public PandaRollBallVisual RollBallVisual=>_rollBall;
        private CatRestBallVisual _catRest;
        public CatRestBallVisual CatRestVisual=>_catRest;
        public bool IsCatRestBallVisible=>_catRest&&_catRest.IsVisible;
        public bool HasVisibleRestMelon=>_restMelon&&_restMelon.gameObject.activeInHierarchy;
        public bool IsPandaRollVisual=>_owner&&_owner.AnimalConfigId==1001&&_owner.IsAlive&&!_owner.IsCarried&&(_owner.CurrentStatus==EAnimalStatus.Normal||_owner.CurrentStatus==EAnimalStatus.Exhausted)&&((_owner.Panda&&_owner.Panda.IsRolling)||SpaceVisualKind==23);
        public void BeginPandaRollUnfold(){_rollUnfoldStart=_poseTime;_layeredRig?.ResetSpring();}
        public PaperWeaponOrbit ChairOrbit=>_chairOrbit;
        private EFaceExpression _previewFace;private float _previewFaceUntil;
        public EFaceExpression CurrentFaceExpression=>_poseTime<_previewFaceUntil?_previewFace:SelectFace();
        public void PreviewFullHeadExpression(EFaceExpression expression,float duration){_previewFace=expression;_previewFaceUntil=_poseTime+Mathf.Max(0,duration);}
        public Color CurrentBodyTint=>_presentationTint;
        private int _catSlapSide;
        private float _chairStart=-100,_chairUntil,_stuffUntil;private bool _chairCrushMask,_chairCrushSeen;
        internal bool IsChairLaydown=>_owner&&_owner.IsAlive&&!_owner.IsCarried&&!_owner.IsRestingAtChair&&!_owner.IsRestingSpectator&&Time.unscaledTime<_chairUntil;
        internal bool IsPancakePresentation=>_owner&&_owner.HasStatus(EAnimalStatus.Crushed)&&!_chairCrushMask;
        internal float ChairLayBlend=>IsChairLaydown?Mathf.Min(Mathf.Clamp01((Time.unscaledTime-_chairStart)/.035f),Mathf.Clamp01((_chairUntil-Time.unscaledTime)/Mathf.Max(.01f,AllStarCombatTuning.Current.ChairLayReturn))):0;
        internal float ChairRecoverPulse{get{float age=Time.unscaledTime-_chairUntil;return _chairStart>-90&&age>=0&&age<.18f?Mathf.Sin(age/.18f*Mathf.PI*2)*(1-age/.18f):0;}}
        internal float StuffMouthProgress=>_stuffUntil>Time.unscaledTime?Mathf.Clamp01(1-(_stuffUntil-Time.unscaledTime)/Mathf.Max(.01f,AllStarCombatTuning.Current.ChestnutStuffDuration)):-1;
        public int CatSlapSide=>_catSlapSide;
        public float EmptyAttackPoseAge=>_weaponAttack?100:Mathf.Max(0,_poseTime-_attackStart);
        private float _pandaSpinStart=-100,_pandaSpinDuration,_pandaSpinFacing;private int _pandaSpinCombo;private bool _pandaWasSpinning;
        internal bool IsPandaSpinVisual=>_owner&&_owner.Panda&&_owner.IsAlive&&!_owner.IsCarried&&_owner.HeldItem==null&&!IsPandaRollVisual&&!_owner.IsRestingAtChair&&!_owner.IsRestingSpectator&&(_owner.CurrentStatus==EAnimalStatus.Normal||_owner.CurrentStatus==EAnimalStatus.Exhausted||_owner.CurrentStatus==EAnimalStatus.Crushed)&&_poseTime>=_pandaSpinStart&&_poseTime-_pandaSpinStart<_pandaSpinDuration;
        internal float PandaSpinVisualDegrees{get{float u=Mathf.Clamp01((_poseTime-_pandaSpinStart)/Mathf.Max(.001f,_pandaSpinDuration));return (1-Mathf.Pow(1-u,3))*(_pandaSpinCombo==3?720:360);}}
        private void CancelPandaSpinVisual()
        {
            if(_owner&&_owner.Panda)_owner.Panda.CancelSpinCue();
            if(_pandaWasSpinning&&flipRoot){_flipFrom=_flipTo=_pandaSpinFacing;_flipElapsed=FlipDuration;flipRoot.localRotation=Quaternion.Euler(0,_pandaSpinFacing,0);}
            _pandaWasSpinning=false;_pandaSpinStart=-100;
        }
        private void UpdateLayeredRig()
        {
            int id=_owner?_owner.AnimalConfigId:GetComponent<AnimalComedyPropAttachComp>()?.PreviewAnimalId??0;
            var set=SkinProfile&&SkinProfile.LayeredParts?SkinProfile.LayeredParts:null;
            if(!set&&id>=1001&&id<=1006&&(!SkinProfile||(!SkinProfile.OverrideBodyTex&&!SkinProfile.Override3DModelPrefab)))
            {if(!_defaultParts){var fallback=Resources.Load<AnimalSkinProfile>("Skins/Default_"+id);_defaultParts=fallback&&fallback.LayeredParts?fallback.LayeredParts:id==1001?Resources.Load<LayeredPaperPartSet>("PandaLayeredParts"):null;}set=_defaultParts;}
            if(id==1004&&_catParts&&(!set||set.ArtId=="commercial_cat_1004_cel_v1"||set.ArtId=="commercial_cat_1004_fat_orange_v1"))set=_catParts;
            if(set&&(!_layeredRig||_layeredRig.Parts!=set||!_layeredRig.Root)){if(!_layeredRig)_layeredRig=GetComponent<LayeredPaperRig>();if(!_layeredRig)_layeredRig=gameObject.AddComponent<LayeredPaperRig>();_layeredRig.Configure(this,set);}
            if(set){FaceOffset=set.FacePosition;FaceScale=set.FaceSize;if(set.Faces&&(!SkinProfile||!SkinProfile.OverrideFaces))FaceExpressions=set.Faces;}
            bool active=set&&!_skinModel&&!IsPandaRollVisual&&(MorphEntry==null||IsDigestingVisual);
            if(_layeredRig)_layeredRig.SetActive(active);
            if(id==1004&&set&&set.RestBallTexture){if(!_catRest){_catRest=GetComponent<CatRestBallVisual>();if(!_catRest)_catRest=gameObject.AddComponent<CatRestBallVisual>();if(!_restMelon&&poseRoot)_restMelon=poseRoot.Find("RestWatermelon");if(_restMelon)_restMelon.gameObject.SetActive(false);}_catRest.Configure(this,set);}
            if(_catRest&&!active)_catRest.SetResting(false);
            if(standee&&standee.Renderer)standee.Renderer.enabled=!active&&!IsPandaRollVisual;
            var props=_owner?_owner.ComedyProps:GetComponent<AnimalComedyPropAttachComp>();if(props)props.SetLayeredPaws(active);
        }
        private bool _skinCaptured,_baseModular;
        private Texture2D _baseBody;private FaceExpressionSet _baseFaces;
        private float _baseBounce,_baseHitSquash,_baseLandingSquash,_baseAttackSquash;
        private GameObject _skinModel;private float _skinModelScale=1;
        private Vector3 _skinModelFootOffset;
        private EComedyVfxSlot _comedySlot;private float _comedyUntil,_comedyTintStrength;
        private Color _comedyTint;
        private int _spaceKind;private float _spaceUntil,_spaceStart;
        public bool IsSpacePerforming=>_poseTime<_spaceUntil;
        public int SpaceVisualKind=>IsSpacePerforming?_spaceKind:0;
        public int ActiveGaitAnimalId{get;private set;}
        public Vector3 GaitSignature{get;private set;}
        private float _digestUntil,_digestStart,_burpStart=-100,_frisbeeUntil,_frisbeeStart,_comedyStart;
        private static PaperComedyResources _paperComedyResources;
        private static PaperComedyResources PaperComedyResourcesCache{get{if(!_paperComedyResources)_paperComedyResources=Resources.Load<PaperComedyResources>("PaperComedyResources");return _paperComedyResources;}}
        public bool IsDigestingVisual=>_poseTime<_digestUntil;
        public bool IsFrisbeeVisual=>_poseTime<_frisbeeUntil;
        [Header("Cat litter instinct (visual only)")]
        [Range(.4f,1)]public float BuryCrouchY=.72f;
        [Range(0,40)]public float BuryForwardLean=22;
        [Range(4,24)]public float BuryPawFrequency=14;
        [Range(0,18)]public float BuryRockAngle=7;
        public bool IsBuryLitterPerforming=>(_owner&&_owner.Cat&&_owner.Cat.IsBurying)||(_comedySlot==EComedyVfxSlot.CatBuryLitter&&_poseTime<_comedyUntil);
        public void StopComedyPose(EComedyVfxSlot slot){if(_comedySlot==slot)_comedyUntil=0;}
        public void ResetComedyPresentation(){CancelPandaSpinVisual();_chairStart=-100;_chairUntil=_stuffUntil=0;_chairCrushMask=_chairCrushSeen=false;_spaceUntil=_comedyUntil=_abilityUntil=_digestUntil=_hurtFaceUntil=_redUntil=_flashUntil=_frisbeeUntil=_attackUntil=_hitUntil=0;_burpStart=_bananaStart=_rollUnfoldStart=_attackStart=-100;_attackLunge=0;}
        public void PlayComedyPose(EComedyVfxSlot slot,float duration,Color tint,float tintStrength)
        {_comedySlot=slot;_comedyStart=_poseTime;_comedyUntil=_poseTime+duration;_comedyTint=tint;_comedyTintStrength=tintStrength;if(slot==EComedyVfxSlot.BurpWave)_burpStart=_poseTime;if(slot==EComedyVfxSlot.BurpWave||slot==EComedyVfxSlot.StinkStun||slot==EComedyVfxSlot.CatHissSpike)_hurtFaceUntil=0;}
        public void ApplySkinProfile(AnimalSkinProfile skin)
        {
            if(!_skinCaptured){_skinCaptured=true;_baseBody=BodyTex;_baseFaces=FaceExpressions;_baseModular=UseModularFace;_baseBounce=BounceHeight;_baseHitSquash=HitSquash;_baseLandingSquash=LandingSquash;_baseAttackSquash=AttackSquash;}
            if(skin&&_owner&&skin.AnimalConfigId!=0&&skin.AnimalConfigId!=_owner.AnimalConfigId){SkinProfile=CurrentSkin;return;}
            CurrentSkin=SkinProfile=skin;BodyTex=skin&&skin.OverrideBodyTex?skin.OverrideBodyTex:_baseBody;
            FaceExpressions=skin&&skin.OverrideFaces?skin.OverrideFaces:_baseFaces;UseModularFace=_baseModular||(skin&&(skin.OverrideFaces||skin.OverrideBodyTex));
            float bounce=skin?skin.WalkBounceScale:1,squash=skin?skin.SquashScale:1;
            BounceHeight=_baseBounce*bounce;HitSquash=_baseHitSquash*squash;LandingSquash=_baseLandingSquash*squash;AttackSquash=_baseAttackSquash*squash;
            if(_skinModel){_skinModel.SetActive(false);if(Application.isPlaying)Destroy(_skinModel);else DestroyImmediate(_skinModel);_skinModel=null;}
            ApplyPreview();
            if(skin&&skin.Override3DModelPrefab&&!skin.Override3DModelPrefab.GetComponentInChildren<AnimalEntity>(true))
            {
                _skinModelFootOffset=Vector3.zero;_skinModelScale=1;
                _skinModel=Instantiate(skin.Override3DModelPrefab,transform);_skinModel.name="Skin3DModel_VisualOnly";
                foreach(var c in _skinModel.GetComponentsInChildren<Collider>(true))c.enabled=false;
                foreach(var b in _skinModel.GetComponentsInChildren<Rigidbody>(true)){b.isKinematic=true;b.detectCollisions=false;b.useGravity=false;}
                foreach(var a in _skinModel.GetComponentsInChildren<Animator>(true)){a.applyRootMotion=false;a.logWarnings=false;}
                if(AnimalModelSwapper.TryGetRendererBounds(_skinModel,transform,out var bounds))
                {_skinModelScale=Height/Mathf.Max(.01f,bounds.size.y);_skinModelFootOffset=Vector3.up*(-bounds.min.y*_skinModelScale);_skinModel.transform.localScale=Vector3.one*_skinModelScale;}
                _skinModel.SetActive(true);
            }
            facingRoot.gameObject.SetActive(!_skinModel);
        }
        public Vector3 FaceOffset=new(.04f,.72f,-.02f);
        public Vector2 FaceScale=new(1.05f,.57f);
        [Range(1, 24)] public float WalkFrameRate = 8;
        [Header("Paper / facing")]
        public Material PaperMaterial;
        public Mesh QuadMesh;
        [Min(.01f)] public float Width = 1.65f, Height = 1.7f;
        [Range(0, 25)] public float TiltAngle = 12;
        [Range(.04f, .4f)] public float FlipDuration = .12f;
        public AnimationCurve FlipCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Range(0, .8f)] public float FacingDeadZone = .25f;
        [Range(0,.5f)] public float FlipCooldown=.15f;
        [Header("Movement personality")]
        public bool EnableProceduralMotion = true;
        [Min(0)] public float MoveThreshold = .3f;
        [Range(.5f,30)]public float StopPoseSmoothness=16;
        [Range(.7f,1)]public float StepSquashY=.92f;
        [Range(.02f,.2f)]public float StepSquashDuration=.09f;
        [Range(0,45)]public float HeavyDriftTilt=25;
        [Header("Panda banana three-beat visual")]
        [Range(0,1)]public float BananaHopHeight=.45f;
        [Range(60,150)]public float BananaFlipAngle=110;
        [Range(0, 12)] public float BounceFreq = 3.5f;
        [Range(0, .5f)] public float BounceHeight = .075f;
        [Range(0, 25)] public float SwayAngle = 5;
        [Header("Squash and stretch (volume preserving)")]
        [Range(0, .6f)] public float HitSquash = .28f, LandingSquash = .3f, AttackSquash = .15f;
        [Range(.05f, .8f)] public float JellyDuration = .32f;
        [Range(.05f, .8f)] public float AttackPoseDuration = .28f;
        [Header("Chair body beats (uses the held weapon's exact swing clock)")]
        [Range(1,1.7f)]public float ChairWindupStretch=1.38f;
        [Range(0,.4f)]public float ChairWindupHop=.20f;
        [Range(-35,0)]public float ChairWindupLean=-14;
        [Range(.4f,1)]public float ChairSlamSquash=.64f;
        [Range(1,1.7f)]public float ChairSlamWidth=1.35f;
        [Range(0,40)]public float ChairSlamLean=22;
        [Range(0,.3f)]public float ChairReturnOvershoot=.13f;
        private PaperWeaponOrbit _chairOrbit;
        private bool _chairImpactDone;
        public float AttackPresentationTime=>_poseTime;
        public void BeginChairSwing(PaperWeaponOrbit orbit){_chairOrbit=orbit;_chairImpactDone=false;}
        public void EvaluateChairBodyPose(PaperWeaponOrbit orbit,float age,out Vector3 scale,out float hop,out float lean)
        {
            float y=1,width=1;hop=lean=0;
            float wind=Mathf.Max(.001f,orbit.WindupDuration),sweep=Mathf.Max(.001f,orbit.SweepDuration),recover=Mathf.Max(.001f,orbit.ReturnDuration);
            if(age>=0&&age<wind)
            {
                float t=orbit.WindupCurve.Evaluate(age/wind);y=Mathf.Lerp(1,ChairWindupStretch,t);width=1/Mathf.Sqrt(y);hop=ChairWindupHop*t;lean=ChairWindupLean*t;
            }
            else if(age>=wind&&age<wind+sweep)
            {
                float t=Mathf.Clamp01((age-wind)/sweep);t*=t;
                y=Mathf.Lerp(ChairWindupStretch,ChairSlamSquash,t);width=Mathf.Lerp(1/Mathf.Sqrt(ChairWindupStretch),ChairSlamWidth,t);hop=ChairWindupHop*(1-t);lean=Mathf.Lerp(ChairWindupLean,ChairSlamLean,t);
            }
            else if(age>=wind+sweep&&age<wind+sweep+recover)
            {
                float t=Mathf.Clamp01((age-(wind+sweep))/recover),back=orbit.ReturnCurve.Evaluate(t),spring=Mathf.Sin(t*Mathf.PI*2)*Mathf.Sin(t*Mathf.PI)*ChairReturnOvershoot;
                y=Mathf.Lerp(ChairSlamSquash,1,back)+spring;width=Mathf.Lerp(ChairSlamWidth,1,back)-spring*.5f;hop=Mathf.Max(0,spring)*.15f;lean=ChairSlamLean*(1-back)-spring*35;
            }
            scale=new Vector3(width,y,1/Mathf.Max(.1f,width*y));
        }
        [Range(1, 30)] public float PoseSmoothness = 16;
        [Header("Sleep / debt")]
        public float SleepRoll = 90;
        [Range(0, .15f)] public float BreathAmplitude = .025f;
        [Range(.1f, 3)] public float BreathFrequency = .6f;
        [Range(.1f, 1)] public float CrushedY = .39f;
        [Range(1,2)]public float CrushedWidth=1.5f;
        [Range(10,45)]public float BurpLean=29,RetchLean=28;
        [Range(0,.5f)]public float HissHop=.22f;
        [Range(0, .08f)] public float CrushShake = .018f;
        [Range(1, 50)] public float CrushShakeFrequency = 24;
        [Range(0,30)]public float FrisbeeTilt=12;
        [Range(180,1800)]public float FrisbeeSpinSpeed=1100;
        [Header("Wall splat: local visual pause, no global clock writes")]
        [Range(0, .5f)] public float WallPauseDuration = .15f;
        [Range(.05f, .6f)] public float WallReturnDuration = .25f;
        public Vector3 WallSplatScale = new(1.5f, .65f, .08f);
        [Header("Color / sampling")]
        public Color Tint = Color.white, HotTint = new(1f, .42f, .36f), HitFlashColor = Color.white;
        [Range(0, 1)] public float HotAmount;
        [HideInInspector] public float HitFlashDuration = .1f; // Legacy serialization; live flash timings come from ArenaCombatFeedbackTuning.
        public bool SteppedFPS;
        [Range(6, 30)] public int VisualFPS = 12;
        [Header("Rest bench comedy (visual only)")]
        [Range(.5f,1)] public float BenchSeatedYScale=.8f;
        [Range(0,10)] public float BenchSwayAngle=3;
        [Range(.1f,2)] public float BenchSwayFrequency=.7f;
        [SerializeField, HideInInspector] private Transform facingRoot, poseRoot, flipRoot;
        [SerializeField, HideInInspector] private PaperStandeeRenderer standee;
        private AnimalEntity _owner;
        private Camera _camera;
        private PaperStandeeRenderer _debtPaper;
        private Transform _restMelon;
        private float _abilityUntil;private int _abilityKind;
        [SerializeField,HideInInspector]private PaperFaceLayer faceLayer;
        private PaperComedyParticles _fx;
        private float _lastFlipTime=-100,_walkPhase,_walkBlend,_stepUntil,_bananaStart=-100,_bananaDuration=1;
        private bool _bananaImpact;
        private int _registeredId;
        private float _clock, _stepAccumulator, _flipFrom, _flipTo, _flipElapsed = 1;
        private float _hitUntil, _attackUntil, _flashUntil, _wallUntil, _wallReturnUntil, _lastVerticalSpeed;
        private float _jellyStrength;
        private float _poseTime,_visualStopUntil,_hitLean,_activeFlashDuration;
        private float _redStarted,_redUntil,_hurtFaceUntil,_morphStart=-100;
        private FoodMorphVisualCatalog _morphCatalog;
        public float CurrentRedFlash=>Time.unscaledTime<_redStarted||Time.unscaledTime>=_redUntil?0:1-Mathf.SmoothStep(0,1,(Time.unscaledTime-_redStarted)/Mathf.Max(.001f,_redUntil-_redStarted));
        public bool IsHurtFaceActive=>Time.unscaledTime<_hurtFaceUntil;
        public Texture2D CurrentBodyTexture=>MorphEntry!=null&&MorphEntry.Texture?MorphEntry.Texture:BodyTexture;
        private FoodMorphVisualCatalog.Entry MorphEntry=>_owner&&_owner.FoodMorphRemaining>0&&_morphCatalog?_morphCatalog.Find(_owner.FoodMorphItemId):null;
        private Vector3 _jitterOffset;
        private Vector3 _attackDirection;
        private int _attackCombo=1;private bool _weaponAttack;
        private float _attackStart,_attackDuration,_attackLunge;
        public float CurrentAttackLunge=>_attackLunge;
        public Vector3 AttackVisualOffset=>_attackDirection*_attackLunge;
        public bool IsVisualHitStopped=>Time.unscaledTime<_visualStopUntil;
        public float PoseClock=>_clock;
        public float CurrentFlash=>Time.unscaledTime<_flashUntil?1:0;
        public static void PresentHit(HitFeedbackEvent data)
        {
            if(Live.TryGetValue(data.TargetId,out var target)&&target)target.PlayHitFeedback(data,false);
            if(data.AttackerId!=data.TargetId&&Live.TryGetValue(data.AttackerId,out var attacker)&&attacker)attacker.PlayHitFeedback(data,true);
        }
        private bool _wasGrounded = true;
        private Vector3 _wallFoot, _wallNormal, _poseScale = Vector3.one;
        private Quaternion _poseRotation = Quaternion.identity;
        private static readonly Dictionary<int, PaperBillboardVisual> Live = new();
        public PaperStandeeRenderer Standee => standee;
        public Transform FacingRoot => facingRoot;
        public Transform PoseRoot => poseRoot;
        public Vector3 ComedyPropCenter=>poseRoot?poseRoot.TransformPoint(Vector3.up*Height*.52f):transform.position+Vector3.up*.8f;
        public float ComedyPropVerticalScale=>poseRoot?Mathf.Abs(poseRoot.lossyScale.y):1;
        public Vector3 ComedyShoulderPosition=>ComedyPropGeometry.BrokenChairNeckPosition(_layeredRig&&_layeredRig.IsActive?_layeredRig.Head:null,poseRoot?poseRoot:transform,Height);
        public Vector3 ComedyHeadPosition
        {
            get
            {
                if(IsPandaRollVisual&&_rollBall&&_rollBall.IsShowing)return _rollBall.HeadTopPosition;
                if(IsCatRestBallVisible){var bounds=_catRest.Standee.Renderer.bounds;return new Vector3(bounds.center.x,bounds.max.y,bounds.center.z);}
                if(_layeredRig&&_layeredRig.IsActive)return _layeredRig.HeadTopPosition;if(!flipRoot)return transform.position+Vector3.up*1.5f;
                var center=flipRoot.TransformPoint(Vector3.up*Height*.78f);float top=float.NegativeInfinity;
                for(int i=0;i<4;i++)top=Mathf.Max(top,flipRoot.TransformPoint(new Vector3(((i&1)==0?-1:1)*Width*.25f,Height*((i&2)==0?.60f:.94f),0)).y);
                if(_owner&&_owner.HasStatus(EAnimalStatus.Crushed)&&faceLayer&&faceLayer.Front&&faceLayer.Front.Renderer)top=Mathf.Max(top,faceLayer.Front.Renderer.bounds.max.y);
                return new Vector3(center.x,top,center.z);
            }
        }
        public Vector3 ComedyMouthPosition=>faceLayer&&faceLayer.Front?faceLayer.Front.transform.TransformPoint(new Vector3(.06f,faceLayer.Front.Height*.23f,-.03f)):ComedyHeadPosition-Vector3.up*.4f;
        public bool IsHissPerforming=>_poseTime<_comedyUntil&&_comedySlot==EComedyVfxSlot.CatHissSpike&&!(_owner&&_owner.Cat&&(_owner.Cat.IsLaserChasing||_owner.Cat.IsKicking||_owner.Cat.IsOverloaded));
        public bool IsRetchPerforming=>_poseTime<_comedyUntil&&_comedySlot==EComedyVfxSlot.StinkStun;
        public bool IsBurpPerforming=>_poseTime-_burpStart>=0&&_poseTime-_burpStart<.42f;
        public Transform FlipRoot => flipRoot;
        public bool IsWallPaused => Application.isPlaying && Time.unscaledTime < _wallUntil;
        public float FlipAngle => flipRoot ? Mathf.DeltaAngle(0, flipRoot.localEulerAngles.y) : 0;
        public PaperFaceLayer FaceLayer=>faceLayer;
        public PaperComedyParticles Effects=>_fx;
        public float WalkPhase=>_walkPhase;
        public float CurrentHop{get;private set;}
        public int FlipTransitions{get;private set;}
        public bool IsBananaPerforming=>_owner&&_owner.IsAlive&&!_owner.IsCarried&&_owner.HasStatus(EAnimalStatus.Stun)&&_poseTime-_bananaStart>=0&&_poseTime-_bananaStart<_bananaDuration;
        public Texture2D BodyTexture=>UseModularFace&&BodyTex?BodyTex:IdleTex;
        public static bool HasPaperEntity(int id) => Live.TryGetValue(id, out var visual) && visual && visual.isActiveAndEnabled;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Live.Clear();
        private static Transform Child(Transform parent, string name)
        {
            var child = parent.Find(name); if (child) return child;
            child = new GameObject(name).transform; child.gameObject.layer = parent.gameObject.layer; child.SetParent(parent, false); return child;
        }
        [ContextMenu("Apply Paper Preview")]
        public void ApplyPreview()
        {
            if (!facingRoot) facingRoot = Child(transform, "PaperFacing");
            if (!poseRoot) poseRoot = Child(facingRoot, "PaperPose");
            if (!flipRoot) flipRoot = Child(poseRoot, "PaperFlip");
            if (!standee) standee = flipRoot.GetComponent<PaperStandeeRenderer>() ?? flipRoot.gameObject.AddComponent<PaperStandeeRenderer>();
            standee.Width = Width; standee.Height = Height; standee.PaperMaterial = PaperMaterial; standee.QuadMesh = QuadMesh;
            standee.Texture = BodyTexture; standee.EnsureGeometry();standee.Renderer.gameObject.name=UseModularFace?"BodyQuad":"PaperQuad";
            if(UseModularFace)
            {
                if(!faceLayer){var face=Child(flipRoot,"FaceLayer");faceLayer=face.GetComponent<PaperFaceLayer>();if(!faceLayer)faceLayer=face.gameObject.AddComponent<PaperFaceLayer>();}
                faceLayer.gameObject.SetActive(true);faceLayer.Configure(PaperMaterial,QuadMesh,FaceOffset,FaceScale);
            }
            else if(faceLayer)faceLayer.gameObject.SetActive(false);
            ApplyAppearance(EAnimalStatus.Normal,false,false,0);
            if(!Application.isPlaying)
            {
                var paws=GetComponent<AnimalComedyPropAttachComp>()??gameObject.AddComponent<AnimalComedyPropAttachComp>();
                paws.InitializePreview(this,paws.PreviewAnimalId);
            }
        }
        private bool TrySelfDestructEditPreview()
        {
            if (!Application.isPlaying) return false;
            var root = transform.root ? transform.root.gameObject : gameObject;
            if (root.name == "FiveAnimal_EditPreview_VisualOnly" || name.StartsWith("EditPreview_", System.StringComparison.Ordinal))
            {
                root.SetActive(false);
                Destroy(root);
                return true;
            }
            return false;
        }
        private void OnEnable()
        {
            if (TrySelfDestructEditPreview()) return;
            _poseTime=Time.unscaledTime;_activeFlashDuration=HitFlashDuration;
            ApplyPreview(); BindOwner();
            EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);
            EventBus.Instance.Subscribe<DamageResolvedEvent>(OnDamage);
            EventBus.Instance.Subscribe<PandaBananaFallEvent>(OnBanana);
            EventBus.Instance.Subscribe<AnimalAbilityCue>(OnAbility);
            _morphCatalog=Resources.Load<FoodMorphVisualCatalog>("FoodMorphVisualCatalog");EventBus.Instance.Subscribe<FoodMorphEvent>(OnFoodMorph);
        }
        private void OnFoodMorph(FoodMorphEvent data){if(_owner&&data.EntityId==_owner.EntityId)_morphStart=_poseTime;}
        private void BeginHurtColor()
        {
            var t=ArenaCombatFeedbackTuning.Current;_activeFlashDuration=Mathf.Max(.001f,t.FlashDuration);_flashUntil=Time.unscaledTime+_activeFlashDuration;
            _redStarted=_flashUntil;_redUntil=_redStarted+Mathf.Max(0,t.RedFlashDuration);_hurtFaceUntil=Time.unscaledTime+t.HurtFaceDuration;
        }
        private void OnAbility(AnimalAbilityCue cue)
        {
            if(!_owner||cue.EntityId!=_owner.EntityId)return;
            if(cue.Kind==ComedyCueKinds.ChairLaydown)
            {
                CancelPandaSpinVisual();
                _chairStart=Time.unscaledTime;_chairUntil=_chairStart+Mathf.Max(.1f,cue.Duration);_chairCrushMask=true;_chairCrushSeen=_owner.HasStatus(EAnimalStatus.Crushed);
                _poseScale=Vector3.one;_poseRotation=Quaternion.identity;poseRoot.localScale=Vector3.one;poseRoot.localRotation=Quaternion.identity;
            }
            if(cue.Kind==ComedyCueKinds.StandardCrush){_chairStart=-100;_chairUntil=0;_chairCrushMask=_chairCrushSeen=false;}
            if(cue.Kind==54)_stuffUntil=Time.unscaledTime+Mathf.Max(.01f,cue.Duration);
            if(cue.Kind==55)_stuffUntil=0;
            if(cue.Kind==ComedyCueKinds.ChestnutSlip&&_owner.AnimalConfigId==1001){_bananaStart=_poseTime;_bananaDuration=Mathf.Max(.25f,cue.Duration);_bananaImpact=false;}
            if(cue.Kind==AnimalPandaPassiveComp.SpinCueKind&&_owner.Panda)
            {if(!_owner.Panda.IsRolling&&_spaceKind==23)_spaceUntil=0;_pandaSpinCombo=Mathf.Max(1,_owner.Panda.SpinCombo);_pandaSpinFacing=_pandaWasSpinning?_pandaSpinFacing:flipRoot.localEulerAngles.y;_pandaSpinStart=_poseTime;_pandaSpinDuration=Mathf.Max(.01f,cue.Duration);}
            if(cue.Kind==23)CancelPandaSpinVisual();
            if(cue.Kind>=23&&cue.Kind<=26){_spaceKind=cue.Kind;_spaceStart=_poseTime;_spaceUntil=_poseTime+cue.Duration;}
            _abilityKind=cue.Kind;_abilityUntil=Time.unscaledTime+cue.Duration;
            if(cue.Kind==9){_digestStart=_poseTime;_digestUntil=_poseTime+cue.Duration;}
            if(cue.Kind==10){_digestUntil=0;_burpStart=_poseTime;}
            if(cue.Kind==11)_digestUntil=0;
            if(cue.Kind==13){_frisbeeStart=_poseTime;_frisbeeUntil=_poseTime+cue.Duration;}
        }
        private void BindOwner()
        {
            if (!_owner) _owner = GetComponentInParent<AnimalEntity>();
            if (!_owner || _owner.EntityId == 0) return;
            _owner.VisualRig.BindPaper(this);
            if(_registeredId==_owner.EntityId){Live[_registeredId]=this;return;}
            _registeredId = _owner.EntityId; Live[_registeredId] = this;
            if(_owner.AnimalConfigId==1001&&!_rollBall){_rollBall=GetComponent<PandaRollBallVisual>();if(!_rollBall)_rollBall=gameObject.AddComponent<PandaRollBallVisual>();_rollBall.Initialize(this);}
            CrushedY=ArenaCombatFeedbackTuning.Current.FlattenY;
            if(SkinProfile)ApplySkinProfile(SkinProfile);
            if(Application.isPlaying){_fx=GetComponent<PaperComedyParticles>();if(!_fx)_fx=gameObject.AddComponent<PaperComedyParticles>();}
            var marker = _owner.VisualRig.HeadAnchor.Find("红花债务标记");
            var catalog = Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");
            var flower = catalog ? catalog.Find(2103) : null;
            if (marker && flower != null)
            {
                var oldRenderer = marker.GetComponent<Renderer>(); if (oldRenderer) oldRenderer.enabled = false;
                var node = Child(marker, "PaperDebtFlower"); _debtPaper = node.GetComponent<PaperStandeeRenderer>();
                if (!_debtPaper) _debtPaper = node.gameObject.AddComponent<PaperStandeeRenderer>();
                _debtPaper.PaperMaterial = catalog.PaperMaterial; _debtPaper.QuadMesh = catalog.QuadMesh;
                _debtPaper.Width = _debtPaper.Height = 1.3f; _debtPaper.Texture = flower.Texture; _debtPaper.EnsureGeometry();
                _debtPaper.SetAppearance(flower.Texture, Color.white, 0, Color.white);
            }
        }
        private void OnAttack(AnimalAttackEvent data)
        {
            if(!_owner||data.EntityId!=_owner.EntityId)return;
            if(_owner.Cat&&!data.IsWeapon)_catSlapSide=_catSlapSide==1?-1:1;
            _weaponAttack=data.IsWeapon;_attackCombo=Mathf.Clamp(data.ComboIndex<=0?1:data.ComboIndex,1,3);
            _attackDirection=Vector3.ProjectOnPlane(data.AttackDirection.sqrMagnitude>.001f?data.AttackDirection:_owner.transform.forward,Vector3.up).normalized;
            var tuning=ArenaCombatFeedbackTuning.Current;_attackDuration=_weaponAttack?AttackPoseDuration:tuning.PalmWindupDuration+tuning.PalmStrikeDuration+tuning.PalmRecoveryDuration;
            _attackStart=_poseTime;_attackUntil=_attackStart+_attackDuration;_attackLunge=0;
        }
        private void PalmPose(float now,out float lean,out float uniform,out float squash)
        {
            lean=0;uniform=1;squash=1;_attackLunge=0;
            // Rooster basic attacks use their physical shoulder burst and layered
            // side lean. A generic alternating palm lean would cancel combo two.
            if(_owner&&(_owner.AnimalConfigId==1005||(_owner.Panda&&_owner.HeldItem==null)))return;
            if(_weaponAttack||now>=_attackUntil||!_owner||_owner.IsCarried||_owner.HasStatus(EAnimalStatus.Stun)||_owner.HasStatus(EAnimalStatus.Sleep)||
                _owner.HasStatus(EAnimalStatus.Crushed)||_owner.HasStatus(EAnimalStatus.Thrown))return;
            var t=ArenaCombatFeedbackTuning.Current;float age=Mathf.Max(0,now-_attackStart);float side=_attackCombo==2?1:-1;
            float angle=_attackCombo==3?Mathf.Min(28,t.PalmLeanDegrees+3):t.PalmLeanDegrees;
            if(age<t.PalmWindupDuration)
            {
                float p=age/Mathf.Max(.001f,t.PalmWindupDuration);_attackLunge=-t.PalmWindupDistance*p;lean=-side*8*p;squash=1+.06f*p;return;
            }
            float strike=(age-t.PalmWindupDuration)/Mathf.Max(.001f,t.PalmStrikeDuration);
            if(strike<=1)
            {
                float p=1-Mathf.Pow(1-strike,3);_attackLunge=Mathf.Lerp(-t.PalmWindupDistance,t.PalmLungeDistance,p);
                lean=Mathf.Lerp(-side*8,side*angle,p);squash=1-.16f*Mathf.Sin(strike*Mathf.PI);
                uniform=_attackCombo==3?Mathf.Lerp(1,t.PalmHeavyScale,p):1;return;
            }
            float recovery=Mathf.Clamp01((age-t.PalmWindupDuration-t.PalmStrikeDuration)/Mathf.Max(.001f,t.PalmRecoveryDuration));
            float remaining=1-Mathf.SmoothStep(0,1,recovery);_attackLunge=t.PalmLungeDistance*remaining;lean=side*angle*remaining;
            uniform=_attackCombo==3?Mathf.Lerp(1,t.PalmHeavyScale,remaining):1;
        }
        private void OnBanana(PandaBananaFallEvent data)
        {
            if(!_owner||data.EntityId!=_owner.EntityId)return;
            _bananaStart=_poseTime;_bananaDuration=Mathf.Max(.25f,data.Duration);_bananaImpact=false;
        }
        public bool LoadCustomFaceTexture(string pngPath)
        {
            if(!UseModularFace||!faceLayer)return false;
            return faceLayer.LoadCustomFaceTexture(pngPath);
        }
        private EFaceExpression SelectFace()
        {
            if(!_owner)return EFaceExpression.Normal;
            if(_owner.IsRestingSpectator)return EFaceExpression.AttackOrSmug;
            if(_owner.ComedyProps&&_owner.ComedyProps.BrokenChairRemaining>0)return EFaceExpression.HeadacheSquint;
            if(IsChairLaydown)return EFaceExpression.ScaredOrLifted;
            if(IsPancakePresentation)return EFaceExpression.CrushedPeek;
            if(_owner.Beetle&&_owner.Beetle.SmirkRemaining>0)return EFaceExpression.AttackOrSmug;if(_owner.Beetle&&(_owner.Beetle.IsPouncing||_owner.Beetle.IsBiting))return EFaceExpression.Hiss;if(IsHurtFaceActive)return EFaceExpression.StunOrHurt;
            if(_owner.Cat&&(_owner.CurrentStatus==EAnimalStatus.Normal||_owner.CurrentStatus==EAnimalStatus.Exhausted))
            {if(_owner.Cat.IsOverloaded)return EFaceExpression.Exhausted;if(_owner.Cat.IsLaserChasing)return EFaceExpression.LaserHypnosis;}
            if(IsBurpPerforming&&_poseTime-_burpStart<.25f)return EFaceExpression.Burp;
            if(IsHissPerforming)return EFaceExpression.Hiss;
            if(IsRetchPerforming)return EFaceExpression.Retch;
            if(_owner.StudyStatus&&_owner.StudyStatus.IsWeak)return EFaceExpression.WeakStink;
            if(IsBuryLitterPerforming)return EFaceExpression.BuryLitter;
            if(_poseTime<_comedyUntil&&_comedySlot==EComedyVfxSlot.StinkStun)return EFaceExpression.StunOrHurt;
            if(_poseTime<_comedyUntil&&_comedySlot==EComedyVfxSlot.SmellGoodHeal&&!_owner.HasStatus(EAnimalStatus.Sleep))return EFaceExpression.AttackOrSmug;
            if(Time.unscaledTime<_abilityUntil&&_abilityKind==3)return EFaceExpression.StunOrHurt;
            if(Time.unscaledTime<_abilityUntil&&_abilityKind==2)return EFaceExpression.Hiss;
            if(IsBananaPerforming)return _poseTime-_bananaStart<.25f?EFaceExpression.ScaredOrLifted:EFaceExpression.StunOrHurt;
            if(_owner.IsCarried||_owner.HasStatus(EAnimalStatus.Slipping))return EFaceExpression.ScaredOrLifted;
            if(_owner.HasStatus(EAnimalStatus.Sleep))return EFaceExpression.Sleep;
            if(_owner.HasStatus(EAnimalStatus.Stun)||_owner.HasStatus(EAnimalStatus.Fear)||_owner.HasStatus(EAnimalStatus.Crushed)||_owner.HasStatus(EAnimalStatus.Thrown)||_flashUntil>Time.unscaledTime)return EFaceExpression.StunOrHurt;
            if(_owner.Movement&&_owner.Movement.IsHeavyDrifting)return EFaceExpression.DriftPanic;
            if(_owner.Chaos&&_owner.Chaos.FaceRemaining>0)return EFaceExpression.ScaredOrLifted;
            if(_owner.Cat&&_owner.Cat.IsOverloaded)return EFaceExpression.Exhausted;if(_owner.Cat&&!_weaponAttack&&_attackDuration>0&&_poseTime-_attackStart<Mathf.Max(_attackDuration,.28f))return EFaceExpression.Hiss;if(_owner.Cat&&_owner.Cat.IsTrickSmug&&_owner.CurrentStatus==EAnimalStatus.Normal)return EFaceExpression.AttackOrSmug;
            if(_owner.Cat&&_owner.Cat.IsLaserChasing)return EFaceExpression.LaserHypnosis;
            if(_owner.Beetle&&_owner.Beetle.SmirkRemaining>0)return EFaceExpression.AttackOrSmug;if(_owner.Seagull&&(_owner.Seagull.IsRoosterKicking||_owner.Seagull.IsIronShoulderDashing))return EFaceExpression.Hiss;if(_owner.CarriedOpponent||_attackUntil>_poseTime)return EFaceExpression.AttackOrSmug;
            return EFaceExpression.Normal;
        }
        private void ApplyAppearance(EAnimalStatus status,bool moving,bool attacking,float flash)
        {
            var morph=MorphEntry;var texture=morph!=null&&morph.Texture?morph.Texture:UseModularFace&&BodyTex?BodyTex:ResolveTexture(status==EAnimalStatus.Crushed&&!IsPancakePresentation?EAnimalStatus.Normal:status,moving,attacking,_clock);
            var comedy=PaperComedyResourcesCache;if(IsHissPerforming&&_owner&&_owner.AnimalConfigId==1004&&comedy&&comedy.CatHissBody)texture=comedy.CatHissBody;
            var baseColor=Color.Lerp(Tint,HotTint,HotAmount);
            if(_poseTime<_comedyUntil)baseColor=Color.Lerp(baseColor,_comedyTint,_comedyTintStrength);
            var color=Color.Lerp(baseColor,ArenaCombatFeedbackTuning.Current.HitRedTint,CurrentRedFlash);
            if(_owner&&_owner.ActiveProp&&_owner.ActiveProp.TaserRemaining>0)
            {
                bool darkPhase=((int)(Time.unscaledTime*22f)&1)==0;
                color=darkPhase?new Color(.02f,.02f,.04f,1f):new Color(.96f,.99f,1f,1f);
                flash=darkPhase?0f:.82f;
            }
            else if(_owner&&_owner.ActiveProp&&_owner.ActiveProp.CharredRemaining>0)color=Color.Lerp(color,new Color(.16f,.145f,.13f),ArenaAnimals.Config.ItemBattleTuning.Current.CharredTint);
            if(_owner&&_owner.StudyStatus&&_owner.StudyStatus.IsWeak)color=Color.Lerp(color,new Color(.55f,.84f,.36f),.72f);
            _presentationTint=color;standee.SetAppearance(texture,color,flash,HitFlashColor);UpdateLayeredRig();
            if(UseModularFace&&faceLayer)
            {faceLayer.gameObject.SetActive(!IsPandaRollVisual);bool catHiss=IsHissPerforming&&_owner&&_owner.AnimalConfigId==1004;var offset=catHiss?new Vector3(.25f,.56f,FaceOffset.z):FaceOffset;var size=catHiss?new Vector2(.8f,.57f):FaceScale;faceLayer.Configure(PaperMaterial,QuadMesh,offset,size);faceLayer.SetCrushedPresentation(IsPancakePresentation,_clock,_poseScale.y);faceLayer.SetExpression(FaceExpressions,CurrentFaceExpression,color,flash,HitFlashColor);}
            if(_skinModel&&_skinModel.activeSelf==IsPandaRollVisual)_skinModel.SetActive(!IsPandaRollVisual);
        }
        private void OnDamage(DamageResolvedEvent data)
        {
            if (data.HasHitFeedback||!_owner || data.TargetId != _owner.EntityId || (data.Damage <= 0 && (data.Tags & EDamageTag.WallSlam) == 0)) return;
            _hitUntil = _poseTime + JellyDuration;BeginHurtColor();
            _jellyStrength = HitSquash;
            if ((data.Tags & EDamageTag.WallSlam) == 0) return;
            BeginWallSplat(data.Position,Vector3.zero,WallPauseDuration);
        }
        public void PlayHitFeedback(HitFeedbackEvent data,bool attacking)
        {
            if(data.Kind==EHitFeedbackKind.None||(!_owner))return;
            if(!data.HasImpact)return;
            var tuning=ArenaCombatFeedbackTuning.Current;
            _visualStopUntil=Mathf.Max(_visualStopUntil,Time.unscaledTime+tuning.HitstopFor(data.Kind));
            if(_rollBall&&_rollBall.IsShowing)_rollBall.PulseImpact();
            if(attacking)return;
            _burpStart=-100;
            BeginHurtColor();
            _hitUntil=_poseTime+JellyDuration;
            _jellyStrength=(data.Kind==EHitFeedbackKind.LightMelee?tuning.LightSquash:tuning.HeavySquash)*(CurrentSkin?CurrentSkin.SquashScale:1);
            _hitLean=-Mathf.Clamp(Vector3.Dot(data.Direction,_camera?_camera.transform.right:Vector3.right),-1,1)*tuning.DirectionalHitLean;
            bool flat=IsPancakePresentation;float y=Mathf.Clamp((flat?CrushedY:1)*(1-_jellyStrength),.15f,1.5f);if(flat)y=Mathf.Max(CrushedY*.92f,y);_poseScale=IsChairLaydown?Vector3.one:new Vector3(flat?CrushedWidth:1/Mathf.Sqrt(y),y,1/Mathf.Sqrt(y));
            if(!IsBananaPerforming)_poseRotation=Quaternion.Euler(0,0,(_owner.HasStatus(EAnimalStatus.Sleep)?SleepRoll:0)+_hitLean);
            poseRoot.localScale=_poseScale;poseRoot.localRotation=_poseRotation;
            if(data.Kind==EHitFeedbackKind.WallSlam)BeginWallSplat(data.Position,data.Direction,tuning.WallHitstop);
        }
        private void BeginWallSplat(Vector3 point,Vector3 normal,float duration)
        {
            _wallUntil = Time.unscaledTime + duration; _wallReturnUntil = _wallUntil + WallReturnDuration;
            _wallNormal = normal.sqrMagnitude>.01f?Vector3.ProjectOnPlane(normal,Vector3.up).normalized:Vector3.ProjectOnPlane(_owner.transform.position-point,Vector3.up).normalized;
            if (_wallNormal.sqrMagnitude < .01f) _wallNormal = -_owner.transform.forward;
            _wallFoot = transform.position;
            _wallFoot.x = point.x + _wallNormal.x * .045f; _wallFoot.z = point.z + _wallNormal.z * .045f;
            flipRoot.localRotation = Quaternion.Euler(0, _flipTo, 0); _flipFrom = _flipTo; _flipElapsed = FlipDuration;
        }
        public Texture2D ResolveTexture(EAnimalStatus status, bool moving, bool attacking, float clock)
        {
            Texture2D selected = status == EAnimalStatus.Sleep ? SleepTex : status == EAnimalStatus.Crushed ? CrushedTex :
                status == EAnimalStatus.Stun || status == EAnimalStatus.Fear || status == EAnimalStatus.Thrown ? HurtOrStunTex :
                attacking ? AttackTex : moving && ((int)(clock * WalkFrameRate) & 1) != 0 ? WalkTex : IdleTex;
            return selected ? selected : IdleTex;
        }
        public void FaceScreenDirection(float horizontal)
        {
            if(IsPandaSpinVisual)return;
            if (Mathf.Abs(horizontal) <= FacingDeadZone || Time.unscaledTime-_lastFlipTime<FlipCooldown) return;
            float desired = horizontal < 0 ? 180 : 0;
            if (_flipTo == desired) return;
            _flipFrom = flipRoot.localEulerAngles.y; _flipTo = desired; _flipElapsed = 0;
            _lastFlipTime=Time.unscaledTime;FlipTransitions++;
        }
        private void LateUpdate()
        {
            if (TrySelfDestructEditPreview()) return;
            if(Application.isPlaying&&SkinProfile!=CurrentSkin)ApplySkinProfile(SkinProfile);
            if(poseRoot){poseRoot.localPosition-=_jitterOffset;_jitterOffset=Vector3.zero;}
            if (!standee || !facingRoot) ApplyPreview();
            if (!_camera) _camera = Camera.main;
            if (_debtPaper && _camera)
            {
                Vector3 direction = Vector3.ProjectOnPlane(_camera.transform.position - _debtPaper.transform.position, Vector3.up);
                if (direction.sqrMagnitude > .001f) _debtPaper.transform.rotation = Quaternion.LookRotation(-direction, Vector3.up) * Quaternion.Euler(TiltAngle, 0, 0);
            }
            if (!Application.isPlaying)
            {
                if (_camera) FaceCamera();
                ApplyAppearance(EAnimalStatus.Normal,false,false,0);return;
            }
            BindOwner(); if (!_owner || _owner.EntityId == 0) return;
            if(_chairCrushMask){if(_owner.HasStatus(EAnimalStatus.Crushed))_chairCrushSeen=true;else if(_chairCrushSeen){_chairCrushMask=_chairCrushSeen=false;}}
            if(_pandaSpinStart>-90&&(!_owner.IsAlive||_owner.IsCarried||_owner.HeldItem!=null||IsPandaRollVisual||_owner.IsRestingSpectator||_owner.IsRestingAtChair||(_owner.CurrentStatus!=EAnimalStatus.Normal&&_owner.CurrentStatus!=EAnimalStatus.Exhausted&&_owner.CurrentStatus!=EAnimalStatus.Crushed)))CancelPandaSpinVisual();
            if(_owner.IsRestingSpectator||_owner.IsRestingAtChair){PresentRestBench();return;}
            if(_catRest)_catRest.SetResting(false);
            if(_restMelon)_restMelon.gameObject.SetActive(false);
            float realNow=Time.unscaledTime;
            float dt=IsVisualHitStopped?0:ComedyLabController.VisualDeltaTime;_poseTime+=dt;float now=_poseTime;
            bool wall = IsWallPaused;
            facingRoot.position = wall ? _wallFoot : realNow < _wallReturnUntil
                ? Vector3.Lerp(_wallFoot, transform.position, Mathf.SmoothStep(0, 1, 1 - (_wallReturnUntil - realNow) / Mathf.Max(.01f, WallReturnDuration))) : transform.position;
            float palmLean=0,palmUniform=1,palmSquash=1;
            if(!wall)
            {
                if(!EnableProceduralMotion)_attackLunge=0;
                else if(!IsVisualHitStopped)PalmPose(now,out palmLean,out palmUniform,out palmSquash);
                facingRoot.position+=AttackVisualOffset;
            }
            if (wall) facingRoot.rotation = Quaternion.LookRotation(-_wallNormal, Vector3.up);
            else FaceCamera();
            if(wall)
            {
                poseRoot.localRotation=Quaternion.identity;poseRoot.localScale=WallSplatScale;AlignFeet(0,0);
                ApplyAppearance(EAnimalStatus.Stun,false,false,CurrentFlash);ApplyHitJitter();return;
            }
            if(IsVisualHitStopped)
            {
                ApplyAppearance(_owner.CurrentStatus,false,_attackUntil>now,CurrentFlash);ApplyHitJitter();return;
            }
            Vector3 velocity = !_owner.IsCarried ? _owner.PresentationVelocity : Vector3.zero;
            float speed = Vector3.ProjectOnPlane(velocity, Vector3.up).magnitude;
            bool pandaSpin=IsPandaSpinVisual,spinFinished=_pandaWasSpinning&&!pandaSpin;
            if(spinFinished){_flipFrom=_flipTo=_pandaSpinFacing;_flipElapsed=FlipDuration;flipRoot.localRotation=Quaternion.Euler(0,_pandaSpinFacing,0);}
            if (!wall && _camera&&!pandaSpin&&!spinFinished)
            {
                var facingVelocity=IsBuryLitterPerforming?_owner.transform.forward:velocity;
                // Shiba uses the common forward-facing convention; obsolete beetle reverse gait is retired.
                FaceScreenDirection(Vector3.Dot(facingVelocity, _camera.transform.right));
                _flipElapsed += dt;
                float t = Mathf.Clamp01(_flipElapsed / Mathf.Max(.001f, FlipDuration));
                flipRoot.localRotation = Quaternion.Euler(0, Mathf.LerpAngle(_flipFrom, _flipTo, FlipCurve.Evaluate(t)), 0);
            }
            if(pandaSpin)flipRoot.localRotation=Quaternion.Euler(0,_pandaSpinFacing+PandaSpinVisualDegrees,0);_pandaWasSpinning=pandaSpin;
            bool grounded = !_owner.IsCarried && _owner.Movement && _owner.Movement.IsGrounded;
            if (grounded && !_wasGrounded && _lastVerticalSpeed < -2) { _hitUntil = now + JellyDuration; _jellyStrength = LandingSquash; }
            _lastVerticalSpeed = velocity.y; _wasGrounded = grounded;
            bool drifting=_owner.Movement&&_owner.Movement.IsHeavyDrifting;
            if(_fx)
            {
                bool spaceDust=SpaceVisualKind==25;
                _fx.TickDrift((drifting&&grounded)||spaceDust,transform.position,spaceDust?_owner.transform.forward:_owner.Movement.DriftDirection);
                _fx.TickAfterimage(SpaceVisualKind==25,standee,facingRoot.position,facingRoot.rotation,_poseScale);
                _fx.TickStars(IsBananaPerforming&&now-_bananaStart>=.25f,_owner.VisualRig.HeadAnchor.position);
            }
            bool gait=grounded&&_owner.CanAct&&!_owner.IsCarried&&!drifting&&speed>MoveThreshold;
            var gaitProfile=AnimalComedyMotionTuning.Current.Find(_owner.AnimalConfigId);
            _walkBlend=Mathf.Lerp(_walkBlend,gait?1:0,1-Mathf.Exp(-StopPoseSmoothness*dt));
            if(gait)
            {
                float landingPhase=_owner.AnimalConfigId==1003?.42f:1f;
                int valley=(int)(_walkPhase*landingPhase/Mathf.PI);
                _walkPhase+=dt*BounceFreq*gaitProfile.Frequency*Mathf.PI*2*speed/Mathf.Max(.1f,_owner.MoveSpeed);
                if((int)(_walkPhase*landingPhase/Mathf.PI)!=valley){_stepUntil=now+StepSquashDuration;if(_fx){_fx.Step(transform.position);if(_owner.AnimalConfigId==1001)_fx.Step(transform.position-transform.forward*.15f);}}
            }
            _clock += dt; _stepAccumulator += dt;
            if (SteppedFPS && _stepAccumulator < 1f / Mathf.Max(1, VisualFPS))
            {
                // Sampling the pose at 12 FPS must not extend the real-time white/red material clocks.
                ApplyAppearance(_owner.CurrentStatus,speed>MoveThreshold&&!_owner.IsCarried,_attackUntil>now,CurrentFlash);return;
            }
            float poseDt = _stepAccumulator; _stepAccumulator = 0;
            var status = _owner.CurrentStatus; bool moving = speed > MoveThreshold && !_owner.IsCarried;
            bool flattened=IsPancakePresentation;
            float hop = 0, roll = 0, y = 1,gaitLean=0,gaitSide=0;
            bool specialGait=_owner.HasStatus(EAnimalStatus.Crushed)||status!=EAnimalStatus.Normal||IsSpacePerforming||IsBuryLitterPerforming||IsBurpPerforming||IsRetchPerforming||IsHissPerforming||IsDigestingVisual||IsBananaPerforming||_attackUntil>now;
            ActiveGaitAnimalId=!specialGait&&_walkBlend>.01f?_owner.AnimalConfigId:0;
            if (EnableProceduralMotion)
            {
                if(flattened){y=CrushedY*(1+Mathf.Sin(_clock*15)*.08f*_walkBlend);hop=Mathf.Abs(Mathf.Sin(_clock*8))*.035f*_walkBlend;roll=Mathf.Sin(_clock*10)*4*_walkBlend;}
                else if (status == EAnimalStatus.Sleep)
                { roll = SleepRoll; y = 1 + Mathf.Sin(_clock * BreathFrequency * Mathf.PI * 2) * BreathAmplitude; }
                else
                {
                    if (_walkBlend>.001f && status != EAnimalStatus.Thrown&&!specialGait)
                    {
                        float walkPosePhase=_walkPhase*(_owner.AnimalConfigId==1003?.42f:1);
                        hop = Mathf.Abs(Mathf.Sin(walkPosePhase)) * BounceHeight*gaitProfile.Bounce*_walkBlend;
                        roll = Mathf.Sin(walkPosePhase*.5f)*SwayAngle*gaitProfile.Sway*_walkBlend;
                        y*=1+Mathf.Sin(walkPosePhase)*gaitProfile.Stretch*_walkBlend;
                        gaitLean=gaitProfile.Lean*_walkBlend;gaitSide=Mathf.Sin(walkPosePhase*.5f-.65f)*gaitProfile.SideLag*_walkBlend;
                        if(_owner.AnimalConfigId==1003){float sqArc=Mathf.Abs(Mathf.Sin(_walkPhase*.42f));hop=Mathf.Pow(sqArc,.72f)*.19f*_walkBlend;y*=1f+Mathf.Lerp(-.10f,.10f,sqArc)*_walkBlend;roll=Mathf.Sin(_walkPhase*.42f)*7f*_walkBlend;gaitLean=Mathf.Lerp(-6f,4f,sqArc)*_walkBlend;}
                        if(_owner.AnimalConfigId==1002){y*=Mathf.Lerp(1,.9f,_walkBlend);roll+=Mathf.Sin(_walkPhase*2)*4*_walkBlend;}
                        if(_owner.AnimalConfigId==1004&&_owner.Cat&&_owner.Cat.IsWheelRunning&&_layeredRig&&_layeredRig.Parts&&!_layeredRig.Parts.Quadruped)gaitLean+=6*_walkBlend;
                        if(_owner.AnimalConfigId==1004){float surprise=Mathf.Repeat(_clock,AnimalComedyMotionTuning.Current.CatStartlePeriod);if(surprise<.32f)hop+=Mathf.Sin(surprise/.32f*Mathf.PI)*AnimalComedyMotionTuning.Current.CatStartleHop*_walkBlend;}
                    }
                    if(_stepUntil>now)y*=Mathf.Lerp(StepSquashY,1,1-(_stepUntil-now)/Mathf.Max(.001f,StepSquashDuration));
                    if(_owner.AnimalConfigId==1003&&_walkBlend<.05f&&status==EAnimalStatus.Normal&&!specialGait){float tw=Mathf.Repeat(_clock,3.5f);if(tw<.18f){float u=tw/.18f;hop+=Mathf.Sin(u*Mathf.PI)*.03f;roll+=Mathf.Sin(u*Mathf.PI*2f)*4f;y*=1f+Mathf.Sin(u*Mathf.PI)*.03f;}}
                    if(drifting){roll=Mathf.Sign(Vector3.Dot(_owner.Movement.DriftDirection,_camera?_camera.transform.right:Vector3.right))*HeavyDriftTilt;hop=0;y*=.95f;}
                    if (_attackUntil > now&&_weaponAttack&&!(_chairOrbit&&_chairOrbit.IsVerticalChairSwing))
                    {
                        float t = 1 - (_attackUntil - now) / Mathf.Max(.01f, AttackPoseDuration);
                        y *= 1 - AttackSquash * Mathf.Sin(t * Mathf.PI * 2); roll -= Mathf.Sin(t * Mathf.PI) * 8;
                    }
                    else if(_attackUntil>now){y*=palmSquash;roll+=palmLean;}
                    if (_hitUntil > now)
                    {
                        float t = 1 - (_hitUntil - now) / Mathf.Max(.01f, JellyDuration);
                        y *= 1 - _jellyStrength * Mathf.Cos(t * Mathf.PI * 4) * Mathf.Exp(-4 * t);
                        roll+=_hitLean*Mathf.Exp(-6*t);
                    }
                    if (realNow < _wallReturnUntil) hop += Mathf.Sin(Mathf.PI * (1 - (_wallReturnUntil - realNow) / Mathf.Max(.01f, WallReturnDuration))) * .18f;
                }
            }
            if(IsBananaPerforming)
            {
                float age=now-_bananaStart;
                if(age<.15f){float t=age/.15f;hop=Mathf.Sin(t*Mathf.PI*.5f)*BananaHopHeight;roll=-BananaFlipAngle*Mathf.SmoothStep(0,1,t);y=1;}
                else if(age<.25f){float t=(age-.15f)/.1f;hop=BananaHopHeight*(1-t)*(1-t);roll=-BananaFlipAngle;y=1-.4f*Mathf.Sin(t*Mathf.PI);}
                else
                {
                    if(!_bananaImpact){_bananaImpact=true;if(_fx)_fx.Impact(transform.position);EventBus.Instance.Publish(new PaperImpactEvent{EntityId=_owner.EntityId,Position=transform.position,Duration=.1f,Amplitude=.055f});}
                    hop=0;roll=-100;y=1-.18f*Mathf.Cos((age-.25f)*28)*Mathf.Exp(-(age-.25f)*8);
                }
            }
            y = Mathf.Max(.1f, y);
            if(_owner.StudyStatus&&_owner.StudyStatus.IsWeak){hop*=.12f;gaitLean+=12;roll+=Mathf.Sin(_walkPhase*.5f)*3;}
            if(_owner.Seagull&&status==EAnimalStatus.Stuck){roll=180;y=.9f;}
            if(Time.unscaledTime<_abilityUntil&&_abilityKind==2&&!IsHissPerforming){roll+=Mathf.Sin(_clock*100)*9;y*=1.15f;}
            if(Time.unscaledTime<_abilityUntil&&_abilityKind==7){roll=100;y*=.82f;hop=0;}
            float retch=IsRetchPerforming?Mathf.Pow(Mathf.Max(0,Mathf.Sin((now-_comedyStart)*Mathf.PI*5)),2):0;
            if(IsRetchPerforming){roll+=Mathf.Sin(_clock*23)*3;y*=1-retch*.18f;hop=0;}
            if(IsHissPerforming){y*=1.17f;float physicalHop=_owner?Mathf.Max(0,_owner.transform.position.y-_owner.StandingHeight):0;hop+=Mathf.Max(0,Mathf.Max(HissHop,AnimalComedyMotionTuning.Current.CatHissHop)*Mathf.Abs(Mathf.Sin(Mathf.Clamp01((now-_comedyStart)/.42f)*Mathf.PI))-physicalHop);roll+=Mathf.Sin(_clock*95)*4;}
            if(IsBuryLitterPerforming){float paw=_clock*BuryPawFrequency*Mathf.PI*2;y*=BuryCrouchY+Mathf.Abs(Mathf.Sin(paw))*.06f;roll+=Mathf.Sin(paw)*BuryRockAngle;hop+=Mathf.Abs(Mathf.Sin(paw*2))*.035f;}
            bool pulling=_owner.ComedyProps&&_owner.ComedyProps.IsPullingDurian;
            if(pulling){y*=1+Mathf.Abs(Mathf.Sin(_clock*28))*.07f;roll+=Mathf.Sin(_clock*52)*2;}
            if(IsDigestingVisual){float pulse=Mathf.Sin((now-_digestStart)*Mathf.PI*6);y*=1+Mathf.Abs(pulse)*.22f;hop+=Mathf.Abs(pulse)*.06f;}
            Vector3 scale = new(1 / Mathf.Sqrt(y), y, 1 / Mathf.Sqrt(y));
            if(flattened)scale.x=CrushedWidth;
            if(IsHissPerforming)scale.x*=1.1f;
            scale*=palmUniform;
            var morphEntry=MorphEntry;
            if(morphEntry!=null)
            {
                var t=ArenaCombatFeedbackTuning.Current;float age=Mathf.Max(0,now-_morphStart);float pulse=age<t.FoodInflateDuration?Mathf.Sin(age/Mathf.Max(.01f,t.FoodInflateDuration)*Mathf.PI)*t.FoodInflateAmount:0;
                scale*=morphEntry.Scale*(1+pulse);hop+=pulse*.25f;
            }
            float burpAge=now-_burpStart;float burpPop=IsBurpPerforming?(burpAge<.25f?Mathf.Clamp01(burpAge/.045f):1-Mathf.SmoothStep(0,1,(burpAge-.25f)/.17f)):0;if(IsBurpPerforming){scale.y*=1+burpPop*.25f;hop+=burpPop*.06f;}
            float blend = 1 - Mathf.Exp(-PoseSmoothness * poseDt);
            bool chairActive=EnableProceduralMotion&&_chairOrbit&&_chairOrbit.PresentationHolder==_owner&&_chairOrbit.IsVerticalChairSwing&&
                !flattened&&!_owner.IsCarried&&!IsSpacePerforming&&(status==EAnimalStatus.Normal||status==EAnimalStatus.Exhausted);
            float chairLean=0;
            if(chairActive)
            {
                EvaluateChairBodyPose(_chairOrbit,_chairOrbit.SwingAge,out var chairScale,out hop,out chairLean);
                scale=Vector3.Scale(scale,chairScale);roll=0;
                if(!_chairImpactDone&&_chairOrbit.SwingAge>=_chairOrbit.WindupDuration+_chairOrbit.SweepDuration*.9f)
                {_chairImpactDone=true;if(_fx)_fx.Impact(transform.position+_owner.transform.forward*.9f);}
            }
            _poseScale = chairActive||flattened||IsBurpPerforming||IsHissPerforming||IsBananaPerforming||_stepUntil>now||(!_weaponAttack&&_attackUntil>now) ? scale : Vector3.Lerp(_poseScale, scale, blend);
            Quaternion desiredRotation=Quaternion.Euler(gaitLean,0,roll);
            if(chairActive)desiredRotation=Quaternion.Euler(chairLean,0,0);
            if(pulling)desiredRotation=Quaternion.Euler(-8+Mathf.Sin(_clock*28)*3,0,roll);
            GaitSignature=new Vector3(gaitLean,roll,gaitSide);
            if(IsPandaRollVisual){desiredRotation=Quaternion.identity;_poseScale=Vector3.one;hop=0;}
            else if(SpaceVisualKind==24){desiredRotation=Quaternion.Euler(18,0,Mathf.Sin((now-_spaceStart)*18)*13);}
            else if(SpaceVisualKind==25){_poseScale=new Vector3(1.2f,.65f,1.1f);desiredRotation=Quaternion.Euler(24,0,0);}
            else if(SpaceVisualKind==26){desiredRotation=Quaternion.Euler(-18,0,Mathf.Sin((now-_spaceStart)*65)*16);}
            if(IsHissPerforming)desiredRotation=Quaternion.Euler(-12,0,roll);
            if(IsRetchPerforming)desiredRotation=Quaternion.Euler(-RetchLean*retch,0,roll);
            if(IsBurpPerforming)desiredRotation=Quaternion.Euler(BurpLean*burpPop,0,roll);
            if(IsBuryLitterPerforming)desiredRotation=Quaternion.Euler(BuryForwardLean,0,roll);
            bool catKick=_owner.Cat&&_owner.Cat.IsKicking;
            if(catKick)desiredRotation=Quaternion.Euler(0,0,_owner.Cat.ActionState==4?-18:-360*Mathf.Clamp01(_owner.Cat.ActionAge/Mathf.Max(.01f,CatCombatTuning.Current.KickReboundDuration)));
            if(IsFrisbeeVisual&&_owner.HasStatus(EAnimalStatus.Crushed))desiredRotation=Quaternion.Euler(FrisbeeTilt,(now-_frisbeeStart)*FrisbeeSpinSpeed,roll);
            if(drifting&&!IsBananaPerforming)
            {
                var axis=Vector3.Cross(Vector3.up,-_owner.Movement.DriftDirection).normalized;
                desiredRotation=Quaternion.Inverse(facingRoot.rotation)*Quaternion.AngleAxis(HeavyDriftTilt,axis)*facingRoot.rotation;
            }
            bool palmActive=!_weaponAttack&&_attackUntil>now&&(status==EAnimalStatus.Normal||status==EAnimalStatus.Exhausted);
            _poseRotation = catKick||chairActive||IsBananaPerforming||IsBurpPerforming||IsSpacePerforming||palmActive?desiredRotation:Quaternion.Slerp(_poseRotation,desiredRotation,blend);
            float unfold=now-_rollUnfoldStart;var appliedScale=_poseScale;
            if(IsChairLaydown)
            {
                appliedScale=_poseScale=Vector3.one;_poseRotation=Quaternion.identity;hop=0;
                if(!_layeredRig||!_layeredRig.IsActive)_poseRotation=Quaternion.Euler((AllStarCombatTuning.Current.ChairLayAngle-TiltAngle)*ChairLayBlend,0,0);
            }
            if(pandaSpin){float swell=Mathf.Sin(Mathf.Clamp01((now-_pandaSpinStart)/_pandaSpinDuration)*Mathf.PI);appliedScale=Vector3.Scale(appliedScale,new Vector3(1+swell*.12f,1-swell*.09f,1+swell*.06f));}
            else if(_owner.Panda&&!IsPandaRollVisual&&now-_pandaSpinStart>=_pandaSpinDuration&&now-_pandaSpinStart<_pandaSpinDuration+.18f){float u=(now-_pandaSpinStart-_pandaSpinDuration)/.18f,pop=Mathf.Sin(u*Mathf.PI*2)*(1-u);appliedScale=Vector3.Scale(appliedScale,new Vector3(1-pop*.07f,1+pop*.12f,1));}
            if(!IsPandaRollVisual&&unfold>=0&&unfold<.25f){float pop=Mathf.Sin(unfold/.25f*Mathf.PI*2)*Mathf.Exp(-unfold*10);appliedScale=Vector3.Scale(_poseScale,new Vector3(1-pop*.11f,1+pop*.22f,1));}
            var propRotation=_poseRotation;
            if(_owner&&_owner.ActiveProp){var prop=_owner.ActiveProp;if(prop.FrizzedRemaining>0){appliedScale=Vector3.Scale(appliedScale,new Vector3(1.04f,1.025f,1));propRotation*=Quaternion.Euler(0,0,Mathf.Sin(_clock*ArenaAnimals.Config.ItemBattleTuning.Current.FrizzFrequency)*2);}if(prop.RootedRemaining>0)hop+=Mathf.Abs(Mathf.Sin(_clock*22))*.12f;if(prop.IsRocketRiding)propRotation*=Quaternion.Euler(0,0,Mathf.Sin(_clock*24)*22);}
            if(_owner&&_owner.ActiveProp&&_owner.ActiveProp.Batch2.NettedRemaining>0){propRotation*=Quaternion.Euler(Mathf.Sin(_clock*14)*6,0,Mathf.Sin(_clock*17)*9);hop+=Mathf.Abs(Mathf.Sin(_clock*21))*.045f;}
            poseRoot.localScale = appliedScale; poseRoot.localRotation = propRotation;
            AlignFeet(hop, flattened ? Mathf.Sin(_clock * CrushShakeFrequency * Mathf.PI * 2) * CrushShake : 0);
            if(!specialGait&&_camera)facingRoot.position+=_camera.transform.right*gaitSide;
            CurrentHop=Mathf.Max(0,hop);
            ApplyAppearance(status,moving,_attackUntil>now,CurrentFlash);
            if(_skinModel){_skinModel.transform.SetPositionAndRotation(poseRoot.position+poseRoot.rotation*_skinModelFootOffset,poseRoot.rotation);_skinModel.transform.localScale=Vector3.Scale(appliedScale,Vector3.one*_skinModelScale);}
        }
        private void ApplyHitJitter()
        {
            if(!IsVisualHitStopped)return;var tuning=ArenaCombatFeedbackTuning.Current;
            float phase=Time.unscaledTime*tuning.JitterFrequency*Mathf.PI*2+_registeredId*2;
            _jitterOffset=new Vector3(Mathf.Sin(phase),Mathf.Abs(Mathf.Cos(phase*1.37f))*.4f,0)*tuning.HitstopJitter;
            poseRoot.localPosition+=_jitterOffset;
        }
        private void PresentRestBench()
        {
            // Terminal combat poses (including a lethal wall splat) never drag a seated spectator back into the arena.
            _attackLunge=0;_attackUntil=_hitUntil=_wallUntil=_wallReturnUntil=_visualStopUntil=_flashUntil=0;
            _clock+=Time.unscaledDeltaTime;float phase=_clock*BenchSwayFrequency*Mathf.PI*2+_registeredId;
            facingRoot.position=transform.position;FaceCamera();flipRoot.localRotation=Quaternion.identity;_flipTo=_flipFrom=0;
            bool catBall=_owner.AnimalConfigId==1004&&_catRest&&_catRest.Standee;
            _poseScale=catBall?Vector3.one:new Vector3(1.04f,BenchSeatedYScale*(1+Mathf.Sin(phase)*.018f),1);
            _poseRotation=catBall?Quaternion.Euler(0,0,Mathf.Sin(phase)*.7f):Quaternion.Euler(-8,0,Mathf.Sin(phase)*BenchSwayAngle);
            poseRoot.localScale=_poseScale;poseRoot.localRotation=_poseRotation;CurrentHop=0;
            if(_fx){_fx.TickDrift(false,transform.position,Vector3.zero);_fx.TickStars(false,_owner.VisualRig.HeadAnchor.position);}
            ApplyAppearance(EAnimalStatus.Normal,false,false,0);
            if(catBall){if(_restMelon)_restMelon.gameObject.SetActive(false);_catRest.SetResting(true);_catRest.TickBreathing(ComedyLabController.VisualDeltaTime);AlignFeet(0,0);return;}
            AlignFeet(0,0);
            if(!_restMelon)
            {
                _restMelon=Child(poseRoot,"RestWatermelon");_restMelon.localPosition=new Vector3(.22f,Height*.36f,-.1f);
                ArenaVisuals.Primitive("瓜皮",PrimitiveType.Cube,_restMelon,Vector3.zero,new Vector3(.56f,.12f,.12f),new Color(.12f,.66f,.3f));
                ArenaVisuals.Primitive("西瓜",PrimitiveType.Cube,_restMelon,new Vector3(0,.14f,0),new Vector3(.48f,.22f,.1f),new Color(1,.24f,.3f));
                for(int i=0;i<3;i++)ArenaVisuals.Primitive("瓜籽",PrimitiveType.Cube,_restMelon,new Vector3((i-1)*.13f,.15f,-.06f),new Vector3(.035f,.055f,.02f),new Color(.08f,.07f,.1f));
            }
            _restMelon.gameObject.SetActive(true);
        }
        private void FaceCamera()
        {
            if (!_camera) return;
            Vector3 toward = Vector3.ProjectOnPlane(_camera.transform.position - facingRoot.position, Vector3.up);
            if (toward.sqrMagnitude > .0001f) facingRoot.rotation = Quaternion.LookRotation(-toward.normalized, Vector3.up) * Quaternion.Euler(TiltAngle, 0, 0);
        }
        private void AlignFeet(float hop, float shake)
        {
            float width=IsCatRestBallVisible?_catRest.Width:Width,height=IsCatRestBallVisible?_catRest.Height:Height;
            float minimum = float.PositiveInfinity;
            for (int i = 0; i < 4; i++)
            {
                Vector3 corner = new((i & 1) == 0 ? -width * .5f : width * .5f, (i & 2) == 0 ? 0 : height, 0);
                Vector3 point = facingRoot.rotation * (poseRoot.localRotation * Vector3.Scale(poseRoot.localScale, flipRoot.localRotation * corner));
                minimum = Mathf.Min(minimum, point.y);
            }
            poseRoot.localPosition = new Vector3(shake, -minimum / Mathf.Max(.1f, facingRoot.up.y) + hop, 0);
        }
        private void OnDisable()
        {
            EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack); EventBus.Instance.Unsubscribe<DamageResolvedEvent>(OnDamage);
            EventBus.Instance.Unsubscribe<PandaBananaFallEvent>(OnBanana);
            EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbility);
            EventBus.Instance.Unsubscribe<FoodMorphEvent>(OnFoodMorph);
            if (_registeredId != 0 && Live.TryGetValue(_registeredId, out var current) && current == this) Live.Remove(_registeredId);
            _registeredId = 0;
        }
    }
}


