using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed class TopplingBookTower:MonoBehaviour
    {
        public int Hits{get;private set;}
        public bool IsFallen{get;private set;}
        public float FallAge{get;private set;}
        public Vector3 FallDirection{get;private set;}=Vector3.forward;
        public bool IsCleared=>IsFallen&&FallAge>=StudyDeskTuning.Current.TowerLifetime;
        private Transform _visual;private BoxCollider _collider;private readonly DamageContext _hit=new();
        private readonly Transform[] _books=new Transform[7];private readonly Vector3[] _bookRest=new Vector3[7];
        public void Build(int index)
        {
            var t=StudyDeskTuning.Current;_visual=new GameObject("TopplingBooks_Visual").transform;_visual.SetParent(transform,false);
            for(int i=0;i<7;i++){var colour=i%3==0?new Color(.72f,.16f,.25f):i%3==1?new Color(.15f,.45f,.66f):new Color(.95f,.62f,.19f);var b=ArenaVisuals.Primitive("FiveThreeBook",PrimitiveType.Cube,_visual,new Vector3((i%2)*.12f,(i+.5f)*t.TowerHeight/7,0),new Vector3(2.5f,t.TowerHeight/7*.92f,1.65f),colour);_books[i]=b.transform;_bookRest[i]=b.transform.localPosition;ArenaVisuals.Primitive("WhitePages",PrimitiveType.Cube,b.transform,new Vector3(0,0,-.03f),new Vector3(.93f,.72f,1.02f),new Color(1,.96f,.82f));}
            var title=new GameObject("BookCover53").AddComponent<TextMesh>();title.transform.SetParent(_visual,false);title.transform.localPosition=new Vector3(-.7f,t.TowerHeight*.45f,-.86f);title.text="53";title.characterSize=.22f;title.fontSize=80;title.color=new Color(1,.86f,.25f);
            _collider=gameObject.AddComponent<BoxCollider>();_collider.center=Vector3.up*t.TowerHeight*.5f;_collider.size=new Vector3(2.5f,t.TowerHeight,1.65f);ResetTower();
        }
        public void ResetTower(){Hits=0;IsFallen=false;FallAge=0;FallDirection=Vector3.forward;if(_visual){_visual.gameObject.SetActive(true);_visual.localRotation=Quaternion.identity;_visual.localScale=Vector3.one;}for(int i=0;i<_books.Length;i++)if(_books[i]){_books[i].localPosition=_bookRest[i];_books[i].localRotation=Quaternion.identity;}if(_collider)_collider.enabled=ArenaWorld.IsAuthoritative;}
        public void ReceiveHit(AnimalEntity attacker,Vector3 direction)
        {
            if(!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance.InCombat||IsFallen)return;Hits++;
            if(Hits<StudyDeskTuning.Current.TowerHits)return;
            IsFallen=true;FallAge=0;FallDirection=Vector3.ProjectOnPlane(direction,Vector3.up).normalized;if(FallDirection.sqrMagnitude<.1f)FallDirection=Vector3.forward;
            if(_collider)_collider.enabled=false;var t=StudyDeskTuning.Current;
            foreach(var target in ArenaWorld.Instance.Animals)
            {
                if(!target||!target.IsAlive)continue;var offset=target.transform.position-transform.position;float along=Vector3.Dot(offset,FallDirection);var side=Vector3.ProjectOnPlane(offset-FallDirection*along,Vector3.up);
                if(along<-.5f||along>t.TowerHeight+target.CollisionRadius||side.sqrMagnitude>Mathf.Pow(t.TowerWidth*.5f+target.CollisionRadius,2))continue;
                _hit.Reset(attacker,target,0,0,EDamageTag.Physical,FallDirection,0);_hit.ActionId=12;_hit.CanBeBlocked=false;_hit.FeedbackKind=EHitFeedbackKind.None;DamagePipeline.Resolve(_hit);
            }
        }
        public void ApplyRemote(int hits,float age,Vector3 direction){Hits=hits;IsFallen=age>=0;FallAge=Mathf.Max(0,age);FallDirection=direction;if(_collider)_collider.enabled=false;}
        public void TickPresentation(float dt)
        {
            if(!_visual||!IsFallen)return;FallAge+=dt;var t=StudyDeskTuning.Current;if(FallAge>=t.TowerLifetime){_visual.gameObject.SetActive(false);return;}
            var axis=Vector3.Cross(Vector3.up,FallDirection);_visual.rotation=Quaternion.AngleAxis(Mathf.SmoothStep(0,90,FallAge/Mathf.Max(.05f,t.TowerFallDuration)),axis);
            float vanish=Mathf.Clamp01((t.TowerLifetime-FallAge)/1.5f);_visual.localScale=new Vector3(1,1,1)*vanish;
            float scatter=1-vanish;for(int i=0;i<_books.Length;i++){_books[i].localPosition=_bookRest[i]+new Vector3((i%2==0?-1:1)*scatter*.9f,0,Mathf.Sin(i*2.3f)*scatter*.8f);_books[i].localRotation=Quaternion.Euler(0,scatter*(i%2==0?-22:22),scatter*(i-3)*4);}
        }
        private void Update(){if(ArenaWorld.Instance&&(ArenaWorld.Instance.InCombat||!ArenaWorld.IsAuthoritative))TickPresentation(ArenaAnimals.Presentation.ComedyLabController.VisualDeltaTime);}
    }
}
