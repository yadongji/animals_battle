using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Combat;
namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(135)]public sealed class CatCombatPresentation:MonoBehaviour
    {
        private AnimalEntity _owner;private Camera _camera;private PaperPalmSwingVFX _swingEffects;private float _age=10,_clock,_printAge=10;
        private readonly LineRenderer[] _claws=new LineRenderer[3],_steam=new LineRenderer[3];
        private readonly LineRenderer[] _speedLines=new LineRenderer[2],_marks=new LineRenderer[2];private float _markAge=10;private LayeredPaperRig _rig;private CatAfterimageTrail _trail;private Vector3 _travel=Vector3.forward;
        public bool WheelsVisible=>false;public bool SkidMarksVisible=>_marks[0]&&_marks[0].enabled;
        public bool AfterimagesVisible=>_trail&&_trail.VisibleLayers>0;
        public int ActiveAfterimageLayers=>_trail?_trail.VisibleLayers:0;
        public bool SpeedLinesVisible=>_speedLines[0]&&_speedLines[0].enabled;
        public CatAfterimageTrail AfterimageTrail=>_trail;
        private readonly Transform[] _dust=new Transform[4];private Transform _prints;
        public bool ClawsVisible=>_claws[0]&&_claws[0].enabled;
        public bool SteamVisible=>_steam[0]&&_steam[0].enabled;
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;_rig=GetComponent<LayeredPaperRig>();_camera=Camera.main;_swingEffects=FindFirstObjectByType<PaperPalmSwingVFX>();if(_claws[0])return;
            _trail=GetComponent<CatAfterimageTrail>();if(!_trail)_trail=gameObject.AddComponent<CatAfterimageTrail>();_trail.Initialize(owner,_rig);
            for(int i=0;i<2;i++){_speedLines[i]=ArenaVisuals.Line("CatHorizontalSpeedLine_"+i,transform,new Color(1,1,1,0f),0f);_speedLines[i].positionCount=2;_speedLines[i].enabled=false;}
            for(int i=0;i<2;i++){_marks[i]=ArenaVisuals.Line("CatBrakeMark_"+i,transform,new Color(.15f,.17f,.18f,.6f),.028f);_marks[i].positionCount=2;_marks[i].enabled=false;}
            for(int i=0;i<3;i++){_claws[i]=ArenaVisuals.Line("CatPalmClaw_"+i,transform,Color.white,.065f);_claws[i].positionCount=16;_claws[i].enabled=false;_steam[i]=ArenaVisuals.Line("CatOverloadSteam_"+i,transform,new Color(.94f,.98f,1,.7f),.035f);_steam[i].positionCount=10;_steam[i].enabled=false;}
            for(int i=0;i<4;i++){_dust[i]=ArenaVisuals.Primitive("CatSkidDust_Pooled_"+i,PrimitiveType.Sphere,transform,Vector3.zero,Vector3.one*.15f,new Color(.93f,.96f,1)).transform;_dust[i].gameObject.SetActive(false);}
            _prints=new GameObject("CatKickTwoPawPrints_Pooled").transform;_prints.SetParent(transform,false);
            for(int side=-1;side<=1;side+=2){ArenaVisuals.Primitive("PawPad",PrimitiveType.Sphere,_prints,new Vector3(side*.15f,0,0),new Vector3(.16f,.18f,.025f),new Color(.85f,.25f,.3f));for(int toe=0;toe<3;toe++)ArenaVisuals.Primitive("ToePad",PrimitiveType.Sphere,_prints,new Vector3(side*.15f+(toe-1)*.07f,.13f,0),new Vector3(.065f,.075f,.02f),new Color(.85f,.25f,.3f));}_prints.gameObject.SetActive(false);
        }
        private void OnEnable(){EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);}
        private void OnDisable(){EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack);EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);}
        private void OnAttack(AnimalAttackEvent e){if(_owner&&e.EntityId==_owner.EntityId&&!e.IsWeapon)_age=0;}
        private void OnCue(AnimalAbilityCue e){if(!_owner||e.EntityId!=_owner.EntityId)return;if(e.Kind==31&&_prints){_prints.position=e.Position;_printAge=0;}if(e.Kind==44||e.Kind==30){_markAge=0;var dir=Vector3.ProjectOnPlane(_owner.PresentationVelocity,Vector3.up).normalized;if(dir.sqrMagnitude<.01f)dir=_owner.transform.forward;var side=Vector3.Cross(Vector3.up,dir);for(int i=0;i<2;i++){var p=_owner.transform.position+side*(i==0?-.18f:.18f);p.y=.015f;_marks[i].SetPosition(0,p);_marks[i].SetPosition(1,p-dir*.8f);}}}
        private void LateUpdate()=>TickPresentation(ComedyLabController.VisualDeltaTime);
        private void TickMotion(float dt)
        {
            float scale=_owner.VisualRig.TotalVisualScale;var right=_camera?_camera.transform.right:Vector3.right;var velocity=Vector3.ProjectOnPlane(_owner.PresentationVelocity,Vector3.up);if(velocity.sqrMagnitude>.04f)_travel=velocity.normalized;else if(_owner.Cat&&_owner.Cat.RunFacing.sqrMagnitude>.1f)_travel=_owner.Cat.RunFacing.normalized;
            bool fast=_rig&&_rig.SprintLegsVisible;_trail?.TickPresentation(dt,fast,_travel);var tune=ArenaAnimals.Config.CatCombatTuning.Current;
            float side=Vector3.Dot(_travel,right)<0?-1:1;for(int i=0;i<2;i++){var line=_speedLines[i];line.enabled=fast;if(!fast)continue;var center=_owner.VisualRig.VisualRoot.position+Vector3.up*(.25f+i*.20f)*scale-_travel*.26f*scale;line.SetPosition(0,center-right*side*.15f*scale);line.SetPosition(1,center-right*side*(.15f+tune.SpeedLineLength)*scale);}
            for(int i=0;i<2;i++){_marks[i].enabled=_markAge<.75f&&_owner.IsAlive;if(_marks[i].enabled)_marks[i].startColor=_marks[i].endColor=new Color(.15f,.17f,.18f,.6f*(1-_markAge/.75f));}
        }
        internal void TickPresentation(float dt)
        {
            if(!_owner||!_claws[0])return;_clock+=dt;_age+=dt;_printAge+=dt;_markAge+=dt;TickMotion(dt);
            Vector3 right=_camera?_camera.transform.right:Vector3.right,up=Vector3.up;var head=_owner.VisualRig.HeadAnchor.position;
            bool claws=_age<.16f&&_owner.IsAlive&&!_swingEffects;var center=Vector3.Lerp(transform.position,head,.55f)+_owner.transform.forward*.65f;
            for(int i=0;i<3;i++)
            {
                var line=_claws[i];line.enabled=claws;
                if(claws){float f=1-_age/.16f;var color=Color.white;color.a=f;line.startColor=line.endColor=color;for(int p=0;p<16;p++){float a=Mathf.Lerp(.15f,2.8f,p/15f)+_age*8;line.SetPosition(p,center+right*(Mathf.Cos(a)*(.36f+i*.07f))+up*(Mathf.Sin(a)*(.48f+i*.06f)));}}
                var steam=_steam[i];steam.enabled=_owner.Cat&&_owner.Cat.IsOverloaded&&_owner.IsAlive;
                if(steam.enabled)for(int p=0;p<10;p++){float f=p/9f;steam.SetPosition(p,head+right*((i-1)*.12f+Mathf.Sin(_clock*10+f*7+i)*.035f)+up*(f*.38f+.02f));}
            }
            for(int i=0;i<4;i++){bool skid=_owner.IsAlive&&!_owner.IsRestingAtChair&&!_owner.IsRestingSpectator&&_owner.Cat&&(_owner.Cat.IsLaserSkidding||_owner.Cat.IsRunSkidding||(_rig&&_rig.SprintLegsVisible));_dust[i].gameObject.SetActive(skid);if(!skid)continue;float f=Mathf.Repeat(_clock/Mathf.Max(.08f,ArenaAnimals.Config.CatCombatTuning.Current.WheelSmokeInterval*4)+i*.25f,1);_dust[i].position=new Vector3(_owner.transform.position.x,.12f,_owner.transform.position.z)-_travel*(.15f+f*.5f)+right*((i%2==0?-1:1)*.2f);_dust[i].localScale=new Vector3(.25f,.14f,.25f)*(1-f)*_owner.VisualRig.TotalVisualScale;}
            bool print=_printAge<.35f;_prints.gameObject.SetActive(print);if(print){if(_camera)_prints.rotation=Quaternion.LookRotation(_camera.transform.forward);_prints.localScale=Vector3.one*(1+_printAge*.8f);}
        }
    }
}
