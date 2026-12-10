using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.UI;

namespace ArenaAnimals.Presentation
{
    public enum EArenaCameraMode { LowAngleFollow, FreeOrbitThirdPerson }

    [Serializable]
    public sealed class ArenaCameraProfile
    {
        [Range(10, 50)] public float Pitch = 32;
        [Range(1, 20)] public float Distance = 11;
        [Tooltip("Height above the animal's feet, not its Rigidbody centre.")]
        [Range(.3f, 4)] public float LookAtHeight = 1.4f;
        [Range(.5f, 30)] public float FollowSmoothness = 8;
        [Range(30, 90)] public float FOV = 55;
        [Range(0, 3)] public float ForwardLookAhead = .8f;
    }

    /// <summary>Presentation and local camera input only; never moves the physical animal root.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(Camera)), DefaultExecutionOrder(-100)]
    public sealed class ArenaThirdPersonCamera : MonoBehaviour
    {
        [Header("Mode (F1 / F2 during play)")]
        public EArenaCameraMode Mode = EArenaCameraMode.FreeOrbitThirdPerson;
        public ArenaCameraProfile LowAngleFollow = new();
        public ArenaCameraProfile FreeOrbitThirdPerson = new() { Pitch = 25, Distance = 9.5f, ForwardLookAhead = .25f };
        [Header("Target")]
        public bool AutoFindLocalPlayer = true;
        public Transform Target;
        [Range(-180, 180)] public float LowAngleYaw;
        [Header("Orbit input")]
        public bool ReadPlayerCameraInput = true;
        [Range(.01f, .6f)] public float MouseSensitivity = .12f;
        public bool InvertY;
        [Header("Wall / scenery collision (excludes animals and items)")]
        public LayerMask ObstructionMask = (1 << 0) | (1 << 10);
        public bool FadeArenaWallInsteadOfZoom=true;
        private ArenaBoundaryComp _boundary;
        [Range(.15f, .8f)] public float CollisionRadius = .32f;
        [Range(.02f, .4f)] public float CollisionPadding = .12f;
        [Range(1, 25)] public float CollisionRecoverySmoothness = 5;
        [Header("Grab and throw FOV")]
        [Range(0, 12)] public float HoldFovReduction = 5;
        [Range(1, 30)] public float FovSmoothness = 14;
        [Range(0, 5)] public float ThrowFovKick = 1;
        [Range(.05f, .5f)] public float ThrowFovKickDuration = .12f;
        [Header("Wall slam feedback")]
        [Range(0, .5f)] public float WallSlamShakeDuration = .18f;
        [Range(0, .5f)] public float WallSlamShakeAmplitude = .24f;
        [Range(0, .25f)] public float HitShakeAmplitude = .085f;
        [Header("Directional combat hit feedback")]
        [Range(0,.35f)]public float HeavyHitShakeAmplitude=.165f,ItemHitShakeAmplitude=.115f;
        [Range(.02f,.35f)]public float LightHitShakeDuration=.11f,HeavyHitShakeDuration=.16f;
        [Range(30,180)]public float HitShakeFrequency=110;
        [Range(1f,2f)]public float LocalVictimShakeMultiplier=1.35f;
        [Range(0,10f)]public float LocalVictimFovPunchLight=2.8f,LocalVictimFovPunchHeavy=5.2f;
        [Range(.05f,.4f)]public float LocalVictimFovPunchDuration=.16f;
        [HideInInspector] public float WallSlamHitStopDuration = .055f; // Serialized legacy fields; local pause now uses feedback tuning.
        [HideInInspector] public float WallSlamHitStopTimeScale = .1f;
        [Range(0, 30)] public float NearbyImpactDistance = 10;
        [Header("Spectator / bench overview")]
        [Range(1,15)] public float SpectatorTransitionSmoothness=5;
        [Range(20,65)] public float BenchOverviewDistance=34;
        [Range(15,50)] public float BenchOverviewHeight=28;
        [Range(40,80)] public float BenchOverviewFOV=58;
        public bool IsSpectating=>_spectateTarget||_benchOverview;
        public bool IsBenchOverview=>_benchOverview;

