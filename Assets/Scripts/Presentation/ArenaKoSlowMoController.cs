using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.UI;

namespace ArenaAnimals.Presentation
{
    /// <summary>
    /// 零 Time.timeScale 写入的击杀 / 终结慢动作演出控制器（仅对真人游玩生效，自动化测试与实验室全程 1.0x）：
    /// 1. 本地玩家击杀其他单位（场内仍有 >=2 人）→ 0.52s 爽快 "K.O.!" 局部慢放 + 速度线 + 镜头微拉近；
    /// 2. 本回合/决胜局最后决出胜负（存活 <=1 人）→ 1.38s~1.48s 终结慢放 + 败者慢动作击飞演出 + 电影遮幅 + 特写镜头，
    ///    等慢放完整播完后再通知回合结束并升起领奖台！
    /// 严守架构红线：绝不修改全局 Time.timeScale；每帧 0 B GC。
    /// </summary>
    public sealed class ArenaKoSlowMoController : MonoBehaviour
    {
        public static ArenaKoSlowMoController Instance { get; private set; }

        public static float SimScale => Instance != null ? Instance._simScale : 1f;
        public static float VisualScale => Instance != null ? Instance._visualScale : 1f;
        public static bool IsActive => Instance != null && Instance._active;
        public static bool IsFinalFinishActive => Instance != null && Instance._active && Instance._isFinal;
        public static bool HasCameraFocus => Instance != null && Instance._active && Instance._cameraBlend > 0.001f;
        public static Vector3 CameraFocusPoint => Instance != null ? Instance._focusPoint : Vector3.zero;
        public static float CameraFocusBlend => Instance != null ? Instance._cameraBlend : 0f;
        public static float CameraFovDelta => Instance != null ? Instance._cameraFovDelta : 0f;

        // Pending lethal blow context passed from DamagePipeline -> AnimalEntity.Eliminate (0 B GC)
        private static int _pendingTargetId;
        private static int _pendingAttackerId;
        private static Vector3 _pendingHitPos;
        private static Vector3 _pendingKnockDir;
        private static float _pendingKnockForce;

        public static void SetPendingLethalContext(int targetId, int attackerId, Vector3 hitPos, Vector3 knockDir, float knockForce)
        {
            _pendingTargetId = targetId;
            _pendingAttackerId = attackerId;
            _pendingHitPos = hitPos;
            _pendingKnockDir = knockDir;
            _pendingKnockForce = knockForce;
        }

        public static void ClearPendingLethalContext()
        {
            _pendingTargetId = 0;
            _pendingAttackerId = 0;
            _pendingKnockForce = 0f;
        }

        public static bool IsLocalPlayerAttackerFor(int targetId)
        {
            if (_pendingTargetId != targetId || _pendingAttackerId <= 0) return false;
            var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
            return local && local.EntityId == _pendingAttackerId && _pendingAttackerId != targetId;
        }

        private bool _active;
        private bool _isFinal;
        private bool _isMatchFinale;
        private float _elapsed;
        private float _duration;
        private float _simScale = 1f;
        private float _visualScale = 1f;

        private Vector3 _impactPoint;
        private Vector3 _focusPoint;
        private float _cameraBlend;
        private float _cameraFovDelta;

        // Held final-KO victim for dramatic slow-motion knockback fly-out before seating on RestBench
        private AnimalEntity _heldVictim;
        private Vector3 _flyOrigin;
        private Vector3 _flyVelocity;
        private Quaternion _flyBaseRotation;
        private float _flySpinRate;
        private float _flySparkTimer;

        // Cached HUD overlay widgets (0 B GC per frame)
        private GameObject _overlayRoot;
        private RawImage _flashImage;
        private RawImage _speedLinesImage;
        private Image _topBar;
        private Image _bottomBar;
        private RectTransform _topBarRt;
        private RectTransform _bottomBarRt;
        private RectTransform _bannerRt;
        private Text _bannerTitle;
        private Text _bannerSub;
        private Outline _titleOutline;
        private Outline _subOutline;
        private Texture2D _speedLinesTex;

