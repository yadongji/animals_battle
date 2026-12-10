using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Tests
{
    // Inspector-only practice setup; gameplay still uses the ordinary input and damage paths.
    public sealed class ChargeCombatPracticeTools:MonoBehaviour
    {
        [ContextMenu("蓄力验收/准备投喂靶与对应食物（E拾取后右键蓄力）")]
        public void PrepareFeeding()
        {
            if(!Application.isPlaying||!ArenaWorld.IsAuthoritative||!ArenaWorld.Instance)return;
            var world=ArenaWorld.Instance;
            // Training explicitly starts a fresh five-player round, including after a two-player or spectator session.
            world.StartRound(world.LocalPlayer.AnimalConfigId,4);
            if(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.CardDraft)XLuaManager.Instance.AutoConfirmDraft();if(!world.InCombat)return;
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;world.ClearInputs();
            var player=world.LocalPlayer;var target=world.Animals.Find(a=>a.IsAlive&&a!=player&&a.AnimalConfigId==(player.AnimalConfigId==1003?1001:1003));if(!target)return;
            int index=0;foreach(var actor in world.Animals)
            {
                actor.RestChair?.Leave();actor.Carry.DropAll();actor.Flight.CancelFlight();actor.Seagull?.Cancel();actor.SetStatus(EAnimalStatus.Normal,0);actor.Movement.ResetControl();actor.Stamina.Restore(3);actor.SpecialGauge=0;
                ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);actor.ApplyHpDelta(10000);actor.Beetle?.BreakBall();
                var flat=actor==player?new Vector3(0,0,-3):actor==target?new Vector3(0,0,1):Quaternion.Euler(0,130+index++*45,0)*Vector3.forward*10;
                var p=flat+Vector3.up*actor.StandingHeight;actor.transform.SetPositionAndRotation(p,Quaternion.identity);actor.Body.position=p;actor.Body.rotation=Quaternion.identity;actor.Body.linearVelocity=Vector3.zero;
            }
            foreach(var item in world.Items.ToArray()){world.UnregisterItem(item);Destroy(item.gameObject);}
            player.Carry.Tick(player.Carry.ItemThrowCooldownRemaining+.01f);target.ApplyHpDelta(-40);
            int food=target.AnimalConfigId==1005?2104:target.AnimalConfigId+1200;ArenaFactory.CreateItem(food,new Vector3(0,.8f,-1.5f));Physics.SyncTransforms();
            Debug.Log("[Charge Practice] AI与卡牌已清空；E拾取地面食物，瞄准前方动物按住右键到满格后松手。观察回血、噎住弹退与2.5秒整吞还原。R恢复正常比赛。");
        }
    }
}
