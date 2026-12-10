using System;
using UnityEngine;

namespace ArenaAnimals.Presentation
{
    [CreateAssetMenu(menuName = "ArenaAnimals/Animal Visual Catalog")]
    public sealed class AnimalVisualCatalog : ScriptableObject
    {
        [Serializable] public sealed class Entry { public int AnimalConfigId; public GameObject AnimalPrefab; }
        public Entry[] Animals = Array.Empty<Entry>();
        public GameObject FindPrefab(int configId)
        {
            foreach (var entry in Animals) if (entry != null && entry.AnimalConfigId == configId) return entry.AnimalPrefab;
            return null;
        }
    }
}
