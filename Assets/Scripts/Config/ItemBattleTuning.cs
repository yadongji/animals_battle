using UnityEngine;
namespace ArenaAnimals.Config
{
    [CreateAssetMenu(menuName="ArenaAnimals/Item Battle Tuning")]
    public sealed class ItemBattleTuning:ScriptableObject
    {
        private static ItemBattleTuning _current;
        public static ItemBattleTuning Current=>_current?_current:_current=Resources.Load<ItemBattleTuning>("ItemBattleTuning")??CreateInstance<ItemBattleTuning>();
        public bool EnableItemBattle=true;
        [Header("Q 槽 / 对应 2501…2505")]
        public int GlueUses=2,TaserUses=2,RocketUses=1,TntUses=3,TrapUses=2;
        public float GlueCooldown=4,TaserCooldown=3,RocketCooldown=3,TntCooldown=0,TrapCooldown=2.5f;
        [Header("502 强力胶")]
        public float GlueDuration=4,GluePoolDuration=4,GlueRadius=1.45f,GlueSlowMultiplier=.35f;
        public int GlueEscapeMultiplier=2;
        [Header("液体胶 / 共用累计预算与脱粘保护")]
        public float GlueSlowMaxDuration=2,GlueUnstickDuration=1.5f,GlueSlowPulse=.18f,GlueContactPadding=.2f,GlueContactHeight=1.8f;
        [Header("液体胶 / 按物种体重的速度倍率")]
        public float GluePandaSlow=.32f,GlueShibaSlow=.42f,GlueSquirrelSlow=.72f,GlueCatSlow=.52f,GlueRoosterSlow=.52f;
        [Header("液体胶 / 共享透明材质")]
        [Range(0,1)]public float GlueLiquidAlpha=.24f,GlueBubbleAlpha=.3f;
        public float GlueSpeedFor(int animalId)=>animalId switch{1001=>GluePandaSlow,1002=>GlueShibaSlow,1003=>GlueSquirrelSlow,1004=>GlueCatSlow,1005=>GlueRoosterSlow,_=>GlueSlowMultiplier};
        [Header("电击枪")]
        public float TaserRange=5.5f,TaserSoftAngle=22,TaserDamage=4,TaserStun=1,TaserCharredDuration=4;
        [Header("冲天小火箭")]
        public float RocketRange=11,RocketSpeed=20,RocketHitRadius=.3f,RocketLiftDuration=1.1f,RocketHeight=7.5f,RocketDamage=8,RocketCharredDuration=5;
        [Header("TNT / 三连手榴弹（旧引信与初速字段保留兼容）")]
        public float TntFuse=3.5f,TntRadius=1.45f,TntDamage=22,TntForce=17,TntCharredDuration=5,TntThrowSpeed=7,TntThrowLift=3;
        public float TntMinRange=1.2f,TntMaxRange=8.5f,TntDefaultRange=5.2f,TntMinFlight=.45f,TntMaxFlight=.68f,TntGravity=24,TntLandingHeight=.22f,TntHitRadius=.18f;
        [Header("经典圆盘 / 单人边缘草丛")]
        public float BushDistance=11.2f,BushRadius=1.65f,BushRevealDuration=.8f,BushDetectDistance=1.8f,BushScorchDuration=10,BushRustleDuration=.38f;
        public float BushWindAmplitude=.14f,BushWindFrequency=1.7f,BushHeight=1.8f,BushSelfOpacity=.35f;
        [Header("捕鼠夹 / 包含释放者")]
        public float TrapPlaceDistance=1.1f,TrapArmDelay=.6f,TrapRadius=.75f,TrapLifetime=18,TrapDamage=10,TrapRootDuration=1;
        [Header("表现 / 预分配")]
        public float CharredTint=.82f,FrizzShake=.022f,FrizzFrequency=48,AiUseDistance=5.2f;
        [Header("Batch 2 / Q 库存")]
        public int SmokeUses=1,NetUses=1,CarUses=1,WaterUses=3,SnowUses=1;
        public float SmokeCooldown=3,NetCooldown=3.5f,CarCooldown=4,WaterCooldown=1.5f,SnowCooldown=4;
        [Header("浓烟 / 全场发射偏斜")]
        public float SmokeDuration=5,SmokeMinAngle=35,SmokeMaxAngle=65,SmokeOpacity=.42f;
        [Header("大渔网")]
        public float NetRange=7.5f,NetSpeed=10,NetRadius=3.2f,NetDuration=2.5f,NetPullSpeed=5;
        [Header("碰碰车")]
        public float CarDuration=9,CarSpeed=7.5f,CarTurnRate=145,CarFrontHalfAngle=65,CarDamage=12,CarForce=18,CarHitCooldown=.7f;
        [Header("水枪 / 水电反应")]
        public float WaterDuration=.8f,WaterRange=6.2f,WaterHalfAngle=14,WaterDamage=2.5f,WaterPush=65,WaterTick=.1f,WaterRadius=2,WaterPoolDuration=5.5f,WaterElectricDuration=1,WaterCharredDuration=4;
        public float WaterWetDuration=5f,WetTaserDamageBonus=.20f;
        [Header("可控大雪球")]
        public float SnowDuration=5,SnowSpeed=7,SnowTurnRate=100,SnowMinRadius=.85f,SnowMaxRadius=2.10f,SnowBlastRadius=2.6f,SnowDamage=24,SnowTimeDamageBonus=8,SnowWallDamageBonus=6,SnowForce=19;
        public int Uses(int id)=>id switch{2501=>GlueUses,2502=>TaserUses,2503=>RocketUses,2504=>TntUses,2505=>TrapUses,2506=>SmokeUses,2507=>NetUses,2508=>CarUses,2509=>WaterUses,2510=>SnowUses,_=>0};
        public float Cooldown(int id)=>id switch{2501=>GlueCooldown,2502=>TaserCooldown,2503=>RocketCooldown,2504=>TntCooldown,2505=>TrapCooldown,2506=>SmokeCooldown,2507=>NetCooldown,2508=>CarCooldown,2509=>WaterCooldown,2510=>SnowCooldown,_=>0};
        public static string Name(int id)=>id switch{2501=>"强力胶水",2502=>"电击枪",2503=>"冲天小火箭",2504=>"TNT 炸药包",2505=>"捕鼠夹",2506=>"烟雾弹",2507=>"大渔网",2508=>"碰碰小汽车",2509=>"高压水枪",2510=>"可控大雪球",_=>"未携带道具"};
    }
    public static class ItemBattleRules
    {
        public static bool Enabled=>ItemBattleTuning.Current.EnableItemBattle&&!ArenaAnimals.Tests.ArenaValidationMode.LegacyItemBattle;
        public static bool IsProp(int id)=>id>=2501&&id<=2510;
        public static bool IsDraftProp(int id)=>id>=3101&&id<=3110;
    }
}
