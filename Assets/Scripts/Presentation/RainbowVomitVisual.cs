using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Presentation
{
    // Seven connected, independently coloured ribbons. All managed buffers and the MPB are warmed once.
    public sealed class RainbowVomitVisual:MonoBehaviour
    {
        private const int Steps=28;
        private readonly Vector3[] _vertices=new Vector3[7*(Steps+1)*2];
        private Mesh _mesh;private MeshRenderer _renderer;private MaterialPropertyBlock _block;
        private static readonly int TintId=Shader.PropertyToID("_Tint");
        private static readonly Color32[] Colours={new(255,35,60,255),new(255,130,16,255),new(255,232,28,255),new(50,225,63,255),new(34,235,240,255),new(49,103,255,255),new(181,61,255,255)};
        public int BandCount=>7;
        public bool IsVisible=>_renderer&&_renderer.enabled;
        public void Initialize(Material material)
        {
            _mesh=new Mesh{name="WarmedSevenRainbowRibbons"};_mesh.MarkDynamic();var colours=new Color32[_vertices.Length];var indices=new int[7*Steps*6];
            for(int band=0;band<7;band++)for(int n=0;n<=Steps;n++)
            {
                int k=(band*(Steps+1)+n)*2;colours[k]=colours[k+1]=Colours[6-band];if(n==Steps)continue;
                int t=(band*Steps+n)*6;indices[t]=k;indices[t+1]=k+1;indices[t+2]=k+2;indices[t+3]=k+1;indices[t+4]=k+3;indices[t+5]=k+2;
            }
            _mesh.vertices=_vertices;_mesh.colors32=colours;_mesh.triangles=indices;_mesh.bounds=new Bounds(Vector3.zero,Vector3.one*10);
            gameObject.AddComponent<MeshFilter>().sharedMesh=_mesh;_renderer=gameObject.AddComponent<MeshRenderer>();_renderer.sharedMaterial=material;
            _renderer.shadowCastingMode=ShadowCastingMode.Off;_renderer.receiveShadows=false;_renderer.enabled=false;_block=new MaterialPropertyBlock();
        }
        public void SetVisible(bool visible){if(_renderer)_renderer.enabled=visible;}
        public void Tick(Vector3 mouth,float floorY,Camera camera,float age,float duration,int variant,float scale)
        {
            if(!_mesh||!camera)return;transform.SetPositionAndRotation(mouth-camera.transform.forward*.06f,camera.transform.rotation);transform.localScale=Vector3.one*(scale/Mathf.Max(.01f,transform.parent.lossyScale.x));
            float length=variant==1?1.95f:1.35f,spread=variant==1?.1f:.07f;
            float drop=Mathf.Clamp((mouth.y-floorY-.035f)/Mathf.Max(.25f,camera.transform.up.y)/Mathf.Max(.1f,scale),.2f,1.3f);
            float open=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.1f));
            for(int band=0;band<7;band++)for(int n=0;n<=Steps;n++)
            {
                float t=n/(float)Steps;float wave=Mathf.Sin(t*13-age*22)*.045f*Mathf.Sin(t*Mathf.PI);
                float x=t*length*open+wave,y=-drop*t*t+wave*.7f;
                float width=spread*Mathf.Lerp(.2f,1,t);int k=(band*(Steps+1)+n)*2;
                _vertices[k]=new Vector3(x,y+(band-3.5f)*width,-t*.06f);
                _vertices[k+1]=new Vector3(x,y+(band-2.5f)*width,-t*.06f);
            }
            _mesh.SetVertices(_vertices);_block.SetColor(TintId,new Color(1,1,1,Mathf.Clamp01((duration-age)*5)));_renderer.SetPropertyBlock(_block);
        }
        private void OnDestroy(){if(_mesh){if(Application.isPlaying)Destroy(_mesh);else DestroyImmediate(_mesh);}}
    }
}
