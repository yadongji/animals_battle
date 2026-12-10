using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;

namespace ArenaAnimals.GameMode
{
    // Scenery and seat ownership only. The physical combatant remains in the round registry for scoring.
    [DisallowMultipleComponent]
    public sealed class RestBench : MonoBehaviour
    {
        public static RestBench Instance { get; private set; }
        [Header("Outside the original arena, independent of the shrinking wall")]
        [Range(-180,180)] public float CornerAngle = 20;
        [Min(2)] public float WallClearance = 3.2f;
        [Range(1.5f,3)] public float SeatSpacing = 2.4f;
        [Range(.6f,2)] public float SeatHeight = 1.25f;
        [Range(25,55)] public float BuiltinSceneryClearArc=35;
        public Transform[] Seats = new Transform[5];
        private readonly AnimalEntity[] _occupants = new AnimalEntity[5];
        private Transform _sign;
        public Vector3 OutwardDirection => Vector3.ProjectOnPlane(transform.position,Vector3.up).normalized;
        public int OccupiedCount { get { int count=0;foreach(var a in _occupants)if(a)count++;return count; } }
        public static RestBench Ensure(float originalRadius)
        {
            var bench=Instance ? Instance : FindFirstObjectByType<RestBench>();
            if(!bench)
            {
                var go=new GameObject("RestBench · 观众休息台");go.layer=ArenaSceneLayers.LayerEnvironment;go.tag=ArenaSceneLayers.TagEnvironment;
                go.transform.SetParent(ArenaSceneLayers.FindOrCreateSceneContainer(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),ArenaSceneLayers.EnvironmentContainer),false);
                bench=go.AddComponent<RestBench>();
            }
            Instance=bench;bench.BuildIfNeeded(originalRadius);return bench;
        }
        private void Awake(){Instance=this;EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnRoundReset);}
        private void OnRoundReset(WorldPresentationResetEvent e)=>System.Array.Clear(_occupants,0,_occupants.Length);
        public void BuildIfNeeded(float radius)
        {
            if(Seats!=null&&Seats.Length==5&&Seats[0])return;
            Seats=new Transform[5];
            var outward=Quaternion.Euler(0,CornerAngle,0)*Vector3.forward;
            transform.SetPositionAndRotation(outward*(radius+WallClearance),Quaternion.LookRotation(-outward,Vector3.up));
            // Reserve a clear audience corner among the greybox's eight generated paper decorations.
            foreach(var prop in FindObjectsByType<ArenaAnimals.Presentation.PaperSceneProp>(FindObjectsSortMode.None))
            {
                if(!prop.name.StartsWith("StorybookProp_",System.StringComparison.Ordinal))continue;
                var p=prop.transform.position;float r=Vector3.ProjectOnPlane(p,Vector3.up).magnitude;
                if(r>radius+5)continue;
                float angle=Mathf.Atan2(p.x,p.z)*Mathf.Rad2Deg;float difference=Mathf.DeltaAngle(CornerAngle,angle);
                if(Mathf.Abs(difference)>=BuiltinSceneryClearArc)continue;
                float clearAngle=CornerAngle+(difference<0?-1:1)*BuiltinSceneryClearArc;
                var radial=Quaternion.Euler(0,clearAngle,0)*Vector3.forward;
                prop.transform.SetPositionAndRotation(radial*r+Vector3.up*p.y,Quaternion.LookRotation(radial,Vector3.up));
            }
            float width=SeatSpacing*4+2.6f;
            Part("看台底座",new Vector3(0,.35f,0),new Vector3(width,.7f,3.4f),new Color(.13f,.23f,.28f));
            Part("木质平台",new Vector3(0,.77f,0),new Vector3(width+.25f,.16f,3.5f),new Color(.67f,.43f,.23f));
            Part("前台阶",new Vector3(0,.23f,2),new Vector3(width,.46f,.65f),new Color(.24f,.38f,.43f));
            Part("长木板凳",new Vector3(0,SeatHeight-.1f,0),new Vector3(width-.5f,.2f,1),new Color(.89f,.65f,.32f));
            Part("靠背",new Vector3(0,SeatHeight+.18f,-.56f),new Vector3(width-.5f,.32f,.14f),new Color(.43f,.28f,.19f));
            for(int i=0;i<5;i++)
            {
                float x=(i-2)*SeatSpacing;
                Part("座位色块_"+i,new Vector3(x,SeatHeight+.015f,.05f),new Vector3(1.65f,.035f,.82f),i==0?new Color(.33f,.86f,.65f):new Color(.88f,.72f,.42f));
                var seat=new GameObject("BenchSeat_"+i).transform;seat.SetParent(transform,false);seat.localPosition=new Vector3(x,SeatHeight,.06f);
                seat.rotation=Quaternion.LookRotation(Vector3.ProjectOnPlane(-seat.position,Vector3.up).normalized,Vector3.up);Seats[i]=seat;
            }
            var sign=new GameObject("吃瓜休息席").AddComponent<TextMesh>();sign.transform.SetParent(transform,false);sign.transform.localPosition=new Vector3(0,3.45f,-.65f);
            _sign=sign.transform;
            sign.anchor=TextAnchor.MiddleCenter;sign.alignment=TextAlignment.Center;sign.font=ArenaAnimals.UI.ArenaHudView.SharedFont;
            sign.GetComponent<Renderer>().sharedMaterial=sign.font.material;sign.fontSize=64;sign.characterSize=.065f;sign.color=new Color(1,.9f,.48f);sign.text="吃 瓜 休 息 席";
        }
        private void Part(string name,Vector3 p,Vector3 scale,Color color)=>ArenaVisuals.Primitive(name,PrimitiveType.Cube,transform,p,scale,color);
        public bool SeatEliminated(AnimalEntity actor)
        {
            if(!actor||actor.IsAlive)return false;
            for(int i=0;i<5;i++)if(_occupants[i]==actor)return true;
            for(int i=0;i<5;i++)if(!_occupants[i]){_occupants[i]=actor;actor.EnterRestSeat(i,Seats[i]);return true;}
            return false;
        }
        private void LateUpdate()
        {
            var camera=Camera.main;if(_sign&&camera)_sign.rotation=camera.transform.rotation;
        }
        private void OnDestroy(){EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnRoundReset);if(Instance==this)Instance=null;}
    }
}
