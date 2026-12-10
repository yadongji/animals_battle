using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Study Desk Tuning")]
    public sealed class StudyDeskTuning:ScriptableObject
    {
        [Min(1)]public int TowerHits=3;
        public float TowerHeight=5.2f,TowerWidth=2.8f,TowerFallDuration=.45f,TowerLifetime=10;
        public float VentRadius=1.45f,VentHeight=4.5f,VentUpSpeed=8.5f,VentAcceleration=32,VentPancakeMultiplier=1.6f;
        private static StudyDeskTuning _current;
        public static StudyDeskTuning Current{get{if(!_current){_current=Resources.Load<StudyDeskTuning>("StudyDeskTuning");if(!_current)_current=CreateInstance<StudyDeskTuning>();}return _current;}}
    }
}
