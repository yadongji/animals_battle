using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.Config.Gen;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;

namespace ArenaAnimals.Combat
{
    [RequireComponent(typeof(Rigidbody))]
    public abstract class ThrowableItemBase : MonoBehaviour, IThrowableItem,IInteractable
    {
        private string _pickupPrompt="",_swapPrompt="",_kickPrompt="";
        public string PromptText
        {
            get
            {
                if(this is DurianItem {PinnedTo:not null})return "E 拔下大榴莲";
                var world=ArenaWorld.Instance;var actor=world?world.LocalPlayer:null;
                if(actor&&actor.AnimalConfigId==1005&&this is IWeaponItem&&this is not BasketballWeapon)return _kickPrompt;
                return actor&&actor.HeldItem!=null?_swapPrompt:_pickupPrompt;
            }
        }
        public int Priority=>200;public Vector3 InteractionPoint=>transform.position+Vector3.up*.6f;
        internal bool AllowsOwner(AnimalEntity actor)=>actor&&(actor.AnimalConfigId!=1004||this is ActiveBattlePickup)&&(ItemConfigId!=BasketballWeapon.BasketballConfigId||actor.AnimalConfigId==1005);
        internal bool CanEnterHandSlot(AnimalEntity actor)=>this is not ActiveBattlePickup&&AllowsOwner(actor)&&!(this is FoodItemBase food&&food.IsPreferredBy(actor))&&!(actor.AnimalConfigId==1005&&this is IWeaponItem&&this is not BasketballWeapon);
        public bool CanInteract(AnimalEntity actor)=>this is ActiveBattlePickup q?q.CanClaim(actor):this is DurianItem d&&d.PinnedTo?d.CanPull(actor):AllowsOwner(actor)&&actor.CanAct&&!actor.CarriedOpponent&&IsAvailable&&!(this is FoodItemBase food&&food.IsPreferredBy(actor));
        public void OnInteract(AnimalEntity actor){if(this is ActiveBattlePickup q)q.Claim(actor);else if(this is DurianItem d&&d.PinnedTo)d.Pull(actor);else actor.Carry.SwapItem(this);}
        public int RuntimeId { get; private set; }
        private static int _nextRuntimeId = 1;
        public int ItemConfigId => Definition.id;
        public int StaminaThrowCost => Definition.stamina_throw_cost;
        public bool IsHeld { get; private set; }
        public bool IsFlying { get; protected set; }
        public bool IsAvailable => gameObject.activeInHierarchy && !IsHeld && !IsFlying;
        public GameObject GameObject => gameObject;
        public Rigidbody Body { get; private set; }
        public ItemConfig Definition { get; private set; }
        public AnimalEntity Holder { get; private set; }
        internal void ApplyRemoteInteractionState(AnimalEntity holder,bool flying)
        {if(ArenaWorld.IsAuthoritative)return;Holder=holder;IsHeld=holder;IsFlying=flying;}
        public int ChargeTier{get;private set;}=1;
        public float ChargePowerMultiplier{get;private set;}=1;
        protected AnimalEntity Thrower;
        protected bool WasThrown;
        protected readonly DamageContext Context = new();
        private Collider[] _colliders;
        private Collider _ownerCollider;
        private float _immunity, _lifetime;
        private int _hitMask;
        private bool _naturalDrop;
        private float _linearDamping,_angularDamping;
        public void Configure(int id)
        {
            RuntimeId = _nextRuntimeId++;
            Definition = ConfigTables.Items[id]; Body = GetComponent<Rigidbody>();
            if(this is ActiveBattlePickup)_pickupPrompt=_swapPrompt=_kickPrompt="E 装备 [Q] "+Definition.display_name;
            else{_pickupPrompt="E 拾取 "+Definition.display_name;_swapPrompt="E 换取 "+Definition.display_name;_kickPrompt="E 举不动(一脚踢开) "+Definition.display_name;}
            _linearDamping=Body.linearDamping;_angularDamping=Body.angularDamping;
            Body.mass = StaminaThrowCost == 2 ? 1.6f : .45f;
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            _colliders = GetComponents<Collider>(); _lifetime = ConfigTables.Tuning.ItemLifetime;
            OnConfigured();
            ArenaWorld.Instance?.RegisterItem(this);
        }
        protected virtual void OnConfigured() { }
        protected virtual void Update()
        {
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance || !ArenaWorld.Instance.InCombat) return;
            if (_immunity > 0) { _immunity -= Time.deltaTime; if (_immunity <= 0) RestoreOwnerCollision(); }
            if (!IsHeld)
            {
                _lifetime -= Time.deltaTime;
                if (_lifetime <= 0 || transform.position.y < -8) RetireItem();
            }
        }
        public virtual void OnPickedUp(AnimalEntity holder)
        {
            if(!ArenaWorld.IsAuthoritative||!CanEnterHandSlot(holder))return;
            AttachToHolder(holder);
        }
        // Head-pinned durians are physical props, never a hand-slot ownership exception.
        protected void AttachToHolder(AnimalEntity holder)
        {
            EndNaturalDrop();WasThrown=false;Thrower=null;
            ChargeTier=1;ChargePowerMultiplier=1;
            RestoreOwnerCollision();
            IsHeld = true; IsFlying = false; Holder = holder;
            if(!Body.isKinematic){Body.linearVelocity = Vector3.zero;Body.angularVelocity = Vector3.zero;} Body.isKinematic = true;
            foreach (var col in _colliders) col.enabled = false;
        }
        public virtual void OnDropped(Vector3 position)
        {
            EndNaturalDrop();RestoreOwnerCollision();_immunity=0;WasThrown=false;Thrower=null;
            IsHeld = false; Holder = null; IsFlying = false;
            // Keep items under their round root so restarting also cleans up dropped/thrown pickups.
            transform.position = position;
            Body.isKinematic = false;
            foreach (var col in _colliders) col.enabled = true;
        }
        // Supply drops are pickable scenery, never damaging thrown projectiles. Their
        // landing damping does not change shared collider elasticity or player throws.
        public void DropFromAir(Vector3 velocity)
        {
            if(!ArenaWorld.IsAuthoritative)return;
            OnDropped(transform.position);_naturalDrop=true;Body.useGravity=true;
            Body.linearVelocity=velocity;Body.angularVelocity=Vector3.zero;
            _lifetime=ConfigTables.Tuning.ItemLifetime;
        }
        internal void EndNaturalDrop()
        {
            if(!_naturalDrop)return;_naturalDrop=false;
            Body.linearDamping=_linearDamping;Body.angularDamping=_angularDamping;
        }
        public virtual void OnThrown(AnimalEntity thrower, Vector3 velocity)
        {
            ChargeTier=1;ChargePowerMultiplier=1;
            var position = transform.position;
            OnDropped(position); Thrower = thrower; WasThrown = IsFlying = true; _hitMask = 0;
            Body.position=position;
            Body.linearVelocity = ArenaAnimals.GameMode.ItemBattleWorldController.ScatterLaunch(velocity); Body.angularVelocity = new Vector3(3f, 9f, 4f);
            GrantOwnerImmunity(thrower);
            if(thrower)ArenaAnimals.GameMode.ItemBattleWorldController.RevealFromBush(thrower.EntityId);
            _lifetime = ConfigTables.Tuning.ItemLifetime;
            if (thrower != null)
                EventBus.Instance.Publish(new ItemThrownEvent { ThrowerId = thrower.EntityId, ItemConfigId = ItemConfigId, Position = position });
        }
        public void LaunchCharged(AnimalEntity thrower,Vector3 velocity,int tier,float power)
        {OnThrown(thrower,velocity);ChargeTier=Mathf.Clamp(tier,1,3);ChargePowerMultiplier=Mathf.Max(0,power);}
        public bool IsOwnerImmune(AnimalEntity target) => target == Thrower && _immunity > 0;
        public void GrantOwnerImmunity(AnimalEntity owner)
        {
            Thrower=owner;_ownerCollider=owner?owner.GetComponent<Collider>():null;
            if(_ownerCollider&&_ownerCollider.enabled)foreach(var col in _colliders)if(col.enabled)Physics.IgnoreCollision(col,_ownerCollider,true);
            _immunity=ConfigTables.Tuning.ThrowOwnerImmunity;
        }
        public virtual void OnHitEntity(AnimalEntity target, Vector3 point)
        {
            Context.Reset(Thrower, target, ItemConfigId, Definition.base_damage, DamageTags(),
                target.transform.position - transform.position, Definition.knockback_force);
            Context.HitPoint=point;
            Context.ChargeTier=ChargeTier;Context.ChargePowerMultiplier=ChargePowerMultiplier;
            DamagePipeline.Resolve(Context);
        }
        protected EDamageTag DamageTags()
        {
            EDamageTag result = EDamageTag.None;
            foreach (var tag in Definition.tags) result |= (EDamageTag)(1 << ((int)tag - 1));
            return result;
        }
        public void OnHitOtherItem(IThrowableItem other, Collision collision)
        {
            // PhysX owns the collision response. Both rigidbodies remain alive and bounce naturally.
            LuaCombatBridge.OnItemCollide(Thrower ? Thrower.EntityId : 0, ItemConfigId, other.ItemConfigId, collision.GetContact(0).point);
        }
        protected virtual void OnCollisionEnter(Collision collision)
        {
            if (!ArenaWorld.IsAuthoritative || !ArenaWorld.Instance || !ArenaWorld.Instance.InCombat || IsHeld) return;
            if (collision.collider.CompareTag(ArenaBoundaryComp.WallTag)) return; // PhysX rebound only; never consume/destroy or disarm a flying item.
            var tower=collision.gameObject.GetComponent<TopplingBookTower>();
            if(tower&&IsFlying){tower.ReceiveHit(Thrower,-collision.GetContact(0).normal);IsFlying=false;OnLanded();return;}
            var otherItem = collision.gameObject.GetComponent<ThrowableItemBase>();
            if (otherItem) { OnHitOtherItem(otherItem, collision); return; }
            var target = collision.gameObject.GetComponent<AnimalEntity>();
            if (target)
            {
                int bit = 1 << target.EntityId;
                if (IsFlying && target.IsAlive && (_hitMask & bit) == 0 && !(target == Thrower && _immunity > 0))
                { _hitMask |= bit; target.ActiveProp?.Batch2.BreakCar(); OnHitEntity(target, collision.GetContact(0).point); }
            }
            else if (collision.gameObject.layer == 0)
            {
                IsFlying = false;
                if(_naturalDrop){EndNaturalDrop();Body.linearVelocity=Vector3.zero;Body.angularVelocity=Vector3.zero;Body.Sleep();}
                OnLanded();
            }
        }
        protected virtual void OnLanded() { }
        protected void RetireItem()
        {
            if(ArenaWorld.Instance)ArenaWorld.Instance.UnregisterItem(this);
            gameObject.SetActive(false);Destroy(gameObject);
        }
        private void RestoreOwnerCollision()
        {
            if (_ownerCollider && _colliders != null)
                foreach (var col in _colliders) if (col) Physics.IgnoreCollision(col, _ownerCollider, false);
            _ownerCollider = null;
        }
        protected virtual void OnDestroy()
        {
            RestoreOwnerCollision();
            if (ArenaWorld.Instance) ArenaWorld.Instance.UnregisterItem(this);
            if (Holder && ReferenceEquals(Holder.HeldItem, this)) Holder.ReleaseHeldItem();
        }
    }
}
