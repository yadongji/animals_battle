using UnityEngine;
using UnityEngine.Rendering;

namespace ArenaAnimals.Presentation
{
    /// <summary>Foot-pivot quad, both faces lit/cut out, one shared material and a reused property block.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class PaperStandeeRenderer : MonoBehaviour
    {
        public Material PaperMaterial;
        public Mesh QuadMesh;
        public Texture2D Texture;
        [Min(.01f)] public float Width = 1.6f, Height = 1.6f;
        [Range(0, 1)] public float AlphaCutoff = .45f;
        public Color Tint = Color.white;
        [SerializeField, HideInInspector] private MeshRenderer meshRenderer;
        [SerializeField, HideInInspector] private MeshFilter meshFilter;
        private MaterialPropertyBlock _block;
        private float _erasure;
        private static readonly int LightingCeilingId=Shader.PropertyToID("_LightingCeiling");
        public void SetLightingCeiling(float value){_block??=new MaterialPropertyBlock();_block.SetFloat(LightingCeilingId,Mathf.Max(.1f,value));if(meshRenderer)meshRenderer.SetPropertyBlock(_block);}
        private static readonly int ErasureId=Shader.PropertyToID("_EraseAmount");
        public void SetErasure(float amount)
        {
            _erasure=Mathf.Clamp01(amount);if(!meshRenderer)return;
            var resources=StudyDeskPresentationResources.Current;var target=_erasure>.001f&&resources&&resources.ErasureMaterial?resources.ErasureMaterial:PaperMaterial;
            if(meshRenderer.sharedMaterial!=target)meshRenderer.sharedMaterial=target;
            _block??=new MaterialPropertyBlock();_block.SetFloat(ErasureId,_erasure);meshRenderer.SetPropertyBlock(_block);
        }
        private static readonly int SilhouetteId=Shader.PropertyToID("_SilhouetteMap"),OwnerCutoffId=Shader.PropertyToID("_OwnerCutoff"),StainParamsId=Shader.PropertyToID("_StainParams"),FaceSideId=Shader.PropertyToID("_FaceSide");
        public void SetStainSilhouette(Texture2D texture,float cutoff,Vector4 parameters)=>SetStainSilhouette(texture,cutoff,parameters,0);
        public void SetStainSilhouette(Texture2D texture,float cutoff,Vector4 parameters,float faceSide){_block??=new MaterialPropertyBlock();_block.SetTexture(SilhouetteId,texture?texture:Texture2D.whiteTexture);_block.SetFloat(OwnerCutoffId,cutoff);_block.SetVector(StainParamsId,parameters);_block.SetFloat(FaceSideId,faceSide);if(meshRenderer)meshRenderer.SetPropertyBlock(_block);}
        private static Mesh _fallbackMesh;
        private static readonly int Map = Shader.PropertyToID("_BaseMap"), BaseColor = Shader.PropertyToID("_BaseColor"),
            Cutoff = Shader.PropertyToID("_Cutoff"), Flash = Shader.PropertyToID("_FlashAmount"), FlashColor = Shader.PropertyToID("_FlashColor");
        public MeshRenderer Renderer => meshRenderer;
        public Texture2D CurrentTexture { get; private set; }
        public float CurrentFlash { get; private set; }
        private void OnEnable() { EnsureGeometry(); SetAppearance(Texture, Tint, 0, Color.white); }
        private void OnValidate() { if (meshRenderer) { EnsureGeometry(); SetAppearance(Texture, Tint, 0, Color.white); } }
        public static Mesh CreateFootQuad()
        {
            var mesh = new Mesh { name = "PaperQuad_FootY0" };
            mesh.vertices = new[] { new Vector3(-.5f,0,0), new Vector3(-.5f,1,0), new Vector3(.5f,1,0), new Vector3(.5f,0,0) };
            mesh.uv = new[] { new Vector2(0,0), new Vector2(0,1), new Vector2(1,1), new Vector2(1,0) };
            mesh.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
            mesh.triangles = new[] { 0,1,2,0,2,3 }; mesh.RecalculateBounds(); return mesh;
        }
        private bool IsEditAuthoringMode()
        {
            if (Application.isPlaying) return false;
            if (transform.root && transform.root.name == "FiveAnimal_EditPreview_VisualOnly") return true;
#if UNITY_EDITOR
            if (UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(gameObject) != null) return true;
            if (UnityEditor.PrefabUtility.IsPartOfPrefabAsset(gameObject)) return true;
#endif
            return false;
        }
        public void EnsureGeometry()
        {
            bool preserveEditPreview = IsEditAuthoringMode();
            bool hadRenderer = meshRenderer || transform.Find("PaperQuad");
            if (!meshRenderer)
            {
                var child = transform.Find("PaperQuad");
                if (!child) { child = new GameObject("PaperQuad").transform; child.SetParent(transform, false); child.gameObject.layer = gameObject.layer; }
                meshFilter = child.GetComponent<MeshFilter>(); if (!meshFilter) meshFilter = child.gameObject.AddComponent<MeshFilter>();
                meshRenderer = child.GetComponent<MeshRenderer>(); if (!meshRenderer) meshRenderer = child.gameObject.AddComponent<MeshRenderer>();
            }
            if (!meshFilter) meshFilter = meshRenderer.GetComponent<MeshFilter>();
            if (!QuadMesh) { if (!_fallbackMesh) _fallbackMesh = CreateFootQuad(); meshFilter.sharedMesh = _fallbackMesh; }
            else meshFilter.sharedMesh = QuadMesh;
            meshRenderer.sharedMaterial = PaperMaterial;
            meshRenderer.shadowCastingMode = ShadowCastingMode.TwoSided; meshRenderer.receiveShadows = true;
            if (!preserveEditPreview || !hadRenderer)
            {
                meshRenderer.transform.localPosition = Vector3.zero; meshRenderer.transform.localRotation = Quaternion.identity;
                meshRenderer.transform.localScale = new Vector3(Mathf.Max(.01f, Width), Mathf.Max(.01f, Height), 1);
            }
            _block ??= new MaterialPropertyBlock();
        }
        public void SetAppearance(Texture2D texture, Color tint, float flash, Color flashColor)
        {
            if (!meshRenderer) EnsureGeometry();
            CurrentTexture = texture; CurrentFlash = flash;
            _block.SetTexture(Map, texture ? texture : Texture2D.whiteTexture); _block.SetColor(BaseColor, tint);
            _block.SetFloat(Cutoff, AlphaCutoff); _block.SetFloat(Flash, flash); _block.SetColor(FlashColor, flashColor);
            meshRenderer.SetPropertyBlock(_block);
        }
    }
}
