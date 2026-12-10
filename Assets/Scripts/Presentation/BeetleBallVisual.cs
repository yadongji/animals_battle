using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(125)]public sealed class BeetleBallVisual:MonoBehaviour
    {
        private AnimalEntity _owner;private Transform _ambient;private readonly Transform[] _flies=new Transform[4];private Mesh _steam;private readonly Vector3[] _vertices=new Vector3[16];private Camera _camera;private bool _rapid;private float _clock;
        public int VisibleFlyCount{get;private set;}
        public Transform Model{get;private set;}
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;_camera=Camera.main;Model=ComedyPropGeometry.MakeBeetleBallVisual(transform);_ambient=new GameObject("BallSteamAndFlies").transform;_ambient.SetParent(transform,false);
            for(int i=0;i<4;i++)
            {
                var root=new GameObject("OrbitingFly_"+i).transform;root.SetParent(_ambient,false);_flies[i]=root;
                var body=ComedyPropGeometry.MeshNode("BlackFly",root,ComedyPropGeometry.UnitSphere,ArenaAnimals.Core.ArenaVisuals.Material(new Color(.04f,.025f,.02f)));body.localScale=new Vector3(.09f,.07f,.07f);
                for(int wing=0;wing<2;wing++){var node=ComedyPropGeometry.MeshNode("TinyWing",root,ComedyPropGeometry.UnitSphere,ArenaAnimals.Core.ArenaVisuals.Material(new Color(.8f,.84f,.72f)));node.localPosition=new Vector3(wing==0?-.04f:.04f,.02f,0);node.localScale=new Vector3(.08f,.014f,.045f);}
            }
            _steam=new Mesh{name="CachedThinBallSteam"};_steam.MarkDynamic();var uv=new Vector2[16];var triangles=new int[42];for(int i=0;i<8;i++){uv[i*2]=new Vector2(0,i/7f);uv[i*2+1]=new Vector2(1,i/7f);if(i<7){int k=i*6,v=i*2;triangles[k]=v;triangles[k+1]=v+2;triangles[k+2]=v+1;triangles[k+3]=v+1;triangles[k+4]=v+2;triangles[k+5]=v+3;}}
            _steam.vertices=_vertices;_steam.uv=uv;_steam.triangles=triangles;_steam.bounds=new Bounds(Vector3.up*.8f,Vector3.one*2);
            var steam=ComedyPropGeometry.MeshNode("ThinWindingWhiteSteam",_ambient,_steam,Resources.Load<Material>("ComedyStink"));steam.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        public void SetRapid(bool rapid)=>_rapid=rapid;
        public void TickPresentation(float dt)
        {
            if(!_ambient)return;if(!_camera)_camera=Camera.main;_clock+=dt;bool rapid=_owner&&_owner.Beetle?_owner.Beetle.NoCooldownRemaining>0:_rapid;VisibleFlyCount=rapid?4:2;_ambient.rotation=Quaternion.identity;
            for(int i=0;i<4;i++){var fly=_flies[i];fly.gameObject.SetActive(i<VisibleFlyCount);if(i>=VisibleFlyCount)continue;float angle=_clock*(4+i*.5f)+i*2.4f;fly.localPosition=new Vector3(Mathf.Cos(angle)*.60f,.48f+Mathf.Sin(angle*1.7f)*.14f,Mathf.Sin(angle)*.6f);fly.localRotation=Quaternion.Euler(Mathf.Sin(angle*7)*20,-angle*Mathf.Rad2Deg,Mathf.Sin(angle*13)*14);}
            var right=_camera?Vector3.ProjectOnPlane(_camera.transform.right,Vector3.up).normalized:Vector3.right;
            for(int i=0;i<8;i++){float t=i/7f;var point=right*(Mathf.Sin(t*8-_clock*2)*.035f)+Vector3.up*(.55f+t*.52f);_vertices[i*2]=point-right*.025f;_vertices[i*2+1]=point+right*.025f;}_steam.SetVertices(_vertices);
        }
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime);
        private void OnDestroy(){if(_steam)Destroy(_steam);}
    }
}
