using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Combat
{
    [DefaultExecutionOrder(115)]
    public sealed class DurianItem : ThrowableItemBase
    {
        private AnimalEntity _presentationHolder;internal void SetPresentationHolder(AnimalEntity holder)=>_presentationHolder=holder;
        private bool _burst,_remoteHeld;private AnimalEntity _pinned;private float _pinAge;private Transform _visual;private Camera _camera;private Renderer[] _visualRenderers;
        private AnimalEntity _pinPaperOwner;private PaperBillboardVisual _pinPaper;
        private Vector3 _pullStart;private float _pullVisualStart=-100;
        public float PinnedAge=>_pinAge;
        public bool IsPulling=>_pinned&&_pinAge>=Mathf.Min(DurianComedyTuning.Current.HeadUnlockDelay,DurianComedyTuning.Current.MaximumHeadStay);
        public float VisualTopY{get{float top=transform.position.y;for(int i=0;_visualRenderers!=null&&i<_visualRenderers.Length;i++)if(_visualRenderers[i]&&_visualRenderers[i].enabled)top=Mathf.Max(top,_visualRenderers[i].bounds.max.y);return top;}}
        public int RemainingHits{get;private set;}=2;
        public AnimalEntity PinnedTo=>_pinned;
        public Transform VisualRoot=>_visual;
        public float UnlockRemaining=>_pinned?Mathf.Max(0,DurianComedyTuning.Current.HeadUnlockDelay-_pinAge):0;
        public bool HasBurst=>_burst;
        protected override void OnConfigured(){RemainingHits=Mathf.Max(1,Definition.durability);_visual=ComedyPropGeometry.MakeDurian(transform);_visualRenderers=_visual.GetComponentsInChildren<Renderer>(true);_camera=Camera.main;}
        private void OnEnable(){EventBus.Instance.Subscribe<AnimalEliminatedEvent>(OnEliminated);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnPullCue);}
        private void OnDisable(){EventBus.Instance.Unsubscribe<AnimalEliminatedEvent>(OnEliminated);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnPullCue);}
        private void OnPullCue(AnimalAbilityCue cue){if(!ArenaWorld.IsAuthoritative&&_pinned&&cue.Kind==27&&cue.EntityId==_pinned.EntityId){_pullStart=cue.Position;_pullVisualStart=ComedyLabController.PreviewTime;}}
        public bool CanPull(AnimalEntity actor)=>_pinned&&UnlockRemaining<=0&&actor&&actor.IsAlive&&(actor.CanAct||actor==_pinned)&&(actor==_pinned||actor.HeldItem==null)&&!actor.CarriedOpponent;
        public void Pull(AnimalEntity actor){if(!ArenaWorld.IsAuthoritative||!CanPull(actor))return;CompletePull(actor);}
        private void CompletePull(AnimalEntity actor)
        {
            var victim=_pinned;if(!victim||!actor||!actor.IsAlive)return;var point=transform.position;
            if(actor.AnimalConfigId==1004)
            {
                actor.Cat?.CancelBury();OnDropped(actor.transform.position-actor.transform.forward*.65f);
                victim.ComedyProps?.FinishDurianPull(point);
                EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=victim.EntityId,Kind=27,Position=point,Duration=DurianComedyTuning.Current.BandageDuration});return;
            }
            actor.Cat?.CancelBury();if(actor.CarriedOpponent)actor.Carry.DropAll();
            if(actor.HeldItem!=null){var old=actor.ReleaseHeldItem();old.OnDropped(actor.transform.position-actor.transform.forward*.65f);}
            _pulledBy=actor.EntityId;actor.Carry.Equip(this);_pullStart=point;_pullVisualStart=ComedyLabController.PreviewTime;
            victim.ComedyProps?.FinishDurianPull(point);
            EventBus.Instance.Publish(new AnimalAbilityCue{EntityId=victim.EntityId,Kind=27,Position=point,Duration=DurianComedyTuning.Current.BandageDuration});
        }
        private int _pulledBy;
        public override void OnPickedUp(AnimalEntity holder){if(!ArenaWorld.IsAuthoritative||!CanEnterHandSlot(holder))return;if(_pinned)_pinned.ComedyProps?.SetPinnedDurian(null);if(_pulledBy!=holder.EntityId)_pulledBy=0;_pinned=null;_pinAge=0;base.OnPickedUp(holder);Body.useGravity=false;transform.rotation=Quaternion.identity;}
        public override void OnDropped(Vector3 position){if(_pinned)_pinned.ComedyProps?.SetPinnedDurian(null);_pullVisualStart=-100;_pulledBy=0;_pinned=null;_pinAge=0;base.OnDropped(position);Body.useGravity=true;}
        public override void OnThrown(AnimalEntity thrower,Vector3 velocity){if(_burst)return;int pulledBy=_pulledBy;base.OnThrown(thrower,velocity);if(thrower&&thrower.EntityId==pulledBy)_pulledBy=pulledBy;Body.useGravity=true;}
        public override void OnHitEntity(AnimalEntity target,Vector3 point)
        {
            if(_burst||_pinned||!target||!target.IsAlive)return;
            base.OnHitEntity(target,point);if(!Context.WasResolved||Context.IsBlocked)return;
            if(Thrower&&Thrower.EntityId==_pulledBy&&Thrower!=target){EventBus.Instance.Publish(new AnimalComedyMetricEvent{EntityId=Thrower.EntityId,TargetId=target.EntityId,Kind=EComedyMetric.DurianRebound,Value=1});_pulledBy=0;}
            RemainingHits=Mathf.Max(0,RemainingHits-1);
            if(RemainingHits==0){Burst(point);return;}
            if(!target.IsAlive){WasThrown=true;IsFlying=true;return;}
            AttachToHolder(target);Body.useGravity=false;_pinned=target;_pinAge=0;target.ComedyProps?.SetPinnedDurian(this);UpdatePinnedPose();
        }
        private void OnEliminated(AnimalEliminatedEvent cue){if(ArenaWorld.IsAuthoritative&&_pinned&&cue.EntityId==_pinned.EntityId)DropPinned(cue.ArenaPosition+Vector3.up*2);}
        private void DropPinned(Vector3 point)
        {var victim=_pinned;transform.position=point;DropFromAir(Vector3.up*.4f);Body.position=point;if(victim)GrantOwnerImmunity(victim);}
        protected override void Update()
        {
            base.Update();if(!ArenaWorld.IsAuthoritative||!_pinned||_burst)return;_pinAge+=Time.deltaTime;
            if(!_pinned.IsAlive)DropPinned(transform.position);
            else if(_pinAge>=DurianComedyTuning.Current.MaximumHeadStay)CompletePull(_pinned);
        }
        private void LateUpdate()
        {
            if(_pinned)UpdatePinnedPose();
            if(_visual)
            {
                var heldBy=IsHeld?Holder:_remoteHeld?_presentationHolder:null;float scale=DurianComedyTuning.Current.DurianVisualScale*(_pinned?_pinned.VisualRig.TotalVisualScale*DurianComedyTuning.Current.GetHeadPinScale(_pinned.AnimalConfigId):heldBy?heldBy.VisualRig.TotalVisualScale:1);_visual.localScale=Vector3.one*scale;
                _visual.localPosition=heldBy&&!_pinned?Vector3.up*(scale*.79f):IsFlying||_pinned?Vector3.zero:Vector3.up*(scale*.79f-.375f);
                if(heldBy&&!_pinned)_visual.position=heldBy.VisualRig.HandAnchor.position+Vector3.up*(scale*.79f);
                float pullAge=ComedyLabController.PreviewTime-_pullVisualStart;
                if((IsHeld||_remoteHeld)&&!_pinned&&pullAge>=0&&pullAge<.18f){float t=pullAge/.18f;_visual.position=Vector3.Lerp(_pullStart,heldBy?heldBy.VisualRig.HandAnchor.position+Vector3.up*(scale*.79f):transform.position,Mathf.SmoothStep(0,1,t))+Vector3.up*Mathf.Sin(t*Mathf.PI)*.2f;}
            }
        }
        private void UpdatePinnedPose()
        {
            if(!_camera)_camera=Camera.main;
            var right=_camera?Vector3.ProjectOnPlane(_camera.transform.right,Vector3.up).normalized:Vector3.right;
            var forward=_camera?Vector3.ProjectOnPlane(_camera.transform.forward,Vector3.up).normalized:Vector3.forward;
            var offset=DurianComedyTuning.Current.GetHeadPinOffset(_pinned.AnimalConfigId);
            if(_pinPaperOwner!=_pinned){_pinPaperOwner=_pinned;_pinPaper=_pinned.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();}
            var crown=_pinPaper&&_pinPaper.isActiveAndEnabled?_pinPaper.ComedyHeadPosition:_pinned.VisualRig.HeadAnchor.position;
            var tug=IsPulling?Vector3.up*(.035f+Mathf.Sin(ComedyLabController.PreviewTime*55)*.015f):Vector3.zero;
            transform.SetPositionAndRotation(crown+(right*offset.x+Vector3.up*offset.y+forward*offset.z+tug)*_pinned.VisualRig.TotalVisualScale,
                Quaternion.Euler(12,_pinned.transform.eulerAngles.y,32+Mathf.Sin(ComedyLabController.PreviewTime*9)*4));
        }
        // Snapshot-only visual state: never calls pickup/damage or turns client physics back on.
        public void ApplyRemoteState(AnimalEntity pinned,int remaining,float unlockRemaining)
        {if(_pinned!=pinned){if(_pinned)_pinned.ComedyProps?.SetPinnedDurian(null);_pinned=pinned;if(pinned)pinned.ComedyProps?.SetPinnedDurian(this);}RemainingHits=remaining;_pinAge=DurianComedyTuning.Current.HeadUnlockDelay-unlockRemaining;IsFlying=false;}
        public void ApplyRemotePinnedAge(float age)=>_pinAge=Mathf.Max(0,age);
        public void ApplyRemoteMotion(bool held,bool flying){_remoteHeld=held;IsFlying=flying;}
        public void Burst(Vector3 point)
        {
            if(_burst||!ArenaWorld.IsAuthoritative)return;_burst=true;if(_pinned)_pinned.ComedyProps?.SetPinnedDurian(null);_pinned=null;SmellZone.Create(point,Thrower);RetireItem();
        }
        protected override void OnLanded()
        {
            // Supplies and eliminated victims' detached props are natural drops.
            // Only a real player throw should explode merely by touching the floor.
            if(!_burst&&WasThrown&&Thrower)Burst(transform.position);
        }
    }
}
