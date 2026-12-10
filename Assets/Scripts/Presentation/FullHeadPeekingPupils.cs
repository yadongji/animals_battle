using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Presentation
{
    /// <summary>Four cached quads: two eyes on each face of the paper. No runtime texture writes.</summary>
    public sealed class FullHeadPeekingPupils:MonoBehaviour
    {
        private readonly PaperStandeeRenderer[] _eyes=new PaperStandeeRenderer[4];private LayeredPaperPartSet _set;private Vector2 _size;
        public Vector3 LeftPosition=>_eyes[0]?_eyes[0].transform.localPosition:Vector3.zero;
        public bool Visible{get;private set;}
        public bool AutoAnimate;
        private void LateUpdate(){if(AutoAnimate&&Visible)Tick(true,Time.unscaledTime,Color.white,0,Color.white);}
        public void Configure(LayeredPaperPartSet set,Vector2 headSize,Material material,Mesh mesh)
        {
            _set=set;_size=headSize;var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");
            for(int i=0;i<4;i++){if(!_eyes[i]){string name=i==0?"PeekingPupilLeft":i==1?"PeekingPupilRight":i==2?"PeekingPupilLeftBack":"PeekingPupilRightBack";var node=transform.Find(name);if(!node){node=new GameObject(name).transform;node.SetParent(transform,false);}_eyes[i]=node.GetComponent<PaperStandeeRenderer>();if(!_eyes[i])_eyes[i]=node.gameObject.AddComponent<PaperStandeeRenderer>();}
                var eye=_eyes[i];eye.PaperMaterial=material;eye.QuadMesh=mesh;eye.Width=set.PupilSize.x;eye.Height=set.PupilSize.y;eye.Texture=resources?resources.PupilTexture:null;eye.EnsureGeometry();eye.Renderer.shadowCastingMode=ShadowCastingMode.Off;eye.gameObject.SetActive(false);}
        }
        public void Tick(bool visible,float clock,Color tint,float flash,Color flashColour)
        {
            Visible=visible;for(int i=0;i<4;i++){var eye=_eyes[i];if(!eye)continue;if(eye.gameObject.activeSelf!=visible)eye.gameObject.SetActive(visible);if(!visible)continue;
                var uv=i%2==0?_set.LeftPupilUV:_set.RightPupilUV;float x=(uv.x-.5f)*_size.x+Mathf.Cos(clock*4.7f)*_set.PupilOrbitRadius,y=uv.y*_size.y-eye.Height*.5f+Mathf.Sin(clock*4.7f)*_set.PupilOrbitRadius*.6f;
                eye.transform.localPosition=new Vector3(x,y,i<2?-.006f:.006f);eye.SetAppearance(eye.Texture,tint,flash,flashColour);}
        }
        public void CopyTo(Transform destination,Material material,Mesh mesh)
        {
            if(!Visible)return;for(int i=0;i<4;i++){var source=_eyes[i];if(!source)continue;var copy=new GameObject(source.name).AddComponent<PaperStandeeRenderer>();copy.transform.SetParent(destination,false);copy.transform.localPosition=source.transform.localPosition;copy.Width=source.Width;copy.Height=source.Height;copy.Texture=source.Texture;copy.PaperMaterial=material;copy.QuadMesh=mesh;copy.EnsureGeometry();copy.SetAppearance(copy.Texture,Color.white,0,Color.white);copy.Renderer.shadowCastingMode=ShadowCastingMode.Off;}
        }
    }
}
