using UnityEngine;
using UnityEngine.Rendering;
namespace ArenaAnimals.Presentation
{
    public sealed class CombatParticlePool:MonoBehaviour
    {
        private ParticleSystem _particles;
        public int BurstCount{get;private set;}
        public int ParticleCount=>_particles?_particles.particleCount:0;
        private void Awake()
        {
            var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");
            var node=new GameObject("CombatSparkPool");node.transform.SetParent(transform,false);_particles=node.AddComponent<ParticleSystem>();
            _particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=_particles.main;main.loop=true;main.playOnAwake=false;main.useUnscaledTime=true;main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=768;main.startSpeed=0;main.startSize=.12f;main.startLifetime=.25f;main.gravityModifier=.2f;
            var emission=_particles.emission;emission.enabled=false;var shape=_particles.shape;shape.enabled=false;
            var lifetime=_particles.colorOverLifetime;lifetime.enabled=true;
            var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});lifetime.color=gradient;
            var size=_particles.sizeOverLifetime;size.enabled=true;size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            var renderer=_particles.GetComponent<ParticleSystemRenderer>();if(resources)renderer.sharedMaterial=resources.DustMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;_particles.Play();
        }
        public void Burst(Vector3 position,Color color,int count,float speed=3)
        {
            if(!_particles)return;BurstCount++;
            for(int i=0;i<count;i++)
            {
                float angle=i*2.399963f;var direction=new Vector3(Mathf.Cos(angle),.25f+((i*7)%11)*.09f,Mathf.Sin(angle));
                Emit(position,direction*speed,color,.10f+(i%3)*.035f,.18f+(i%4)*.035f);
            }
        }
        public void Emit(Vector3 position,Vector3 velocity,Color color,float size,float life)
        {
            if(!_particles)return;
            var particle=new ParticleSystem.EmitParams{position=position,velocity=velocity,startColor=color,startSize=size,startLifetime=life};_particles.Emit(particle,1);
        }
        public void Clear(){if(_particles)_particles.Clear();}
    }
}
