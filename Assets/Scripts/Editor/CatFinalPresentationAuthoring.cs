#if UNITY_EDITOR
using System.IO;
using UnityEditor;
namespace ArenaAnimals.Editor
{
    public static class CatFinalPresentationAuthoring
    {
        [MenuItem("ArenaAnimals/Commercial Cat/Apply Two Final Generated Face Edits")]
        public static void ApplyFaceEdits()
        {
            const string folder="ArtReferences/Cat/";
            CommercialPandaAtlasUtility.MergeCatFaceEdits(folder+"Edits/Cat_Heads_BeforeWildSprintRest.png",folder+"Edits/Cat_Heads_Wild_RedLaser_imagegen.png",folder+"Cat_Cel_HeadExpressions_8_v1.png",folder+"Cat_FinalExpressionEditAudit.json");
            AssetDatabase.Refresh();
        }
        public static void PrepareAndBuild(){ApplyFaceEdits();CommercialCatAuthoring.PrepareAndBuild();}
    }
}
#endif
