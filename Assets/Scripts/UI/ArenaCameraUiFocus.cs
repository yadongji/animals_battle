using System.Collections.Generic;
using UnityEngine;
using ArenaAnimals.Core;

namespace ArenaAnimals.UI
{
    /// <summary>Attach to a Lua-driven draft / emote popup that does not derive from UIPanelBase.</summary>
    public sealed class ArenaCameraUiFocus : MonoBehaviour
    {
        private static readonly HashSet<int> Sources = new();
        public static bool IsAnyOpen => Sources.Count > 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRegistry() => Sources.Clear();
        public static void SetFocus(int sourceId, bool open)
        {
            bool changed = open ? Sources.Add(sourceId) : Sources.Remove(sourceId);
            if (changed) EventBus.Instance.Publish(new CameraUiFocusEvent { SourceId = sourceId, IsOpen = open });
        }
        private void OnEnable() => SetFocus(GetInstanceID(), true);
        private void OnDisable() => SetFocus(GetInstanceID(), false);
    }
}
