using UnityEngine;
using ArenaAnimals.Combat;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.LuaBridge;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Tests
{
    public sealed class SpectatorPracticeTools : MonoBehaviour
    {
        [ContextMenu("观战验收/1 玩家先淘汰，AI继续混战")]
        public void EliminateLocalFirst()
        {
            if(!Application.isPlaying||!ArenaWorld.IsAuthoritative)return;
            var world=ArenaWorld.Instance;
            if(!world)return;
            if(world.Animals.Count<3||!world.LocalPlayer.IsAlive||!world.InCombat)
            {world.StartRound(1001,4);}
            if(GameEntry.Instance.Match.CurrentPhase==EMatchPhase.CardDraft)XLuaManager.Instance.AutoConfirmDraft();
            if(!world.InCombat)return;
            foreach(var ai in FindObjectsByType<ArenaAnimals.AI.ArenaAIController>(FindObjectsSortMode.None))ai.enabled=true;
            // Explicit developer tool: authoritative HP change bypasses any active protection/inversion buff.
            world.LocalPlayer.ApplyHpDelta(-10000);
            Debug.Log("[Spectator Practice] 玩家已进入休息席。左键/D下一名，A上一名，右键/空格全景，T表情，Enter结算本轮，R重开。");
        }
        [ContextMenu("观战验收/2 淘汰当前观战对象（验证0.8秒切人）")]
        public void EliminateObserved()
        {
            var controller=SpectatorController.Instance;var world=ArenaWorld.Instance;
            if(!Application.isPlaying||!ArenaWorld.IsAuthoritative||!world||!world.InCombat||!controller||!controller.IsSpectating||!controller.CurrentTarget)return;
            var target=controller.CurrentTarget;ArenaWorldApi.EquipActorCards(target.EntityId,0,0,0);target.ApplyHpDelta(-target.MaxHp*100);
        }
    }
}
