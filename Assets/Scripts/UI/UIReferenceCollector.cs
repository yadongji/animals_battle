using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaAnimals.UI
{
    /// <summary>
    /// 节点引用收集器：在 Inspector 拖拽绑定 UI 控件名与组件，供 C# 与 Lua O(1) 读取，严禁运行时 GameObject.Find。
    /// </summary>
    public sealed class UIReferenceCollector : MonoBehaviour
    {
        [Serializable]
        public struct Entry
        {
            public string Key;
            public UnityEngine.Object Target;
        }

        [SerializeField] private List<Entry> entries = new();
        private Dictionary<string, UnityEngine.Object> _map;

        private void EnsureMap()
        {
            if (_map != null) return;
            _map = new Dictionary<string, UnityEngine.Object>(entries.Count);
            foreach (var e in entries)
            {
                if (!string.IsNullOrEmpty(e.Key) && e.Target != null)
                {
                    _map[e.Key] = e.Target;
                }
            }
        }

        public T Get<T>(string key) where T : UnityEngine.Object
        {
            EnsureMap();
            if (_map.TryGetValue(key, out var obj))
            {
                if (obj is T typed) return typed;
                if (obj is GameObject go) return go.GetComponent<T>();
            }
            return null;
        }

        public UnityEngine.Object GetRaw(string key)
        {
            EnsureMap();
            return _map.TryGetValue(key, out var obj) ? obj : null;
        }

        public void Register(string key, UnityEngine.Object target)
        {
            EnsureMap();
            _map[key] = target;
        }
    }
}
