using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Durian And Chair Comedy Tuning")]
    public sealed class DurianComedyTuning:ScriptableObject
    {
        [Range(.1f,1.5f)]public float HeadUnlockDelay=.9f;
        [Tooltip("Legacy field name retained: maximum head stay before automatic pickup.")]
        [Range(.1f,1.5f)]public float HeadAutoDropDelay=1.5f;
        [Min(.1f)]public float DurianVisualScale=.54f;
        public Vector3 HeadInsertOffset=new(.22f,.14f,.02f);
        [Header("IDs 1001 Panda / 1002 Beetle / 1003 Rat / 1004 Cat / 1005 Gull")]
        public Vector3[] HeadPinOffset={new(.16f,.13f,.015f),new(.06f,.08f,.02f),new(.08f,.12f,.015f),new(.1f,.12f,.02f),new(.12f,.14f,.01f)};
        public float[] HeadPinScale={1,.78f,.62f,.82f,.62f};
        [Range(.1f,5)]public float BandageDuration=2.5f;
        public float MaximumHeadStay=>Mathf.Clamp(HeadAutoDropDelay,.1f,1.5f);
        public Vector3 GetHeadPinOffset(int animalId){int i=animalId-1001;return HeadPinOffset!=null&&i>=0&&i<HeadPinOffset.Length?HeadPinOffset[i]:HeadInsertOffset;}
        public float GetHeadPinScale(int animalId){int i=animalId-1001;return HeadPinScale!=null&&i>=0&&i<HeadPinScale.Length?Mathf.Clamp(HeadPinScale[i],.2f,2):1;}
        [Min(0)]public float RatGasHeal=6;
        [Min(.1f)]public float BeetleNoCooldownDuration=2;
        [Min(.05f)]public float BeetleRapidPushInterval=.28f;
        [Min(.1f)]public float GullGasBlockDuration=2;
        [Min(.1f)]public float BrokenChairDuration=1.5f;
        private static DurianComedyTuning _current;
        public static DurianComedyTuning Current{get{if(!_current){_current=Resources.Load<DurianComedyTuning>("DurianComedyTuning");if(!_current)_current=CreateInstance<DurianComedyTuning>();}return _current;}}
    }
}
