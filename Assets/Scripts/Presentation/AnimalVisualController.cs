using System;
using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;

namespace ArenaAnimals.Presentation
{
    [Serializable]
    public sealed class AnimalAnimatorMapping
    {
        public string MoveSpeed = "MoveSpeed";
        public string AttackTrigger = "Attack";
        public string HitTrigger = "Hit";
        public string SleepBool = "IsSleeping";
        public string CrushedBool = "IsCrushed";
        [Tooltip("可留空。状态名建议填写完整路径，如 Base Layer.Walk。")]
        public string IdleState = "", MoveState = "", AttackState = "", HitState = "", SleepState = "", CrushedState = "", ThrownState = "";
        [Min(0)] public int Layer;
        public bool NormalizeMoveSpeed = true;
        [Min(0)] public float MoveDamping = .08f;
        [Min(0)] public float CrossFade = .1f;
    }

    [DisallowMultipleComponent]
    public sealed class AnimalVisualController : MonoBehaviour
    {
        public AnimalAnimatorMapping AnimatorMapping = new();
        [Header("Procedural comedy / visual transforms only")]
        public bool EnableProceduralMotion = true;
        public bool MoveBounce = true, SleepPose = true, CrushPose = true, HitJelly = true, AttackLean = true;
        [Min(0)] public float MoveThreshold = .2f;
        [Min(0)] public float BounceHeight = .055f;
        public float BounceFrequency = 9f, MoveSwayDegrees = 5f;
        public float PoseSmoothness = 12f;
        public float SleepRollDegrees = 90f, BreathAmplitude = .025f, BreathFrequency = 1.5f;
        public float CrushedYScale = .35f, CrushedXZScale = 1.2f;
        public float HitDuration = .32f, HitSquash = .25f;
        public float AttackDuration = .22f, AttackLeanDegrees = 12f;
        public Animator CachedAnimator => _animator;
        public float VisualSpeed { get; private set; }
        public bool HasPendingHit => _hitRemaining > 0;
        private AnimalEntity _owner;
        private PaperBillboardVisual _paper;
        private AnimalVisualRig _rig;
        private Animator _animator;
        private RuntimeAnimatorController _controller;
        private bool _driveAnimator, _attackPending, _hitPending;
        private bool _bindingsDirty;
        private readonly Dictionary<int, AnimatorControllerParameterType> _parameters = new();
        private Bounds _restBounds = new(Vector3.up * .8f, new Vector3(.8f, 1.6f, .8f));
        private Quaternion _rotation = Quaternion.identity;
        private Vector3 _poseScale = Vector3.one;
        private float _hitRemaining, _attackRemaining, _phase;
        private int _speed, _attack, _hit, _sleep, _crushed;
        private int _idleState, _moveState, _attackState, _hitState, _sleepState, _crushedState, _thrownState, _lastState;
        private void OnEnable()
        {
            _owner = GetComponent<AnimalEntity>(); _rig = GetComponent<AnimalVisualRig>();
            EventBus.Instance.Subscribe<AnimalAttackEvent>(OnAttack);
            EventBus.Instance.Subscribe<DamageResolvedEvent>(OnDamage);
        }
        public void BindOwner(AnimalEntity owner) { _owner = owner; _rig = GetComponent<AnimalVisualRig>(); }
        public void BindModel(Animator animator, Bounds restBounds, bool driveAnimator)
        {
            _animator = animator; _restBounds = restBounds; _driveAnimator = driveAnimator;
            if (!_rig) _rig = GetComponent<AnimalVisualRig>();
            _paper = _rig && _rig.VisualRoot ? _rig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>(true) : null;
            ResetPose(); CacheBindings();
        }
        public void RefreshAnimatorBindings() => CacheBindings();
        private void OnValidate() => _bindingsDirty = true;
        private static int Hash(string value) => string.IsNullOrWhiteSpace(value) ? 0 : Animator.StringToHash(value);
        private void CacheBindings()
        {
            _bindingsDirty = false;
            _parameters.Clear(); _lastState = 0; _controller = _animator ? _animator.runtimeAnimatorController : null;
            if (_animator)
            {
                _animator.applyRootMotion = false; _animator.logWarnings = false;
                if (_controller) foreach (var parameter in _animator.parameters) _parameters[parameter.nameHash] = parameter.type;
            }
            var map = AnimatorMapping ??= new AnimalAnimatorMapping();
            _speed = Hash(map.MoveSpeed); _attack = Hash(map.AttackTrigger); _hit = Hash(map.HitTrigger);
            _sleep = Hash(map.SleepBool); _crushed = Hash(map.CrushedBool);
            _idleState = Hash(map.IdleState); _moveState = Hash(map.MoveState); _attackState = Hash(map.AttackState);
            _hitState = Hash(map.HitState); _sleepState = Hash(map.SleepState); _crushedState = Hash(map.CrushedState); _thrownState = Hash(map.ThrownState);
        }
        private bool HasParameter(int id, AnimatorControllerParameterType type) => id != 0 && _parameters.TryGetValue(id, out var actual) && actual == type;
        private bool CanDrive => _driveAnimator && _animator && _controller && _animator.isActiveAndEnabled && _animator.isInitialized &&
            AnimatorMapping.Layer >= 0 && AnimatorMapping.Layer < _animator.layerCount;
        private void OnAttack(AnimalAttackEvent data)
        {
            if (!_owner || data.EntityId != _owner.EntityId) return;
            _attackRemaining = Mathf.Max(.01f, AttackDuration); _attackPending = true;
        }
        private void OnDamage(DamageResolvedEvent data)
        {
            if (!_owner || data.TargetId != _owner.EntityId || (data.Damage <= 0 && (data.Tags & EDamageTag.WallSlam) == 0)) return;
            _hitRemaining = Mathf.Max(.01f, HitDuration); _hitPending = true;
        }
        private void LateUpdate()
        {
            if (!Application.isPlaying || !_rig || !_rig.VisualRoot) return;
            if(!_paper)_paper=_rig.VisualRoot.GetComponentInChildren<PaperBillboardVisual>(true);
            if (_paper && _paper.isActiveAndEnabled) { _rig.ResetVisualPose(); return; }
            if(_owner&&(_owner.IsRestingSpectator||_owner.RestChair))
            {
                VisualSpeed=0;_phase+=Time.unscaledDeltaTime;
                UpdateAnimator(Time.unscaledDeltaTime,false,false,false);
                _rotation=Quaternion.Euler(-8,0,Mathf.Sin(_phase*4)*3);_poseScale=new Vector3(1.04f,.8f,1);ApplyPose(0);return;
            }
            if (_bindingsDirty || (_animator && _animator.runtimeAnimatorController != _controller)) CacheBindings();
            float dt = Time.deltaTime;
            _hitRemaining = Mathf.Max(0, _hitRemaining - dt); _attackRemaining = Mathf.Max(0, _attackRemaining - dt);
            bool sleeping = _owner && _owner.HasStatus(EAnimalStatus.Sleep);
            bool crushed = _owner && _owner.HasStatus(EAnimalStatus.Crushed);
            bool thrown = _owner && _owner.HasStatus(EAnimalStatus.Thrown);
            var velocity = _owner && _owner.Body && !_owner.IsCarried ? _owner.Body.linearVelocity : Vector3.zero;
            VisualSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            UpdateAnimator(dt, sleeping, crushed, thrown);
            if (!EnableProceduralMotion) { _rig.ResetVisualPose(); _poseScale = Vector3.one; _rotation = Quaternion.identity; return; }
            float hop = 0, pitch = 0, roll = 0;
            Vector3 desiredScale = Vector3.one;
            _phase += dt * BounceFrequency;
            if (crushed && CrushPose)
                desiredScale = new Vector3(Mathf.Max(.05f, CrushedXZScale), Mathf.Max(.05f, CrushedYScale), Mathf.Max(.05f, CrushedXZScale));
            else if (sleeping && SleepPose)
            {
                roll = SleepRollDegrees;
                float breathing = 1f + Mathf.Sin(Time.time * BreathFrequency) * BreathAmplitude;
                desiredScale = new Vector3(breathing, 1f + (breathing - 1f) * .5f, breathing);
            }
            else
            {
                if (MoveBounce && !thrown && VisualSpeed > MoveThreshold)
                {
                    float weight = Mathf.Clamp01(VisualSpeed / 3f);
                    hop = Mathf.Abs(Mathf.Sin(_phase)) * BounceHeight * weight;
                    roll = Mathf.Sin(_phase * .5f) * MoveSwayDegrees * weight;
                }
                if (AttackLean && _attackRemaining > 0) pitch = Mathf.Sin((_attackRemaining / Mathf.Max(.01f, AttackDuration)) * Mathf.PI) * AttackLeanDegrees;
                if (HitJelly && _hitRemaining > 0)
                {
                    float progress = 1f - _hitRemaining / Mathf.Max(.01f, HitDuration);
                    float y = Mathf.Max(.15f, 1f - Mathf.Cos(progress * Mathf.PI * 3f) * HitSquash * Mathf.Exp(-4f * progress));
                    desiredScale = new Vector3(1f / Mathf.Sqrt(y), y, 1f / Mathf.Sqrt(y));
                }
            }
            float blend = 1f - Mathf.Exp(-Mathf.Max(.01f, PoseSmoothness) * dt);
            _rotation = Quaternion.Slerp(_rotation, Quaternion.Euler(pitch, 0, roll), blend);
            _poseScale = crushed && CrushPose ? desiredScale : Vector3.Lerp(_poseScale, desiredScale, blend);
            ApplyPose(hop);
        }
        private void ApplyPose(float hop)
        {
            var scale = _poseScale * _rig.TotalVisualScale;
            Vector3 center = _restBounds.center;
            var position = _rig.RestVisualPosition + center * _rig.TotalVisualScale - _rotation * Vector3.Scale(center, scale);
            float minimumY = float.PositiveInfinity;
            for (int i = 0; i < 8; i++)
            {
                var point = center + Vector3.Scale(_restBounds.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                minimumY = Mathf.Min(minimumY, (position + _rotation * Vector3.Scale(point, scale)).y);
            }
            position.y += _rig.RestVisualPosition.y + _restBounds.min.y * _rig.TotalVisualScale + hop - minimumY;
            _rig.VisualRoot.localPosition = position; _rig.VisualRoot.localRotation = _rotation; _rig.VisualRoot.localScale = scale;
        }
        private void UpdateAnimator(float dt, bool sleeping, bool crushed, bool thrown)
        {
            if (!CanDrive) { _attackPending = _hitPending = false; return; }
            float speed = AnimatorMapping.NormalizeMoveSpeed && _owner ? Mathf.Clamp01(VisualSpeed / Mathf.Max(.1f, _owner.MoveSpeed)) : VisualSpeed;
            if (HasParameter(_speed, AnimatorControllerParameterType.Float)) _animator.SetFloat(_speed, speed, AnimatorMapping.MoveDamping, dt);
            if (HasParameter(_sleep, AnimatorControllerParameterType.Bool)) _animator.SetBool(_sleep, sleeping);
            if (HasParameter(_crushed, AnimatorControllerParameterType.Bool)) _animator.SetBool(_crushed, crushed);
            if (_hitPending)
            {
                if (HasParameter(_hit, AnimatorControllerParameterType.Trigger)) _animator.SetTrigger(_hit); else TryState(_hitState, true);
                _hitPending = false;
            }
            if (_attackPending)
            {
                if (HasParameter(_attack, AnimatorControllerParameterType.Trigger)) _animator.SetTrigger(_attack); else TryState(_attackState, true);
                _attackPending = false;
            }
            if (_hitRemaining > 0 || _attackRemaining > 0) return;
            TryState(crushed ? _crushedState : sleeping ? _sleepState : thrown ? _thrownState : VisualSpeed > MoveThreshold ? _moveState : _idleState, false);
        }
        private void TryState(int hash, bool force)
        {
            if (hash == 0 || (!force && hash == _lastState) || !_animator.HasState(AnimatorMapping.Layer, hash)) return;
            _animator.CrossFade(hash, Mathf.Max(0, AnimatorMapping.CrossFade), AnimatorMapping.Layer); _lastState = hash;
        }
        public void ResetPose()
        {
            _rotation = Quaternion.identity; _poseScale = Vector3.one; _hitRemaining = _attackRemaining = 0;
            _attackPending = _hitPending = false;
            if (_rig) _rig.ResetVisualPose();
        }
        private void OnDisable()
        {
            EventBus.Instance.Unsubscribe<AnimalAttackEvent>(OnAttack);
            EventBus.Instance.Unsubscribe<DamageResolvedEvent>(OnDamage);
            ResetPose();
        }
    }
}
