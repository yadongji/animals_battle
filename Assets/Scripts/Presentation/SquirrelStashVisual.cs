using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(127)]
    public sealed class SquirrelStashVisual:MonoBehaviour
    {
        private AnimalEntity _owner;private PaperBillboardVisual _paper;private Mesh _mesh;
        private readonly Vector3[] _vertices=new Vector3[25];private float _width=1;
        public float HeadWidthMultiplier=>_width;
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;_paper=owner.GetComponentInChildren<PaperBillboardVisual>();if(!_paper||_paper.LayeredRig)return;
            _mesh=new Mesh{name="SquirrelCheekSilhouette_Cached"};var uv=new Vector2[25];var normals=new Vector3[25];var triangles=new int[96];
            for(int y=0;y<5;y++)for(int x=0;x<5;x++){int i=y*5+x;_vertices[i]=new Vector3(x*.25f-.5f,y*.25f,0);uv[i]=new Vector2(x*.25f,y*.25f);normals[i]=Vector3.back;}
            int at=0;for(int y=0;y<4;y++)for(int x=0;x<4;x++){int i=y*5+x;triangles[at++]=i;triangles[at++]=i+5;triangles[at++]=i+1;triangles[at++]=i+1;triangles[at++]=i+5;triangles[at++]=i+6;}
            _mesh.vertices=_vertices;_mesh.uv=uv;_mesh.normals=normals;_mesh.triangles=triangles;_mesh.RecalculateBounds();_paper.Standee.QuadMesh=_mesh;_paper.Standee.EnsureGeometry();
        }
        public void TickPresentation(float dt)
        {
            if(!_owner||!_owner.Squirrel||!_paper)return;float target=1+_owner.Squirrel.StoredNuts*AllStarCombatTuning.Current.HeadGrowthPerNut;_width=Mathf.MoveTowards(_width,target,Mathf.Max(0,dt)*4);
            if(_paper.LayeredRig&&_paper.LayeredRig.IsActive)return;
            if(_mesh){for(int y=0;y<5;y++)for(int x=0;x<5;x++){float height=y*.25f;_vertices[y*5+x]=new Vector3((x*.25f-.5f)*Mathf.Lerp(1,_width,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.78f,height))),height,0);}_mesh.vertices=_vertices;_mesh.bounds=new Bounds(new Vector3(0,.5f,0),new Vector3(_width,1,.05f));}
            if(_paper.FaceLayer)_paper.FaceLayer.transform.localScale=new Vector3(_width,1,1);
        }
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime);
        private void OnDestroy(){if(_mesh)Destroy(_mesh);}
    }
}
