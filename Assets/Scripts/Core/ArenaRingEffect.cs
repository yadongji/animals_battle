using UnityEngine;
namespace ArenaAnimals.Core
{
    public sealed class ArenaRingEffect : MonoBehaviour
    {
        private LineRenderer _line;
        private float _remaining, _duration, _radius;
        private Vector3 _position;
        private Color _color;
        public void Begin(Vector3 position, float radius, Color color, float duration)
        {
            if (!_line) _line = ArenaVisuals.Line("扩散线", transform, color, .07f);
            _position = new Vector3(position.x, .07f, position.z);
            _radius = radius; _color = color; _duration = _remaining = duration;
            gameObject.SetActive(true);
        }
        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0) { ArenaVisuals.Recycle(this); return; }
            float t = 1f - _remaining / _duration;
            _line.startColor = _line.endColor = new Color(_color.r, _color.g, _color.b, 1f - t);
            ArenaVisuals.SetCircle(_line, _position, _radius * Mathf.Lerp(.5f, 1f, t));
        }
    }
}
