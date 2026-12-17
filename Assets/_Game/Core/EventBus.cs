using System;
using System.Collections.Generic;

namespace Game.Core
{
    /// <summary>
    /// Lightweight, high-performance, zero-allocation type-safe event bus.
    /// Uses delegate invocation lists to dispatch strongly typed readonly structs.
    /// Decoupled from Unity UnityEngine assemblies.
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, Delegate> _subscribers = new();

        public static void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            var type = typeof(T);
            if (_subscribers.TryGetValue(type, out var existing))
            {
                _subscribers[type] = Delegate.Combine(existing, handler);
            }
            else
            {
                _subscribers[type] = handler;
            }
        }

        public static void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            var type = typeof(T);
            if (_subscribers.TryGetValue(type, out var existing))
            {
                var modified = Delegate.Remove(existing, handler);
                if (modified == null)
                {
                    _subscribers.Remove(type);
                }
                else
                {
                    _subscribers[type] = modified;
                }
            }
        }

        public static void Raise<T>(in T eventData) where T : struct
        {
            if (_subscribers.TryGetValue(typeof(T), out var existing) && existing is Action<T> action)
            {
                action.Invoke(eventData);
            }
        }

        public static void ClearAllSubscribers()
        {
            _subscribers.Clear();
        }
    }
}
