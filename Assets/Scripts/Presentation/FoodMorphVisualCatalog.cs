using UnityEngine;
namespace ArenaAnimals.Presentation
{
    [CreateAssetMenu(menuName="ArenaAnimals/Food Morph Visual Catalog")]
    public sealed class FoodMorphVisualCatalog:ScriptableObject
    {
        [System.Serializable]public sealed class Entry{public int FoodId;public Texture2D Texture;[Range(1,2)]public float Scale=1.25f;}
        public Entry[] Foods=System.Array.Empty<Entry>();
        public Entry Find(int id){foreach(var entry in Foods)if(entry!=null&&entry.FoodId==id)return entry;return null;}
    }
}
