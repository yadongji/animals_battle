using System.IO;
using UnityEditor;
using UnityEngine;

namespace ArenaAnimals.Editor
{
    /// <summary>Deterministic original sticker placeholders; no downloaded art, runtime texture reads or SpriteRenderer.</summary>
    public static class PaperPlaceholderGenerator
    {
        public const string Folder = "Assets/GameAssets/Paper/Textures";
        private const int N = 256;
        private static readonly Color Ink = new(.1f, .12f, .18f), White = new(.98f, .97f, .91f), Pink = new(1, .5f, .62f);
        private sealed class Canvas
        {
            public readonly Color32[] Pixels = new Color32[N * N];
            public void Ellipse(float x, float y, float rx, float ry, Color color)
            {
                for (int py = Mathf.Max(0, (int)((y - ry) * N)); py <= Mathf.Min(N - 1, (int)((y + ry) * N)); py++)
                for (int px = Mathf.Max(0, (int)((x - rx) * N)); px <= Mathf.Min(N - 1, (int)((x + rx) * N)); px++)
                    if (Mathf.Pow((px / (float)N - x) / rx, 2) + Mathf.Pow((py / (float)N - y) / ry, 2) <= 1) Pixels[py * N + px] = color;
            }
            public void Line(float ax, float ay, float bx, float by, float width, Color color)
            {
                var a = new Vector2(ax, ay); var b = new Vector2(bx, by); var d = b - a;
                for (int py = Mathf.Max(0, (int)((Mathf.Min(ay, by) - width) * N)); py <= Mathf.Min(N - 1, (int)((Mathf.Max(ay, by) + width) * N)); py++)
                for (int px = Mathf.Max(0, (int)((Mathf.Min(ax, bx) - width) * N)); px <= Mathf.Min(N - 1, (int)((Mathf.Max(ax, bx) + width) * N)); px++)
                {
                    var p = new Vector2(px / (float)N, py / (float)N);
                    if ((p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(.0001f, d.sqrMagnitude))).sqrMagnitude < width * width) Pixels[py * N + px] = color;
                }
            }
            public void Poly(Color color, params Vector2[] points)
            {
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    float px = x / (float)N, py = y / (float)N; bool inside = false;
                    for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                        if ((points[i].y > py) != (points[j].y > py) && px < (points[j].x - points[i].x) * (py - points[i].y) / (points[j].y - points[i].y) + points[i].x) inside = !inside;
                    if (inside) Pixels[y * N + x] = color;
                }
            }
        }
        public static Texture2D Ensure(string name, int kind, int state = 0, bool bodyOnly = false)
        {
            Directory.CreateDirectory(Folder); string path = Folder + "/" + name + ".png";
            if (!File.Exists(path))
            {
                var c = new Canvas();
                if (kind >= 1001 && kind <= 1005) Animal(c, kind, state, bodyOnly); else Item(c, kind);
                var outlined = (Color32[])c.Pixels.Clone();
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                {
                    if (c.Pixels[y * N + x].a != 0) continue;
                    bool near = false;
                    for (int oy = -6; oy <= 6 && !near; oy++) for (int ox = -6; ox <= 6; ox++)
                    {
                        int sx = x + ox, sy = y + oy;
                        if (ox * ox + oy * oy <= 36 && sx >= 0 && sx < N && sy >= 0 && sy < N && c.Pixels[sy * N + sx].a != 0) { near = true; break; }
                    }
                    if (near) outlined[y * N + x] = Color.white;
                }
                // Trim alpha margins so the bottom white border is exactly at UV.y = 0 / mesh foot Y=0.
                int minX = N - 1, minY = N - 1, maxX = 0, maxY = 0;
                for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) if (outlined[y * N + x].a > 0)
                { minX = Mathf.Min(x, minX); minY = Mathf.Min(y, minY); maxX = Mathf.Max(x, maxX); maxY = Mathf.Max(y, maxY); }
                int width = maxX - minX + 1, height = maxY - minY + 1;
                var pixels = new Color32[width * height];
                for (int y = 0; y < height; y++) System.Array.Copy(outlined, (y + minY) * N + minX, pixels, y * width, width);
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false); texture.SetPixels32(pixels); texture.Apply();
                File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Default; importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.alphaIsTransparency = true; importer.sRGBTexture = true; importer.isReadable = false;
                importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear;
                importer.mipmapEnabled = true; importer.mipMapsPreserveCoverage = true; importer.alphaTestReferenceValue = .45f;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        private static void Animal(Canvas c, int kind, int state, bool bodyOnly)
        {
            if(bodyOnly&&kind==1002)
            {
                for(int i=0;i<3;i++){float y=.23f+i*.16f;c.Line(.3f,y,.12f,y-.08f,.035f,Ink);c.Line(.7f,y,.88f,y-.08f,.035f,Ink);}
                c.Ellipse(.5f,.4f,.31f,.34f,Ink);c.Ellipse(.5f,.41f,.275f,.3f,new Color(.3f,.55f,.31f));c.Line(.5f,.18f,.5f,.64f,.018f,new Color(.94f,.78f,.28f));
                c.Ellipse(.5f,.72f,.24f,.2f,Ink);c.Ellipse(.5f,.73f,.2f,.16f,new Color(.55f,.69f,.31f));c.Line(.4f,.85f,.31f,.97f,.022f,Ink);c.Line(.6f,.85f,.69f,.97f,.022f,Ink);return;
            }
            if(bodyOnly&&kind==1004)
            {
                var orange=new Color(1,.63f,.24f);c.Line(.71f,.2f,.91f,.38f,.065f,Ink);c.Line(.91f,.38f,.84f,.57f,.06f,orange);
                c.Ellipse(.5f,.31f,.27f,.26f,Ink);c.Ellipse(.5f,.32f,.24f,.23f,orange);
                c.Poly(Ink,new(.17f,.69f),new(.19f,.98f),new(.43f,.83f));c.Poly(Ink,new(.57f,.83f),new(.81f,.98f),new(.83f,.69f));
                c.Ellipse(.5f,.66f,.33f,.29f,Ink);c.Ellipse(.5f,.67f,.3f,.26f,orange);c.Poly(Pink,new(.22f,.82f),new(.23f,.92f),new(.34f,.84f));c.Poly(Pink,new(.66f,.84f),new(.77f,.92f),new(.78f,.82f));
                c.Ellipse(.5f,.32f,.14f,.16f,White);return;
            }
            if(bodyOnly&&kind==1005)
            {
                c.Line(.4f,.12f,.34f,.04f,.035f,new Color(1,.72f,.2f));c.Line(.6f,.12f,.68f,.04f,.035f,new Color(1,.72f,.2f));
                c.Poly(Ink,new(.4f,.53f),new(.03f,.68f),new(.18f,.22f),new(.46f,.27f));c.Poly(White,new(.39f,.5f),new(.09f,.6f),new(.22f,.28f),new(.46f,.3f));
                c.Poly(Ink,new(.6f,.53f),new(.97f,.68f),new(.82f,.22f),new(.54f,.27f));c.Poly(White,new(.61f,.5f),new(.91f,.6f),new(.78f,.28f),new(.54f,.3f));
                c.Ellipse(.5f,.38f,.2f,.3f,Ink);c.Ellipse(.5f,.4f,.17f,.27f,White);c.Ellipse(.5f,.75f,.23f,.21f,Ink);c.Ellipse(.5f,.76f,.2f,.18f,White);
                c.Poly(new Color(1,.72f,.18f),new(.54f,.7f),new(.86f,.65f),new(.56f,.59f));return;
            }
            bool rat = kind == 1003;
            Color fur = rat ? new Color(.54f,.63f,.84f) : kind == 1002 ? new Color(.42f,.58f,.32f) : kind == 1004 ? new Color(1,.68f,.35f) : White;
            c.Ellipse(.36f,.13f,.14f,.08f,Ink); c.Ellipse(.64f,.13f,.14f,.08f,Ink);
            c.Ellipse(.49f,.38f,.29f,.29f,Ink); c.Ellipse(.49f,.4f,.265f,.26f,fur);
            if (rat) { c.Line(.25f,.3f,.12f,.42f,.035f,Pink); c.Line(.12f,.42f,.1f,.27f,.035f,Pink); }
            c.Ellipse(.29f,.79f,rat?.17f:.12f,rat?.18f:.12f,Ink); c.Ellipse(.67f,.79f,rat?.17f:.12f,rat?.18f:.12f,Ink);
            if (rat || kind == 1004) { c.Ellipse(.29f,.79f,.12f,.13f,Pink); c.Ellipse(.67f,.79f,.12f,.13f,Pink); }
            c.Ellipse(.5f,.62f,.31f,.28f,Ink); c.Ellipse(.5f,.63f,.285f,.255f,fur);
            if (kind == 1001) { c.Ellipse(.39f,.66f,.09f,.11f,Ink); c.Ellipse(.64f,.66f,.09f,.11f,Ink); }
            if(bodyOnly)return;
            float ey = state == 1 ? .67f : .65f;
            if (state == 3)
            { c.Line(.34f,ey,.44f,ey,.018f,Ink); c.Line(.59f,ey,.69f,ey,.018f,Ink); }
            else if (state >= 4)
            {
                foreach (float x in new[] { .39f,.64f }) { c.Line(x-.04f,ey-.04f,x+.04f,ey+.04f,.016f,Ink); c.Line(x-.04f,ey+.04f,x+.04f,ey-.04f,.016f,Ink); }
            }
            else
            {
                c.Ellipse(.39f,ey,.04f,.055f,White); c.Ellipse(.64f,ey,.04f,.055f,White);
                c.Ellipse(.403f,ey,.019f,.035f,Ink); c.Ellipse(.653f,ey,.019f,.035f,Ink);
            }
            c.Ellipse(.57f,.54f,.048f,.032f,rat?Pink:Ink);
            c.Line(.57f,.51f,.55f,.47f,.012f,Ink); c.Line(.55f,.47f,.62f,.46f,.012f,Ink);
            c.Ellipse(.33f,.52f,.045f,.023f,Pink); c.Ellipse(.72f,.52f,.045f,.023f,Pink);
            if (state == 2) { c.Ellipse(.72f,.34f,.15f,.11f,Ink); c.Ellipse(.74f,.35f,.11f,.07f,fur); c.Line(.8f,.45f,.88f,.52f,.018f,new Color(1,.75f,.2f)); }
            if (state == 1) { c.Line(.38f,.2f,.3f,.15f,.025f,White); c.Line(.6f,.2f,.69f,.16f,.025f,White); }
        }
        private static void Item(Canvas c, int kind)
        {
            if(kind==2201)
            {c.Poly(new Color(.32f,.65f,.25f),new(.25f,.15f),new(.45f,.92f),new(.75f,.15f));c.Line(.32f,.35f,.68f,.35f,.025f,White);c.Line(.37f,.55f,.62f,.55f,.025f,White);}
            else if(kind==2202)
            {c.Ellipse(.5f,.47f,.33f,.36f,Ink);c.Ellipse(.5f,.5f,.29f,.31f,new Color(.58f,.37f,.18f));c.Line(.3f,.62f,.64f,.7f,.03f,new Color(1,.8f,.2f));}
            else if(kind==2203)
            {c.Poly(new Color(1,.78f,.17f),new(.15f,.2f),new(.8f,.2f),new(.8f,.7f),new(.25f,.85f));c.Ellipse(.45f,.45f,.07f,.08f,new Color(.85f,.48f,.08f));c.Ellipse(.68f,.62f,.05f,.05f,new Color(.85f,.48f,.08f));}
            else if(kind==2204)
            {c.Ellipse(.45f,.5f,.28f,.19f,new Color(.79f,.42f,.18f));c.Poly(new Color(.92f,.63f,.23f),new(.66f,.5f),new(.92f,.76f),new(.92f,.26f));c.Ellipse(.27f,.55f,.025f,.035f,Ink);}
            else if(kind==2104)
            {c.Poly(new Color(.96f,.2f,.27f),new(.26f,.1f),new(.74f,.1f),new(.82f,.56f),new(.18f,.56f));for(int i=0;i<5;i++)c.Line(.25f+i*.12f,.5f,.23f+i*.12f,.88f+(i%2)*.08f,.04f,new Color(1,.84f,.23f));}
            else if (kind == 2001)
            {
                c.Line(.29f,.12f,.63f,.59f,.045f,Ink); c.Line(.72f,.12f,.42f,.59f,.045f,Ink);
                c.Line(.29f,.12f,.63f,.59f,.025f,new Color(.55f,.65f,.78f)); c.Line(.72f,.12f,.42f,.59f,.025f,new Color(.55f,.65f,.78f));
                c.Poly(Ink,new(.23f,.54f),new(.75f,.54f),new(.81f,.38f),new(.28f,.38f));
                c.Poly(new Color(1,.65f,.23f),new(.27f,.51f),new(.71f,.51f),new(.75f,.42f),new(.32f,.42f));
                c.Poly(Ink,new(.26f,.57f),new(.24f,.87f),new(.7f,.87f),new(.74f,.57f));
                c.Poly(new Color(1,.75f,.35f),new(.3f,.61f),new(.29f,.83f),new(.66f,.83f),new(.69f,.61f));
                c.Line(.35f,.75f,.6f,.75f,.015f,new Color(1,.88f,.62f));
            }
            else if (kind == 2102)
            {
                for(int i=0;i<12;i++) { float a=i*Mathf.PI/6; c.Poly(new Color(.34f,.47f,.12f),new(.5f+Mathf.Sin(a)*.39f,.48f+Mathf.Cos(a)*.39f),new(.5f+Mathf.Sin(a+.2f)*.26f,.48f+Mathf.Cos(a+.2f)*.26f),new(.5f+Mathf.Sin(a-.2f)*.26f,.48f+Mathf.Cos(a-.2f)*.26f)); }
                c.Ellipse(.5f,.48f,.29f,.32f,Ink); c.Ellipse(.5f,.48f,.26f,.29f,new Color(.7f,.8f,.22f));
                c.Line(.51f,.76f,.57f,.87f,.025f,new Color(.38f,.28f,.13f));
                for(int i=0;i<4;i++) c.Line(.34f+i*.09f,.4f,.38f+i*.09f,.58f,.015f,new Color(.95f,.92f,.46f));
            }
            else if (kind == 2103)
            {
                c.Line(.5f,.14f,.5f,.52f,.03f,new Color(.3f,.6f,.3f));
                for(int i=0;i<5;i++) {float a=i*Mathf.PI*2/5; c.Ellipse(.5f+Mathf.Sin(a)*.2f,.58f+Mathf.Cos(a)*.2f,.14f,.14f,Ink); c.Ellipse(.5f+Mathf.Sin(a)*.2f,.58f+Mathf.Cos(a)*.2f,.12f,.12f,new Color(1,.22f,.36f));}
                c.Ellipse(.5f,.58f,.12f,.12f,new Color(1,.77f,.2f)); c.Line(.46f,.63f,.46f,.58f,.012f,Ink); c.Line(.55f,.63f,.55f,.58f,.012f,Ink);
            }
            else if (kind == 2101)
            {
                c.Poly(Ink,new(.47f,.8f),new(.6f,.5f),new(.87f,.22f),new(.63f,.3f),new(.5f,.5f),new(.4f,.24f),new(.13f,.2f),new(.4f,.5f));
                c.Line(.48f,.74f,.5f,.47f,.055f,new Color(1,.83f,.2f)); c.Line(.5f,.47f,.21f,.24f,.055f,new Color(1,.83f,.2f)); c.Line(.5f,.47f,.8f,.27f,.055f,new Color(1,.83f,.2f));
            }
            else if (kind == 2002)
            { c.Line(.5f,.1f,.5f,.5f,.07f,Ink); c.Ellipse(.5f,.63f,.29f,.29f,Ink); c.Ellipse(.5f,.63f,.24f,.24f,new Color(.45f,.53f,.66f)); }
            else if (kind == 2003)
            { c.Line(.5f,.1f,.5f,.7f,.035f,new Color(.54f,.32f,.14f)); for(int i=0;i<5;i++) c.Ellipse(.3f+i*.1f,.7f,.075f,.2f,new Color(.6f+i*.07f,.5f,.8f)); }
            else { c.Poly(Ink,new(.24f,.15f),new(.78f,.15f),new(.78f,.85f),new(.24f,.85f)); c.Poly(new Color(.52f,.38f,.8f),new(.28f,.19f),new(.74f,.19f),new(.74f,.81f),new(.28f,.81f)); for(int i=0;i<3;i++)c.Line(.36f,.62f-i*.12f,.66f,.62f-i*.12f,.018f,White); }
        }
    }
}
