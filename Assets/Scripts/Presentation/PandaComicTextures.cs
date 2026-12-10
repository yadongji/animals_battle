using UnityEngine;
namespace ArenaAnimals.Presentation
{
    /// <summary>Small immutable fallback motifs, generated once and shared by all visual pools.</summary>
    internal static class PandaComicTextures
    {
        private static Texture2D _cash,_paper,_dust,_noseBubble,_bubbleDrop;
        private static Material _notesMaterial,_glintMaterial;
        public static Material NotesMaterial=>_notesMaterial?_notesMaterial:_notesMaterial=new Material(Shader.Find("ArenaAnimals/BossComicPaper"));
        public static Texture2D Cash=>_cash?_cash:_cash=Page(true);
        public static Texture2D Paper=>_paper?_paper:_paper=Page(false);
        public static Texture2D Dust=>_dust?_dust:_dust=Cloud();
        public static Material GlintMaterial=>_glintMaterial?_glintMaterial:_glintMaterial=new Material(Shader.Find("ArenaAnimals/PandaGlassesGlint"));
        public static Texture2D NoseBubble=>_noseBubble?_noseBubble:_noseBubble=Bubble(false);
        public static Texture2D BubbleDrop=>_bubbleDrop?_bubbleDrop:_bubbleDrop=Bubble(true);
        private static Texture2D Finish(string name,int w,int h,Color32[] pixels)
        {var t=new Texture2D(w,h,TextureFormat.RGBA32,false){name=name,wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};t.SetPixels32(pixels);t.Apply(false,true);return t;}
        private static Texture2D Page(bool cash)
        {
            const int w=96,h=64;var pixels=new Color32[w*h];var ink=new Color32(24,36,27,255);var fill=cash?new Color32(132,213,111,255):new Color32(255,252,237,255);
            for(int y=4;y<h-4;y++)for(int x=4;x<w-4;x++){bool edge=x<8||x>=w-8||y<8||y>=h-8;var c=edge?ink:fill;if(cash&&((x-48)*(x-48)+(y-32)*(y-32)<130))c=new Color32(46,122,53,255);if(!cash&&x>18&&x<78&&y>18&&y<48&&y%9<3)c=new Color32(63,94,133,255);pixels[y*w+x]=c;}return Finish(cash?"BossCashNote":"BossContractPaper",w,h,pixels);
        }
        private static Texture2D Cloud()
        {
            const int w=96,h=64;var pixels=new Color32[w*h];for(int y=0;y<h;y++)for(int x=0;x<w;x++){float d=10;for(int i=0;i<3;i++){float dx=(x-(25+i*22))/24f,dy=(y-(i==1?34:26))/23f;d=Mathf.Min(d,dx*dx+dy*dy);}if(d<1)pixels[y*w+x]=d>.78f?new Color32(28,27,31,255):new Color32(255,253,240,255);}return Finish("PandaCelDustPuff",w,h,pixels);
        }
        private static Texture2D Bubble(bool drop)
        {
            const int w=128,h=160;var pixels=new Color32[w*h];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                float u=(x+.5f)/w,v=(y+.5f)/h;float cx=(u-.5f)/.42f,cy=(v-.58f)/.36f;
                float d=cx*cx+cy*cy;bool neck=v>.05f&&v<.38f&&Mathf.Abs(u-.5f)<.06f+v*.18f;
                if(d>=1&&!neck)continue;
                bool outline=d>.88f&&v>.30f||neck&&Mathf.Abs(u-.5f)>.035f+v*.18f;
                var c=outline?new Color32(92,146,177,220):new Color32(203,238,255,(byte)(drop?205:135));
                if(d<.88f&&u<.40f&&u>.28f&&v>.52f&&v<.77f)c=new Color32(255,255,255,240);
                if(d>.76f&&d<.90f&&u>.65f&&v<.65f)c=new Color32(244,253,255,210);
                pixels[y*w+x]=c;
            }
            return Finish(drop?"PandaBubbleWaterDrop":"PandaCelNoseBubble",w,h,pixels);
        }
    }
}
