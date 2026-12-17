using System;
using System.Collections.Generic;

namespace VesselExplorer.Core
{
    /// <summary>
    /// Minimal typed pub/sub event bus for cross-system communication.
    /// Main-thread only; handlers that throw are logged, never propagated.
    /// </summary>
    public static class EventBus
    {
        static readonly Dictionary<Type, List<Delegate>> s_Subscribers =
            new Dictionary<Type, List<Delegate>>();

        public static void Subscribe<T>(Action<T> handler)
        {
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!s_Subscribers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Delegate>();
                s_Subscribers[typeof(T)] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (handler == null) return;
            if (s_Subscribers.TryGetValue(typeof(T), out var list)) list.Remove(handler);
        }

        public static void Publish<T>(T evt)
        {
            if (!s_Subscribers.TryGetValue(typeof(T), out var list)) return;
            // Dispatch over a snapshot so handlers may (un)subscribe during dispatch.
            var snapshot = list.ToArray();
            foreach (var handler in snapshot)
            {
                try
                {
                    ((Action<T>)handler)?.Invoke(evt);
                }
                catch (Exception e)
                {
                    UnityEngine.Debug.LogException(e);
                }
            }
        }

        public static int SubscriberCount<T>()
        {
            return s_Subscribers.TryGetValue(typeof(T), out var list) ? list.Count : 0;
        }

        public static void Clear() => s_Subscribers.Clear();
    }
}
