using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
using ArenaAnimals.Config;
namespace ArenaAnimals.Presentation
{
    /// <summary>Three reused world-space pose samples. Ghosts never cast shadows or write the animal stencil.</summary>
    public sealed class CatAfterimageTrail:MonoBehaviour
    {
        private const int Layers=3,Parts=12;
        private readonly PaperStandeeRenderer[] _ghosts=new PaperStandeeRenderer[Layers*Parts];
        private readonly bool[] _valid=new bool[Layers*Parts];
        private readonly float[] _ages=new float[Layers];
        private AnimalEntity _owner;private LayeredPaperRig _rig;private LayeredPaperPartSet _lastSet;
        private Transform _root;private Material _material;private int _next;private float _sample;private bool _wasFast;
        internal Color TrailTint=Color.white;
        public int VisibleLayers{get;private set;}
        public Material SharedMaterial=>_material;
        public Transform SamplePart(int layer,int part)=>_ghosts[Mathf.Clamp(layer,0,2)*Parts+Mathf.Clamp(part,0,11)]?.transform;
        public void Initialize(AnimalEntity owner,LayeredPaperRig rig)
        {
            _owner=owner;_rig=rig;if(_root)return;_material=Resources.Load<Material>("CatAfterimage");if(!_material)return;
            _root=new GameObject("CatAfterimagePool_"+owner.EntityId).transform;_root.SetParent(owner.transform.parent,false);
            for(int i=0;i<_ghosts.Length;i++)
            {
                var p=new GameObject("CatPoseGhost_"+i).AddComponent<PaperStandeeRenderer>();p.transform.SetParent(_root,false);p.PaperMaterial=_material;p.Width=p.Height=1;p.EnsureGeometry();p.Renderer.shadowCastingMode=ShadowCastingMode.Off;p.Renderer.receiveShadows=false;p.Renderer.enabled=false;_ghosts[i]=p;
            }
            Clear();
        }
        public void Clear(){VisibleLayers=0;_wasFast=false;_sample=0;for(int i=0;i<Layers;i++)_ages[i]=10;for(int i=0;i<_ghosts.Length;i++)if(_ghosts[i]&&_ghosts[i].Renderer)_ghosts[i].Renderer.enabled=false;}
        private void Capture(int layer,Vector3 behind,float age)
        {
            _ages[layer]=age;
            for(int part=0;part<Parts;part++)
            {
                int i=layer*Parts+part;var source=_rig.PartRenderer(part);var target=_ghosts[i];_valid[i]=source&&source.Renderer&&source.Renderer.enabled&&source.CurrentTexture;if(!_valid[i]){target.Renderer.enabled=false;continue;}
                if(target.QuadMesh!=source.QuadMesh){target.QuadMesh=source.QuadMesh;target.EnsureGeometry();}target.Renderer.shadowCastingMode=ShadowCastingMode.Off;target.Renderer.receiveShadows=false;
                var mesh=source.Renderer.transform;target.transform.SetPositionAndRotation(mesh.position+behind,mesh.rotation);target.transform.localScale=mesh.lossyScale;
                target.Texture=source.CurrentTexture;target.SetAppearance(source.CurrentTexture,Color.white,0,Color.white);
            }
        }
        internal void TickPresentation(float dt,bool fast,Vector3 direction)
        {
            if(!_root||!_owner||!_rig)return;
            if(!_owner.IsAlive||_owner.IsRestingAtChair||_owner.IsRestingSpectator||_owner.IsCarried||!_rig.IsActive){Clear();return;}
            if(_lastSet!=_rig.Parts){Clear();_lastSet=_rig.Parts;}
            var tune=CatCombatTuning.Current;var rooster=AllStarCombatTuning.Current;bool shoulder=_owner.AnimalConfigId==1005;
            float interval=shoulder?rooster.RoosterAfterimageInterval:tune.AfterimageInterval,spacing=shoulder?rooster.RoosterAfterimageSpacing:tune.AfterimageSpacing;
            float opacity=shoulder?rooster.RoosterAfterimageAlpha:tune.AfterimageAlpha;
            float scale=_owner.VisualRig.TotalVisualScale;float life=Mathf.Max(.04f,shoulder?rooster.RoosterAfterimageLifetime:tune.AfterimageLifetime);
            for(int i=0;i<Layers;i++)_ages[i]+=dt;
            if(fast)
            {
                if(!_wasFast){for(int i=0;i<Layers;i++)Capture(i,-direction*spacing*(i+1)*scale,i*interval);_next=0;_sample=0;}
                _sample+=dt;if(_sample>=Mathf.Max(.005f,interval)){_sample=0;Capture(_next,-direction*spacing*scale,0);_next=(_next+1)%Layers;}
            }
            _wasFast=fast;VisibleLayers=0;
            for(int layer=0;layer<Layers;layer++)
            {
                float t=Mathf.Clamp01(_ages[layer]/life),alpha=opacity*(1-t)*(1-t);bool visible=alpha>.003f;bool any=false;
                for(int part=0;part<Parts;part++){int i=layer*Parts+part;var p=_ghosts[i];bool show=visible&&_valid[i];p.Renderer.enabled=show;if(!show)continue;any=true;p.SetAppearance(p.CurrentTexture,new Color(TrailTint.r,TrailTint.g,TrailTint.b,alpha),0,Color.white);}
                if(any)VisibleLayers++;
            }
        }
        private void OnDisable()=>Clear();
        private void OnDestroy(){if(_root)Destroy(_root.gameObject);}
    }
}
