using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArenaAnimals.Core
{
    /// <summary>
    /// 轻量解耦事件总线：严禁 UI 直接持有战斗实体引用，所有跨模块通知统一走 EventBus。
    /// 同时支持强类型 C# 事件与字符串键事件（便于 xLua 桥接订阅）。
    /// </summary>
    public sealed class EventBus
    {
        private static EventBus _instance;
        public static EventBus Instance => _instance ??= new EventBus();

        private readonly Dictionary<Type, Delegate> _typedListeners = new();
        private readonly Dictionary<string, Action<object>> _namedListeners = new();

        public void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (_typedListeners.TryGetValue(type, out var existing))
                _typedListeners[type] = Delegate.Combine(existing, handler);
            else
                _typedListeners[type] = handler;
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!_typedListeners.TryGetValue(type, out var existing)) return;
            var current = Delegate.Remove(existing, handler);
            if (current == null) _typedListeners.Remove(type);
            else _typedListeners[type] = current;
        }

        public void Publish<T>(T payload)
        {
            if (_typedListeners.TryGetValue(typeof(T), out var existing) && existing is Action<T> action)
            {
                action.Invoke(payload);
            }
        }

        public void SubscribeNamed(string eventName, Action<object> handler)
        {
            if (_namedListeners.TryGetValue(eventName, out var existing))
                _namedListeners[eventName] = existing + handler;
            else
                _namedListeners[eventName] = handler;
        }

        public void UnsubscribeNamed(string eventName, Action<object> handler)
        {
            if (!_namedListeners.TryGetValue(eventName, out var existing)) return;
            existing -= handler;
            if (existing == null) _namedListeners.Remove(eventName);
            else _namedListeners[eventName] = existing;
        }

        public void PublishNamed(string eventName, object payload = null)
        {
            if (_namedListeners.TryGetValue(eventName, out var action))
            {
                action.Invoke(payload);
            }
        }

        public void ClearAll()
        {
            _typedListeners.Clear();
            _namedListeners.Clear();
        }
    }
}
