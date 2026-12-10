using System;
using UnityEngine;

namespace ArenaAnimals.Presentation
{
    [CreateAssetMenu(menuName = "ArenaAnimals/Paper Item Visual Catalog")]
    public sealed class PaperItemVisualCatalog : ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public int ItemConfigId;
            public Texture2D Texture;
            public Vector2 Size = Vector2.one;
        }
        public Material PaperMaterial, TrailMaterial;
        public Mesh QuadMesh;
        public Entry[] Items = Array.Empty<Entry>();
        public Entry Find(int id) { foreach (var entry in Items) if (entry != null && entry.ItemConfigId == id) return entry; return null; }
    }
}
