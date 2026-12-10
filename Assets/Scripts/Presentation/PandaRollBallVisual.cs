using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
namespace ArenaAnimals.Presentation
{
    /// <summary>Presentation only. Accumulates world rotation from host/replicated horizontal velocity.</summary>
    [DefaultExecutionOrder(128),DisallowMultipleComponent]
    public sealed class PandaRollBallVisual:MonoBehaviour
    {
        [Range(.3f,1.2f)]public float Radius=.72f;
        [Range(.5f,2)]public float RotationMultiplier=1.25f;
        [Range(0,.15f)]public float BounceHeight=.045f;
        [Range(0,.2f)]public float MovingStretch=.085f;
        private PaperBillboardVisual _paper;private AnimalEntity _owner;private Camera _camera;private Transform _root,_spin,_dustRoot;
        private Renderer[] _renderers;private MaterialPropertyBlock _block;
        private readonly LineRenderer[] _arcs=new LineRenderer[3];private readonly Vector3[][] _arcPoints={new Vector3[18],new Vector3[18],new Vector3[18]};
        private readonly Transform[] _dust=new Transform[6];private readonly MeshRenderer[] _dustRenderers=new MeshRenderer[6];private readonly float[] _dustAge=new float[6];
        private readonly MaterialPropertyBlock[] _dustBlocks=new MaterialPropertyBlock[6];private int _dustIndex;private float _dustTimer,_age,_angle,_impact;
        private bool _wasRolling;private Vector3 _lastPosition,_direction=Vector3.forward;private Quaternion _worldRotation=Quaternion.identity;
        private static readonly int TintId=Shader.PropertyToID("_Tint"),FlashId=Shader.PropertyToID("_FlashAmount"),FlashColourId=Shader.PropertyToID("_FlashColor");
        public bool IsShowing=>_root&&_root.gameObject.activeSelf;
        public Transform BallRoot=>_root;public Transform SpinRoot=>_spin;public Quaternion CurrentRotation=>_worldRotation;
        public Vector3 HeadTopPosition{get;private set;}
        public Vector3 LastRollAxis{get;private set;}=Vector3.right;public float AccumulatedAngle=>_angle;
        public void Initialize(PaperBillboardVisual paper)
        {
            _paper=paper;_owner=paper.GetComponentInParent<AnimalEntity>();_camera=Camera.main;if(_root)return;
            _root=new GameObject("PandaRollBallRoot").transform;_root.SetParent(paper.transform,false);_spin=PandaRollGeometry.Create(_root);_spin.localScale=Vector3.one*(Radius/1.3f);_renderers=_spin.GetComponentsInChildren<Renderer>(true);_block=new MaterialPropertyBlock();
            for(int i=0;i<3;i++){var node=new GameObject("WhiteComicSmearArc_"+i);node.transform.SetParent(_root,false);var line=node.AddComponent<LineRenderer>();line.sharedMaterial=PandaRollGeometry.ArcMaterial;line.useWorldSpace=true;line.positionCount=18;line.startWidth=.035f;line.endWidth=.012f;line.shadowCastingMode=ShadowCastingMode.Off;line.receiveShadows=false;_arcs[i]=line;}
            _dustRoot=new GameObject("PandaRollDustPool").transform;_dustRoot.SetParent(paper.transform,false);
            for(int i=0;i<6;i++){var t=new GameObject("FlatCelDust_"+i).transform;t.SetParent(_dustRoot,false);t.gameObject.AddComponent<MeshFilter>().sharedMesh=PandaRollGeometry.Quad;_dust[i]=t;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=PandaRollGeometry.DustMaterial;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;_dustRenderers[i]=r;_dustBlocks[i]=new MaterialPropertyBlock();_dustAge[i]=1;t.gameObject.SetActive(false);}
            _root.gameObject.SetActive(false);_lastPosition=paper.transform.position;
        }
        public void PulseImpact(){_impact=1;}
        private void LateUpdate()
        {if(!_paper)return;float dt=_paper.IsVisualHitStopped?0:ComedyLabController.VisualDeltaTime;TickPresentation(dt,_owner?_owner.PresentationVelocity:Vector3.zero);}
        public void TickPresentation(float dt,Vector3 velocity)
        {
            if(!_root||!_paper)return;bool rolling=_paper.IsPandaRollVisual;var foot=_paper.transform.position;float worldScale=Mathf.Max(.1f,Mathf.Abs(_paper.transform.lossyScale.x));float worldRadius=Radius*worldScale;
            if(rolling&&!_wasRolling){_age=_angle=0;_dustTimer=0;_direction=Vector3.ProjectOnPlane(velocity,Vector3.up).normalized;if(_direction.sqrMagnitude<.1f)_direction=_owner?_owner.transform.forward:Vector3.forward;_worldRotation=Quaternion.LookRotation(_direction,Vector3.up);_root.gameObject.SetActive(true);}
            if(!rolling&&_wasRolling){_root.gameObject.SetActive(false);_paper.BeginPandaRollUnfold();}
            if(rolling)
            {
                _age+=dt;var horizontal=Vector3.ProjectOnPlane(velocity,Vector3.up);if(horizontal.sqrMagnitude<.04f&&dt>.0001f)horizontal=Vector3.ProjectOnPlane((foot-_lastPosition)/dt,Vector3.up);float speed=horizontal.magnitude;
                if(speed>.15f){_direction=horizontal/speed;LastRollAxis=Vector3.Cross(Vector3.up,_direction).normalized;float angle=speed/Mathf.Max(.1f,worldRadius)*Mathf.Rad2Deg*RotationMultiplier*dt;_worldRotation=Quaternion.AngleAxis(angle,LastRollAxis)*_worldRotation;_angle+=angle;}
                _impact=Mathf.Max(0,_impact-dt*7);float squash=(1-Mathf.Clamp01(_age/.08f))*.30f+_impact*.20f;float stretch=1+Mathf.Clamp01(speed/8)*MovingStretch;float y=(1-squash)/Mathf.Sqrt(stretch);_root.localScale=new Vector3(1/Mathf.Sqrt(stretch)*(1+squash*.5f),y,stretch*(1+squash*.3f));_root.rotation=Quaternion.LookRotation(_direction,Vector3.up);
                float hop=Mathf.Abs(Mathf.Sin(_angle*Mathf.Deg2Rad))*BounceHeight*worldScale;_root.position=foot+Vector3.up*(worldRadius*y+hop);_spin.localScale=Vector3.one*(Radius/1.3f);_spin.rotation=_worldRotation;
                _block.SetColor(TintId,_paper.CurrentBodyTint);_block.SetFloat(FlashId,_paper.CurrentFlash);_block.SetColor(FlashColourId,_paper.HitFlashColor);var top=_root.position;for(int i=0;i<_renderers.Length;i++){_renderers[i].SetPropertyBlock(_block);top.y=Mathf.Max(top.y,_renderers[i].bounds.max.y);}HeadTopPosition=top;
                for(int i=0;i<3;i++){_arcs[i].enabled=speed>.4f;for(int p=0;p<18;p++){float a=_angle*Mathf.Deg2Rad+i*2.1f+p/17f*1.35f;_arcPoints[i][p]=_root.position+(Vector3.up*Mathf.Cos(a)+_direction*Mathf.Sin(a))*worldRadius*1.1f+LastRollAxis*((i-1)*worldRadius*.32f);}_arcs[i].SetPositions(_arcPoints[i]);}
                _dustTimer-=dt;if(speed>.4f&&_dustTimer<=0&&dt>0){_dustTimer=.09f;int i=_dustIndex++%6;_dustAge[i]=0;_dust[i].position=foot-_direction*worldRadius*.65f+Vector3.up*.015f;_dust[i].gameObject.SetActive(true);}
            }
            if(!_camera)_camera=Camera.main;var camera=_camera;
            for(int i=0;i<6;i++){if(_dustAge[i]>=.34f)continue;_dustAge[i]+=dt;if(_dustAge[i]>=.34f){_dust[i].gameObject.SetActive(false);continue;}float p=_dustAge[i]/.34f;_dust[i].localScale=new Vector3(.28f+p*.35f,.18f+p*.12f,1);if(camera)_dust[i].rotation=camera.transform.rotation;_dustBlocks[i].SetColor(TintId,new Color(1,1,1,1-p));_dustRenderers[i].SetPropertyBlock(_dustBlocks[i]);}
            _lastPosition=foot;_wasRolling=rolling;
        }
        public static Transform CreateFrozen(Transform parent,float radius,Quaternion rotation)
        {var root=new GameObject("PandaRollBallRoot").transform;root.SetParent(parent,false);root.localPosition=Vector3.up*radius;var spin=PandaRollGeometry.Create(root);spin.localScale=Vector3.one*(radius/1.3f);spin.localRotation=rotation;return root;}
    }
}
