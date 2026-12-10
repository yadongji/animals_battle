using UnityEngine;
namespace ArenaAnimals.Config
{
    [System.Serializable] public sealed class AnimalPaperGaitProfile
    {
        public int AnimalId;public float Frequency=1,Bounce=1,Sway=1,Stretch=.05f,Lean,SideLag;
        public AnimalPaperGaitProfile(int id,float frequency,float bounce,float sway,float stretch,float lean,float lag){AnimalId=id;Frequency=frequency;Bounce=bounce;Sway=sway;Stretch=stretch;Lean=lean;SideLag=lag;}
    }
    [CreateAssetMenu(menuName="ArenaAnimals/Animal Comedy Motion")]
    public sealed class AnimalComedyMotionTuning:ScriptableObject
    {
        private static AnimalComedyMotionTuning _current;
        public static AnimalComedyMotionTuning Current{get{if(!_current){_current=Resources.Load<AnimalComedyMotionTuning>("AnimalComedyMotionTuning");if(!_current)_current=CreateInstance<AnimalComedyMotionTuning>();}return _current;}}
        public AnimalPaperGaitProfile[] Gaits={new(1001,.65f,1.35f,1.7f,.14f,0,.11f),new(1002,1.1f,.65f,1.25f,.07f,12,.04f),new(1003,1.1f,.45f,.65f,.035f,19,.025f),new(1004,1.15f,.85f,1.05f,.09f,0,.035f),new(1005,.8f,.85f,2.6f,.13f,-3,.07f)};
        [Header("Authoritative space abilities")]
        public float PandaRollDuration=.75f,PandaRollSpeed=13,PandaRollDamage=12,PandaRollKnockback=17,PandaRollCooldown=2.0f;
        public float BeetleHopSpeed=4.8f,CatHopSpeed=3f,GullTakeoffHeight=.8f;
        [Header("Presentation")]
        public float CatStartleHop=.2f,CatStartlePeriod=2.4f,CatHissHop=.5f;
        public AnimalPaperGaitProfile Find(int id){for(int i=0;i<Gaits.Length;i++)if(Gaits[i].AnimalId==id)return Gaits[i];return Gaits[0];}
    }
}
