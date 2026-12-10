using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Tests
{
    // Manual Inspector tools only: every test hit still resolves through the real host pipeline and Lua cards.
    public sealed class PddPalmPracticeTools:MonoBehaviour
    {
        [ContextMenu("验收/1 准备拼多多测试（装备3001并暂停AI）")]
        public void PrepareShield()=>Prepare(true);
        [ContextMenu("验收/2 致命命中玩家（破盾后再次点即可击杀）")]
        public void HitLocalPlayer()
        {
            var world=ArenaWorld.Instance;if(!world||!world.InCombat||!world.LocalPlayer.IsAlive)return;
            var source=world.Animals.Count>1?world.Animals[1]:world.LocalPlayer;
            var ctx=new DamageContext();ctx.Reset(source,world.LocalPlayer,0,10000,EDamageTag.Physical,Vector3.back,0);ctx.CanBeBlocked=false;ctx.HitPoint=world.LocalPlayer.transform.position;DamagePipeline.Resolve(ctx);
        }
        [ContextMenu("验收/3 准备空手猛拍（暂停AI并移远对手）")]
        public void PreparePalms()=>Prepare(false);
        private void Prepare(bool shield)
        {
            if(!Application.isPlaying||!ArenaWorld.IsAuthoritative)return;var world=ArenaWorld.Instance;if(!world)return;
            if(!world.LocalPlayer.IsAlive){world.StartRound(1001,4);}
            if(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.CardDraft)GameEntry.Instance.Lua.AutoConfirmDraft();
            if(!world.InCombat)return;
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            for(int i=0;i<world.Animals.Count;i++)
            {
                var actor=world.Animals[i];actor.Carry.DropAll();actor.Flight.CancelFlight();actor.SetStatus(EAnimalStatus.Normal,0);actor.Movement.ResetControl();actor.Stamina.Restore(3);actor.SpecialGauge=0;
                ArenaWorldApi.EquipActorCards(actor.EntityId,i==0&&shield?3001:0,0,0);actor.ApplyHpDelta(10000);
                if(Mathf.Abs(actor.GameplayScale-1)>.001f)actor.ApplyScaleDelta(1/actor.GameplayScale-1);
                var position=i==0?new Vector3(0,actor.StandingHeight,0):Quaternion.Euler(0,i*70,0)*Vector3.forward*8+Vector3.up*actor.StandingHeight;
                actor.Body.position=position;actor.transform.position=position;actor.Body.linearVelocity=Vector3.zero;
            }
            world.ClearInputs();
#if ENABLE_XLUA
            GameEntry.Instance.Lua.Env.DoString("require('GameMode.ArenaAirdrops').Reset()","PracticeAirdropReset");
#endif
            Debug.Log(shield?"[Practice] 点击致命命中：1血保护2.5秒 → 砍成了 → 再点致命命中可击杀。R恢复正常比赛。":"[Practice] 面向空地连续左键：白色左挥 / 白色右挥 / 金红重拍。R恢复正常比赛。");
        }
    }
}
