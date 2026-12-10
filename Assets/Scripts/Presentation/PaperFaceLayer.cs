using System;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace ArenaAnimals.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class PaperFaceLayer : MonoBehaviour
    {
        [SerializeField, HideInInspector] private PaperStandeeRenderer front, back;
        public bool CustomFaceOverridesAllExpressions;
        [Tooltip("Local PNG file; use Load Custom Face PNG in this component's context menu during Play.")]
        public string CustomPngPath;
        public string LastLoadError { get; private set; } = "";
        public Texture2D CustomTexture { get; private set; }
        public Texture2D CurrentTexture { get; private set; }
        public EFaceExpression CurrentExpression { get; private set; }
        public PaperStandeeRenderer Front => front;
        public PaperStandeeRenderer Back => back;
        [Range(.5f,1)]public float CrushedFaceHeight=.68f;
        public bool EnableCrushedEyeComedy=true;
        private readonly PaperStandeeRenderer[] _pupils=new PaperStandeeRenderer[4];private bool _crushed;
        private bool _fullHead;
        public bool IsFullHeadPresentation=>_fullHead;
        public void SetFullHeadPresentation(bool enabled)
        {
            _fullHead=enabled;if(!enabled)return;if(front&&front.Renderer)front.Renderer.enabled=false;if(back&&back.Renderer)back.Renderer.enabled=false;for(int i=0;i<4;i++)if(_pupils[i])_pupils[i].gameObject.SetActive(false);
        }
        private static Texture2D _headacheSquintTex;
        private static Texture2D HeadacheSquintTexture => _headacheSquintTex ? _headacheSquintTex : _headacheSquintTex = BuildHeadacheSquintTexture();
        public Vector3 LeftPupilLocalPosition=>_pupils[0]?_pupils[0].transform.localPosition:Vector3.zero;
        private static PaperStandeeRenderer Ensure(Transform parent, string name)
        {
            var node = parent.Find(name); if (!node) { node = new GameObject(name).transform; node.SetParent(parent,false); }
            var renderer = node.GetComponent<PaperStandeeRenderer>(); if (!renderer) renderer = node.gameObject.AddComponent<PaperStandeeRenderer>();
            return renderer;
        }
        public void Configure(Material material, Mesh mesh, Vector3 offset, Vector2 size)
        {
            if (!front) front = Ensure(transform,"FaceQuad"); if (!back) back = Ensure(transform,"FaceQuadBack");
            float depth = Mathf.Max(.002f, Mathf.Abs(offset.z));
            ConfigureSide(front,material,mesh,new Vector3(offset.x,offset.y,-depth),size);
            ConfigureSide(back,material,mesh,new Vector3(offset.x,offset.y,depth),size);
            if(!_pupils[0])
            {
                var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");
                for(int i=0;i<4;i++){var pupil=Ensure(i<2?front.transform:back.transform,i%2==0?"PeekingPupilLeft":"PeekingPupilRight");pupil.PaperMaterial=material;pupil.QuadMesh=mesh;pupil.Width=.09f;pupil.Height=.11f;pupil.EnsureGeometry();pupil.Texture=resources?resources.PupilTexture:null;pupil.SetAppearance(pupil.Texture,Color.white,0,Color.white);pupil.Renderer.shadowCastingMode=ShadowCastingMode.Off;pupil.gameObject.SetActive(false);_pupils[i]=pupil;}
            }
        }
        public void SetCrushedPresentation(bool crushed,float clock,float bodyScaleY)
        {
            _crushed=crushed&&EnableCrushedEyeComedy;float counter=_crushed?CrushedFaceHeight/Mathf.Max(.1f,bodyScaleY):1;
            if(front)front.transform.localScale=new Vector3(1,counter,1);if(back)back.transform.localScale=new Vector3(1,counter,1);
            for(int i=0;i<4;i++){var pupil=_pupils[i];if(!pupil)continue;pupil.gameObject.SetActive(_crushed);if(!_crushed)continue;var side=i<2?front:back;pupil.transform.localPosition=new Vector3(((i%2==0?.25f:.75f)-.5f)*side.Width+Mathf.Cos(clock*4.7f)*.047f,side.Height*.64f-.055f+Mathf.Sin(clock*4.7f)*.027f,i<2?-.006f:.006f);}
        }
        private static void ConfigureSide(PaperStandeeRenderer side, Material material, Mesh mesh, Vector3 offset, Vector2 size)
        {
            side.transform.localPosition=offset; side.transform.localRotation=Quaternion.identity; side.transform.localScale=Vector3.one;
            if (side.PaperMaterial != material || side.QuadMesh != mesh || side.Width != size.x || side.Height != size.y || !side.Renderer)
            { side.PaperMaterial=material;side.QuadMesh=mesh;side.Width=size.x;side.Height=size.y;side.EnsureGeometry(); }
            // Faces receive the same lighting but do not stamp separate facial shadows onto the body.
            side.Renderer.shadowCastingMode=ShadowCastingMode.Off; side.Renderer.receiveShadows=true;
        }
        public void SetExpression(FaceExpressionSet set, EFaceExpression expression, Color tint, float flash, Color flashColor)
        {
            CurrentExpression=expression;
            Texture2D resolved = expression == EFaceExpression.HeadacheSquint ? HeadacheSquintTexture : (set ? set.Resolve(expression) : null);
            if(expression==EFaceExpression.WeakStink&&StudyDeskPresentationResources.Current)resolved=StudyDeskPresentationResources.Current.WeakFace;
            CurrentTexture=CustomTexture && (CustomFaceOverridesAllExpressions || expression==EFaceExpression.Normal) ? CustomTexture : resolved;
            bool visible=CurrentTexture&&!_fullHead;
            if (front && front.Renderer) { front.Renderer.enabled=visible; if(visible)front.SetAppearance(CurrentTexture,tint,flash,flashColor); }
            if (back && back.Renderer) { back.Renderer.enabled=visible; if(visible)back.SetAppearance(CurrentTexture,tint,flash,flashColor); }
            for(int i=0;i<4;i++)if(_pupils[i]){bool show=!_fullHead&&_crushed&&expression==EFaceExpression.CrushedPeek;_pupils[i].gameObject.SetActive(show);if(show)_pupils[i].SetAppearance(_pupils[i].Texture,tint,flash,flashColor);}
        }
        [ContextMenu("Load Custom Face PNG")]
        private void LoadFromInspector() => LoadCustomFaceTexture(CustomPngPath);
        public bool LoadCustomFaceTexture(string pngPath)
        {
            LastLoadError=""; Texture2D decoded=null;
            try
            {
                if(string.IsNullOrWhiteSpace(pngPath)||!File.Exists(pngPath)) { LastLoadError="PNG file not found.";return false; }
                var info=new FileInfo(pngPath); if(info.Length<33||info.Length>8*1024*1024) { LastLoadError="PNG must be at most 8 MB.";return false; }
                var data=File.ReadAllBytes(pngPath);
                if(data[0]!=137||data[1]!=80||data[2]!=78||data[3]!=71||data[4]!=13||data[5]!=10||data[6]!=26||data[7]!=10) { LastLoadError="Expected a PNG image.";return false; }
                uint width=ReadBigEndian(data,16),height=ReadBigEndian(data,20);
                if(width==0||height==0||width>4096||height>4096) { LastLoadError="PNG dimensions must be 1..4096.";return false; }
                decoded=new Texture2D(2,2,TextureFormat.RGBA32,true);
                if(!ImageConversion.LoadImage(decoded,data,true)) { LastLoadError="Could not decode PNG.";Release(decoded);return false; }
                decoded.name="CustomFace";decoded.wrapMode=TextureWrapMode.Clamp;decoded.filterMode=FilterMode.Bilinear;
                var old=CustomTexture; CustomTexture=decoded;decoded=null;Release(old);CustomPngPath=pngPath;return true;
            }
            catch(Exception exception) when(exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            { LastLoadError=exception.Message;Release(decoded);return false; }
        }
        private static uint ReadBigEndian(byte[] data,int offset)=>((uint)data[offset]<<24)|((uint)data[offset+1]<<16)|((uint)data[offset+2]<<8)|data[offset+3];
        [ContextMenu("Clear Custom Face")]
        public void ClearCustomFace(){var old=CustomTexture;CustomTexture=null;Release(old);}
        private static void Release(UnityEngine.Object value){if(!value)return;if(Application.isPlaying)Destroy(value);else DestroyImmediate(value);}
        private static Texture2D BuildHeadacheSquintTexture()
        {
            const int w=256,h=256;var tex=new Texture2D(w,h,TextureFormat.RGBA32,false){name="ProceduralFace_HeadacheSquint",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
            var px=new Color32[w*h];
            void PaintDisk(float cx,float cy,float rx,float ry,Color32 c)
            {
                int x0=Mathf.Max(0,Mathf.FloorToInt(cx-rx-1)),x1=Mathf.Min(w-1,Mathf.CeilToInt(cx+rx+1));
                int y0=Mathf.Max(0,Mathf.FloorToInt(cy-ry-1)),y1=Mathf.Min(h-1,Mathf.CeilToInt(cy+ry+1));
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {float dx=(x-cx)/rx,dy=(y-cy)/ry;if(dx*dx+dy*dy<=1f)px[y*w+x]=c;}
            }
            void PaintSegment(Vector2 a,Vector2 b,float r,Color32 c)
            {
                int steps=Mathf.Max(4,Mathf.CeilToInt(Vector2.Distance(a,b)*2f));
                for(int i=0;i<=steps;i++){var p=Vector2.Lerp(a,b,i/(float)steps);PaintDisk(p.x,p.y,r,r,c);}
            }
            var ink=new Color32(28,24,34,255);var blush=new Color32(255,120,145,175);var tear=new Color32(110,218,255,245);
            // 委屈泛红脸颊
            PaintDisk(62,108,24,14,blush);PaintDisk(194,108,24,14,blush);
            // 左眼 '>' 紧闭痛哭
            PaintSegment(new Vector2(46,184),new Vector2(102,158),7.5f,ink);
            PaintSegment(new Vector2(102,158),new Vector2(46,132),7.5f,ink);
            // 右眼 '<' 紧闭痛哭
            PaintSegment(new Vector2(210,184),new Vector2(154,158),7.5f,ink);
            PaintSegment(new Vector2(154,158),new Vector2(210,132),7.5f,ink);
            // 眼角飙出的小泪滴
            PaintDisk(30,152,9,7,tear);PaintDisk(226,152,9,7,tear);
            // 嘴巴 '～～～～' 颤抖波浪线
            Vector2 prev=new Vector2(68,92);
            for(int i=1;i<=36;i++)
            {
                float t=i/36f;
                float x=Mathf.Lerp(68,188,t);
                float y=92+Mathf.Sin(t*Mathf.PI*6f)*13f;
                var cur=new Vector2(x,y);PaintSegment(prev,cur,6.2f,ink);prev=cur;
            }
            tex.SetPixels32(px);tex.Apply(false,true);return tex;
        }
        private void OnDestroy()=>ClearCustomFace();
    }
}
