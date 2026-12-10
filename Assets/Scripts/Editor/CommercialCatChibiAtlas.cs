#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace ArenaAnimals.Editor
{
    internal static partial class CommercialPandaAtlasUtility
    {
        [Serializable]private sealed class ChibiAtlasAudit{public bool passed;public int parts=7,heads=8,redCollarPixels,goldBellPixels;public float maxCrownError,chinUV,collarUV;public Vector2 bellUV;}
        internal static float CatCenterBottomUV(string path)
        {
            var image=Read(path);int center=image.Width/2,span=Mathf.Max(1,image.Width/80);
            for(int y=image.Height-1;y>=0;y--)for(int x=center-span;x<=center+span;x++)if(image.At(x,y).a>128)return 1-(y+1)/(float)image.Height;
            throw new Exception("No opaque centre chin in "+path);
        }
        internal static float CatCenterTopUV(string path)
        {
            var image=Read(path);int center=image.Width/2,span=Mathf.Max(1,image.Width/80);
            for(int y=0;y<image.Height;y++)for(int x=center-span;x<=center+span;x++)if(image.At(x,y).a>128)return 1-y/(float)image.Height;
            throw new Exception("No opaque collar centre in "+path);
        }
        internal static Manifest ExportChibiRoundCat(string bodyPath,string facePath,string destination)
        {
            var body=Read(bodyPath);var face=Read(facePath);var bg=Exterior(body);var faceBg=Exterior(face);var entries=new List<Entry>();
            RectInt Roi(float x,float y,float right,float bottom)=>new(Mathf.RoundToInt(x*body.Width),Mathf.RoundToInt(y*body.Height),Mathf.RoundToInt((right-x)*body.Width),Mathf.RoundToInt((bottom-y)*body.Height));
            string[] names={"Head_Blank","Belly","ArmL","ArmR","LegL","LegR","Tail"};
            var regions=new[]{Roi(.48f,.045f,.70f,.43f),Roi(.705f,.035f,.98f,.465f),Roi(.50f,.48f,.66f,.725f),Roi(.68f,.48f,.83f,.725f),Roi(.51f,.76f,.65f,.98f),Roi(.70f,.76f,.84f,.98f),Roi(.865f,.52f,.98f,.91f)};
            var target=new Vector3(512,128,360);Image crushed=null,belly=null;float maxError=0;
            Image Head(Image part)
            {
                var crown=RoundCrown(part);float scale=target.z/crown.z;var offset=new Vector2(target.x-crown.x*scale,target.y-crown.y*scale);var result=Transform(part,1024,1024,scale,offset);
                for(int pass=0;pass<4;pass++){var actual=RoundCrown(result);float correction=target.z/actual.z;scale*=correction;offset=new Vector2(target.x,target.y)+(offset-new Vector2(actual.x,actual.y))*correction;result=Transform(part,1024,1024,scale,offset);}
                maxError=Mathf.Max(maxError,Vector3.Distance(target,RoundCrown(result)));return result;
            }
            for(int i=0;i<names.Length;i++)
            {
                var part=Extract(body,bg,regions[i],out var bounds);if(bounds.xMin<=regions[i].xMin||bounds.yMin<=regions[i].yMin||bounds.xMax>=regions[i].xMax||bounds.yMax>=regions[i].yMax)throw new Exception("Chibi cat ROI clipped: "+names[i]+" / "+bounds);
                var result=i==0?Head(part):Transform(part,part.Width*2,part.Height*2,2,Vector2.zero);Save(result,Path.Combine(destination,names[i]+".png"));if(i==1)belly=result;entries.Add(new Entry{Name=names[i],SourceRect=bounds,Width=result.Width,Height=result.Height});
            }
            string[] expressions={"Head_Normal","Head_SlapAttack","Head_LaserHypnosis","Head_Exhausted","Head_HissSpike","Head_DizzyHollow","Head_HeadacheSquint","Head_CrushedBlank"};
            for(int i=0;i<8;i++){int col=i%4,row=i/4;var part=Extract(face,faceBg,new RectInt(col*face.Width/4,row*face.Height/2,face.Width/4,face.Height/2),out var bounds);var result=Head(part);Save(result,Path.Combine(destination,expressions[i]+".png"));if(i==7)crushed=result;entries.Add(new Entry{Name=expressions[i],SourceRect=bounds,Width=1024,Height=1024});}
            int red=0,gold=0;var bell=Vector2.zero;for(int y=0;y<belly.Height/2;y++)for(int x=0;x<belly.Width;x++){var c=belly.At(x,y);if(c.a<200)continue;if(c.r>140&&c.r>c.g*1.7f&&c.r>c.b*1.7f)red++;if(x>belly.Width*.3f&&x<belly.Width*.7f&&c.r>170&&c.g>c.r*.78f&&c.b<c.g*.7f){gold++;bell+=new Vector2(x/(float)belly.Width,1-y/(float)belly.Height);}}
            if(red<100||gold<100||maxError>1.5f)throw new Exception("Chibi collar / bell / crown registration failed");bell/=gold;
            var manifest=new Manifest{BodySource=bodyPath,FaceSource=facePath,LeftPupilUV=Pupil(crushed,true),RightPupilUV=Pupil(crushed,false),Parts=entries.ToArray()};
            File.WriteAllText(Path.Combine(destination,"CommercialCatAtlasManifest.json"),JsonUtility.ToJson(manifest,true));
            File.WriteAllText(Path.Combine(destination,"ChibiCatAtlasAudit.json"),JsonUtility.ToJson(new ChibiAtlasAudit{passed=true,maxCrownError=maxError,redCollarPixels=red,goldBellPixels=gold,bellUV=bell,chinUV=CatCenterBottomUV(Path.Combine(destination,"Head_Normal.png")),collarUV=CatCenterTopUV(Path.Combine(destination,"Belly.png"))},true));return manifest;
        }
        internal static string[] ValidateChibiCat(string folder)
        {
            var checks=new List<string>();var crown=RoundCrown(Read(Path.Combine(folder,"Head_Blank.png")));
            foreach(var name in new[]{"Head_Blank","Belly","ArmL","ArmR","LegL","LegR","Tail","Head_Normal","Head_SlapAttack","Head_LaserHypnosis","Head_Exhausted","Head_HissSpike","Head_DizzyHollow","Head_HeadacheSquint","Head_CrushedBlank"})
            {
                var image=Read(Path.Combine(folder,name+".png"));int opaque=0,white=0;bool clear=true;for(int x=0;x<image.Width;x++)clear&=image.At(x,0).a==0&&image.At(x,image.Height-1).a==0;for(int y=0;y<image.Height;y++)clear&=image.At(0,y).a==0&&image.At(image.Width-1,y).a==0;foreach(var c in image.Pixels)if(c.a>240){opaque++;if(c.r>245&&c.g>245&&c.b>245)white++;}
                if(!clear||opaque<100||white<50)throw new Exception("Chibi sticker integrity failed: "+name);checks.Add(name+": complete white sticker rim, clear exterior");
                if(name.StartsWith("Head_")){float error=Vector3.Distance(crown,RoundCrown(image));if(image.Width!=1024||image.Height!=1024||error>1.5f)throw new Exception("Chibi full head registration drift: "+name+" / "+error);checks.Add(name+": common round crown, error "+error.ToString("F3")+"px");}
            }return checks.ToArray();
        }
    }
}
#endif
