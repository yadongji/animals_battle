using UnityEditor;
using UnityEngine;
using ArenaAnimals.Config;
namespace ArenaAnimals.Editor
{
    public static class OvernightMilestoneAuthoring
    {
        [MenuItem("ArenaAnimals/Validation/Finish Current Round (按当前血量结算本轮)")]
        public static void FinishRound(){if(Application.isPlaying&&ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative&&!ArenaAnimals.Presentation.ComedyLabController.IsActive)ArenaAnimals.GameMode.ArenaWorld.Instance.FinishByHealth();}
        [MenuItem("ArenaAnimals/Validation/Interrupt Local Rest (实击打断摸鱼)")]
        public static void InterruptRest()
        {
            if(!Application.isPlaying||!ArenaAnimals.GameMode.ArenaWorld.IsAuthoritative||ArenaAnimals.Presentation.ComedyLabController.IsActive)return;
            var world=ArenaAnimals.GameMode.ArenaWorld.Instance;if(!world||!world.InCombat||!world.LocalPlayer)return;
            foreach(var actor in world.Animals)if(actor!=world.LocalPlayer&&actor.IsAlive){var hit=new ArenaAnimals.Combat.DamageContext();hit.Reset(actor,world.LocalPlayer,0,3,ArenaAnimals.Combat.EDamageTag.Physical,Vector3.right,7,true);hit.CanBeBlocked=false;ArenaAnimals.Combat.DamagePipeline.Resolve(hit);break;}
        }
        public static void PrepareAndBuild()
        {
            const string path="Assets/Resources/AnimalComedyMotionTuning.asset";
            if(!AssetDatabase.LoadAssetAtPath<AnimalComedyMotionTuning>(path))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<AnimalComedyMotionTuning>(),path);
            const string audio="Assets/Resources/ArenaAudioMixProfile.asset";if(!AssetDatabase.LoadAssetAtPath<ArenaAudioMixProfile>(audio))AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<ArenaAudioMixProfile>(),audio);
            AssetDatabase.SaveAssets();ComedyLabAuthoring.PrepareAndBuild();
        }
    }
}
