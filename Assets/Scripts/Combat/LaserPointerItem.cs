using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    /// <summary>The host owns the ground point; clients only render its snapshot. No homing projectile or client damage.</summary>
    public sealed class LaserPointerItem:ThrowableItemBase
    {
        public const int ConfigId=2401;
        private LineRenderer _beam;private Transform _dot;private AnimalEntity _proxyHolder;
        private static Material _redDotMaterial;
        private float _lease,_clock,_remainingBattery;private Vector3 _basePoint;
        public bool IsLaserActive{get;private set;}
        public Vector3 LaserPoint{get;private set;}
        public float RemainingBattery=>Mathf.Max(0f,_remainingBattery);
        protected override void OnConfigured()
        {
            _remainingBattery=Mathf.Max(.1f,ArenaAnimals.Config.ChaosPropTuning.Current.LaserMaxDuration);
            _beam=ArenaVisuals.Line("LaserBeam_Pooled",transform,new Color(1,.025f,.06f,.8f),.018f);_beam.positionCount=2;_beam.enabled=false;
            _dot=ArenaVisuals.Primitive("LaserGroundDot_Pooled",PrimitiveType.Sphere,transform,Vector3.zero,new Vector3(.19f,.025f,.19f),Color.red).transform;
            if(!_redDotMaterial){_redDotMaterial=new Material(ArenaAnimals.Presentation.PandaComicTextures.NotesMaterial);_redDotMaterial.SetTexture("_BaseMap",Texture2D.whiteTexture);_redDotMaterial.SetColor("_BaseColor",new Color(1,.02f,.04f));}
            var dotRenderer=_dot.GetComponent<Renderer>();dotRenderer.sharedMaterial=_redDotMaterial;dotRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;dotRenderer.receiveShadows=false;
            _dot.gameObject.SetActive(false);
        }
        public void SetAim(bool held,Vector3 direction)=>SetAim(held,direction,Holder?Holder.transform.position+direction.normalized*6:transform.position);
        public void SetAim(bool held,Vector3 direction,Vector3 groundPoint)
        {
            if(!ArenaWorld.IsAuthoritative||!Holder)return;
            IsLaserActive=held&&_remainingBattery>0f&&Holder.CanAct&&!Holder.CarriedOpponent;_lease=.20f;
            if(!IsLaserActive)return;
            var origin=Vector3.ProjectOnPlane(Holder.transform.position,Vector3.up);
            var flat=Vector3.ProjectOnPlane(groundPoint-origin,Vector3.up);
            if(!float.IsFinite(flat.x)||!float.IsFinite(flat.z))flat=Vector3.ProjectOnPlane(direction,Vector3.up).normalized*6;
            flat=Vector3.ClampMagnitude(flat,12);if(flat.sqrMagnitude<.04f)flat=Holder.transform.forward*.2f;
            _basePoint=origin+flat;_basePoint=Vector3.ClampMagnitude(_basePoint,ArenaWorld.Instance.Radius-.35f);_basePoint.y=.045f;
            LaserPoint=_basePoint;
        }
        internal void ApplyRemote(bool active,Vector3 point,AnimalEntity holder){IsLaserActive=active;LaserPoint=point;_proxyHolder=holder;}
        public static bool TryFindPoint(AnimalEntity cat,float range,out Vector3 point)
        {
            point=Vector3.zero;var world=ArenaWorld.Instance;if(!world)return false;float best=range*range;bool found=false;
            foreach(var item in world.Items)if(item is LaserPointerItem laser&&laser.IsLaserActive&&laser.Holder!=cat)
            {float d=Vector3.ProjectOnPlane(laser.LaserPoint-cat.transform.position,Vector3.up).sqrMagnitude;if(d<=best){best=d;point=laser.LaserPoint;found=true;}}
            return found;
        }
        protected override void Update()
        {
            base.Update();TickLaser(Time.deltaTime);
        }
        internal void TickLaser(float dt)
        {
            _clock+=dt;
            if(ArenaWorld.IsAuthoritative)
            {
                _lease-=dt;
                if(!IsHeld||!Holder||!Holder.CanAct||_lease<=0||_remainingBattery<=0f)IsLaserActive=false;
                if(IsLaserActive)
                {
                    _remainingBattery=Mathf.Max(0f,_remainingBattery-dt);
                    LaserPoint=_basePoint+new Vector3(Mathf.Sin(_clock*9)*.035f,0,Mathf.Cos(_clock*7)*.035f);
                    if(_remainingBattery<=0f)
                    {
                        IsLaserActive=false;
                        if(_beam)_beam.enabled=false;
                        if(_dot)_dot.gameObject.SetActive(false);
                        var owner=Holder;
                        if(owner){owner.ReleaseHeldItem();AnimalEffects.Cue(owner,47,"激光笔没电了!",.75f);}
                        RetireItem();
                        return;
                    }
                }
            }
            if(!_beam||!_dot)return;
            bool lowBattery=ArenaWorld.IsAuthoritative&&_remainingBattery<.8f&&Mathf.Sin(_clock*34f)<0f;
            bool showBeam=IsLaserActive&&!lowBattery;
            _beam.enabled=showBeam;_dot.gameObject.SetActive(showBeam);if(!showBeam)return;
            var holder=ArenaWorld.IsAuthoritative?Holder:_proxyHolder;Vector3 origin=holder?holder.VisualRig.HandAnchor.position:transform.position;
            _beam.SetPosition(0,origin);_beam.SetPosition(1,LaserPoint);_dot.position=LaserPoint;
            _dot.localScale=new Vector3(.19f,.025f,.19f)*(1+Mathf.Sin(_clock*15)*.1f);
        }
        public override void OnDropped(Vector3 position){IsLaserActive=false;base.OnDropped(position);}
    }
}
