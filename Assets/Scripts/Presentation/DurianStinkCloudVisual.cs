using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Presentation
{
    // Zone-owned meshes/arrays are built once; the live path only updates cached vertices/MPBs.
    public sealed class DurianStinkCloudVisual:MonoBehaviour
    {
        private readonly Mesh[] _meshes=new Mesh[5];private readonly Vector3[][] _vertices=new Vector3[5][];
        private MaterialPropertyBlock _block;private static Material _material;private Camera _camera;private float _age;private GameObject _custom;private VfxCandidate _candidate;private int _variant;
        private void Awake()=>_block=new MaterialPropertyBlock();
        public bool UsesCustomPrefab=>_custom;public int RibbonCount=>_custom?0:5;
        public void Build(int candidateIndex=-1)
        {
            _camera=Camera.main;var catalog=ComedyVfxCatalog.Current;_candidate=catalog.Resolve(EComedyVfxSlot.DurianStinkCloud,candidateIndex);_variant=candidateIndex<0?(catalog.Find(EComedyVfxSlot.DurianStinkCloud)?.ActiveIndex??0):candidateIndex;
            if(_candidate?.CustomPrefab&&ComedyStatusVfxController.Instance)_custom=ComedyStatusVfxController.Instance.RentWorldPrefab(_candidate.CustomPrefab,transform);
            if(_custom){_custom.transform.localPosition=_candidate.LocalOffset;_custom.transform.localScale=Vector3.one*_candidate.Scale;return;}
            if(!_material)_material=Resources.Load<Material>("ComedyStink");
            for(int i=0;i<5;i++)
            {
                var mesh=new Mesh{name="CachedWavyOdourRibbon"};mesh.MarkDynamic();_meshes[i]=mesh;_vertices[i]=new Vector3[16];var uv=new Vector2[16];var triangles=new int[42];
                for(int j=0;j<8;j++){uv[j*2]=new Vector2(0,j/7f);uv[j*2+1]=new Vector2(1,j/7f);if(j<7){int k=j*6,v=j*2;triangles[k]=v;triangles[k+1]=v+2;triangles[k+2]=v+1;triangles[k+3]=v+1;triangles[k+4]=v+2;triangles[k+5]=v+3;}}
                mesh.vertices=_vertices[i];mesh.uv=uv;mesh.triangles=triangles;var node=ComedyPropGeometry.MeshNode("RisingOdourAndSteam",transform,mesh,_material);var renderer=node.GetComponent<MeshRenderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
                _block.SetColor("_Color",new Color(1,1,i%2==0?.83f:.97f,i<3?.5f:.24f));renderer.SetPropertyBlock(_block);
            }
        }
        public void TickPresentation(float dt)
        {
            if(_custom)return;if(!_camera)_camera=Camera.main;if(!_camera)return;_age+=dt;var right=Vector3.ProjectOnPlane(_camera.transform.right,Vector3.up).normalized;float scale=_candidate?.Scale??1;
            for(int i=0;i<5;i++)
            {
                if(!_meshes[i])continue;float rise=Mathf.Repeat(_age*(i<3?.32f:.23f)+i*.22f,1),side=(i-2)*.27f;
                for(int j=0;j<8;j++){float t=j/7f;float wave=Mathf.Sin(t*7-_age*(1.8f+_variant*.5f)+i)*(.12f+t*.08f);float width=i<3?.045f+.055f*Mathf.Sin(t*Mathf.PI):.16f+.22f*t;
                    var centre=right*(side+wave)+Vector3.up*(.22f+t*(1.25f+_variant*.15f)+rise*.65f)+Vector3.forward*Mathf.Sin(i*2.4f)*.3f;
                    _vertices[i][j*2]=(centre-right*width)*scale+(_candidate?.LocalOffset??Vector3.zero);_vertices[i][j*2+1]=(centre+right*width)*scale+(_candidate?.LocalOffset??Vector3.zero);}
                _meshes[i].SetVertices(_vertices[i]);_meshes[i].RecalculateBounds();
            }
        }
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime);
        private void OnDisable(){if(_custom&&ComedyStatusVfxController.Instance)ComedyStatusVfxController.Instance.ReturnWorldPrefab(_custom);_custom=null;}
        private void OnDestroy(){foreach(var mesh in _meshes)if(mesh)Destroy(mesh);}
    }
}
