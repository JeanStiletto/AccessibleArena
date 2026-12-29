using UnityEngine;
using MelonLoader;
using AccessibleArena.Core.Models;
using System;
using System.Collections.Generic;
using System.Reflection;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    public partial class StoreNavigator
    {
        #region Item Discovery

        private void DiscoverItems()
        {
            _items.Clear();
            _knownItemsVersion = GetItemsVersion();

            if (_controller == null || _storeCache.Handles.StoreItemBaseType == null) return;

            // Find all active StoreItemBase children of the controller
            var storeItems = _controllerGameObject.GetComponentsInChildren(_storeCache.Handles.StoreItemBaseType, false);

            foreach (var item in storeItems)
            {
                var mb = item as MonoBehaviour;
                if (mb == null || !mb.gameObject.activeInHierarchy) continue;

                var itemInfo = ExtractItemInfo(mb);
                if (itemInfo.HasValue)
                {
                    _items.Add(itemInfo.Value);
                }
            }

            // Sort by sibling index for visual order
            _items.Sort((a, b) => a.GameObject.transform.GetSiblingIndex().CompareTo(b.GameObject.transform.GetSiblingIndex()));

            Log.Msg("Store", $"Discovered {_items.Count} items");
        }

        /// <summary>
        /// Re-read the current tab after the game rebuilt it, staying on the same offer. Speaks
        /// only when the current entry now reads differently.
        /// </summary>
        private void ReloadItems()
        {
            int oldIndex = _currentIndex;
            string oldText = FormatItemAnnouncement(oldIndex);
            string oldId = oldIndex >= 0 && oldIndex < _items.Count ? _items[oldIndex].ItemId : null;

            DiscoverItems();
            if (_items.Count == 0)
            {
                ReturnToTabs();
                return;
            }

            PopulateLevelElements();
            int index = oldId == null ? -1 : _items.FindIndex(i => i.ItemId == oldId);
            if (index < 0)
            {
                index = Math.Max(0, Math.Min(oldIndex, _items.Count - 1));
                _currentPurchaseOptionIndex = 0;
            }
            _currentIndex = index;

            if (FormatItemAnnouncement(_currentIndex) != oldText)
                AnnounceCurrentElement();
        }

        private ItemInfo? ExtractItemInfo(MonoBehaviour storeItemBase)
        {
            string label = ExtractItemLabel(storeItemBase);
            string description = ExtractItemDescription(storeItemBase);
            var purchaseOptions = ExtractPurchaseOptions(storeItemBase);

            // A teaser's only button opens another tab: say which one instead of the button text.
            // Its details are read on that tab.
            string teaserTab = GetTeaserTabName(storeItemBase);
            if (teaserTab != null && purchaseOptions.Count > 0)
            {
                var option = purchaseOptions[0];
                option.PriceText = Strings.StoreSwitchesToTab(teaserTab);
                purchaseOptions[0] = option;
            }
            bool hasDetails = teaserTab == null && HasItemDetails(storeItemBase);

            // Prepend synthetic "Details" option when item has details
            if (hasDetails)
            {
                purchaseOptions.Insert(0, new PurchaseOption
                {
                    ButtonObject = null,
                    PriceText = "Details",
                    CurrencyName = ""
                });
            }

            return new ItemInfo
            {
                StoreItemBase = storeItemBase,
                GameObject = storeItemBase.gameObject,
                ItemId = GetStoreItemId(storeItemBase),
                Label = label,
                Description = description,
                PurchaseOptions = purchaseOptions,
                HasDetails = hasDetails
            };
        }

        /// <summary>
        /// Name of the tab a Featured teaser leads to (the daily deal, the Prize Wall), or null
        /// for a normal offer.
        /// </summary>
        private string GetTeaserTabName(MonoBehaviour storeItemBase)
        {
            // Tiles are reused across tabs and may keep the callback, so only trust it on Featured
            int activeTab = FindActiveTabIndex();
            if (activeTab < 0 || _tabs[activeTab].FieldIndex != FeaturedTabFieldIndex) return null;

            try
            {
                if (_storeCache.Handles.TeaserCallback?.GetValue(storeItemBase) == null) return null;

                var storeItem = _storeCache.Handles.StoreItem.GetValue(storeItemBase);
                string section = _storeCache.Handles.StoreItemSection.GetValue(storeItem).ToString();
                int target = section == "PrizeWall" ? PrizeWallTabFieldIndex : DailyDealsTabFieldIndex;
                int index = _tabs.FindIndex(t => !t.IsUtility && t.FieldIndex == target);
                return index >= 0 ? _tabs[index].DisplayName : null;
            }
            catch { return null; /* Reflection may fail on different game versions */ }
        }

        private string GetStoreItemId(MonoBehaviour storeItemBase)
        {
            if (storeItemBase == null) return null;
            try
            {
                var storeItem = _storeCache.Handles.StoreItem?.GetValue(storeItemBase);
                return storeItem == null ? null : _storeCache.Handles.StoreItemId?.GetValue(storeItem) as string;
            }
            catch { return null; /* Reflection may fail on different game versions */ }
        }

        private string ExtractItemLabel(MonoBehaviour storeItemBase)
        {
            // Delegate to UITextExtractor which centralizes all special-case text extraction
            string label = UITextExtractor.TryGetStoreItemLabel(storeItemBase.gameObject);
            if (!string.IsNullOrEmpty(label))
                return TruncateLabel(label);

            // Final fallback: cleaned GameObject name
            string name = storeItemBase.gameObject.name;
            if (name.StartsWith("StoreItem - "))
                name = name.Substring("StoreItem - ".Length);
            return name;
        }

        private string ExtractItemDescription(MonoBehaviour storeItemBase)
        {
            // Collect active text elements that aren't the label or purchase buttons.
            // Known useful elements: Tag_Badge (discount), Tag_Ribbon (discount),
            // Tag_Header (promo), Tag_Footer (promo), Text_Timer (time-limited),
            // Text_ItemLimit (purchase limit), Text_FeatureCallout (callout),
            // Item Description (if active), Text_PriceSlash (original price)
            var parts = new List<string>();

            foreach (var t in storeItemBase.GetComponentsInChildren<TMPro.TMP_Text>(false))
            {
                if (t == null || !t.gameObject.activeInHierarchy) continue;

                string raw = t.text?.Trim();
                if (string.IsNullOrEmpty(raw) || raw.Length < 2) continue;

                // Strip rich text tags
                string text = UITextExtractor.StripRichText(raw).Trim();
                if (string.IsNullOrEmpty(text) || text.Length < 2) continue;

                // Skip text rendered on cards inside the tile (deck and bundle tiles show real
                // card views since 2026.66; their names and rules belong to the Details view)
                if (IsInsideCardView(t.transform, storeItemBase.transform)) continue;

                string objName = t.gameObject.name;

                // Skip the item label (already announced separately)
                if (objName == "Text_ItemLabel") continue;

                // Skip purchase button prices (already announced as purchase options)
                bool isButton = false;
                var parent = t.transform.parent;
                while (parent != null && parent != storeItemBase.transform)
                {
                    if (parent.name.StartsWith("MainButton"))
                    {
                        isButton = true;
                        break;
                    }
                    parent = parent.parent;
                }
                if (isButton) continue;

                // Skip generic UI noise
                if (text == "?" || text == "!") continue;

                if (!parts.Contains(text))
                    parts.Add(text);
            }

            return parts.Count > 0 ? string.Join(", ", parts) : null;
        }

        /// <summary>
        /// True when a transform sits inside a rendered card (BASE_CDC / MetaCardView,
        /// e.g. a StoreCardView) below the store item root.
        /// </summary>
        private static bool IsInsideCardView(Transform t, Transform stop)
        {
            for (var cur = t; cur != null && cur != stop; cur = cur.parent)
            {
                foreach (var mb in cur.GetComponents<MonoBehaviour>())
                {
                    if (mb == null) continue;
                    for (var type = mb.GetType(); type != null && type != typeof(MonoBehaviour); type = type.BaseType)
                    {
                        if (type.Name == "BASE_CDC" || type.Name == "MetaCardView")
                            return true;
                    }
                }
            }
            return false;
        }

        private List<PurchaseOption> ExtractPurchaseOptions(MonoBehaviour storeItemBase)
        {
            var options = new List<PurchaseOption>();

            AddPurchaseOption(options, storeItemBase, _storeCache.Handles.BlueButton, Strings.CurrencyGems);
            AddPurchaseOption(options, storeItemBase, _storeCache.Handles.OrangeButton, Strings.CurrencyGold);
            AddPurchaseOption(options, storeItemBase, _storeCache.Handles.ClearButton, "");
            AddPurchaseOption(options, storeItemBase, _storeCache.Handles.GreenButton, "");

            return options;
        }

        private void AddPurchaseOption(List<PurchaseOption> options, MonoBehaviour storeItemBase,
            FieldInfo buttonField, string currencyName)
        {
            if (buttonField == null || _storeCache.Handles.PurchaseButtonType == null) return;

            try
            {
                var buttonStruct = buttonField.GetValue(storeItemBase);
                if (buttonStruct == null) return;

                // Get the CustomButton from the PurchaseButton struct
                var customButton = _storeCache.Handles.PbButton?.GetValue(buttonStruct);
                if (customButton == null) return;

                var buttonMb = customButton as MonoBehaviour;
                if (buttonMb == null || buttonMb.gameObject == null || !buttonMb.gameObject.activeInHierarchy)
                    return;

                // Get price text from button's TMP_Text child
                string priceText = "";
                var tmpText = buttonMb.GetComponentInChildren<TMPro.TMP_Text>(true);
                if (tmpText != null)
                {
                    priceText = tmpText.text?.Trim() ?? "";
                }

                // Also check the ButtonContainer visibility
                var container = _storeCache.Handles.PbContainer?.GetValue(buttonStruct) as GameObject;
                if (container != null && !container.activeInHierarchy)
                    return;

                options.Add(new PurchaseOption
                {
                    ButtonObject = buttonMb.gameObject,
                    PriceText = priceText,
                    CurrencyName = currencyName
                });
            }
            catch { /* Reflection may fail on different game versions */ }
        }

        #endregion

        #region Item Announcements

        private string FormatItemAnnouncement(int index)
        {
            if (index < 0 || index >= _items.Count) return "";

            var item = _items[index];
            string optionText = "";

            if (item.PurchaseOptions.Count > 0)
            {
                _currentPurchaseOptionIndex = Math.Min(_currentPurchaseOptionIndex, item.PurchaseOptions.Count - 1);
                var option = item.PurchaseOptions[_currentPurchaseOptionIndex];
                optionText = $", {FormatPurchaseOption(option)}";

                if (item.PurchaseOptions.Count > 1)
                {
                    string pos = Strings.PositionOf(_currentPurchaseOptionIndex + 1, item.PurchaseOptions.Count);
                    if (pos != "") optionText += $", {pos}";
                }
            }

            string descText = !string.IsNullOrEmpty(item.Description) ? $". {item.Description}" : "";
            string itemPos = Strings.PositionOf(index + 1, _items.Count);
            return $"{item.Label}{descText}{optionText}" + (itemPos != "" ? $", {itemPos}" : "");
        }

        private string FormatPurchaseOption(PurchaseOption option)
        {
            // Synthetic Details option
            if (option.ButtonObject == null && option.PriceText == "Details")
                return "Details";
            return CurrencyLabels.FormatPrice(option.PriceText, option.CurrencyName) ?? option.PriceText;
        }

        #endregion

        #region Item Navigation

        private void CyclePurchaseOption(int direction)
        {
            if (_currentIndex < 0 || _currentIndex >= _items.Count) return;

            var item = _items[_currentIndex];
            if (item.PurchaseOptions.Count <= 1)
            {
                _announcer.Announce(
                    direction > 0 ? Strings.EndOfList : Strings.BeginningOfList,
                    AnnouncementPriority.Normal);
                return;
            }

            int newIndex = _currentPurchaseOptionIndex + direction;

            if (newIndex < 0)
            {
                _announcer.AnnounceVerbose(Strings.BeginningOfList, AnnouncementPriority.Normal);
                return;
            }

            if (newIndex >= item.PurchaseOptions.Count)
            {
                _announcer.AnnounceVerbose(Strings.EndOfList, AnnouncementPriority.Normal);
                return;
            }

            _currentPurchaseOptionIndex = newIndex;

            // Announce just the purchase option
            var option = item.PurchaseOptions[_currentPurchaseOptionIndex];
            string pos = Strings.PositionOf(_currentPurchaseOptionIndex + 1, item.PurchaseOptions.Count);
            _announcer.AnnounceInterrupt(
                $"{FormatPurchaseOption(option)}" + (pos != "" ? $", {pos}" : ""));
        }

        private void ActivateCurrentPurchaseOption()
        {
            if (_currentIndex < 0 || _currentIndex >= _items.Count) return;

            var item = _items[_currentIndex];
            if (item.PurchaseOptions.Count == 0)
            {
                _announcer.Announce(Strings.NoPurchaseOption, AnnouncementPriority.Normal);
                return;
            }

            if (_currentPurchaseOptionIndex < 0 || _currentPurchaseOptionIndex >= item.PurchaseOptions.Count)
                _currentPurchaseOptionIndex = 0;

            var option = item.PurchaseOptions[_currentPurchaseOptionIndex];

            // Synthetic Details option - open details view instead of purchasing
            if (option.ButtonObject == null && option.PriceText == "Details")
            {
                OpenDetailsView(item);
                return;
            }

            // If this makes the game switch tabs, land on the same offer there
            _focusItemIdAfterLoad = item.ItemId;

            Log.Msg("Store", $"Activating purchase: {item.Label} - {option.PriceText} {option.CurrencyName}");

            UIActivator.Activate(option.ButtonObject);
        }

        #endregion
    }
}
