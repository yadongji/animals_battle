using UnityEngine;

namespace ArenaAnimals.Combat
{
    /// <summary>
    /// 所有场内道具的统一底座：100% 支持拾取与非指向性物理抛投，严禁空中相撞抵消销毁。
    /// </summary>
    public interface IThrowableItem
    {
        int ItemConfigId { get; }
        int StaminaThrowCost { get; }
        bool IsHeld { get; }
        GameObject GameObject { get; }

        void OnPickedUp(AnimalEntity holder);
        void OnDropped(Vector3 worldPos);
        void OnThrown(AnimalEntity thrower, Vector3 launchVelocity);
        void OnHitEntity(AnimalEntity target, Vector3 hitPoint);
        void OnHitOtherItem(IThrowableItem other, Collision collision);
    }

    /// <summary>
    /// 武器/攻守装备子集（折凳、平底锅、鸡毛掸子、五三、机械键盘、60秒语音棒等）。
    /// 支持左键攻击、格挡防御、有限耐久碎裂，同时继承 IThrowableItem 可随时右键当暗器扔出。
    /// </summary>
    public interface IWeaponItem : IThrowableItem
    {
        int CurrentDurability { get; }
        int MaxDurability { get; }

        bool TryMeleeAttack(AnimalEntity wielder);
        bool TryBlock(AnimalEntity wielder, DamageContext incoming);
        void AddBonusDurability(int extra); // 供肉鸽牌【折凳批发商】调用
    }

    public interface IDamageable
    {
        int EntityId { get; }
        float CurrentHp { get; }
        float MaxHp { get; }
        bool IsAlive { get; }
    }
}
