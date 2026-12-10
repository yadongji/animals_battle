using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Config;
using ArenaAnimals.Core;
using ArenaAnimals.Network;
namespace ArenaAnimals.Presentation
{
    // Four deformable paper layers, three prebuilt falling leaves. No colliders or bodies.
    public sealed class EdgeBushVisual:MonoBehaviour
    {
        private readonly Mesh[] _meshes=new Mesh[4];private readonly Vector3[][] _vertices=new Vector3[4][];
        private readonly Transform[] _layers=new Transform[4],_leaves=new Transform[3];private readonly Renderer[] _leafRenderers=new Renderer[3];
        private Transform _scorch;private Renderer _scorchRenderer;private MaterialPropertyBlock _block;private ushort _lastSequence;private float _leafAge=10;private int _seed;
        private static Material _material,_plain;private static Texture2D _fallback;private static Mesh _disk,_leafMesh;private static int _references;
        private static readonly int ColorId=Shader.PropertyToID("_Color");
        public bool IsScorched=>_scorch&&_scorch.gameObject.activeSelf;
        public Mesh LayerMesh(int i)=>_meshes[i];
        public void Initialize(int seed)
        {
            _references++;_seed=seed;_block=new MaterialPropertyBlock();
            if(!_material){var texture=Resources.Load<Texture2D>("VFX/Bush_Lamb2D");if(!texture)texture=_fallback=MakeGrass();_material=new Material(Shader.Find("Sprites/Default")){name="Shared_EdgeBush_Paper",mainTexture=texture,renderQueue=3001};_plain=new Material(Shader.Find("Sprites/Default")){name="Shared_EdgeBush_Leaves",renderQueue=3002};_disk=Disk();_leafMesh=Leaf();}
            var t=ItemBattleTuning.Current;
            for(int layer=0;layer<4;layer++)
            {
                var go=Node("GrassLayer_"+layer,transform);_layers[layer]=go.transform;go.transform.localPosition=new Vector3((layer%2==0?-.3f:.3f),.02f,(layer/2-.5f)*.75f);go.transform.localRotation=Quaternion.Euler(0,layer*47,0);
                var mesh=new Mesh{name="BushFlexibleGrid"};mesh.MarkDynamic();var v=new Vector3[14];var uv=new Vector2[14];var tri=new int[36];
                for(int row=0;row<7;row++){float y=row/6f;v[row*2]=new Vector3(-t.BushRadius*.82f,y*t.BushHeight,0);v[row*2+1]=new Vector3(t.BushRadius*.82f,y*t.BushHeight,0);uv[row*2]=new Vector2(0,y);uv[row*2+1]=new Vector2(1,y);if(row<6){int a=row*6,b=row*2;tri[a]=b;tri[a+1]=b+2;tri[a+2]=b+1;tri[a+3]=b+1;tri[a+4]=b+2;tri[a+5]=b+3;}}
                mesh.vertices=v;mesh.uv=uv;mesh.triangles=tri;mesh.bounds=new Bounds(Vector3.up*t.BushHeight*.5f,new Vector3(t.BushRadius*3,t.BushHeight*1.5f,t.BushRadius*3));_meshes[layer]=mesh;_vertices[layer]=v;Render(go,mesh,_material);
            }
            var ground=Node("ScorchedBush_Decal",transform);_scorch=ground.transform;_scorch.localPosition=Vector3.up*.024f;_scorch.localScale=Vector3.one*t.BushRadius;_scorchRenderer=Render(ground,_disk,_plain);_scorch.gameObject.SetActive(false);
            for(int i=0;i<3;i++){var leaf=Node("PooledFallingLeaf_"+i,transform);_leaves[i]=leaf.transform;_leafRenderers[i]=Render(leaf,_leafMesh,_plain);leaf.SetActive(false);}
        }
        private static GameObject Node(string name,Transform parent){var go=new GameObject(name);go.transform.SetParent(parent,false);ArenaSceneLayers.StampInteractable(go);return go;}
        private static Renderer Render(GameObject go,Mesh mesh,Material mat){go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;return r;}
        internal static Mesh Disk()
        {var m=new Mesh{name="Bush_UnitGroundDisk"};var v=new Vector3[34];var triangles=new int[96];for(int i=0;i<=32;i++){float a=i*Mathf.PI/16;v[i+1]=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));if(i<32){triangles[i*3]=0;triangles[i*3+1]=i+2;triangles[i*3+2]=i+1;}}m.vertices=v;m.triangles=triangles;m.RecalculateBounds();return m;}
        private static Mesh Leaf(){var m=new Mesh{name="Bush_LeafDiamond"};m.vertices=new[]{new Vector3(0,.18f,0),new Vector3(-.07f,0,0),new Vector3(0,-.12f,0),new Vector3(.07f,0,0)};m.triangles=new[]{0,1,2,0,2,3};m.RecalculateBounds();return m;}
        private static Texture2D MakeGrass()
        {
            const int size=128;var pixels=new Color32[size*size];for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                var p=new Vector2(x/(float)(size-1),y/(float)(size-1));float best=100;
                for(int i=0;i<11;i++){var root=new Vector2(.2f+(i%4)*.2f,.015f);var tip=new Vector2(.04f+i*.091f,.48f+.48f*Mathf.Abs(Mathf.Sin(i*1.73f)));var line=tip-root;float f=Mathf.Clamp01(Vector2.Dot(p-root,line)/line.sqrMagnitude);float d=Vector2.Distance(p,root+line*f)-(.065f*(1-f)+.006f);best=Mathf.Min(best,d);}
                if(best<.014f)pixels[y*size+x]=best>=0?new Color32(16,30,19,255):new Color32((byte)(34+y/6),(byte)(104+y/2),43,255);
            }
            var tex=new Texture2D(size,size,TextureFormat.RGBA32,false){name="Procedural_HandDrawnBush",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};tex.SetPixels32(pixels);tex.Apply(false,true);return tex;
        }
        private static float Clock
        {get{
#if ENABLE_MIRROR
            if(Mirror.NetworkServer.active||Mirror.NetworkClient.active)return (float)Mirror.NetworkTime.time;
#endif
            return Time.unscaledTime;}}
        public void TickPresentation(ActivePropSnapshot s,float dt)
        {
            var t=ItemBattleTuning.Current;int flags=(int)s.Direction.x;bool mapOn=(flags&8)==0,usable=mapOn&&(flags&1)==0&&s.Remaining<=0;float clock=Clock;
            if(_scorch.gameObject.activeSelf!=(mapOn&&s.Remaining>0))_scorch.gameObject.SetActive(mapOn&&s.Remaining>0);
            if(_scorch.gameObject.activeSelf){_block.SetColor(ColorId,new Color(.045f,.035f,.03f,Mathf.Clamp01(s.Remaining/.5f)*.68f));_scorchRenderer.SetPropertyBlock(_block);}
            ushort seq=(ushort)s.Direction.z;if(seq!=_lastSequence){_lastSequence=seq;_leafAge=Mathf.Max(0,t.BushRustleDuration-s.Age);}_leafAge+=dt;
            for(int layer=0;layer<4;layer++)
            {
                if(_layers[layer].gameObject.activeSelf!=usable)_layers[layer].gameObject.SetActive(usable);if(!usable)continue;
                var v=_vertices[layer];for(int row=0;row<7;row++){float f=row/6f;float sway=Mathf.Sin(clock*t.BushWindFrequency+_seed*2.4f+layer*.7f+f)*t.BushWindAmplitude; if(s.Age>0)sway+=Mathf.Sin(clock*47+layer)*.12f*Mathf.Clamp01(s.Age/t.BushRustleDuration);float x=sway*f*f;float y=f*t.BushHeight*(1+Mathf.Sin(clock*1.4f+layer)*.025f*f);v[row*2]=new Vector3(-t.BushRadius*.82f+x,y,0);v[row*2+1]=new Vector3(t.BushRadius*.82f+x,y,0);}_meshes[layer].SetVertices(v);
            }
            bool leafAlive=usable&&_leafAge<.65f;for(int i=0;i<3;i++){var leaf=_leaves[i];if(leaf.gameObject.activeSelf!=leafAlive)leaf.gameObject.SetActive(leafAlive);if(!leafAlive)continue;float angle=i*2.094f+seq*.8f,age=_leafAge;leaf.localPosition=new Vector3(Mathf.Sin(angle)*age*1.6f,.8f+age*1.9f-age*age*3,Mathf.Cos(angle)*age*1.6f);leaf.localRotation=Quaternion.Euler(20,clock*80+i*90,Mathf.Sin(clock*9+i)*40);_block.SetColor(ColorId,new Color(.35f,.72f,.12f,1-age/.65f));_leafRenderers[i].SetPropertyBlock(_block);}
        }
        private void OnDestroy(){for(int i=0;i<4;i++)if(_meshes[i])Destroy(_meshes[i]);if(--_references<=0){_references=0;if(_material)Destroy(_material);if(_plain)Destroy(_plain);if(_fallback)Destroy(_fallback);if(_disk)Destroy(_disk);if(_leafMesh)Destroy(_leafMesh);}}
    }
}
