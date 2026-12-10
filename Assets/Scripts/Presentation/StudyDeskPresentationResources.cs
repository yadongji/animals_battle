using UnityEngine;
namespace ArenaAnimals.Presentation
{
    [CreateAssetMenu(menuName="ArenaAnimals/Study Desk Presentation Resources")]
    public sealed class StudyDeskPresentationResources:ScriptableObject
    {
        public Texture2D RedCross,PaintSplash,WoodGrain,GridPaper,BookSpines,Pencil,PaintTube,Eraser,WeakFace;
        public Material PaperMaterial;
        public Material ErasureMaterial;
        public Material StainStencilMaterial;
        public Mesh QuadMesh;
        private static StudyDeskPresentationResources _current;
        public static StudyDeskPresentationResources Current=>_current?_current:(_current=Resources.Load<StudyDeskPresentationResources>("StudyDeskPresentationResources"));
    }
}
