using UnityEngine;

namespace ArenaAnimals.Presentation
{
    [CreateAssetMenu(menuName="ArenaAnimals/Paper Comedy Resources")]
    public sealed class PaperComedyResources:ScriptableObject
    {
        public Material DustMaterial,PaperMaterial;
        public Mesh QuadMesh;
        public Texture2D StarTexture;
        public Texture2D CatHissBody,PupilTexture;
        public Texture2D PandaRollBody;
    }
}
