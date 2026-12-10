using UnityEngine;
using UnityEngine.UI;
using ArenaAnimals.Core;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// LoL 式头顶表情气泡视图（挂在 Layer_WorldHUD，全对象池化，战斗与休息席观战均可见）。
    /// </summary>
    [DefaultExecutionOrder(320)]
    public sealed class WorldEmoteBubbleView : MonoBehaviour
    {
        private sealed class BubbleSlot
        {
            public RectTransform Root;
            public Image Icon;
            public Text Caption;
            public int EntityId, EmoteId;
            public float StartTime, Duration;
            public bool Active;
        }

        public static WorldEmoteBubbleView Instance { get; private set; }
        public int EmittedCount { get; private set; }
        public int LastEmoteId { get; private set; }

        private readonly BubbleSlot[] _slots = new BubbleSlot[6];
        private readonly Vector3[] _heads = new Vector3[6];
        private RectTransform _root;
        private Camera _camera;
        private int _round;

        public void Initialize()
        {
            Instance = this;
            _root = (RectTransform)transform;
            _camera = Camera.main;
            var refs = gameObject.AddComponent<UIReferenceCollector>();

            for (int id = 1; id < _slots.Length; id++)
            {
                var rt = ArenaUiPrimitives.Rect("EmoteBubble_" + id, transform, Vector2.one * .5f, Vector2.zero, new Vector2(96, 118), new Vector2(.5f, 0));
                var iconRt = ArenaUiPrimitives.Rect("Icon", rt, new Vector2(.5f, 1), new Vector2(0, -4), new Vector2(82, 82), new Vector2(.5f, 1));
                var icon = iconRt.gameObject.AddComponent<Image>();
                icon.raycastTarget = false;
                var caption = ArenaUiPrimitives.Label("Caption", rt, new Vector2(0, -88), new Vector2(120, 26), 17);
                caption.rectTransform.anchorMin = caption.rectTransform.anchorMax = new Vector2(.5f, 1);
                caption.rectTransform.pivot = new Vector2(.5f, 1);
                var outline = caption.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(.03f, .04f, .06f, .95f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);
                rt.gameObject.SetActive(false);

                _slots[id] = new BubbleSlot { Root = rt, Icon = icon, Caption = caption };
                refs.Register("EmoteSlot" + id, rt);
            }

            EventBus.Instance.Subscribe<AnimalEmoteEvent>(OnEmote);
            EventBus.Instance.Subscribe<WorldActorPresentationEvent>(OnActor);
            EventBus.Instance.Subscribe<WorldPresentationResetEvent>(OnReset);
        }

        private void OnActor(WorldActorPresentationEvent data)
        {
            if (data.RoundId == _round && data.EntityId > 0 && data.EntityId < _heads.Length)
            {
                _heads[data.EntityId] = data.HeadPosition;
            }
        }

        private void OnEmote(AnimalEmoteEvent e)
        {
            int id = EmoteArtLibrary.NormalizeEmoteId(e.EmoteId);
            if (id == 0 || e.EntityId < 1 || e.EntityId >= _slots.Length) return;
            var slot = _slots[e.EntityId];
            if (slot == null) return;

            slot.EntityId = e.EntityId;
            slot.EmoteId = id;
            slot.StartTime = Time.unscaledTime;
            slot.Duration = 1.8f;
            slot.Active = true;
            slot.Icon.sprite = EmoteArtLibrary.GetSprite(id);
            slot.Icon.color = Color.white;
            slot.Caption.text = EmoteArtLibrary.GetLabel(id);
            slot.Caption.color = EmoteArtLibrary.GetAccentColor(id);
            slot.Root.gameObject.SetActive(true);
            EmittedCount++;
            LastEmoteId = id;
        }

        private void OnReset(WorldPresentationResetEvent data)
        {
            _round = data.RoundId;
            System.Array.Clear(_heads, 0, _heads.Length);
            for (int i = 1; i < _slots.Length; i++)
            {
                if (_slots[i] == null) continue;
                _slots[i].Active = false;
                _slots[i].Root.gameObject.SetActive(false);
            }
        }

        private Vector3 ResolveAnchor(int entityId)
        {
            var actor = ArenaWorldApi.GetActor(entityId);
            if (actor && actor.VisualRig && actor.VisualRig.HeadAnchor)
                return actor.VisualRig.HeadAnchor.position + Vector3.up * .48f;
            if (entityId > 0 && entityId < _heads.Length && _heads[entityId] != Vector3.zero)
                return _heads[entityId] + Vector3.up * .48f;
            return Vector3.up * 2.2f;
        }

        private void LateUpdate()
        {
            if (!_camera) _camera = Camera.main;
            if (!_camera) return;

            float now = Time.unscaledTime;
            for (int i = 1; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                if (slot == null || !slot.Active) continue;
                float t = (now - slot.StartTime) / Mathf.Max(.01f, slot.Duration);
                if (t >= 1f)
                {
                    slot.Active = false;
                    slot.Root.gameObject.SetActive(false);
                    continue;
                }

                var worldPos = ResolveAnchor(slot.EntityId) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * .18f);
                var vp = _camera.WorldToViewportPoint(worldPos);
                bool visible = vp.z > 0 && vp.x > -.15f && vp.x < 1.15f && vp.y > -.15f && vp.y < 1.15f;
                slot.Root.gameObject.SetActive(visible);
                if (!visible) continue;

                slot.Root.anchoredPosition = new Vector2((vp.x - .5f) * _root.rect.width, (vp.y - .5f) * _root.rect.height);
                // LoL 弹性 Pop-in + 轻度左右俏皮摇晃
                float pop = t < .16f ? Mathf.Lerp(.35f, 1.18f, t / .16f) : 1f + Mathf.Sin((t - .16f) * 20f) * .08f * Mathf.Exp(-(t - .16f) * 5f);
                float sway = Mathf.Sin(t * 16f) * 9f * (1f - t);
                slot.Root.localScale = Vector3.one * pop;
                slot.Root.localRotation = Quaternion.Euler(0, 0, sway);

                float alpha = t > .78f ? Mathf.Clamp01((1f - t) / .22f) : 1f;
                var ic = slot.Icon.color; ic.a = alpha; slot.Icon.color = ic;
                var tc = slot.Caption.color; tc.a = alpha; slot.Caption.color = tc;
            }
        }

        private void OnDestroy()
        {
            EventBus.Instance.Unsubscribe<AnimalEmoteEvent>(OnEmote);
            EventBus.Instance.Unsubscribe<WorldActorPresentationEvent>(OnActor);
            EventBus.Instance.Unsubscribe<WorldPresentationResetEvent>(OnReset);
            if (Instance == this) Instance = null;
        }
    }
}
