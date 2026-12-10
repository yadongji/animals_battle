using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// 本地玩家专属受击屏幕反馈：
    /// 1. 屏幕边缘鲜红受击暗角（按伤害轻重/撞墙动态缩放强度，平滑衰减）；
    /// 2. 屏幕中央环形方向受击箭头（清晰指向打你的敌人方位，哪怕被背后偷袭）；
    /// 3. 低血量（&lt;=30% HP）轻微红色危险呼吸脉动。
    /// </summary>
    public sealed class LocalPlayerHurtFeedbackView : MonoBehaviour
    {
        [Header("受击红屏配置")]
        [Range(0.15f, 0.9f)] public float LightFlashAlpha = 0.42f;
        [Range(0.25f, 1f)] public float HeavyFlashAlpha = 0.72f;
        [Range(0.15f, 0.8f)] public float FlashDecayDuration = 0.36f;
        [Range(0.25f, 1.0f)] public float DirectionDuration = 0.55f;
        [Range(110f, 320f)] public float DirectionRadius = 185f;
        [Range(0.1f, 0.5f)] public float LowHpThreshold = 0.30f;

        public float CurrentVignetteAlpha => _vignette ? _vignette.color.a : 0f;
        public int HurtFlashCount { get; private set; }

        private RawImage _vignette;
        private RawImage _dirArrow;
        private RectTransform _dirPivot;
        private Texture2D _vignetteTex;
        private Texture2D _arrowTex;

        private float _flashAlpha;
        private float _dirAlpha;
        private Vector3 _lastHitSourceWorld;
        private bool _hasHitSource;
        private bool _lowHpActive;

        public void Initialize()
        {
            var hudRoot = UIManager.Instance.GetLayerRoot(EUILayer.HUD);
            var container = new GameObject("LocalHurtFeedback", typeof(RectTransform));
            var root = (RectTransform)container.transform;
            root.SetParent(hudRoot, false);
            root.SetAsFirstSibling(); // 置于 HUD 底层，不遮挡左上血条与按钮文字
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = Vector2.zero;
            root.offsetMax = Vector2.zero;

            _vignetteTex = BuildVignetteTexture(128);
            var vigGo = new GameObject("HurtVignette", typeof(RectTransform), typeof(RawImage));
            var vigRt = (RectTransform)vigGo.transform;
            vigRt.SetParent(root, false);
            vigRt.anchorMin = Vector2.zero;
            vigRt.anchorMax = Vector2.one;
            vigRt.offsetMin = Vector2.zero;
            vigRt.offsetMax = Vector2.zero;
            _vignette = vigGo.GetComponent<RawImage>();
            _vignette.texture = _vignetteTex;
            _vignette.color = new Color(0.95f, 0.08f, 0.08f, 0f);
            _vignette.raycastTarget = false;

            _arrowTex = BuildChevronTexture(96, 48);
            var pivotGo = new GameObject("HurtDirectionPivot", typeof(RectTransform));
            _dirPivot = (RectTransform)pivotGo.transform;
            _dirPivot.SetParent(root, false);
            _dirPivot.anchorMin = _dirPivot.anchorMax = new Vector2(0.5f, 0.5f);
            _dirPivot.sizeDelta = Vector2.zero;

            var arrowGo = new GameObject("HurtDirectionArrow", typeof(RectTransform), typeof(RawImage));
            var arrowRt = (RectTransform)arrowGo.transform;
            arrowRt.SetParent(_dirPivot, false);
            arrowRt.anchorMin = arrowRt.anchorMax = new Vector2(0.5f, 0.5f);
            arrowRt.sizeDelta = new Vector2(110f, 46f);
            arrowRt.anchoredPosition = new Vector2(0f, DirectionRadius);
            _dirArrow = arrowGo.GetComponent<RawImage>();
            _dirArrow.texture = _arrowTex;
            _dirArrow.color = new Color(1f, 0.16f, 0.12f, 0f);
            _dirArrow.raycastTarget = false;

            var bus = EventBus.Instance;
            bus.Subscribe<HitFeedbackEvent>(OnHitFeedback);
            bus.Subscribe<DamageResolvedEvent>(OnDamageResolved);
            bus.Subscribe<HudSnapshot>(OnHudSnapshot);
            bus.Subscribe<WorldPresentationResetEvent>(OnReset);
        }

        private void OnHitFeedback(HitFeedbackEvent hit)
        {
            var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
            if (!local || hit.TargetId != local.EntityId) return;
            if (hit.Damage <= 0.01f && !hit.HasImpact) return;

            bool heavy = hit.Kind == EHitFeedbackKind.WallSlam
                         || hit.Kind == EHitFeedbackKind.BodySlam
                         || hit.Kind == EHitFeedbackKind.HeavyMelee
                         || hit.Kind == EHitFeedbackKind.Weapon
                         || hit.Damage >= 20f;

            float peak = heavy ? HeavyFlashAlpha : LightFlashAlpha;
            if (hit.Kind == EHitFeedbackKind.WallSlam) peak = Mathf.Min(0.85f, HeavyFlashAlpha + 0.12f);
            _flashAlpha = Mathf.Max(_flashAlpha, peak);
            HurtFlashCount++;

            Vector3 source = hit.AttackerPosition.sqrMagnitude > 0.01f
                ? hit.AttackerPosition
                : (hit.Direction.sqrMagnitude > 0.01f
                    ? local.transform.position - hit.Direction.normalized * 3f
                    : hit.Position);
            _lastHitSourceWorld = source;
            _hasHitSource = true;
            _dirAlpha = heavy ? 0.95f : 0.78f;
        }

        private void OnDamageResolved(DamageResolvedEvent dmg)
        {
            if (dmg.HasHitFeedback || dmg.Damage <= 0.01f) return;
            var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
            if (!local || dmg.TargetId != local.EntityId) return;
            _flashAlpha = Mathf.Max(_flashAlpha, dmg.Damage >= 20f ? HeavyFlashAlpha : LightFlashAlpha);
            HurtFlashCount++;
            _lastHitSourceWorld = dmg.Position;
            _hasHitSource = true;
            _dirAlpha = 0.8f;
        }

        private void OnHudSnapshot(HudSnapshot hud)
        {
            var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
            bool alive = local && local.IsAlive && hud.Hp > 0f && hud.MaxHp > 0f;
            _lowHpActive = alive && (hud.Hp / hud.MaxHp) <= LowHpThreshold;
        }

        private void OnReset(WorldPresentationResetEvent _)
        {
            _flashAlpha = 0f;
            _dirAlpha = 0f;
            _hasHitSource = false;
            _lowHpActive = false;
            if (_vignette) _vignette.color = new Color(0.95f, 0.08f, 0.08f, 0f);
            if (_dirArrow) _dirArrow.color = new Color(1f, 0.16f, 0.12f, 0f);
        }

        private void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            if (_flashAlpha > 0f)
                _flashAlpha = Mathf.Max(0f, _flashAlpha - dt * (HeavyFlashAlpha / Mathf.Max(0.08f, FlashDecayDuration)));

            float pulse = _lowHpActive ? (0.09f + 0.10f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.5f))) : 0f;
            if (_vignette)
            {
                var c = _vignette.color;
                c.a = Mathf.Clamp01(Mathf.Max(_flashAlpha, pulse));
                _vignette.color = c;
            }

            if (_dirAlpha > 0f)
            {
                _dirAlpha = Mathf.Max(0f, _dirAlpha - dt / Mathf.Max(0.1f, DirectionDuration));
                UpdateDirectionArrow();
            }
            else if (_dirArrow && _dirArrow.color.a > 0f)
            {
                var c = _dirArrow.color;
                c.a = 0f;
                _dirArrow.color = c;
            }
        }

        private void UpdateDirectionArrow()
        {
            if (!_dirArrow || !_dirPivot) return;
            var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
            var cam = Camera.main;
            if (!_hasHitSource || !local || !cam)
            {
                var hidden = _dirArrow.color;
                hidden.a = 0f;
                _dirArrow.color = hidden;
                return;
            }

            Vector3 toSource = Vector3.ProjectOnPlane(_lastHitSourceWorld - local.transform.position, Vector3.up);
            if (toSource.sqrMagnitude < 0.0001f) toSource = -cam.transform.forward;
            toSource.Normalize();

            Vector3 camFwd = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up).normalized;
            Vector3 camRight = Vector3.ProjectOnPlane(cam.transform.right, Vector3.up).normalized;
            float x = Vector3.Dot(toSource, camRight);
            float y = Vector3.Dot(toSource, camFwd);
            // 0度指向屏幕正上方（前方），顺时针/逆时针映射为 UI Z 旋转角
            float angleDeg = -Mathf.Atan2(x, y) * Mathf.Rad2Deg;
            _dirPivot.localRotation = Quaternion.Euler(0f, 0f, angleDeg);

            var c = _dirArrow.color;
            c.a = Mathf.Clamp01(_dirAlpha);
            _dirArrow.color = c;
        }

        private static Texture2D BuildVignetteTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float ny = (y / (float)(size - 1)) * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float nx = (x / (float)(size - 1)) * 2f - 1f;
                    // 椭圆形边缘暗角：中心 0.45 以内全透明，越靠四角与边缘越浓
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);
                    float edge = Mathf.Clamp01((dist - 0.52f) / 0.78f);
                    float alpha = Mathf.Pow(edge, 1.85f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D BuildChevronTexture(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (float)(h - 1); // 0=底, 1=顶尖
                for (int x = 0; x < w; x++)
                {
                    float u = (x / (float)(w - 1)) * 2f - 1f; // -1..1
                    float absU = Mathf.Abs(u);
                    // 向上指的弧形人字箭头
                    float ridge = 1f - absU * 0.85f;
                    float distToRidge = Mathf.Abs(v - ridge * 0.78f);
                    float thickness = Mathf.Lerp(0.24f, 0.08f, absU);
                    float shape = Mathf.Clamp01(1f - distToRidge / thickness) * Mathf.Clamp01((1f - absU) * 3.5f);
                    pixels[y * w + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(shape * 255f));
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }

        private void OnDestroy()
        {
            var bus = EventBus.Instance;
            bus.Unsubscribe<HitFeedbackEvent>(OnHitFeedback);
            bus.Unsubscribe<DamageResolvedEvent>(OnDamageResolved);
            bus.Unsubscribe<HudSnapshot>(OnHudSnapshot);
            bus.Unsubscribe<WorldPresentationResetEvent>(OnReset);
            if (_vignetteTex) Destroy(_vignetteTex);
            if (_arrowTex) Destroy(_arrowTex);
        }
    }
}
