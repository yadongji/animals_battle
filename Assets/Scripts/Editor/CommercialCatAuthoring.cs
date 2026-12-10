#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Presentation;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
 public static class CommercialCatAuthoring
 {
  public const string Folder="Assets/GameAssets/Paper/CommercialCat",SetPath="Assets/Resources/CommercialCatParts.asset",FatFolder="Assets/GameAssets/Paper/CommercialCatFat",FatSetPath="Assets/Resources/CommercialCatFatParts.asset";
  [MenuItem("ArenaAnimals/Commercial Cat/Extract Atlases And Apply Default Skin")]
  public static void ExtractAndApply()
  {
   if(EditorApplication.isPlayingOrWillChangePlaymode)throw new System.InvalidOperationException("Run the offline cutter outside Play mode");
   const string restSource="ArtReferences/Cat/Cat_RestBall_v1.png";if(File.Exists(restSource)){CommercialPandaAtlasUtility.ExportCatRestBall(restSource,Folder+"/Cat_RestBall.png");AssetDatabase.Refresh();Import(Folder+"/Cat_RestBall.png");}
   var slim=ExtractStandingDefault();if(!AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(FatSetPath))ExtractVariant("ArtReferences/Cat/Skins/FatOrange",FatFolder,FatSetPath,true);
   const string afterimagePath="Assets/Resources/CatAfterimage.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(afterimagePath)){var shader=Shader.Find("ArenaAnimals/PaperAfterimage");if(!shader)throw new System.Exception("Missing PaperAfterimage shader");AssetDatabase.CreateAsset(new Material(shader),afterimagePath);}
   var skin=AssetDatabase.LoadAssetAtPath<AnimalSkinProfile>("Assets/Resources/Skins/Default_1004.asset");if(!skin)throw new System.Exception("Default cat skin missing");skin.LayeredParts=slim;EditorUtility.SetDirty(skin);
   if(!AssetDatabase.LoadAssetAtPath<CatCombatTuning>("Assets/Resources/CatCombatTuning.asset"))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CatCombatTuning>(),"Assets/Resources/CatCombatTuning.asset");EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<CatCombatTuning>("Assets/Resources/CatCombatTuning.asset"));AssetDatabase.SaveAssets();
  }
  private static LayeredPaperPartSet ExtractStandingDefault()
  {
   Directory.CreateDirectory(Folder);var manifest=CommercialPandaAtlasUtility.ExportChibiRoundCat("ArtReferences/Cat/Cat_Cel_ChibiRoundHead_v6.png","ArtReferences/Cat/Cat_Cel_PureRoundHead_Expressions_8_v5.png",Folder);AssetDatabase.Refresh();foreach(string file in Directory.GetFiles(Folder,"*.png"))Import(file);
   var set=AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(SetPath);if(!set){set=ScriptableObject.CreateInstance<LayeredPaperPartSet>();AssetDatabase.CreateAsset(set,SetPath);}
   foreach(var old in new[]{set.CatFrontUpper,set.CatFrontLower,set.CatHindThigh,set.CatHindShin}){old.Texture=null;old.Sprite=null;old.ContactHull=System.Array.Empty<Vector2>();}
   set.ArtId="commercial_cat_1004_cel_v1";set.ReferenceSize=new Vector2(1.65f,1.7f);set.Quadruped=false;set.UseArticulatedCat=false;set.UseFullHeadExpressions=true;set.UseAuthoredLimbAnchors=true;set.LightingCeiling=1;set.EnableBossAccessories=false;
   Texture2D Texture(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/"+name+".png");
   void Part(LayeredPaperPart p,string name,Vector3 position,Vector2 size){p.Texture=Texture(name);p.Sprite=AssetDatabase.LoadAssetAtPath<Sprite>(Folder+"/"+name+".png");p.Position=position;p.Size=size;p.ContactHull=System.Array.Empty<Vector2>();}
   Part(set.Belly,"Belly",new Vector3(0,.22f,-.008f),new Vector2(1.08f,.94f));
   float collar=CommercialPandaAtlasUtility.CatCenterTopUV(Folder+"/Belly.png"),chin=CommercialPandaAtlasUtility.CatCenterBottomUV(Folder+"/Head_Normal.png");
   Part(set.Head,"Head_Blank",new Vector3(0,set.Belly.Position.y+set.Belly.Size.y*collar-.012f-.96f*chin,-.014f),new Vector2(.96f,.96f));
   void Arm(LayeredPaperPart p,string name,float side,float z){Part(p,name,Vector3.zero,new Vector2(.68f,.62f));p.ShoulderUV=side<0?new Vector2(.77f,1f):new Vector2(.23f,1f);p.GripUV=side<0?new Vector2(.23f,.18f):new Vector2(.77f,.18f);var delta=Vector2.Scale(p.ShoulderUV-p.GripUV,p.Size);p.Position=new Vector3(side*.30f-delta.x,set.Belly.Position.y+set.Belly.Size.y*collar-.04f-delta.y,z);}
   Arm(set.ArmL,"ArmL",-1,.004f);Arm(set.ArmR,"ArmR",1,.005f);
   void Leg(LayeredPaperPart p,string name,float x,float z){Part(p,name,new Vector3(x,0,z),new Vector2(.39f,.37f));p.Position.y=.008f-CommercialPandaAtlasUtility.CatFootBottomUV(Folder+"/"+name+".png")*p.Size.y;p.ContactHull=CommercialPandaAtlasUtility.CatContactHull(Folder+"/"+name+".png");}
   Leg(set.LegL,"LegL",-.23f,.006f);Leg(set.LegR,"LegR",.23f,.007f);Part(set.Tail,"Tail",new Vector3(.43f,.28f,.014f),new Vector2(.45f,.92f));
   set.HairTuft.Texture=null;set.HairTuft.Sprite=null;set.HeadCrownY=CommercialPandaAtlasUtility.CatCenterCrownUV(Folder+"/Head_Blank.png");
   set.FullHeads.Normal=Texture("Head_Normal");set.FullHeads.AttackOrSmug=Texture("Head_SlapAttack");set.FullHeads.LaserHypnosis=Texture("Head_LaserHypnosis");set.FullHeads.Exhausted=Texture("Head_Exhausted");set.FullHeads.Hiss=Texture("Head_HissSpike");set.FullHeads.DizzyHollow=Texture("Head_DizzyHollow");set.FullHeads.HeadacheSquint=Texture("Head_HeadacheSquint");set.FullHeads.CrushedPeek=Texture("Head_CrushedBlank");set.FullHeads.ScaredOrLifted=set.FullHeads.Hiss;set.FullHeads.Sleep=set.FullHeads.Normal;
   set.LeftPupilUV=manifest.LeftPupilUV;set.RightPupilUV=manifest.RightPupilUV;set.PupilSize=new Vector2(.035f,.045f);set.PupilOrbitRadius=.012f;set.RestBallTexture=Texture("Cat_RestBall");set.RestBallSize=new Vector2(1.35f,1.24f);set.RestBallBottomUV=CommercialPandaAtlasUtility.CatFootBottomUV(Folder+"/Cat_RestBall.png");set.BellyWalkLag=.02f;set.BellyVerticalLag=.012f;set.BellyWalkSquash=.018f;set.BellyArcUpper=null;set.BellyArcLower=null;set.Faces=AssetDatabase.LoadAssetAtPath<FaceExpressionSet>("Assets/GameAssets/Paper/Faces/Face_Cat.asset");EditorUtility.SetDirty(set);return set;
  }
  private static LayeredPaperPartSet ExtractVariant(string source,string folder,string path,bool fat)
  {
   Directory.CreateDirectory(folder);var manifest=fat?CommercialPandaAtlasUtility.ExportCat(source+"/Cat_Cel_CharacterSheet_v1.png",source+"/Cat_Cel_HeadExpressions_8_v1.png",folder):CommercialPandaAtlasUtility.ExportPureRoundCat(source+"/Cat_Cel_PureRoundHead_Articulated_v5.png",source+"/Cat_Cel_PureRoundHead_Expressions_8_v5.png",folder);AssetDatabase.Refresh();foreach(string file in Directory.GetFiles(folder,"*.png"))Import(file);
   var set=AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(path);if(!set){set=ScriptableObject.CreateInstance<LayeredPaperPartSet>();AssetDatabase.CreateAsset(set,path);}
   set.ArtId=fat?"commercial_cat_1004_fat_orange_v1":"commercial_cat_1004_cel_v1";set.ReferenceSize=new Vector2(1.65f,1.7f);set.Quadruped=true;set.UseFullHeadExpressions=true;set.UseAuthoredLimbAnchors=true;set.LightingCeiling=1;set.EnableBossAccessories=false;
   Texture2D Texture(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(folder+"/"+name+".png");
   void Part(LayeredPaperPart part,string name,Vector3 position,Vector2 size){part.Texture=Texture(name);part.Sprite=AssetDatabase.LoadAssetAtPath<Sprite>(folder+"/"+name+".png");part.Position=position;part.Size=size;part.GripUV=new Vector2(.5f,.08f);part.ShoulderUV=new Vector2(.5f,.88f);if(name.StartsWith("Arm")||name.StartsWith("Leg")){float bottom=CommercialPandaAtlasUtility.CatFootBottomUV(folder+"/"+name+".png");part.Position.y=.012f+((name.StartsWith("Arm")?.08f:0)-bottom)*size.y;}}
   Part(set.Head,"Head_Blank",fat?new Vector3(.47f,.40f,-.014f):new Vector3(.53f,.48f,-.014f),fat?new Vector2(.90f,.82f):new Vector2(.76f,.76f));
   Part(set.Belly,"Belly",fat?new Vector3(-.08f,.20f,-.008f):new Vector3(-.10f,.24f,-.008f),fat?new Vector2(1.42f,.85f):new Vector2(1.50f,.76f));
   Part(set.ArmL,"ArmL",new Vector3(.29f,0,.004f),fat?new Vector2(.30f,.70f):new Vector2(.27f,.74f));Part(set.ArmR,"ArmR",new Vector3(.63f,0,.005f),fat?new Vector2(.30f,.70f):new Vector2(.27f,.74f));
   Part(set.LegL,"LegL",new Vector3(-.62f,0,.006f),fat?new Vector2(.35f,.48f):new Vector2(.33f,.68f));Part(set.LegR,"LegR",new Vector3(-.27f,0,.007f),fat?new Vector2(.35f,.48f):new Vector2(.33f,.68f));
   Part(set.Tail,"Tail",new Vector3(-.72f,.48f,.014f),fat?new Vector2(.48f,1.12f):new Vector2(.40f,1.22f));Part(set.HairTuft,"HairTuft",Vector3.zero,fat?new Vector2(.16f,.16f):new Vector2(.14f,.17f));
   set.HeadCrownY=.87f;set.HairTuft.Position=new Vector3(0,set.Head.Size.y*CommercialPandaAtlasUtility.CatCenterCrownUV(folder+"/Head_Blank.png")-.006f,-.001f);set.HairTuft.GripUV=new Vector2(.5f,.16f);
   set.UprightLegLPosition=new Vector3(-.23f,set.LegL.Position.y,.006f);set.UprightLegRPosition=new Vector3(.23f,set.LegR.Position.y,.007f);set.UprightTailPosition=new Vector3(-.32f,.34f,.014f);set.UprightTailScale=new Vector2(.72f,.78f);set.UprightHeadPosition=new Vector3(0,.98f,-.014f);set.UprightBellyPosition=new Vector3(0,.35f,-.008f);set.UprightShoulderL=new Vector3(-.35f,1.20f,.004f);set.UprightShoulderR=new Vector3(.35f,1.20f,.005f);
   set.UseArticulatedCat=!fat;
   if(!fat)
   {
    set.Head.Position=new Vector3(.40f,.62f,-.020f);set.Head.Size=new Vector2(1.05f,1.05f);set.HeadCrownY=CommercialPandaAtlasUtility.CatCenterCrownUV(folder+"/Head_Blank.png");
    set.Belly.Position=new Vector3(-.48f,.37f,0);set.Belly.Size=new Vector2(1.30f,1.02f);set.TorsoArtOffset=new Vector3(.20f,0,0);
    void Segment(LayeredPaperPart part,string name,Vector2 size,Vector2 proximal,Vector2 distal){part.Texture=Texture(name);part.Sprite=AssetDatabase.LoadAssetAtPath<Sprite>(folder+"/"+name+".png");part.Size=size;part.ShoulderUV=proximal;part.GripUV=distal;}
    Segment(set.CatFrontUpper,"NearFrontUpper",new Vector2(.60f,.57f),CommercialPandaAtlasUtility.CatJointUV(0,false),CommercialPandaAtlasUtility.CatJointUV(0,true));
    Segment(set.CatFrontLower,"NearFrontLower",new Vector2(.54f,.55f),CommercialPandaAtlasUtility.CatJointUV(1,false),CommercialPandaAtlasUtility.CatJointUV(1,true));
    Segment(set.CatHindThigh,"NearHindThigh",new Vector2(.53f,.54f),CommercialPandaAtlasUtility.CatJointUV(2,false),CommercialPandaAtlasUtility.CatJointUV(2,true));
    Segment(set.CatHindShin,"NearHindShin",new Vector2(.73f,.76f),CommercialPandaAtlasUtility.CatJointUV(3,false),CommercialPandaAtlasUtility.CatJointUV(3,true));
    set.CatFrontUpper.Position=new Vector3(0,0,-.011f);set.CatFrontLower.Position=new Vector3(0,0,-.010f);set.CatHindThigh.Position=new Vector3(0,0,-.011f);set.CatHindShin.Position=new Vector3(0,0,-.010f);
    set.CatFrontLower.ContactHull=CommercialPandaAtlasUtility.CatContactHull(folder+"/NearFrontLower.png");set.CatHindShin.ContactHull=CommercialPandaAtlasUtility.CatContactHull(folder+"/NearHindShin.png");
    set.CatFrontShoulder=new Vector3(.28f,.96f,-.011f);set.CatFarFrontShoulder=new Vector3(.13f,.96f,.008f);set.CatHindHip=new Vector3(-.66f,.82f,-.011f);set.CatFarHindHip=new Vector3(-.49f,.82f,.010f);set.CatFootRestX=new Vector4(.38f,.14f,-.70f,-.47f);set.FarLegTint=.85f;set.Tail.Position=new Vector3(-.78f,.68f,.014f);set.Tail.Size=new Vector2(.43f,1.25f);
    void Legacy(LayeredPaperPart part,LayeredPaperPart segment,Vector3 point){part.Texture=segment.Texture;part.Sprite=segment.Sprite;part.Size=segment.Size;part.ShoulderUV=segment.ShoulderUV;part.GripUV=segment.GripUV;part.Position=point;}
    Legacy(set.ArmL,set.CatFrontUpper,set.CatFrontShoulder);Legacy(set.ArmR,set.CatFrontUpper,set.CatFarFrontShoulder);Legacy(set.LegL,set.CatHindThigh,set.CatHindHip);Legacy(set.LegR,set.CatHindThigh,set.CatFarHindHip);
    set.HairTuft.Texture=null;set.HairTuft.Sprite=null;set.UprightBellyPosition=new Vector3(.14f,.45f,0);set.UprightHeadPosition=new Vector3(.04f,1.12f,-.020f);set.UprightShoulderL=new Vector3(-.19f,1.22f,-.011f);set.UprightShoulderR=new Vector3(.24f,1.22f,.008f);set.UprightLegLPosition=new Vector3(-.17f,.48f,-.011f);set.UprightLegRPosition=new Vector3(.17f,.48f,.010f);set.UprightTailPosition=new Vector3(-.29f,.45f,.014f);set.UprightTailScale=new Vector2(.85f,.85f);
   }
   string restFolder=fat?FatFolder:Folder;set.RestBallTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(restFolder+"/Cat_RestBall.png");set.RestBallSize=fat?new Vector2(1.48f,1.34f):new Vector2(1.35f,1.24f);if(set.RestBallTexture)set.RestBallBottomUV=CommercialPandaAtlasUtility.CatFootBottomUV(restFolder+"/Cat_RestBall.png");
   set.FullHeads.Normal=Texture("Head_Normal");set.FullHeads.AttackOrSmug=Texture("Head_SlapAttack");set.FullHeads.LaserHypnosis=Texture("Head_LaserHypnosis");set.FullHeads.Exhausted=Texture("Head_Exhausted");set.FullHeads.Hiss=Texture("Head_HissSpike");set.FullHeads.DizzyHollow=Texture("Head_DizzyHollow");set.FullHeads.HeadacheSquint=Texture("Head_HeadacheSquint");set.FullHeads.CrushedPeek=Texture("Head_CrushedBlank");set.FullHeads.ScaredOrLifted=set.FullHeads.Hiss;set.FullHeads.Sleep=set.FullHeads.Normal;
   set.LeftPupilUV=manifest.LeftPupilUV;set.RightPupilUV=manifest.RightPupilUV;set.PupilSize=new Vector2(.035f,.045f);set.PupilOrbitRadius=.012f;set.Faces=AssetDatabase.LoadAssetAtPath<FaceExpressionSet>("Assets/GameAssets/Paper/Faces/Face_Cat.asset");set.BellyWalkLag=.035f;set.BellyVerticalLag=.018f;set.BellyWalkSquash=.025f;set.HairWalkAngle=9;set.HairDamping=.35f;EditorUtility.SetDirty(set);return set;
  }
  private static void Import(string path)
  {
   var importer=(TextureImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=512;importer.alphaIsTransparency=true;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.mipmapEnabled=true;
   var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;settings.spriteAlignment=(int)SpriteAlignment.BottomCenter;settings.spritePivot=new Vector2(.5f,0);importer.SetTextureSettings(settings);importer.SaveAndReimport();
  }
  [System.Serializable]private sealed class Audit{public bool passed=true;public string[] checks;}
  [MenuItem("ArenaAnimals/Commercial Cat/Validate Cut Assets")]
  public static void Validate(){var checks=new System.Collections.Generic.List<string>(CommercialPandaAtlasUtility.ValidateChibiCat(Folder));checks.AddRange(CommercialPandaAtlasUtility.ValidateCat(FatFolder));Directory.CreateDirectory("Artifacts/cat-mobility-skins-20261208");File.WriteAllText("Artifacts/cat-mobility-skins-20261208/asset-audit.json",JsonUtility.ToJson(new Audit{checks=checks.ToArray()},true));}
  public static void PrepareAndBuild(){ExtractAndApply();Validate();StudyDeskAuthoring.EnsureAssets();SteamReleaseValidationBuild.BuildAll();}
 }
}
#endif






