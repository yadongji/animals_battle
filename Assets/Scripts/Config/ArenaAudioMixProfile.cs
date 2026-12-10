using UnityEngine;
namespace ArenaAnimals.Config
{
    public enum EArenaMusicState{Normal,Intense,ChillSlack,BossThreat,Carnival,Podium}
    [CreateAssetMenu(menuName="ArenaAnimals/Audio Mix Profile")]
    public sealed class ArenaAudioMixProfile:ScriptableObject
    {
        private static ArenaAudioMixProfile _current;
        public static ArenaAudioMixProfile Current{get{if(!_current){_current=Resources.Load<ArenaAudioMixProfile>("ArenaAudioMixProfile");if(!_current)_current=CreateInstance<ArenaAudioMixProfile>();}return _current;}}
        [Range(0,1)]public float BaseVolume=.34f;
        [Range(0,.95f)]public float DuckRatio=.38f;
        [Range(.01f,.2f)]public float DuckAttack=.06f;
        [Range(.05f,2)]public float DuckRelease=.4f;
        [Range(.05f,2)]public float CrossfadeDuration=.3f;
        [Range(1,1.5f)]public float IntenseSpeedMultiplier=1.15f;
        [Range(300,5000)]public float UiLowPassCutoff=1200;
        [Range(0,1)]public float ChillRemoteCombatGain=.55f;
        [Range(0,.2f)]public float WarmEdgeAlpha=.055f;
        [Range(0,1)]public float ScratchVolume=.4f;
        public bool EnableProceduralFallback=true;
    }
}
