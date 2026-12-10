#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace ArenaAnimals.Editor
{
    internal static partial class CommercialPandaAtlasUtility
    {
        // Fit the smooth upper skull, never eyes, ears, tears or the protruding tongue.
        // A uniform similarity transform preserves the supplied drawing's round proportions.
        private static Vector3 RoundCrown(Image image)
        {
            bool Ink(Color32 c)=>c.a>220&&c.r<55&&c.g<55&&c.b<55;
            int top=image.Height;for(int y=0;y<image.Height*.5f&&top==image.Height;y++)for(int x=image.Width/4;x<image.Width*3/4;x++)if(Ink(image.At(x,y))){top=y;break;}
            if(top==image.Height)throw new Exception("Missing smooth round crown");
            // Coordinates relative to the crop centre keep the normal equations well conditioned.
            double xx=0,xy=0,yy=0,xs=0,ys=0,n=0,xb=0,yb=0,bs=0;
            for(int x=image.Width/8;x<image.Width*7/8;x++)for(int y=top;y<Mathf.Min(image.Height,top+image.Width*.20f);y++)
            {
                if(!Ink(image.At(x,y)))continue;double u=x-image.Width*.5,v=y-top,b=-(u*u+v*v);
                xx+=u*u;xy+=u*v;yy+=v*v;xs+=u;ys+=v;n++;xb+=u*b;yb+=v*b;bs+=b;break;
            }
            double Det(double a,double b,double c,double d,double e,double f,double g,double h,double i)=>a*(e*i-f*h)-b*(d*i-f*g)+c*(d*h-e*g);
            double det=Det(xx,xy,xs,xy,yy,ys,xs,ys,n);if(n<30||Math.Abs(det)<.01)throw new Exception("Insufficient round crown samples");
            double aa=Det(xb,xy,xs,yb,yy,ys,bs,ys,n)/det,bb=Det(xx,xb,xs,xy,yb,ys,xs,bs,n)/det,cc=Det(xx,xy,xb,xy,yy,yb,xs,ys,bs)/det;
            float radius=(float)Math.Sqrt((aa*aa+bb*bb)*.25-cc);
            return new Vector3((float)(image.Width*.5-aa*.5),(float)(top-bb*.5-radius),radius);
        }
        [Serializable]private sealed class RoundRegistration { public string method="Uniform scale and translation from upper skull arc; no ear, expression or tongue fitting";public float maxCrownError;public Vector3[] crowns;public string[] names; }
        internal static Manifest ExportPureRoundCat(string bodyPath,string facePath,string destination)
        {
            var body=Read(bodyPath);var face=Read(facePath);var bg=Exterior(body);var faceBg=Exterior(face);var entries=new List<Entry>();
            RectInt Roi(float x,float y,float right,float bottom)=>new(Mathf.RoundToInt(x*body.Width),Mathf.RoundToInt(y*body.Height),Mathf.RoundToInt((right-x)*body.Width),Mathf.RoundToInt((bottom-y)*body.Height));
            string[] names={"Head_Blank","Torso","NearFrontUpper","NearFrontLower","NearHindThigh","NearHindShin","Tail"};
            var regions=new[]{Roi(.46f,.04f,.69f,.43f),Roi(.695f,.025f,.995f,.435f),Roi(.505f,.435f,.66f,.69f),Roi(.68f,.43f,.835f,.715f),Roi(.51f,.70f,.66f,.995f),Roi(.685f,.70f,.84f,.995f),Roi(.85f,.45f,.98f,.97f)};
            Vector3 target=default;var crowns=new List<Vector3>();var headNames=new List<string>();var jointCuts=new List<CatJointCutAudit>();Image crushed=null;
            for(int i=0;i<names.Length;i++)
            {
                var part=Extract(body,bg,regions[i],out var bounds);
                if(bounds.xMin<=regions[i].xMin||bounds.yMin<=regions[i].yMin||bounds.xMax>=regions[i].xMax||bounds.yMax>=regions[i].yMax)throw new Exception("Pure round cat ROI clipped: "+names[i]+" / "+bounds);
                Image result;if(i==0){var crown=RoundCrown(part);float scale=360/crown.z;var offset=new Vector2(512-crown.x*scale,128-crown.y*scale);result=Transform(part,1024,1024,scale,offset);target=RoundCrown(result);crowns.Add(target);headNames.Add(names[i]);}
                else result=Transform(part,part.Width*2,part.Height*2,2,Vector2.zero);
                if(i>=2&&i<=5)jointCuts.Add(RefinePureRoundLimb(result,i));
                Save(result,Path.Combine(destination,names[i]+".png"));if(i==1)Save(result,Path.Combine(destination,"Belly.png"));if(i==2){Save(result,Path.Combine(destination,"ArmL.png"));Save(result,Path.Combine(destination,"ArmR.png"));}if(i==4){Save(result,Path.Combine(destination,"LegL.png"));Save(result,Path.Combine(destination,"LegR.png"));}
                entries.Add(new Entry{Name=names[i],SourceRect=bounds,Width=result.Width,Height=result.Height});
            }
            SaveCatJointCutAudit(destination,jointCuts);
            string[] expressions={"Head_Normal","Head_SlapAttack","Head_LaserHypnosis","Head_Exhausted","Head_HissSpike","Head_DizzyHollow","Head_HeadacheSquint","Head_CrushedBlank"};
            float maxError=0;for(int i=0;i<8;i++)
            {
                int col=i%4,row=i/4;var part=Extract(face,faceBg,new RectInt(col*face.Width/4,row*face.Height/2,face.Width/4,face.Height/2),out var bounds);var crown=RoundCrown(part);float scale=target.z/crown.z;
                var offset=new Vector2(target.x-crown.x*scale,target.y-crown.y*scale);var result=Transform(part,1024,1024,scale,offset);
                // Correct raster sampling bias, always resample the original crop rather than
                // repeatedly filtering an already scaled PNG. All eight share one crown frame.
                for(int pass=0;pass<4;pass++){var actual=RoundCrown(result);float correction=target.z/actual.z;scale*=correction;offset=new Vector2(target.x,target.y)+(offset-new Vector2(actual.x,actual.y))*correction;result=Transform(part,1024,1024,scale,offset);}
                var fitted=RoundCrown(result);maxError=Mathf.Max(maxError,Vector3.Distance(target,fitted));crowns.Add(fitted);headNames.Add(expressions[i]);
                Save(result,Path.Combine(destination,expressions[i]+".png"));if(i==7)crushed=result;entries.Add(new Entry{Name=expressions[i],SourceRect=bounds,Width=1024,Height=1024});
            }
            var manifest=new Manifest{BodySource=bodyPath,FaceSource=facePath,LeftPupilUV=Pupil(crushed,true),RightPupilUV=Pupil(crushed,false),Parts=entries.ToArray()};
            File.WriteAllText(Path.Combine(destination,"CommercialCatAtlasManifest.json"),JsonUtility.ToJson(manifest,true));File.WriteAllText(Path.Combine(destination,"RoundHeadRegistration.json"),JsonUtility.ToJson(new RoundRegistration{maxCrownError=maxError,crowns=crowns.ToArray(),names=headNames.ToArray()},true));return manifest;
        }
        internal static string[] ValidatePureRoundCat(string folder)
        {
            var checks=new List<string>();var crown=RoundCrown(Read(Path.Combine(folder,"Head_Blank.png")));
            foreach(var name in new[]{"Head_Blank","Torso","NearFrontUpper","NearFrontLower","NearHindThigh","NearHindShin","Tail","Head_Normal","Head_SlapAttack","Head_LaserHypnosis","Head_Exhausted","Head_HissSpike","Head_DizzyHollow","Head_HeadacheSquint","Head_CrushedBlank"})
            {
                var image=Read(Path.Combine(folder,name+".png"));int opaque=0,white=0;bool clear=true;for(int x=0;x<image.Width;x++)clear&=image.At(x,0).a==0&&image.At(x,image.Height-1).a==0;for(int y=0;y<image.Height;y++)clear&=image.At(0,y).a==0&&image.At(image.Width-1,y).a==0;foreach(var c in image.Pixels)if(c.a>240){opaque++;if(c.r>245&&c.g>245&&c.b>245)white++;}
                bool bareUpper=name=="NearFrontUpper"||name=="NearHindThigh";
                if(!clear||opaque<100||(!bareUpper&&white<50)||(bareUpper&&white!=0))throw new Exception("Pure round part/rim integrity: "+name);checks.Add(name+": clear exterior, "+(bareUpper?"upper joint has no interior white sticker rim":"opaque exterior/white-paw sticker retained"));
                if(name.StartsWith("Head_")){float error=Vector3.Distance(crown,RoundCrown(image));if(image.Width!=1024||image.Height!=1024||error>1.5f)throw new Exception("Round crown registration drift: "+name+" / "+error);checks.Add(name+": 1024 square canvas, round skull registration "+error.ToString("F3")+"px");}
            }return checks.ToArray();
        }
    }
}
#endif
