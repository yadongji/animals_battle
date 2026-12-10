using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(500)]public sealed class StudyDeskMapVisual:MonoBehaviour
    {
        private MeshRenderer _floor;private MaterialPropertyBlock _floorOriginal;private PaperArenaSurfaceStyle _surfaceStyle;
        private Renderer[] _walls;private MaterialPropertyBlock _block;private MaterialPropertyBlock[] _original;
        private MeshFilter[] _wallMeshes;private Mesh[] _originalMeshes;private Color[] _originalColours;private Mesh _bookMesh;private GameObject _decor;
        private Color _ambient;private bool _active;
        private static readonly int TextureId=Shader.PropertyToID("_MainTex"),ColourId=Shader.PropertyToID("_Color");
        public void Initialize()
        {
            _block=new MaterialPropertyBlock();
            _surfaceStyle=FindFirstObjectByType<PaperArenaSurfaceStyle>();
            if(_surfaceStyle)_surfaceStyle.ApplyTextures();
            foreach(var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))if(r.gameObject.name.StartsWith("圆盘_")&&r.GetComponent<MeshCollider>()){_floor=r;break;}
            if(_floor){_floorOriginal=new MaterialPropertyBlock();_floor.GetPropertyBlock(_floorOriginal);}
            var boundary=ArenaBoundaryComp.Instance?ArenaBoundaryComp.Instance:FindFirstObjectByType<ArenaBoundaryComp>();
            var all=boundary?boundary.GetComponentsInChildren<Renderer>(true):System.Array.Empty<Renderer>();int count=0;foreach(var r in all)if(r.name=="可视围墙")count++;
            _walls=new Renderer[count];_original=new MaterialPropertyBlock[count];_wallMeshes=new MeshFilter[count];_originalMeshes=new Mesh[count];_originalColours=new Color[count];int k=0;
            foreach(var r in all)if(r.name=="可视围墙"){_walls[k]=r;_original[k]=new MaterialPropertyBlock();r.GetPropertyBlock(_original[k]);_originalColours[k]=_original[k].HasColor(ColourId)?_original[k].GetColor(ColourId):(r.sharedMaterial?r.sharedMaterial.color:Color.white);_wallMeshes[k]=r.GetComponent<MeshFilter>();_originalMeshes[k]=_wallMeshes[k].sharedMesh;k++;}
            _ambient=RenderSettings.ambientLight;BuildDecor();
        }
        private void BuildDecor()
        {
            _decor=new GameObject("DevilsStudyDesk_Decoration");_decor.transform.SetParent(transform,false);var resources=StudyDeskPresentationResources.Current;
            var paper=ArenaVisuals.Primitive("LargeGridDraftPaper",PrimitiveType.Cube,_decor.transform,new Vector3(0,.004f,0),new Vector3(18.5f,.004f,14.5f),new Color(.58f,.58f,.55f));
            var paperBlock=new MaterialPropertyBlock();paperBlock.SetTexture(TextureId,resources.GridPaper);paper.GetComponent<Renderer>().SetPropertyBlock(paperBlock);
            var corner=new Vector3(10,0,-8);ArenaVisuals.Primitive("WarmDeskLampBase",PrimitiveType.Cylinder,_decor.transform,corner+Vector3.up*.1f,new Vector3(2,.1f,2),new Color(.23f,.3f,.32f));
            var arm=ArenaVisuals.Primitive("LampArm",PrimitiveType.Cube,_decor.transform,corner+new Vector3(-.7f,2.7f,0),new Vector3(.18f,5.5f,.18f),new Color(.29f,.36f,.4f));arm.transform.localRotation=Quaternion.Euler(0,0,-18);
            ArenaVisuals.Primitive("LampShade",PrimitiveType.Sphere,_decor.transform,corner+new Vector3(-1.4f,5.2f,0),new Vector3(1.8f,.8f,1.8f),new Color(.9f,.63f,.22f));
            var light=new GameObject("WarmDeskLampSpot").AddComponent<Light>();light.transform.SetParent(_decor.transform,false);light.transform.position=corner+new Vector3(-1.4f,5.0f,0);light.type=LightType.Spot;light.spotAngle=75;light.range=20;light.intensity=1.15f;light.color=new Color(1,.83f,.64f);light.shadows=LightShadows.Soft;light.transform.rotation=Quaternion.LookRotation(new Vector3(-5,-5,4));
            _decor.SetActive(false);
            var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();var uv=new System.Collections.Generic.List<Vector2>();
            // A shared, normalized stack of three thick books; the original visual renderer still owns camera fading.
            var cube=_originalMeshes.Length>0?_originalMeshes[0]:null;if(cube){var cv=cube.vertices;var ct=cube.triangles;var cu=cube.uv;for(int book=0;book<3;book++){int start=vertices.Count;for(int i=0;i<cv.Length;i++){var v=cv[i];vertices.Add(new Vector3(v.x*(book%2==0?1:.94f),v.y*.3f+(book-1)*.32f,v.z*(book==1?.92f:1)));uv.Add(cu[i]);}foreach(var index in ct)triangles.Add(start+index);}_bookMesh=new Mesh{name="SharedDeskBookBoundaryVisual"};_bookMesh.SetVertices(vertices);_bookMesh.SetTriangles(triangles,0);_bookMesh.SetUVs(0,uv);_bookMesh.RecalculateNormals();_bookMesh.RecalculateBounds();}
        }
        public void SetStudyDesk(bool active)
        {
            _active=active;_decor.SetActive(active);var resources=StudyDeskPresentationResources.Current;
            if(_floor)
            {
                if(active){_floor.GetPropertyBlock(_block);_block.SetTexture(TextureId,resources.WoodGrain);_block.SetColor(ColourId,new Color(.55f,.55f,.55f));_floor.SetPropertyBlock(_block);}
                else{_floor.SetPropertyBlock(_floorOriginal);if(!_surfaceStyle)_surfaceStyle=FindFirstObjectByType<PaperArenaSurfaceStyle>();if(_surfaceStyle)_surfaceStyle.ApplyGroundOnly();}
            }
            RenderSettings.ambientLight=active?new Color(.4f,.36f,.3f):_ambient;
            for(int i=0;i<_walls.Length;i++)
            {
                if(_wallMeshes[i])_wallMeshes[i].sharedMesh=active&&_bookMesh?_bookMesh:_originalMeshes[i];
                // Preserve the camera's current alpha: its fade cache can skip writes once a segment settles.
                _walls[i].GetPropertyBlock(_block);float alpha=_block.HasColor(ColourId)?_block.GetColor(ColourId).a:1;
                if(active){_block.SetTexture(TextureId,resources.BookSpines);_block.SetColor(ColourId,new Color(1,1,1,alpha));}
                else{_walls[i].SetPropertyBlock(_original[i]);_walls[i].GetPropertyBlock(_block);var colour=_originalColours[i];colour.a=alpha;_block.SetColor(ColourId,colour);}
                _walls[i].SetPropertyBlock(_block);
            }
        }
        public void TickVisuals()
        {
            if(!_active)return;
            for(int i=0;i<_walls.Length;i++){var r=_walls[i];if(!r)continue;r.GetPropertyBlock(_block);float alpha=_block.GetColor(ColourId).a;_block.SetColor(ColourId,new Color(1,1,1,alpha));r.SetPropertyBlock(_block);}
        }
        private void LateUpdate()=>TickVisuals();
        private void OnDestroy(){if(_bookMesh)Destroy(_bookMesh);}
    }
}
