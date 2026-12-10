using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;

namespace ArenaAnimals.Presentation
{
    /// <summary>
    /// Classic Tom & Jerry / Tex Avery heavy-hit pop-out eyeballs animation.
    /// Zero per-frame allocations; works automatically on every layered animal using LeftPupilUV / RightPupilUV.
    /// </summary>
    public sealed class CartoonPopEyeballsVisual : MonoBehaviour
    {
        private static Texture2D _sharedEyeballTexture;
        private readonly PaperStandeeRenderer[] _eyeballs = new PaperStandeeRenderer[2];
        private readonly LineRenderer[] _stalks = new LineRenderer[2];
        private AnimalEntity _owner;
        private LayeredPaperPartSet _set;
        private Vector2 _headSize;
        private float _age = 10f;
        private float _duration = .36f;
        private float _seed;
        private bool _subscribed;
        private float _chairUntil;

        public bool IsActive => (_chairUntil>0?Time.unscaledTime<_chairUntil:_age<_duration) && _set != null;

        public void Configure(AnimalEntity owner, LayeredPaperPartSet set, Vector2 headSize, Material material, Mesh mesh)
        {
            _owner = owner;
            _set = set;
            _headSize = headSize;
            var tex = EnsureEyeballTexture();
            for (int i = 0; i < 2; i++)
            {
                if (!_eyeballs[i])
                {
                    string name = i == 0 ? "CartoonPopEyeball_L" : "CartoonPopEyeball_R";
                    var node = transform.Find(name);
                    if (!node)
                    {
                        node = new GameObject(name).transform;
                        node.SetParent(transform, false);
                    }
                    _eyeballs[i] = node.GetComponent<PaperStandeeRenderer>();
                    if (!_eyeballs[i]) _eyeballs[i] = node.gameObject.AddComponent<PaperStandeeRenderer>();
                }
                var eye = _eyeballs[i];
                eye.PaperMaterial = material;
                eye.QuadMesh = mesh;
                float baseDiameter = Mathf.Clamp(headSize.x * .165f, .10f, .20f);
                eye.Width = baseDiameter;
                eye.Height = baseDiameter;
                eye.Texture = tex;
                eye.EnsureGeometry();
                eye.Renderer.shadowCastingMode = ShadowCastingMode.Off;
                eye.gameObject.SetActive(false);

                if (!_stalks[i])
                {
                    string stalkName = i == 0 ? "CartoonPopStalk_L" : "CartoonPopStalk_R";
                    var stalkNode = transform.Find(stalkName);
                    if (stalkNode) _stalks[i] = stalkNode.GetComponent<LineRenderer>();
                    if (!_stalks[i])
                    {
                        _stalks[i] = ArenaVisuals.Line(stalkName, transform, new Color(.98f, .98f, 1f, .88f), .018f);
                        _stalks[i].useWorldSpace = false;
                        _stalks[i].positionCount = 2;
                    }
                    _stalks[i].enabled = false;
                }
            }
        }

        private void OnEnable()
        {
            if (_subscribed || !Application.isPlaying) return;
            _subscribed = true;
            EventBus.Instance.Subscribe<HitFeedbackEvent>(OnHit);
            EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;
            EventBus.Instance.Unsubscribe<HitFeedbackEvent>(OnHit);
            EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        }

        private void OnHit(HitFeedbackEvent hit)
        {
            if (!_owner || hit.TargetId != _owner.EntityId || !hit.HasImpact) return;
            if (hit.Kind == EHitFeedbackKind.HeavyMelee || hit.Kind == EHitFeedbackKind.Weapon ||
                hit.Kind == EHitFeedbackKind.WallSlam || hit.Damage >= 12f)
            {
                TriggerPop(.36f);
            }
        }

        private void OnCue(AnimalAbilityCue cue)
        {
            if (!_owner || cue.EntityId != _owner.EntityId) return;
            if(cue.Kind==ComedyCueKinds.ChairLaydown){_chairUntil=Time.unscaledTime+cue.Duration;TriggerPop(cue.Duration);return;}
            if(cue.Kind==ComedyCueKinds.StandardCrush&&_chairUntil>0){_chairUntil=0;_duration=Mathf.Min(_duration,.36f);}
            // Cat face-kick impact or broken chair bonk triggers an extra juicy pop!
            if (cue.Kind == 22 || cue.Kind == 31) TriggerPop(.38f);
        }

        public void TriggerPop(float duration = .36f)
        {
            if(_chairUntil>0&&Time.unscaledTime>=_chairUntil)_chairUntil=0;
            _duration = Mathf.Max(Mathf.Clamp(duration, .2f, .8f),_chairUntil-Time.unscaledTime);
            _age = 0f;
            _seed = (_owner ? _owner.EntityId * 1.73f : 0f) + Time.unscaledTime * 3.1f;
        }

        public void Cancel()
        {
            _age = _duration + 1f;
            _chairUntil=0;
            for (int i = 0; i < 2; i++)
            {
                if (_eyeballs[i]) _eyeballs[i].gameObject.SetActive(false);
                if (_stalks[i]) _stalks[i].enabled = false;
            }
        }

