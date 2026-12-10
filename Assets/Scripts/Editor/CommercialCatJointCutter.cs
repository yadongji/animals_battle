#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace ArenaAnimals.Editor
{
    internal static partial class CommercialPandaAtlasUtility
    {
        [Serializable]internal sealed class CatJointCutAudit
        {
            public string part;public int removedWhiteRim,repairedClosureInk,trimmedKnee,remainingUpperWhite,remainingJointWhite,remainingClosureInk,preservedPawWhite;
        }
        [Serializable]private sealed class CatJointCutReport{public bool passed;public CatJointCutAudit[] parts;}
        internal static Vector2 CatJointUV(int limb,bool distal)=>limb switch
        {
            0=>distal?new Vector2(.20f,.22f):new Vector2(.73f,.74f),
            1=>distal?new Vector2(.76f,.14f):new Vector2(.23f,.84f),
            2=>distal?new Vector2(.38f,.18f):new Vector2(.61f,.84f),
            _=>distal?new Vector2(.78f,.14f):new Vector2(.43f,.54f)
        };
        private static bool CatOrange(Color32 c)=>c.a>220&&c.r>220&&c.g>145&&c.r-c.g>45&&c.g-c.b>45;
        private static bool CatWhite(Color32 c)=>c.a>32&&c.r>220&&c.g>215&&c.b>200&&Mathf.Max(c.r,Mathf.Max(c.g,c.b))-Mathf.Min(c.r,Mathf.Min(c.g,c.b))<45;
        private static bool CatInk(Color32 c)=>c.a>100&&Mathf.Max(c.r,Mathf.Max(c.g,c.b))<105;
        private static Vector2 CatPixel(Image image,Vector2 uv)=>new(uv.x*image.Width,(1-uv.y)*image.Height);
        private static CatJointCutAudit RefinePureRoundLimb(Image image,int partIndex)
        {
            int limb=partIndex-2,w=image.Width,h=image.Height;bool upper=limb==0||limb==2;
            var audit=new CatJointCutAudit{part=new[]{"NearFrontUpper","NearFrontLower","NearHindThigh","NearHindShin"}[limb]};
            var original=(Color32[])image.Pixels.Clone();var nearest=new int[w*h];Array.Fill(nearest,-1);var queue=new int[w*h];int read=0,write=0;
            var exteriorRim=new bool[w*h];
            bool RimPass(int k){var c=original[k];return c.a==0||Mathf.Max(c.r,Mathf.Max(c.g,c.b))-Mathf.Min(c.r,Mathf.Min(c.g,c.b))<45&&Mathf.Max(c.r,Mathf.Max(c.g,c.b))>170;}
            void AddRim(int k){if(!exteriorRim[k]&&RimPass(k)){exteriorRim[k]=true;queue[write++]=k;}}
            for(int x=0;x<w;x++){AddRim(x);AddRim((h-1)*w+x);}for(int y=0;y<h;y++){AddRim(y*w);AddRim(y*w+w-1);}
            while(read<write){int k=queue[read++],x=k%w,y=k/w;if(x>0)AddRim(k-1);if(x+1<w)AddRim(k+1);if(y>0)AddRim(k-w);if(y+1<h)AddRim(k+w);}
            read=write=0;
            // Multi-source colour propagation samples the supplied local fur, never a painted replacement asset.
            for(int i=0;i<original.Length;i++){int x=i%w,y=i/w;if(x<4||x>=w-4||y<4||y>=h-4)continue;if(CatOrange(original[i])&&CatOrange(original[i-4])&&CatOrange(original[i+4])&&CatOrange(original[i-4*w])&&CatOrange(original[i+4*w])){nearest[i]=i;queue[write++]=i;}}
            if(write==0)throw new Exception("No orange fur samples: "+audit.part);
            void Add(int to,int from){if(nearest[to]>=0)return;nearest[to]=nearest[from];queue[write++]=to;}
            while(read<write){int i=queue[read++],x=i%w,y=i/w;if(x>0)Add(i-1,i);if(x+1<w)Add(i+1,i);if(y>0)Add(i-w,i);if(y+1<h)Add(i+w,i);}
            var proximal=CatPixel(image,CatJointUV(limb,false));var distal=CatPixel(image,CatJointUV(limb,true));
            float radius=Mathf.Min(w,h)*(limb==3?.13f:upper?.28f:.24f),distalRadius=Mathf.Min(w,h)*.28f;
            var direction=(distal-proximal).normalized;
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int k=y*w+x;var c=original[k];if(c.a==0)continue;var delta=new Vector2(x,y)-proximal;
                // Keep one small rounded knee socket, discard the redundant second thigh bulb.
                if(limb==3){float along=Vector2.Dot(delta,direction),side=delta.x*direction.y-delta.y*direction.x;bool clipped=along<0?delta.sqrMagnitude>radius*radius:along<radius&&Mathf.Abs(side)>radius;if(clipped){c.a=0;image.Pixels[k]=c;audit.trimmedKnee++;continue;}}
                bool joint=delta.sqrMagnitude<radius*radius,tip=upper&&(new Vector2(x,y)-distal).sqrMagnitude<distalRadius*distalRadius;
                bool strip=upper||1-y/(float)h>.65f||joint;
                if(strip)
                {
                    int max=Mathf.Max(c.r,Mathf.Max(c.g,c.b)),min=Mathf.Min(c.r,Mathf.Min(c.g,c.b));
                    // Neutral exterior white becomes transparency; the black antialias edge remains black,
                    // preventing the old grey/white fringe. Coloured orange pixels are never keyed.
                    if(exteriorRim[k]&&max-min<45&&max>80){float opacity=1-Mathf.InverseLerp(45,225,max);if(CatWhite(c))audit.removedWhiteRim++;c=new Color32(20,17,15,(byte)Mathf.RoundToInt(c.a*opacity));}
                }
                if(c.a>0&&(joint||tip))
                {
                    var fur=original[nearest[k]];
                    // Repair the warm antialias mixture as well as pure black; otherwise an orange-
                    // brown ghost of the old closed ring survives around the now open elbow.
                    if(CatInk(c)||!exteriorRim[k]&&(!CatOrange(c)||Mathf.Abs(c.r-fur.r)>15||Mathf.Abs(c.g-fur.g)>15)){fur.a=c.a;c=fur;audit.repairedClosureInk++;}
                }
                image.Pixels[k]=c;
            }
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                var c=image.At(x,y);float d=(new Vector2(x,y)-proximal).sqrMagnitude;
                if(CatWhite(c)){if(upper)audit.remainingUpperWhite++;if(d<radius*radius||1-y/(float)h>.65f)audit.remainingJointWhite++;if(!upper&&y>h*.6f)audit.preservedPawWhite++;}
                if(CatInk(c)&&(d<radius*radius*.64f||upper&&(new Vector2(x,y)-distal).sqrMagnitude<distalRadius*distalRadius*.64f))audit.remainingClosureInk++;
            }
            if(audit.remainingUpperWhite!=0||audit.remainingJointWhite!=0||audit.remainingClosureInk!=0||(!upper&&audit.preservedPawWhite<100))throw new Exception("Cat open-joint cut audit failed: "+JsonUtility.ToJson(audit));
            return audit;
        }
        private static void SaveCatJointCutAudit(string folder,List<CatJointCutAudit> parts)
        {File.WriteAllText(Path.Combine(folder,"CatJointFusionAudit.json"),JsonUtility.ToJson(new CatJointCutReport{passed=parts.Count==4,parts=parts.ToArray()},true));}
    }
}
#endif



