using UnityEngine;
using MelonLoader;
using AccessibleArena.Core.Models;
using System;
using System.Linq;
using System.Reflection;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    public partial class StoreNavigator
    {
        #region Tab Discovery

        private void DiscoverTabs()
        {
            _tabs.Clear();

            if (_controller == null || _storeCache.Handles.TabFields == null) return;

            for (int i = 0; i < _storeCache.Handles.TabFields.Length; i++)
            {
                if (_storeCache.Handles.TabFields[i] == null) continue;

                try
                {
                    var tabObj = _storeCache.Handles.TabFields[i].GetValue(_controller);
                    if (tabObj == null) continue;

                    var tabMb = tabObj as MonoBehaviour;
                    if (tabMb == null || tabMb.gameObject == null || !tabMb.gameObject.activeInHierarchy)
                        continue;

                    // Read localized tab name from the Localize component; fall back to English
                    string tabName = UITextExtractor.GetText(tabMb.gameObject);
                    if (string.IsNullOrWhiteSpace(tabName))
                        tabName = TabDisplayNames[i];

                    _tabs.Add(new TabInfo
                    {
                        TabComponent = tabMb,
                        GameObject = tabMb.gameObject,
                        DisplayName = tabName,
                        FieldIndex = i,
                        IsUtility = false
                    });
                }
                catch (Exception ex)
                {
                    Log.Msg("Store", $"Error reading tab {TabFieldNames[i]}: {ex.Message}");
                }
            }

            // Add utility elements after tabs (only if visible)
            DiscoverUtilityElements();

            Log.Msg("Store", $"Discovered {_tabs.Count} entries (tabs + utility)");
        }

        #endregion

        #region Tab Queries

        private int FindActiveTabIndex()
        {
            if (_controller == null || _storeCache.Handles.CurrentTab == null || _storeCache.Handles.StoreTabTypeLookup == null)
                return -1;

            try
            {
                var currentTab = _storeCache.Handles.CurrentTab.GetValue(_controller);
                if (currentTab == null) return -1;

                for (int i = 0; i < _tabs.Count; i++)
                {
                    if (_tabs[i].TabComponent == (MonoBehaviour)currentTab)
                        return i;
                }
            }
            catch { /* Reflection may fail on different game versions */ }

            return -1;
        }

        private string FormatTabAnnouncement(int index)
        {
            if (index < 0 || index >= _tabs.Count) return "";

            var tab = _tabs[index];
            if (tab.IsUtility)
                return ButtonLabel(tab.DisplayName);

            int tabCount = _tabs.Count(t => !t.IsUtility);
            bool isActive = IsTabActive(tab);
            string activeIndicator = isActive ? $", {Strings.Selected}" : "";
            return Strings.TabPositionOf(index + 1, tabCount,
                $"{tab.DisplayName}{activeIndicator}");
        }

        private bool IsTabActive(TabInfo tab)
        {
            if (_storeCache.Handles.CurrentTab == null || _controller == null) return false;

            try
            {
                var currentTab = _storeCache.Handles.CurrentTab.GetValue(_controller);
                if (currentTab == null) return false;
                return (MonoBehaviour)currentTab == tab.TabComponent;
            }
            catch { return false; }
        }

        private MonoBehaviour GetGameTab()
        {
            if (_controller == null || _storeCache.Handles.CurrentTab == null) return null;
            try { return _storeCache.Handles.CurrentTab.GetValue(_controller) as MonoBehaviour; }
            catch { return null; /* Reflection may fail on different game versions */ }
        }

        /// <summary>True when the game shows another tab than the one our lists came from.</summary>
        private bool HasGameTabChanged()
        {
            var tab = GetGameTab();
            if (tab == null) return false;
            if (_knownTab == null) _knownTab = tab;
            return tab != _knownTab;
        }

        #endregion

        #region Tab Activation

        /// <summary>
        /// Load a tab the game switched to by itself, the same way as one chosen in the tab list.
        /// </summary>
        private void FollowGameTab()
        {
            DiscoverTabs();
            int activeTab = FindActiveTabIndex();
            string tabName = activeTab >= 0 ? _tabs[activeTab].DisplayName : ScreenName;
            Log.Msg("Store", $"Game switched to tab: {tabName}");

            _announcer.AnnounceInterrupt(Strings.Loading(tabName));
            _waitingForTabLoad = true;
            _loadCheckTimer = TabLoadCheckInterval;
        }

        private void ActivateCurrentTab()
        {
            if (_currentIndex < 0 || _currentIndex >= _tabs.Count) return;

            var tab = _tabs[_currentIndex];

            // Utility entries are activated directly (not store tabs)
            if (tab.IsUtility)
            {
                Log.Msg("Store", $"Activating utility: {tab.DisplayName}");
                ActivateUtilityElement(tab);
                return;
            }

            // Check if this tab is already active - enter items or set filter directly
            if (IsTabActive(tab))
            {
                // Packs tab with set filters: enter SetFilter level
                if (IsPacksTab(tab))
                {
                    DiscoverSetFilters();
                    if (_setFilterModels.Count > 0)
                    {
                        _navLevel = NavigationLevel.SetFilter;
                        PopulateLevelElements();
                        _currentSetFilterIndex = 0;
                        AnnounceSetFilter();
                        return;
                    }
                }

                _navLevel = NavigationLevel.Items;
                DiscoverItems();

                if (_items.Count > 0)
                {
                    _currentPurchaseOptionIndex = 0;
                    PopulateLevelElements();
                    _announcer.AnnounceInterrupt(Strings.TabItems(tab.DisplayName, _items.Count));
                    AnnounceCurrentElement();
                }
                else
                {
                    _announcer.AnnounceInterrupt(Strings.NoItemsAvailable(tab.DisplayName));
                    _navLevel = NavigationLevel.Tabs;
                    PopulateLevelElements();
                }
                return;
            }

            // Activate the tab via OnClicked()
            Log.Msg("Store", $"Activating tab: {tab.DisplayName}");
            _focusItemIdAfterLoad = null;

            if (_storeCache.Handles.TabOnClicked != null)
            {
                try
                {
                    _storeCache.Handles.TabOnClicked.Invoke(tab.TabComponent, null);
                }
                catch (Exception ex)
                {
                    Log.Msg("Store", $"Error calling OnClicked: {ex.Message}");
                    // Fallback: try UIActivator
                    UIActivator.Activate(tab.GameObject);
                }
            }
            else
            {
                UIActivator.Activate(tab.GameObject);
            }

            _announcer.AnnounceInterrupt(Strings.Loading(tab.DisplayName));

            // Start waiting for items to load
            _waitingForTabLoad = true;
            _loadCheckTimer = TabLoadCheckInterval;
        }

        #endregion

        #region Loading Detection

        // Since 2026.66 the carousel only builds item widgets near the viewport and releases them
        // when they scroll away (StoreCarouselVirtualizer). Item discovery, announcements and
        // activation all need real widgets, so the build window is widened to cover the whole
        // carousel while the store navigator runs: every item is built (one per frame, like the
        // old display queue) and none is released. The game's own value is restored on exit.
        private const float AllItemsBufferPixels = 1e7f;
        private object _expandedVirtualizer;
        private float _originalBufferPixels;

        private object GetVirtualizer(MonoBehaviour controller)
        {
            if (controller == null || _storeCache.Handles.Virtualizer == null) return null;
            try { return _storeCache.Handles.Virtualizer.GetValue(controller); }
            catch { return null; }
        }

        private int GetItemsVersion()
        {
            var virtualizer = GetVirtualizer(_controller);
            if (virtualizer == null || _storeCache.Handles.VirtualizerVersion == null) return 0;
            try { return (int)_storeCache.Handles.VirtualizerVersion.GetValue(virtualizer); }
            catch { return 0; /* Reflection may fail on different game versions */ }
        }

        private void ExpandCarouselBuildWindow(object virtualizer)
        {
            var bufferProp = _storeCache.Handles.VirtualizerBufferPixels;
            if (virtualizer == null || bufferProp == null || ReferenceEquals(virtualizer, _expandedVirtualizer)) return;

            float original = (float)bufferProp.GetValue(virtualizer);
            bufferProp.SetValue(virtualizer, AllItemsBufferPixels);
            _expandedVirtualizer = virtualizer;
            _originalBufferPixels = original;
            Log.Msg("Store", $"Carousel build window widened to all items (game value {original})");
        }

        private void RestoreCarouselBuildWindow()
        {
            if (_expandedVirtualizer == null) return;
            try { _storeCache.Handles.VirtualizerBufferPixels?.SetValue(_expandedVirtualizer, _originalBufferPixels); }
            catch { /* virtualizer already destroyed with its controller */ }
            _expandedVirtualizer = null;
        }

        /// <summary>
        /// True once every carousel entry has a built widget. A frozen virtualizer (purchase
        /// confirmation open) builds nothing, so it counts as complete rather than blocking.
        /// </summary>
        private bool IsLoadingComplete(MonoBehaviour controller)
        {
            var virtualizer = GetVirtualizer(controller);
            if (virtualizer == null) return true;

            try
            {
                ExpandCarouselBuildWindow(virtualizer);

                var h = _storeCache.Handles;
                if (h.VirtualizerFrozen != null && (bool)h.VirtualizerFrozen.GetValue(virtualizer)) return true;

                var entries = h.VirtualizerEntries?.GetValue(virtualizer);
                if (entries == null) return true;
                int entryCount = entries is System.Collections.ICollection c
                    ? c.Count
                    : (int)entries.GetType().GetProperty("Count").GetValue(entries);

                int built = (int)h.VirtualizerLiveWidgetCount.GetValue(virtualizer);
                return built >= entryCount;
            }
            catch
            {
                return true;
            }
        }

        private void OnTabLoadComplete()
        {
            _waitingForTabLoad = false;
            bool sameTab = !HasGameTabChanged();
            _knownTab = GetGameTab();
            string focusItemId = _focusItemIdAfterLoad;
            _focusItemIdAfterLoad = null;
            Log.Msg("Store", "Tab load complete");

            // Refresh tab discovery in case tabs changed
            DiscoverTabs();
            int activeTab = FindActiveTabIndex();

            // The game rebuilt the tab the player is in: stay in place
            bool itemsRebuild = _waitingForItemsRebuild;
            _waitingForItemsRebuild = false;
            if (itemsRebuild && sameTab)
            {
                ReloadItems();
                return;
            }

            // If this was a set filter change, stay at SetFilter level
            if (_waitingForSetChange)
            {
                _waitingForSetChange = false;
                DiscoverItems();
                int itemCount = _items.Count;
                string setName = GetSetFilterName(_currentSetFilterIndex);
                _announcer.AnnounceInterrupt(Strings.StoreSetFilterItems(setName, itemCount));
                _navLevel = NavigationLevel.SetFilter;
                PopulateLevelElements();
                _items.Clear();
                return;
            }

            // Packs tab: enter SetFilter level instead of Items
            if (activeTab >= 0 && activeTab < _tabs.Count && IsPacksTab(_tabs[activeTab]))
            {
                DiscoverSetFilters();
                if (_setFilterModels.Count > 0)
                {
                    _navLevel = NavigationLevel.SetFilter;
                    PopulateLevelElements();
                    _currentSetFilterIndex = 0;
                    AnnounceSetFilter();
                    return;
                }
            }

            // Discover items for the new tab
            _navLevel = NavigationLevel.Items;
            DiscoverItems();

            if (_items.Count > 0)
            {
                _currentPurchaseOptionIndex = 0;
                PopulateLevelElements();

                if (focusItemId != null)
                    _currentIndex = Math.Max(0, _items.FindIndex(i => i.ItemId == focusItemId));

                string tabName = (activeTab >= 0 && activeTab < _tabs.Count)
                    ? _tabs[activeTab].DisplayName : "Store";

                _announcer.AnnounceInterrupt(Strings.TabItems(tabName, _items.Count));
                AnnounceCurrentElement();
            }
            else
            {
                string tabName = (activeTab >= 0 && activeTab < _tabs.Count)
                    ? _tabs[activeTab].DisplayName : "tab";

                _announcer.AnnounceInterrupt(Strings.TabNoItems(tabName));
                _navLevel = NavigationLevel.Tabs;
                PopulateLevelElements();
                _currentIndex = activeTab >= 0 ? activeTab : 0;
            }
        }

        #endregion

        #region Back Navigation

        private void ReturnToTabs()
        {
            _isDetailsViewActive = false;
            _detailsCards.Clear();
            _detailsCardBlocks.Clear();
            _detailsDescription = null;
            _navLevel = NavigationLevel.Tabs;
            _items.Clear();

            // Refresh tabs in case something changed
            DiscoverTabs();
            PopulateLevelElements();
            int activeTab = FindActiveTabIndex();
            _currentIndex = (activeTab >= 0 && activeTab < _elements.Count) ? activeTab : 0;

            _announcer.AnnounceInterrupt(Strings.TabsCount(_tabs.Count(t => !t.IsUtility)));
            AnnounceCurrentElement();
        }

        #endregion
    }
}