        public void Tick(float dt, float clock, Color tint, float flash, Color flashColour)
        {
            if (!_set) return;
            bool active = _age < _duration;
            if (active) _age += dt;
            active = _chairUntil>0?Time.unscaledTime<_chairUntil:_age<_duration;

            for (int i = 0; i < 2; i++)
            {
                var eye = _eyeballs[i];
                var stalk = _stalks[i];
                if (!eye) continue;
                if (eye.gameObject.activeSelf != active) eye.gameObject.SetActive(active);
                if (stalk && stalk.enabled != active) stalk.enabled = active;
                if (!active) continue;

                float t = Mathf.Clamp01(_age / Mathf.Max(.01f, _duration));
                // 3-beat Tex Avery curve:
                // 0.00..0.18: explosive pop-out with overshoot
                // 0.18..0.72: frantic asymmetric mid-air Duang-Duang wobble
                // 0.72..1.00: rubber-band snap-back into sockets
                float extend;
                float scale;
                if (t < .18f)
                {
                    float u = t / .18f;
                    float back = 1f + 1.45f * Mathf.Pow(u - 1f, 3f) + .45f * Mathf.Pow(u - 1f, 2f);
                    extend = Mathf.Clamp01(back) * 1.08f;
                    scale = Mathf.Lerp(.45f, 2.35f, Mathf.Clamp01(back));
                }
                else if (t < .72f)
                {
                    float u = (t - .18f) / .54f;
                    float damp = Mathf.Exp(-u * 2.4f);
                    float phase = (t * 46f) + (i == 0 ? 0f : 2.15f) + _seed;
                    extend = 1f + Mathf.Sin(phase) * .16f * damp;
                    scale = 2.15f + Mathf.Cos(phase * 1.15f) * .28f * damp;
                }
                else
                {
                    float u = (t - .72f) / .28f;
                    float snap = 1f - u * u * (2.2f - 1.2f * u);
                    extend = Mathf.Max(0f, snap);
                    scale = Mathf.Lerp(2.1f, .4f, u * u);
                }

                var uv = i == 0 ? _set.LeftPupilUV : _set.RightPupilUV;
                float side = i == 0 ? -1f : 1f;
                float baseX = (uv.x - .5f) * _headSize.x;
                float baseY = uv.y * _headSize.y;
                float wobblePhase = clock * (Time.unscaledTime<_chairUntil?78f:54f) + (i == 0 ? 0f : 2.4f);
                float jitterX = Mathf.Cos(wobblePhase) * .014f * extend;
                float jitterY = Mathf.Sin(wobblePhase * 1.3f) * .022f * extend;

                var socketPos = new Vector3(baseX, baseY, -.016f);
                // Pop straight forward past sunglasses/face AND slightly upward/outward
                var poppedPos = new Vector3(
                    baseX + side * (.058f * extend) + jitterX,
                    baseY + (.032f * extend) + jitterY,
                    -.018f - (.135f * extend));

                float scaledHalfH = eye.Height * .5f * scale;
                eye.transform.localPosition = new Vector3(poppedPos.x, poppedPos.y - scaledHalfH, poppedPos.z);
                eye.transform.localRotation = Quaternion.Euler(0f, 0f, side * (-14f * extend) + Mathf.Sin(wobblePhase) * 9f * extend);
                eye.transform.localScale = new Vector3(scale * (1f + Mathf.Sin(wobblePhase) * .06f), scale * (1f - Mathf.Sin(wobblePhase) * .06f), 1f);
                eye.SetAppearance(eye.Texture, _chairUntil>Time.unscaledTime?Color.white:tint, flash, flashColour);

                if (stalk)
                {
                    stalk.SetPosition(0, socketPos);
                    stalk.SetPosition(1, poppedPos + new Vector3(0f, 0f, .004f));
                }
            }
        }

        private static Texture2D EnsureEyeballTexture()
        {
            if (_sharedEyeballTexture) return _sharedEyeballTexture;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "CartoonPopEyeball_Runtime",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[size * size];
            float half = (size - 1) * .5f;
            float outerR = size * .46f;
            float inkR = size * .375f;
            var clear = new Color32(0, 0, 0, 0);
            var ink = new Color32(16, 14, 18, 255);
            var white = new Color32(255, 255, 252, 255);
            var rimShade = new Color32(230, 236, 245, 255);
            var vein = new Color32(232, 62, 68, 255);

            // Panicked tiny pinpoint pupil slightly offset
            float pupilCx = half + size * .02f;
            float pupilCy = half - size * .01f;
            float pupilR = size * .115f;
            float glintCx = pupilCx - size * .045f;
            float glintCy = pupilCy + size * .055f;
            float glintR = size * .042f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - half;
                    float dy = y - half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    Color32 c = clear;
                    if (dist <= outerR)
                    {
                        if (dist >= inkR)
                        {
                            c = ink;
                        }
                        else
                        {
                            // Crisp flat cel white with 1 subtle cool lower-rim crescent
                            float shadeDist = Mathf.Sqrt((dx + size * .06f) * (dx + size * .06f) + (dy - size * .08f) * (dy - size * .08f));
                            c = shadeDist > inkR * .92f ? rimShade : white;

                            // 3 tiny classic cartoon panic veins near rim
                            float angle = Mathf.Atan2(dy, dx);
                            if (dist > inkR * .62f && dist < inkR * .94f)
                            {
                                float wave = Mathf.Sin(dist * .42f) * .09f;
                                if (Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 22f + wave * 40f)) < 3.4f ||
                                    Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, 158f - wave * 40f)) < 3.4f ||
                                    Mathf.Abs(Mathf.DeltaAngle(angle * Mathf.Rad2Deg, -110f + wave * 35f)) < 3.0f)
                                {
                                    c = vein;
                                }
                            }

                            float pd = Mathf.Sqrt((x - pupilCx) * (x - pupilCx) + (y - pupilCy) * (y - pupilCy));
                            if (pd <= pupilR) c = ink;

                            float gd = Mathf.Sqrt((x - glintCx) * (x - glintCx) + (y - glintCy) * (y - glintCy));
                            if (gd <= glintR) c = white;
                        }
                    }
                    pixels[y * size + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, true);
            _sharedEyeballTexture = tex;
            return tex;
        }
    }
}
