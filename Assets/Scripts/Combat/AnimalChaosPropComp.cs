using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Combat
{
    /// <summary>Authoritative lifetime; clients render head suction. Legacy drag APIs are inert for wrap and wire compatibility.</summary>
    [DefaultExecutionOrder(140)]public sealed class AnimalChaosPropComp:MonoBehaviour
    {
        private AnimalEntity _owner;private Transform _head;private PlungerHeadSpringVisual _spring;
        public float FaceRemaining{get;private set;}public float DragRemaining=>0;
        public int DragSourceId=>0;public bool IsDragged=>false;
        public Transform HeadProp=>_head;public PlungerHeadSpringVisual HeadSpring=>_spring;
        public float SpeedFactor=>FaceRemaining>0?ChaosPropTuning.Current.FaceMoveMultiplier:1;
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;_head=ChaosPropGeometry.MakeHeadPlunger(owner.VisualRig.HeadAttachMount,"PlungerFace_VisualOnly");
            _spring=_head.gameObject.AddComponent<PlungerHeadSpringVisual>();_spring.Initialize();_head.gameObject.SetActive(false);
        }
        internal void BeforeHpApplied(DamageContext ctx){if(ctx.ItemConfigId==2403&&ctx.WasResolved&&!ctx.IsBlocked)AttachFace();}
        public void AttachFace()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.IsAlive)return;FaceRemaining=ChaosPropTuning.Current.FaceDuration;_spring?.ResetSpring();
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=_owner.EntityId,Kind=41,Position=_owner.VisualRig.HeadAttachMount.position,Duration=FaceRemaining});
        }
        public void BeginDrag(AnimalEntity source){if(source&&source!=_owner)AttachFace();}
        public void CancelDrag(){}
        internal void ResetState(){FaceRemaining=0;_spring?.ResetSpring();TickPresentation();}
        internal void TickState(float dt){FaceRemaining=Mathf.Max(0,FaceRemaining-dt);}
        public bool PhysicsDrag()=>false;
        public void ApplyRemote(float face,float drag,int sourceId){bool first=FaceRemaining<=0;FaceRemaining=Mathf.Max(0,face);if(first&&FaceRemaining>0)_spring?.ResetSpring();}
        private void Update(){if(_owner)TickState(Time.deltaTime);}
        private void LateUpdate()=>TickPresentation();
        internal void TickPresentation()
        {
            if(!_owner||!_head)return;bool visible=FaceRemaining>0;_head.gameObject.SetActive(visible);if(!visible)return;
            var mount=_owner.VisualRig.HeadAttachMount;if(_head.parent!=mount)_head.SetParent(mount,false);
            _head.localPosition=Vector3.zero;_head.localRotation=Quaternion.identity;_head.localScale=Vector3.one*.8f;
            _spring.TickSpring(ComedyLabController.VisualDeltaTime,_owner.PresentationVelocity);
        }
    }
}
