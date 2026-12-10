using System.IO;
using UnityEditor;
using UnityEngine;
using ArenaAnimals.Presentation;

namespace ArenaAnimals.Editor
{
    public static class VoicePackAuthoring
    {
        private static readonly string[] SubFolders = { "panda", "beetle", "rat", "cat", "seagull", "common" };

        [MenuItem("ArenaAnimals/Open VoicePacks Folder")]
        public static void OpenVoicePacksFolder()
        {
            string root = EnsureFolders();
            EditorUtility.RevealInFinder(root);
        }

        [MenuItem("ArenaAnimals/Reload VoicePacks (Play Mode)")]
        public static void ReloadVoicePacksInPlayMode()
        {
            if (!Application.isPlaying)
            {
                Debug.Log("[VoicePackAuthoring] 请先进入 Play 模式，或在游玩时直接按 F9 键热重载语音包。");
                return;
            }

            if (AnimalVoiceSystem.Instance)
                AnimalVoiceSystem.Instance.ReloadVoicePacks(announce: true);
            else
                Debug.LogWarning("[VoicePackAuthoring] 当前场景未找到 AnimalVoiceSystem 实例。");
        }

        private static string EnsureFolders()
        {
            string root = Path.Combine(Application.streamingAssetsPath, "VoicePacks");
            Directory.CreateDirectory(root);
            foreach (var sub in SubFolders)
                Directory.CreateDirectory(Path.Combine(root, sub));
            return root;
        }
    }
}
