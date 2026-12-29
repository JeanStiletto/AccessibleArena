using System;
using System.Collections;
using System.Reflection;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Recognises the payment step of a spell or ability for which the game found no way to pay:
    /// a <c>PayCostWorkflow</c> that asks for mana but comes without an auto-tap solution. The game
    /// then shows no "auto pay" button, only Cancel. X spells end up here when X was chosen higher
    /// than the player's mana allows, because the game accepts any X.
    /// </summary>
    public static class ManaPaymentProbe
    {
        private sealed class Handles
        {
            public PropertyInfo AppliedState;       // WorkflowBase.AppliedState
            public FieldInfo Request;               // WorkflowBase<PayCostsRequest>._request
            public FieldInfo ManaRequirements;
            public FieldInfo PaymentSelection;
            public FieldInfo EffectCost;
            public FieldInfo AutoTapActions;
            public FieldInfo Solutions;             // AutoTapActionsRequest.Solutions
            public FieldInfo CanCancel;
        }

        private static readonly ReflectionCache<Handles> _cache = new ReflectionCache<Handles>(
            builder: t =>
            {
                var h = new Handles
                {
                    AppliedState = ReflectionWalk.FindProperty(t, "AppliedState", PublicInstance),
                    Request = ReflectionWalk.FindField(t, "_request", PrivateInstance),
                };
                var request = h.Request?.FieldType;
                if (request == null) return h;
                h.ManaRequirements = request.GetField("ManaRequirements", PublicInstance);
                h.PaymentSelection = request.GetField("PaymentSelection", PublicInstance);
                h.EffectCost = request.GetField("EffectCost", PublicInstance);
                h.AutoTapActions = request.GetField("AutoTapActions", PublicInstance);
                h.Solutions = h.AutoTapActions?.FieldType.GetField("Solutions", PublicInstance);
                h.CanCancel = request.GetField("CanCancel", PublicInstance);
                return h;
            },
            validator: h => h.AppliedState != null && h.Request != null && h.ManaRequirements != null
                && h.PaymentSelection != null && h.EffectCost != null && h.AutoTapActions != null
                && h.Solutions != null && h.CanCancel != null,
            logTag: "ManaPaymentProbe",
            logSubject: "PayCostWorkflow");

        /// <summary>
        /// True when <paramref name="workflow"/> is on screen, asks for mana only, and the game
        /// offers no automatic payment for it.
        /// </summary>
        public static bool HasNoAutoPayment(object workflow, out bool canCancel)
        {
            canCancel = false;
            if (workflow == null || workflow.GetType().Name != "PayCostWorkflow") return false;
            if (!_cache.EnsureInitialized(workflow.GetType())) return false;

            try
            {
                var h = _cache.Handles;
                if (h.AppliedState.GetValue(workflow)?.ToString() != "Applied") return false;

                var request = h.Request.GetValue(workflow);
                if (request == null) return false;

                // Costs paid by choosing cards (discard, sacrifice, ...) are a different prompt
                if (h.PaymentSelection.GetValue(request) != null || h.EffectCost.GetValue(request) != null) return false;
                if (!(h.ManaRequirements.GetValue(request) is ICollection mana) || mana.Count == 0) return false;

                var autoTap = h.AutoTapActions.GetValue(request);
                if (autoTap != null && h.Solutions.GetValue(autoTap) is ICollection solutions && solutions.Count > 0)
                    return false;

                canCancel = (bool)h.CanCancel.GetValue(request);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn("ManaPaymentProbe", $"HasNoAutoPayment failed: {ex.Message}");
                return false;
            }
        }
    }
}
