using UnityEngine;
using ArenaAnimals.Core;

namespace ArenaAnimals.UI
{
    // Pure world-space rendering of EventBus data. This view never retains an AnimalEntity reference.
    public sealed class CarryWindowView : MonoBehaviour
    {
        private readonly LineRenderer[] _tracks = new LineRenderer[6], _fills = new LineRenderer[6];
        private UIReferenceCollector _references;
        private Camera _camera;
        public void Initialize()
        {
            _references = gameObject.AddComponent<UIReferenceCollector>(); _camera = Camera.main;
            for (int i = 1; i < _tracks.Length; i++)
            {
                _tracks[i] = ArenaVisuals.Line("抓扔计时底条_" + i, transform, new Color(.16f, .2f, .25f), .14f);
                _fills[i] = ArenaVisuals.Line("抓扔剩余时间_" + i, transform, new Color(1f, .78f, .22f), .1f);
                _tracks[i].positionCount = _fills[i].positionCount = 2;
                _tracks[i].enabled = _fills[i].enabled = false;
                _references.Register("Track" + i, _tracks[i]); _references.Register("Fill" + i, _fills[i]);
            }
            EventBus.Instance.Subscribe<CarryWindowEvent>(OnWindow);
            EventBus.Instance.Subscribe<ArenaControlRequest>(OnReset);
        }
        private void OnWindow(CarryWindowEvent data)
        {
            if (data.HolderId < 1 || data.HolderId >= _tracks.Length) return;
            var track = _tracks[data.HolderId]; var fill = _fills[data.HolderId];
            track.enabled = fill.enabled = data.Active;
            if (!data.Active) return;
            Vector3 right = _camera ? _camera.transform.right : Vector3.right;
            Vector3 towardCamera = _camera ? -_camera.transform.forward * .015f : Vector3.zero;
            Vector3 left = data.WorldPosition - right * .55f;
            track.SetPosition(0, left); track.SetPosition(1, left + right * 1.1f);
            fill.SetPosition(0, left + towardCamera);
            fill.SetPosition(1, left + towardCamera + right * (1.1f * Mathf.Clamp01(data.Remaining / Mathf.Max(.01f, data.Duration))));
            fill.startColor = fill.endColor = data.Remaining < .25f ? new Color(1f, .28f, .18f) : new Color(1f, .78f, .22f);
        }
        private void OnReset(ArenaControlRequest request)
        {
            for (int i = 1; i < _tracks.Length; i++) _tracks[i].enabled = _fills[i].enabled = false;
        }
        private void OnDestroy()
        {
            EventBus.Instance.Unsubscribe<CarryWindowEvent>(OnWindow);
            EventBus.Instance.Unsubscribe<ArenaControlRequest>(OnReset);
        }
    }
}
