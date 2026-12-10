using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    public static class PaperComedyArtGenerator
    {
        public const string Folder="Assets/GameAssets/Paper/ComedyArt";
        private const int N=256;
        private static readonly Color Ink=new(.12f,.14f,.2f),Cream=new(.98f,.95f,.83f),Blue=new(.25f,.7f,1);
        private sealed class Canvas
        {
            public Color32[] Pixels=new Color32[N*N];
            public void Ellipse(float x,float y,float rx,float ry,Color color)
            {
                for(int py=Mathf.Max(0,(int)((y-ry)*N));py<=Mathf.Min(N-1,(int)((y+ry)*N));py++)for(int px=Mathf.Max(0,(int)((x-rx)*N));px<=Mathf.Min(N-1,(int)((x+rx)*N));px++)
                    if(Mathf.Pow((px/(float)N-x)/rx,2)+Mathf.Pow((py/(float)N-y)/ry,2)<=1)Pixels[py*N+px]=color;
            }
            public void Line(float ax,float ay,float bx,float by,float width,Color color)
            {
                var a=new Vector2(ax,ay);var d=new Vector2(bx-ax,by-ay);
                for(int y=Mathf.Max(0,(int)((Mathf.Min(ay,by)-width)*N));y<=Mathf.Min(N-1,(int)((Mathf.Max(ay,by)+width)*N));y++)
                for(int x=Mathf.Max(0,(int)((Mathf.Min(ax,bx)-width)*N));x<=Mathf.Min(N-1,(int)((Mathf.Max(ax,bx)+width)*N));x++)
                {var p=new Vector2(x/(float)N,y/(float)N);if((p-a-d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.0001f,d.sqrMagnitude))).sqrMagnitude<width*width)Pixels[y*N+x]=color;}
            }
            public void Polygon(Color color,params Vector2[] points)
            {
                for(int y=0;y<N;y++)for(int x=0;x<N;x++)
                {
                    float px=x/(float)N,py=y/(float)N;bool inside=false;
                    for(int i=0,j=points.Length-1;i<points.Length;j=i++)if((points[i].y>py)!=(points[j].y>py)&&px<(points[j].x-points[i].x)*(py-points[i].y)/(points[j].y-points[i].y)+points[i].x)inside=!inside;
                    if(inside)Pixels[y*N+x]=color;
                }
            }
        }
        private static Texture2D Save(string name,Canvas canvas,bool outline=false)
        {
            Directory.CreateDirectory(Folder);string path=Folder+"/"+name+".png";
            if(!File.Exists(path))
            {
                if(outline)
                {
                    var source=(Color32[])canvas.Pixels.Clone();
                    for(int y=0;y<N;y++)for(int x=0;x<N;x++)if(source[y*N+x].a==0)
                    {
                        bool near=false;
                        for(int oy=-4;oy<=4&&!near;oy++)for(int ox=-4;ox<=4;ox++)
                        {int px=x+ox,py=y+oy;if(px>=0&&px<N&&py>=0&&py<N&&ox*ox+oy*oy<=16&&source[py*N+px].a>0){near=true;break;}}
                        if(near)canvas.Pixels[y*N+x]=Color.white;
                    }
                }
                var texture=new Texture2D(N,N,TextureFormat.RGBA32,false);texture.SetPixels32(canvas.Pixels);texture.Apply();File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Default;importer.alphaIsTransparency=true;importer.alphaSource=TextureImporterAlphaSource.FromInput;importer.sRGBTexture=true;importer.isReadable=false;
                importer.wrapMode=TextureWrapMode.Clamp;importer.filterMode=FilterMode.Bilinear;importer.mipmapEnabled=true;importer.mipMapsPreserveCoverage=true;importer.alphaTestReferenceValue=.45f;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static Texture2D Face(string animal,EFaceExpression expression)
        {
            var c=new Canvas();bool sleep=expression==EFaceExpression.Sleep,hurt=expression==EFaceExpression.StunOrHurt,panic=expression==EFaceExpression.DriftPanic,scared=expression==EFaceExpression.ScaredOrLifted,smug=expression==EFaceExpression.AttackOrSmug;
            if(expression==EFaceExpression.Hiss||expression==EFaceExpression.Burp||expression==EFaceExpression.Retch||expression==EFaceExpression.CrushedPeek)
            {
                foreach(float x in new[]{.25f,.75f})
                {
                    if(expression==EFaceExpression.CrushedPeek){c.Ellipse(x,.64f,.17f,.29f,Ink);c.Ellipse(x,.64f,.14f,.25f,Color.white);}
                    else if(expression==EFaceExpression.Retch){c.Line(x-.1f,.72f,x+.1f,.58f,.028f,Ink);c.Line(x+.1f,.58f,x-.08f,.49f,.028f,Ink);c.Ellipse(x<.5f?.05f:.95f,.34f,.075f,.16f,new Color(.7f,.88f,.24f));}
                    else{c.Ellipse(x,.68f,.13f,.2f,Cream);c.Ellipse(x,.65f,.035f,.13f,Ink);if(expression==EFaceExpression.Hiss)c.Line(x-.13f,.9f,x+.12f,.78f,.033f,Ink);}
                }
                if(expression==EFaceExpression.Hiss)
                {
                    c.Polygon(Ink,new(.02f,.85f),new(.15f,.97f),new(.37f,.85f));c.Polygon(Ink,new(.64f,.85f),new(.91f,.98f),new(.98f,.84f));
                    c.Ellipse(.5f,.23f,.23f,.24f,Ink);c.Ellipse(.5f,.1f,.13f,.07f,new Color(1,.3f,.4f));c.Polygon(Color.white,new(.32f,.39f),new(.41f,.37f),new(.37f,.17f));c.Polygon(Color.white,new(.6f,.37f),new(.69f,.39f),new(.65f,.17f));
                }
                else if(expression==EFaceExpression.Burp){c.Ellipse(.5f,.25f,.15f,.23f,Ink);c.Ellipse(.5f,.25f,.07f,.14f,new Color(.95f,.43f,.44f));}
                else if(expression==EFaceExpression.Retch){c.Ellipse(.5f,.22f,.16f,.18f,Ink);c.Ellipse(.5f,.13f,.1f,.11f,new Color(.45f,.75f,.12f));c.Ellipse(.92f,.77f,.04f,.16f,Blue);}
                else c.Line(.45f,.16f,.62f,.2f,.026f,Ink);
                return Save("Face_"+animal+"_"+expression,c);
            }
            foreach(float x in new[]{.25f,.75f})
            {
                if(expression==EFaceExpression.BuryLitter)
                {c.Ellipse(x,.58f,.12f,.10f,Cream);c.Ellipse(x,.56f,.035f,.07f,Ink);c.Line(x-.12f,.71f,x+.12f,.64f,.025f,Ink);}
                else if(sleep){c.Line(x-.09f,.63f,x+.09f,.63f,.032f,Cream);c.Line(x-.09f,.63f,x+.09f,.63f,.014f,Ink);}
                else if(hurt)
                {
                    float outer=x<.5f?x-.12f:x+.12f,inner=x<.5f?x+.09f:x-.09f;
                    c.Line(outer,.82f,inner,.63f,.042f,Cream);c.Line(inner,.63f,outer,.44f,.042f,Cream);
                    c.Line(outer,.82f,inner,.63f,.025f,Ink);c.Line(inner,.63f,outer,.44f,.025f,Ink);
                }
                else
                {
                    c.Ellipse(x,.64f,scared||panic?.12f:.09f,smug?.075f:.19f,Cream);
                    c.Ellipse(x+(smug?.025f:0),.62f,scared?.025f:.04f,smug?.055f:.12f,Ink);
                    if(panic)c.Line(x-.12f,.88f,x+.12f,.8f,.023f,Ink);
                }
            }
            c.Ellipse(.58f,.36f,.065f,.065f,Ink);
            if(hurt){c.Ellipse(.57f,.18f,.16f,.17f,Ink);c.Ellipse(.57f,.10f,.09f,.065f,new Color(1,.3f,.4f));c.Ellipse(.92f,.73f,.05f,.18f,Blue);}
            else if(expression==EFaceExpression.BuryLitter){c.Line(.43f,.18f,.68f,.21f,.024f,Ink);c.Ellipse(.91f,.72f,.035f,.12f,Blue);}
            else if(scared||panic)c.Ellipse(.57f,.14f,.1f,.13f,Ink);
            else{c.Line(.58f,.29f,.54f,.18f,.018f,Ink);c.Line(.54f,.18f,.68f,.16f,.018f,Ink);}
            if(sleep)c.Ellipse(.7f,.08f,.04f,.09f,Blue);
            if(panic)c.Ellipse(.93f,.83f,.045f,.14f,Blue);
            if(animal.Contains("Cat")){c.Line(.02f,.36f,.2f,.31f,.012f,Ink);c.Line(.8f,.31f,.98f,.36f,.012f,Ink);}
            if(animal.Contains("Gull"))c.Polygon(new Color(1,.73f,.17f),new(.48f,.35f),new(.82f,.28f),new(.5f,.18f));
            if(animal.Contains("Beetle"))c.Line(.42f,.13f,.7f,.13f,.02f,new Color(.64f,.35f,.12f));
            return Save("Face_"+animal+"_"+expression,c);
        }
        public static Texture2D Pupil()
        {var c=new Canvas();c.Ellipse(.5f,.5f,.36f,.44f,Ink);c.Ellipse(.36f,.7f,.11f,.12f,Color.white);return Save("PeekingPupil",c);}
        public static Texture2D PandaRollBody()
        {
            var c=new Canvas();c.Ellipse(.5f,.5f,.42f,.42f,Ink);c.Ellipse(.5f,.5f,.37f,.37f,Cream);c.Ellipse(.35f,.59f,.13f,.18f,Ink);c.Ellipse(.66f,.41f,.13f,.18f,Ink);c.Ellipse(.48f,.75f,.12f,.1f,Ink);c.Ellipse(.53f,.24f,.12f,.1f,Ink);return Save("Panda_RollBody",c,true);
        }
        public static Texture2D CatHissBody()
        {
            var c=new Canvas();var fur=new Color(1,.79f,.18f);var inner=new Color(1,.91f,.36f);
            c.Line(.15f,.22f,.1f,.73f,.075f,Ink);c.Line(.15f,.22f,.1f,.73f,.048f,fur);
            for(int i=0;i<8;i++){float y=.28f+i*.06f;c.Polygon(Ink,new(.1f,y),new(.01f,y+.12f),new(.17f,y+.06f));}
            c.Ellipse(.43f,.42f,.32f,.4f,Ink);c.Ellipse(.43f,.42f,.29f,.36f,fur);
            for(int i=0;i<11;i++){float a=(i/10f)*Mathf.PI;var p=new Vector2(.43f+Mathf.Cos(a)*.30f,.45f+Mathf.Sin(a)*.36f);var n=new Vector2(Mathf.Cos(a),Mathf.Sin(a));var s=new Vector2(-n.y,n.x);c.Polygon(Ink,p-s*.045f,p+n*.13f,p+s*.045f);c.Polygon(fur,p-s*.024f,p+n*.09f,p+s*.024f);}
            for(int i=0;i<4;i++){float x=.24f+i*.15f;c.Line(x,.34f,x-.04f,.08f,.045f,Ink);c.Line(x,.33f,x-.04f,.09f,.027f,fur);}
            c.Ellipse(.69f,.52f,.25f,.24f,Ink);c.Ellipse(.69f,.52f,.22f,.21f,inner);
            c.Polygon(Ink,new(.49f,.67f),new(.3f,.73f),new(.52f,.8f));c.Polygon(Ink,new(.79f,.69f),new(.99f,.77f),new(.84f,.81f));
            c.Polygon(fur,new(.48f,.7f),new(.37f,.74f),new(.51f,.77f));c.Polygon(fur,new(.83f,.72f),new(.94f,.77f),new(.85f,.78f));
            return Save("Cat_ArchedHissBody",c,true);
        }
        public static Texture2D FoodMorph(int id)
        {
            var c=new Canvas();var gold=new Color(1,.82f,.13f);var pink=new Color(1,.4f,.57f);
            if(id==2203)
            {
                c.Line(.78f,.17f,.94f,.36f,.035f,pink);c.Line(.94f,.36f,.86f,.51f,.035f,pink);
                c.Ellipse(.34f,.84f,.13f,.13f,Ink);c.Ellipse(.67f,.84f,.13f,.13f,Ink);c.Ellipse(.34f,.84f,.09f,.09f,pink);c.Ellipse(.67f,.84f,.09f,.09f,pink);
                c.Polygon(Ink,new(.08f,.07f),new(.91f,.07f),new(.54f,.83f));c.Polygon(gold,new(.13f,.11f),new(.85f,.11f),new(.54f,.76f));
                foreach(var p in new[]{new Vector2(.28f,.2f),new Vector2(.66f,.2f),new Vector2(.5f,.32f),new Vector2(.5f,.63f)})c.Ellipse(p.x,p.y,.05f,.045f,new Color(.85f,.46f,.04f));
            }
            else if(id==2201)
            {
                c.Ellipse(.28f,.87f,.12f,.11f,Ink);c.Ellipse(.72f,.87f,.12f,.11f,Ink);
                c.Polygon(Ink,new(.2f,.08f),new(.8f,.08f),new(.82f,.78f),new(.18f,.78f));c.Polygon(new Color(.33f,.7f,.25f),new(.24f,.12f),new(.76f,.12f),new(.78f,.76f),new(.22f,.76f));
                foreach(float y in new[]{.2f,.4f,.6f})c.Line(.24f,y,.76f,y,.022f,gold);
                c.Ellipse(.5f,.7f,.31f,.22f,Cream);c.Ellipse(.18f,.65f,.13f,.17f,Cream);c.Ellipse(.82f,.65f,.13f,.17f,Cream);
            }
            else if(id==2104)
            {
                c.Line(.45f,.3f,.47f,.77f,.085f,Ink);c.Line(.45f,.3f,.47f,.77f,.06f,Cream);c.Ellipse(.5f,.76f,.2f,.17f,Cream);
                c.Polygon(new Color(1,.65f,.1f),new(.65f,.75f),new(.92f,.68f),new(.65f,.65f));
                c.Polygon(new Color(.92f,.15f,.25f),new(.17f,.08f),new(.83f,.08f),new(.83f,.48f),new(.17f,.48f));
                for(int i=0;i<6;i++)c.Line(.23f+i*.105f,.43f,.22f+i*.105f,.61f+(i%2)*.07f,.035f,gold);
                c.Line(.2f,.31f,.06f,.45f,.065f,Cream);c.Line(.8f,.31f,.94f,.45f,.065f,Cream);
            }
            else if(id==2204)
            {
                c.Polygon(new Color(1,.58f,.2f),new(.7f,.38f),new(.96f,.68f),new(.96f,.12f));c.Ellipse(.43f,.4f,.36f,.25f,new Color(1,.62f,.28f));
                c.Polygon(Ink,new(.18f,.6f),new(.19f,.9f),new(.42f,.72f));c.Polygon(Ink,new(.5f,.72f),new(.75f,.9f),new(.76f,.6f));c.Ellipse(.47f,.62f,.29f,.22f,new Color(1,.67f,.32f));
                c.Line(.15f,.38f,.67f,.38f,.018f,Cream);c.Line(.3f,.31f,.3f,.49f,.018f,Cream);c.Line(.5f,.31f,.5f,.49f,.018f,Cream);
            }
            else
            {
                for(int i=0;i<3;i++){float y=.25f+i*.17f;c.Line(.3f,y,.05f,y-.16f,.028f,Ink);c.Line(.7f,y,.95f,y-.16f,.028f,Ink);}
                c.Ellipse(.5f,.46f,.34f,.37f,gold);c.Ellipse(.5f,.48f,.28f,.31f,new Color(.48f,.77f,.3f));c.Line(.5f,.18f,.5f,.77f,.02f,gold);
                c.Line(.35f,.76f,.27f,.95f,.022f,Ink);c.Line(.65f,.76f,.73f,.95f,.022f,Ink);
            }
            return Save("WholeFood_"+id,c,true);
        }
        public static Texture2D Star()
        {
            var c=new Canvas();var points=new Vector2[10];for(int i=0;i<10;i++){float a=i*Mathf.PI/5;float r=(i&1)==0?.42f:.18f;points[i]=new Vector2(.5f+Mathf.Sin(a)*r,.5f+Mathf.Cos(a)*r);}
            c.Polygon(new Color(1,.84f,.18f),points);return Save("StunStar",c,true);
        }
        public static Texture2D Surface(bool wall)
        {
            var c=new Canvas();for(int y=0;y<N;y++)for(int x=0;x<N;x++)
            {
                float n=Mathf.PerlinNoise(x*.06f,y*.06f)*.04f;
                c.Pixels[y*N+x]=wall?new Color(.3f+n,.46f+n,.48f+n):new Color(.73f+n,.69f+n,.57f+n);
            }
            if(wall){for(int i=0;i<4;i++){float x=.03f+i*.3f;c.Line(x,0,x+.025f,1,.008f,new Color(.15f,.3f,.32f));}c.Line(0,.9f,1,.92f,.012f,Cream);}
            else for(int i=0;i<9;i++){float y=.06f+i*.1f;c.Line(.05f,y,.95f,y+.01f,.0018f,new Color(.64f,.6f,.49f));}
            return Save(wall?"HandDrawnWall":"HandDrawnGround",c);
        }
        public static Texture2D Prop(string type)
        {
            var c=new Canvas();
            if(type=="Lantern")
            {
                c.Line(.5f,.03f,.5f,.3f,.025f,Ink);c.Line(.5f,.75f,.5f,.97f,.018f,Ink);c.Ellipse(.5f,.53f,.32f,.32f,Ink);c.Ellipse(.5f,.53f,.29f,.29f,new Color(1,.32f,.3f));
                for(int i=0;i<3;i++)c.Line(.36f+i*.14f,.28f,.36f+i*.14f,.77f,.014f,new Color(1,.72f,.39f));c.Line(.32f,.25f,.68f,.25f,.025f,Ink);c.Line(.32f,.8f,.68f,.8f,.025f,Ink);
            }
            else if(type=="Palm")
            {
                c.Line(.43f,.01f,.57f,.69f,.055f,Ink);c.Line(.43f,.01f,.57f,.69f,.035f,new Color(.72f,.46f,.22f));
                foreach(float direction in new[]{-1f,1f})for(int i=0;i<3;i++)
                {c.Polygon(new Color(.27f,.59f,.34f),new(.57f,.75f),new(.57f+direction*(.23f+i*.02f),.94f-i*.16f),new(.57f+direction*.36f,.66f-i*.08f));}
            }
            else if(type=="Books")
            {
                for(int i=0;i<4;i++){float y=.04f+i*.2f;float x=(i&1)==0?.14f:.22f;c.Polygon(Ink,new(x,y),new(.9f,y),new(.9f,y+.17f),new(x,y+.17f));c.Polygon(new Color(.5f+i*.1f,.42f,.7f-i*.08f),new(x+.02f,y+.02f),new(.88f,y+.02f),new(.88f,y+.15f),new(x+.02f,y+.15f));c.Line(x+.15f,y+.08f,.8f,y+.08f,.025f,Cream);}
            }
            else
            {
                for(int i=0;i<4;i++){float x=.12f+i*.25f;c.Line(x,.02f,x,.85f,.04f,Ink);c.Line(x,.02f,x,.85f,.025f,new Color(.8f,.6f,.32f));}
                c.Line(.08f,.32f,.92f,.32f,.045f,Ink);c.Line(.08f,.67f,.92f,.67f,.045f,Ink);
            }
            return Save(type,c,true);
        }
    }
}
