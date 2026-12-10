using UnityEngine;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    public sealed class WatercolourPaintItem:ThrowableItemBase
    {
        public override void OnHitEntity(AnimalEntity target,Vector3 point){base.OnHitEntity(target,point);if(Context.WasResolved&&!Context.IsBlocked)Burst(false);}
        protected override void OnLanded(){if(WasThrown)Burst();}
        private void Burst(bool ground=true){if(!ArenaWorld.IsAuthoritative)return;if(ground)ArenaAnimals.Core.EventBus.Instance.Publish(new ArenaAnimals.Core.AnimalAbilityCue{EntityId=0,Kind=34,Position=transform.position,Duration=2.5f});gameObject.SetActive(false);Destroy(gameObject);}
    }
}
