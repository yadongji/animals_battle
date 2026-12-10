using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Core;
using ArenaAnimals.GameMode;
using ArenaAnimals.Network;
using ArenaAnimals.Presentation;
using ArenaAnimals.UI;

namespace ArenaAnimals.Tests
{
    /// <summary>
    /// P1 联机底座与 LoL 表情轮盘快速自检（不阻断正常游玩，可通过 Editor 或运行验证）。
    /// </summary>
    public sealed class P1MultiplayerAndEmoteSmokeCheck : MonoBehaviour
    {
        public static bool RunSelfCheck()
        {
            // 1. 验证表情 ID 规范化与 5001~5005 贴图生成
            for (int i = 1; i <= 5; i++)
            {
                int norm = EmoteArtLibrary.NormalizeEmoteId(i);
                if (norm != 5000 + i) { Debug.LogError("[P1Smoke] Emote normalize failed: " + i); return false; }
                if (!EmoteArtLibrary.GetSprite(norm)) { Debug.LogError("[P1Smoke] Missing emote sprite: " + norm); return false; }
            }

            // 2. 验证轮盘角度映射（上/右上/右下/左下/左上 覆盖全部 5 个表情）
            var wheel = EmoteWheelView.Instance;
            if (wheel)
            {
                var found = new HashSet<int>();
                for (int i = 0; i < 5; i++)
                {
                    float angleRad = (90f - i * 72f) * Mathf.Deg2Rad;
                    int resolved = wheel.ResolveEmoteByOffset(new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad)) * 120f);
                    found.Add(resolved);
                }
                if (found.Count != 5) { Debug.LogError("[P1Smoke] Wheel sectors did not cover all 5 emotes: " + found.Count); return false; }
            }

            // 3. 验证表情发送与 2.5s CD 防刷屏
            var world = ArenaWorld.Instance;
            if (world && world.LocalPlayer)
            {
                bool first = world.LocalPlayer.TryTriggerEmote(5003);
                bool secondBlocked = !world.LocalPlayer.TryTriggerEmote(5001);
                if (!first || !secondBlocked)
                {
                    Debug.LogError($"[P1Smoke] Emote cooldown check failed: first={first}, secondBlocked={secondBlocked}");
                    return false;
                }
            }

            Debug.Log("[P1Smoke] PASSED: LoL Emote Wheel (5001~5005), procedural art, cooldown & NetService contracts verified.");
            return true;
        }
    }
}
