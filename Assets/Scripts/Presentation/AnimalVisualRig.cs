using UnityEngine;

namespace ArenaAnimals.Presentation
{
    [DisallowMultipleComponent,DefaultExecutionOrder(105)]
    public sealed class AnimalVisualRig : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot, headAnchor, handAnchor, carryAnchor;
        public Transform VisualRoot => visualRoot;
        public Transform HeadAnchor => headAnchor;
        public Transform HandAnchor => handAnchor;
        public Transform CarryAnchor {get{RefreshCarryAnchor();return carryAnchor;}}
        public float GameplayScale { get; private set; } = 1f;
        [Header("Display only; never scales the physical root")]
        public bool UseSpeciesVisualScale=true;
        [Range(.5f,2)]public float VisualScaleMultiplier=1;
        [Range(0,.3f)]public float PaperHeadPadding=.10f;
        [Range(.10f,.18f)]public float OverheadPadding=.14f;
        private int _speciesId;private Bounds _fittedBounds;private float _fittedPadding=.25f;
        private PaperBillboardVisual _paper;private ArenaAnimals.Combat.AnimalEntity _owner;
        internal PaperBillboardVisual PaperVisual=>_paper;
        [SerializeField,HideInInspector]private Transform _headAttachMount,_modelHeadParent;
        internal void BindModelHeadParent(Transform model){_modelHeadParent=model;}
        public Transform HeadAttachMount{get{RefreshHeadAttachment();return _headAttachMount;}}
        internal void DetachHeadAttachments(){if(_owner&&_owner.Hat)_owner.Hat.DetachAttachments();if(_headAttachMount)_headAttachMount.SetParent(transform,true);}
        private void RefreshHeadAttachment()
        {
            if(!visualRoot)return;
            if(!_headAttachMount){_headAttachMount=new GameObject("HeadAttachMount").transform;_headAttachMount.SetParent(transform,false);}
            Transform parent=_modelHeadParent?_modelHeadParent:visualRoot;Vector3 point=HeadTopPosition;
            if(_paper&&_paper.isActiveAndEnabled&&!_paper.Uses3DModel)
            {
                var layered=_paper.LayeredRig;
                if(_paper.IsCatRestBallVisible){parent=_paper.CatRestVisual.Standee.transform;var uv=layered&&layered.Parts?layered.Parts.RestHeadAttachUV:new Vector2(.36f,.70f);point=parent.TransformPoint(new Vector3((uv.x-.5f)*_paper.CatRestVisual.Width,uv.y*_paper.CatRestVisual.Height,0));}
                else if(layered&&layered.IsActive&&layered.Head){parent=layered.Head;point=parent.TransformPoint(Vector3.up*layered.PartRenderer(0).Height*layered.Parts.HeadCrownY);}
                else{parent=_paper.FlipRoot;point=_paper.ComedyHeadPosition;}
            }
            if(_headAttachMount.parent!=parent)_headAttachMount.SetParent(parent,false);
            _headAttachMount.position=point;_headAttachMount.localRotation=Quaternion.identity;_headAttachMount.localScale=Vector3.one;
        }
        public static Transform EnsureFrozenHeadMount(Transform pose,LayeredPaperPartSet parts,Vector2 factor,float height)
        {
            var head=pose.Find("Head");var parent=head?head:pose;var mount=parent.Find("HeadAttachMount");
            if(!mount){mount=new GameObject("HeadAttachMount").transform;mount.SetParent(parent,false);}
            mount.localPosition=Vector3.up*(head&&parts?parts.Head.Size.y*factor.y*parts.HeadCrownY:height*.96f);mount.localRotation=Quaternion.identity;mount.localScale=Vector3.one;return mount;
        }
        public float PresentationScale=>(UseSpeciesVisualScale?SpeciesVisualScale(_speciesId):1)*VisualScaleMultiplier;
        public float TotalVisualScale=>GameplayScale*PresentationScale;
        public Vector3 HeadTopPosition{get;private set;}
        public static float SpeciesVisualScale(int id)=>id switch{1001=>1.33f,1002=>.80f,1003=>.74f,1004=>.85f,1005=>.87f,_=>1};
        internal void ConfigureSpecies(int id){_speciesId=id;}
        internal void BindPaper(PaperBillboardVisual paper){_paper=paper;RefreshAnchors();}
        public void RefreshAnchors()
        {
            if(!visualRoot||!headAnchor)return;
            bool paper=_paper&&_paper.isActiveAndEnabled&&!_paper.Uses3DModel;
            HeadTopPosition=paper?_paper.ComedyHeadPosition:visualRoot.TransformPoint(new Vector3(_fittedBounds.center.x,_fittedBounds.max.y,_fittedBounds.center.z));
            headAnchor.position=HeadTopPosition+Vector3.up*((paper?PaperHeadPadding:_fittedPadding*TotalVisualScale)+(_owner&&_owner.Hat?_owner.Hat.Clearance:0));
            var overhead=HeadTopPosition+Vector3.up*OverheadPadding;
            if(handAnchor)handAnchor.position=overhead;
            RefreshCarryAnchor();
            RefreshHeadAttachment();
        }
        private void RefreshCarryAnchor(){if(!carryAnchor||!handAnchor)return;var target=_owner?_owner.CarriedOpponent:null;carryAnchor.position=handAnchor.position+Vector3.up*(target?target.StandingHeight:0);}
        private void LateUpdate()=>RefreshAnchors();
        public Vector3 RestVisualPosition => Vector3.up * PhysicsFootY;
        public float PhysicsFootY
        {
            get
            {
                var capsule = GetComponent<CapsuleCollider>();
                if (capsule) return capsule.center.y - Mathf.Max(capsule.height * .5f, capsule.radius) - Physics.defaultContactOffset;
                var box = GetComponent<BoxCollider>();
                if (box) return box.center.y - box.size.y * .5f - Physics.defaultContactOffset;
                return 0;
            }
        }
        public void EnsureHierarchy(float carryHeight = 2.3f)
        {
            if(!_owner)_owner=GetComponent<ArenaAnimals.Combat.AnimalEntity>();
            if (!visualRoot)
            {
                visualRoot = DirectChild("VisualRoot");
                if (!visualRoot)
                {
                    visualRoot = DirectChild("白模表现");
                    if (visualRoot) visualRoot.name = "VisualRoot";
                }
                if (!visualRoot) visualRoot = CreateChild("VisualRoot", RestVisualPosition);
            }
            if (!headAnchor) headAnchor = DirectChild("HeadAnchor") ?? CreateChild("HeadAnchor", Vector3.up * 1.2f);
            // Kept as an API argument for existing Lua wraps; runtime anchors use the actual visual crown.
            if (!handAnchor) handAnchor = DirectChild("HandAnchor") ?? CreateChild("HandAnchor", Vector3.up * 1.6f);
            if (!carryAnchor) carryAnchor = DirectChild("CarryAnchor") ?? CreateChild("CarryAnchor", Vector3.up * 1.6f);
        }
        private Transform DirectChild(string name)
        {
            for (int i = 0; i < transform.childCount; i++)
                if (transform.GetChild(i).name == name) return transform.GetChild(i);
            return null;
        }
        private Transform CreateChild(string name, Vector3 position)
        {
            var child = new GameObject(name).transform; child.SetParent(transform, false); child.localPosition = position; return child;
        }
        public void SetGameplayScale(float value)
        {
            GameplayScale = value;
            ResetVisualPose();
            var swapper = GetComponent<AnimalModelSwapper>();
            if (swapper) UpdateHeadAnchor(swapper.FittedBounds, swapper.HeadPadding);
        }
        public void ResetVisualPose()
        {
            if (!visualRoot) return;
            visualRoot.localPosition = RestVisualPosition; visualRoot.localRotation = Quaternion.identity;
            visualRoot.localScale = Vector3.one * TotalVisualScale;
        }
        public void UpdateHeadAnchor(Bounds fittedBounds, float padding)
        {
            _fittedBounds=fittedBounds;_fittedPadding=padding;RefreshAnchors();
        }
    }
}
