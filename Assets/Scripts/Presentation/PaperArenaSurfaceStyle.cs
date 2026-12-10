using UnityEngine;
using ArenaAnimals.Combat;

namespace ArenaAnimals.Presentation
{
    [ExecuteAlways,DisallowMultipleComponent,DefaultExecutionOrder(-1200)]
    public sealed class PaperArenaSurfaceStyle:MonoBehaviour
    {
        public Renderer GroundRenderer;
        public ArenaBoundaryComp WallRoot;
        public Texture2D GroundTexture,WallTexture;
        public Vector2 GroundTiling=Vector2.one,WallTiling=Vector2.one;
        public Color GroundTint=new(.38f,.37f,.34f),WallTint=new(.7f,.7f,.7f);
        private Renderer[] _walls;
        private MaterialPropertyBlock _block;
        private bool _dirty;
        private static readonly int Main=Shader.PropertyToID("_MainTex"),Base=Shader.PropertyToID("_BaseMap"),MainST=Shader.PropertyToID("_MainTex_ST"),BaseST=Shader.PropertyToID("_BaseMap_ST"),ColorId=Shader.PropertyToID("_Color"),BaseColor=Shader.PropertyToID("_BaseColor");
        private void OnEnable()=>ApplyTextures();
        private void OnValidate()=>_dirty=true;
        private void Update(){if(_dirty)ApplyTextures();}
        [ContextMenu("Apply Arena Textures")]
        public void ApplyTextures()
        {
            _block??=new MaterialPropertyBlock();
            EnsureGroundRenderer();
            if(WallRoot&&(_walls==null||_walls.Length==0))_walls=WallRoot.GetComponentsInChildren<Renderer>();
            Apply(GroundRenderer,GroundTexture,GroundTiling,GroundTint);
            if(_walls!=null)foreach(var wall in _walls)Apply(wall,WallTexture,WallTiling,WallTint);
            _dirty=false;
        }
        public void ApplyGroundOnly()
        {
            _block??=new MaterialPropertyBlock();
            EnsureGroundRenderer();
            Apply(GroundRenderer,GroundTexture,GroundTiling,GroundTint);
        }
        private void EnsureGroundRenderer()
        {
            if(GroundRenderer)return;
            var ground=GameObject.Find("圆盘_半径14米");
            if(ground)GroundRenderer=ground.GetComponent<Renderer>();
        }
        private void Apply(Renderer renderer,Texture2D texture,Vector2 tiling,Color tint)
        {
            if(!renderer)return;
            renderer.GetPropertyBlock(_block);
            var material=renderer.sharedMaterial;
            var original=material&&material.HasProperty(Main)?material.GetTexture(Main):material&&material.HasProperty(Base)?material.GetTexture(Base):Texture2D.whiteTexture;
            _block.SetTexture(Main,texture?texture:original?original:Texture2D.whiteTexture);_block.SetTexture(Base,texture?texture:original?original:Texture2D.whiteTexture);
            var st=texture?new Vector4(tiling.x,tiling.y,0,0):new Vector4(1,1,0,0);
            _block.SetVector(MainST,st);_block.SetVector(BaseST,st);
            var color=texture?tint:material&&material.HasProperty(ColorId)?material.GetColor(ColorId):Color.white;
            _block.SetColor(ColorId,color);_block.SetColor(BaseColor,color);renderer.SetPropertyBlock(_block);
        }
    }
}
