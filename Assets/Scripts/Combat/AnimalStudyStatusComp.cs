using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed class AnimalStudyStatusComp:MonoBehaviour
    {
        private AnimalEntity _owner;private float _pending;
        public float WeakRemaining{get;private set;}
        public bool IsWeak=>WeakRemaining>0;
        private float _speed=.6f;public float SpeedFactor=>IsWeak?_speed:1;
        public void ApplyWeakness(float speed,float duration){_speed=Mathf.Clamp(speed,.1f,1);WeakRemaining=Mathf.Max(0,duration);}
        public void Initialize(AnimalEntity owner)=>_owner=owner;
        public void QueueAfterRetch(float duration){if(ArenaWorld.IsAuthoritative)_pending=Mathf.Max(.1f,duration);}
        public void ApplyRemote(float remaining)=>WeakRemaining=Mathf.Max(0,remaining);
        public void Tick(float dt)
        {
            WeakRemaining=Mathf.Max(0,WeakRemaining-dt);
            if(_pending<=0||!ArenaWorld.IsAuthoritative)return;_pending-=dt;
            if(_pending<=0&&_owner&&_owner.IsAlive)AnimalEffects.Action(_owner,13);
        }
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        private void OnCue(AnimalAbilityCue cue){if(_owner&&cue.EntityId==_owner.EntityId&&cue.Kind==33)WeakRemaining=cue.Duration;}
        private void LateUpdate(){if(!ArenaWorld.IsAuthoritative)WeakRemaining=Mathf.Max(0,WeakRemaining-Time.unscaledDeltaTime);}
    }
}
