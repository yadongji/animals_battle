using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Presentation
{
    internal static class PandaRollGeometry
    {
        private static Material _cream,_black,_pink,_white,_ink,_dust,_arc;private static Mesh _band,_quad,_cube;
        public static Material Flat(Color colour)
        {var material=new Material(Shader.Find("ArenaAnimals/PandaRollCel"));material.SetColor("_Color",colour);return material;}
        public static Material DustMaterial
        {get{if(!_dust){_dust=Flat(Color.white);_dust.mainTexture=PandaComicTextures.Dust;Transparent(_dust);}return _dust;}}
        public static Material ArcMaterial
        {get{if(!_arc){_arc=Flat(new Color(1,1,1,.48f));Transparent(_arc);}return _arc;}}
        private static void Transparent(Material material){material.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);material.renderQueue=3000;}
        public static Mesh Quad=>_quad?_quad:_quad=PaperStandeeRenderer.CreateFootQuad();
        private static Transform Sphere(Transform parent,string name,Vector3 position,Vector3 radius,Material material,bool ink=true)
        {
            var node=ComedyPropGeometry.MeshNode(name,parent,ComedyPropGeometry.UnitSphere,material);node.localPosition=position;node.localScale=radius*2;
            if(ink)ComedyPropGeometry.MeshNode(name+"_Ink",node,ComedyPropGeometry.UnitSphere,_ink).localScale=Vector3.one*1.07f;return node;
        }
        private static void Stroke(Transform parent,Vector3 from,Vector3 to,Material material)
        {
            if(!_cube){var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);cube.SetActive(false);_cube=cube.GetComponent<MeshFilter>().sharedMesh;cube.GetComponent<Collider>().enabled=false;if(Application.isPlaying)Object.Destroy(cube);else Object.DestroyImmediate(cube);}
            var t=ComedyPropGeometry.MeshNode("InkSquintStroke",parent,_cube,material);t.localPosition=(from+to)*.5f;t.localRotation=Quaternion.FromToRotation(Vector3.up,to-from);t.localScale=new Vector3(.035f,(to-from).magnitude,.025f);
        }
        public static Transform Create(Transform parent)
        {
            if(!_cream){_cream=Flat(new Color(1,.96f,.86f));_black=Flat(new Color(.025f,.025f,.03f));_pink=Flat(new Color(1,.34f,.36f));_white=Flat(Color.white);_ink=Resources.Load<Material>("ComedyOutline");}
            var spin=new GameObject("PandaMeatBallSpin").transform;spin.SetParent(parent,false);
            Sphere(spin,"CreamMeatBall",Vector3.zero,new Vector3(1,1.02f,.95f),_cream);
            if(!_band)
            {
                // Several latitude rings follow the convex belly. A two-edge cylindrical strip cuts
                // through the sphere at its equator and produces white sawtooth holes while rolling.
                const int n=64,rows=8,stride=rows+1;var vertices=new Vector3[(n+1)*stride];var triangles=new int[n*rows*6];
                for(int i=0;i<=n;i++){float a=i*Mathf.PI*2/n;for(int j=0;j<=rows;j++){float y=Mathf.Lerp(-.27f,.24f,j/(float)rows),r=Mathf.Sqrt(1-y*y/(1.02f*1.02f))*1.035f;vertices[i*stride+j]=new Vector3(Mathf.Sin(a)*r,y,Mathf.Cos(a)*r*.95f);if(i<n&&j<rows){int k=i*stride+j,t=(i*rows+j)*6;triangles[t]=k;triangles[t+1]=k+stride;triangles[t+2]=k+1;triangles[t+3]=k+1;triangles[t+4]=k+stride;triangles[t+5]=k+stride+1;}}}
                _band=new Mesh{name="PandaWideBlackShoulderBand"};_band.vertices=vertices;_band.triangles=triangles;_band.RecalculateNormals();_band.RecalculateBounds();
            }
            ComedyPropGeometry.MeshNode("WideBlackShoulderBand",spin,_band,_black);
            Sphere(spin,"RoundFacePatch",new Vector3(0,.15f,.80f),new Vector3(.64f,.55f,.27f),_cream);
            for(int s=-1;s<=1;s+=2)
            {
                Sphere(spin,"RoundBlackEar",new Vector3(s*.55f,.88f,.12f),new Vector3(.24f,.26f,.18f),_black);
                var eye=Sphere(spin,"BlackEyePatch",new Vector3(s*.23f,.21f,1.015f),new Vector3(.18f,.22f,.065f),_black,false);eye.localRotation=Quaternion.Euler(0,0,s*18);
                Sphere(spin,"WhiteComicEye",new Vector3(s*.23f,.23f,1.074f),new Vector3(.09f,.115f,.028f),_white,false);
                Stroke(spin,new Vector3(s*.29f,.29f,1.105f),new Vector3(s*.20f,.23f,1.108f),_black);Stroke(spin,new Vector3(s*.20f,.23f,1.108f),new Vector3(s*.29f,.17f,1.105f),_black);
                Sphere(spin,"CurledBlackArm",new Vector3(s*.88f,-.12f,.05f),new Vector3(.27f,.38f,.30f),_black);
                Sphere(spin,"TuckedBlackFoot",new Vector3(s*.4f,-.75f,.4f),new Vector3(.27f,.23f,.31f),_black);
            }
            Sphere(spin,"TinyBlackNose",new Vector3(0,.02f,1.095f),new Vector3(.105f,.075f,.04f),_black,false);
            Sphere(spin,"ScreamingOMouth",new Vector3(0,-.23f,1.04f),new Vector3(.13f,.17f,.07f),_black,false);
            Sphere(spin,"PinkMouthInside",new Vector3(0,-.25f,1.105f),new Vector3(.07f,.10f,.018f),_pink,false);
            Sphere(spin,"RoundBacksideTail",new Vector3(0,-.25f,-.95f),new Vector3(.28f,.26f,.24f),_cream);
            return spin;
        }
    }
}
