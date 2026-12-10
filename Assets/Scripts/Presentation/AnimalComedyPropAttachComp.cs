using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;
namespace ArenaAnimals.Presentation
{
    public enum EPawPose { Idle,HeldItem,Opponent,HeadHug,PullingDurian,Hidden }
    [ExecuteAlways,DefaultExecutionOrder(120)]public sealed class AnimalComedyPropAttachComp:MonoBehaviour
    {
        private ArenaAnimals.Combat.AnimalEntity _owner;private Transform _frame;private float _remaining,_shake;private PaperBillboardVisual _paper;
        public float BrokenChairRemaining=>Mathf.Max(0,_remaining);
        public Transform BrokenChairFrame=>_frame;
        private Transform _bump,_hugPaws,_hugLeft,_hugRight;private readonly Transform[] _stars=new Transform[3];
        private Transform _rodRoot;private readonly Transform[] _rods=new Transform[4];private readonly Vector3[] _rodVelocity=new Vector3[4];private float _rodAge=.4f;
        public bool BrokenChairDebrisActive=>_rodRoot&&_rodRoot.gameObject.activeSelf;
        public Transform CartoonBump=>_bump;
        [Range(1001,1005)]public int PreviewAnimalId=1001;
        public Vector3 IdlePawOffset=new(.46f,.38f,-.08f);
        [Range(0,45)]public float IdleSwingAngle=22;
        public EPawPose PawPose{get;private set;}
        private DurianItem _pinnedDurian;private Transform _pullVisual;private float _finishUntil,_bandageRemaining;private Vector3 _finishPoint;
        private Transform _bandage;private bool _subscribed;private int _pawAnimalId;private float _idleSwing;
        public float BandageRemaining=>_bandageRemaining;
        public Transform ForeheadBandage=>_bandage;
        public bool IsPullingDurian=>(_pinnedDurian&&_pinnedDurian.IsPulling)||ComedyLabController.PreviewTime<_finishUntil;
        public void SetPinnedDurian(DurianItem item){if(_pinnedDurian)_pullVisual=_pinnedDurian.VisualRoot;_pinnedDurian=item;if(item)_pullVisual=item.VisualRoot;}
        public void FinishDurianPull(Vector3 point){_finishPoint=point;_finishUntil=ComedyLabController.PreviewTime+.18f;SetBandageRemaining(ArenaAnimals.Config.DurianComedyTuning.Current.BandageDuration);}
        public void SetBandageRemaining(float duration){_bandageRemaining=Mathf.Max(0,duration);if(_bandage)_bandage.gameObject.SetActive(_bandageRemaining>0);}
        public void InitializePreview(PaperBillboardVisual paper,int animalId)
        {
            _paper=paper;PreviewAnimalId=animalId;EnsureCarryPaws(paper.transform,animalId);TickIdlePaws();
        }
        [Header("Carry paws (visual only)")]
        [Range(.5f,1.5f)]public float CarryPawScale=1;
        public Vector3 DurianGripOffset=new(.44f,-.72f,-.10f);
        public Vector3 OverheadGripOffset=new(.43f,-.12f,-.06f);
        private Transform _carryPaws,_carryLeft,_carryRight;
        private ThrowableItemBase _remoteHeld,_gripItem;
        private AnimalEntity _remoteOpponent;
        private PaperWeaponOrbit _gripOrbit;
        private DurianItem _gripDurian;
        public Transform CarryHoldPaws=>_carryPaws;
        public Transform CarryPawLeft=>_carryLeft;
        public Transform CarryPawRight=>_carryRight;
        private Renderer[] _carryRenderers,_hugRenderers;
        private Transform _hugPalmLeft,_hugPalmRight;private bool _layeredHands;
        public Vector3 LeftPawWorldPosition=>PawPose==EPawPose.HeadHug&&_hugPalmLeft?_hugPalmLeft.position:_carryLeft?_carryLeft.position:transform.position;
        public Vector3 RightPawWorldPosition=>PawPose==EPawPose.HeadHug&&_hugPalmRight?_hugPalmRight.position:_carryRight?_carryRight.position:transform.position;
        public void SetLayeredPaws(bool layered)
        {
            if(_layeredHands==layered)return;_layeredHands=layered;
            if(_carryRenderers!=null)foreach(var r in _carryRenderers)if(r)r.enabled=!layered;
            if(_hugRenderers!=null)foreach(var r in _hugRenderers)if(r)r.enabled=!layered;
        }
        public void SetRemoteHeldItem(ThrowableItemBase item)=>_remoteHeld=item;
        internal BasketballWeapon HeldBasketball=>_owner&&_owner.HeldItem is BasketballWeapon ball?ball:_remoteHeld as BasketballWeapon;
        public bool IsHoldingLaser=>(_owner&&_owner.HeldItem is LaserPointerItem)||_remoteHeld is LaserPointerItem;
        public void SetRemoteCarriedOpponent(AnimalEntity opponent)=>_remoteOpponent=opponent;
        public void Initialize(ArenaAnimals.Combat.AnimalEntity owner)
        {
            _owner=owner;_frame=ComedyPropGeometry.MakeBrokenChair(owner.transform);_frame.gameObject.SetActive(false);
            _bump=ComedyPropGeometry.MakeCartoonBump(owner.transform);_bump.gameObject.SetActive(false);for(int i=0;i<_stars.Length;i++)_stars[i]=_bump.Find("BumpStar_"+i);
            _hugPaws=ComedyPropGeometry.MakeHeadHugPaws(owner.transform,owner?owner.AnimalConfigId:1001);_hugPaws.gameObject.SetActive(false);
            _hugLeft=_hugPaws.Find("HugPawLeft");_hugRight=_hugPaws.Find("HugPawRight");
            _hugPalmLeft=_hugLeft.Find("Paw");_hugPalmRight=_hugRight.Find("Paw");_hugRenderers=_hugPaws.GetComponentsInChildren<Renderer>(true);
            _rodRoot=new GameObject("BrokenChairFlyingRods_VisualOnly").transform;_rodRoot.SetParent(owner.transform,false);for(int i=0;i<4;i++)_rods[i]=ComedyPropGeometry.MakeBrokenChairRod(_rodRoot,i);_rodRoot.gameObject.SetActive(false);
            // ModelSwapper still owns its initial cleanup. Warm visual-only hands after that pass.
        }
        private void EnsureCarryPaws(Transform parent,int animalId)
        {
            if(!_carryPaws){_carryPaws=parent.Find("CarryHoldPaws");if(_carryPaws)_pawAnimalId=animalId;}
            if(_carryPaws&&_pawAnimalId!=animalId){if(Application.isPlaying)Destroy(_carryPaws.gameObject);else DestroyImmediate(_carryPaws.gameObject);_carryPaws=null;}
            if(!_carryPaws){_carryPaws=ComedyPropGeometry.MakeCarryHoldPaws(parent,animalId);_pawAnimalId=animalId;}
            _carryLeft=_carryPaws.Find("CarryPawLeft");_carryRight=_carryPaws.Find("CarryPawRight");
            _carryRenderers=_carryPaws.GetComponentsInChildren<Renderer>(true);if(_layeredHands)foreach(var r in _carryRenderers)r.enabled=false;
        }
        private void OnEnable(){if(!Application.isPlaying)return;_subscribed=true;EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);}
        private void OnDisable(){if(!_subscribed)return;_subscribed=false;EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);}
        private void OnCue(AnimalAbilityCue cue){if(!_owner||cue.EntityId!=_owner.EntityId)return;if(cue.Kind==22)SetBrokenChairRemaining(cue.Duration);if(cue.Kind==27)FinishDurianPull(cue.Position);}
        private void OnHit(HitFeedbackEvent cue){if(_owner&&cue.TargetId==_owner.EntityId)_shake=.3f;}
        public void SetBrokenChairRemaining(float duration)
        {
            bool start=_remaining<=0&&duration>0;_remaining=Mathf.Clamp(duration,0,ArenaAnimals.Config.DurianComedyTuning.Current.BrokenChairDuration);
            if(_frame)_frame.gameObject.SetActive(_remaining>0);if(_bump)_bump.gameObject.SetActive(_remaining>0);if(_hugPaws)_hugPaws.gameObject.SetActive(_remaining>0);
            if(_remaining>0)PoseBump(ComedyLabController.PreviewTime);
            if(start&&_rodRoot)
            {
                if(!_paper&&_owner.VisualRig)_paper=_owner.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
                _rodAge=0;_rodRoot.position=_paper?_paper.ComedyShoulderPosition:_owner.transform.position+Vector3.up*.5f;_rodRoot.rotation=_paper?_paper.FacingRoot.rotation:_owner.transform.rotation;_rodRoot.gameObject.SetActive(true);
                for(int i=0;i<4;i++){float side=i%2==0?-1:1;_rods[i].localPosition=new Vector3(side*.25f,0,(i/2-.5f)*.22f);_rods[i].localRotation=Quaternion.Euler(0,0,side*40);_rods[i].localScale=new Vector3(.055f,.25f,.055f);_rodVelocity[i]=new Vector3(side*(2.3f+i*.25f),1.5f+i*.25f,(i/2-.5f)*1.2f);}
            }
            if(_remaining<=0){if(_rodRoot)_rodRoot.gameObject.SetActive(false);TickCarryPaws();RefreshChairFace();}
        }
        private void RefreshChairFace(){if(_paper&&_paper.FaceLayer)_paper.FaceLayer.SetExpression(_paper.FaceExpressions,_paper.CurrentFaceExpression,_paper.CurrentBodyTint,_paper.CurrentFlash,_paper.HitFlashColor);}
        public void TickPresentation(float dt)
        {
            if(_bandageRemaining>0){_bandageRemaining=Mathf.Max(0,_bandageRemaining-dt);if(_bandage)_bandage.gameObject.SetActive(_bandageRemaining>0);}
            bool expired=_remaining>0&&_remaining-dt<=0;_remaining=Mathf.Max(0,_remaining-dt);_shake=Mathf.Max(0,_shake-dt);
            if(expired){_frame.gameObject.SetActive(false);_bump.gameObject.SetActive(false);if(_hugPaws)_hugPaws.gameObject.SetActive(false);RefreshChairFace();}
            if(_rodRoot&&_rodRoot.gameObject.activeSelf){_rodAge+=dt;if(_rodAge>=.36f)_rodRoot.gameObject.SetActive(false);else for(int i=0;i<4;i++){_rodVelocity[i]+=Vector3.down*(9*dt);_rods[i].localPosition+=_rodVelocity[i]*dt;_rods[i].localRotation*=Quaternion.Euler(0,0,(i%2==0?-1:1)*920*dt);float shrink=1-Mathf.Clamp01((_rodAge-.20f)/.16f);_rods[i].localScale=new Vector3(.055f,.25f,.055f)*shrink;}}
            TickCarryPaws();
            if(_bandage&&_bandageRemaining>0&&_paper){var plasterFacing=_paper.FacingRoot.rotation;_bandage.position=_paper.ComedyHeadPosition+plasterFacing*new Vector3(.11f,-.10f,-.09f)*_owner.VisualRig.TotalVisualScale;_bandage.rotation=plasterFacing*Quaternion.Euler(0,0,-22);_bandage.localScale=Vector3.one;}
            if(!_frame||_remaining<=0)return;
            if(!_paper)_paper=_owner.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();var visual=_owner.VisualRig.VisualRoot;float crushed=_paper?_paper.ComedyPropVerticalScale:1;
            float clock=ComedyLabController.PreviewTime;var neck=_paper?_paper.ComedyShoulderPosition:visual.TransformPoint(Vector3.up*.95f);
            var facing=_paper&&_paper.FacingRoot?_paper.FacingRoot.rotation:_owner.transform.rotation;
            ComedyPropGeometry.FitBrokenChair(_frame,neck,facing,_owner.VisualRig.TotalVisualScale,crushed,clock,_shake);
            var headPos=(_paper?_paper.ComedyHeadPosition:_owner.VisualRig.HeadAnchor.position)+Vector3.up*.03f;
            _bump.position=headPos;_bump.rotation=facing;PoseBump(clock);
            if(_hugPaws)
            {
                _hugPaws.position=headPos;_hugPaws.rotation=facing;_hugPaws.localScale=new Vector3(_owner.VisualRig.TotalVisualScale,_owner.VisualRig.TotalVisualScale*Mathf.Max(.45f,crushed),_owner.VisualRig.TotalVisualScale);
                float tremble=Mathf.Sin(clock*32f)*6f;
                if(_hugLeft)_hugLeft.localRotation=Quaternion.Euler(0,0,-26f+tremble);
                if(_hugRight)_hugRight.localRotation=Quaternion.Euler(0,0,26f-tremble);
            }
        }
        private void PoseBump(float clock)
        {
            if(!_bump||!_owner)return;
            float total=ArenaAnimals.Config.DurianComedyTuning.Current.BrokenChairDuration,elapsed=total-_remaining;
            _bump.localScale=ComedyPropGeometry.BumpScale(elapsed,total)*_owner.VisualRig.TotalVisualScale;
            for(int i=0;i<_stars.Length;i++)ComedyPropGeometry.PoseBumpStar(_stars[i],i,clock,elapsed);
        }
        private void TickCarryPaws()
        {
            if(!_owner)return;
            if(!_paper&&_owner.VisualRig)_paper=_owner.VisualRig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>();
            if(!_carryPaws)EnsureCarryPaws(_owner.VisualRig.VisualRoot,_owner.AnimalConfigId);
            if(!_bandage){_bandage=ComedyPropGeometry.MakeForeheadBandage(_owner.VisualRig.VisualRoot);_bandage.gameObject.SetActive(_bandageRemaining>0);}
            var item=_owner.HeldItem as ThrowableItemBase;if(!item)item=_remoteHeld;
            var opponent=_owner.CarriedOpponent?_owner.CarriedOpponent:_remoteOpponent;
            bool hidden=!_owner.IsAlive||(_owner.Panda&&_owner.Panda.IsRolling)||(_paper&&_paper.IsPandaRollVisual);
            bool waistBall=_owner.AnimalConfigId==1005&&item is BasketballWeapon&&!opponent;
            PawPose=hidden?EPawPose.Hidden:IsPullingDurian?EPawPose.PullingDurian:_remaining>0?EPawPose.HeadHug:opponent?EPawPose.Opponent:item&&!waistBall?EPawPose.HeldItem:EPawPose.Idle;
            bool visible=PawPose!=EPawPose.Hidden&&PawPose!=EPawPose.HeadHug;
            if(_hugPaws)_hugPaws.gameObject.SetActive(PawPose==EPawPose.HeadHug);
            if(_carryPaws.gameObject.activeSelf!=visible)_carryPaws.gameObject.SetActive(visible);
            if(!visible)return;
            if(PawPose==EPawPose.Idle){TickIdlePaws();return;}
            if(item!=_gripItem){_gripItem=item;_gripOrbit=item?item.GetComponent<PaperWeaponOrbit>():null;_gripDurian=item as DurianItem;}
            Vector3 left,right;Quaternion facing;
            float size=_owner.VisualRig.TotalVisualScale;
            if(PawPose==EPawPose.PullingDurian)
            {
                var anchor=_pinnedDurian?_pinnedDurian.VisualRoot:_pullVisual;facing=_paper?_paper.FacingRoot.rotation:_owner.transform.rotation;
                var centre=anchor?anchor.position:_finishPoint;
                float tug=Mathf.Sin(ComedyLabController.PreviewTime*55)*.018f;
                left=centre+facing*new Vector3(-.24f,-.10f+tug,-.12f)*size;right=centre+facing*new Vector3(.24f,-.10f-tug,-.12f)*size;
            }
            else if(opponent)
            {
                facing=_paper&&_paper.FacingRoot?_paper.FacingRoot.rotation:_owner.transform.rotation;
                Vector3 centre=_owner.VisualRig.HandAnchor.position;
                left=centre+facing*new Vector3(-OverheadGripOffset.x,OverheadGripOffset.y,OverheadGripOffset.z)*size;
                right=centre+facing*OverheadGripOffset*size;
            }
            else if(_gripOrbit&&_gripOrbit.VisualRoot)
            {left=_gripOrbit.GripPosition(-1);right=_gripOrbit.GripPosition(1);facing=_gripOrbit.GripRotation;}
            else
            {
                var anchor=_gripDurian&&_gripDurian.VisualRoot?_gripDurian.VisualRoot:item.transform;
                facing=anchor.rotation;left=anchor.TransformPoint(new Vector3(-DurianGripOffset.x,DurianGripOffset.y,DurianGripOffset.z));right=anchor.TransformPoint(DurianGripOffset);
            }
            _carryPaws.localScale=Vector3.one*CarryPawScale;
            _carryLeft.SetPositionAndRotation(left,facing*Quaternion.Euler(0,0,-14));
            _carryRight.SetPositionAndRotation(right,facing*Quaternion.Euler(0,0,14));
        }
        private void TickIdlePaws()
        {
            if(!_paper||!_paper.PoseRoot||!_carryPaws)return;
            if(!_carryPaws.gameObject.activeSelf)_carryPaws.gameObject.SetActive(true);
            float clock=Application.isPlaying?_paper.WalkPhase:0;var velocity=_owner?_owner.PresentationVelocity:Vector3.zero;
            float desired=velocity.x*velocity.x+velocity.z*velocity.z>.09f?Mathf.Sin(clock*.5f)*IdleSwingAngle:0;
            _idleSwing=Application.isPlaying?Mathf.Lerp(_idleSwing,desired,1-Mathf.Exp(-18*ComedyLabController.VisualDeltaTime)):0;float swing=_idleSwing;
            var frame=_paper.PoseRoot;float x=_paper.Width*IdlePawOffset.x,y=_paper.Height*IdlePawOffset.y;
            _carryLeft.SetPositionAndRotation(frame.TransformPoint(new Vector3(-x,y,IdlePawOffset.z)),frame.rotation*Quaternion.Euler(swing,0,-12));
            _carryRight.SetPositionAndRotation(frame.TransformPoint(new Vector3(x,y,IdlePawOffset.z)),frame.rotation*Quaternion.Euler(-swing,0,12));
            _carryPaws.localScale=Vector3.one*CarryPawScale;PawPose=EPawPose.Idle;
        }
        private void LateUpdate()
        {
            if(Application.isPlaying){TickPresentation(ComedyLabController.VisualDeltaTime);return;}
            if(!_paper)_paper=GetComponent<PaperBillboardVisual>();
            if(_paper&&_paper.PoseRoot){if(!_carryPaws||_pawAnimalId!=PreviewAnimalId)EnsureCarryPaws(_paper.transform,PreviewAnimalId);TickIdlePaws();}
        }
    }
}