        public ArenaCameraProfile ActiveProfile => Mode == EArenaCameraMode.LowAngleFollow ? LowAngleFollow : FreeOrbitThirdPerson;
        public Vector3 PlanarForward => Quaternion.Euler(0, Mode == EArenaCameraMode.LowAngleFollow ? LowAngleYaw : _orbitYaw, 0) * Vector3.forward;
        public bool IsHoldingOpponent => _holding;
        public bool IsShaking => _shakeRemaining > 0;
        public bool IsOccluded { get; private set; }
        public Vector3 LookAnchor { get; private set; }
        public bool GameplayInputAllowed => !_podiumFocus && !IsSpectating && !ArenaCameraUiFocus.IsAnyOpen && IsCombat && !_wheelHeld &&
            (Mode != EArenaCameraMode.FreeOrbitThirdPerson || (WantsLockedCursor(Application.isFocused, IsCombat, false) && Cursor.lockState == CursorLockMode.Locked && !_consumeClick));

        private Camera _camera;
        private Transform _podiumFocus;
        public bool IsPodiumView=>_podiumFocus;
        public void SetPodiumView(Transform focus){_podiumFocus=focus;_skipMouseDelta=true;if(!focus)_snap=true;RefreshCursor();}
        private AnimalEntity _animal;
        private AnimalEntity _spectateTarget;
        private bool _benchOverview;
        private Transform _boundTarget;
        private EArenaCameraMode _previousMode;
        private float _orbitYaw, _collisionDistance, _throwRemaining, _shakeRemaining, _shakeDuration, _shakeAmplitude;
        private float _hurtFovRemaining, _hurtFovKick;
        private Vector3 _focus;
        private Vector2 _shakeAxis=Vector2.one.normalized;
        private bool _snap = true, _holding, _manualUnlock, _wheelHeld, _consumeClick, _skipMouseDelta;
        private CursorLockMode _originalLock;
        private bool _originalVisible;
        private static bool IsCombat => GameEntry.Instance && GameEntry.Instance.Match && GameEntry.Instance.Match.CurrentPhase == EMatchPhase.Combat;

        public static ArenaThirdPersonCamera Ensure(Camera camera)
        {
            if (!camera) return null;
            var controller = camera.GetComponent<ArenaThirdPersonCamera>() ?? camera.gameObject.AddComponent<ArenaThirdPersonCamera>();
            controller.enabled = true;
            return controller;
        }
        private void OnEnable()
        {
            _camera = GetComponent<Camera>(); _camera.orthographic = false;
            _camera.nearClipPlane = Mathf.Min(_camera.nearClipPlane, .1f);
            _originalLock = Cursor.lockState; _originalVisible = Cursor.visible;
            _previousMode = Mode; _orbitYaw = LowAngleYaw; _snap = true;
            EventBus.Instance.Subscribe<CarryWindowEvent>(OnCarryWindow);
            EventBus.Instance.Subscribe<OpponentThrownEvent>(OnOpponentThrown);
            EventBus.Instance.Subscribe<DamageResolvedEvent>(OnDamageResolved);
            EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHitFeedback);
            EventBus.Instance.Subscribe<PaperImpactEvent>(OnPaperImpact);
            EventBus.Instance.Subscribe<CameraUiFocusEvent>(OnUiFocus);
            EventBus.Instance.Subscribe<ArenaControlRequest>(OnReset);
        }
        public bool WantsLockedCursor(bool appFocused, bool combat, bool uiOpen) =>
            !_podiumFocus && !IsSpectating && Mode == EArenaCameraMode.FreeOrbitThirdPerson && appFocused && combat && !uiOpen && !_manualUnlock && !_wheelHeld;

        public void SetSpectateTarget(AnimalEntity target)
        {
            if(_spectateTarget==target)return;
            _spectateTarget=target;_holding=false;_throwRemaining=0;_skipMouseDelta=true;
            if(target)Target=target.transform;
            else if(AutoFindLocalPlayer&&ArenaWorld.Instance&&ArenaWorld.Instance.LocalPlayer)Target=ArenaWorld.Instance.LocalPlayer.transform;
            RefreshCursor();
        }
        public void SetBenchOverviewMode(bool enabled)
        {
            if(_benchOverview==enabled)return;
            _benchOverview=enabled;_holding=false;_skipMouseDelta=true;RefreshCursor();
        }

