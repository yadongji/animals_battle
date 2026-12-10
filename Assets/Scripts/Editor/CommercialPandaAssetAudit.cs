#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Presentation;
namespace ArenaAnimals.Editor
{
    /// <summary>Offline audit of the actual exported pixels, importers and default skin binding.</summary>
    public static class CommercialPandaAssetAudit
    {
        [Serializable]private sealed class Entry { public string name;public int width,height,opaque,whiteRim,cream;public Vector2 earL,earR; }
        [Serializable]private sealed class Report { public bool passed;public string[] checks;public Entry[] images; }
        [MenuItem("ArenaAnimals/Commercial Panda/Validate Extracted Assets")]
        public static void Validate()
        {
            var checks=new List<string>();var entries=new List<Entry>();
            void Check(bool value,string text){if(!value)throw new Exception("Commercial asset audit: "+text);checks.Add(text);}
            string[] names={"Head_Blank","HairTuft","Belly","ArmL","ArmR","LegL","LegR","Tail","Head_Normal","Head_Smug","Head_Sleep","Head_Headache","Head_DizzyHollow","Head_Burp","Head_Scared","Head_CrushedBlank","BossSunglasses_Intact","BossSunglasses_Broken","BossCigar_Intact","BossCigar_Broken","BossBriefcase_Intact","BossBriefcase_Broken"};
            Vector2 referenceL=default,referenceR=default;
            foreach(string name in names)
            {
                string path=CommercialPandaAuthoring.Folder+"/"+name+".png";Check(File.Exists(path),name+" exists");
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Check(importer.textureType==TextureImporterType.Sprite&&importer.spriteImportMode==SpriteImportMode.Single&&importer.alphaIsTransparency&&importer.alphaSource==TextureImporterAlphaSource.FromInput&&importer.wrapMode==TextureWrapMode.Clamp&&importer.filterMode==FilterMode.Bilinear&&importer.textureCompression==TextureImporterCompression.Uncompressed,name+" has the required alpha-safe Sprite import");
                Check(sprite&&Mathf.Abs(sprite.pivot.x-sprite.rect.width*.5f)<.01f&&Mathf.Abs(sprite.pivot.y)<.01f,name+" uses bottom-centre pivot");
                var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);ImageConversion.LoadImage(texture,File.ReadAllBytes(path));var pixels=texture.GetPixels32();int w=texture.width,h=texture.height;var entry=new Entry{name=name,width=w,height=h};bool clear=true;double lx=0,ly=0,ln=0,rx=0,ry=0,rn=0;
                for(int y=0;y<h;y++)for(int x=0;x<w;x++)
                {
                    var c=pixels[y*w+x];if((x==0||y==0||x==w-1||y==h-1)&&c.a!=0)clear=false;if(c.a<240)continue;
                    entry.opaque++;if(c.r>245&&c.g>245&&c.b>245)entry.whiteRim++;if(c.r>220&&c.g>200&&c.b>165&&c.r-c.b>10&&c.r-c.b<90)entry.cream++;
                    if(name.StartsWith("Head_")&&y>h*.75f&&c.r<45&&c.g<45&&c.b<45){if(x<w*.30f){lx+=x;ly+=y;ln++;}else if(x>w*.70f){rx+=x;ry+=y;rn++;}}
                }
                Check(clear&&entry.opaque>w*h*.02f,name+" has transparent outer edges and a nonempty silhouette");
                if(!name.StartsWith("Boss"))Check(entry.whiteRim>100,name+" retains its opaque white sticker rim");
                if(name.StartsWith("Head_"))
                {
                    Check(w==1024&&h==1024&&ln>100&&rn>100,name+" uses the common 1024 canvas and two ear anchors");entry.earL=new Vector2((float)(lx/ln),(float)(ly/ln));entry.earR=new Vector2((float)(rx/rn),(float)(ry/rn));
                    if(name=="Head_Blank"){referenceL=entry.earL;referenceR=entry.earR;}else Check(Vector2.Distance(referenceL,entry.earL)<20&&Vector2.Distance(referenceR,entry.earR)<20,name+" ears register to blank head within two percent of canvas (L="+Vector2.Distance(referenceL,entry.earL).ToString("F2")+", R="+Vector2.Distance(referenceR,entry.earR).ToString("F2")+")");
                }
                if(name=="Head_Normal"||name=="Head_Blank"||name=="Belly")Check(entry.cream>1000,name+" retains the enclosed warm cream fur");
                if(name=="Head_CrushedBlank")
                {
                    var parts=Resources.Load<LayeredPaperPartSet>("CommercialPandaParts");foreach(var uv in new[]{parts.LeftPupilUV,parts.RightPupilUV}){var c=pixels[Mathf.RoundToInt(uv.y*(h-1))*w+Mathf.RoundToInt(uv.x*(w-1))];Check(c.a>240&&c.r>240&&c.g>240&&c.b>240,"Crushed eye socket remains pure white before runtime pupils");}
                }
                entries.Add(entry);UnityEngine.Object.DestroyImmediate(texture);
            }
            var skin=Resources.Load<AnimalSkinProfile>("Skins/Default_1001");Check(skin&&skin.LayeredParts&&skin.LayeredParts.UseFullHeadExpressions&&skin.LayeredParts.HairTuft.ResolvedTexture,"Default panda 1001 binds the commercial full-head eight-part skin");
            var original=new Texture2D(2,2,TextureFormat.RGBA32,false);var clean=new Texture2D(2,2,TextureFormat.RGBA32,false);var upper=new Texture2D(2,2,TextureFormat.RGBA32,false);var lower=new Texture2D(2,2,TextureFormat.RGBA32,false);
            ImageConversion.LoadImage(original,File.ReadAllBytes(CommercialPandaAuthoring.Folder+"/Belly.png"));ImageConversion.LoadImage(clean,File.ReadAllBytes(CommercialPandaAuthoring.Folder+"/Belly_Clean.png"));ImageConversion.LoadImage(upper,File.ReadAllBytes(CommercialPandaAuthoring.Folder+"/BellyArc_Upper.png"));ImageConversion.LoadImage(lower,File.ReadAllBytes(CommercialPandaAuthoring.Folder+"/BellyArc_Lower.png"));
            Check(original.width==clean.width&&original.height==clean.height&&upper.width==clean.width&&upper.height==clean.height&&lower.width==clean.width&&lower.height==clean.height,"The clean belly and both extracted creases retain the identical source canvas");
            var op=original.GetPixels32();var cp=clean.GetPixels32();var up=upper.GetPixels32();var lp=lower.GetPixels32();bool alpha=true,rim=true,cleanInterior=true;int upperPixels=0,lowerPixels=0;
            for(int y=0;y<clean.height;y++)for(int x=0;x<clean.width;x++)
            {
                int k=y*clean.width+x;alpha&=op[k].a==cp[k].a;
                if(x<clean.width*.16f||x>clean.width*.84f||y<clean.height*.08f||y>clean.height*.90f)rim&=op[k].a==0||op[k].Equals(cp[k]);
                if(up[k].a>100||lp[k].a>100)cleanInterior&=cp[k].r>210&&cp[k].g>190;
                if(up[k].a>20)upperPixels++;if(lp[k].a>20)lowerPixels++;
            }
            Check(alpha,"The repaired belly preserves every source alpha byte");Check(rim,"The repaired belly preserves its outside ink contour and white sticker rim exactly");Check(cleanInterior,"Both extracted internal ink strokes are replaced by local cream belly shading");
            Check(upperPixels>1000&&lowerPixels>1000,"Both crease-only PNGs contain real extracted ink rather than empty placeholders");
            Check(skin.LayeredParts.Belly.Texture.name=="Belly_Clean"&&skin.LayeredParts.BellyArcUpper&&skin.LayeredParts.BellyArcLower,"The default commercial skin binds the clean belly and both crease overlays");
            foreach(string name in new[]{"Belly_Clean","BellyArc_Upper","BellyArc_Lower"}){var importer=(TextureImporter)AssetImporter.GetAtPath(CommercialPandaAuthoring.Folder+"/"+name+".png");Check(importer.textureType==TextureImporterType.Sprite&&importer.alphaIsTransparency&&importer.wrapMode==TextureWrapMode.Clamp&&importer.filterMode==FilterMode.Bilinear,name+" uses the same alpha-safe Sprite import as the original parts");}
            UnityEngine.Object.DestroyImmediate(original);UnityEngine.Object.DestroyImmediate(clean);UnityEngine.Object.DestroyImmediate(upper);UnityEngine.Object.DestroyImmediate(lower);
            Directory.CreateDirectory("Artifacts/commercial-panda-validation");File.WriteAllText("Artifacts/commercial-panda-validation/asset-audit.json",JsonUtility.ToJson(new Report{passed=true,checks=checks.ToArray(),images=entries.ToArray()},true));Debug.Log("[Commercial panda assets] PASS "+checks.Count+" pixel, importer and registration checks");
        }
    }
}
#endif
