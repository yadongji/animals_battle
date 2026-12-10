using UnityEngine;

namespace ArenaAnimals.Presentation
{
    [ExecuteAlways,DisallowMultipleComponent]
    public sealed class PaperSceneProp:MonoBehaviour
    {
        public Texture2D DecorationTexture;
        public Material PaperMaterial;
        public Mesh QuadMesh;
        [Min(.01f)]public float Width=2,Height=2;
        public bool FaceCamera;
        [Range(0,25)]public float TiltAngle;
        [SerializeField,HideInInspector]private PaperStandeeRenderer standee;
        private bool _dirty;private Camera _camera;
        public PaperStandeeRenderer Standee=>standee;
        private void OnEnable()=>ApplyPreview();
        private void OnValidate()=>_dirty=true;
        [ContextMenu("Apply Paper Scene Prop")]
        public void ApplyPreview()
        {
            if(!PaperMaterial||!QuadMesh)
            {
                var shared=Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");
                if(shared){if(!PaperMaterial)PaperMaterial=shared.PaperMaterial;if(!QuadMesh)QuadMesh=shared.QuadMesh;}
            }
            if(!standee)
            {
                var node=transform.Find("SceneStandee");if(!node){node=new GameObject("SceneStandee").transform;node.SetParent(transform,false);}
                standee=node.GetComponent<PaperStandeeRenderer>();if(!standee)standee=node.gameObject.AddComponent<PaperStandeeRenderer>();
            }
            standee.PaperMaterial=PaperMaterial;standee.QuadMesh=QuadMesh;standee.Texture=DecorationTexture;standee.Width=Width;standee.Height=Height;
            standee.EnsureGeometry();standee.SetAppearance(DecorationTexture,Color.white,0,Color.white);_dirty=false;
        }
        private void LateUpdate()
        {
            if(_dirty||!standee)ApplyPreview();
            if(FaceCamera)
            {
                if(!_camera)_camera=Camera.main;if(!_camera)return;
                var away=Vector3.ProjectOnPlane(transform.position-_camera.transform.position,Vector3.up);
                if(away.sqrMagnitude>.001f)standee.transform.rotation=Quaternion.LookRotation(away)*Quaternion.Euler(TiltAngle,0,0);
            }
            else standee.transform.localRotation=Quaternion.Euler(TiltAngle,0,0);
        }
    }
}
