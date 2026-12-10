using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// LoL 式 T 键 5 向快捷表情轮盘（Layer_Popup）：
    /// - 轻按 T (<0.18s)：极速发送默认嘲讽大笑 (5001)；
    /// - 按住 T (>=0.15s)：呼出 5 向环形轮盘并临时释放鼠标，滑选松手发射对应 5001~5005 表情；
    /// - 战斗、睡觉、压趴、被扔飞及休息席观战期间均可随时使用！
    /// </summary>
    public sealed class EmoteWheelView : MonoBehaviour
    {
        public static EmoteWheelView Instance { get; private set; }
        public bool IsOpen { get; private set; }
        public int HighlightedEmoteId { get; private set; } = 5001;

        private const float WheelOpenDelay = 0.15f;
        private const float TapThreshold = 0.18f;
        private const float WheelRadius = 128f;

        private GameObject _wheelRoot;
        private readonly RectTransform[] _slotRoots = new RectTransform[5];
        private readonly Image[] _slotBgs = new Image[5];
        private Text _centerLabel;

        private bool _tHeld;
        private float _tPressedAt;
        private Vector2 _openScreenCenter;

        public void Initialize()
        {
            Instance = this;
            var parent = UIManager.Instance.GetLayerRoot(EUILayer.Popup);
            var root = ArenaUiPrimitives.Rect("LoLEmoteWheel", parent, Vector2.one * .5f, Vector2.zero, new Vector2(360, 360), Vector2.one * .5f);
            _wheelRoot = root.gameObject;

            var centerBg = ArenaUiPrimitives.Rect("WheelCenter", root, Vector2.one * .5f, Vector2.zero, new Vector2(116, 116), Vector2.one * .5f);
            ArenaUiPrimitives.Panel(centerBg, LambStyleUiTheme.PanelCharcoal);
            _centerLabel = ArenaUiPrimitives.Label("CenterHint", centerBg, Vector2.zero, new Vector2(110, 54), 17);
            _centerLabel.rectTransform.anchorMin = _centerLabel.rectTransform.anchorMax = Vector2.one * .5f;
            _centerLabel.rectTransform.pivot = Vector2.one * .5f;
            _centerLabel.text = "松手发送";
            _centerLabel.color = new Color(1f, .88f, .35f);

            for (int i = 0; i < 5; i++)
            {
                int emoteId = EmoteArtLibrary.AllEmoteIds[i];
                // 0=上(90°), 顺时针每 72° 一个槽位
                float angleDeg = 90f - i * 72f;
                Vector2 pos = new(Mathf.Cos(angleDeg * Mathf.Deg2Rad) * WheelRadius, Mathf.Sin(angleDeg * Mathf.Deg2Rad) * WheelRadius);
                var slotRt = ArenaUiPrimitives.Rect("EmoteSlot_" + emoteId, root, Vector2.one * .5f, pos, new Vector2(92, 92), Vector2.one * .5f);
                var bg = ArenaUiPrimitives.Panel(slotRt, LambStyleUiTheme.PanelWarm);

                var iconRt = ArenaUiPrimitives.Rect("Icon", slotRt, Vector2.one * .5f, new Vector2(0, 8), new Vector2(56, 56), Vector2.one * .5f);
                var icon = iconRt.gameObject.AddComponent<Image>();
                icon.sprite = EmoteArtLibrary.GetSprite(emoteId);
                icon.raycastTarget = false;

                var label = ArenaUiPrimitives.Label("Name", slotRt, new Vector2(0, -32), new Vector2(90, 22), 14);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.one * .5f;
                label.rectTransform.pivot = Vector2.one * .5f;
                label.text = EmoteArtLibrary.GetLabel(emoteId);
                label.color = Color.white;

                _slotRoots[i] = slotRt;
                _slotBgs[i] = bg;
            }

            _wheelRoot.SetActive(false);
        }

        public int ResolveEmoteByOffset(Vector2 deltaFromCenter)
        {
            if (deltaFromCenter.sqrMagnitude < 256f) return 5001; // 中心死区默认嘲讽大笑
            // 顺时针从正上方(0°)起算角度 [0, 360)
            float cwDeg = Mathf.Atan2(deltaFromCenter.x, deltaFromCenter.y) * Mathf.Rad2Deg;
            cwDeg = (cwDeg % 360f + 360f) % 360f;
            float shifted = (cwDeg + 36f) % 360f;
            int luaResolved = XLuaManager.Instance ? XLuaManager.Instance.ResolveEmoteSlot(shifted) : 0;
            if (luaResolved >= 5001 && luaResolved <= 5005) return luaResolved;
            int sector = Mathf.Clamp(Mathf.FloorToInt(shifted / 72f), 0, 4);
            return EmoteArtLibrary.AllEmoteIds[sector];
        }

        public void OpenWheelForTest() => OpenWheel(new Vector2(Screen.width * .5f, Screen.height * .5f));
        public void CloseWheelForTest(bool emit) => CloseWheel(emit);

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || GameEntry.Instance?.NetService == null) return;

            if (keyboard.tKey.wasPressedThisFrame)
            {
                _tHeld = true;
                _tPressedAt = Time.unscaledTime;
                HighlightedEmoteId = 5001;
                _openScreenCenter = new Vector2(Screen.width * .5f, Screen.height * .5f);
            }

            if (_tHeld)
            {
                float held = Time.unscaledTime - _tPressedAt;
                if (!IsOpen && held >= WheelOpenDelay)
                {
                    OpenWheel(_openScreenCenter);
                }

                if (IsOpen && mouse != null)
                {
                    var delta = mouse.position.ReadValue() - _openScreenCenter;
                    HighlightedEmoteId = ResolveEmoteByOffset(delta);
                    RefreshHighlight();
                }

                if (keyboard.tKey.wasReleasedThisFrame || !keyboard.tKey.isPressed)
                {
                    _tHeld = false;
                    if (!IsOpen && held < TapThreshold)
                    {
                        GameEntry.Instance.NetService.RequestEmote(5001);
                    }
                    else if (IsOpen)
                    {
                        CloseWheel(true);
                    }
                }
            }
        }

        private void OpenWheel(Vector2 center)
        {
            IsOpen = true;
            _openScreenCenter = center;
            _wheelRoot.SetActive(true);
            ArenaCameraUiFocus.SetFocus(GetInstanceID(), true);
            RefreshHighlight();
        }

        private void CloseWheel(bool emitSelected)
        {
            if (!IsOpen) return;
            IsOpen = false;
            _wheelRoot.SetActive(false);
            ArenaCameraUiFocus.SetFocus(GetInstanceID(), false);
            if (emitSelected && GameEntry.Instance?.NetService != null)
            {
                GameEntry.Instance.NetService.RequestEmote(HighlightedEmoteId);
            }
        }

        private void RefreshHighlight()
        {
            _centerLabel.text = EmoteArtLibrary.GetLabel(HighlightedEmoteId);
            for (int i = 0; i < 5; i++)
            {
                bool active = EmoteArtLibrary.AllEmoteIds[i] == HighlightedEmoteId;
                _slotRoots[i].localScale = Vector3.one * (active ? 1.22f : 0.96f);
                _slotBgs[i].color = active ? new Color(.22f, .34f, .48f, .98f) : new Color(.08f, .12f, .19f, .86f);
            }
        }

        private void OnDestroy()
        {
            if (IsOpen) ArenaCameraUiFocus.SetFocus(GetInstanceID(), false);
            if (Instance == this) Instance = null;
        }
    }
}
