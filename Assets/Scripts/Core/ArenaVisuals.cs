using System.Collections.Generic;
using UnityEngine;

namespace ArenaAnimals.Core
{
    public static class ArenaVisuals
    {
        private static readonly Dictionary<Color, Material> Materials = new();
        private static readonly Queue<ArenaRingEffect> Effects = new();
        private static Material _lineMaterial;
        // Diagnostic opt-in only. Action telegraphs/throw prediction are unaffected.
        public static bool ShowAmbientAnimalRings;
        public static Material Material(Color color)
        {
            if (Materials.TryGetValue(color, out var existing) && existing) return existing;
            var material = new Material(Shader.Find("Standard")) { color = color };
            material.SetFloat("_Glossiness", .24f); Materials[color] = material; return material;
        }
        public static GameObject Primitive(string name, PrimitiveType type, Transform parent, Vector3 position, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type); go.name = name; go.transform.SetParent(parent, false);
            go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = Material(color);
            var collider = go.GetComponent<Collider>();
            collider.enabled = false;
            if (Application.isPlaying) Object.Destroy(collider); else Object.DestroyImmediate(collider);
            return go;
        }
        public static LineRenderer Line(string name, Transform parent, Color color, float width)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            if (!_lineMaterial) _lineMaterial = new Material(Shader.Find("Sprites/Default"));
            line.sharedMaterial = _lineMaterial; line.startColor = line.endColor = color;
            line.startWidth = line.endWidth = width; line.useWorldSpace = true;
            line.numCapVertices = 3; line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
        public static void SetCircle(LineRenderer line, Vector3 center, float radius)
        {
            line.positionCount = 49;
            for (int i = 0; i <= 48; i++)
            {
                float angle = i * Mathf.PI * 2f / 48;
                line.SetPosition(i, center + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius);
            }
        }
        public static void Ring(Vector3 position, float radius, Color color, float duration)
        {
            ArenaRingEffect effect = null;
            while (Effects.Count > 0 && !effect) effect = Effects.Dequeue();
            if (!effect) effect = new GameObject("命中波纹").AddComponent<ArenaRingEffect>();
            effect.Begin(position, radius, color, duration);
        }
        internal static void Recycle(ArenaRingEffect effect) { effect.gameObject.SetActive(false); Effects.Enqueue(effect); }
    }
}
