using System;
using UnityEngine;
namespace ArenaAnimals.Presentation
{
    [Serializable]public sealed class LayeredPaperPart
    {
        public Texture2D Texture;
        public Sprite Sprite;
        public Vector3 Position;
        public Vector2 Size=Vector2.one;
        public float RotationZ;
        public Vector2 GripUV=new(.5f,0),ShoulderUV=new(.5f,.8f);
        public Vector2[] ContactHull=Array.Empty<Vector2>();
        public Texture2D ResolvedTexture=>Sprite?Sprite.texture:Texture;
    }
    [CreateAssetMenu(menuName="ArenaAnimals/Layered Paper Part Set")]
    public sealed class LayeredPaperPartSet:ScriptableObject
    {
        public string ArtId="panda_sample";
        [Header("Optional four-footed cat assembly")]
        public bool Quadruped;
        [Header("Optional two-bone articulated default cat (legacy skins keep the original rig)")]
        public bool UseArticulatedCat;
        public LayeredPaperPart CatFrontUpper=new(),CatFrontLower=new(),CatHindThigh=new(),CatHindShin=new();
        public Vector3 TorsoArtOffset=new(.55f,0,0);
        public Vector3 CatFrontShoulder=new(.40f,.73f,-.006f),CatFarFrontShoulder=new(.24f,.73f,.009f),CatHindHip=new(-.65f,.58f,-.005f),CatFarHindHip=new(-.49f,.58f,.010f);
        [Header("Four paw rest X coordinates (+X is the facing direction)")]
        public Vector4 CatFootRestX=new(.48f,.27f,-.61f,-.40f);
        [Range(45,80)]public float UprightTorsoAngle=68;
        [Range(.5f,1)]public float FarLegTint=.86f;
        public Vector3 UprightLegLPosition=new(-.23f,0,.006f),UprightLegRPosition=new(.23f,0,.007f),UprightTailPosition=new(-.32f,.34f,.014f);
        public Vector2 UprightTailScale=new(.72f,.78f);
        [Header("Optional curled cat rest sprite")]
        public Texture2D RestBallTexture;
        public Vector2 RestBallSize=new(1.35f,1.24f);
        public Vector2 RestHeadAttachUV=new(.36f,.70f);
        [Range(0,.1f)]public float RestBallBottomUV;
        public Vector3 UprightHeadPosition=new(0,.95f,-.014f),UprightBellyPosition=new(0,.18f,-.008f);
        public Vector3 UprightShoulderL=new(-.38f,1.02f,.004f),UprightShoulderR=new(.38f,1.02f,.005f);
        public Vector2 ReferenceSize=new(1.65f,1.7f);
        public LayeredPaperPart Head=new(),Belly=new(),ArmL=new(),ArmR=new(),LegL=new(),LegR=new(),Tail=new();
        public LayeredPaperPart HairTuft=new();
        [Header("Optional belly crease overlays (same canvas as Belly)")]
        public Texture2D BellyArcUpper,BellyArcLower;
        [Header("Commercial full-head pipeline")]
        public bool UseFullHeadExpressions,UseAuthoredLimbAnchors;
        [Range(.5f,8)]public float LightingCeiling=8;
        public FullHeadExpressionSet FullHeads=new();
        [Range(0,1)]public float HeadCrownY=1;
        public Vector2 LeftPupilUV=new(.35f,.55f),RightPupilUV=new(.65f,.55f);
        public Vector2 PupilSize=new(.06f,.075f);
        [Range(0,.1f)]public float PupilOrbitRadius=.018f;
        [Header("Tuft spring / independent belly flesh")]
        [Range(.5f,12)]public float HairSpringFrequency=5.5f;
        [Range(.1f,2)]public float HairDamping=.3f;
        public float HairWalkAngle=14,HairAccelerationGain=1.5f;
        [Range(0,.15f)]public float BellyVerticalLag=.025f,BellyWalkSquash=.04f;
        [Header("Optional replaceable boss paper props")]
        public bool EnableBossAccessories;
        public Texture2D BossSunglassesIntact,BossSunglassesBroken,BossCigarIntact,BossCigarBroken;
        public Texture2D BossBriefcaseIntact,BossBriefcaseBroken;
        public Vector2 BriefcaseSize=new(.46f,.40f);
        public Vector3 BriefcaseOffset=new(0,-.36f,-.016f);
        public Vector2 SunglassesUV=new(.5f,.57f),CigarUV=new(.57f,.37f);
        public Vector2 SunglassesSize=new(.46f,.17f),CigarSize=new(.24f,.065f);
        [Header("可选：Unity 原生可编辑关键帧动画控制器 (Ctrl+6 直接调帧)")]
        public RuntimeAnimatorController CustomAnimatorController;
        public FaceExpressionSet Faces;
        public Vector3 FacePosition=new(.04f,.72f,-.025f);
        public Vector2 FaceSize=new(1.05f,.57f);
        [Range(.5f,8)]public float BellySpringFrequency=3.4f;
        [Range(.1f,2)]public float BellyDamping=.52f;
        [Range(0,.2f)]public float BellyWalkLag=.065f;
        [Range(0,.6f)]public float DigestionInflation=.28f;
    }
    [Serializable]public sealed class FullHeadExpressionSet
    {
        public Texture2D Normal,AttackOrSmug,Sleep,HeadacheSquint,DizzyHollow,Burp,ScaredOrLifted,CrushedPeek;
        public Texture2D Hiss,Exhausted,LaserHypnosis;
        public Texture2D Resolve(EFaceExpression expression)
        {
            var texture=expression switch{
                EFaceExpression.AttackOrSmug=>AttackOrSmug,EFaceExpression.Sleep=>Sleep,
                EFaceExpression.HeadacheSquint or EFaceExpression.StunOrHurt=>HeadacheSquint,
                EFaceExpression.Retch or EFaceExpression.WeakStink=>DizzyHollow,EFaceExpression.Burp=>Burp,
                EFaceExpression.Hiss=>Hiss?Hiss:ScaredOrLifted,EFaceExpression.Exhausted=>Exhausted,EFaceExpression.LaserHypnosis=>LaserHypnosis,
                EFaceExpression.ScaredOrLifted or EFaceExpression.DriftPanic=>ScaredOrLifted,
                EFaceExpression.CrushedPeek=>CrushedPeek,_=>Normal};return texture?texture:Normal;
        }
    }
}

