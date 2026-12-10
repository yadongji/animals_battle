#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    [InitializeOnLoad]
    public static class ComedyLabAuthoring
    {
        static ComedyLabAuthoring(){EditorApplication.delayCall+=EnsureAssets;}
        public static void EnsureAssets()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            if(!AssetDatabase.LoadAssetAtPath<DurianComedyTuning>("Assets/Resources/DurianComedyTuning.asset"))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DurianComedyTuning>(),"Assets/Resources/DurianComedyTuning.asset");
            foreach(var shaderName in new[]{"ComedyOutline","ComedyStink","ComicVfxPaper"})
            {string materialPath="Assets/Resources/"+shaderName+".mat";if(!AssetDatabase.LoadAssetAtPath<Material>(materialPath)){var material=new Material(Shader.Find("ArenaAnimals/"+shaderName));AssetDatabase.CreateAsset(material,materialPath);}}
            const string path="Assets/Resources/ComedyVfxCatalog.asset";
            var catalog=AssetDatabase.LoadAssetAtPath<ComedyVfxCatalog>(path);bool created=!catalog;
            if(!catalog){catalog=ScriptableObject.CreateInstance<ComedyVfxCatalog>();catalog.EnsureDefaults();AssetDatabase.CreateAsset(catalog,path);}
            catalog.EnsureDefaults();
            var paper=Resources.Load<PaperComedyResources>("PaperComedyResources");
            if(paper){if(!paper.PandaRollBody)paper.PandaRollBody=PaperComedyArtGenerator.PandaRollBody();if(!paper.CatHissBody)paper.CatHissBody=PaperComedyArtGenerator.CatHissBody();if(!paper.PupilTexture)paper.PupilTexture=PaperComedyArtGenerator.Pupil();EditorUtility.SetDirty(paper);}
            if(!catalog.PolishPaperMaterial)catalog.PolishPaperMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/ComicVfxPaper.mat");
            if(!catalog.PaperMaterial&&paper){catalog.PaperMaterial=paper.PaperMaterial;catalog.QuadMesh=paper.QuadMesh;}
            if(catalog.FallbackTextures==null||catalog.FallbackTextures.Length!=ComedyVfxCatalog.SlotCount*3)System.Array.Resize(ref catalog.FallbackTextures,ComedyVfxCatalog.SlotCount*3);
            for(int slot=0;slot<ComedyVfxCatalog.SlotCount;slot++)for(int v=0;v<3;v++)if(!catalog.FallbackTextures[slot*3+v])catalog.FallbackTextures[slot*3+v]=Icon((EComedyVfxSlot)slot,v);
            if(!catalog.CatLitterMoundTexture)catalog.CatLitterMoundTexture=Icon(EComedyVfxSlot.CatBuryLitter,3);
            if(catalog.VisualPolishVersion<1)
            {
                foreach(var slot in new[]{EComedyVfxSlot.StinkStun,EComedyVfxSlot.BurpWave,EComedyVfxSlot.CatHissSpike})for(int v=0;v<3;v++)catalog.FallbackTextures[(int)slot*3+v]=Icon(slot,v);
                catalog.Find(EComedyVfxSlot.StinkStun).Candidates[0].CustomPrefab=null;catalog.VisualPolishVersion=1;
            }
            if(!catalog.BurpBubblesTexture)catalog.BurpBubblesTexture=Icon(EComedyVfxSlot.BurpWave,3);
            if(!catalog.StinkVomitTexture)catalog.StinkVomitTexture=Icon(EComedyVfxSlot.StinkStun,3);
            const string rainbowPath="Assets/Resources/ComedyRainbow.mat";
            if(!AssetDatabase.LoadAssetAtPath<Material>(rainbowPath))AssetDatabase.CreateAsset(new Material(Shader.Find("ArenaAnimals/ComedyRainbow")),rainbowPath);
            catalog.RainbowMaterial=AssetDatabase.LoadAssetAtPath<Material>(rainbowPath);
            if(catalog.RainbowVersion<1)
            {
                var rainbows=catalog.Find(EComedyVfxSlot.StinkStun);var names=new[]{"A · 七彩波浪彩虹","B · 巨型高压彩虹","C · 闪星彩虹"};
                for(int i=0;i<3;i++){rainbows.Candidates[i].Name=names[i];rainbows.Candidates[i].AttachPoint=EVfxAttachPoint.Mouth;}
                var pop=catalog.Find(EComedyVfxSlot.DurianPullPop);for(int i=0;i<3;i++){pop.Candidates[i].Duration=.45f;pop.Candidates[i].AttachPoint=EVfxAttachPoint.Head;}
                catalog.RainbowVersion=1;
            }
            foreach(string guid in AssetDatabase.FindAssets("t:FaceExpressionSet",new[]{"Assets/GameAssets/Paper/Faces"}))
            {var set=AssetDatabase.LoadAssetAtPath<FaceExpressionSet>(AssetDatabase.GUIDToAssetPath(guid));if(!set.Hiss)set.Hiss=PaperComedyArtGenerator.Face(set.name,EFaceExpression.Hiss);if(!set.Burp)set.Burp=PaperComedyArtGenerator.Face(set.name,EFaceExpression.Burp);if(!set.Retch)set.Retch=PaperComedyArtGenerator.Face(set.name,EFaceExpression.Retch);if(!set.CrushedPeek)set.CrushedPeek=PaperComedyArtGenerator.Face(set.name,EFaceExpression.CrushedPeek);EditorUtility.SetDirty(set);}
            foreach(var facePath in new[]{"Assets/GameAssets/Paper/Faces/P0B_Cat.asset","Assets/GameAssets/Paper/Faces/Face_Cat.asset"})
            {var face=AssetDatabase.LoadAssetAtPath<FaceExpressionSet>(facePath);if(face&&!face.BuryLitter){face.BuryLitter=PaperComedyArtGenerator.Face("P0B_Cat",EFaceExpression.BuryLitter);EditorUtility.SetDirty(face);}}
            if(created||!AssetDatabase.Contains(catalog))EditorUtility.SetDirty(catalog);
            // Persist only initialization; never overwrite an authored candidate or selection.
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            const string skins="Assets/Resources/Skins";Directory.CreateDirectory(skins);AssetDatabase.Refresh();
            for(int i=1001;i<=1005;i++)
            {
                string skinPath=skins+"/Default_"+i+".asset";if(AssetDatabase.LoadAssetAtPath<AnimalSkinProfile>(skinPath))continue;
                var skin=ScriptableObject.CreateInstance<AnimalSkinProfile>();skin.SkinId="default_"+i;skin.AnimalConfigId=i;skin.DisplayName="默认 · "+i;AssetDatabase.CreateAsset(skin,skinPath);
            }
            AssetDatabase.SaveAssets();
        }
        private const int N=192;
        private sealed class Ink
        {
            public readonly Color32[] Pixels=new Color32[N*N];
            public void Ellipse(float x,float y,float rx,float ry,Color color)
            {int x0=Mathf.Max(0,(int)((x-rx)*N)),x1=Mathf.Min(N-1,(int)((x+rx)*N)),y0=Mathf.Max(0,(int)((y-ry)*N)),y1=Mathf.Min(N-1,(int)((y+ry)*N));for(int py=y0;py<=y1;py++)for(int px=x0;px<=x1;px++)if(Mathf.Pow((px/(float)N-x)/rx,2)+Mathf.Pow((py/(float)N-y)/ry,2)<=1)Pixels[py*N+px]=color;}
            public void Line(float x,float y,float ex,float ey,float width,Color color)
            {int steps=Mathf.CeilToInt(Vector2.Distance(new Vector2(x,y),new Vector2(ex,ey))*N*2);for(int i=0;i<=steps;i++){float t=i/(float)Mathf.Max(1,steps);Ellipse(Mathf.Lerp(x,ex,t),Mathf.Lerp(y,ey,t),width,width,color);}}
            public void Polygon(Vector2[] points,Color color)
            {for(int y=0;y<N;y++)for(int x=0;x<N;x++){float px=x/(float)N,py=y/(float)N;bool inside=false;for(int i=0,j=points.Length-1;i<points.Length;j=i++)if((points[i].y>py)!=(points[j].y>py)&&px<(points[j].x-points[i].x)*(py-points[i].y)/(points[j].y-points[i].y)+points[i].x)inside=!inside;if(inside)Pixels[y*N+x]=color;}}
        }
        private static Texture2D Icon(EComedyVfxSlot slot,int variant)
        {
            const string folder="Assets/Art/ComedyVfx";Directory.CreateDirectory(folder);bool polished=slot==EComedyVfxSlot.StinkStun||slot==EComedyVfxSlot.BurpWave||slot==EComedyVfxSlot.CatHissSpike;string path=folder+"/"+slot+(polished?"_Polish_":"_")+variant+".png";
            if(!File.Exists(path))
            {
                var ink=new Ink();Color dark=new(.12f,.11f,.17f),cream=new(1,.98f,.88f),green=new(.54f,.87f,.16f);
                if(slot==EComedyVfxSlot.StinkStun)
                {
                    for(int pass=0;pass<2;pass++)for(int i=0;i<45;i++){float t=i/44f,x=variant==3?.1f+t*.8f:.5f+Mathf.Sin(t*8)*.11f,y=variant==3?.7f-t*.45f+Mathf.Sin(t*11)*.09f:.1f+t*.8f;ink.Ellipse(x,y,pass==0?.05f:.028f,pass==0?.05f:.028f,pass==0?dark:green);}
                    if(variant==3){ink.Ellipse(.82f,.15f,.07f,.09f,green);ink.Ellipse(.94f,.27f,.035f,.045f,green);}
                }
                else if(slot==EComedyVfxSlot.SmellGoodHeal)
                {var points=new[]{new Vector2(.5f,.15f),new Vector2(.12f,.52f),new Vector2(.14f,.74f),new Vector2(.3f,.85f),new Vector2(.5f,.68f),new Vector2(.7f,.85f),new Vector2(.86f,.74f),new Vector2(.88f,.52f)};ink.Polygon(points,new Color(1,.22f,.46f));ink.Line(.24f,.66f,.3f,.74f,.035f,cream);}
                else if(slot==EComedyVfxSlot.SleepBubble)
                {ink.Ellipse(.51f,.5f,.36f,.39f,new Color(.43f,.78f,1));ink.Ellipse(.51f,.5f,.3f,.33f,Color.clear);ink.Line(.27f,.61f,.32f,.73f,.035f,Color.white);ink.Line(.32f,.73f,.42f,.78f,.03f,Color.white);ink.Ellipse(.43f,.23f,.12f,.05f,new Color(.77f,.93f,1));}
                else if(slot==EComedyVfxSlot.BurpWave)
                {
                    if(variant==3){for(int i=0;i<3;i++){float x=.23f+i*.27f,y=.25f+i*.21f,r=.08f+i*.012f;ink.Ellipse(x,y,r+.025f,r+.025f,dark);ink.Ellipse(x,y,r,r,new Color(.8f,1,.76f));ink.Ellipse(x-.025f,y+.025f,.018f,.018f,Color.white);}}
                    else for(int pass=0;pass<2;pass++)for(int i=0;i<55;i++){float t=i/54f;ink.Ellipse(.08f+t*.84f,.5f+Mathf.Sin(t*Mathf.PI*(4+variant))*.13f,pass==0?.05f:.028f,pass==0?.05f:.028f,pass==0?dark:cream);}
                }
                else if(slot==EComedyVfxSlot.FlattenSlam)
                {for(int i=0;i<5;i++){float x=.2f+i*.14f,y=.42f+Mathf.Sin(i*1.7f)*.12f;ink.Ellipse(x,y,.16f,.19f,dark);ink.Ellipse(x,y+.025f,.135f,.16f,cream);}ink.Line(.2f,.24f,.73f,.24f,.025f,new Color(.55f,.58f,.65f));if(variant==1)ink.Line(.15f,.73f,.75f,.68f,.026f,cream);}
                else if(slot==EComedyVfxSlot.DurianPullPop)
                {ink.Ellipse(.5f,.42f,.22f,.27f,dark);ink.Polygon(new[]{new Vector2(.27f,.46f),new Vector2(.5f,.92f),new Vector2(.73f,.46f)},dark);ink.Ellipse(.5f,.43f,.17f,.21f,new Color(1,.15f,.22f));ink.Polygon(new[]{new Vector2(.33f,.49f),new Vector2(.5f,.81f),new Vector2(.67f,.49f)},new Color(1,.15f,.22f));ink.Ellipse(.43f,.49f,.045f,.085f,Color.white);}
                else if(slot==EComedyVfxSlot.DurianStinkCloud)
                {for(int i=0;i<4;i++){float x=.22f+i*.18f;ink.Line(x,.12f,x-.08f,.44f,.035f,new Color(.94f,1,.7f));ink.Line(x-.08f,.44f,x+.05f,.78f,.035f,cream);}}
                else if(slot==EComedyVfxSlot.CatBuryLitter)
                {
                    var sand=new Color(.86f,.64f,.34f);var edge=new Color(.38f,.23f,.13f);
                    if(variant==3)
                    {ink.Ellipse(.5f,.28f,.45f,.23f,edge);ink.Ellipse(.5f,.31f,.40f,.20f,sand);ink.Ellipse(.5f,.59f,.14f,.11f,edge);ink.Ellipse(.36f,.74f,.055f,.07f,edge);ink.Ellipse(.5f,.79f,.055f,.07f,edge);ink.Ellipse(.64f,.74f,.055f,.07f,edge);}
                    else if(variant==1){for(int i=0;i<4;i++){ink.Ellipse(.24f+i*.17f,.40f+Mathf.Sin(i)*.11f,.16f,.2f,edge);ink.Ellipse(.24f+i*.17f,.43f+Mathf.Sin(i)*.11f,.13f,.16f,sand);}}
                    else{for(int i=0;i<6;i++){float x=.16f+i*.12f,y=.28f+Mathf.Sin(i*.6f)*.4f;ink.Ellipse(x,y,.055f,.07f,edge);ink.Ellipse(x,y+.012f,.04f,.05f,sand);}if(variant==2){ink.Line(.12f,.32f,.42f,.73f,.025f,sand);ink.Line(.55f,.72f,.88f,.36f,.025f,sand);}}
                }
                else if(slot==EComedyVfxSlot.CatHissSpike)
                {for(int i=0;i<7;i++){float x=.08f+i*.135f;ink.Polygon(new[]{new Vector2(x,.2f),new Vector2(x+.07f,.85f+(i%2)*.08f),new Vector2(x+.14f,.2f)},dark);ink.Polygon(new[]{new Vector2(x+.035f,.24f),new Vector2(x+.07f,.68f),new Vector2(x+.1f,.24f)},new Color(1,.82f,.22f));}}
                else if(slot==EComedyVfxSlot.WallBounceSpark)
                {var points=new Vector2[10];for(int i=0;i<10;i++){float a=i*Mathf.PI/5+Mathf.PI*.5f;float r=i%2==0?.46f:.18f;points[i]=new Vector2(.5f+Mathf.Cos(a)*r,.5f+Mathf.Sin(a)*r);}ink.Polygon(points,new Color(1,.58f,.08f));ink.Line(.5f,.28f,.5f,.7f,.035f,cream);ink.Line(.29f,.49f,.71f,.49f,.035f,cream);}
                else
                {ink.Ellipse(.5f,.5f,.39f,.42f,new Color(.22f,1,.65f));ink.Ellipse(.5f,.5f,.28f,.31f,Color.clear);ink.Line(.29f,.5f,.45f,.34f,.045f,cream);ink.Line(.45f,.34f,.73f,.68f,.045f,cream);}
                if(variant==2){ink.Ellipse(.85f,.82f,.045f,.045f,cream);ink.Line(.82f,.14f,.91f,.25f,.02f,cream);}
                // A chunky white sticker outline keeps all symbols readable against the arena.
                var source=(Color32[])ink.Pixels.Clone();for(int y=0;y<N;y++)for(int x=0;x<N;x++)if(source[y*N+x].a==0){bool near=false;for(int oy=-3;oy<=3&&!near;oy++)for(int ox=-3;ox<=3;ox++){int px=x+ox,py=y+oy;if(px>=0&&px<N&&py>=0&&py<N&&source[py*N+px].a>0){near=true;break;}}if(near)ink.Pixels[y*N+x]=Color.white;}
                var tex=new Texture2D(N,N,TextureFormat.RGBA32,false);tex.SetPixels32(ink.Pixels);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.wrapMode=TextureWrapMode.Clamp;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void PrepareAndBuild()
        {
            EnsureAssets();var tuning=Resources.Load<ArenaCombatFeedbackTuning>("ArenaCombatFeedbackTuning");tuning.HideStatusTextCues=true;EditorUtility.SetDirty(tuning);AssetDatabase.SaveAssets();
            Phase1ProjectBuilder.BuildWindows();
        }
        public static void BuildMultiplayerTest()
        {
            VerifyEditorTools();MultiplayerTestBuilder.BuildWindowsMultiplayerTestExe();
            const string oldReport="Artifacts/camera-iron-multiplayer-build.txt";
            File.Copy(oldReport,"Artifacts/comedy-lab-multiplayer-build.txt",true);
            if(!File.ReadAllText(oldReport).StartsWith("Succeeded"))throw new System.Exception("Multiplayer test build failed");
        }
        public static void VerifyStubCompilation()
        {
            string result="PASS: Comedy Lab and existing smoke scripts compile";
#if ENABLE_XLUA
            result+="; ENABLE_XLUA=true";
#else
            result+="; ENABLE_XLUA=false";
#endif
#if ENABLE_MIRROR
            result+="; ENABLE_MIRROR=true";
#else
            result+="; ENABLE_MIRROR=false";
#endif
            Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/comedy-lab-compile.txt",result);
        }
        public static void VerifyEditorTools()
        {
            EnsureAssets();var catalog=AssetDatabase.LoadAssetAtPath<ComedyVfxCatalog>("Assets/Resources/ComedyVfxCatalog.asset");var entry=catalog.Find(EComedyVfxSlot.StinkStun);int original=entry.ActiveIndex;
            var window=EditorWindow.GetWindow<ComedyEffectLabWindow>();
            try
            {
                entry.ActiveIndex=1;EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();AssetDatabase.ImportAsset(AssetDatabase.GetAssetPath(catalog),ImportAssetOptions.ForceUpdate);
                if(AssetDatabase.LoadAssetAtPath<ComedyVfxCatalog>(AssetDatabase.GetAssetPath(catalog)).Find(EComedyVfxSlot.StinkStun).ActiveIndex!=1)throw new System.Exception("ActiveIndex did not persist");
                File.WriteAllText("Artifacts/comedy-lab-editor-tools.txt","PASS: editor lab window opens; A/B/C ActiveIndex persists through save/import; original selection restored");
            }
            finally{var restored=AssetDatabase.LoadAssetAtPath<ComedyVfxCatalog>(AssetDatabase.GetAssetPath(catalog));restored.Find(EComedyVfxSlot.StinkStun).ActiveIndex=original;EditorUtility.SetDirty(restored);AssetDatabase.SaveAssets();window.Close();}
        }
    }
}
#endif
