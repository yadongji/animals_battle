using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.UI;

namespace ArenaAnimals.Presentation
{
    [DefaultExecutionOrder(-80),DisallowMultipleComponent]
    public sealed class SpectatorController : MonoBehaviour
    {
        public static SpectatorController Instance { get; private set; }
        [Range(0,2)] public float AutoSwitchDelay=.8f;
        public bool ReadSpectatorInput=true;
        public bool IsSpectating { get; private set; }
        public bool IsOverview { get; private set; }
        public AnimalEntity CurrentTarget { get; private set; }
        public float SwitchDelayRemaining=>Mathf.Max(0,_switchRemaining);
        public bool CanSkip=>IsSpectating&&GameEntry.Instance&&GameEntry.Instance.Match.IsSolo&&ArenaWorld.IsAuthoritative;
        private ArenaThirdPersonCamera _camera;
        private bool _waitingForSwitch;
        private float _switchRemaining,_publishRemaining;
        private PointerEventData _pointer;private EventSystem _pointerSystem;
        private readonly System.Collections.Generic.List<RaycastResult> _uiHits=new(32);
        private bool PointerOverUi(Mouse mouse)
        {
            var system=EventSystem.current;if(!system||mouse==null)return false;
            if(_pointerSystem!=system){_pointerSystem=system;_pointer=new PointerEventData(system);}
            _pointer.Reset();_pointer.position=mouse.position.ReadValue();system.RaycastAll(_pointer,_uiHits);bool result=false;for(int i=0;i<_uiHits.Count;i++)if(_uiHits[i].module is UnityEngine.UI.GraphicRaycaster){result=true;break;}_uiHits.Clear();return result;
        }
        private void Awake()
        {
            Instance=this;_camera=Camera.main?Camera.main.GetComponent<ArenaThirdPersonCamera>():null;
            EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnRoundReset);
        }
        private void Update()
        {
            TickSpectator(Time.unscaledDeltaTime);
            if(!IsSpectating||!ReadSpectatorInput||ArenaCameraUiFocus.IsAnyOpen)return;
            var keyboard=Keyboard.current;var mouse=Mouse.current;
            if(keyboard!=null&&keyboard.tKey.isPressed)return;
            bool clicked=mouse!=null&&(mouse.leftButton.wasPressedThisFrame||mouse.rightButton.wasPressedThisFrame);
            bool overUi=clicked&&PointerOverUi(mouse);
            int cycle=keyboard!=null&&keyboard.aKey.wasPressedThisFrame?-1:
                (keyboard!=null&&keyboard.dKey.wasPressedThisFrame)||(!overUi&&mouse!=null&&mouse.leftButton.wasPressedThisFrame)?1:0;
            bool overview=(keyboard!=null&&keyboard.spaceKey.wasPressedThisFrame)||(!overUi&&mouse!=null&&mouse.rightButton.wasPressedThisFrame);
            bool skip=keyboard!=null&&(keyboard.enterKey.wasPressedThisFrame||keyboard.numpadEnterKey.wasPressedThisFrame);
            HandleInput(cycle,overview,skip);
        }
        public void TickSpectator(float dt)
        {
            var world=ArenaWorld.Instance;
            bool shouldObserve=world&&world.InCombat&&world.LocalPlayer&&!world.LocalPlayer.IsAlive&&Survivors(world)>=2;
            if(!shouldObserve){if(IsSpectating)Exit(false);return;}
            if(!IsSpectating)
            {
                IsSpectating=true;IsOverview=false;SelectTarget(NextLive(1),false);world.ClearInputs();
            }
            if(!CurrentTarget||!CurrentTarget.IsAlive)
            {
                if(!_waitingForSwitch){_waitingForSwitch=true;_switchRemaining=AutoSwitchDelay;}
                else _switchRemaining-=Mathf.Max(0,dt);
                if(_switchRemaining<=0)SelectTarget(NextLive(1),IsOverview);
            }
            else {_waitingForSwitch=false;_switchRemaining=0;}
            _publishRemaining-=dt;if(_publishRemaining<=0){_publishRemaining=.1f;Publish();}
        }
        private static int Survivors(ArenaWorld world){int n=0;foreach(var a in world.Animals)if(a&&a.IsAlive)n++;return n;}
        private AnimalEntity NextLive(int direction)
        {
            var actors=ArenaWorld.Instance.Animals;int index=CurrentTarget?actors.IndexOf(CurrentTarget):(direction>0?-1:0);
            for(int i=1;i<=actors.Count;i++){int next=(index+direction*i+actors.Count*2)%actors.Count;var a=actors[next];if(a&&a.IsAlive)return a;}
            return null;
        }
        private void SelectTarget(AnimalEntity actor,bool keepOverview)
        {
            CurrentTarget=actor;IsOverview=keepOverview;_waitingForSwitch=false;_switchRemaining=0;
            if(_camera){_camera.SetSpectateTarget(actor);_camera.SetBenchOverviewMode(IsOverview);}Publish();
        }
        public void HandleInput(int cycle,bool toggleOverview,bool skip)
        {
            if(!IsSpectating||!ArenaWorld.Instance.InCombat)return;
            if(cycle!=0)SelectTarget(NextLive(cycle<0?-1:1),false);
            if(toggleOverview){IsOverview=!IsOverview;if(_camera)_camera.SetBenchOverviewMode(IsOverview);Publish();}
            if(skip&&CanSkip)GameEntry.Instance.Match.TrySkipSpectatorRound();
        }
        public void Publish()=>EventBus.Instance.Publish(new SpectatorSnapshot{Active=IsSpectating,Overview=IsOverview,CanSkip=CanSkip,
            TargetId=CurrentTarget?CurrentTarget.EntityId:0,TargetName=CurrentTarget?CurrentTarget.Definition.display_name:"",Hp=CurrentTarget?CurrentTarget.CurrentHp:0,MaxHp=CurrentTarget?CurrentTarget.MaxHp:0});
        private void Exit(bool restoreLocal)
        {
            IsSpectating=IsOverview=_waitingForSwitch=false;_switchRemaining=0;
            if(_camera){_camera.SetBenchOverviewMode(false);if(restoreLocal)_camera.SetSpectateTarget(null);}
            if(restoreLocal)CurrentTarget=null;Publish();
        }
        private void OnRoundReset(WorldPresentationResetEvent e)=>Exit(true);
        private void OnDestroy(){EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnRoundReset);if(Instance==this)Instance=null;}
    }
}
