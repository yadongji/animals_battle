using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Combat
{
    // World markers/emotes only; AnimalVisualController is the sole owner of model animation transforms.
    public sealed class AnimalPresentationComp : MonoBehaviour
    {
        private AnimalEntity _animal;
        private AnimalVisualRig _rig;
        private LineRenderer _ring;
        private TextMesh _bubble, _status;
        private float _bubbleTimer, _bubbleDuration;
        private Camera _camera;
        public void Initialize(AnimalEntity animal, AnimalVisualRig rig, LineRenderer ring)
        {
            _animal = animal; _rig = rig; _ring = ring; _camera = Camera.main;
            _bubble = MakeText("头顶表情", new Vector3(0, .35f, 0)); _bubble.color = new Color(1f, .89f, .35f); _bubble.gameObject.SetActive(false);
            _status = MakeText("状态提示", Vector3.zero); _status.color = new Color(.9f, .87f, 1f); _status.gameObject.SetActive(false);
            EventBus.Instance.Subscribe<AnimalEmoteEvent>(OnEmote); EventBus.Instance.Subscribe<AnimalStatusEvent>(OnStatus);
        }
        private TextMesh MakeText(string name, Vector3 offset)
        {
            var go = new GameObject(name); go.transform.SetParent(_rig.HeadAnchor, false); go.transform.localPosition = offset;
            var text = go.AddComponent<TextMesh>(); text.anchor = TextAnchor.MiddleCenter; text.alignment = TextAlignment.Center;
            text.font = ArenaAnimals.UI.ArenaHudView.SharedFont; text.fontSize = 64; text.characterSize = .08f;
            text.GetComponent<Renderer>().sharedMaterial = text.font.material; return text;
        }
        private void OnStatus(AnimalStatusEvent data)
        {
            if (data.EntityId != _animal.EntityId || !_status) return;
            _status.text = data.Status == EAnimalStatus.Sleep ? "Zzz" : data.Status == EAnimalStatus.Stun ? "★" : data.Status == EAnimalStatus.Exhausted ? "…" : "";
            _status.gameObject.SetActive(_status.text.Length > 0);
        }
        private void OnEmote(AnimalEmoteEvent e)
        {
            if (e.EntityId != _animal.EntityId) return;
            // 若已挂载 WorldEmoteBubbleView 2D 卡通表情气泡，则避免头顶重复显示旧文字气泡
            if (ArenaAnimals.UI.WorldEmoteBubbleView.Instance) return;
            int id = EmoteArtLibrary.NormalizeEmoteId(e.EmoteId);
            _bubble.text = id == 5001 ? "哈!" : id == 5002 ? "呜…" : id == 5003 ? "?" : id == 5004 ? "怒!" : "赞";
            _bubbleTimer = _bubbleDuration = 1.6f; _bubble.gameObject.SetActive(true);
        }
        private void LateUpdate()
        {
            if (!_animal || !_rig) return;
            if(ArenaVisuals.ShowAmbientAnimalRings)ArenaVisuals.SetCircle(_ring, new Vector3(transform.position.x, .06f, transform.position.z), _animal.AnimalConfigId == 1001 ? 1f : .7f);
            _ring.enabled = ArenaVisuals.ShowAmbientAnimalRings && _animal.IsAlive && !_animal.IsCarried && transform.position.y > -.5f;
            if (_camera && _status) _status.transform.rotation = _camera.transform.rotation;
            if (_bubbleTimer > 0)
            {
                _bubbleTimer -= Time.deltaTime;
                if (_camera) _bubble.transform.rotation = _camera.transform.rotation;
                float t = 1 - _bubbleTimer / _bubbleDuration;
                _bubble.transform.localScale = Vector3.one * (1 + Mathf.Sin(t * 24f) * .2f * Mathf.Exp(-t * 6f));
                if (_bubbleTimer <= 0) _bubble.gameObject.SetActive(false);
            }
        }
        private void OnDestroy()
        {
            EventBus.Instance.Unsubscribe<AnimalEmoteEvent>(OnEmote); EventBus.Instance.Unsubscribe<AnimalStatusEvent>(OnStatus);
        }
    }
}
