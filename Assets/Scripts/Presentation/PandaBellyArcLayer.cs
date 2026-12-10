using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Presentation
{
    /// <summary>Full-canvas overlays share the belly bone, material and property-block path.</summary>
    [DisallowMultipleComponent]
    public sealed class PandaBellyArcLayer : MonoBehaviour
    {
        [Min(0)]public float LowerThreshold=.004f,UpperThreshold=.030f,SpringVelocityLead=.035f,VerticalSpeedGain=.012f;
        [Range(0,1)]public float DigestionOpacity=.45f;
        private PaperStandeeRenderer _upper,_lower;
        public PaperStandeeRenderer Upper=>_upper;public PaperStandeeRenderer Lower=>_lower;
        public float UpperAlpha{get;private set;}public float LowerAlpha{get;private set;}
        public void Configure(LayeredPaperPartSet set,Vector2 size,Mesh mesh)
        {
            _upper=Make(transform,"BellyArc_Upper",set.BellyArcUpper,size,mesh);
            _lower=Make(transform,"BellyArc_Lower",set.BellyArcLower,size,mesh);
            Apply(0,1,Color.white,0,Color.white);
        }
        private static PaperStandeeRenderer Make(Transform parent,string name,Texture2D texture,Vector2 size,Mesh mesh)
        {
            var node=parent.Find(name);if(!node){node=new GameObject(name).transform;node.SetParent(parent,false);}
            node.localPosition=new Vector3(0,0,-.001f);node.localRotation=Quaternion.identity;node.localScale=Vector3.one;
            var paper=node.GetComponent<PaperStandeeRenderer>();if(!paper)paper=node.gameObject.AddComponent<PaperStandeeRenderer>();
            paper.PaperMaterial=PandaComicTextures.NotesMaterial;paper.QuadMesh=mesh;paper.Texture=texture;paper.Width=size.x;paper.Height=size.y;paper.EnsureGeometry();
            paper.Renderer.shadowCastingMode=ShadowCastingMode.Off;paper.Renderer.receiveShadows=false;paper.Renderer.enabled=texture;return paper;
        }
        public void TickPresentation(float displacement,float springVelocity,float verticalSpeed,bool digesting,float erasure,Color tint,float flash,Color flashColor)
        {
            float signal=displacement+springVelocity*SpringVelocityLead+Mathf.Max(0,verticalSpeed)*VerticalSpeedGain;
            // Unity SmoothStep(from,to,t) does not normalize thresholds. Map the signal to 0..1 first.
            float up=Mathf.SmoothStep(0,1,Mathf.InverseLerp(LowerThreshold,Mathf.Max(LowerThreshold+.00001f,UpperThreshold),signal));
            float opacity=(digesting?DigestionOpacity:1)*(1-Mathf.Clamp01(erasure));
            Apply(up*opacity,(1-up)*opacity,tint,flash,flashColor);
        }
        private void Apply(float upper,float lower,Color tint,float flash,Color flashColor)
        {
            UpperAlpha=upper;LowerAlpha=lower;
            if(_upper){var color=tint;color.a*=upper;_upper.SetAppearance(_upper.Texture,color,flash,flashColor);_upper.Renderer.enabled=_upper.Texture&&upper>.001f;}
            if(_lower){var color=tint;color.a*=lower;_lower.SetAppearance(_lower.Texture,color,flash,flashColor);_lower.Renderer.enabled=_lower.Texture&&lower>.001f;}
        }
        internal static void CreateFrozen(Transform belly,LayeredPaperPartSet set,Vector2 size,Mesh mesh,Color tint,float erasure)
        {
            if(!set.BellyArcLower)return;var lower=Make(belly,"BellyArc_Lower",set.BellyArcLower,size,mesh);
            tint.a*=1-Mathf.Clamp01(erasure);lower.SetAppearance(lower.Texture,tint,0,Color.white);
        }
    }
}
