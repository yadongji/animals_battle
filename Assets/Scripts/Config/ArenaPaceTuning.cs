using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Arena Pace Tuning")]
    public sealed class ArenaPaceTuning:ScriptableObject
    {
        [Range(0,30)]public float NewPlayerHintDuration=10;
        [Range(1,60)]public float FrenzyLastSeconds=30;
        [Range(1,3)]public float FrenzySpawnMultiplier=1.6f;
        [Range(.5f,5)]public float FrenzyToastDuration=2.2f;
        [Range(0,.2f)]public float EdgeOpacity=.055f;
        [Range(0,8)]public float EdgeShakePixels=2.5f;
        private static ArenaPaceTuning _current;
        public static ArenaPaceTuning Current{get{if(!_current){_current=Resources.Load<ArenaPaceTuning>("ArenaPaceTuning");if(!_current)_current=CreateInstance<ArenaPaceTuning>();}return _current;}}
    }
}
