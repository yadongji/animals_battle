#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Editor
{
    public static class CatFinalShaderAudit
    {
        [Serializable]private sealed class Result{public bool passed;public string error,afterimageShaderHash,bodyShaderHash,stainShaderHash;public string[] checks;}
        private static string Hash(string path){using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
        public static void Verify()
        {
            const string output="Artifacts/cat-wild-sprint-rest-20261208/shader-audit";Directory.CreateDirectory(output);var checks=new List<string>();string previous=Shader.globalRenderPipeline;
            try
            {
                Run("",output,checks);if(!Directory.Exists("Packages/com.unity.render-pipelines.universal/ShaderLibrary"))throw new Exception("Install the disposable local SDK header harness for the URP pass audit");Run("UniversalPipeline",output,checks);
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Result{passed=true,error="",checks=checks.ToArray(),afterimageShaderHash=Hash("Assets/GameAssets/Shaders/URP_PaperAfterimage.shader"),bodyShaderHash=Hash("Assets/GameAssets/Shaders/URP_PaperStandee.shader"),stainShaderHash=Hash("Assets/GameAssets/Shaders/URP_PaperStainStencil.shader")},true));
            }
            catch(Exception e){File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Result{passed=false,error=e.ToString(),checks=checks.ToArray()},true));throw;}
            finally{Shader.globalRenderPipeline=previous;}
        }
        private static void Run(string pipeline,string output,List<string> checks)
        {
            Shader.globalRenderPipeline=pipeline;string label=pipeline.Length==0?"BuiltIn":"URP17.3-SDK";
            var ghost=new Material(Shader.Find("ArenaAnimals/PaperAfterimage"));var body=new Material(Shader.Find("ArenaAnimals/PaperStandee"));var ink=new Material(Shader.Find("ArenaAnimals/PaperStainStencil"));var mesh=ArenaAnimals.Presentation.PaperStandeeRenderer.CreateFootQuad();
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point};var pixels=new Color32[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float dx=(x-15.5f)/15,dy=(y-15.5f)/15;pixels[y*32+x]=new Color32(255,255,255,(byte)(dx*dx+dy*dy<.75f?255:0));}texture.SetPixels32(pixels);texture.Apply();
            ghost.SetTexture("_BaseMap",texture);ghost.SetColor("_BaseColor",new Color(1,1,1,.25f));body.SetTexture("_BaseMap",texture);body.SetFloat("_FlashAmount",1);ink.SetTexture("_BaseMap",Texture2D.whiteTexture);ink.SetTexture("_SilhouetteMap",texture);ink.SetColor("_BaseColor",Color.red);ink.SetVector("_StainParams",new Vector4(0,1,0,0));
            int gp=ghost.FindPass(pipeline.Length==0?"AfterimageBuiltIn":"AfterimageURP"),bp=body.FindPass(pipeline.Length==0?"PaperLitBuiltIn":"PaperLit"),ip=ink.FindPass(pipeline.Length==0?"StainBuiltIn":"StainURP");if(gp<0||bp<0||ip<0)throw new Exception("The expected "+label+" shader pass was not selected");
            var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var old=RenderTexture.active;var read=new Texture2D(128,128,TextureFormat.RGBA32,false,true);var commands=new CommandBuffer{name="CatAfterimageAlphaStencilAudit"};
            Color32[] Draw(bool solid,bool paint)
            {
                commands.Clear();commands.SetRenderTarget(rt);commands.SetViewport(new Rect(0,0,128,128));commands.ClearRenderTarget(true,true,Color.clear);var view=Matrix4x4.Scale(new Vector3(1,1,-1))*Matrix4x4.TRS(new Vector3(0,0,-3),Quaternion.identity,Vector3.one).inverse;var projection=GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-1,1,-.5f,1.5f,.1f,10),true);commands.SetViewProjectionMatrices(view,projection);commands.SetGlobalMatrix("unity_MatrixVP",projection*view);commands.SetGlobalMatrix("unity_MatrixV",view);commands.SetGlobalMatrix("glstate_matrix_projection",projection);commands.DrawMesh(mesh,Matrix4x4.identity,solid?body:ghost,0,solid?bp:gp);if(paint)commands.DrawMesh(mesh,Matrix4x4.identity,ink,0,ip);Graphics.ExecuteCommandBuffer(commands);RenderTexture.active=rt;read.ReadPixels(new Rect(0,0,128,128),0,0);read.Apply();return read.GetPixels32();
            }
            try
            {
                var bright=Draw(false,false);File.WriteAllBytes(output+"/"+label+"-afterimage.png",read.EncodeToPNG());var stencilProbe=Draw(false,true);int changed=0,peak=0;for(int i=0;i<bright.Length;i++){peak=Mathf.Max(peak,bright[i].r);if(Mathf.Abs(bright[i].r-stencilProbe[i].r)+Mathf.Abs(bright[i].g-stencilProbe[i].g)+Mathf.Abs(bright[i].b-stencilProbe[i].b)>8)changed++;}
                ghost.SetColor("_BaseColor",new Color(1,1,1,.08f));var faded=Draw(false,false);int fadedPeak=0;foreach(var p in faded)fadedPeak=Mathf.Max(fadedPeak,p.r);var control=Draw(true,true);int red=0;foreach(var p in control)if(p.r>180&&p.g<40&&p.b<40)red++;
                if(peak<40||peak>100||fadedPeak>=peak||fadedPeak<5||changed!=0||red<100||ShaderUtil.ShaderHasError(ghost.shader)||ShaderUtil.ShaderHasError(body.shader)||ShaderUtil.ShaderHasError(ink.shader))throw new Exception(label+" alpha/stencil audit failed: peak="+peak+" faded="+fadedPeak+" leaked stencil pixels="+changed+" body control="+red);
                checks.Add(label+": real afterimage blend fades RGB "+peak+" -> "+fadedPeak+"; ghost writes no animal stencil (changed ink pixels="+changed+"); body/stain control draws "+red+" pixels");
            }
            finally{commands.Dispose();RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(read);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(mesh);UnityEngine.Object.DestroyImmediate(ghost);UnityEngine.Object.DestroyImmediate(body);UnityEngine.Object.DestroyImmediate(ink);}
        }
    }
}
#endif
