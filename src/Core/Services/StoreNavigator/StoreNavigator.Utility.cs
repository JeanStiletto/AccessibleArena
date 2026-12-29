using UnityEngine;
using MelonLoader;
using AccessibleArena.Core.Models;
using System;
using System.Reflection;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    public partial class StoreNavigator
    {
        #region Utility Discovery

        private void DiscoverUtilityElements()
        {
            // Payment info button
            AddUtilityElement(_storeCache.Handles.PaymentInfoButton, Strings.GameChangePaymentMethod, isPaymentSetup: true);

            // Redeem code input
            if (_storeCache.Handles.RedeemCodeInput != null)
            {
                try
                {
                    var redeemObj = _storeCache.Handles.RedeemCodeInput.GetValue(_controller);
                    if (redeemObj != null)
                    {
                        var redeemMb = redeemObj as MonoBehaviour;
                        if (redeemMb != null && redeemMb.gameObject != null && redeemMb.gameObject.activeInHierarchy)
                        {
                            string redeemLabel = UITextExtractor.GetText(redeemMb.gameObject);
                            if (string.IsNullOrWhiteSpace(redeemLabel))
                                redeemLabel = Strings.GameRedeemCode;

                            _tabs.Add(new TabInfo
                            {
                                TabComponent = null,
                                GameObject = redeemMb.gameObject,
                                DisplayName = redeemLabel,
                                FieldIndex = -1,
                                IsUtility = true
                            });
                        }
                    }
                }
                catch { /* Reflection may fail on different game versions */ }
            }

            // Drop rates link
            AddUtilityElement(_storeCache.Handles.DropRatesLink, Strings.GameDropRates);

            // Pack progress meter (bonus pack progress info)
            AddPackProgressElement();
        }

        private void AddPackProgressElement()
        {
            try
            {
                // Find PackProgressMeter by GameObject name (type is in platform-specific assembly)
                var go = GameObject.Find("PackProgressMeter_Desktop_16x9(Clone)");
                if (go == null || !go.activeInHierarchy) return;

                // Extract specific text fields by GameObject name
                string goal = null;
                string title = null;

                foreach (var tmp in go.GetComponentsInChildren<Component>(true))
                {
                    if (tmp == null || tmp.GetType().Name != "TextMeshProUGUI") continue;

                    string name = tmp.gameObject.name;
                    if (name == "Text_GoalNumber")
                        goal = UITextExtractor.GetText(tmp.gameObject);
                    else if (name == "Text_Title")
                        title = UITextExtractor.GetText(tmp.gameObject);
                }

                if (string.IsNullOrEmpty(goal) && string.IsNullOrEmpty(title)) return;

                // Text_Title can still hold the untranslated layout text, so take the game's own
                // sentence for the packs that are left
                var progress = System.Text.RegularExpressions.Regex.Match(goal ?? "", @"(\d+)\s*/\s*(\d+)");
                if (progress.Success)
                    title = Strings.GamePacksRemaining(int.Parse(progress.Groups[2].Value) - int.Parse(progress.Groups[1].Value)) ?? title;

                // Format: "0/10: Kaufe 10 weitere..."
                string text = !string.IsNullOrEmpty(goal) && !string.IsNullOrEmpty(title)
                    ? $"{goal}: {title}"
                    : goal ?? title;

                _tabs.Add(new TabInfo
                {
                    TabComponent = null,
                    GameObject = go,
                    DisplayName = $"{Strings.GamePackProgress}: {text}",
                    FieldIndex = -1,
                    IsUtility = true,
                    IsInfoOnly = true
                });

                Log.Msg("Store", $"Found pack progress: {text}");
            }
            catch (Exception ex)
            {
                Log.Msg("Store", $"Error finding pack progress: {ex.Message}");
            }
        }

        private void AddUtilityElement(FieldInfo field, string fallbackName, bool isPaymentSetup = false)
        {
            if (field == null || _controller == null) return;

            try
            {
                var obj = field.GetValue(_controller) as GameObject;
                if (obj != null && obj.activeInHierarchy)
                {
                    // Read localized label from the element; fall back to the game's text for it
                    string label = UITextExtractor.GetText(obj);
                    if (string.IsNullOrWhiteSpace(label))
                        label = fallbackName;

                    _tabs.Add(new TabInfo
                    {
                        TabComponent = null,
                        GameObject = obj,
                        DisplayName = label,
                        FieldIndex = -1,
                        IsUtility = true,
                        IsPaymentSetup = isPaymentSetup
                    });
                }
            }
            catch { /* Reflection may fail on different game versions */ }
        }

        #endregion

        #region Utility Activation

        private void ActivateUtilityElement(TabInfo tab)
        {
            // Payment button: call OnButton_PaymentSetup() directly on controller
            // On Steam, OpenPaymentSetup() is a no-op (GeneralStoreManager doesn't override it).
            // Payment methods are managed through Steam itself, so announce that to the user.
            if (tab.IsPaymentSetup)
            {
                if (SteamOverlayBlocker.IsSteam)
                {
                    Log.Msg("Store", "Payment setup not available on Steam");
                    _announcer.AnnounceInterrupt(Strings.SteamPaymentNotAvailable);
                    return;
                }

                if (_storeCache.Handles.OnButtonPaymentSetup != null && _controller != null)
                {
                    try
                    {
                        Log.Msg("Store", "Calling OnButton_PaymentSetup() via reflection");
                        _storeCache.Handles.OnButtonPaymentSetup.Invoke(_controller, null);
                        return;
                    }
                    catch (Exception ex)
                    {
                        Log.Msg("Store", $"Error calling OnButton_PaymentSetup: {ex.Message}");
                    }
                }
            }

            // Pack progress: info-only, re-announce stored text
            if (tab.IsInfoOnly)
            {
                _announcer.AnnounceInterrupt(tab.DisplayName);
                return;
            }

            // Default: use UIActivator for other utility elements
            UIActivator.Activate(tab.GameObject);
        }

        #endregion
    }
}
