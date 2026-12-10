#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ArenaAnimals.Editor
{
    /// <summary>Offline only. Exterior flood keying keeps enclosed cream fur and the white sticker rim.</summary>
    internal static partial class CommercialPandaAtlasUtility
    {
        internal sealed class Image
        {
            public int Width,Height;public Color32[] Pixels;
            public Image(int w,int h){Width=w;Height=h;Pixels=new Color32[w*h];}
            public Color32 At(int x,int y)=>Pixels[Mathf.Clamp(y,0,Height-1)*Width+Mathf.Clamp(x,0,Width-1)];
        }
        [Serializable]internal sealed class Entry{public string Name;public RectInt SourceRect;public int Width,Height;public Vector2 Pivot=new(.5f,0);}
        [Serializable]internal sealed class Manifest{public string BodySource,FaceSource;public Vector2 LeftPupilUV,RightPupilUV;public Entry[] Parts;public string Matte="Exterior-connected beige only; enclosed cream and white sticker borders retained";}
        private static Image Read(string path)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);if(!ImageConversion.LoadImage(texture,File.ReadAllBytes(path),false))throw new Exception("Cannot decode "+path);
            var image=new Image(texture.width,texture.height);var raw=texture.GetPixels32();for(int y=0;y<image.Height;y++)Array.Copy(raw,(image.Height-1-y)*image.Width,image.Pixels,y*image.Width,image.Width);UnityEngine.Object.DestroyImmediate(texture);return image;
        }
        private static bool Beige(Color32 c)=>c.r>205&&c.g>182&&c.b>150&&c.r>=c.g&&c.g>=c.b&&c.r-c.b>=18&&c.b<243;
        private static bool[] Exterior(Image image)
        {
            int w=image.Width,h=image.Height;var outside=new bool[w*h];var queue=new int[w*h];int read=0,write=0;
            void Add(int i){if(!outside[i]&&Beige(image.Pixels[i])){outside[i]=true;queue[write++]=i;}}
            for(int x=0;x<w;x++){Add(x);Add((h-1)*w+x);}for(int y=0;y<h;y++){Add(y*w);Add(y*w+w-1);}
            while(read<write){int i=queue[read++],x=i%w,y=i/w;if(x>0)Add(i-1);if(x<w-1)Add(i+1);if(y>0)Add(i-w);if(y<h-1)Add(i+w);}
            return outside;
        }
        private static Image Extract(Image source,bool[] outside,RectInt roi,out RectInt bounds)
        {
            int rw=roi.width,rh=roi.height;var visited=new bool[rw*rh];var queue=new int[rw*rh];var best=new List<int>();
            for(int start=0;start<visited.Length;start++)
            {
                int sx=start%rw,sy=start/rw;if(visited[start]||outside[(roi.y+sy)*source.Width+roi.x+sx])continue;int read=0,write=0;visited[start]=true;queue[write++]=start;
                void Add(int i){int x=i%rw,y=i/rw;if(!visited[i]&&!outside[(roi.y+y)*source.Width+roi.x+x]){visited[i]=true;queue[write++]=i;}}
                while(read<write){int p=queue[read++],x=p%rw,y=p/rw;if(x>0)Add(p-1);if(x<rw-1)Add(p+1);if(y>0)Add(p-rw);if(y<rh-1)Add(p+rw);}
                if(write>best.Count){best.Clear();for(int j=0;j<write;j++)best.Add(queue[j]);}
            }
            if(best.Count<100)throw new Exception("No sticker silhouette in "+roi);
            int x0=rw,y0=rh,x1=0,y1=0;foreach(int p in best){x0=Math.Min(x0,p%rw);x1=Math.Max(x1,p%rw);y0=Math.Min(y0,p/rw);y1=Math.Max(y1,p/rw);}
            const int padding=8;bounds=new RectInt(roi.x+x0,roi.y+y0,x1-x0+1,y1-y0+1);var output=new Image(bounds.width+padding*2,bounds.height+padding*2);var selected=new bool[rw*rh];foreach(int p in best)selected[p]=true;
            foreach(int p in best){int x=p%rw,y=p/rw;var c=source.At(roi.x+x,roi.y+y);c.a=255;output.Pixels[(y-y0+padding)*output.Width+x-x0+padding]=c;}
            // Recover the antialiased outer WHITE rim rather than thresholding it to jagged black edges.
            for(int y=Math.Max(0,y0-2);y<=Math.Min(rh-1,y1+2);y++)for(int x=Math.Max(0,x0-2);x<=Math.Min(rw-1,x1+2);x++)
            {
                if(selected[y*rw+x])continue;bool near=false;for(int dy=-1;dy<=1&&!near;dy++)for(int dx=-1;dx<=1;dx++){int nx=x+dx,ny=y+dy;if(nx>=0&&nx<rw&&ny>=0&&ny<rh&&selected[ny*rw+nx]){near=true;break;}}
                if(!near)continue;var c=source.At(roi.x+x,roi.y+y);if(c.r<235||c.g<220||c.b<200)continue;
                var bg=source.At(roi.x+x+3,roi.y+y);if(!Beige(bg))bg=new Color32(250,232,207,255);
                float dr=255-bg.r,dg=255-bg.g,db=255-bg.b;float a=((c.r-bg.r)*dr+(c.g-bg.g)*dg+(c.b-bg.b)*db)/Mathf.Max(1,dr*dr+dg*dg+db*db);
                if(a>.04f)output.Pixels[(y-y0+padding)*output.Width+x-x0+padding]=new Color32(255,255,255,(byte)Mathf.RoundToInt(Mathf.Clamp01(a)*255));
            }
            return output;
        }
        private static Vector2 Ear(Image image,bool left)
        {
            double xsum=0,ysum=0,total=0;int half=image.Width/2;
            for(int y=0;y<image.Height*.28f;y++)for(int x=left?0:half;x<(left?half:image.Width);x++){var c=image.At(x,y);if(c.a>200&&c.r<45&&c.g<45&&c.b<45){xsum+=x;ysum+=y;total++;}}
            if(total<30)throw new Exception("Could not register ear anchors");return new Vector2((float)(xsum/total),(float)(ysum/total));
        }
        private static Color32 Sample(Image image,float x,float y)
        {
            if(x<0||y<0||x>=image.Width-1||y>=image.Height-1)return new Color32(255,255,255,0);int x0=(int)x,y0=(int)y;float fx=x-x0,fy=y-y0;
            var sum=Vector4.zero;for(int j=0;j<2;j++)for(int i=0;i<2;i++){var c=image.At(x0+i,y0+j);float weight=(i==0?1-fx:fx)*(j==0?1-fy:fy),a=c.a/255f;sum+=new Vector4(c.r*a,c.g*a,c.b*a,c.a)*weight;}
            if(sum.w<.1f)return new Color32(255,255,255,0);float alpha=sum.w/255f;return new Color32((byte)Mathf.Clamp(Mathf.RoundToInt(sum.x/alpha),0,255),(byte)Mathf.Clamp(Mathf.RoundToInt(sum.y/alpha),0,255),(byte)Mathf.Clamp(Mathf.RoundToInt(sum.z/alpha),0,255),(byte)Mathf.Clamp(Mathf.RoundToInt(sum.w),0,255));
        }
        private static Image Transform(Image source,int width,int height,float scale,Vector2 translation)
        {
            var image=new Image(width,height);for(int y=0;y<height;y++)for(int x=0;x<width;x++)image.Pixels[y*width+x]=Sample(source,(x-translation.x)/scale,(y-translation.y)/scale);return image;
        }
        internal static void Save(Image image,string path)
        {
            // Bleed RGB into transparent texels for bilinear sampling; alpha remains untouched.
            var px=(Color32[])image.Pixels.Clone();for(int pass=0;pass<3;pass++){var previous=(Color32[])px.Clone();for(int y=1;y<image.Height-1;y++)for(int x=1;x<image.Width-1;x++){int k=y*image.Width+x;if(previous[k].a!=0)continue;for(int d=0;d<4;d++){int p=d==0?k-1:d==1?k+1:d==2?k-image.Width:k+image.Width;if(previous[p].a>0){var c=previous[p];c.a=0;px[k]=c;break;}}}}
            var raw=new Color32[px.Length];for(int y=0;y<image.Height;y++)Array.Copy(px,y*image.Width,raw,(image.Height-1-y)*image.Width,image.Width);
            var texture=new Texture2D(image.Width,image.Height,TextureFormat.RGBA32,false);texture.SetPixels32(raw);texture.Apply();Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllBytes(path,texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);
        }
        private static Vector2 Pupil(Image image,bool left)
        {
            double sx=0,sy=0,n=0;for(int y=(int)(image.Height*.3f);y<image.Height*.66f;y++)for(int x=(int)(image.Width*(left?.17f:.5f));x<image.Width*(left?.5f:.83f);x++){var c=image.At(x,y);if(c.a>240&&c.r>245&&c.g>245&&c.b>245){sx+=x;sy+=y;n++;}}
            if(n<50)throw new Exception("Empty eye socket registration failed");return new Vector2((float)(sx/n/image.Width),1-(float)(sy/n/image.Height));
        }
        [Serializable]private sealed class BellyLayersReport{public int width,height,upperInkPixels,lowerInkPixels,repairedPixels;public RectInt upperBounds,lowerBounds;public string source="Belly.png";}
        internal static void ExportBellyLayers(string sourcePath,string destination)
        {
            var source=Read(sourcePath);int w=source.Width,h=source.Height;var visited=new bool[w*h];var queue=new int[w*h];var arcs=new List<List<int>>();
            bool Ink(int k){var c=source.Pixels[k];return c.a>128&&c.r<190&&c.g<190&&c.b<190;}
            for(int start=0;start<visited.Length;start++)
            {
                if(visited[start]||!Ink(start))continue;
                int read=0,write=0,x0=w,x1=0,y0=h,y1=0;visited[start]=true;queue[write++]=start;
                void Add(int p){if(!visited[p]&&Ink(p)){visited[p]=true;queue[write++]=p;}}
                while(read<write){int k=queue[read++],x=k%w,y=k/w;x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);if(x>0)Add(k-1);if(x+1<w)Add(k+1);if(y>0)Add(k-w);if(y+1<h)Add(k+w);}
                // The outer ink contour is a separate, much wider component. Never key cream or white pixels.
                if(write<w||x1-x0<w*.35f||x1-x0>w*.8f||x0<w*.10f||x1>w*.9f||y0<h*.15f||y1>h*.93f)continue;
                var component=new List<int>(write);for(int i=0;i<write;i++)component.Add(queue[i]);arcs.Add(component);
            }
            if(arcs.Count!=2)throw new Exception("Expected exactly two detached belly ink arcs; found "+arcs.Count+". Original art has not been changed.");
            arcs.Sort((a,b)=>(a[0]/w).CompareTo(b[0]/w));
            var mask=new byte[w*h];var bounds=new RectInt[2];
            for(int a=0;a<2;a++)
            {
                int x0=w,x1=0,y0=h,y1=0;
                foreach(int k in arcs[a]){int x=k%w,y=k/w;x0=Math.Min(x0,x);x1=Math.Max(x1,x);y0=Math.Min(y0,y);y1=Math.Max(y1,y);for(int dy=-12;dy<=12;dy++)for(int dx=-12;dx<=12;dx++){int xx=x+dx,yy=y+dy;if(xx>=0&&xx<w&&yy>=0&&yy<h)mask[yy*w+xx]=(byte)(a+1);}}
                bounds[a]=new RectInt(x0,y0,x1-x0+1,y1-y0+1);
            }
            var clean=new Image(w,h);Array.Copy(source.Pixels,clean.Pixels,source.Pixels.Length);
            var upper=new Image(w,h);var lower=new Image(w,h);int repaired=0;
            bool Cream(int x,int y){var c=source.At(x,y);return c.a>240&&c.r>210&&c.g>190&&c.b>155;}
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                int k=y*w+x;if(mask[k]==0)continue;
                int above=y-1,below=y+1;
                while(above>0&&(mask[above*w+x]!=0||!Cream(x,above)))above--;
                while(below<h-1&&(mask[below*w+x]!=0||!Cream(x,below)))below++;
                if(!Cream(x,above)||!Cream(x,below))throw new Exception("Belly arc repair reached the outline; refusing to alter source art");
                // Interpolate the existing local cream shading across each thin stroke, preserving all source alpha.
                Color bg=Color.Lerp(source.At(x,above),source.At(x,below),(y-above)/(float)(below-above));
                var fill=(Color32)bg;fill.a=source.Pixels[k].a;clean.Pixels[k]=fill;repaired++;
                var ink=source.Pixels[k];float baseL=.2126f*fill.r+.7152f*fill.g+.0722f*fill.b,inkL=.2126f*ink.r+.7152f*ink.g+.0722f*ink.b;
                float opacity=Mathf.Clamp01((baseL-inkL)/Mathf.Max(1,baseL));
                if(opacity>.025f)(mask[k]==1?upper:lower).Pixels[k]=new Color32(0,0,0,(byte)Mathf.RoundToInt(opacity*255));
            }
            Save(clean,Path.Combine(destination,"Belly_Clean.png"));Save(upper,Path.Combine(destination,"BellyArc_Upper.png"));Save(lower,Path.Combine(destination,"BellyArc_Lower.png"));
            File.WriteAllText(Path.Combine(destination,"BellyLayersManifest.json"),JsonUtility.ToJson(new BellyLayersReport{width=w,height=h,upperInkPixels=arcs[0].Count,lowerInkPixels=arcs[1].Count,repairedPixels=repaired,upperBounds=bounds[0],lowerBounds=bounds[1]},true));
        }
        internal static Manifest Export(string bodyPath,string facesPath,string destination)
        {
            var body=Read(bodyPath);var face=Read(facesPath);var bg=Exterior(body);var faceBg=Exterior(face);var entries=new List<Entry>();Image blank=null,crushed=null;
            RectInt Rect(float x0,float y0,float x1,float y1)=>new(Mathf.RoundToInt(x0*body.Width),Mathf.RoundToInt(y0*body.Height),Mathf.RoundToInt((x1-x0)*body.Width),Mathf.RoundToInt((y1-y0)*body.Height));
            var names=new[]{"Head_Blank","HairTuft","Belly","ArmL","ArmR","LegL","LegR","Tail"};
            var regions=new[]{Rect(.472f,.05f,.682f,.408f),Rect(.475f,.408f,.565f,.54f),Rect(.688f,0,.987f,.455f),Rect(.49f,.458f,.67f,.73f),Rect(.67f,.458f,.86f,.73f),Rect(.49f,.74f,.67f,1),Rect(.72f,.74f,.90f,1),Rect(.86f,.49f,.99f,.72f)};
            Vector2 targetEar=Vector2.zero;float targetSpan=0;
            for(int i=0;i<names.Length;i++)
            {
                var image=Extract(body,bg,regions[i],out var bounds);Image result;
                if(i==0){float scale=880f/Mathf.Max(image.Width,image.Height);var translation=new Vector2((1024-image.Width*scale)*.5f,(1024-image.Height*scale)*.5f);result=Transform(image,1024,1024,scale,translation);blank=result;var l=Ear(image,true);var r=Ear(image,false);targetEar=(l+r)*.5f*scale+translation;targetSpan=(r.x-l.x)*scale;}
                else{float scale=2;result=Transform(image,image.Width*2,image.Height*2,scale,Vector2.zero);}
                Save(result,Path.Combine(destination,names[i]+".png"));entries.Add(new Entry{Name=names[i],SourceRect=bounds,Width=result.Width,Height=result.Height});
                if(names[i]=="Belly")ExportBellyLayers(Path.Combine(destination,"Belly.png"),destination);
            }
            var expressions=new[]{"Head_Normal","Head_Smug","Head_Sleep","Head_Headache","Head_DizzyHollow","Head_Burp","Head_Scared","Head_CrushedBlank"};
            for(int i=0;i<8;i++){int col=i%4,row=i/4;int x0=col*face.Width/4,x1=(col+1)*face.Width/4,y0=row*face.Height/2,y1=(row+1)*face.Height/2;var image=Extract(face,faceBg,new RectInt(x0,y0,x1-x0,y1-y0),out var bounds);var l=Ear(image,true);var r=Ear(image,false);float scale=targetSpan/(r.x-l.x);var result=Transform(image,1024,1024,scale,targetEar-(l+r)*.5f*scale);Save(result,Path.Combine(destination,expressions[i]+".png"));if(i==7)crushed=result;entries.Add(new Entry{Name=expressions[i],SourceRect=bounds,Width=1024,Height=1024});}
            if(blank==null||crushed==null)throw new Exception("Missing head registration");
            var manifest=new Manifest{BodySource=bodyPath,FaceSource=facesPath,LeftPupilUV=Pupil(crushed,true),RightPupilUV=Pupil(crushed,false),Parts=entries.ToArray()};File.WriteAllText(Path.Combine(destination,"CommercialPandaAtlasManifest.json"),JsonUtility.ToJson(manifest,true));return manifest;
        }
        [Serializable]private sealed class CatFaceEditReport{public bool passed;public int width,height,lockedCells,laserRedPixels;public int[] changedPixels;public bool earsAndOuterSilhouettesUnchanged;public string mode="image_gen edits, original pixels retained outside two interior face masks";}
        internal static void MergeCatFaceEdits(string originalPath,string generatedPath,string destination,string reportPath)
        {
            var original=Read(originalPath);var generated=Read(generatedPath);var output=new Image(original.Width,original.Height);Array.Copy(original.Pixels,output.Pixels,original.Pixels.Length);
            int cellWidth=original.Width/4,cellHeight=original.Height/2;
            float Ellipse(float u,float v,float cx,float cy,float rx,float ry){float x=(u-cx)/rx,y=(v-cy)/ry,d=Mathf.Sqrt(x*x+y*y);return d<=.78f?1:Mathf.SmoothStep(0,1,Mathf.Clamp01((1-d)/.22f));}
            for(int y=0;y<cellHeight;y++)for(int x=0;x<cellWidth;x++)for(int col=0;col<=2;col+=2)
            {
                float u=x/(float)cellWidth,v=y/(float)cellHeight;
                float weight=Mathf.Max(Ellipse(u,v,.37f,.59f,.21f,.18f),Ellipse(u,v,.67f,.59f,.21f,.18f));
                if(col==0){weight=Mathf.Max(weight,Ellipse(u,v,.5f,.53f,.20f,.12f));weight=Mathf.Max(weight,Ellipse(u,v,.515f,.755f,.24f,.105f));}
                if(weight<=0||u<.12f||u>.88f||v<.34f||v>.88f)continue;
                int xx=col*cellWidth+x,k=y*output.Width+xx;var sample=Sample(generated,xx/(float)original.Width*generated.Width,y/(float)original.Height*generated.Height);
                // Entire old/new facial features are inside the opaque mask cores. Wide feathered
                // transitions stay on fur/cream, avoiding rectangular seams without repainting art.
                output.Pixels[k]=Color32.Lerp(original.Pixels[k],sample,weight);
            }
            var changed=new int[8];bool edges=true;int red=0;
            for(int y=0;y<output.Height;y++)for(int x=0;x<output.Width;x++)
            {
                int col=Mathf.Min(3,x*4/output.Width),row=Mathf.Min(1,y*2/output.Height),cell=row*4+col,k=y*output.Width+x;var a=original.Pixels[k];var b=output.Pixels[k];
                bool different=a.r!=b.r||a.g!=b.g||a.b!=b.b||a.a!=b.a;if(different){changed[cell]++;float u=(x-col*cellWidth)/(float)cellWidth,v=(y-row*cellHeight)/(float)cellHeight;if(u<.12f||u>.88f||v<.34f||v>.88f)edges=false;}
                if(cell==2&&b.r>180&&b.g<100&&b.b<100)red++;
            }
            int locked=0;for(int cell=0;cell<8;cell++)if(cell!=0&&cell!=2){if(changed[cell]!=0)throw new Exception("A locked cat expression was changed: "+cell);locked++;}
            if(!edges||changed[0]<1000||changed[2]<1000||red<3000)throw new Exception("Cat two-face edit validation failed");
            Save(output,destination);Directory.CreateDirectory(Path.GetDirectoryName(reportPath));File.WriteAllText(reportPath,JsonUtility.ToJson(new CatFaceEditReport{passed=true,width=output.Width,height=output.Height,lockedCells=locked,changedPixels=changed,laserRedPixels=red,earsAndOuterSilhouettesUnchanged=edges},true));
        }
        internal static void ExportCatRestBall(string sourcePath,string destination)
        {
            var image=Read(sourcePath);var piece=Extract(image,Exterior(image),new RectInt(0,0,image.Width,image.Height),out var bounds);
            if(bounds.xMin<2||bounds.yMin<2||bounds.xMax>=image.Width-2||bounds.yMax>=image.Height-2)throw new Exception("The curled cat must keep its whole sticker rim inside the source canvas");
            Save(piece,destination);
        }
        internal static void ApplyRoundCatHollowRefinement(string basePath,string candidatePath,string destination,string bodyPath,string restPath)
        {
            var original=Read(basePath);var candidate=Read(candidatePath);var flat=new Color32(251,231,208,255);
            void Flatten(Image image){var outside=Exterior(image);for(int i=0;i<outside.Length;i++)if(outside[i])image.Pixels[i]=flat;}
            Flatten(original);Flatten(candidate);var before=(Color32[])original.Pixels.Clone();int x0=original.Width/4,x1=original.Width/2,y0=original.Height/2;
            for(int y=y0;y<original.Height;y++)for(int x=x0;x<x1;x++)original.Pixels[y*original.Width+x]=candidate.At(Mathf.Clamp(Mathf.RoundToInt(x*(candidate.Width-1f)/(original.Width-1)),0,candidate.Width-1),Mathf.Clamp(Mathf.RoundToInt(y*(candidate.Height-1f)/(original.Height-1)),0,candidate.Height-1));
            Save(original,destination);var body=Read(bodyPath);Flatten(body);Save(body,bodyPath);var rest=Read(restPath);Flatten(rest);Save(rest,restPath);
            var changed=new int[8];for(int y=0;y<original.Height;y++)for(int x=0;x<original.Width;x++){int k=y*original.Width+x;var a=original.Pixels[k];var b=before[k];if(a.r!=b.r||a.g!=b.g||a.b!=b.b)changed[Mathf.Min(1,y*2/original.Height)*4+Mathf.Min(3,x*4/original.Width)]++;}
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(destination),"RoundCatHollowCompositeAudit.json"),JsonUtility.ToJson(new HollowCompositeAudit{changedPixels=changed},true));
        }
        [Serializable]private sealed class HollowCompositeAudit{public bool builtInImageGen=true,flatExteriorMatte=true;public int editedCell=5;public int[] changedPixels;}
        internal static Manifest ExportArticulatedCat(string bodyPath,string facePath,string destination)
        {
            var body=Read(bodyPath);var face=Read(facePath);var bg=Exterior(body);var faceBg=Exterior(face);var entries=new List<Entry>();
            RectInt Roi(float x,float y,float right,float bottom)=>new(Mathf.RoundToInt(x*body.Width),Mathf.RoundToInt(y*body.Height),Mathf.RoundToInt((right-x)*body.Width),Mathf.RoundToInt((bottom-y)*body.Height));
            string[] names={"Head_Blank","Torso","NearFrontUpper","NearFrontLower","NearHindThigh","NearHindShin","Tail"};
            var regions=new[]{Roi(.440f,.040f,.705f,.410f),Roi(.695f,.030f,.995f,.397f),Roi(.50f,.425f,.634f,.66f),Roi(.647f,.43f,.81f,.665f),Roi(.48f,.675f,.636f,.985f),Roi(.655f,.69f,.807f,.985f),Roi(.83f,.39f,.995f,.985f)};
            Vector2 targetLeft=default,targetRight=default;Image crushed=null;
            for(int i=0;i<names.Length;i++)
            {
                var part=Extract(body,bg,regions[i],out var bounds);if(bounds.xMin<=regions[i].xMin||bounds.yMin<=regions[i].yMin||bounds.xMax>=regions[i].xMax||bounds.yMax>=regions[i].yMax)throw new Exception("Articulated cat part clipped by ROI: "+names[i]+" / "+bounds);
                Image result;if(i==0){float scale=880f/Mathf.Max(part.Width,part.Height);result=Transform(part,1024,1024,scale,new Vector2((1024-part.Width*scale)*.5f,(1024-part.Height*scale)*.5f));targetLeft=RoundCatEar(result,true);targetRight=RoundCatEar(result,false);}else result=Transform(part,part.Width*2,part.Height*2,2,Vector2.zero);
                // Only the proximal shoulder/hip overlap is uninked: retain coloured fur, remove sticker/ink pixels at that attachment cap.
                if(i==2||i==4)for(int y=0;y<result.Height*.22f;y++)for(int x=0;x<result.Width;x++){int k=y*result.Width+x;var c=result.Pixels[k];if(c.a==0)continue;bool rim=(c.r>230&&c.g>225&&c.b>210)||(c.r<70&&c.g<70&&c.b<70);if(rim){float a=Mathf.InverseLerp(result.Height*.10f,result.Height*.22f,y);c.a=(byte)Mathf.RoundToInt(c.a*Mathf.SmoothStep(0,1,a));result.Pixels[k]=c;}}
                Save(result,Path.Combine(destination,names[i]+".png"));if(i==1)Save(result,Path.Combine(destination,"Belly.png"));if(i==2){Save(result,Path.Combine(destination,"ArmL.png"));Save(result,Path.Combine(destination,"ArmR.png"));}if(i==4){Save(result,Path.Combine(destination,"LegL.png"));Save(result,Path.Combine(destination,"LegR.png"));}
                entries.Add(new Entry{Name=names[i],SourceRect=bounds,Width=result.Width,Height=result.Height});
            }
            string[] expressions={"Head_Normal","Head_SlapAttack","Head_LaserHypnosis","Head_Exhausted","Head_HissSpike","Head_DizzyHollow","Head_HeadacheSquint","Head_CrushedBlank"};
            for(int i=0;i<8;i++)
            {
                int col=i%4,row=i/4;var part=Extract(face,faceBg,new RectInt(col*face.Width/4,row*face.Height/2,face.Width/4,face.Height/2),out var bounds);
                var left=RoundCatEar(part,true);var right=RoundCatEar(part,false);var src=right-left;var dst=targetRight-targetLeft;float scale=dst.magnitude/Mathf.Max(1,src.magnitude);
                float angle=Mathf.Atan2(dst.y,dst.x)-Mathf.Atan2(src.y,src.x),c=Mathf.Cos(angle),s=Mathf.Sin(angle);var center=(left+right)*.5f;var target=(targetLeft+targetRight)*.5f;var result=new Image(1024,1024);
                for(int y=0;y<1024;y++)for(int x=0;x<1024;x++){var p=(new Vector2(x,y)-target)/scale;result.Pixels[y*1024+x]=Sample(part,p.x*c+p.y*s+center.x,-p.x*s+p.y*c+center.y);}
                Save(result,Path.Combine(destination,expressions[i]+".png"));if(i==7)crushed=result;entries.Add(new Entry{Name=expressions[i],SourceRect=bounds,Width=1024,Height=1024});
            }
            var manifest=new Manifest{BodySource=bodyPath,FaceSource=facePath,LeftPupilUV=Pupil(crushed,true),RightPupilUV=Pupil(crushed,false),Parts=entries.ToArray()};File.WriteAllText(Path.Combine(destination,"CommercialCatAtlasManifest.json"),JsonUtility.ToJson(manifest,true));return manifest;
        }
        private static Vector2 RoundCatEar(Image image,bool left)
        {
            double xsum=0,ysum=0,total=0;
            for(int y=0;y<image.Height*.65f;y++)for(int x=left?0:(int)(image.Width*.80f);x<(left?image.Width*.20f:image.Width);x++)
            {var c=image.At(x,y);if(c.a>220&&c.r>180&&c.g>80&&c.g<195&&c.b>75&&c.b>c.g*.82f&&c.r>c.g*1.22f){xsum+=x;ysum+=y;total++;}}
            if(total<20)throw new Exception("Flattened airplane ear registration failed");return new Vector2((float)(xsum/total),(float)(ysum/total));
        }
        internal static string[] ValidateArticulatedCat(string folder)
        {
            var checks=new List<string>();var blank=Read(Path.Combine(folder,"Head_Blank.png"));var l=RoundCatEar(blank,true);var r=RoundCatEar(blank,false);
            foreach(var file in Directory.GetFiles(folder,"*.png"))
            {
                var image=Read(file);int opaque=0,white=0;bool border=true;for(int x=0;x<image.Width;x++)border&=image.At(x,0).a==0&&image.At(x,image.Height-1).a==0;for(int y=0;y<image.Height;y++)border&=image.At(0,y).a==0&&image.At(image.Width-1,y).a==0;foreach(var c in image.Pixels){if(c.a>240){opaque++;if(c.r>245&&c.g>245&&c.b>245)white++;}}
                if(!border||opaque<100||white<50)throw new Exception("Articulated alpha/sticker integrity failed: "+file);checks.Add(Path.GetFileName(file)+": transparent outside, preserved white sticker");
                if(Path.GetFileName(file).StartsWith("Head_")){float error=Mathf.Max(Vector2.Distance(l,RoundCatEar(image,true)),Vector2.Distance(r,RoundCatEar(image,false)));if(error>15)throw new Exception("Airplane ear alignment exceeds 15 pixels: "+file+" / "+error);checks.Add(Path.GetFileName(file)+": registered lateral airplane ears, error "+error.ToString("F3")+"px");}
            }return checks.ToArray();
        }
        internal static Manifest ExportCat(string bodyPath,string facePath,string destination)
        {
            var body=Read(bodyPath);var face=Read(facePath);var bg=Exterior(body);var faceBg=Exterior(face);var entries=new List<Entry>();
            RectInt Roi(float x,float y,float right,float bottom)=>new(Mathf.RoundToInt(x*body.Width),Mathf.RoundToInt(y*body.Height),Mathf.RoundToInt((right-x)*body.Width),Mathf.RoundToInt((bottom-y)*body.Height));
            string[] names={"Head_Blank","HairTuft","Belly","ArmL","ArmR","LegL","LegR","Tail"};
            RectInt[] regions=bodyPath.EndsWith("_v2.png",StringComparison.OrdinalIgnoreCase)?new[]{Roi(.45f,.045f,.68f,.435f),Roi(.46f,.402f,.552f,.54f),Roi(.66f,0,.995f,.435f),Roi(.50f,.44f,.65f,.69f),Roi(.66f,.44f,.81f,.69f),Roi(.475f,.665f,.65f,.98f),Roi(.66f,.665f,.81f,.98f),Roi(.81f,.42f,.995f,.98f)}:new[]{Roi(.45f,.045f,.68f,.435f),Roi(.46f,.402f,.552f,.54f),Roi(.68f,0,.99f,.46f),Roi(.50f,.44f,.64f,.73f),Roi(.65f,.44f,.79f,.73f),Roi(.49f,.72f,.63f,.98f),Roi(.68f,.72f,.80f,.98f),Roi(.82f,.44f,.99f,.98f)};
            Vector2 targetLeft=default,targetRight=default;Image crushed=null;
            for(int i=0;i<8;i++)
            {
                var part=Extract(body,bg,regions[i],out var bounds);if(bounds.xMin<=regions[i].xMin||bounds.yMin<=regions[i].yMin||bounds.xMax>=regions[i].xMax||bounds.yMax>=regions[i].yMax)throw new Exception("Cat component touches its source ROI; refusing a clipped joint: "+names[i]+" source="+bodyPath+" bounds="+bounds+" roi="+regions[i]);Image result;
                if(i==0){float scale=880f/Mathf.Max(part.Width,part.Height);var offset=new Vector2((1024-part.Width*scale)*.5f,(1024-part.Height*scale)*.5f);result=Transform(part,1024,1024,scale,offset);targetLeft=CatEar(result,true);targetRight=CatEar(result,false);}
                else result=Transform(part,part.Width*2,part.Height*2,2,Vector2.zero);
                Save(result,Path.Combine(destination,names[i]+".png"));entries.Add(new Entry{Name=names[i],SourceRect=bounds,Width=result.Width,Height=result.Height});
            }
            string[] expressions={"Head_Normal","Head_SlapAttack","Head_LaserHypnosis","Head_Exhausted","Head_HissSpike","Head_DizzyHollow","Head_HeadacheSquint","Head_CrushedBlank"};
            for(int i=0;i<8;i++)
            {
                int col=i%4,row=i/4;var part=Extract(face,faceBg,new RectInt(col*face.Width/4,row*face.Height/2,face.Width/4,face.Height/2),out var bounds);
                var left=CatEar(part,true);var right=CatEar(part,false);var src=right-left;var dst=targetRight-targetLeft;float scale=dst.magnitude/Mathf.Max(1,src.magnitude);
                float angle=Mathf.Atan2(dst.y,dst.x)-Mathf.Atan2(src.y,src.x),c=Mathf.Cos(angle),s=Mathf.Sin(angle);var center=(left+right)*.5f;var target=(targetLeft+targetRight)*.5f;var result=new Image(1024,1024);
                for(int y=0;y<1024;y++)for(int x=0;x<1024;x++){var p=(new Vector2(x,y)-target)/scale;result.Pixels[y*1024+x]=Sample(part,p.x*c+p.y*s+center.x,-p.x*s+p.y*c+center.y);}
                Save(result,Path.Combine(destination,expressions[i]+".png"));if(i==7)crushed=result;entries.Add(new Entry{Name=expressions[i],SourceRect=bounds,Width=1024,Height=1024});
            }
            var manifest=new Manifest{BodySource=bodyPath,FaceSource=facePath,LeftPupilUV=Pupil(crushed,true),RightPupilUV=Pupil(crushed,false),Parts=entries.ToArray()};
            File.WriteAllText(Path.Combine(destination,"CommercialCatAtlasManifest.json"),JsonUtility.ToJson(manifest,true));return manifest;
        }
        internal static string[] ValidateCat(string folder)
        {
            var checks=new List<string>();var blank=Read(Path.Combine(folder,"Head_Blank.png"));var left=CatEar(blank,true);var right=CatEar(blank,false);
            foreach(string file in Directory.GetFiles(folder,"*.png"))
            {
                var image=Read(file);int white=0,opaque=0;bool clear=true;
                for(int x=0;x<image.Width;x++)clear&=image.At(x,0).a==0&&image.At(x,image.Height-1).a==0;
                for(int y=0;y<image.Height;y++)clear&=image.At(0,y).a==0&&image.At(image.Width-1,y).a==0;
                foreach(var c in image.Pixels){if(c.a>240){opaque++;if(c.r>245&&c.g>245&&c.b>245)white++;}}
                if(!clear||white<50||opaque<100)throw new Exception("Cat alpha/sticker integrity failed: "+file);
                checks.Add(Path.GetFileName(file)+": transparent exterior and opaque white sticker rim retained");
                if(Path.GetFileName(file).StartsWith("Head_",StringComparison.Ordinal))
                {
                    if(image.Width!=1024||image.Height!=1024)throw new Exception("Unregistered cat head canvas: "+file);
                    float error=Mathf.Max(Vector2.Distance(CatEar(image,true),left),Vector2.Distance(CatEar(image,false),right));
                    if(error>20)throw new Exception("Cat ear registration exceeds two percent: "+file+" / "+error);
                    checks.Add(Path.GetFileName(file)+": paired ear registration error "+error.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+"px");
                }
            }
            return checks.ToArray();
        }
        private static Vector2 CatEar(Image image,bool left)
        {
            // Ear tips, rather than a canvas-height crop, remain invariant when the tongue/cheeks change silhouette.
            int start=left?0:image.Width/2,end=left?image.Width/2:image.Width,top=image.Height;
            bool Ink(Color32 c)=>c.a>200&&c.r<50&&c.g<50&&c.b<50;
            for(int y=0;y<image.Height*.4f&&top==image.Height;y++)for(int x=start;x<end;x++)if(Ink(image.At(x,y))){top=y;break;}
            double sx=0,sy=0,n=0;int band=Mathf.Max(2,Mathf.RoundToInt(image.Width*.018f));
            for(int y=top;y<Mathf.Min(image.Height,top+band);y++)for(int x=start;x<end;x++)if(Ink(image.At(x,y))){sx+=x;sy+=y;n++;}
            if(n<2)throw new Exception("Cat ear-tip registration failed");return new Vector2((float)(sx/n),(float)(sy/n));
        }
        internal static float CatCenterCrownUV(string path)
        {
            var image=Read(path);int center=image.Width/2,span=Mathf.Max(1,image.Width/40);
            for(int y=0;y<image.Height;y++)for(int x=center-span;x<=center+span;x++){var c=image.At(x,y);if(c.a>200&&c.r<50&&c.g<50&&c.b<50)return 1-y/(float)image.Height;}
            throw new Exception("Could not locate cat forehead crown for the independent tuft");
        }
        internal static float CatFootBottomUV(string path)
        {var image=Read(path);for(int y=image.Height-1;y>=0;y--)for(int x=0;x<image.Width;x++)if(image.At(x,y).a>32)return 1-(y+1)/(float)image.Height;return 0;}
        internal static Vector2[] CatContactHull(string path)
        {
            var image=Read(path);var directions=new Vector2[16];var best=new float[16];var result=new Vector2[16];for(int i=0;i<16;i++){float a=i*Mathf.PI*2/16;directions[i]=new Vector2(Mathf.Cos(a),Mathf.Sin(a));best[i]=float.NegativeInfinity;}
            for(int y=0;y<image.Height;y++)for(int x=0;x<image.Width;x++)if(image.At(x,y).a>128){var uv=new Vector2((x+.5f)/image.Width,1-(y+.5f)/image.Height);for(int i=0;i<16;i++){float dot=Vector2.Dot(uv,directions[i]);if(dot>best[i]){best[i]=dot;result[i]=uv;}}}return result;
        }
        internal static void ExportBoss(string sourcePath,string destination)
        {
            var image=Read(sourcePath);var outside=Exterior(image);var flat=new Color32(251,231,208,255);
            for(int y=0;y<image.Height;y++)for(int x=0;x<image.Width;x++)
            {
                int k=y*image.Width+x;var c=image.Pixels[k];int col=x*3/image.Width,row=y*2/image.Height;float u=x*3f/image.Width-col,v=y*2f/image.Height-row;
                // The closed briefcase handle is a genuine empty opening, not cream fur or a white sticker.
                bool handle=col==2&&u>.30f&&u<.70f&&v<.29f&&Beige(c);
                if(outside[k]||handle){image.Pixels[k]=flat;continue;}
                if(c.r>45&&c.r<195&&c.g>20&&c.g<140&&c.b<100&&c.r>c.g*1.35f&&c.g>c.b*1.2f)
                    image.Pixels[k]=c.r<92?new Color32(71,34,16,255):new Color32(137,73,35,255);
            }
            Save(image,sourcePath);outside=Exterior(image);var names=new[]{"BossSunglasses_Intact","BossCigar_Intact","BossBriefcase_Intact","BossSunglasses_Broken","BossCigar_Broken","BossBriefcase_Broken"};var entries=new List<Entry>();
            for(int i=0;i<6;i++)
            {
                int col=i%3,row=i/3,x0=col*image.Width/3,x1=(col+1)*image.Width/3,y0=row*image.Height/2,y1=(row+1)*image.Height/2;
                var piece=Extract(image,outside,new RectInt(x0,y0,x1-x0,y1-y0),out var bounds);
                if(col==2)for(int y=0;y<piece.Height*.30f;y++)for(int x=(int)(piece.Width*.28f);x<piece.Width*.72f;x++)if(Beige(piece.At(x,y))){var p=piece.At(x,y);p.a=0;piece.Pixels[y*piece.Width+x]=p;}
                Save(piece,Path.Combine(destination,names[i]+".png"));entries.Add(new Entry{Name=names[i],SourceRect=bounds,Width=piece.Width,Height=piece.Height});
            }
            File.WriteAllText(Path.Combine(destination,"PandaBossAtlasManifest.json"),JsonUtility.ToJson(new Manifest{BodySource=sourcePath,Parts=entries.ToArray()},true));
        }
    }
}
#endif
