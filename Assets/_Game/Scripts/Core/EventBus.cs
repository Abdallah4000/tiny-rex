using System;
using System.Collections.Generic;

namespace TinyRex.Core
{
    /// <summary>
    /// Tiny typed event bus. Events are structs, so publishing allocates nothing.
    /// Subscribe in OnEnable and unsubscribe in OnDisable. Not thread-safe (main thread only).
    /// </summary>
    public sealed class EventBus
    {
        private readonly Dictionary<Type, Delegate> handlers = new Dictionary<Type, Delegate>();

        public void Subscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null) return;
            handlers.TryGetValue(typeof(T), out Delegate existing);
            handlers[typeof(T)] = Delegate.Combine(existing, handler);
        }

        public void Unsubscribe<T>(Action<T> handler) where T : struct
        {
            if (handler == null || !handlers.TryGetValue(typeof(T), out Delegate existing)) return;
            Delegate remaining = Delegate.Remove(existing, handler);
            if (remaining == null) handlers.Remove(typeof(T));
            else handlers[typeof(T)] = remaining;
        }

        public void Publish<T>(T evt) where T : struct
        {
            if (handlers.TryGetValue(typeof(T), out Delegate d)) ((Action<T>)d).Invoke(evt);
        }

        /// <summary>Number of handlers for an event type (for tests and debugging).</summary>
        public int HandlerCount<T>() where T : struct =>
            handlers.TryGetValue(typeof(T), out Delegate d) ? d.GetInvocationList().Length : 0;
    }
}
