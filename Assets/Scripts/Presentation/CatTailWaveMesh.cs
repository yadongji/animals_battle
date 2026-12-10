using UnityEngine;
namespace ArenaAnimals.Presentation
{
    internal sealed class CatTailWaveMesh
    {
        private readonly Vector3[] _vertices=new Vector3[18];
        public Mesh Mesh{get;}
        public CatTailWaveMesh()
        {
            Mesh=new Mesh{name="CatTail_StripCached"};var uv=new Vector2[18];var normals=new Vector3[18];var triangles=new int[48];
            for(int y=0;y<9;y++)for(int x=0;x<2;x++){int i=y*2+x;_vertices[i]=new Vector3(x-.5f,y/8f,0);uv[i]=new Vector2(x,y/8f);normals[i]=Vector3.back;}
            for(int y=0;y<8;y++){int a=y*2,t=y*6;triangles[t]=a;triangles[t+1]=a+2;triangles[t+2]=a+1;triangles[t+3]=a+1;triangles[t+4]=a+2;triangles[t+5]=a+3;}
            Mesh.MarkDynamic();Mesh.vertices=_vertices;Mesh.uv=uv;Mesh.normals=normals;Mesh.triangles=triangles;Mesh.bounds=new Bounds(new Vector3(0,.5f,0),new Vector3(1.5f,1.1f,.1f));
        }
        public void Tick(float clock,float frequency,float amplitude)
        {if(!Mesh)return;for(int y=0;y<9;y++){float f=y/8f;float wave=Mathf.Sin(clock*frequency-f*Mathf.PI*2)*amplitude*f;_vertices[y*2]=new Vector3(-.5f+wave,f,0);_vertices[y*2+1]=new Vector3(.5f+wave,f,0);}Mesh.SetVertices(_vertices);}
        public void Dispose(){if(Application.isPlaying)Object.Destroy(Mesh);else Object.DestroyImmediate(Mesh);}
    }
}
