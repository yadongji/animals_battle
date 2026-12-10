using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Tests
{
    public sealed class P0BPracticeTools:MonoBehaviour
    {
        private bool Ready()
        {
            if(!Application.isPlaying||!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance)return false;
            if(ArenaWorld.Instance.LocalPlayer&&(!ArenaWorld.Instance.LocalPlayer.IsAlive||GameEntry.Instance.Match.CurrentPhase>=EMatchPhase.RoundEnd))
                ArenaWorld.Instance.StartRound(ArenaWorld.Instance.LocalPlayer.AnimalConfigId,4);
            if(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.CardDraft)XLuaManager.Instance.AutoConfirmDraft();
            return ArenaWorld.Instance.InCombat;
        }
        [ContextMenu("P0B验收/1 暂停AI并生成专属与非专属食物")]
        public void PrepareFood()
        {
            if(!Ready())return;var world=ArenaWorld.Instance;var actor=world.LocalPlayer;
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;
            world.ClearInputs();
            actor.Carry.DropAll();ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);actor.ApplyHpDelta(10000);actor.ApplyHpDelta(-40);
            int id=actor.AnimalConfigId==1005?2104:actor.AnimalConfigId+1200;
            ArenaFactory.CreateItem(id,actor.transform.position+actor.transform.forward*1.6f+Vector3.up);
            ArenaFactory.CreateItem(id==2203?2204:2203,actor.transform.position+actor.transform.right*1.8f+Vector3.up);
            Debug.Log("[P0B Practice] AI已暂停，玩家牌已清空。E拾取食物，左键吃，右键蓄力投掷。R恢复正常混战。");
        }
        [ContextMenu("P0B验收/2 熊猫损血并立刻睡觉")]
        public void SleepPanda()
        {if(!Ready())return;var a=ArenaWorld.Instance.LocalPlayer;if(!a.Panda)return;a.ApplyHpDelta(10000);a.ApplyHpDelta(-45);a.SetStatus(EAnimalStatus.Normal,0);a.Panda.AddGauge(100);}
        [ContextMenu("P0B验收/3 布置携折凳对手（海鸥练叼物，其余练抓扔）")]
        public void PrepareOpponent()
        {
            if(!Ready())return;var world=ArenaWorld.Instance;var player=world.LocalPlayer;AnimalEntity target=null;foreach(var a in world.Animals)if(a!=player&&a.IsAlive){target=a;break;}if(!target)return;
            target.Carry.DropAll();target.Flight.CancelFlight();target.SetStatus(EAnimalStatus.Normal,0);target.Movement.ResetControl();target.ApplyHpDelta(10000);
            var p=Vector3.ProjectOnPlane(player.transform.position+player.transform.forward*(player.Seagull?3.5f:1.8f),Vector3.up);p=Vector3.ClampMagnitude(p,world.Radius-1.2f)+Vector3.up*target.StandingHeight;
            target.Body.position=p;target.transform.position=p;target.Body.linearVelocity=Vector3.zero;
            var item=ArenaFactory.CreateItem(2001,p);target.EquipItem(item);target.SetStatus(EAnimalStatus.Stun,10);
        }
    }
}
