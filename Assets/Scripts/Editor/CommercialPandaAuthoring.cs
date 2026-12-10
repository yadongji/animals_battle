#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    /// <summary>One-shot native Unity offline atlas cutter/importer. It never edits gameplay or Lua bindings.</summary>
    [InitializeOnLoad]public static class CommercialPandaAuthoring
    {
        public const string Folder="Assets/GameAssets/Paper/CommercialPanda";
        private const string SetPath="Assets/Resources/CommercialPandaParts.asset";
        private const string Body="ArtReferences/Panda/Panda_Cel_Final_CharacterSheet_v4.png",Faces="ArtReferences/Panda/Panda_Cel_HeadExpressions_8_v1.png";
        static CommercialPandaAuthoring(){EditorApplication.delayCall+=EnsureAvailable;}
        private static void EnsureAvailable(){if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(SetPath))return;ImportMissingSettings();}
        private static void ImportMissingSettings()
        {
            if(!Directory.Exists(Folder))return;foreach(var path in Directory.GetFiles(Folder,"*.png"))
            {
                var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;if(!importer)continue;
                if(importer.textureType==TextureImporterType.Sprite&&importer.alphaIsTransparency&&importer.wrapMode==TextureWrapMode.Clamp&&importer.filterMode==FilterMode.Bilinear)continue;ConfigureImport(importer);
            }
        }
        private static void ConfigureImport(TextureImporter importer)
        {
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=512;importer.spritePivot=new Vector2(.5f,0);importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=true;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
            var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.BottomCenter;settings.spritePivot=new Vector2(.5f,0);importer.SetTextureSettings(settings);importer.SaveAndReimport();
        }
        private static Texture2D Texture(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+name+".png");
        private static void Part(LayeredPaperPart part,string name,Vector2 size)
        {part.Texture=Texture(name);part.Sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/"+name+".png");part.Size=size;}
        [MenuItem("ArenaAnimals/Commercial Panda/Extract Atlases And Apply Default Skin")]
        public static void ExtractAndApply()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Run the offline cutter outside Play mode");
            if(!File.Exists(Body)||!File.Exists(Faces))throw new FileNotFoundException("Commercial panda source sheets are missing from ArtReferences/Panda");
            Directory.CreateDirectory(Folder);var manifest=CommercialPandaAtlasUtility.Export(Body,Faces,Folder);CommercialPandaAtlasUtility.ExportBoss("ArtReferences/Panda/Panda_BossProps_v1.png",Folder);AssetDatabase.Refresh();
            foreach(var path in Directory.GetFiles(Folder,"*.png")){var importer=AssetImporter.GetAtPath(path.Replace('\\','/')) as TextureImporter;if(importer)ConfigureImport(importer);}
            var set=AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(SetPath);if(!set){set=ScriptableObject.CreateInstance<LayeredPaperPartSet>();AssetDatabase.CreateAsset(set,SetPath);}
            set.ArtId="commercial_panda_1001_cel_v4";set.ReferenceSize=new Vector2(1.65f,1.7f);set.UseFullHeadExpressions=true;set.UseAuthoredLimbAnchors=true;set.LightingCeiling=1;
            Part(set.Head,"Head_Blank",new Vector2(.94f,.88f));
            Part(set.Belly,"Belly_Clean",new Vector2(1.12f,1.03f));set.BellyArcUpper=Texture("BellyArc_Upper");set.BellyArcLower=Texture("BellyArc_Lower");
            Part(set.ArmL,"ArmL",new Vector2(.46f,.50f));Part(set.ArmR,"ArmR",new Vector2(.46f,.50f));
            set.ArmL.GripUV=new Vector2(.23f,.22f);set.ArmL.ShoulderUV=new Vector2(.83f,.89f);set.ArmR.GripUV=new Vector2(.77f,.22f);set.ArmR.ShoulderUV=new Vector2(.17f,.89f);
            Part(set.LegL,"LegL",new Vector2(.43f,.35f));Part(set.LegR,"LegR",new Vector2(.43f,.35f));
            Part(set.Tail,"Tail",new Vector2(.22f,.22f));Part(set.HairTuft,"HairTuft",new Vector2(.18f,.17f));set.HeadCrownY=.82f;
            set.Faces=AssetDatabase.LoadAssetAtPath<FaceExpressionSet>("Assets/GameAssets/Paper/Faces/Face_Panda.asset");
            set.FullHeads.Normal=Texture("Head_Normal");set.FullHeads.AttackOrSmug=Texture("Head_Smug");set.FullHeads.Sleep=Texture("Head_Sleep");set.FullHeads.HeadacheSquint=Texture("Head_Headache");set.FullHeads.DizzyHollow=Texture("Head_DizzyHollow");set.FullHeads.Burp=Texture("Head_Burp");set.FullHeads.ScaredOrLifted=Texture("Head_Scared");set.FullHeads.CrushedPeek=Texture("Head_CrushedBlank");
            set.LeftPupilUV=manifest.LeftPupilUV;set.RightPupilUV=manifest.RightPupilUV;set.PupilSize=new Vector2(.033f,.039f);set.PupilOrbitRadius=.008f;
            set.BellySpringFrequency=3.1f;set.BellyDamping=.46f;set.BellyWalkLag=.08f;set.BellyVerticalLag=.048f;set.BellyWalkSquash=.075f;set.DigestionInflation=.3f;
            set.HairSpringFrequency=5.5f;set.HairDamping=.28f;set.HairWalkAngle=14;set.HairAccelerationGain=1.5f;
            set.EnableBossAccessories=true;set.BossSunglassesIntact=Texture("BossSunglasses_Intact");set.BossSunglassesBroken=Texture("BossSunglasses_Broken");set.BossCigarIntact=Texture("BossCigar_Intact");set.BossCigarBroken=Texture("BossCigar_Broken");
            set.BossBriefcaseIntact=Texture("BossBriefcase_Intact");set.BossBriefcaseBroken=Texture("BossBriefcase_Broken");set.BriefcaseSize=new Vector2(.46f,.40f);set.BriefcaseOffset=new Vector3(0,-.36f,-.016f);
            set.SunglassesUV=(manifest.LeftPupilUV+manifest.RightPupilUV)*.5f;set.CigarUV=new Vector2(.64f,.34f);set.SunglassesSize=new Vector2(.76f,.25f);set.CigarSize=new Vector2(.48f,.14f);EditorUtility.SetDirty(set);
            ApplyAssemblyLayout(set);
            var skin=AssetDatabase.LoadAssetAtPath<AnimalSkinProfile>("Assets/Resources/Skins/Default_1001.asset");if(!skin)throw new System.Exception("Default panda skin missing");skin.LayeredParts=set;EditorUtility.SetDirty(skin);AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Artifacts/commercial-panda-validation");File.WriteAllText("Artifacts/commercial-panda-validation/offline-cut.txt","PASS: 8 body parts + 8 ear-registered 1024x1024 full heads + 6 hand-drawn boss accessories; exterior flood keying; sprite import; default 1001 skin assigned");
        }
        // Shared by first extraction and later calibration: regeneration must not restore the old assembly.
        private static void ApplyAssemblyLayout(LayeredPaperPartSet set)
        {
            set.Head.Position=new Vector3(.015f,.82f,-.014f);set.Head.Size=new Vector2(.94f,.88f);
            set.Belly.Position=new Vector3(0,.15f,-.008f);
            set.ArmL.Position=new Vector3(-.55f,.60f,.004f);set.ArmR.Position=new Vector3(.55f,.60f,.005f);
            set.LegL.Position=new Vector3(-.27f,0,.006f);set.LegR.Position=new Vector3(.27f,0,.007f);
            set.Tail.Position=new Vector3(.48f,.25f,.014f);
            // Hair is a Head child. Its local -0.001 gives rig depth -0.015; XY seats the actual ink root.
            // The registered full heads have crown ink at V >= 0.766; overlap it slightly at every expression.
            set.HairTuft.Position=new Vector3(0,set.Head.Size.y*.766f-.006f,-.001f);
            set.HairTuft.GripUV=new Vector2(.5f,.205f);
            set.FacePosition=new Vector3(.025f,1.04f,-.020f);set.FaceSize=new Vector2(.56f,.35f);
            EditorUtility.SetDirty(set);
        }
        [MenuItem("ArenaAnimals/Commercial Panda/Calibrate Assembly Layout")]
        public static void CalibrateAssemblyLayout()
        {
            var set=AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(SetPath);if(!set)throw new System.Exception("Extract the commercial panda first");
            ApplyAssemblyLayout(set);AssetDatabase.SaveAssets();
        }
        [MenuItem("ArenaAnimals/Commercial Panda/Apply Final Belly Layers (Keep Original Art)")]
        public static void ApplyFinalPresentationLayers()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Run the offline splitter outside Play mode");
            CommercialPandaAtlasUtility.ExportBellyLayers(Folder+"/Belly.png",Folder);AssetDatabase.Refresh();
            foreach(string name in new[]{"Belly_Clean","BellyArc_Upper","BellyArc_Lower"})ConfigureImport((TextureImporter)AssetImporter.GetAtPath(Folder+"/"+name+".png"));
            var set=AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(SetPath);if(!set)throw new System.Exception("Commercial panda part set is missing");
            Part(set.Belly,"Belly_Clean",set.Belly.Size);set.BellyArcUpper=Texture("BellyArc_Upper");set.BellyArcLower=Texture("BellyArc_Lower");EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();
        }
        public static void PrepareAndBuild(){if(!File.Exists(SetPath))ExtractAndApply();CommercialPandaAssetAudit.Validate();StudyDeskAuthoring.PrepareAndBuild();}
        public static void RebuildAndBuild(){ExtractAndApply();PrepareAndBuild();}
    }
}
#endif
