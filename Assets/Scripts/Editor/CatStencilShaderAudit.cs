#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Editor
{
    /// <summary>Compiles and executes the actual pass from each available pipeline; no gameplay or pipeline-asset changes.</summary>
    public static class CatStencilShaderAudit
    {
        [Serializable]private sealed class Result{public bool passed;public string error,bodyShaderHash,stainShaderHash;public string[] checks;}
        private static string Hash(string path){using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","");}
        public static void Verify()
        {
            string output="Artifacts/cat-v2-stencil-20261208/shader-audit";Directory.CreateDirectory(output);var checks=new List<string>();string old=Shader.globalRenderPipeline;
            try
            {
                Run("",output,checks);
                if(Directory.Exists("Packages/com.unity.render-pipelines.universal/ShaderLibrary"))Run("UniversalPipeline",output,checks);
                else checks.Add("URP SDK headers are not present in this invocation; the Built-in pass was exercised");
                File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Result{passed=true,checks=checks.ToArray(),error="",bodyShaderHash=Hash("Assets/GameAssets/Shaders/URP_PaperStandee.shader"),stainShaderHash=Hash("Assets/GameAssets/Shaders/URP_PaperStainStencil.shader")},true));
            }
            catch(Exception e){File.WriteAllText(output+"/result.json",JsonUtility.ToJson(new Result{passed=false,error=e.ToString(),checks=checks.ToArray()},true));throw;}
            finally{Shader.globalRenderPipeline=old;}
        }
        private static void Run(string pipeline,string output,List<string> checks)
        {
            Shader.globalRenderPipeline=pipeline;var shader=Shader.Find("ArenaAnimals/PaperStandee");var inkShader=Shader.Find("ArenaAnimals/PaperStainStencil");var body=new Material(shader);var ink=new Material(inkShader);var quad=ArenaAnimals.Presentation.PaperStandeeRenderer.CreateFootQuad();string label=pipeline.Length==0?"BuiltIn":"URP17.3-SDK";
            var texture=new Texture2D(32,32,TextureFormat.RGBA32,false,true){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};var pixels=new Color32[1024];for(int y=0;y<32;y++)for(int x=0;x<32;x++){float dx=(x-15.5f)/15,dy=(y-15.5f)/15;pixels[y*32+x]=new Color32(255,255,255,(byte)(dx*dx+dy*dy<.75f?255:0));}texture.SetPixels32(pixels);texture.Apply();
            body.SetTexture("_BaseMap",texture);body.SetFloat("_FlashAmount",1);body.SetColor("_FlashColor",Color.white);ink.SetTexture("_BaseMap",Texture2D.whiteTexture);ink.SetTexture("_SilhouetteMap",texture);ink.SetColor("_BaseColor",Color.red);ink.SetVector("_StainParams",new Vector4(0,1,0,0));
            int bodyPass=body.FindPass(pipeline.Length==0?"PaperLitBuiltIn":"PaperLit"),inkPass=ink.FindPass(pipeline.Length==0?"StainBuiltIn":"StainURP");if(bodyPass<0||inkPass<0)throw new Exception(label+" did not select the intended shader subpasses");
            var rt=RenderTexture.GetTemporary(128,128,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);var previous=RenderTexture.active;var read=new Texture2D(128,128,TextureFormat.RGBA32,false,true);var commands=new CommandBuffer{name="StencilShaderReadback"};
            Color32[] Draw(bool drawInk)
            {
                commands.Clear();commands.SetRenderTarget(rt);commands.SetViewport(new Rect(0,0,128,128));commands.ClearRenderTarget(true,true,Color.clear);var view=Matrix4x4.TRS(new Vector3(0,0,-3),Quaternion.identity,Vector3.one).inverse;view=Matrix4x4.Scale(new Vector3(1,1,-1))*view;var projection=GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(-1,1,-.5f,1.5f,.1f,10),true);commands.SetViewProjectionMatrices(view,projection);commands.SetGlobalMatrix("unity_MatrixVP",projection*view);commands.SetGlobalMatrix("unity_MatrixV",view);commands.SetGlobalMatrix("glstate_matrix_projection",projection);commands.DrawMesh(quad,Matrix4x4.identity,body,0,bodyPass);if(drawInk)commands.DrawMesh(quad,Matrix4x4.identity,ink,0,inkPass);Graphics.ExecuteCommandBuffer(commands);RenderTexture.active=rt;read.ReadPixels(new Rect(0,0,128,128),0,0);read.Apply();return read.GetPixels32();
            }
            try
            {
                var before=Draw(false);var after=Draw(true);int visible=0,changed=0,overflow=0;for(int i=0;i<before.Length;i++){if(before[i].a>0)visible++;if(Mathf.Abs(before[i].r-after[i].r)+Mathf.Abs(before[i].g-after[i].g)+Mathf.Abs(before[i].b-after[i].b)>8){changed++;if(before[i].a==0)overflow++;}}
                File.WriteAllBytes(output+"/"+label+".png",read.EncodeToPNG());if(ShaderUtil.ShaderHasError(shader)||ShaderUtil.ShaderHasError(inkShader)||visible<30||changed<30||overflow!=0)throw new Exception(label+" stencil draw failed: visible="+visible+" changed="+changed+" overflow="+overflow);
                checks.Add(label+": actual selected body + stain passes compiled and drew "+changed+" ink pixels; outside-owner pixels="+overflow);
            }
            finally{commands.Dispose();RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);UnityEngine.Object.DestroyImmediate(read);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(quad);UnityEngine.Object.DestroyImmediate(body);UnityEngine.Object.DestroyImmediate(ink);}
        }
    }
}
#endif
