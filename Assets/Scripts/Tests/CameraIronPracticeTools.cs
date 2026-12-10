using UnityEngine;
using ArenaAnimals.AI;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
namespace ArenaAnimals.Tests
{
    // Optional Inspector practice setup. No hot-path work and no new gameplay key bindings.
    public sealed class CameraIronPracticeTools:MonoBehaviour
    {
        private bool Prepare()
        {
            if(!Application.isPlaying||!ArenaWorld.IsAuthoritative)return false;
            var world=ArenaWorld.Instance;world.StartRound(1001,4);XLuaManager.Instance.AutoConfirmDraft();
            if(!world.InCombat)return false;
            foreach(var ai in FindObjectsByType<ArenaAIController>(FindObjectsSortMode.None))ai.enabled=false;world.ClearInputs();
            foreach(var item in world.Items.ToArray()){world.UnregisterItem(item);Destroy(item.gameObject);}
            foreach(var actor in world.Animals)
            {
                ArenaWorldApi.EquipActorCards(actor.EntityId,0,0,0);actor.ApplyHpDelta(10000);actor.Stamina.Restore(3);actor.SpecialGauge=0;
                Vector3 flat=actor.AnimalConfigId==1001?new Vector3(0,0,-5):actor.AnimalConfigId==1002?new Vector3(-3,0,2):actor.AnimalConfigId==1003?new Vector3(0,0,4):actor.AnimalConfigId==1004?new Vector3(3,0,2):new Vector3(7,0,7);
                flat.y=actor.StandingHeight;actor.transform.SetPositionAndRotation(flat,Quaternion.identity);actor.Body.position=flat;actor.Body.rotation=Quaternion.identity;actor.Body.linearVelocity=Vector3.zero;
            }
            Physics.SyncTransforms();return true;
        }
        [ContextMenu("相机铁胃验收/1 布置榴莲反应靶（E拾取榴莲）")]
        public void PrepareReactions()
        {
            if(!Prepare())return;for(int i=0;i<3;i++)ArenaFactory.CreateItem(2102,new Vector3(-1.2f+i*1.2f,.7f,-3.6f));
            Debug.Log("[Camera/Iron Practice] AI已暂停、卡牌已清空。前方左=屎壳郎、中=鼠鼠、右=哈基米。E拾榴莲，转动镜头瞄准并右键蓄力投掷；R恢复正常对局。");
        }
        [ContextMenu("相机铁胃验收/2 准备4HP残血铁胃（清空旧CD）")]
        public void PrepareIron()
        {
            if(!Prepare())return;var actor=ArenaWorld.Instance.LocalPlayer;ArenaWorldApi.EquipActorCards(actor.EntityId,3009,0,0);actor.ApplyHpDelta(4-actor.CurrentHp);actor.Stamina.TrySpend(1);
            Debug.Log("[Camera/Iron Practice] 玩家熊猫=4HP、2格体力、Lv.1残血铁胃；点击步骤3发射真实异种食物，预计回血18、回1格体力。窗口2.5秒后冷却10秒。");
        }
        [ContextMenu("相机铁胃验收/3 向玩家投掷异种食物（真实PhysX命中）")]
        public void ThrowForeignFood()
        {
            var world=ArenaWorld.Instance;if(!Application.isPlaying||!ArenaWorld.IsAuthoritative||!world||!world.InCombat||!world.LocalPlayer.IsAlive)return;
            var target=world.LocalPlayer;var source=world.Animals.Find(a=>a!=target&&a.IsAlive);if(!source)return;
            var direction=Vector3.ProjectOnPlane(target.transform.forward,Vector3.up).normalized;
            var origin=target.transform.position+direction*3;origin.y=target.transform.position.y-target.StandingHeight+1.1f;
            var food=(FoodItemBase)ArenaFactory.CreateItem(2204,origin);food.LaunchCharged(source,-direction*7+Vector3.up*3,1,.75f);
        }
        [ContextMenu("相机铁胃验收/4 设为5HP（保留现有铁胃CD）")]
        public void SetFiveHp()
        {
            var world=ArenaWorld.Instance;if(!Application.isPlaying||!ArenaWorld.IsAuthoritative||!world||!world.InCombat||!world.LocalPlayer.IsAlive)return;
            world.LocalPlayer.ApplyHpDelta(5-world.LocalPlayer.CurrentHp);Debug.Log("[Camera/Iron Practice] 已设5HP，卡牌计时未重置。现在重复步骤3，冷却中应正常掉血；等2.5秒窗口+10秒CD结束后再测可重新救场。");
        }
    }
}
