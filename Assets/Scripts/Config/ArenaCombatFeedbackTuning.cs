using UnityEngine;
using ArenaAnimals.Combat;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Combat Feedback Tuning")]
    public sealed class ArenaCombatFeedbackTuning:ScriptableObject
    {
        [Header("Comedy: show actions, hide status subtitles")]
        public bool HideStatusTextCues=true;
        [Range(.1f,5)]public float FlattenDuration=2.6f;
        [Range(.1f,.5f)]public float FlattenY=.39f;
        [Range(1,2.5f)]public float FlattenKnockbackMultiplier=1.55f;
        [Range(1,2)]public float CrushedVoicePitch=1.42f;
        [Range(.5f,4)]public float BurpRadius=2.8f;
        [Range(0,10)]public float BurpForce=3.2f;
        [Range(.5f,4)]public float WallComboWindow=1.8f;
        [Range(0,.4f)]public float WallComboPitchStep=.14f;
        [Header("Local paper hitstop (seconds; never changes simulation time)")]
        [Range(0,.2f)]public float LightHitstop=.04f,HeavyHitstop=.07f,ItemHitstop=.05f,WallHitstop=.10f;
        [Range(0,.08f)]public float HitstopJitter=.032f;
        [Range(20,200)]public float JitterFrequency=95;
        [Header("Flash and directional jelly")]
        [Range(.01f,.3f)]public float FlashDuration=.04f;
        [Range(0,.6f)]public float RedFlashDuration=.32f;
        [Range(.05f,1)]public float HurtFaceDuration=.45f;
        public Color HitRedTint=new(1,.16f,.16f);
        [Header("Food morph inflation")]
        [Range(.05f,.8f)]public float FoodInflateDuration=.28f;
        [Range(0,.8f)]public float FoodInflateAmount=.35f;
        [Range(0,.6f)]public float LightSquash=.2f,HeavySquash=.34f;
        [Range(0,25)]public float DirectionalHitLean=18;
        [Header("World HUD")]
        public Vector2 HealthBarSize=new(128,9);
        [Range(0,.5f)]public float WhiteBarDelay=.15f;
        [Range(1,30)]public float WhiteBarSmoothness=10;
        [Range(.2f,2)]public float FloatingTextDuration=.85f;
        [Range(0,2)]public float FloatingTextRise=.9f;
        [Range(8,100)]public int FloatingTextPoolSize=48;
        [Header("Particles / card rings")]
        [Range(4,32)]public int SparkCount=10;
        [Range(.1f,2)]public float CardPulseDuration=.65f;
        [Header("Procedural audio")]
        public bool EnableAudio=true;
        [Range(0,1)]public float ImpactVolume=.58f;
        public Vector3 ComboPitches=new(.92f,1.08f,1.28f);
        [Range(.3f,1.5f)]public float ChairPitch=.72f,WallPitch=.60f,ItemPitch=.84f;
        public float HitstopFor(EHitFeedbackKind kind)=>kind==EHitFeedbackKind.WallSlam?WallHitstop:
            kind==EHitFeedbackKind.HeavyMelee||kind==EHitFeedbackKind.Weapon||kind==EHitFeedbackKind.BodySlam?HeavyHitstop:
            kind==EHitFeedbackKind.Item?ItemHitstop:kind==EHitFeedbackKind.LightMelee?LightHitstop:0;
        [Header("Unarmed palm: anticipation / lunge / recoil")]
        [Range(.01f,.15f)]public float PalmWindupDuration=.04f;
        [Range(.04f,.2f)]public float PalmStrikeDuration=.10f;
        [Range(.05f,.4f)]public float PalmRecoveryDuration=.16f;
        [Range(0,.15f)]public float PalmWindupDistance=.065f;
        [Range(0,.8f)]public float PalmLungeDistance=.45f;
        [Range(15,40)]public float PalmLeanDegrees=25;
        [Range(1,1.5f)]public float PalmHeavyScale=1.2f;
        [Header("Chest-height palm arc / claw strokes")]
        public Material PalmSwingMaterial;
        [Range(.5f,1.5f)]public float PalmArcHeight=.95f;
        [Range(40,100)]public float PalmArcHalfAngle=70;
        [Range(.08f,.5f)]public float PalmArcDuration=.22f;
        [Range(.05f,.4f)]public float PalmArcWidth=.16f;
        [Header("Unarmed whoosh (also plays on a miss)")]
        [Range(0,1)]public float WhooshVolume=.26f;
        [Range(.4f,1.5f)]public float PandaWhooshPitch=.78f,RatWhooshPitch=1.18f;
        [Range(0,.3f)]public float WhooshComboStep=.14f;
        public static ArenaCombatFeedbackTuning Current
        {get{if(!_current){_current=Resources.Load<ArenaCombatFeedbackTuning>("ArenaCombatFeedbackTuning");if(!_current)_current=CreateInstance<ArenaCombatFeedbackTuning>();}return _current;}}
        private static ArenaCombatFeedbackTuning _current;
    }
}