        private bool _initialized;

        public void Initialize()
        {
            if (_initialized) return;
            _initialized = true;
            Instance = this;
            BuildOverlay();
            var bus = EventBus.Instance;
            bus.Subscribe<WorldPresentationResetEvent>(OnReset);
            bus.Subscribe<ArenaMatchLifecycleEvent>(OnMatchLifecycle);
            bus.Subscribe<AnimalAbilityCue>(OnAbilityCue);
        }

        private void BuildOverlay()
        {
            if (!UIManager.Instance) return;
            var hudRoot = UIManager.Instance.GetLayerRoot(EUILayer.HUD);
            if (!hudRoot) return;

            _overlayRoot = new GameObject("KoSlowMoOverlay", typeof(RectTransform));
            var rootRt = (RectTransform)_overlayRoot.transform;
            rootRt.SetParent(hudRoot, false);
            rootRt.anchorMin = Vector2.zero;
            rootRt.anchorMax = Vector2.one;
            rootRt.offsetMin = Vector2.zero;
            rootRt.offsetMax = Vector2.zero;

            // 1. Radial comic speed lines around screen border
            _speedLinesTex = BuildSpeedLinesTexture(256);
            var linesGo = new GameObject("KoSpeedLines", typeof(RectTransform), typeof(RawImage));
            var linesRt = (RectTransform)linesGo.transform;
            linesRt.SetParent(rootRt, false);
            linesRt.anchorMin = Vector2.zero;
            linesRt.anchorMax = Vector2.one;
            linesRt.offsetMin = Vector2.zero;
            linesRt.offsetMax = Vector2.zero;
            _speedLinesImage = linesGo.GetComponent<RawImage>();
            _speedLinesImage.texture = _speedLinesTex;
            _speedLinesImage.color = new Color(1f, 0.94f, 0.72f, 0f);
            _speedLinesImage.raycastTarget = false;

            // 2. Full-screen crisp impact flash
            var flashGo = new GameObject("KoImpactFlash", typeof(RectTransform), typeof(RawImage));
            var flashRt = (RectTransform)flashGo.transform;
            flashRt.SetParent(rootRt, false);
            flashRt.anchorMin = Vector2.zero;
            flashRt.anchorMax = Vector2.one;
            flashRt.offsetMin = Vector2.zero;
            flashRt.offsetMax = Vector2.zero;
            _flashImage = flashGo.GetComponent<RawImage>();
            _flashImage.color = new Color(1f, 0.96f, 0.80f, 0f);
            _flashImage.raycastTarget = false;

            // 3. Cinematic letterbox bars (only used for round/match deciding finish)
            _topBar = CreateBar(rootRt, "KoTopCinemaBar", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), out _topBarRt);
            _bottomBar = CreateBar(rootRt, "KoBottomCinemaBar", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), out _bottomBarRt);

