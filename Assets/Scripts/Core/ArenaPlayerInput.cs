using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ArenaAnimals.Combat;
using ArenaAnimals.GameMode;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Core
{
    public sealed class ArenaPlayerInput : MonoBehaviour
    {
        private Camera _camera;
        private ArenaThirdPersonCamera _controller;
        private readonly Plane _plane = new(Vector3.up, Vector3.zero);
        private void Start() { _camera = Camera.main; if (_camera) _controller = _camera.GetComponent<ArenaThirdPersonCamera>(); }
        private void Update()
        {
            var world = ArenaWorld.Instance;
            var keyboard = Keyboard.current; var mouse = Mouse.current;var pad=Gamepad.current;
            if (!world || !world.LocalPlayer || GameEntry.Instance.NetService == null) return;
            if ((keyboard!=null&&keyboard.rKey.wasPressedThisFrame)) EventBus.Instance.Publish(new ArenaControlRequest { Restart = true });
            // T 键现由 EmoteWheelView 统一处理（轻按默认嘲讽 / 按住 5 向轮盘，含休息台观战）
            if (!ArenaAnimals.UI.EmoteWheelView.Instance && (keyboard!=null&&keyboard.tKey.wasPressedThisFrame))
                GameEntry.Instance.NetService.RequestEmote(5001);
            // Spectator input is consumed locally by SpectatorController. T and R remain available on the bench.
            if(!world.LocalPlayer.IsAlive)return;
            bool overUi = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            bool allowed = !_controller || !_controller.enabled || _controller.GameplayInputAllowed;
            Vector2 move = new(((keyboard!=null&&keyboard.dKey.isPressed) ? 1 : 0) - ((keyboard!=null&&keyboard.aKey.isPressed) ? 1 : 0),
                ((keyboard!=null&&keyboard.wKey.isPressed) ? 1 : 0) - ((keyboard!=null&&keyboard.sKey.isPressed) ? 1 : 0));
            Vector3 aim = world.LocalPlayer.transform.forward;
            bool freeOrbit = _controller && _controller.enabled && _controller.Mode == EArenaCameraMode.FreeOrbitThirdPerson;
            if (freeOrbit) aim = _controller.PlanarForward;
            else if (_camera && mouse != null)
            {
                var ray = _camera.ScreenPointToRay(mouse.position.ReadValue());
                if (_plane.Raycast(ray, out var enter)) aim = ray.GetPoint(enter) - world.LocalPlayer.transform.position;
            }

            if (pad != null && pad.leftStick.ReadValue().sqrMagnitude > move.sqrMagnitude) move = pad.leftStick.ReadValue();
            if (_controller && _controller.enabled) move = _controller.MapMovement(move);
            Vector3 aimPoint=world.LocalPlayer.transform.position+aim.normalized*6;bool hasPoint=false;
            if(_camera&&((world.LocalPlayer.ComedyProps&&world.LocalPlayer.ComedyProps.IsHoldingLaser)||(world.LocalPlayer.ActiveProp&&world.LocalPlayer.ActiveProp.ItemId==2504)))
            {var laserRay=freeOrbit?_camera.ViewportPointToRay(new Vector3(.5f,.5f,0)): _camera.ScreenPointToRay(mouse!=null?mouse.position.ReadValue():new Vector2(Screen.width*.5f,Screen.height*.5f));if(_plane.Raycast(laserRay,out float pointDistance)&&pointDistance<100){aimPoint=laserRay.GetPoint(pointDistance);hasPoint=true;}}
            var command = new PlayerInputCommand {
                UseActivePropPressed=allowed&&!overUi&&((keyboard!=null&&keyboard.qKey.wasPressedThisFrame)||(pad!=null&&pad.leftShoulder.wasPressedThisFrame)),
                AttackHeld=allowed&&!overUi&&((keyboard!=null&&keyboard.jKey.isPressed)||(mouse!=null&&mouse.leftButton.isPressed)||(pad!=null&&pad.buttonWest.isPressed)),HasAimPoint=hasPoint,AimWorldPoint=aimPoint,
                EntityId = world.LocalPlayer.EntityId, MoveAxis = allowed ? move : Vector2.zero, AimDirection = Vector3.ProjectOnPlane(aim, Vector3.up),
                InteractPressed=allowed&&!overUi&&((keyboard!=null&&keyboard.eKey.wasPressedThisFrame)||(pad!=null&&pad.buttonNorth.wasPressedThisFrame)),
                AttackPressed = allowed && !overUi && ((keyboard!=null&&keyboard.jKey.wasPressedThisFrame) || (mouse != null && mouse.leftButton.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame)),
                InteractOrThrowPressed = allowed && !overUi && ((mouse != null && mouse.rightButton.wasPressedThisFrame) || (pad != null && pad.rightShoulder.wasPressedThisFrame)),
                InteractOrThrowHeld = allowed && !overUi && ((mouse != null && mouse.rightButton.isPressed) || (pad != null && pad.rightShoulder.isPressed)),
                InteractOrThrowReleased = allowed && !overUi && ((mouse != null && mouse.rightButton.wasReleasedThisFrame) || (pad != null && pad.rightShoulder.wasReleasedThisFrame)),
                DodgeOrBlockPressed = allowed && ((keyboard!=null&&keyboard.spaceKey.wasPressedThisFrame) || (keyboard!=null&&keyboard.leftShiftKey.wasPressedThisFrame) || (pad != null && pad.buttonSouth.wasPressedThisFrame))
            };
            // A stationary lab exhibit keeps its sideways ball visible while the camera orbits.
            if(ComedyLabController.IsActive&&world.LocalPlayer.Beetle&&command.MoveAxis.sqrMagnitude<.01f&&!command.AttackPressed&&!command.InteractOrThrowHeld&&!command.InteractOrThrowPressed)
                command.AimDirection=world.LocalPlayer.transform.forward;
            GameEntry.Instance.NetService.SendInputToHost(command);
        }
    }
}

