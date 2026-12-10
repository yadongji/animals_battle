using UnityEngine;
using ArenaAnimals.Combat;

namespace ArenaAnimals.Presentation
{
    /// <summary>
    /// 可编辑 Unity 原生 Animation 桥接器（用于 1004 画师版耄耋等带有 CustomAnimatorController 的角色）：
    /// - 直接在 LayeredPaperRig 根节点上挂载标准 Unity Animator（关闭自动 Update，由 LayeredPaperRig.TickRig 手动按 VisualDeltaTime 推进）；
    /// - 正常待机 / 跑步 / 攻击 / 受击由你在 Unity Animation 窗口（Ctrl+6）里可自由拖拽编辑的 .anim 关键帧驱动；
    /// - 特殊喜剧状态（折凳拍平 / 碰碰车 / 埋猫砂 / 飞踹 / 举起 / 休息球 / 领奖台冻结）自动让位给程序喜剧层，零冲突！
    /// - 全程 0 B GC，且完美响应 KO 慢放与顿帧。
    /// </summary>
    public sealed class ArtistPaperAnimatorBridge
    {
        private static readonly int HashSpeed = Animator.StringToHash("Speed");
        private static readonly int HashAttack = Animator.StringToHash("Attack");
        private static readonly int HashHit = Animator.StringToHash("Hit");

        private Animator _animator;
        private RuntimeAnimatorController _boundController;
        private float _lastAttackAge = 999f;
        private bool _wasHurt;
        private bool _wasActive;

        public bool HasController => _animator && _boundController;

        public void Configure(Transform rigRoot, RuntimeAnimatorController controller)
        {
            _boundController = controller;
            if (!rigRoot) return;
            _animator = rigRoot.GetComponent<Animator>();
            if (!controller)
            {
                if (_animator) _animator.enabled = false;
                return;
            }
            if (!_animator) _animator = rigRoot.gameObject.AddComponent<Animator>();
            _animator.runtimeAnimatorController = controller;
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // Drive manually inside LayeredPaperRig.TickRig so we never fight LateUpdate or KO slow-motion.
            _animator.enabled = false;
            _animator.Rebind();
            _animator.Update(0f);
            _lastAttackAge = 999f;
            _wasHurt = false;
            _wasActive = false;
        }

        public bool ShouldDrivePose(PaperBillboardVisual source, AnimalEntity owner)
        {
            if (!HasController || !Application.isPlaying || !source) return false;
            if (source.IsChairLaydown || source.IsPancakePresentation || source.IsCatRestBallVisible) return false;
            if (!owner) return true;
            if (owner.IsCarried || owner.CarriedOpponent || owner.IsRestingAtChair || owner.IsRestingSpectator) return false;
            if (owner.HasStatus(EAnimalStatus.Crushed) || owner.HasStatus(EAnimalStatus.Sleep) || owner.HasStatus(EAnimalStatus.Thrown)) return false;
            if (owner.ActiveProp && owner.ActiveProp.Batch2 && owner.ActiveProp.Batch2.CarRemaining > 0f) return false;
            if (owner.Cat && (owner.Cat.IsBurying || owner.Cat.IsKicking || owner.Cat.IsOverloaded)) return false;
            return true;
        }

        public bool TryEvaluate(float dt, float speed, PaperBillboardVisual source, AnimalEntity owner)
        {
            if (!ShouldDrivePose(source, owner))
            {
                _wasActive = false;
                return false;
            }
            if (!_wasActive)
            {
                _wasActive = true;
                _animator.Rebind();
                _animator.Update(0f);
            }

            float normSpeed = owner ? Mathf.Clamp01(speed / Mathf.Max(0.1f, owner.MoveSpeed)) : 0f;
            _animator.SetFloat(HashSpeed, normSpeed);

            float attackAge = source.EmptyAttackPoseAge;
            if (attackAge < 0.14f && _lastAttackAge >= 0.14f)
            {
                _animator.ResetTrigger(HashHit);
                _animator.SetTrigger(HashAttack);
            }
            _lastAttackAge = attackAge;

            bool hurtNow = source.IsHurtFaceActive;
            if (hurtNow && !_wasHurt)
            {
                _animator.SetTrigger(HashHit);
            }
            _wasHurt = hurtNow;

            _animator.Update(Mathf.Max(0f, dt));
            return true;
        }
    }
}
