using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;

namespace ArenaAnimals.Presentation
{
    public enum EChairVisualForm { None,StandingOpen,FoldedBoard,BrokenCollar }
    [DisallowMultipleComponent, DefaultExecutionOrder(110)]
    public sealed class PaperWeaponOrbit : MonoBehaviour
    {
        public Texture2D ItemTex;
        public Material PaperMaterial, TrailMaterial;
        public Mesh QuadMesh;
        public Vector2 Size = Vector2.one;
        [Range(.5f, 2)] public float ExaggeratedScale = 1.2f;
        [Header("Held orbit (visual only; launch anchor is unchanged)")]
        [Range(.1f, 2)] public float OrbitRadius = .9f;
        [Range(.2f, 2)] public float HeldHeight = 1.05f;
        [Range(-180, 180)] public float RestAngle = 65;
        [Range(0, .3f)] public float HoverHeight = .035f;
        [Header("Chair overhead stance")]
        [Range(.06f,.18f)]public float ChairHeadClearance=.12f;
        [Range(-35,0)]public float ChairReadyPitch=-18;
        [Range(1,1.45f)]public float ChairWindupScale=1.20f;
        [Header("Paw handle positions (relative to the visible paper)")]
        [Range(.05f,.5f)]public float GripHalfWidthRatio=.30f;
        [Range(0,1)]public float GripHeightRatio=.38f;
        [Header("Three-stage comic swing")]
        [Range(.01f, .3f)] public float WindupDuration = .07f;
        [Range(.01f, .3f)] public float SweepDuration = .09f;
        [Range(.01f, .4f)] public float ReturnDuration = .12f;
        [Range(0, 90)] public float WindupAngle = 40;
        [Range(30, 240)] public float SweepAngle = 160;
        public AnimationCurve WindupCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        public AnimationCurve SweepCurve = AnimationCurve.Linear(0, 0, 1, 1);
        public AnimationCurve ReturnCurve = AnimationCurve.EaseInOut(0, 0, 1, 1);
        [Header("Flight and trail")]
        [Range(0, 2000)] public float FlightSpinSpeed = 900;
        [Range(.01f, .4f)] public float TrailLifetime = .12f;
        [Range(.01f, .8f)] public float TrailWidth = .3f;
        [SerializeField, HideInInspector] private Transform visualRoot, faceRoot, trailTip;
        [SerializeField, HideInInspector] private PaperStandeeRenderer standee;
        [SerializeField, HideInInspector] private TrailRenderer trail;
        private ThrowableItemBase _item;
        private AnimalEntity _holder;
        private AnimalEntity _remoteHolder;
        private PaperBillboardVisual _holderPaper;
        private bool _remoteFlying;
        private Transform _pivot;
        private Camera _camera;
        private BoxCollider _mainCollider;
        private float _attackStart = -100, _spin;
        private Transform _chairOpen,_chairFolded;
        public EChairVisualForm ChairForm{get;private set;}
        public Transform OpenChairVisual=>_chairOpen;
        public Transform FoldedChairVisual=>_chairFolded;
        public Transform VisualRoot => visualRoot;
        public PaperStandeeRenderer Standee => standee;
        public TrailRenderer Trail => trail;
        public float SwingAge => (_holderPaper?_holderPaper.AttackPresentationTime:ComedyLabController.PreviewTime) - _attackStart;
        public bool IsVerticalChairSwing=>_item&&_item.ItemConfigId==2001&&SwingAge>=0&&SwingAge<WindupDuration+SweepDuration+ReturnDuration;
        public AnimalEntity PresentationHolder=>_item&&_item.IsHeld?_item.Holder:_remoteHolder;
        public Vector3 GripPosition(int side)=>faceRoot.TransformPoint(new Vector3(side*Size.x*GripHalfWidthRatio,Size.y*((_chairOpen||_item is FoodItemBase) ? .08f : GripHeightRatio),-.06f));
        public Quaternion GripRotation=>faceRoot.rotation;
        public void ApplyRemotePresentation(AnimalEntity holder,bool flying){_remoteHolder=holder;_remoteFlying=flying;}
        public static void Attach(ThrowableItemBase item)
        {
            if(item.ItemConfigId==2102||item.ItemConfigId==2402||item.ItemConfigId==2403)return; // A real spiked 3D prop; keep all of its renderers visible.
            var catalog = Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");
            var entry = catalog ? catalog.Find(item.ItemConfigId) : null;
            if (entry == null || item.GetComponent<PaperWeaponOrbit>()) return;
            // Hide legacy meshes, never touch the item's collision or Rigidbody hierarchy.
            foreach (var renderer in item.GetComponentsInChildren<Renderer>()) renderer.enabled = false;
            var paper = item.gameObject.AddComponent<PaperWeaponOrbit>();
            paper.ItemTex = entry.Texture; paper.Size = entry.Size; paper.PaperMaterial = catalog.PaperMaterial;
            paper.TrailMaterial = catalog.TrailMaterial; paper.QuadMesh = catalog.QuadMesh; paper.BuildVisual();
        }
        private void OnEnable()
        {
            _item = GetComponent<ThrowableItemBase>(); _camera = Camera.main;
            _mainCollider = GetComponent<BoxCollider>();
            EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);
        }
        [ContextMenu("Apply Paper Item Preview")]
        public void BuildVisual()
        {
            if (!visualRoot) { visualRoot = new GameObject("VisualRoot").transform; visualRoot.SetParent(transform, false); }
            if (!faceRoot) { faceRoot = new GameObject("PaperItemFacing").transform; faceRoot.SetParent(visualRoot, false); }
            if (!standee) standee = faceRoot.GetComponent<PaperStandeeRenderer>() ?? faceRoot.gameObject.AddComponent<PaperStandeeRenderer>();
            standee.PaperMaterial = PaperMaterial; standee.Texture = ItemTex; standee.QuadMesh = QuadMesh;
            standee.Width = Size.x; standee.Height = Size.y; standee.EnsureGeometry(); standee.SetAppearance(ItemTex, Color.white, 0, Color.white);
            if (!trailTip)
            {
                trailTip = new GameObject("ComicBladeTrail").transform; trailTip.SetParent(faceRoot, false);
                trailTip.localPosition = new Vector3(0, Size.y, 0);
                trail = trailTip.gameObject.AddComponent<TrailRenderer>(); trail.sharedMaterial = TrailMaterial;
                trail.time = TrailLifetime; trail.startWidth = TrailWidth; trail.endWidth = 0; trail.minVertexDistance = .025f;
                trail.startColor = new Color(1, .95f, .6f, .9f); trail.endColor = new Color(1, 1, 1, 0);
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; trail.receiveShadows = false;
                trail.emitting = false;
            }
            trailTip.localPosition = new Vector3(0, Size.y, 0); trail.sharedMaterial = TrailMaterial;
            trail.time = TrailLifetime; trail.startWidth = TrailWidth;
            if(_item&&_item.ItemConfigId==2001)
            {
                if(!_chairOpen)_chairOpen=ComedyPropGeometry.MakeFoldingChair(faceRoot,false,Size);
                if(!_chairFolded)_chairFolded=ComedyPropGeometry.MakeFoldingChair(faceRoot,true,Size);
                UpdateChairForm(PresentationHolder,_item.IsFlying||_remoteFlying);
            }
        }
        private void UpdateChairForm(bool held,bool flying)
        {
            if(!_chairOpen)return;var next=held||flying?EChairVisualForm.FoldedBoard:EChairVisualForm.StandingOpen;
            if(ChairForm!=next){ChairForm=next;_chairOpen.gameObject.SetActive(next==EChairVisualForm.StandingOpen);_chairFolded.gameObject.SetActive(next==EChairVisualForm.FoldedBoard);}
            if(standee.Renderer.enabled)standee.Renderer.enabled=false;
        }
        private void OnAttack(AnimalAttackEvent data)
        {
            var holder=PresentationHolder;
            if (!_item || !holder || holder.EntityId != data.EntityId ||
                (_item is not IWeaponItem && _item.Definition.category != ArenaAnimals.Config.Gen.EItemCategory.Weapon)) return;
            _holderPaper=holder.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
            _attackStart = _holderPaper?_holderPaper.AttackPresentationTime:ComedyLabController.PreviewTime;
            if(_item.ItemConfigId==2001&&_holderPaper)_holderPaper.BeginChairSwing(this);
            if (trail) trail.Clear();
        }
        public float EvaluateSwing(float age)
        {
            if (age < 0) return 0;
            if (age < WindupDuration) return -WindupAngle * WindupCurve.Evaluate(age / Mathf.Max(.001f, WindupDuration));
            age -= WindupDuration;
            if (age < SweepDuration) return Mathf.Lerp(-WindupAngle, SweepAngle - WindupAngle, SweepCurve.Evaluate(age / Mathf.Max(.001f, SweepDuration)));
            age -= SweepDuration;
            if (age < ReturnDuration) return Mathf.Lerp(SweepAngle - WindupAngle, 0, ReturnCurve.Evaluate(age / Mathf.Max(.001f, ReturnDuration)));
            return 0;
        }
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime);
        public void TickPresentation(float dt)
        {
            if (!_item || !standee) return;
            if (!_camera) _camera = Camera.main;
            if (!_camera) return;
            float age = SwingAge, swing = EvaluateSwing(age);
            var presentationHolder=PresentationHolder;
            bool held = presentationHolder;
            bool flying=_item.IsFlying||_remoteFlying;UpdateChairForm(held,flying);
            if (held)
            {
                if (_holder != presentationHolder || !_pivot)
                {
                    _holder = presentationHolder;_holderPaper=_holder.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>(); _pivot = _holder.transform.Find("WeaponOrbitPivot");
                    if (!_pivot) { _pivot = new GameObject("WeaponOrbitPivot").transform; _pivot.SetParent(_holder.transform, false); }
                    if(SwingAge>WindupDuration+SweepDuration+ReturnDuration){_attackStart=-100;swing=0;}if (trail) trail.Clear();
                }
                if(_chairOpen||_item is FoodItemBase){_holder.VisualRig.RefreshAnchors();_pivot.position=_holder.VisualRig.HandAnchor.position;}else _pivot.localPosition = Vector3.up * (_holder.VisualRig.PhysicsFootY + HeldHeight * _holder.GameplayScale);
                _pivot.localRotation = Quaternion.identity;
                Vector3 direction = Quaternion.AngleAxis(RestAngle + swing, Vector3.up) * _holder.transform.forward;
                visualRoot.position = _pivot.position + direction * (OrbitRadius * _holder.GameplayScale) + Vector3.up * Mathf.Sin(Time.unscaledTime * 5) * HoverHeight;
                _spin = 0;
            }
            else
            {
                _holder = null; _pivot = null;
                float groundLift = _mainCollider ? _mainCollider.size.y * .5f : .3f;
                visualRoot.position = transform.position - Vector3.up * groundLift;
                if(_chairOpen&&!flying&&_mainCollider&&_mainCollider.enabled)visualRoot.position=new Vector3(transform.position.x,_mainCollider.bounds.min.y,transform.position.z);
                if (flying) _spin += FlightSpinSpeed * dt;
                else _spin = 0;
            }
            float chairScale=1;
            if(held&&IsVerticalChairSwing)
            {
                float grow=age<WindupDuration?WindupCurve.Evaluate(age/Mathf.Max(.001f,WindupDuration)):
                    age<WindupDuration+SweepDuration?1-SweepCurve.Evaluate((age-WindupDuration)/Mathf.Max(.001f,SweepDuration)):0;
                chairScale=Mathf.Lerp(1,ChairWindupScale,grow);
            }
            visualRoot.rotation = Quaternion.identity; visualRoot.localScale = Vector3.one * ExaggeratedScale*chairScale*(held?_holder.VisualRig.TotalVisualScale:1);
            Vector3 toward = Vector3.ProjectOnPlane(_camera.transform.position - faceRoot.position, Vector3.up);
            if(_chairOpen&&!held&&!flying)faceRoot.rotation=Quaternion.Euler(0,transform.eulerAngles.y,0);
            else if (toward.sqrMagnitude > .0001f) faceRoot.rotation = Quaternion.LookRotation(-toward.normalized, Vector3.up) * Quaternion.Euler(12, 0, held ? -swing : _spin);
            // Rotate flight art about its centre; the foot-pivot mesh still stands upright after landing.
            faceRoot.position = (_item.IsFlying||_remoteFlying) && !held
                ? transform.position - faceRoot.rotation * Vector3.up * (Size.y * ExaggeratedScale * .5f)
                : visualRoot.position;
            if(held&&(_chairOpen||_item is FoodItemBase))
            {
                _holder.VisualRig.RefreshAnchors();float size=_holder.VisualRig.TotalVisualScale;
                var crown=_holder.VisualRig.HeadTopPosition;var forward=Vector3.ProjectOnPlane(_holder.transform.forward,Vector3.up).normalized;
                var ready=crown+Vector3.up*(ChairHeadClearance+Mathf.Sin((_holderPaper?_holderPaper.WalkPhase:ComedyLabController.PreviewTime)*2)*HoverHeight*.45f*size);
                float pitch=ChairReadyPitch,roll=Mathf.Sin(ComedyLabController.PreviewTime*4)*2;
                var grip=ready;
                if(_chairOpen&&IsVerticalChairSwing)
                {
                    float up=Mathf.Clamp01(age/Mathf.Max(.001f,WindupDuration)),down=Mathf.Clamp01((age-WindupDuration)/Mathf.Max(.001f,SweepDuration)),back=Mathf.Clamp01((age-WindupDuration-SweepDuration)/Mathf.Max(.001f,ReturnDuration));
                    var raised=crown+Vector3.up*(ChairHeadClearance+.05f*size)-forward*.06f*size;
                    var ground=_holder.VisualRig.VisualRoot.position+forward*1.1f*size+Vector3.up*.18f*size;
                    if(age<WindupDuration){float p=WindupCurve.Evaluate(up);grip=Vector3.Lerp(ready,raised,p);pitch=Mathf.Lerp(ChairReadyPitch,-45,p);}
                    else if(age<WindupDuration+SweepDuration){float p=SweepCurve.Evaluate(down);grip=Vector3.Lerp(raised,ground,p*p);pitch=Mathf.Lerp(-45,135,p);}
                    else{float p=ReturnCurve.Evaluate(back);grip=Vector3.Lerp(ground,ready,p);pitch=Mathf.Lerp(135,ChairReadyPitch,p);}
                    roll=0;
                }
                var yaw=toward.sqrMagnitude>.0001f?Quaternion.LookRotation(-toward.normalized,Vector3.up):_holder.transform.rotation;
                faceRoot.rotation=yaw*Quaternion.Euler(_chairOpen?pitch:8,0,roll);
                var lowerRail=new Vector3(0,Size.y*.08f,-.06f);
                visualRoot.position=grip-faceRoot.TransformVector(lowerRail);faceRoot.localPosition=Vector3.zero;
                if(_chairOpen&&IsVerticalChairSwing)
                {
                    float bottom=float.PositiveInfinity;
                    for(int i=0;i<8;i++){var corner=new Vector3(((i&1)==0?-1:1)*Size.x*.46f,(i&2)==0?Size.y*.04f-.035f:Size.y*.98f+.035f,((i&4)==0?-1:1)*.10f);bottom=Mathf.Min(bottom,faceRoot.TransformPoint(corner).y);}
                    visualRoot.position+=Vector3.up*Mathf.Max(0,_holder.VisualRig.VisualRoot.position.y+.01f-bottom);
                }
            }
            if(!_chairOpen)standee.SetAppearance(ItemTex, Color.white, 0, Color.white);
            if (trail) trail.emitting = held && age >= WindupDuration && age < WindupDuration + SweepDuration;
        }
        private void OnDisable() { EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack); if (trail) { trail.emitting = false; trail.Clear(); } }
    }
}
