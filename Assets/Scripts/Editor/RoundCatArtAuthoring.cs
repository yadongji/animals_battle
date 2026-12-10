#if UNITY_EDITOR
using System.IO;
using UnityEditor;
namespace ArenaAnimals.Editor
{
    public static class RoundCatArtAuthoring
    {
        [MenuItem("ArenaAnimals/Commercial Cat/Apply Generated Hollow Cheeks And Flat Source Mattes")]
        public static void ApplyGeneratedRefinements()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Offline only");
            const string root="ArtReferences/Cat/",target=root+"Cat_Cel_RoundHead_Expressions_8_v2.png",original=root+"Edits/RoundHead_BeforeHollow.png",candidate=root+"Edits/RoundHead_HollowCandidate.png";
            if(!File.Exists(original))File.Copy(target,original);
            CommercialPandaAtlasUtility.ApplyRoundCatHollowRefinement(original,candidate,target,root+"Cat_Cel_ArticulatedParts_v3.png",root+"Cat_RestBall_v1.png");
        }
        public static void PrepareAndBuild(){ApplyGeneratedRefinements();CommercialCatAuthoring.PrepareAndBuild();}
    }
}
#endif