        public Vector2 MapMovement(Vector2 input)
        {
            if (Mode != EArenaCameraMode.FreeOrbitThirdPerson) return Vector2.ClampMagnitude(input, 1);
            Vector3 direction = Quaternion.Euler(0, _orbitYaw, 0) * new Vector3(input.x, 0, input.y);
            return Vector2.ClampMagnitude(new Vector2(direction.x, direction.z), 1);
        }
        public void ApplyOrbitDelta(Vector2 pixels)
        {
            if (Mode != EArenaCameraMode.FreeOrbitThirdPerson) return;
            _orbitYaw = Mathf.Repeat(_orbitYaw + pixels.x * MouseSensitivity, 360);
            FreeOrbitThirdPerson.Pitch = Mathf.Clamp(FreeOrbitThirdPerson.Pitch + pixels.y * MouseSensitivity * (InvertY ? 1 : -1), 10, 50);
        }
        private void Update()
        {
            _consumeClick = false;
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (ReadPlayerCameraInput && keyboard != null)
            {
                if (keyboard.f1Key.wasPressedThisFrame) Mode = EArenaCameraMode.LowAngleFollow;
                if (keyboard.f2Key.wasPressedThisFrame) Mode = EArenaCameraMode.FreeOrbitThirdPerson;
                if (keyboard.escapeKey.wasPressedThisFrame) _manualUnlock = true;
                _wheelHeld = keyboard.tKey.isPressed;
            }
            else _wheelHeld = false;
            if (Mode != _previousMode)
            {
                _orbitYaw = transform.eulerAngles.y; _manualUnlock = false; _skipMouseDelta = true;
                _previousMode = Mode; _snap = true;
            }
            bool overUi = EventSystem.current && EventSystem.current.IsPointerOverGameObject();
            if (ReadPlayerCameraInput && !IsSpectating && _manualUnlock && Mode == EArenaCameraMode.FreeOrbitThirdPerson && !overUi &&
                !ArenaCameraUiFocus.IsAnyOpen && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                _manualUnlock = false; _consumeClick = true; _skipMouseDelta = true;
            }
            RefreshCursor();
            if (!ReadPlayerCameraInput || !GameplayInputAllowed || Mode != EArenaCameraMode.FreeOrbitThirdPerson || mouse == null) return;
            if (_skipMouseDelta) { _skipMouseDelta = false; return; }
            ApplyOrbitDelta(mouse.delta.ReadValue());
        }
        private void RefreshCursor()
        {
            bool locked = WantsLockedCursor(Application.isFocused, IsCombat, ArenaCameraUiFocus.IsAnyOpen);
            var state = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != state) { Cursor.lockState = state; _skipMouseDelta = true; }
            Cursor.visible = !locked;
        }
        private void OnApplicationFocus(bool focused)
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (!focused) _skipMouseDelta = true;
            RefreshCursor();
        }
        private void BindTarget()
        {
            if(_spectateTarget)Target=_spectateTarget.transform;
            else if (AutoFindLocalPlayer && ArenaWorld.Instance && ArenaWorld.Instance.LocalPlayer) Target = ArenaWorld.Instance.LocalPlayer.transform;
            if (_boundTarget == Target) return;
            _boundTarget = Target; _animal = Target ? Target.GetComponent<AnimalEntity>() : null;
            _holding = _animal && _animal.Carry && _animal.Carry.CarriedOpponent;
            _throwRemaining = 0; if(!IsSpectating)_snap = true;
        }
        private void LateUpdate() => TickCamera(Time.unscaledDeltaTime);
        public void SnapToTarget() { _snap = true; TickCamera(0); }
        private void TickCamera(float dt)
        {
            if(_podiumFocus&&_camera){LookAnchor=_podiumFocus.position;float blend=1-Mathf.Exp(-5*dt);var p=LookAnchor+new Vector3(0,2.1f,-8.5f);transform.position=Vector3.Lerp(transform.position,p,blend);transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(LookAnchor-transform.position),blend);_camera.fieldOfView=Mathf.Lerp(_camera.fieldOfView,44,blend);UpdateWallFade();return;}
            BindTarget();
            if (!Target || !_camera){UpdateWallFade();return;}
            if(_benchOverview){TickBenchOverview(dt);UpdateWallFade();return;}
            var profile = ActiveProfile;
            float pitch = Mathf.Clamp(profile.Pitch, 10, 50);
            float yaw = Mode == EArenaCameraMode.LowAngleFollow ? LowAngleYaw : _orbitYaw;
            LookAnchor = Target.position + Vector3.up * (profile.LookAtHeight - (_animal ? _animal.StandingHeight : 0));
            // Keep the cast origin inside the physical ring, including when the actor hugs its inside face.
            var castAnchor = LookAnchor;
            if (ArenaWorld.Instance)
            {
                float radius = Mathf.Max(1, ArenaWorld.Instance.Radius - CollisionRadius - CollisionPadding - .5f);
                var horizontal = Vector3.ClampMagnitude(new Vector3(castAnchor.x, 0, castAnchor.z), radius);
                castAnchor.x = horizontal.x; castAnchor.z = horizontal.z;
            }
            Vector3 desiredFocus = LookAnchor + Vector3.ProjectOnPlane(Target.forward, Vector3.up).normalized * profile.ForwardLookAhead;
            if (ArenaKoSlowMoController.HasCameraFocus)
                desiredFocus = Vector3.Lerp(desiredFocus, ArenaKoSlowMoController.CameraFocusPoint, ArenaKoSlowMoController.CameraFocusBlend);
            float follow = 1 - Mathf.Exp(-Mathf.Max(.01f, profile.FollowSmoothness) * dt);
            _focus = _snap ? desiredFocus : Vector3.Lerp(_focus, desiredFocus, follow);
            Vector3 ideal = _focus - Quaternion.Euler(pitch, yaw, 0) * Vector3.forward * Mathf.Max(.1f, profile.Distance);
            Vector3 direction = ideal - castAnchor;
            float wantedDistance = direction.magnitude;
            direction /= Mathf.Max(.001f, wantedDistance);
            float allowed = SafeDistance(castAnchor, direction, wantedDistance);
            IsOccluded = allowed < wantedDistance - .01f;
            if (_snap || allowed < _collisionDistance) _collisionDistance = allowed;
            else _collisionDistance = Mathf.Lerp(_collisionDistance, allowed, 1 - Mathf.Exp(-CollisionRecoverySmoothness * dt));
            Vector3 position = castAnchor + direction * Mathf.Min(_collisionDistance, allowed);
            if(IsSpectating&&!_snap)
            {
                position=Vector3.Lerp(transform.position,position,1-Mathf.Exp(-SpectatorTransitionSmoothness*dt));
                var sight=position-castAnchor;
                position=castAnchor+sight.normalized*SafeDistance(castAnchor,sight.normalized,sight.magnitude);
            }
            Quaternion rotation = Quaternion.LookRotation((_focus - position).normalized, Vector3.up);
            _shakeRemaining = Mathf.Max(0, _shakeRemaining - dt);
            if (_shakeRemaining > 0)
            {
                float phase = Time.unscaledTime * HitShakeFrequency;
                float weight = _shakeAmplitude * _shakeRemaining / Mathf.Max(.001f, _shakeDuration);
                Vector2 perpendicular=new(-_shakeAxis.y,_shakeAxis.x);
                var kick=_shakeAxis*Mathf.Sin(phase)+perpendicular*(Mathf.Cos(phase*1.37f)*.3f);
                position += rotation * new Vector3(kick.x,kick.y,0) * weight;
                Vector3 shaken = position - castAnchor;
                float distance = shaken.magnitude;
                position = castAnchor + shaken.normalized * SafeDistance(castAnchor, shaken.normalized, distance);
            }
            transform.SetPositionAndRotation(position, rotation);
            _throwRemaining = Mathf.Max(0, _throwRemaining - dt);
            _hurtFovRemaining = Mathf.Max(0, _hurtFovRemaining - dt);
            float hurtFovOffset = _hurtFovRemaining > 0 ? -_hurtFovKick * (_hurtFovRemaining / Mathf.Max(.01f, LocalVictimFovPunchDuration)) : 0f;
            float fov = profile.FOV - (_holding ? HoldFovReduction : 0) + (_throwRemaining > 0 ? ThrowFovKick * _throwRemaining / Mathf.Max(.01f, ThrowFovKickDuration) : 0) + hurtFovOffset + ArenaKoSlowMoController.CameraFovDelta;
            _camera.fieldOfView = _snap ? fov : Mathf.Lerp(_camera.fieldOfView, fov, 1 - Mathf.Exp(-FovSmoothness * dt));
            _snap = false;
            UpdateWallFade();
        }
        private void UpdateWallFade()
        {
            if(!_boundary)_boundary=ArenaBoundaryComp.Instance;if(!_boundary)return;
            if(FadeArenaWallInsteadOfZoom&&Target)_boundary.UpdateCameraWallFade(transform.position,_focus);
            else _boundary.RestoreCameraWallFade();
        }
        private float SafeDistance(Vector3 origin, Vector3 direction, float distance)
        {
            float result = distance;
            int mask=ObstructionMask.value;if(FadeArenaWallInsteadOfZoom)mask&=~(1<<ArenaBoundaryComp.WallLayer);
            if (Physics.SphereCast(origin, CollisionRadius, direction, out var hit, distance, mask, QueryTriggerInteraction.Ignore))
                result = Mathf.Max(.02f, hit.distance - CollisionPadding);
            // Also protect the actual target sightline if the cast origin was nudged in from the ring.
            Vector3 end = origin + direction * result;
            if (Physics.Linecast(LookAnchor, end, out var lineHit, mask, QueryTriggerInteraction.Ignore))
                result = Mathf.Min(result, Mathf.Max(.02f, Vector3.Distance(origin, lineHit.point) - CollisionRadius - CollisionPadding));
            return result;
        }
        private void TickBenchOverview(float dt)
        {
            var bench=RestBench.Instance;var outward=bench?bench.OutwardDirection:Vector3.back;
            LookAnchor=(bench?bench.transform.position*.16f:Vector3.zero)+Vector3.up*.8f;
            var desired=outward*BenchOverviewDistance+Vector3.up*BenchOverviewHeight;
            float blend=_snap?1:1-Mathf.Exp(-SpectatorTransitionSmoothness*dt);
            var position=Vector3.Lerp(transform.position,desired,blend);
            var delta=position-LookAnchor;float distance=delta.magnitude;
            position=LookAnchor+delta.normalized*SafeDistance(LookAnchor,delta.normalized,distance);
            _focus=Vector3.Lerp(_focus,LookAnchor,blend);
            var rotation=Quaternion.LookRotation((_focus-position).normalized,Vector3.up);
            transform.SetPositionAndRotation(position,Quaternion.Slerp(transform.rotation,rotation,blend));
            _camera.fieldOfView=Mathf.Lerp(_camera.fieldOfView,BenchOverviewFOV,blend);_collisionDistance=Vector3.Distance(position,LookAnchor);
            _snap=false;IsOccluded=false;
        }
        private bool IsLocal(int id) => _animal && _animal.EntityId == id;
        private void OnCarryWindow(CarryWindowEvent data)
        {
            BindTarget(); if (IsLocal(data.HolderId)) _holding = data.Active;
        }
        private void OnOpponentThrown(OpponentThrownEvent data)
        {
            if (!IsLocal(data.ThrowerId)) return;
            _holding = false; _throwRemaining = ThrowFovKickDuration;
        }
        private void OnDamageResolved(DamageResolvedEvent data)
        {
            if (data.HasHitFeedback||data.Damage <= 0) return;
            bool slam = (data.Tags & EDamageTag.WallSlam) != 0;
            bool nearby = Target && (data.Position - Target.position).sqrMagnitude <= NearbyImpactDistance * NearbyImpactDistance;
            if (slam && (IsLocal(data.TargetId) || IsLocal(data.AttackerId) || nearby)) StartShake(WallSlamShakeDuration, WallSlamShakeAmplitude);
            else if (IsLocal(data.TargetId)) StartShake(.08f, HitShakeAmplitude);
        }
        private void OnHitFeedback(HitFeedbackEvent data)
        {
            if(data.Kind==EHitFeedbackKind.None||!data.HasImpact)return;
            BindTarget();
            bool localVictim=IsLocal(data.TargetId);
            bool local=localVictim||IsLocal(data.AttackerId);
            bool nearby=Target&&(data.Position-Target.position).sqrMagnitude<=NearbyImpactDistance*NearbyImpactDistance;
            if(!local&&!nearby)return;
            bool heavy=data.Kind==EHitFeedbackKind.HeavyMelee||data.Kind==EHitFeedbackKind.Weapon||data.Kind==EHitFeedbackKind.BodySlam;
            float amplitude=data.Kind==EHitFeedbackKind.WallSlam?WallSlamShakeAmplitude:heavy?HeavyHitShakeAmplitude:data.Kind==EHitFeedbackKind.Item?ItemHitShakeAmplitude:HitShakeAmplitude;
            float duration=data.Kind==EHitFeedbackKind.WallSlam?WallSlamShakeDuration:heavy?HeavyHitShakeDuration:LightHitShakeDuration;
            if(localVictim)
            {
                amplitude*=LocalVictimShakeMultiplier;
                float punch=data.Kind==EHitFeedbackKind.WallSlam?LocalVictimFovPunchHeavy*1.2f:heavy?LocalVictimFovPunchHeavy:LocalVictimFovPunchLight;
                _hurtFovKick=_hurtFovRemaining>0?Mathf.Max(_hurtFovKick,punch):punch;
                _hurtFovRemaining=LocalVictimFovPunchDuration;
            }
            else if(!local)amplitude*=.35f;
            bool directional=_shakeRemaining<=0||amplitude>=_shakeAmplitude*.8f;StartShake(duration,amplitude);
            if(directional){var axis=new Vector2(Vector3.Dot(data.Direction,transform.right),Vector3.Dot(data.Direction,transform.up)*.5f);_shakeAxis=axis.sqrMagnitude>.01f?axis.normalized:Vector2.right;}
        }
        public void TriggerKoShake(float duration, float amplitude) => StartShake(duration, amplitude);
        private void StartShake(float duration, float amplitude)
        {
            _shakeAmplitude=_shakeRemaining>0?Mathf.Max(_shakeAmplitude,amplitude):amplitude;
            _shakeRemaining = Mathf.Max(_shakeRemaining, duration); _shakeDuration = _shakeRemaining;
        }
        private void OnPaperImpact(PaperImpactEvent data)
        {
            if(IsLocal(data.EntityId)||(Target&&(data.Position-Target.position).sqrMagnitude<=NearbyImpactDistance*NearbyImpactDistance))StartShake(data.Duration,data.Amplitude);
        }
        private void OnUiFocus(CameraUiFocusEvent data) { _skipMouseDelta = true; RefreshCursor(); }
        private void OnReset(ArenaControlRequest data) { _holding = false; _throwRemaining = _shakeRemaining = _hurtFovRemaining = 0; _snap = true; }
        private void OnDisable()
        {
            if(_boundary)_boundary.RestoreCameraWallFade();
            EventBus.Instance.Unsubscribe<CarryWindowEvent>(OnCarryWindow);
            EventBus.Instance.Unsubscribe<OpponentThrownEvent>(OnOpponentThrown);
            EventBus.Instance.Unsubscribe<DamageResolvedEvent>(OnDamageResolved);
            EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHitFeedback);
            EventBus.Instance.Unsubscribe<PaperImpactEvent>(OnPaperImpact);
            EventBus.Instance.Unsubscribe<CameraUiFocusEvent>(OnUiFocus);
            EventBus.Instance.Unsubscribe<ArenaControlRequest>(OnReset);
            Cursor.lockState = _originalLock; Cursor.visible = _originalVisible;
        }
    }
}
