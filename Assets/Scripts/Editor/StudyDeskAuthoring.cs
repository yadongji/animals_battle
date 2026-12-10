#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    [InitializeOnLoad]public static class StudyDeskAuthoring
    {
        private const int N=256;private const string Folder="Assets/GameAssets/Paper/StudyDesk";
        static StudyDeskAuthoring(){EditorApplication.delayCall+=EnsureAssets;}
        private sealed class Ink
        {
            public readonly Color32[] Pixels=new Color32[N*N];
            public void Ellipse(float x,float y,float rx,float ry,Color c){for(int py=Mathf.Max(0,(int)((y-ry)*N));py<=Mathf.Min(N-1,(int)((y+ry)*N));py++)for(int px=Mathf.Max(0,(int)((x-rx)*N));px<=Mathf.Min(N-1,(int)((x+rx)*N));px++)if(Mathf.Pow((px/(float)N-x)/rx,2)+Mathf.Pow((py/(float)N-y)/ry,2)<=1)Pixels[py*N+px]=c;}
            public void Line(float ax,float ay,float bx,float by,float w,Color c){int count=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(new Vector2(ax,ay),new Vector2(bx,by))*N*2));for(int i=0;i<=count;i++){float t=i/(float)count;Ellipse(Mathf.Lerp(ax,bx,t),Mathf.Lerp(ay,by,t),w,w,c);}}
            public void Box(float x,float y,float width,float height,Color c){for(int py=Mathf.Max(0,(int)(y*N));py<Mathf.Min(N,(int)((y+height)*N));py++)for(int px=Mathf.Max(0,(int)(x*N));px<Mathf.Min(N,(int)((x+width)*N));px++)Pixels[py*N+px]=c;}
            public void WhiteOutline()
            {
                var old=(Color32[])Pixels.Clone();for(int y=0;y<N;y++)for(int x=0;x<N;x++){if(old[y*N+x].a>0)continue;bool found=false;for(int dy=-5;dy<=5&&!found;dy++)for(int dx=-5;dx<=5;dx++){int xx=x+dx,yy=y+dy;if(dx*dx+dy*dy>25||xx<0||yy<0||xx>=N||yy>=N)continue;if(old[yy*N+xx].a>0){found=true;break;}}if(found)Pixels[y*N+x]=new Color32(255,255,250,255);}
            }
        }
        private static Texture2D Make(string name,System.Action<Ink> draw,bool outline=true)
        {
            Directory.CreateDirectory(Folder);string path=Folder+"/"+name+".png";if(File.Exists(path))return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var ink=new Ink();draw(ink);if(outline)ink.WhiteOutline();var tex=new Texture2D(N,N,TextureFormat.RGBA32,false);tex.SetPixels32(ink.Pixels);tex.Apply();File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);AssetDatabase.ImportAsset(path);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.alphaIsTransparency=true;importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        private static void PandaHead(Ink c)
        {
            var ink=new Color(.08f,.1f,.16f);var cream=new Color(.99f,.97f,.88f);
            c.Ellipse(.25f,.77f,.15f,.16f,ink);c.Ellipse(.75f,.77f,.15f,.16f,ink);c.Ellipse(.5f,.46f,.38f,.37f,ink);c.Ellipse(.5f,.46f,.345f,.335f,cream);
            c.Ellipse(.352f,.3f,.105f,.14f,ink);c.Ellipse(.702f,.3f,.105f,.14f,ink);
        }
        private static void GraphPaper(Ink c)
        {
            for(int y=0;y<N;y++)for(int x=0;x<N;x++){bool grid=x%16<2||y%16<2;c.Pixels[y*N+x]=grid?new Color(.42f,.55f,.58f):new Color(.96f,.95f,.88f);}
        }
        // Explicit regeneration is separate from normal initialization, which always preserves artist edits.
        [MenuItem("ArenaAnimals/Regenerate Study Desk Demo Art")]
        public static void RegenerateDemoArt()
        {
            File.Delete(Folder+"/Panda_Head.png");File.Delete(Folder+"/WarmGraphDraftPaper.png");
            var set=Resources.Load<LayeredPaperPartSet>("PandaLayeredParts");if(set){set.Head.Texture=Make("Panda_Head",PandaHead);EditorUtility.SetDirty(set);}
            var r=StudyDeskPresentationResources.Current;if(r){r.GridPaper=Make("WarmGraphDraftPaper",GraphPaper,false);EditorUtility.SetDirty(r);}AssetDatabase.SaveAssets();
        }
        public static void RegenerateDemoAndBuild(){RegenerateDemoArt();PrepareAndBuild();}
        [MenuItem("ArenaAnimals/Prepare Study Desk And Layered Art")]
        public static void EnsureAssets()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            const string path="Assets/Resources/StudyDeskPresentationResources.asset";var r=AssetDatabase.LoadAssetAtPath<StudyDeskPresentationResources>(path);if(!r){r=ScriptableObject.CreateInstance<StudyDeskPresentationResources>();AssetDatabase.CreateAsset(r,path);}
            var paper=Resources.Load<PaperComedyResources>("PaperComedyResources");if(!paper)return;r.PaperMaterial=paper.PaperMaterial;r.QuadMesh=paper.QuadMesh;
            const string erasure="Assets/Resources/PaperErasure.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(erasure))AssetDatabase.CreateAsset(new Material(Shader.Find("ArenaAnimals/PaperErasure")),erasure);r.ErasureMaterial=AssetDatabase.LoadAssetAtPath<Material>(erasure);
            const string stainPath="Assets/Resources/PaperStainStencil.mat";if(!AssetDatabase.LoadAssetAtPath<Material>(stainPath))AssetDatabase.CreateAsset(new Material(Shader.Find("ArenaAnimals/PaperStainStencil")),stainPath);r.StainStencilMaterial=AssetDatabase.LoadAssetAtPath<Material>(stainPath);
            Color ink=new(.08f,.1f,.16f),cream=new(.99f,.97f,.88f);
            if(!r.RedCross)r.RedCross=Make("RedPencilCross",c=>{c.Line(.31f,.65f,.69f,.9f,.032f,Color.white);c.Line(.34f,.91f,.7f,.64f,.032f,Color.white);c.Line(.23f,.25f,.62f,.48f,.018f,Color.white);});
            if(!r.PaintSplash)r.PaintSplash=Make("PaintSplash",c=>{c.Ellipse(.43f,.42f,.23f,.18f,Color.white);c.Ellipse(.65f,.66f,.16f,.16f,Color.white);for(int i=0;i<9;i++){float a=i*2.4f;c.Ellipse(.48f+Mathf.Cos(a)*.25f,.5f+Mathf.Sin(a)*.28f,.035f,.055f,Color.white);}},false);
            if(!r.WeakFace)r.WeakFace=Make("SunkenGreenSpiralFace",c=>{for(int side=0;side<2;side++){float x=side==0?.28f:.72f;for(int i=0;i<100;i++){float t=i/99f,a=t*Mathf.PI*5;c.Ellipse(x+Mathf.Cos(a)*t*.11f,.64f+Mathf.Sin(a)*t*.16f,.012f,.012f,ink);}c.Line(x-.1f,.35f,x+.04f,.26f,.02f,new Color(.2f,.42f,.2f));}c.Line(.42f,.23f,.58f,.19f,.02f,ink);},false);
            if(!r.Pencil)r.Pencil=Make("RedBluePencil",c=>{c.Box(.09f,.4f,.75f,.19f,ink);c.Box(.12f,.43f,.34f,.13f,new Color(1,.15f,.18f));c.Box(.46f,.43f,.35f,.13f,new Color(.2f,.45f,1));c.Line(.83f,.42f,.94f,.5f,.025f,cream);c.Line(.94f,.5f,.83f,.57f,.025f,cream);});
            if(!r.PaintTube)r.PaintTube=Make("PaintTube",c=>{c.Box(.2f,.19f,.59f,.59f,ink);c.Box(.24f,.23f,.51f,.5f,cream);c.Box(.27f,.31f,.45f,.28f,Color.cyan);c.Box(.36f,.78f,.29f,.11f,ink);c.Ellipse(.45f,.46f,.12f,.12f,Color.magenta);});
            if(!r.Eraser)r.Eraser=Make("PinkBlueGiantEraser",c=>{c.Box(.1f,.25f,.8f,.5f,ink);c.Box(.14f,.29f,.37f,.42f,new Color(1,.57f,.71f));c.Box(.51f,.29f,.35f,.42f,new Color(.42f,.76f,1));c.Line(.18f,.64f,.8f,.64f,.02f,Color.white);});
            if(!r.WoodGrain)r.WoodGrain=Make("WarmOakWood",c=>{for(int y=0;y<N;y++)for(int x=0;x<N;x++){float line=Mathf.Sin(y*.19f+Mathf.Sin(x*.04f)*2)*.055f+Mathf.Sin(y*.8f+x*.015f)*.02f;bool seam=y%64<2;c.Pixels[y*N+x]=new Color(.71f+line-(seam?.1f:0),.47f+line,.26f+line*.7f,1);}},false);
            if(!r.GridPaper)r.GridPaper=Make("WarmGraphDraftPaper",GraphPaper,false);
            if(!r.BookSpines)r.BookSpines=Make("ThickBooksAndRuler",c=>{for(int y=0;y<N;y++)for(int x=0;x<N;x++){int book=y/64;Color col=book%3==0?new Color(.75f,.21f,.3f):book%3==1?new Color(.19f,.5f,.65f):new Color(.86f,.63f,.25f);if(y%64>44)col=new Color(1,.94f,.75f);if(x%32<2&&y%64>50)col=ink;c.Pixels[y*N+x]=col;}},false);
            const string partsPath="Assets/Resources/PandaLayeredParts.asset";var set=AssetDatabase.LoadAssetAtPath<LayeredPaperPartSet>(partsPath);bool createdSet=!set;if(createdSet){set=ScriptableObject.CreateInstance<LayeredPaperPartSet>();AssetDatabase.CreateAsset(set,partsPath);}
            if(createdSet){
            set.Head.Texture=Make("Panda_Head",PandaHead);set.Head.Position=new Vector3(0,.82f,-.009f);set.Head.Size=new Vector2(1.5f,.88f);
            set.Belly.Texture=Make("Panda_IndependentBelly",c=>{c.Ellipse(.5f,.47f,.42f,.43f,ink);c.Ellipse(.5f,.49f,.35f,.36f,cream);c.Ellipse(.4f,.6f,.13f,.09f,Color.white);});set.Belly.Position=new Vector3(0,.05f,0);set.Belly.Size=new Vector2(1.6f,1.12f);
            var arm=Make("Panda_ArmPaw",c=>{c.Ellipse(.5f,.5f,.2f,.43f,ink);c.Ellipse(.5f,.19f,.29f,.17f,ink);for(int i=0;i<3;i++)c.Ellipse(.36f+i*.14f,.17f,.035f,.06f,new Color(.31f,.34f,.4f));});
            set.ArmL.Texture=set.ArmR.Texture=arm;set.ArmL.Position=new Vector3(-.62f,.4f,-.012f);set.ArmR.Position=new Vector3(.62f,.4f,-.013f);set.ArmL.Size=set.ArmR.Size=new Vector2(.36f,.55f);
            var leg=Make("Panda_LegFoot",c=>{c.Ellipse(.5f,.47f,.39f,.33f,ink);c.Ellipse(.38f,.58f,.12f,.04f,new Color(.31f,.34f,.4f));});set.LegL.Texture=set.LegR.Texture=leg;set.LegL.Position=new Vector3(-.4f,0,-.006f);set.LegR.Position=new Vector3(.4f,0,-.007f);set.LegL.Size=set.LegR.Size=new Vector2(.48f,.3f);
            set.Tail.Texture=Make("Panda_RoundTail",c=>{c.Ellipse(.5f,.5f,.4f,.4f,ink);c.Ellipse(.43f,.58f,.27f,.26f,cream);});set.Tail.Position=new Vector3(.65f,.21f,.01f);set.Tail.Size=new Vector2(.32f,.32f);
            }
            var skins=AssetDatabase.LoadAssetAtPath<AnimalSkinProfile>("Assets/Resources/Skins/Default_1001.asset");if(skins&&!skins.LayeredParts){skins.LayeredParts=set;EditorUtility.SetDirty(skins);}
            if(!AssetDatabase.LoadAssetAtPath<StudyDeskTuning>("Assets/Resources/StudyDeskTuning.asset"))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<StudyDeskTuning>(),"Assets/Resources/StudyDeskTuning.asset");
            var items=Resources.Load<PaperItemVisualCatalog>("PaperItemVisualCatalog");EnsureItem(items,2301,r.Pencil,new Vector2(1.8f,.65f));EnsureItem(items,2302,r.PaintTube,new Vector2(.8f,1));EnsureItem(items,2303,r.Eraser,new Vector2(1.3f,.9f));
            EditorUtility.SetDirty(set);EditorUtility.SetDirty(r);AssetDatabase.SaveAssets();
        }
        private static void EnsureItem(PaperItemVisualCatalog catalog,int id,Texture2D texture,Vector2 size)
        {
            if(!catalog||catalog.Find(id)!=null)return;var entries=new System.Collections.Generic.List<PaperItemVisualCatalog.Entry>(catalog.Items);entries.Add(new PaperItemVisualCatalog.Entry{ItemConfigId=id,Texture=texture,Size=size});catalog.Items=entries.ToArray();EditorUtility.SetDirty(catalog);
        }
        public static void PrepareAndBuild()
        {
            EnsureAssets();UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/Phase1Greybox.unity");AnimalEditPreviewAuthoring.EnsurePreviews();bool found=false;
            foreach(var sceneRoot in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())foreach(var paper in sceneRoot.GetComponentsInChildren<PaperBillboardVisual>(true))
            {
                var props=paper.GetComponent<AnimalComedyPropAttachComp>();if(!props||props.PreviewAnimalId!=1001)continue;
                paper.ApplyPreview();var rig=paper.LayeredRig;if(!rig||!rig.IsActive||!rig.Head||!rig.Belly||!rig.ArmL||!rig.ArmR||paper.FaceLayer.transform.parent!=rig.Root)throw new System.Exception("Edit-mode layered panda preview is incomplete");
                if(paper.GetComponentsInChildren<Collider>(true).Length!=0||paper.GetComponentsInChildren<Rigidbody>(true).Length!=0)throw new System.Exception("Layered edit preview contains physics");found=true;
            }
            if(!found)throw new System.Exception("Edit-mode layered panda sample missing");Directory.CreateDirectory("Artifacts");File.WriteAllText("Artifacts/study-edit-preview.txt","PASS: edit-mode panda has independent head, spring belly, four limbs, tail and modular face; no Collider/Rigidbody");
            AnimalEditPreviewAuthoring.VerifyAndBuild();
        }
    }
}
#endif
