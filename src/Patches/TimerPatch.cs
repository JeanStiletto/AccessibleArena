using HarmonyLib;
using MelonLoader;
using System;
using System.Reflection;
using static AccessibleArena.Core.Utils.ReflectionUtils;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Patches
{
    /// <summary>
    /// Harmony patch for intercepting timeout notifications.
    /// When a player uses a timeout extension, the game hands a TimeoutNotification (seat ID of
    /// the player who triggered it, plus that player's remaining timeout count) to
    /// TimeoutNotificationHandler.Handle. We postfix this to announce the event to the screen reader.
    /// 2026.63 moved this out of GameManager.Update_TimerNotification and replaced the
    /// TriggeredByLocaPlayer bool with the TriggeredBy seat ID.
    /// Also hooks EdictalUpdateHandler.Handle: the server answered a request in the player's
    /// place, and the game closes whatever choice was open.
    /// </summary>
    public static class TimerPatch
    {
        private static bool _patchApplied = false;
        private static bool _edictPatchApplied = false;

        // Cached reflection for reading TimeoutNotification fields
        private static FieldInfo _triggeredByField;
        private static FieldInfo _timeoutCountField;

        public static void Initialize()
        {
            InitializeEdictPatch();

            if (_patchApplied) return;

            try
            {
                var handlerType = FindType("Wotc.Mtga.DuelScene.TimeoutNotificationHandler");
                var targetMethod = handlerType?.GetMethod("Handle", BindingFlags.Instance | BindingFlags.Public);
                if (targetMethod == null)
                {
                    Log.Warn("TimerPatch", "Could not find TimeoutNotificationHandler.Handle - timeout announcements disabled");
                    return;
                }

                // Cache TimeoutNotification field accessors
                var tnType = FindType("GreClient.Rules.TimeoutNotification");
                if (tnType != null)
                {
                    _triggeredByField = tnType.GetField("TriggeredBy", PublicInstance);
                    _timeoutCountField = tnType.GetField("TimeoutCount", PublicInstance);
                }

                if (_triggeredByField == null || _timeoutCountField == null)
                {
                    Log.Warn("TimerPatch", "Could not find TimeoutNotification fields - timeout announcements disabled");
                    return;
                }

                // Apply Harmony postfix
                var harmony = new HarmonyLib.Harmony("com.accessibility.mtga.timerpatch");
                var postfix = typeof(TimerPatch).GetMethod(nameof(TimerNotificationPostfix),
                    BindingFlags.Static | BindingFlags.Public);
                harmony.Patch(targetMethod, postfix: new HarmonyMethod(postfix));

                _patchApplied = true;
                Log.Msg("TimerPatch", "Harmony patch applied successfully");
            }
            catch (Exception ex)
            {
                Log.Error("TimerPatch", $"Initialization error: {ex}");
            }
        }

        private static void InitializeEdictPatch()
        {
            if (_edictPatchApplied) return;

            try
            {
                var targetMethod = FindType("Wotc.Mtga.DuelScene.EdictalUpdateHandler")
                    ?.GetMethod("Handle", BindingFlags.Instance | BindingFlags.Public);
                if (targetMethod == null)
                {
                    Log.Warn("TimerPatch", "Could not find EdictalUpdateHandler.Handle - server action announcements disabled");
                    return;
                }

                var harmony = new HarmonyLib.Harmony("com.accessibility.mtga.timerpatch");
                harmony.Patch(targetMethod, postfix: new HarmonyMethod(
                    typeof(TimerPatch).GetMethod(nameof(EdictPostfix), BindingFlags.Static | BindingFlags.Public)));

                _edictPatchApplied = true;
                Log.Msg("TimerPatch", "Edict patch applied successfully");
            }
            catch (Exception ex)
            {
                Log.Error("TimerPatch", $"Edict patch error: {ex}");
            }
        }

        /// <summary>
        /// Postfix for EdictalUpdateHandler.Handle(EdictalUpdate edictalUpdate).
        /// Message.EdictMessage is the answer the server gave for the player.
        /// </summary>
        public static void EdictPostfix(object __0)
        {
            try
            {
                var message = __0?.GetType().GetField("Message", PublicInstance)?.GetValue(__0);
                var answer = message?.GetType().GetProperty("EdictMessage", PublicInstance)?.GetValue(message);
                var action = answer?.GetType().GetProperty("Type", PublicInstance)?.GetValue(answer);

                Core.Services.DuelAnnouncer.Instance?.OnServerActedForPlayer(action?.ToString() ?? "unknown");
            }
            catch (Exception ex)
            {
                Log.Warn("TimerPatch", $"Error processing edict: {ex.Message}");
            }
        }

        /// <summary>
        /// Postfix for TimeoutNotificationHandler.Handle(TimeoutNotification tn).
        /// __0 is the TimeoutNotification parameter.
        /// </summary>
        public static void TimerNotificationPostfix(object __0)
        {
            try
            {
                if (__0 == null) return;

                uint triggeredBy = (uint)_triggeredByField.GetValue(__0);
                uint timeoutCount = (uint)_timeoutCountField.GetValue(__0);

                Log.Msg("TimerPatch", $"Timeout: triggeredBy={triggeredBy}, remainingTimeouts={timeoutCount}");

                var announcer = Core.Services.DuelAnnouncer.Instance;
                announcer?.OnTimerTimeout(triggeredBy, timeoutCount);
            }
            catch (Exception ex)
            {
                Log.Warn("TimerPatch", $"Error processing timeout notification: {ex.Message}");
            }
        }
    }
}
