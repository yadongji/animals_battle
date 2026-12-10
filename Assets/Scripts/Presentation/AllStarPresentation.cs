using UnityEngine;
using UnityEngine.Rendering;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    // One bounded emitter per actor, reused by reliable ability cues on host and guests.
    public sealed class AllStarPresentation:MonoBehaviour
    {
        private AnimalEntity _owner;private ParticleSystem _particles;
        public int Bursts{get;private set;}
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;var node=new GameObject("AllStarComicParticles");node.transform.SetParent(transform,false);_particles=node.AddComponent<ParticleSystem>();_particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=_particles.main;main.playOnAwake=false;main.loop=false;main.maxParticles=96;main.startLifetime=.65f;main.startSpeed=0;main.simulationSpace=ParticleSystemSimulationSpace.World;main.gravityModifier=.6f;
            var emission=_particles.emission;emission.enabled=false;var shape=_particles.shape;shape.enabled=false;
            var renderer=_particles.GetComponent<ParticleSystemRenderer>();var resources=Resources.Load<PaperComedyResources>("PaperComedyResources");if(resources)renderer.sharedMaterial=resources.DustMaterial;renderer.shadowCastingMode=ShadowCastingMode.Off;
        }
        private void OnEnable()=>EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        private void OnDisable()=>EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);
        private void OnCue(AnimalAbilityCue cue)
        {
            if(!_owner||cue.EntityId!=_owner.EntityId||!_particles||cue.Kind<50||cue.Kind>56)return;
            if(cue.Kind==54)return;Bursts++;int count=cue.Kind==56?32:18;
            for(int i=0;i<count;i++)
            {
                float angle=i*2.399963f;var direction=new Vector3(Mathf.Cos(angle),.3f+Mathf.Abs(Mathf.Sin(i)),Mathf.Sin(angle));
                Color color=cue.Kind==53?new Color(.78f,.92f,.5f,.8f):cue.Kind==56&&(i&1)==1?new Color(.65f,.35f,.12f):Color.white;
                _particles.Emit(new ParticleSystem.EmitParams{position=cue.Kind==53?_owner.transform.position-_owner.transform.forward*.5f:cue.Position,velocity=direction*(cue.Kind==56?3:1.6f),startColor=color,startSize=cue.Kind==53?.36f:.12f,startLifetime=.5f+i*.006f},1);
            }
        }
    }
}
