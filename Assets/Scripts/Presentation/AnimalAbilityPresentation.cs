using UnityEngine;
using ArenaAnimals.Core;
namespace ArenaAnimals.Presentation
{
    public sealed class AnimalAbilityPresentation:MonoBehaviour
    {
        private AudioSource _audio;private AudioClip _hiss;
        internal int SpinRingCount{get;private set;}internal float LastSpinRadius{get;private set;}
        private void Awake()
        {
            var node=new GameObject("AnimalAbilityAudio");node.transform.SetParent(transform,false);_audio=node.AddComponent<AudioSource>();_audio.playOnAwake=false;_audio.spatialBlend=.8f;_audio.maxDistance=40;
            _hiss=ArenaCombatAudio.CreateCatHiss("CatStressHiss",.36f,100402);EventBus.Instance.Subscribe<AnimalAbilityCue>(OnCue);
        }
        private void OnCue(AnimalAbilityCue cue)
        {
            if(cue.Kind==ArenaAnimals.Combat.AnimalPandaPassiveComp.SpinCueKind)
            {
                var actor=ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor(cue.EntityId);if(!actor||!actor.Panda)return;
                var t=ArenaAnimals.Config.AllStarCombatTuning.Current;bool heavy=actor.Panda.SpinCombo==3;
                float radius=actor.MeleeReach*(heavy?t.PandaHeavySpinReachMultiplier:t.PandaSpinReachMultiplier);
                LastSpinRadius=radius;SpinRingCount++;
                // PaperPalmSwingVFX owns the reused helical bands and annular pressure mesh.
                // Keep cue diagnostics, without allocating a second transient ring per attack.
                return;
            }
            if(cue.Kind==1)ArenaVisuals.Ring(cue.Position,.28f,new Color(.7f,1,.85f),.35f);
            if(cue.Kind==2)
            {
                var actor=ArenaAnimals.LuaBridge.ArenaWorldApi.GetActor(cue.EntityId);
                if(actor&&AnimalVoiceSystem.HasCustomClip(actor.AnimalConfigId,EVoiceEvent.Skill))return;
                var custom=actor&&AnimalVoiceSystem.Instance?AnimalVoiceSystem.Instance.PickCustomClip(actor.AnimalConfigId,EVoiceEvent.Hiss):null;
                _audio.transform.position=cue.Position;_audio.pitch=1.02f;_audio.volume=ArenaDynamicMusicDirector.Instance?ArenaDynamicMusicDirector.Instance.CombatGain(cue.Position):1;_audio.PlayOneShot(custom?custom:_hiss,.85f);
            }
        }
        private void OnDestroy(){EventBus.Instance.Unsubscribe<AnimalAbilityCue>(OnCue);if(_hiss)Destroy(_hiss);}
    }
}
