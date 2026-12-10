using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;

namespace ArenaAnimals.Combat
{
    public sealed class ArenaBoundaryComp : MonoBehaviour
    {
        public const int WallLayer = 10;
        public const string WallTag = "ArenaWall";
        [SerializeField] private PhysicsMaterial wallMaterial;
        [SerializeField] private Material visualMaterial;
        public float Radius { get; private set; }
        private BoxCollider[] _segments;
        private Transform[] _visuals;
        public static ArenaBoundaryComp Instance{get;private set;}
        [Header("Camera wall fade (visuals only)")]
        [Range(.05f,.6f)]public float CameraWallAlpha=.2f;
        [Min(.1f)]public float CameraFadeNearDistance=7.5f;
        [Min(.1f)]public float CameraFadeSightlineWidth=1.8f;
        [Min(1)]public float CameraFadeSmoothness=12;
        private Renderer[] _wallRenderers;
        private float[] _segmentAlpha;
        private Color[] _wallColors;
        private UnityEngine.Rendering.ShadowCastingMode[] _wallShadows;
        private Material _cameraFadeMaterial;
        private MaterialPropertyBlock _wallBlock;
        private static readonly int WallColorId=Shader.PropertyToID("_Color");
        public int FadedSegmentCount{get;private set;}
        public float MinimumSegmentAlpha{get;private set;}=1;
        private void Awake()=>Instance=this;
        private void EnsureCameraFadeCache()
        {
            if(_wallRenderers!=null)return;
            var all=GetComponentsInChildren<Renderer>(true);int count=0;
            foreach(var renderer in all)if(renderer.name=="可视围墙")count++;
            _wallRenderers=new Renderer[count];_segmentAlpha=new float[count];_wallColors=new Color[count];_wallShadows=new UnityEngine.Rendering.ShadowCastingMode[count];
            int index=0;foreach(var renderer in all)if(renderer.name=="可视围墙")
            {_wallRenderers[index]=renderer;_segmentAlpha[index]=1;_wallColors[index]=renderer.sharedMaterial?renderer.sharedMaterial.color:Color.white;_wallShadows[index]=renderer.shadowCastingMode;index++;}
            _wallBlock=new MaterialPropertyBlock();
            var template=Resources.Load<Material>("ArenaWallCameraFade");
            _cameraFadeMaterial=template?new Material(template):visualMaterial?new Material(visualMaterial):new Material(Shader.Find("Standard"));
            if(visualMaterial)_cameraFadeMaterial.CopyPropertiesFromMaterial(visualMaterial);
            _cameraFadeMaterial.name="ArenaWall_CameraFade_Shared";
            _cameraFadeMaterial.SetFloat("_Mode",2);
            _cameraFadeMaterial.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _cameraFadeMaterial.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _cameraFadeMaterial.SetInt("_ZWrite",0);
            _cameraFadeMaterial.DisableKeyword("_ALPHATEST_ON");_cameraFadeMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");_cameraFadeMaterial.EnableKeyword("_ALPHABLEND_ON");_cameraFadeMaterial.renderQueue=3000;
        }
        public void UpdateCameraWallFade(Vector3 cameraPos,Vector3 focusPos)
        {
            EnsureCameraFadeCache();
            var sight=cameraPos-focusPos;sight.y=0;float lengthSquared=sight.sqrMagnitude;
            var cameraSide=lengthSquared>.0001f?sight/Mathf.Sqrt(lengthSquared):Vector3.zero;
            float nearSquared=CameraFadeNearDistance*CameraFadeNearDistance,widthSquared=CameraFadeSightlineWidth*CameraFadeSightlineWidth;
            float blend=1-Mathf.Exp(-CameraFadeSmoothness*Mathf.Min(.1f,Time.unscaledDeltaTime));
            FadedSegmentCount=0;MinimumSegmentAlpha=1;
            for(int i=0;i<_wallRenderers.Length;i++)
            {
                var renderer=_wallRenderers[i];if(!renderer)continue;var center=renderer.bounds.center;
                var offset=center-focusPos;offset.y=0;var near=center-cameraPos;near.y=0;
                float t=lengthSquared>.0001f?Vector3.Dot(offset,sight)/lengthSquared:-1;
                bool inSight=t>0&&t<1&&(offset-sight*t).sqrMagnitude<widthSquared;
                bool nearCamera=Vector3.Dot(offset,cameraSide)>0&&near.sqrMagnitude<nearSquared;
                float target=nearCamera||inSight?CameraWallAlpha:1;
                float alpha=Mathf.Lerp(_segmentAlpha[i],target,blend);if(target==1&&alpha>.995f)alpha=1;
                if(alpha<.995f){FadedSegmentCount++;MinimumSegmentAlpha=Mathf.Min(MinimumSegmentAlpha,alpha);}
                if(Mathf.Abs(alpha-_segmentAlpha[i])<.00001f)continue;
                _segmentAlpha[i]=alpha;bool transparent=alpha<.995f;
                var material=transparent?_cameraFadeMaterial:visualMaterial;if(renderer.sharedMaterial!=material)renderer.sharedMaterial=material;
                renderer.shadowCastingMode=transparent?UnityEngine.Rendering.ShadowCastingMode.Off:_wallShadows[i];
                renderer.GetPropertyBlock(_wallBlock);var color=_wallColors[i];color.a=alpha;_wallBlock.SetColor(WallColorId,color);renderer.SetPropertyBlock(_wallBlock);
            }
        }
        public void RestoreCameraWallFade()
        {
            if(_wallRenderers==null||FadedSegmentCount==0)return;
            for(int i=0;i<_wallRenderers.Length;i++)
            {
                var renderer=_wallRenderers[i];if(!renderer)continue;
                _segmentAlpha[i]=1;renderer.sharedMaterial=visualMaterial;renderer.shadowCastingMode=_wallShadows[i];
                renderer.GetPropertyBlock(_wallBlock);_wallBlock.SetColor(WallColorId,_wallColors[i]);renderer.SetPropertyBlock(_wallBlock);
            }
            FadedSegmentCount=0;MinimumSegmentAlpha=1;
        }
        private void OnDisable()=>RestoreCameraWallFade();
        private void OnDestroy(){if(Instance==this)Instance=null;if(_cameraFadeMaterial){if(Application.isPlaying)Destroy(_cameraFadeMaterial);else DestroyImmediate(_cameraFadeMaterial);}}

