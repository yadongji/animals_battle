using UnityEngine;

namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Session Tuning")]
    public sealed class ArenaSessionTuning:ScriptableObject
    {
        [Range(1,9)]public int TotalRounds=3;
        [Min(1)]public float DraftDuration=10;
        [Min(0)]public float RoundEndDuration=5;
        public int[] RankPoints={5,3,2,1,0};
        public int[] EnabledCardIds={3001,3002,3005,3006,3009,3012,3013,3014};
        [Min(1)]public float ShrinkStartsAt=30;
        [Min(3)]public float FinalRadius=8.5f;
        [Min(.1f)]public float LuaTickInterval=.1f;
        [HideInInspector]public float AirdropInterval=15; // Serialized legacy diagnostic value; no timed scheduler uses it.
        [Min(.1f)]public float AirdropWarning=2;
        [Min(1)]public int CardSpawnItemLimit=64;
        [Min(0)]public float HeavyKnockbackThreshold=12;
        public static ArenaSessionTuning Current
        {
            get{if(!_current){_current=Resources.Load<ArenaSessionTuning>("ArenaSessionTuning");if(!_current)_current=CreateInstance<ArenaSessionTuning>();}return _current;}
        }
        private static ArenaSessionTuning _current;
    }
}
