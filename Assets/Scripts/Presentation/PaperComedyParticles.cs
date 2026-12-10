using UnityEngine;
using UnityEngine.Rendering;

namespace ArenaAnimals.Presentation
{
    public sealed class PaperComedyParticles:MonoBehaviour
    {
        private ParticleSystem _dust;
        private readonly Transform[] _stars=new Transform[3];
        private float _nextDrift;
        private Camera _camera;
        private readonly PaperStandeeRenderer[] _ghosts=new PaperStandeeRenderer[3];private readonly float[] _ghostLife=new float[3];private float _nextGhost;private int _ghostIndex;
        public int StepBursts {get;private set;}
        public int ImpactBursts {get;private set;}
        public int DustParticleCount=>_dust?_dust.particleCount:0;
        public bool DriftSmokeActive {get;private set;}
        public bool StarsVisible {get;private set;}
        private void Awake()
        {
            var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");if(!resources)return;
            var node=new GameObject("FootDust");node.transform.SetParent(transform,false);_dust=node.AddComponent<ParticleSystem>();_dust.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=_dust.main;main.loop=true;main.playOnAwake=false;main.duration=1;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.useUnscaledTime=true;main.maxParticles=128;main.startLifetime=.35f;main.startSize=.12f;main.startSpeed=0;main.gravityModifier=-.05f;
            var emission=_dust.emission;emission.enabled=false;var shape=_dust.shape;shape.enabled=false;
            var color=_dust.colorOverLifetime;color.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(.7f,0),new GradientAlphaKey(0,1)});color.color=gradient;
            var renderer=_dust.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=resources.DustMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            _dust.Play();
            var source=GetComponent<PaperBillboardVisual>();var material=ComedyVfxCatalog.Current.PolishPaperMaterial;
            for(int i=0;i<3;i++){var ghost=new GameObject("PooledSlideAfterimage").AddComponent<PaperStandeeRenderer>();ghost.transform.SetParent(ArenaAnimals.GameMode.ArenaWorld.Instance?ArenaAnimals.GameMode.ArenaWorld.Instance.RoundRoot:transform,false);ghost.PaperMaterial=material?material:resources.PaperMaterial;ghost.QuadMesh=resources.QuadMesh;ghost.Width=source?source.Width:1;ghost.Height=source?source.Height:1.6f;ghost.EnsureGeometry();ghost.Renderer.shadowCastingMode=ShadowCastingMode.Off;ghost.gameObject.SetActive(false);_ghosts[i]=ghost;}
            for(int i=0;i<_stars.Length;i++)
            {
                var star=new GameObject("OrbitStunStar"+i);star.transform.SetParent(transform,false);_stars[i]=star.transform;
                var paper=star.AddComponent<PaperStandeeRenderer>();paper.PaperMaterial=resources.PaperMaterial;paper.QuadMesh=resources.QuadMesh;
                paper.Texture=resources.StarTexture;paper.Width=paper.Height=.18f;paper.EnsureGeometry();paper.SetAppearance(resources.StarTexture,Color.white,0,Color.white);
                paper.Renderer.shadowCastingMode=ShadowCastingMode.Off;star.SetActive(false);
            }
        }
        public void Step(Vector3 foot){StepBursts++;Emit(foot,4,false,.12f);}
        public void Impact(Vector3 foot){ImpactBursts++;Emit(foot,14,true,.22f);}
        public void TickAfterimage(bool active,PaperStandeeRenderer source,Vector3 position,Quaternion rotation,Vector3 scale)
        {
            float dt=ComedyLabController.VisualDeltaTime;for(int i=0;i<3;i++){_ghostLife[i]=Mathf.Max(0,_ghostLife[i]-dt);var ghost=_ghosts[i];if(!ghost)continue;ghost.gameObject.SetActive(_ghostLife[i]>0);if(_ghostLife[i]>0)ghost.SetAppearance(ghost.Texture,new Color(.6f,.86f,1,_ghostLife[i]*1.8f),0,Color.white);}
            if(!active||Time.unscaledTime<_nextGhost||!source)return;_nextGhost=Time.unscaledTime+.045f;int index=_ghostIndex++%3;var current=_ghosts[index];_ghostLife[index]=.18f;current.Texture=source.CurrentTexture;current.transform.SetPositionAndRotation(position,rotation);current.transform.localScale=new Vector3(scale.x,.65f,scale.z);current.gameObject.SetActive(true);
        }
        public void TickDrift(bool active,Vector3 foot,Vector3 direction)
        {
            DriftSmokeActive=active;if(!active||Time.unscaledTime<_nextDrift)return;
            _nextDrift=Time.unscaledTime+.04f;Emit(foot-direction*.2f,2,true,.18f);
        }
        private void Emit(Vector3 foot,int count,bool white,float size)
        {
            if(!_dust)return;
            for(int i=0;i<count;i++)
            {
                float angle=(i/(float)count)*Mathf.PI*2;
                var direction=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var emission=new ParticleSystem.EmitParams{position=foot+direction*.14f+Vector3.up*.04f,velocity=direction*(white?1.1f:.4f)+Vector3.up*.35f,
                    startColor=white?new Color(.95f,.96f,1,.75f):new Color(.65f,.64f,.61f,.6f),startSize=size,startLifetime=white?.42f:.25f};
                _dust.Emit(emission,1);
            }
        }
        public void TickStars(bool visible,Vector3 head)
        {
            StarsVisible=visible;if(!_camera)_camera=Camera.main;
            for(int i=0;i<_stars.Length;i++)
            {
                if(!_stars[i])continue;_stars[i].gameObject.SetActive(visible);if(!visible)continue;
                float angle=Time.unscaledTime*5+i*Mathf.PI*2/3;
                _stars[i].position=head+new Vector3(Mathf.Cos(angle)*.36f,.16f+Mathf.Sin(angle)*.05f,Mathf.Sin(angle)*.22f);
                if(_camera)_stars[i].rotation=Quaternion.LookRotation(_stars[i].position-_camera.transform.position);
            }
        }
        private void OnDestroy(){for(int i=0;i<3;i++)if(_ghosts[i])Destroy(_ghosts[i].gameObject);}
    }
}