            // 4. Center-upper comic stamp banner ("K.O.!" / "终极绝杀 · K.O.!")
            var bannerGo = new GameObject("KoStampBanner", typeof(RectTransform));
            _bannerRt = (RectTransform)bannerGo.transform;
            _bannerRt.SetParent(rootRt, false);
            _bannerRt.anchorMin = _bannerRt.anchorMax = new Vector2(0.5f, 0.74f);
            _bannerRt.sizeDelta = new Vector2(680f, 140f);
            _bannerRt.anchoredPosition = Vector2.zero;

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text), typeof(Outline));
            var titleRt = (RectTransform)titleGo.transform;
            titleRt.SetParent(_bannerRt, false);
            titleRt.anchorMin = Vector2.zero;
            titleRt.anchorMax = Vector2.one;
            titleRt.offsetMin = new Vector2(0f, 34f);
            titleRt.offsetMax = Vector2.zero;
            _bannerTitle = titleGo.GetComponent<Text>();
            _bannerTitle.font = ArenaHudView.SharedFont;
            _bannerTitle.fontSize = 64;
            _bannerTitle.fontStyle = FontStyle.Bold;
            _bannerTitle.alignment = TextAnchor.MiddleCenter;
            _bannerTitle.color = new Color(1f, 0.86f, 0.18f, 0f);
            _bannerTitle.raycastTarget = false;
            _bannerTitle.horizontalOverflow = HorizontalWrapMode.Overflow;
            _bannerTitle.verticalOverflow = VerticalWrapMode.Overflow;
            _titleOutline = titleGo.GetComponent<Outline>();
            _titleOutline.effectColor = new Color(0.16f, 0.06f, 0.04f, 0f);
            _titleOutline.effectDistance = new Vector2(3.5f, -3.5f);

            var subGo = new GameObject("Subtitle", typeof(RectTransform), typeof(Text), typeof(Outline));
            var subRt = (RectTransform)subGo.transform;
            subRt.SetParent(_bannerRt, false);
            subRt.anchorMin = Vector2.zero;
            subRt.anchorMax = Vector2.one;
            subRt.offsetMin = Vector2.zero;
            subRt.offsetMax = new Vector2(0f, -86f);
            _bannerSub = subGo.GetComponent<Text>();
            _bannerSub.font = ArenaHudView.SharedFont;
            _bannerSub.fontSize = 26;
            _bannerSub.fontStyle = FontStyle.Bold;
            _bannerSub.alignment = TextAnchor.MiddleCenter;
            _bannerSub.color = new Color(1f, 0.97f, 0.88f, 0f);
            _bannerSub.raycastTarget = false;
            _bannerSub.horizontalOverflow = HorizontalWrapMode.Overflow;
            _subOutline = subGo.GetComponent<Outline>();
            _subOutline.effectColor = new Color(0.14f, 0.08f, 0.05f, 0f);
            _subOutline.effectDistance = new Vector2(2f, -2f);

            _overlayRoot.SetActive(false);
        }

        private static Image CreateBar(RectTransform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, out RectTransform rt)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(0f, 0f);
            var img = go.GetComponent<Image>();
            img.color = new Color(0.08f, 0.06f, 0.05f, 0.92f);
            img.raycastTarget = false;
            return img;
        }

        /// <summary>Trigger brief punchy KO slow-mo when local player eliminates an opponent mid-round.</summary>
        public void TriggerLocalKillSlowMo(Vector3 impactPoint)
        {
            if (!ArenaWorld.IsHumanPlaySession) return;
            // Never override an active match-deciding final slow-mo
            if (_active && _isFinal) return;

            StartSlowMoInternal(isFinal: false, isMatchFinale: false, impactPoint: impactPoint, heldVictim: null, knockDir: _pendingKnockDir, broadcast: ArenaWorld.IsAuthoritative);
        }

        /// <summary>Trigger dramatic slow-mo when the final opponent is eliminated, delaying RestBench &amp; Podium until finished.</summary>
        public void BeginFinalKoSlowMo(AnimalEntity finalVictim, Vector3 impactPoint)
        {
            if (!ArenaWorld.IsHumanPlaySession)
            {
                if (finalVictim && RestBench.Instance) RestBench.Instance.SeatEliminated(finalVictim);
                return;
            }

            if (_heldVictim && _heldVictim != finalVictim) SeatHeldVictimNow();

            var match = GameEntry.Instance ? GameEntry.Instance.Match : null;
            bool isFinale = match != null && match.CurrentRound >= match.TotalRounds;
            Vector3 knockDir = _pendingTargetId == (finalVictim ? finalVictim.EntityId : -1) && _pendingKnockDir.sqrMagnitude > 0.001f
                ? _pendingKnockDir
                : Vector3.ProjectOnPlane(impactPoint, Vector3.up);
            if (knockDir.sqrMagnitude < 0.001f) knockDir = Vector3.forward;

            StartSlowMoInternal(isFinal: true, isMatchFinale: isFinale, impactPoint: impactPoint, heldVictim: finalVictim, knockDir: knockDir.normalized, broadcast: ArenaWorld.IsAuthoritative);
        }

        /// <summary>Safety entry point if round ended without single-victim branch (e.g. simultaneous KO or timer finish).</summary>
        public void EnsureFinalKoSlowMo(int winnerId)
        {
            if (!ArenaWorld.IsHumanPlaySession) return;
            if (_active && _isFinal) return;

            Vector3 point = Vector3.up * 1.1f;
            if (ArenaWorld.Instance)
            {
                for (int i = 0; i < ArenaWorld.Instance.Animals.Count; i++)
                {
                    var a = ArenaWorld.Instance.Animals[i];
                    if (a && a.EntityId == winnerId) { point = a.transform.position; break; }
                }
            }
            var match = GameEntry.Instance ? GameEntry.Instance.Match : null;
            bool isFinale = match != null && match.CurrentRound >= match.TotalRounds;
            StartSlowMoInternal(isFinal: true, isMatchFinale: isFinale, impactPoint: point, heldVictim: null, knockDir: Vector3.forward, broadcast: ArenaWorld.IsAuthoritative);
        }

        private void StartSlowMoInternal(bool isFinal, bool isMatchFinale, Vector3 impactPoint, AnimalEntity heldVictim, Vector3 knockDir, bool broadcast)
        {
            _active = true;
            _isFinal = isFinal;
            _isMatchFinale = isMatchFinale;
            _elapsed = 0f;
            _duration = isFinal ? (isMatchFinale ? 1.48f : 1.32f) : 0.52f;
            _simScale = isFinal ? 0.06f : 0.08f;
            _visualScale = _simScale;
            _impactPoint = impactPoint;
            _focusPoint = impactPoint + Vector3.up * 0.9f;
            _cameraBlend = 0f;
            _cameraFovDelta = 0f;

            _heldVictim = heldVictim;
            if (_heldVictim)
            {
                _flyOrigin = impactPoint;
                Vector3 flat = Vector3.ProjectOnPlane(knockDir, Vector3.up);
                if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
                flat.Normalize();
                float launchSpeed = Mathf.Clamp(_pendingKnockForce > 1f ? _pendingKnockForce * 0.65f : 8.5f, 6.2f, 12.5f);
                _flyVelocity = flat * launchSpeed + Vector3.up * 4.8f;
                _flyBaseRotation = _heldVictim.transform.rotation;
                _flySpinRate = (flat.x >= 0f ? -1f : 1f) * 320f;
                _flySparkTimer = 0f;
            }

            // World-space burst rings & sparks + KO bass punch
            ArenaVisuals.Ring(impactPoint + Vector3.up * 0.35f, isFinal ? 2.6f : 1.85f, new Color(1f, 0.85f, 0.16f), isFinal ? 0.65f : 0.34f);
            if (isFinal) ArenaVisuals.Ring(impactPoint + Vector3.up * 0.55f, 3.8f, new Color(1f, 0.34f, 0.18f), 0.85f);
            var particles = GameEntry.Instance ? GameEntry.Instance.GetComponent<CombatParticlePool>() : null;
            if (particles)
            {
                particles.Burst(impactPoint + Vector3.up * 0.5f, new Color(1f, 0.86f, 0.22f), isFinal ? 28 : 16);
                if (isFinal) particles.Burst(impactPoint + Vector3.up * 0.7f, new Color(1f, 0.36f, 0.16f), 16);
            }
            ArenaCombatAudio.Current?.PlayKoImpact(impactPoint, isFinal);
            var cam = Camera.main ? Camera.main.GetComponent<ArenaThirdPersonCamera>() : null;
            if (cam) cam.TriggerKoShake(isFinal ? 0.30f : 0.18f, isFinal ? 0.26f : 0.15f);

            // Configure banner copy
            if (_overlayRoot)
            {
                _overlayRoot.SetActive(true);
                if (_bannerTitle)
                {
                    _bannerTitle.text = isFinal ? (isMatchFinale ? "终极绝杀 · K.O.!" : "绝杀 · 胜负已分!") : "K.O.!";
                    _bannerTitle.fontSize = isFinal ? 66 : 58;
                    _bannerTitle.color = isFinal ? new Color(1f, 0.86f, 0.16f, 1f) : new Color(1f, 0.92f, 0.30f, 1f);
                }
                if (_bannerSub)
                {
                    _bannerSub.text = isFinal ? (isMatchFinale ? "慢放回味中 · 即将登台领奖" : "回合终结") : "漂亮击倒!";
                }
            }

            // Sync remote human clients in multiplayer
            if (broadcast && GameEntry.Instance?.NetService != null && GameEntry.Instance.NetService.IsMultiplayerSession)
            {
                int kind = isFinal ? ComedyCueKinds.KoFinalSlowMo : ComedyCueKinds.KoKillSlowMo;
                EventBus.Instance.Publish(new AnimalAbilityCue
                {
                    EntityId = heldVictim ? heldVictim.EntityId : 0,
                    Kind = kind,
                    Duration = _duration,
                    Position = impactPoint,
                    Text = isMatchFinale ? "FINALE" : ""
                });
            }
        }

        private void OnAbilityCue(AnimalAbilityCue cue)
        {
            if (ArenaWorld.IsAuthoritative || !ArenaWorld.IsHumanPlaySession) return;
            if (cue.Kind == ComedyCueKinds.KoFinalSlowMo)
            {
                StartSlowMoInternal(true, cue.Text == "FINALE", cue.Position, null, Vector3.forward, false);
            }
            else if (cue.Kind == ComedyCueKinds.KoKillSlowMo)
            {
                var local = ArenaWorld.Instance ? ArenaWorld.Instance.LocalPlayer : null;
                // Only play mid-round mini slow-mo on client if it isn't already in a final slow-mo
                if (!(_active && _isFinal))
                    StartSlowMoInternal(false, false, cue.Position, null, Vector3.forward, false);
            }
        }

        private void Update()
        {
            if (!_active) return;
            if (!ArenaWorld.IsHumanPlaySession) { ResetImmediate(); return; }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _elapsed += dt;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.05f, _duration));

            // 1. Time dilation curve (zero Time.timeScale writes)
            if (_isFinal)
            {
                if (t < 0.08f) _simScale = 0.06f;
                else if (t < 0.74f) _simScale = Mathf.Lerp(0.14f, 0.22f, (t - 0.08f) / 0.66f);
                else
                {
                    float u = (t - 0.74f) / 0.26f;
                    _simScale = Mathf.Lerp(0.22f, 0.95f, u * u * (3f - 2f * u));
                }
                _visualScale = _simScale;
            }
            else
            {
                if (t < 0.12f) _simScale = 0.08f;
                else if (t < 0.62f) _simScale = 0.24f;
                else
                {
                    float u = (t - 0.62f) / 0.38f;
                    _simScale = Mathf.Lerp(0.24f, 1.0f, u * u * (3f - 2f * u));
                }
                _visualScale = _simScale;
            }

            // 2. Dramatic slow-motion fly-out for the final eliminated animal
            if (_heldVictim)
            {
                float simDt = dt * Mathf.Max(0.10f, _visualScale * 1.45f);
                _flyVelocity.y -= 9.2f * simDt;
                _flyOrigin += _flyVelocity * simDt;
                float floorY = Mathf.Max(0.45f, _heldVictim.StandingHeight * 0.55f);
                if (_flyOrigin.y < floorY)
                {
                    _flyOrigin.y = floorY;
                    _flyVelocity.y = Mathf.Abs(_flyVelocity.y) * 0.42f;
                    _flyVelocity.x *= 0.74f;
                    _flyVelocity.z *= 0.74f;
                }
                if (ArenaWorld.Instance)
                {
                    float maxR = Mathf.Max(2f, ArenaWorld.Instance.Radius - 0.4f);
                    Vector2 flat = new Vector2(_flyOrigin.x, _flyOrigin.z);
                    if (flat.magnitude > maxR)
                    {
                        flat = flat.normalized * maxR;
                        _flyOrigin.x = flat.x;
                        _flyOrigin.z = flat.y;
                        _flyVelocity.x *= -0.45f;
                        _flyVelocity.z *= -0.45f;
                    }
                }
                float spinAngle = _flySpinRate * _elapsed * 0.32f;
                Quaternion spinRot = _flyBaseRotation * Quaternion.Euler(0f, 0f, spinAngle);
                _heldVictim.transform.SetPositionAndRotation(_flyOrigin, spinRot);
                if (_heldVictim.Body) { _heldVictim.Body.position = _flyOrigin; _heldVictim.Body.rotation = spinRot; }

                _flySparkTimer -= dt;
                if (_flySparkTimer <= 0f)
                {
                    _flySparkTimer = 0.14f;
                    var pool = GameEntry.Instance ? GameEntry.Instance.GetComponent<CombatParticlePool>() : null;
                    pool?.Burst(_flyOrigin, new Color(1f, 0.88f, 0.32f), 5);
                }
                _focusPoint = Vector3.Lerp(_impactPoint, _flyOrigin, 0.72f) + Vector3.up * 0.85f;
            }

            // 3. Camera focus & FOV punch envelope
            float camIn = Mathf.Clamp01(t / 0.14f);
            float camOut = t > 0.78f ? 1f - Mathf.Clamp01((t - 0.78f) / 0.22f) : 1f;
            float camEnv = camIn * camOut;
            _cameraBlend = (_isFinal ? 0.62f : 0.34f) * camEnv;
            _cameraFovDelta = (_isFinal ? -12.5f : -7.0f) * camEnv;

            // 4. Comic screen overlay (flash, radial speed lines, cinema letterbox, elastic stamp)
            UpdateOverlay(t);

            // 5. Complete & hand off cleanly
            if (_elapsed >= _duration)
            {
                CompleteSlowMo();
            }
        }

        private void UpdateOverlay(float t)
        {
            if (!_overlayRoot) return;

            // Impact flash (crisp burst in first 12% of duration)
            if (_flashImage)
            {
                float flashT = 1f - Mathf.Clamp01(t / (_isFinal ? 0.14f : 0.22f));
                float peak = _isFinal ? 0.56f : 0.34f;
                _flashImage.color = new Color(1f, 0.96f, 0.80f, peak * flashT * flashT);
            }

            // Radial speed lines
            if (_speedLinesImage)
            {
                float lineIn = Mathf.Clamp01(t / 0.08f);
                float lineOut = t > 0.70f ? 1f - Mathf.Clamp01((t - 0.70f) / 0.30f) : 1f;
                float alpha = (_isFinal ? 0.42f : 0.26f) * lineIn * lineOut;
                _speedLinesImage.color = new Color(1f, 0.92f, 0.68f, alpha);
                // Subtle comic jitter rotation every ~0.07s
                float step = Mathf.Floor(_elapsed * 14f) * 17f;
                _speedLinesImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, step);
            }

            // Cinema letterbox bars (final finish only)
            float barHeight = 0f;
            if (_isFinal)
            {
                float barIn = Mathf.Clamp01(t / 0.14f);
                float barOut = t > 0.84f ? 1f - Mathf.Clamp01((t - 0.84f) / 0.16f) : 1f;
                float barEnv = Mathf.SmoothStep(0f, 1f, barIn) * Mathf.SmoothStep(0f, 1f, barOut);
                barHeight = Mathf.Max(42f, Screen.height * 0.075f) * barEnv;
            }
            if (_topBarRt) _topBarRt.sizeDelta = new Vector2(0f, barHeight);
            if (_bottomBarRt) _bottomBarRt.sizeDelta = new Vector2(0f, barHeight);

            // Elastic K.O. stamp banner
            if (_bannerRt && _bannerTitle)
            {
                float popT = Mathf.Clamp01(t / 0.15f);
                float overshoot = popT < 1f
                    ? Mathf.Lerp(2.1f, 0.94f, popT * popT)
                    : Mathf.Lerp(0.94f, 1.04f, Mathf.Clamp01((t - 0.15f) / 0.20f));
                _bannerRt.localScale = Vector3.one * overshoot;
                _bannerRt.localRotation = Quaternion.Euler(0f, 0f, _isFinal ? -2.5f : -4.5f);

                float alphaOut = t > 0.76f ? 1f - Mathf.Clamp01((t - 0.76f) / 0.24f) : 1f;
                float alpha = Mathf.Clamp01(t / 0.06f) * alphaOut;

                Color tc = _bannerTitle.color;
                tc.a = alpha;
                _bannerTitle.color = tc;
                if (_titleOutline) _titleOutline.effectColor = new Color(0.16f, 0.05f, 0.03f, alpha * 0.96f);

                if (_bannerSub)
                {
                    Color sc = _bannerSub.color;
                    sc.a = alpha * 0.95f;
                    _bannerSub.color = sc;
                }
                if (_subOutline) _subOutline.effectColor = new Color(0.12f, 0.06f, 0.04f, alpha * 0.92f);
            }
        }

        private void SeatHeldVictimNow()
        {
            if (!_heldVictim) return;
            var victim = _heldVictim;
            _heldVictim = null;
            victim.transform.rotation = _flyBaseRotation;
            if (victim.Body) victim.Body.rotation = _flyBaseRotation;
            if (RestBench.Instance) RestBench.Instance.SeatEliminated(victim);
        }

        private void CompleteSlowMo()
        {
            SeatHeldVictimNow();
            _active = false;
            _isFinal = false;
            _isMatchFinale = false;
            _simScale = 1f;
            _visualScale = 1f;
            _cameraBlend = 0f;
            _cameraFovDelta = 0f;
            if (_overlayRoot) _overlayRoot.SetActive(false);
        }

        public void ResetImmediate()
        {
            ClearPendingLethalContext();
            SeatHeldVictimNow();
            _active = false;
            _isFinal = false;
            _isMatchFinale = false;
            _elapsed = 0f;
            _duration = 0f;
            _simScale = 1f;
            _visualScale = 1f;
            _cameraBlend = 0f;
            _cameraFovDelta = 0f;
            if (_overlayRoot) _overlayRoot.SetActive(false);
        }

        private void OnReset(WorldPresentationResetEvent e) => ResetImmediate();
        private void OnMatchLifecycle(ArenaMatchLifecycleEvent e) { if (e.Starting) ResetImmediate(); }

        private void OnDestroy()
        {
            EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);
            EventBus.Instance.Unsubscribe<ArenaMatchLifecycleEvent>(OnMatchLifecycle);
            EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnAbilityCue);
            if (_speedLinesTex) Destroy(_speedLinesTex);
            if (_overlayRoot) Destroy(_overlayRoot);
            if (Instance == this) Instance = null;
        }

        private static Texture2D BuildSpeedLinesTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var pixels = new Color32[size * size];
            float half = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                float dy = (y - half) / half;
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    if (r < 0.52f) { pixels[y * size + x] = new Color32(255, 255, 255, 0); continue; }
                    float angle = Mathf.Atan2(dy, dx);
                    float rays = Mathf.Abs(Mathf.Sin(angle * 22f)) * 0.65f + Mathf.Abs(Mathf.Sin(angle * 37f + 1.1f)) * 0.35f;
                    float sharp = Mathf.SmoothStep(0.62f, 0.96f, rays);
                    float edge = Mathf.SmoothStep(0.52f, 1.05f, r);
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(sharp * edge * 255f), 0, 255);
                    pixels[y * size + x] = new Color32(255, 248, 224, a);
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            return tex;
        }
    }
}
