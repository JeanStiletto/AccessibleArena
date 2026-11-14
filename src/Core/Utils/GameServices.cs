using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Utils
{
    /// <summary>
    /// Access to the game's two global service hubs:
    /// <list type="bullet">
    /// <item><c>Wizards.Mtga.Pantry.Get&lt;T&gt;()</c> - the service locator most game controllers come from.</item>
    /// <item><c>Wizards.MessagingBus.MessageBus.Raise&lt;T&gt;(T)</c> - the message bus newer UI (inbox,
    /// Gatherings) uses instead of direct calls.</item>
    /// </list>
    /// Both are generic statics, so each closed method is built once per type and cached.
    /// A failed lookup returns null/false and is logged once per type.
    /// </summary>
    public static class GameServices
    {
        private const string PantryTypeName = "Wizards.Mtga.Pantry";
        private const string MessageBusTypeName = "Wizards.MessagingBus.MessageBus";

        private static MethodInfo _pantryGet;        // open generic Pantry.Get<T>()
        private static MethodInfo _messageBusRaise;  // open generic MessageBus.Raise<T>(T)
        private static bool _pantryLookupDone;
        private static bool _messageBusLookupDone;

        private static readonly Dictionary<Type, MethodInfo> _closedGets = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<Type, MethodInfo> _closedRaises = new Dictionary<Type, MethodInfo>();
        private static readonly Dictionary<string, Type> _typesByName = new Dictionary<string, Type>();
        private static readonly HashSet<string> _loggedFailures = new HashSet<string>();

        /// <summary>Resolve a game type by full name, cached (FindType scans every assembly).</summary>
        public static Type ResolveType(string fullName)
        {
            if (string.IsNullOrEmpty(fullName)) return null;
            if (_typesByName.TryGetValue(fullName, out var cached)) return cached;
            var type = FindType(fullName);
            _typesByName[fullName] = type;
            if (type == null) LogOnce("type:" + fullName, $"Type not found: {fullName}");
            return type;
        }

        /// <summary><c>Pantry.Get&lt;T&gt;()</c> for a type known by full name. Null when unavailable.</summary>
        public static object Get(string serviceTypeFullName) => Get(ResolveType(serviceTypeFullName));

        /// <summary><c>Pantry.Get&lt;T&gt;()</c> for a resolved type. Null when unavailable.</summary>
        public static object Get(Type serviceType)
        {
            if (serviceType == null) return null;
            if (!_pantryLookupDone)
            {
                _pantryLookupDone = true;
                _pantryGet = ResolveType(PantryTypeName)?
                    .GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "Get" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
                if (_pantryGet == null) LogOnce("pantry", "Pantry.Get<T>() not found");
            }
            if (_pantryGet == null) return null;

            try
            {
                if (!_closedGets.TryGetValue(serviceType, out var closed))
                {
                    closed = _pantryGet.MakeGenericMethod(serviceType);
                    _closedGets[serviceType] = closed;
                }
                return closed.Invoke(null, null);
            }
            catch (Exception ex)
            {
                LogOnce("get:" + serviceType.FullName,
                    $"Pantry.Get<{serviceType.Name}> failed: {ex.InnerException?.Message ?? ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// <c>MessageBus.Raise&lt;T&gt;(message)</c>, closed over the message's runtime type.
        /// Returns false when the bus is unavailable or the raise threw.
        /// </summary>
        public static bool Raise(object message)
        {
            if (message == null) return false;
            if (!_messageBusLookupDone)
            {
                _messageBusLookupDone = true;
                _messageBusRaise = ResolveType(MessageBusTypeName)?
                    .GetMethods(BindingFlags.Public | BindingFlags.Static)
                    .FirstOrDefault(m => m.Name == "Raise" && m.IsGenericMethodDefinition && m.GetParameters().Length == 1);
                if (_messageBusRaise == null) LogOnce("bus", "MessageBus.Raise<T>(T) not found");
            }
            if (_messageBusRaise == null) return false;

            var messageType = message.GetType();
            try
            {
                if (!_closedRaises.TryGetValue(messageType, out var closed))
                {
                    closed = _messageBusRaise.MakeGenericMethod(messageType);
                    _closedRaises[messageType] = closed;
                }
                closed.Invoke(null, new[] { message });
                return true;
            }
            catch (Exception ex)
            {
                LogOnce("raise:" + messageType.FullName,
                    $"MessageBus.Raise<{messageType.Name}> failed: {ex.InnerException?.Message ?? ex.Message}");
                return false;
            }
        }

        private static void LogOnce(string key, string message)
        {
            if (_loggedFailures.Add(key))
                Log.Warn("GameServices", message);
        }
    }
}
