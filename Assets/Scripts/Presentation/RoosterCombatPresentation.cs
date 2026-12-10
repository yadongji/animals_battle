using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(150)]
    public sealed class RoosterCombatPresentation:MonoBehaviour
    {
        private AnimalEntity _owner;private CatAfterimageTrail _trail;private float _goldRemaining;
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        private void OnCue(AnimalAbilityCue cue){if(_owner&&cue.EntityId==_owner.EntityId&&cue.Kind==47&&cue.Text=="超级铁山靠！")_goldRemaining=cue.Duration;}
        internal CatAfterimageTrail Trail=>_trail;
        internal void Initialize(AnimalEntity owner)
        {
            _owner=owner;var rig=owner.VisualRig.PaperVisual.GetComponent<LayeredPaperRig>();
            _trail=gameObject.AddComponent<CatAfterimageTrail>();_trail.Initialize(owner,rig);
        }
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime);
        internal void TickPresentation(float dt)
        {
            if(!_owner||!_trail||!_owner.Seagull)return;
            _goldRemaining=Mathf.Max(0,_goldRemaining-dt);_trail.TrailTint=_goldRemaining>0?new Color(1,.78f,.18f):Color.white;
            var velocity=Vector3.ProjectOnPlane(_owner.PresentationVelocity,Vector3.up);
            var direction=velocity.sqrMagnitude>.01f?velocity.normalized:_owner.Seagull.IsIronShoulderDashing?transform.forward:-transform.right;
            _trail.TickPresentation(dt,_owner.Seagull.IsRoosterKicking||_owner.Seagull.IsIronShoulderDashing,direction);
        }
    }
}
