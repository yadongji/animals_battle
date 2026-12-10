using UnityEngine;
using ArenaAnimals.Config;
using ArenaAnimals.GameMode;
namespace ArenaAnimals.Combat
{
    // Historical name and public ABI retained for generated xLua bindings.
    public sealed class AnimalSeagullPassiveComp:MonoBehaviour
    {
        private AnimalEntity _owner;private float _cooldown,_kickRemaining,_dashRemaining,_slamRemaining,_smellBlock,_refillDelay;
        private BasketballWeapon _basketball;private readonly BasketballWeapon[] _signaturePool=new BasketballWeapon[4];
        public bool IsGliding=>false;public bool IsRoosterKicking=>_kickRemaining>0;public bool IsIronShoulderDashing=>_dashRemaining>0;
        public bool IsBasketballSlamming=>_slamRemaining>0;public BasketballWeapon ActiveBasketball=>_owner&&_owner.ComedyProps&&_owner.ComedyProps.HeldBasketball?_owner.ComedyProps.HeldBasketball:_basketball;
        public float CooldownRemaining=>Mathf.Max(0,_cooldown);public int StolenCount{get;private set;}
        public float KickRemaining=>Mathf.Max(0,_kickRemaining);public float DashRemaining=>Mathf.Max(0,_dashRemaining);public float SlamRemaining=>Mathf.Max(0,_slamRemaining);
        public float SmellBlockRemaining=>Mathf.Max(0,_smellBlock);
        public bool IsCasting=>_owner&&ItemBattleWorldController.IsBasketballCasting(_owner.EntityId);
        public void Initialize(AnimalEntity owner)
        {
            _owner=owner;if(!ArenaWorld.IsAuthoritative)return;
            for(int i=0;i<_signaturePool.Length;i++){var ball=BasketballWeapon.Create(owner,owner.Carry.ItemHoldPosition);ball.PooledSignature=true;ball.ParkSignature();_signaturePool[i]=ball;}
            SummonOrEquipBasketball(true);
        }
        public void ApplyRemote(float kick,float dash,float slam,float cooldown){_kickRemaining=kick;_dashRemaining=dash;_slamRemaining=slam;_cooldown=cooldown;}
        public void ResetCooldown()=>_cooldown=0;
        public void BlockGlide(float duration){_smellBlock=Mathf.Max(_smellBlock,duration);Cancel();}
        public void TriggerRoosterFootKick(int combo)
        {
            if(!_owner||!ArenaWorld.IsAuthoritative)return;
            _kickRemaining=.30f;_dashRemaining=combo>=3?.26f:.20f;
            AnimalEffects.Cue(_owner,47,combo>=3?"超级铁山靠！":"铁山靠!",_kickRemaining);
        }
        public void NotifyBasketballSlam()=>_slamRemaining=.22f;
        public bool RejectHeavyWeapon(ThrowableItemBase item)
        {
            if(!_owner||!item||!ArenaWorld.IsAuthoritative)return false;_kickRemaining=.28f;
            if(item.Body&&!item.Body.isKinematic){var dir=Vector3.ProjectOnPlane(item.transform.position-_owner.transform.position,Vector3.up);if(dir.sqrMagnitude<.01f)dir=_owner.transform.forward;item.Body.linearVelocity=dir.normalized*8.5f+Vector3.up*3.8f;item.Body.angularVelocity=new Vector3(6,10,-5);}
            AnimalEffects.Cue(_owner,47,"举不动！只打篮球！",.85f);return false;
        }
        public BasketballWeapon SummonOrEquipBasketball(bool ignoreCooldown = false)
        {
            if(!_owner||!ArenaWorld.IsAuthoritative||!_owner.IsAlive)return null;
            if(_owner.HeldItem is BasketballWeapon held){_basketball=held;return held;}
            if(_owner.HeldItem!=null||_owner.CarriedOpponent)return null;
            for(int i=0;i<_signaturePool.Length;i++)
            {
                var ball=_signaturePool[i];if(!ball||ball.IsHeld||ball.IsFlying||ball.gameObject.activeSelf&&ball.transform.position.y<-.8f)continue;
                ball.gameObject.SetActive(true);ArenaWorld.Instance.RegisterItem(ball);_owner.Carry.Equip(ball);_basketball=ball;return ball;
            }
            return null;
        }
        internal bool TryRangedAttack()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.CanAct||IsCasting)return false;
            var system=ItemBattleWorldController.FindHost();if(!system||!system.TryBasketballShot(_owner,false))return false;
            NotifyBasketballSlam();return true;
        }
        public bool TryAbility()
        {
            if(!ArenaWorld.IsAuthoritative||!_owner.CanAct||_owner.CarriedOpponent||_owner.Debt.IsActive||_smellBlock>0||IsCasting||_cooldown>0)return false;
            if(!_owner.Stamina.IsFull){AnimalEffects.Cue(_owner,120,"体力未满!",.45f);return false;}
            var system=ItemBattleWorldController.FindHost();return system&&system.TryBasketballShot(_owner,true);
        }
        public void Cancel(){if(_owner&&ArenaWorld.IsAuthoritative)ItemBattleWorldController.FindHost()?.CancelBasketballCombo(_owner);_dashRemaining=0;}
        public void Tick(float dt)
        {
            if(!ArenaWorld.IsAuthoritative)return;
            _cooldown=Mathf.Max(0,_cooldown-dt);_smellBlock=Mathf.Max(0,_smellBlock-dt);_kickRemaining=Mathf.Max(0,_kickRemaining-dt);_dashRemaining=Mathf.Max(0,_dashRemaining-dt);_slamRemaining=Mathf.Max(0,_slamRemaining-dt);_refillDelay=Mathf.Max(0,_refillDelay-dt);
            if(!_owner.IsAlive||_owner.IsCarried||_owner.IsRestingAtChair){Cancel();return;}
            if(IsCasting&&!_owner.CanAct)Cancel();
            if(_owner.HeldItem is BasketballWeapon held){_basketball=held;_refillDelay=AllStarCombatTuning.Current.BallAutoRefillDelay;}
            else if(_owner.CanAct&&_refillDelay<=0)SummonOrEquipBasketball(true);
        }
        public void PhysicsFlight(){} // Compatibility: shoulder now strikes the ball, never drives a body dash.
        private void OnDestroy(){for(int i=0;i<_signaturePool.Length;i++)if(_signaturePool[i])Destroy(_signaturePool[i].gameObject);}
    }
}