        public static ArenaBoundaryComp Ensure(float radius)
        {
            var boundary = FindFirstObjectByType<ArenaBoundaryComp>();
            if (boundary) { boundary.SetRadius(radius); return boundary; }
            var go = new GameObject("ArenaWall_环形围墙");
            boundary = go.AddComponent<ArenaBoundaryComp>();
            boundary.Build(radius, ConfigTables.Tuning, null, null);
            return boundary;
        }

        public void Build(float radius, ArenaTuning tuning, PhysicsMaterial physicsMaterial, Material renderMaterial)
        {
            Radius = radius; gameObject.tag = WallTag; gameObject.layer = WallLayer;
            wallMaterial = physicsMaterial;
            if (!wallMaterial) wallMaterial = new PhysicsMaterial("ArenaWall_Bouncy") {
                bounciness = tuning.WallBounciness, dynamicFriction = tuning.WallFriction, staticFriction = tuning.WallFriction,
                bounceCombine = PhysicsMaterialCombine.Maximum, frictionCombine = PhysicsMaterialCombine.Minimum
            };
            visualMaterial = renderMaterial ? renderMaterial : ArenaVisuals.Material(new Color(.1f, .14f, .2f));
            int segments = Mathf.Clamp(tuning.WallSegments, 16, 128);
            float centerRadius = radius + tuning.WallThickness * .5f;
            float length = 2f * centerRadius * Mathf.Tan(Mathf.PI / segments) + tuning.WallJointOverlap;
            for (int i = 0; i < segments; i++)
            {
                float angle = i * 360f / segments;
                var wall = new GameObject("ArenaWall_" + i.ToString("00"));
                wall.tag = WallTag; wall.layer = WallLayer; wall.transform.SetParent(transform, false);
                wall.transform.localPosition = Quaternion.Euler(0, angle, 0) * Vector3.forward * centerRadius;
                wall.transform.localRotation = Quaternion.Euler(0, angle, 0);
                var collider = wall.AddComponent<BoxCollider>();
                collider.center = Vector3.up * (tuning.WallHeight * .5f);
                collider.size = new Vector3(length, tuning.WallHeight, tuning.WallThickness);
                collider.sharedMaterial = wallMaterial;
                var mesh = ArenaVisuals.Primitive("可视围墙", PrimitiveType.Cube, wall.transform,
                    Vector3.up * (tuning.WallVisualHeight * .5f), new Vector3(length, tuning.WallVisualHeight, tuning.WallThickness), Color.white);
                mesh.layer = WallLayer; mesh.GetComponent<Renderer>().sharedMaterial = visualMaterial;
            }
        }
        public void SetRadius(float radius)
        {
            if(_segments==null)
            {
                _segments=GetComponentsInChildren<BoxCollider>();_visuals=new Transform[_segments.Length];
                for(int i=0;i<_segments.Length;i++)_visuals[i]=_segments[i].transform.Find("可视围墙");
            }
            Radius=Mathf.Max(3,radius);var tuning=ConfigTables.Tuning;
            float centre=Radius+tuning.WallThickness*.5f;
            float length=2*centre*Mathf.Tan(Mathf.PI/Mathf.Max(16,_segments.Length))+tuning.WallJointOverlap;
            for(int i=0;i<_segments.Length;i++)
            {
                var collider=_segments[i];var direction=collider.transform.localPosition;direction.y=0;
                if(direction.sqrMagnitude<.01f)direction=Quaternion.Euler(0,i*360f/_segments.Length,0)*Vector3.forward;
                collider.transform.localPosition=direction.normalized*centre;
                var size=collider.size;size.x=length;collider.size=size;
                if(_visuals[i]){var scale=_visuals[i].localScale;scale.x=length;_visuals[i].localScale=scale;}
            }
        }
    }
}
