using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using MelonLoader;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using static AccessibleArena.Core.Utils.ReflectionUtils;
using T = AccessibleArena.Core.Constants.GameTypeNames;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Zone type for browser navigation.
    /// </summary>
    public enum BrowserZoneType
    {
        None,
        Top,      // Scry: keep on top / London: keep pile (hand) / Split: pile 1
        Bottom    // Scry: put on bottom / London: bottom pile (library) / Split: pile 2
    }

    /// <summary>
    /// Handles two-zone navigation for Scry/Surveil and London mulligan browsers.
    /// Both browser types use the same navigation pattern (C/D for zones, Left/Right for cards)
    /// but have different activation APIs.
    /// </summary>
    public class BrowserZoneNavigator
    {
        private readonly IAnnouncementService _announcer;

        // State
        private bool _isActive;
        private string _browserType;
        private BrowserZoneType _currentZone = BrowserZoneType.None;
        private int _cardIndex = -1;

        // Zone card lists (Top = keep/hand, Bottom = dismiss/library)
        private List<GameObject> _topCards = new List<GameObject>();
        private List<GameObject> _bottomCards = new List<GameObject>();

        // London-specific tracking
        private int _mulliganCount = 0;

        public BrowserZoneNavigator(IAnnouncementService announcer)
        {
            _announcer = announcer;
        }

        #region Public Properties

        public bool IsActive => _isActive;
        public BrowserZoneType CurrentZone => _currentZone;
        public int CurrentCardIndex => _cardIndex;
        public int MulliganCount => _mulliganCount;

        public GameObject CurrentCard
        {
            get
            {
                var list = GetCurrentZoneCards();
                if (_cardIndex >= 0 && _cardIndex < list.Count)
                    return list[_cardIndex];
                return null;
            }
        }

        public int TopCardCount => _topCards.Count;
        public int BottomCardCount => _bottomCards.Count;

        #endregion

        #region Lifecycle

        /// <summary>
        /// Activates zone navigation for a browser.
        /// </summary>
        public void Activate(BrowserInfo browserInfo)
        {
            _isActive = true;
            _browserType = browserInfo.BrowserType;
            _currentZone = BrowserZoneType.None;
            _cardIndex = -1;
            _topCards.Clear();
            _bottomCards.Clear();

            // Pre-populate card lists so DetectCardZone works immediately
            // (Split browser starts all cards in _bottomSplit; without this,
            // fallback parent-hierarchy detection wrongly labels them as Top/Pile1)
            if (BrowserDetector.IsSplitBrowser(_browserType))
            {
                MelonCoroutines.Start(RefreshAfterActivation());
            }

            Log.Msg("BrowserZoneNavigator", $"Activated for {_browserType}");
        }

        /// <summary>
        /// Refreshes card lists shortly after activation so the game has time to populate its internal lists.
        /// </summary>
        private IEnumerator RefreshAfterActivation()
        {
            yield return new WaitForSeconds(0.1f);
            RefreshCardLists();
        }

        /// <summary>
        /// Deactivates zone navigation.
        /// </summary>
        public void Deactivate()
        {
            // Reset mulligan count when London phase ends
            if (BrowserDetector.IsLondonBrowser(_browserType))
            {
                Log.Msg("BrowserZoneNavigator", $"London phase complete, resetting mulligan count");
                _mulliganCount = 0;
            }

            _isActive = false;
            _browserType = null;
            _currentZone = BrowserZoneType.None;
            _cardIndex = -1;
            _topCards.Clear();
            _bottomCards.Clear();

            Log.Msg("BrowserZoneNavigator", $"Deactivated");
        }

        /// <summary>
        /// Increments mulligan count (called when Mulligan button is clicked).
        /// </summary>
        public void IncrementMulliganCount()
        {
            _mulliganCount++;
            Log.Msg("BrowserZoneNavigator", $"Mulligan taken, count now: {_mulliganCount}");
        }

        /// <summary>
        /// Resets mulligan state for a new game.
        /// </summary>
        public void ResetMulliganState()
        {
            _mulliganCount = 0;
            Log.Msg("BrowserZoneNavigator", "Mulligan state reset for new game");
        }

        /// <summary>
        /// Restores mulligan count after a rescan (exit/re-enter cycle) where the London browser stayed active.
        /// </summary>
        public void RestoreMulliganCount(int count)
        {
            _mulliganCount = count;
            Log.Msg("BrowserZoneNavigator", $"Mulligan count restored to {count} after rescan");
        }

        #endregion

        #region Input Handling

        /// <summary>
        /// Handles input for zone-based browsers.
        /// Returns true if input was consumed.
        /// </summary>
        public bool HandleInput()
        {
            if (!_isActive) return false;

            // Hand key - Enter top/keep zone
            if (Keybinds.DownAny(KeybindAction.Hand))
            {
                EnterZone(BrowserZoneType.Top);
                return true;
            }

            // Library key - Enter bottom zone
            if (Keybinds.DownAny(KeybindAction.Library))
            {
                EnterZone(BrowserZoneType.Bottom);
                return true;
            }

            // Left/Right arrows - navigate within zone (only if in a zone)
            if (_currentZone != BrowserZoneType.None && _cardIndex >= 0)
            {
                if (KeyInput.GetKeyDown(KeyCode.LeftArrow))
                {
                    NavigatePrevious();
                    return true;
                }
                if (KeyInput.GetKeyDown(KeyCode.RightArrow))
                {
                    NavigateNext();
                    return true;
                }

                // Home/End for jumping to first/last card in zone
                if (KeyInput.GetKeyDown(KeyCode.Home))
                {
                    NavigateFirst();
                    return true;
                }
                if (KeyInput.GetKeyDown(KeyCode.End))
                {
                    NavigateLast();
                    return true;
                }

                // Enter - activate current card (toggle between zones)
                if (KeyInput.GetKeyDown(KeyCode.Return) || KeyInput.GetKeyDown(KeyCode.KeypadEnter))
                {
                    ActivateCurrentCard();
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Zone Navigation

        /// <summary>
        /// Enters a zone and announces its contents.
        /// </summary>
        public void EnterZone(BrowserZoneType zone)
        {
            _currentZone = zone;
            _cardIndex = -1;

            // Refresh card lists
            RefreshCardLists();

            var currentList = GetCurrentZoneCards();
            string zoneName = GetZoneName(zone);

            if (currentList.Count == 0)
            {
                _announcer.Announce(Strings.BrowserZoneEmpty(zoneName), AnnouncementPriority.High);
            }
            else
            {
                // Navigate to first card
                _cardIndex = 0;
                var firstCard = currentList[0];
                var cardName = CardDetector.GetCardName(firstCard);
                _announcer.Announce(Strings.BrowserZoneEntry(zoneName, currentList.Count, cardName), AnnouncementPriority.High);

                // Update CardInfoNavigator with this card
                var cardNav = AccessibleArenaMod.Instance?.CardNavigator;
                cardNav?.PrepareForCard(firstCard, ZoneType.Library);
            }

            Log.Msg("BrowserZoneNavigator", $"Entered zone: {zoneName}, {currentList.Count} cards");
        }

        /// <summary>
        /// Navigates to the next card in the current zone.
        /// Stops at the end without wrapping.
        /// </summary>
        public void NavigateNext()
        {
            var currentList = GetCurrentZoneCards();
            if (currentList.Count == 0)
            {
                string zoneName = GetZoneName(_currentZone);
                _announcer.Announce(Strings.BrowserZoneEmpty(zoneName), AnnouncementPriority.Normal);
                return;
            }

            if (_cardIndex < currentList.Count - 1)
            {
                _cardIndex++;
                AnnounceCurrentCard();
            }
            else
            {
                _announcer.AnnounceInterruptVerbose(Strings.EndOfZone);
            }
        }

        /// <summary>
        /// Navigates to the previous card in the current zone.
        /// Stops at the beginning without wrapping.
        /// </summary>
        public void NavigatePrevious()
        {
            var currentList = GetCurrentZoneCards();
            if (currentList.Count == 0)
            {
                string zoneName = GetZoneName(_currentZone);
                _announcer.Announce(Strings.BrowserZoneEmpty(zoneName), AnnouncementPriority.Normal);
                return;
            }

            if (_cardIndex > 0)
            {
                _cardIndex--;
                AnnounceCurrentCard();
            }
            else
            {
                _announcer.AnnounceInterruptVerbose(Strings.BeginningOfZone);
            }
        }

        /// <summary>
        /// Jumps to the first card in the current zone.
        /// </summary>
        public void NavigateFirst()
        {
            var currentList = GetCurrentZoneCards();
            if (currentList.Count == 0)
            {
                string zoneName = GetZoneName(_currentZone);
                _announcer.Announce(Strings.BrowserZoneEmpty(zoneName), AnnouncementPriority.Normal);
                return;
            }

            if (_cardIndex == 0)
            {
                _announcer.AnnounceInterruptVerbose(Strings.BeginningOfZone);
                return;
            }

            _cardIndex = 0;
            AnnounceCurrentCard();
        }

        /// <summary>
        /// Jumps to the last card in the current zone.
        /// </summary>
        public void NavigateLast()
        {
            var currentList = GetCurrentZoneCards();
            if (currentList.Count == 0)
            {
                string zoneName = GetZoneName(_currentZone);
                _announcer.Announce(Strings.BrowserZoneEmpty(zoneName), AnnouncementPriority.Normal);
                return;
            }

            int lastIndex = currentList.Count - 1;
            if (_cardIndex == lastIndex)
            {
                _announcer.AnnounceInterruptVerbose(Strings.EndOfZone);
                return;
            }

            _cardIndex = lastIndex;
            AnnounceCurrentCard();
        }

        /// <summary>
        /// Announces the current card in zone navigation.
        /// </summary>
        public void AnnounceCurrentCard()
        {
            var currentList = GetCurrentZoneCards();
            if (_cardIndex < 0 || _cardIndex >= currentList.Count) return;

            var card = currentList[_cardIndex];
            var cardName = CardDetector.GetCardName(card);
            string zoneName = GetShortZoneName(_currentZone);

            _announcer.Announce(Strings.BrowserZoneCard(cardName, zoneName, _cardIndex + 1, currentList.Count), AnnouncementPriority.High);

            // Update CardInfoNavigator
            var cardNav = AccessibleArenaMod.Instance?.CardNavigator;
            cardNav?.PrepareForCard(card, ZoneType.Library);
        }

        #endregion

        #region Card Activation

        /// <summary>
        /// Activates (toggles) the current card, moving it to the other zone.
        /// </summary>
        public void ActivateCurrentCard()
        {
            var currentList = GetCurrentZoneCards();
            if (_cardIndex < 0 || _cardIndex >= currentList.Count)
            {
                _announcer.Announce(Strings.BrowserZone_NoCardSelected, AnnouncementPriority.Normal);
                return;
            }

            var card = currentList[_cardIndex];
            var cardName = CardDetector.GetCardName(card);

            Log.Msg("BrowserZoneNavigator", $"Activating card: {cardName} in {_browserType}");

            bool success = TryActivateCardViaDragSimulation(card, cardName);

            if (success)
            {
                // Eagerly reflect the move in our tracked lists so DetectCardZone is correct
                // before the 0.2s RefreshZoneAfterDelay coroutine runs. Without this, an
                // immediate Tab → Enter (or D → navigate → Enter) reads the stale "keep"
                // state and retries the same direction instead of toggling back.
                MoveCardBetweenZonesEagerly(card, _currentZone);

                // Refresh after delay
                MelonCoroutines.Start(RefreshZoneAfterDelay(cardName));
            }
            else
            {
                _announcer.Announce(Strings.CouldNotMove(cardName), AnnouncementPriority.High);
            }
        }

        /// <summary>
        /// Reflects a successful single-card move between <see cref="_topCards"/> and
        /// <see cref="_bottomCards"/> immediately, so zone-detection queries between the
        /// activation and the delayed <see cref="RefreshCardLists"/> coroutine see the
        /// correct state.
        /// </summary>
        private void MoveCardBetweenZonesEagerly(GameObject card, BrowserZoneType fromZone)
        {
            if (card == null) return;
            if (fromZone == BrowserZoneType.Top)
            {
                _topCards.Remove(card);
                if (!_bottomCards.Contains(card)) _bottomCards.Add(card);
            }
            else if (fromZone == BrowserZoneType.Bottom)
            {
                _bottomCards.Remove(card);
                if (!_topCards.Contains(card)) _topCards.Add(card);
            }
        }

        /// <summary>
        /// Refreshes zone after card activation with a short delay.
        /// </summary>
        private IEnumerator RefreshZoneAfterDelay(string movedCardName)
        {
            yield return new WaitForSeconds(0.2f);

            RefreshCardLists();

            var currentList = GetCurrentZoneCards();
            string zoneName = GetZoneName(_currentZone);

            // Adjust index if needed
            if (_cardIndex >= currentList.Count)
                _cardIndex = currentList.Count - 1;

            if (currentList.Count == 0)
            {
                // Card moved to the other zone
                string newZone = GetZoneName(_currentZone == BrowserZoneType.Top ? BrowserZoneType.Bottom : BrowserZoneType.Top);
                string announcement = Strings.MovedTo(movedCardName, newZone) + ". " + Strings.BrowserZoneEmpty(zoneName);

                // Add London progress info
                if (BrowserDetector.IsLondonBrowser(_browserType))
                {
                    int required = GetRequiredPutbackCount();
                    if (required <= 0) required = _mulliganCount; // fallback
                    if (required > 0)
                        announcement += ". " + Strings.Duel_SelectedForBottom(_bottomCards.Count, required);
                }

                _announcer.Announce(announcement, AnnouncementPriority.Normal);
            }
            else if (_cardIndex >= 0)
            {
                var currentCard = currentList[_cardIndex];
                var currentCardName = CardDetector.GetCardName(currentCard);
                string newZone = GetZoneName(_currentZone == BrowserZoneType.Top ? BrowserZoneType.Bottom : BrowserZoneType.Top);

                string announcement = Strings.MovedTo(movedCardName, newZone) + ". " + Strings.BrowserZoneCard(currentCardName, "", _cardIndex + 1, currentList.Count);

                // Add London progress info
                if (BrowserDetector.IsLondonBrowser(_browserType))
                {
                    int required = GetRequiredPutbackCount();
                    if (required <= 0) required = _mulliganCount; // fallback
                    if (required > 0)
                        announcement += ". " + Strings.Duel_SelectedForBottom(_bottomCards.Count, required);
                }

                _announcer.Announce(announcement, AnnouncementPriority.Normal);

                // Update CardInfoNavigator
                var cardNav = AccessibleArenaMod.Instance?.CardNavigator;
                cardNav?.PrepareForCard(currentCard, ZoneType.Library);
            }
        }

        #endregion

        #region Card List Refresh

        /// <summary>
        /// Refreshes the card lists from the browser.
        /// </summary>
        private void RefreshCardLists()
        {
            if (BrowserDetector.IsLondonBrowser(_browserType))
            {
                RefreshLondonCardLists();
            }
            else if (BrowserDetector.IsSplitBrowser(_browserType))
            {
                // Split: single holder, pile membership tracked in browser's _topSplit/_bottomSplit
                RefreshSplitCardLists();
            }
            else if (GetBrowserController() != null)
            {
                // Surveil: has CardGroupProvider, uses two separate holders
                RefreshSurveilCardLists();
            }
            else
            {
                // Scry: no CardGroupProvider, single holder with placeholder divider
                RefreshScryCardLists();
            }
        }

        /// <summary>
        /// Refreshes card lists for Surveil browsers by reading the browser's internal
        /// <c>libraryGroup</c> / <c>graveyardGroup</c> lists directly. Both zones live in
        /// the same physical <c>cardHolder</c> for Surveil — the prior implementation
        /// walked <c>BrowserCardHolder_ViewDismiss</c> for the bottom zone, which doesn't
        /// exist on this browser, so <c>_bottomCards</c> was always empty regardless of
        /// the player's selections.
        /// </summary>
        private void RefreshSurveilCardLists()
        {
            _topCards.Clear();
            _bottomCards.Clear();

            var browser = GetBrowserController();
            if (browser == null)
            {
                Log.Warn("BrowserZoneNavigator", "Browser controller not found for Surveil refresh");
                return;
            }

            var browserType = browser.GetType();
            // Top = library group (cards staying on top of library)
            FillFromCdcList(browser, browserType.GetMethod("GetLibraryCards", PublicInstance), _topCards);
            // Bottom = graveyard group (cards being milled)
            FillFromCdcList(browser, browserType.GetMethod("GetGraveyardCards", PublicInstance), _bottomCards);

            Log.Msg("BrowserZoneNavigator", $"Refreshed Surveil lists - Top: {_topCards.Count}, Bottom: {_bottomCards.Count}");
        }

        /// <summary>
        /// Invokes a no-arg method that returns <c>List&lt;DuelScene_CDC&gt;</c> (or similar
        /// CDC list) on the browser and copies the resulting GameObjects into <paramref name="target"/>,
        /// filtering out the library placeholder (a CDC with no InstanceId / no real card data).
        /// </summary>
        private static void FillFromCdcList(object browser, MethodInfo getter, List<GameObject> target)
        {
            if (getter == null) return;
            var list = getter.Invoke(browser, null) as System.Collections.IList;
            if (list == null) return;
            foreach (var item in list)
            {
                if (!(item is Component comp) || comp == null) continue;
                var go = comp.gameObject;
                if (go == null) continue;

                // Filter out the library placeholder card SurveilBrowser inserts into libraryGroup.
                // It has InstanceId == 0 (and no real card content), matching the Scry placeholder
                // detection — Surveil reuses the same placeholder mechanism for its bottom card.
                var instanceIdProp = comp.GetType().GetProperty("InstanceId", PublicInstance);
                if (instanceIdProp != null)
                {
                    var id = instanceIdProp.GetValue(comp);
                    if ((id is uint uid && uid == 0) || (id is int iid && iid == 0))
                        continue;
                }

                if (!go.activeInHierarchy) continue;
                if (!target.Contains(go)) target.Add(go);
            }
        }

        /// <summary>
        /// Refreshes card lists for SplitGroup browsers by reading the browser's
        /// _topSplit and _bottomSplit internal lists directly.
        /// Unlike Surveil (two holders), Split uses a single holder with internal tracking.
        /// </summary>
        private void RefreshSplitCardLists()
        {
            _topCards.Clear();
            _bottomCards.Clear();

            var browser = GetBrowserController();
            if (browser == null)
            {
                Log.Warn("BrowserZoneNavigator", "Browser controller not found for Split refresh");
                return;
            }

            var browserType = browser.GetType();
            var topField = browserType.GetField("_topSplit", PrivateInstance);
            var bottomField = browserType.GetField("_bottomSplit", PrivateInstance);

            if (topField != null)
            {
                var topList = topField.GetValue(browser) as System.Collections.IList;
                if (topList != null)
                {
                    foreach (var item in topList)
                    {
                        if (item is Component comp && comp != null && comp.gameObject != null)
                            _topCards.Add(comp.gameObject);
                    }
                }
            }

            if (bottomField != null)
            {
                var bottomList = bottomField.GetValue(browser) as System.Collections.IList;
                if (bottomList != null)
                {
                    foreach (var item in bottomList)
                    {
                        if (item is Component comp && comp != null && comp.gameObject != null)
                            _bottomCards.Add(comp.gameObject);
                    }
                }
            }

            Log.Msg("BrowserZoneNavigator", $"Refreshed Split lists - Pile1: {_topCards.Count}, Pile2: {_bottomCards.Count}");
        }

        /// <summary>
        /// Refreshes card lists for Scry browsers by reading the holder's CardViews
        /// and splitting at the placeholder (InstanceId == 0).
        /// Cards before placeholder = top (keep), cards after = bottom (put on bottom).
        /// </summary>
        private void RefreshScryCardLists()
        {
            _topCards.Clear();
            _bottomCards.Clear();

            var defaultHolder = BrowserDetector.FindActiveGameObject(BrowserDetector.HolderDefault);
            if (defaultHolder == null)
            {
                Log.Warn("BrowserZoneNavigator", "Default holder not found for Scry refresh");
                return;
            }

            var holderComp = GetCardBrowserHolderComponent(defaultHolder);
            if (holderComp == null)
            {
                Log.Warn("BrowserZoneNavigator", "CardBrowserCardHolder not found for Scry refresh");
                return;
            }

            // Read the ordered CardViews list from the holder
            var cardViewsProp = holderComp.GetType().GetProperty("CardViews",
                PublicInstance | BindingFlags.FlattenHierarchy);
            var cardViewsList = cardViewsProp?.GetValue(holderComp) as System.Collections.IList;

            if (cardViewsList == null || cardViewsList.Count == 0)
            {
                Log.Msg("BrowserZoneNavigator", "Scry CardViews list empty");
                return;
            }

            // Split cards at the placeholder (InstanceId == 0)
            bool pastPlaceholder = false;
            foreach (var item in cardViewsList)
            {
                var cdc = item as Component;
                if (cdc == null) continue;

                // Check if this is the placeholder
                var instanceIdProp = cdc.GetType().GetProperty("InstanceId",
                    PublicInstance);
                if (instanceIdProp != null)
                {
                    var id = instanceIdProp.GetValue(cdc);
                    bool isPlaceholder = (id is uint uid && uid == 0) || (id is int iid && iid == 0);
                    if (isPlaceholder)
                    {
                        pastPlaceholder = true;
                        continue;
                    }
                }

                var go = cdc.gameObject;
                if (!go.activeInHierarchy) continue;

                string cardName = CardDetector.GetCardName(go);
                if (!BrowserDetector.IsValidCardName(cardName)) continue;

                if (!pastPlaceholder)
                {
                    if (!BrowserDetector.IsDuplicateCard(go, _topCards))
                        _topCards.Add(go);
                }
                else
                {
                    if (!BrowserDetector.IsDuplicateCard(go, _bottomCards))
                        _bottomCards.Add(go);
                }
            }

            Log.Msg("BrowserZoneNavigator", $"Refreshed Scry lists - Top: {_topCards.Count}, Bottom: {_bottomCards.Count}");
        }

        /// <summary>
        /// Refreshes card lists for London mulligan from the LondonBrowser.
        /// </summary>
        private void RefreshLondonCardLists()
        {
            _topCards.Clear();  // Hand/keep
            _bottomCards.Clear();  // Library/bottom

            try
            {
                var londonBrowser = GetBrowserController();
                if (londonBrowser == null) return;

                // Get hand cards (keep pile) -> _topCards
                var getHandCardsMethod = londonBrowser.GetType().GetMethod("GetHandCards",
                    PublicInstance);
                if (getHandCardsMethod != null)
                {
                    var handCards = getHandCardsMethod.Invoke(londonBrowser, null) as System.Collections.IList;
                    if (handCards != null)
                    {
                        Log.Msg("BrowserZoneNavigator", $"GetHandCards returned {handCards.Count} items");
                        foreach (var cardCDC in handCards)
                        {
                            if (cardCDC is Component comp && comp.gameObject != null)
                            {
                                var go = comp.gameObject;
                                var cardName = CardDetector.GetCardName(go);

                                // Filter out placeholder cards
                                if (!string.IsNullOrEmpty(cardName) && cardName != Strings.NPE_UnknownCard && !go.name.Contains("CDC #0"))
                                {
                                    // Filter out cards from other zones (e.g., commander from Command zone)
                                    string modelZone = CardStateProvider.GetCardZoneTypeName(go);
                                    if (!string.IsNullOrEmpty(modelZone) && modelZone != "Hand")
                                    {
                                        Log.Msg("BrowserZoneNavigator", $"Skipping {cardName} from London hand - actual zone: {modelZone}");
                                        continue;
                                    }
                                    // Filter out Prepare-attached spells (sighted players don't see a separate tile)
                                    var londonCdc = CardModelProvider.GetDuelSceneCDC(go);
                                    var londonModel = londonCdc != null ? CardModelProvider.GetCardModel(londonCdc) : null;
                                    if (londonModel != null && CardStateProvider.GetAttachedToId(londonModel) != 0)
                                    {
                                        Log.Msg("BrowserZoneNavigator", $"Skipping {cardName} from London hand - attached to another card");
                                        continue;
                                    }
                                    _topCards.Add(go);
                                }
                            }
                        }
                    }
                }

                // Get library cards (bottom pile) -> _bottomCards
                var getLibraryCardsMethod = londonBrowser.GetType().GetMethod("GetLibraryCards",
                    PublicInstance);
                if (getLibraryCardsMethod != null)
                {
                    var libraryCards = getLibraryCardsMethod.Invoke(londonBrowser, null) as System.Collections.IList;
                    if (libraryCards != null)
                    {
                        Log.Msg("BrowserZoneNavigator", $"GetLibraryCards returned {libraryCards.Count} items");
                        foreach (var cardCDC in libraryCards)
                        {
                            if (cardCDC is Component comp && comp.gameObject != null)
                            {
                                var go = comp.gameObject;
                                var cardName = CardDetector.GetCardName(go);

                                // Filter out placeholder cards
                                if (!string.IsNullOrEmpty(cardName) && cardName != Strings.NPE_UnknownCard && !go.name.Contains("CDC #0"))
                                {
                                    _bottomCards.Add(go);
                                }
                            }
                        }
                    }
                }

                Log.Msg("BrowserZoneNavigator", $"Refreshed London lists - Hand: {_topCards.Count}, Library: {_bottomCards.Count}");
            }
            catch (Exception ex)
            {
                Log.Warn("BrowserZoneNavigator", $"Error refreshing London card lists: {ex.Message}");
            }
        }

        #endregion

        #region Browser-Specific Activation

        /// <summary>
        /// Activates a card by moving it to the opposite zone.
        /// London/Surveil: uses drag simulation via CardGroupProvider's HandleDrag/OnDragRelease.
        /// Scry: uses card reordering around a placeholder divider (InstanceId == 0).
        /// </summary>
        private bool TryActivateCardViaDragSimulation(GameObject card, string cardName)
        {
            Log.Msg("BrowserZoneNavigator", $"Attempting card move for: {cardName} (browser: {_browserType})");

            try
            {
                var cardCDC = CardDetector.GetDuelSceneCDC(card);
                if (cardCDC == null)
                {
                    Log.Warn("BrowserZoneNavigator", "DuelScene_CDC component not found on card");
                    return false;
                }

                // Get browser controller from CardGroupProvider (London and Surveil set this)
                var browser = GetBrowserController();
                if (browser != null)
                {
                    return TryActivateViaDragSimulation(browser, card, cardCDC);
                }

                // No CardGroupProvider = Scry browser (uses card reorder around placeholder)
                return TryActivateViaScryReorder(card, cardName, cardCDC);
            }
            catch (Exception ex)
            {
                Log.Error("BrowserZoneNavigator", $"Error in TryActivateCardViaDragSimulation: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Drag simulation for London/Surveil browsers.
        /// Positions card at the target zone, then calls HandleDrag + OnDragRelease.
        /// </summary>
        private bool TryActivateViaDragSimulation(object browser, GameObject card, Component cardCDC)
        {
            // Position card at the target zone so HandleDrag moves it correctly
            bool positioned = PositionCardAtTargetZone(browser, card, cardCDC);
            if (!positioned)
            {
                Log.Warn("BrowserZoneNavigator", "Could not position card at target zone");
                return false;
            }

            var browserType = browser.GetType();
            var handleDragMethod = browserType.GetMethod("HandleDrag", PublicInstance);
            if (handleDragMethod == null)
            {
                Log.Warn("BrowserZoneNavigator", "HandleDrag method not found");
                return false;
            }
            handleDragMethod.Invoke(browser, new object[] { cardCDC });

            var onDragReleaseMethod = browserType.GetMethod("OnDragRelease", PublicInstance);
            if (onDragReleaseMethod == null)
            {
                Log.Warn("BrowserZoneNavigator", "OnDragRelease method not found");
                return false;
            }
            onDragReleaseMethod.Invoke(browser, new object[] { cardCDC });

            Log.Msg("BrowserZoneNavigator", $"Card moved successfully via drag simulation");
            return true;
        }

        /// <summary>
        /// Scry browser activation: reorders cards around a placeholder divider.
        /// The ScryWorkflow.Submit() reads card order from the browser and splits at the
        /// placeholder (InstanceId == 0): cards before it go to top, cards after go to bottom.
        /// ShiftCards moves the card past/before the placeholder to toggle its zone.
        /// After reordering, syncs the browser's internal list via OnDragRelease.
        /// </summary>
        private bool TryActivateViaScryReorder(GameObject card, string cardName, Component cardCDC)
        {
            Log.Msg("BrowserZoneNavigator", $"Using Scry reorder for: {cardName}");

            var defaultHolder = BrowserDetector.FindActiveGameObject(BrowserDetector.HolderDefault);
            if (defaultHolder == null)
            {
                Log.Warn("BrowserZoneNavigator", "Default holder not found for Scry reorder");
                return false;
            }

            var holderComp = GetCardBrowserHolderComponent(defaultHolder);
            if (holderComp == null)
            {
                Log.Warn("BrowserZoneNavigator", "CardBrowserCardHolder not found for Scry reorder");
                return false;
            }

            // Get CardViews list from the holder
            var cardViewsProp = holderComp.GetType().GetProperty("CardViews",
                PublicInstance | BindingFlags.FlattenHierarchy);
            if (cardViewsProp == null)
            {
                Log.Warn("BrowserZoneNavigator", "CardViews property not found");
                return false;
            }

            var cardViewsList = cardViewsProp.GetValue(holderComp) as System.Collections.IList;
            if (cardViewsList == null || cardViewsList.Count == 0)
            {
                Log.Warn("BrowserZoneNavigator", "CardViews list is null or empty");
                return false;
            }

            // Find card index and placeholder index (InstanceId == 0)
            int cardIndex = -1;
            int placeholderIndex = -1;

            for (int i = 0; i < cardViewsList.Count; i++)
            {
                var cdc = cardViewsList[i] as Component;
                if (cdc == null) continue;

                if (cdc == cardCDC)
                {
                    cardIndex = i;
                }

                // Check InstanceId for placeholder
                var instanceIdProp = cdc.GetType().GetProperty("InstanceId",
                    PublicInstance);
                if (instanceIdProp != null)
                {
                    var id = instanceIdProp.GetValue(cdc);
                    if (id is uint uid && uid == 0)
                    {
                        placeholderIndex = i;
                    }
                    else if (id is int iid && iid == 0)
                    {
                        placeholderIndex = i;
                    }
                }
            }

            if (cardIndex == -1)
            {
                Log.Warn("BrowserZoneNavigator", $"Card not found in holder CardViews for Scry reorder");
                return false;
            }

            if (placeholderIndex == -1)
            {
                Log.Warn("BrowserZoneNavigator", $"Placeholder not found in holder CardViews for Scry reorder");
                return false;
            }

            Log.Msg("BrowserZoneNavigator", $"Scry reorder: cardIndex={cardIndex}, placeholderIndex={placeholderIndex}");

            // ShiftCards moves card to placeholder position, pushing placeholder aside
            var shiftMethod = holderComp.GetType().GetMethod("ShiftCards",
                PublicInstance);
            if (shiftMethod == null)
            {
                Log.Warn("BrowserZoneNavigator", "ShiftCards method not found");
                return false;
            }

            shiftMethod.Invoke(holderComp, new object[] { cardIndex, placeholderIndex });

            // Sync the browser's internal cardViews list by calling OnDragRelease
            // on the current browser (accessible via GameManager.BrowserManager.CurrentBrowser)
            SyncBrowserCardViews(cardCDC);

            Log.Msg("BrowserZoneNavigator", $"Card reordered successfully via Scry mechanism");
            return true;
        }

        /// <summary>
        /// Syncs the browser's cardViews list from the holder's CardViews after a reorder.
        /// Calls OnDragRelease on the current browser which does:
        /// cardViews = new List(cardHolder.CardViews)
        /// </summary>
        private void SyncBrowserCardViews(Component cardCDC)
        {
            try
            {
                // Find GameManager
                MonoBehaviour gameManager = null;
                foreach (var mb in GameObject.FindObjectsOfType<MonoBehaviour>())
                {
                    if (mb != null && mb.GetType().Name == "GameManager")
                    {
                        gameManager = mb;
                        break;
                    }
                }

                if (gameManager == null)
                {
                    Log.Warn("BrowserZoneNavigator", "GameManager not found for browser sync");
                    return;
                }

                var bmProp = gameManager.GetType().GetProperty("BrowserManager",
                    PublicInstance);
                var browserManager = bmProp?.GetValue(gameManager);
                if (browserManager == null)
                {
                    Log.Warn("BrowserZoneNavigator", "BrowserManager not found");
                    return;
                }

                var currentBrowserProp = browserManager.GetType().GetProperty("CurrentBrowser",
                    PublicInstance);
                var currentBrowser = currentBrowserProp?.GetValue(browserManager);
                if (currentBrowser == null)
                {
                    Log.Warn("BrowserZoneNavigator", "CurrentBrowser not found");
                    return;
                }

                // Call OnDragRelease to sync: cardViews = new List(cardHolder.CardViews)
                var onDragRelease = currentBrowser.GetType().GetMethod("OnDragRelease",
                    PublicInstance);
                if (onDragRelease != null)
                {
                    onDragRelease.Invoke(currentBrowser, new object[] { cardCDC });
                    Log.Msg("BrowserZoneNavigator", "Browser cardViews synced via OnDragRelease");
                }
            }
            catch (Exception ex)
            {
                Log.Warn("BrowserZoneNavigator", $"Error syncing browser: {ex.Message}");
            }
        }

        /// <summary>
        /// Positions a card at the target zone's center point so that HandleDrag
        /// will detect it as belonging to that zone.
        /// For London: uses HandScreenSpace/LibraryScreenSpace (screen-space positions).
        /// For Surveil: uses _graveyardCenterPoint/_libraryCenterPoint (local-space positions).
        /// </summary>
        private bool PositionCardAtTargetZone(object browser, GameObject card, Component cardCDC)
        {
            var browserType = browser.GetType();

            if (BrowserDetector.IsLondonBrowser(_browserType))
            {
                // London uses screen-space position properties
                var isInHandMethod = browserType.GetMethod("IsInHand", PublicInstance);
                bool isInHand = isInHandMethod != null && (bool)isInHandMethod.Invoke(browser, new object[] { cardCDC });

                string targetPropName = isInHand ? "LibraryScreenSpace" : "HandScreenSpace";
                var targetPosProp = browserType.GetProperty(targetPropName, PublicInstance);
                if (targetPosProp == null)
                {
                    Log.Warn("BrowserZoneNavigator", $"{targetPropName} property not found on LondonBrowser");
                    return false;
                }

                var targetPos = (Vector2)targetPosProp.GetValue(browser);
                Vector3 worldPos = Camera.main.ScreenToWorldPoint(new Vector3(targetPos.x, targetPos.y, 10f));
                card.transform.position = worldPos;
                return true;
            }
            else
            {
                // Surveil/Split: local-space center points for the two zones
                // Moving from Top → target is bottom; from Bottom → target is top
                string targetFieldName;
                if (BrowserDetector.IsSplitBrowser(_browserType))
                {
                    // Split uses _topSplitPosition / _bottomSplitPosition
                    targetFieldName = _currentZone == BrowserZoneType.Top
                        ? "_bottomSplitPosition"
                        : "_topSplitPosition";
                }
                else
                {
                    // Surveil uses _graveyardCenterPoint / _libraryCenterPoint
                    targetFieldName = _currentZone == BrowserZoneType.Top
                        ? "_graveyardCenterPoint"
                        : "_libraryCenterPoint";
                }

                var centerField = browserType.GetField(targetFieldName, PrivateInstance);
                if (centerField == null)
                {
                    Log.Warn("BrowserZoneNavigator", $"{targetFieldName} field not found on browser");
                    return false;
                }

                Vector3 targetCenter = (Vector3)centerField.GetValue(browser);

                if (BrowserDetector.IsSplitBrowser(_browserType))
                {
                    // Split's HandleDrag uses cardHolder.transform.TransformPoint() for distance checks
                    var defaultHolder = BrowserDetector.FindActiveGameObject(BrowserDetector.HolderDefault);
                    if (defaultHolder != null)
                    {
                        Vector3 worldPos = defaultHolder.transform.TransformPoint(targetCenter);
                        card.transform.position = worldPos;
                        return true;
                    }
                    Log.Warn("BrowserZoneNavigator", "Default holder not found for Split positioning");
                    return false;
                }

                // Surveil: convert local-space center to world-space using the card's Root.parent
                // (same transform chain SurveilBrowser's HandleDrag uses internally)
                var rootProp = cardCDC.GetType().GetProperty("Root", PublicInstance);
                if (rootProp != null)
                {
                    var root = rootProp.GetValue(cardCDC) as Transform;
                    if (root != null && root.parent != null)
                    {
                        Vector3 worldPos = root.parent.TransformPoint(targetCenter);
                        card.transform.position = worldPos;
                        return true;
                    }
                }

                // Fallback: use the card holder's transform for coordinate conversion
                var defaultHolderFallback = BrowserDetector.FindActiveGameObject(BrowserDetector.HolderDefault);
                if (defaultHolderFallback != null)
                {
                    Vector3 worldPos = defaultHolderFallback.transform.TransformPoint(targetCenter);
                    card.transform.position = worldPos;
                    return true;
                }

                Log.Warn("BrowserZoneNavigator", "Could not determine world position for target zone");
                return false;
            }
        }

        /// <summary>
        /// Gets the browser controller from CardGroupProvider on the default card holder.
        /// Both LondonBrowser and SurveilBrowser set themselves as the CardGroupProvider.
        /// </summary>
        private object GetBrowserController()
        {
            var defaultHolder = BrowserDetector.FindActiveGameObject(BrowserDetector.HolderDefault);
            if (defaultHolder == null) return null;

            var cardBrowserHolder = GetCardBrowserHolderComponent(defaultHolder);
            if (cardBrowserHolder == null) return null;

            var providerProp = cardBrowserHolder.GetType().GetProperty("CardGroupProvider",
                PublicInstance);
            return providerProp?.GetValue(cardBrowserHolder);
        }

        #endregion

        #region Helpers

        private List<GameObject> GetCurrentZoneCards()
        {
            return _currentZone == BrowserZoneType.Top ? _topCards : _bottomCards;
        }

        private string GetZoneName(BrowserZoneType zone)
        {
            if (BrowserDetector.IsSplitBrowser(_browserType))
            {
                return zone == BrowserZoneType.Top ? Strings.SelectGroupPile1 : Strings.SelectGroupPile2;
            }
            if (BrowserDetector.IsLondonBrowser(_browserType))
            {
                return zone == BrowserZoneType.Top ? Strings.BrowserZone_KeepPile : Strings.BrowserZone_BottomPile;
            }
            if (BrowserDetector.IsSurveilBrowser(_browserType) && zone == BrowserZoneType.Bottom)
            {
                return Strings.BrowserZone_Surveil_Graveyard;
            }
            return zone == BrowserZoneType.Top ? Strings.BrowserZone_KeepOnTop : Strings.BrowserZone_PutOnBottom;
        }

        private string GetShortZoneName(BrowserZoneType zone)
        {
            if (BrowserDetector.IsSplitBrowser(_browserType))
            {
                return zone == BrowserZoneType.Top ? Strings.SelectGroupPile1 : Strings.SelectGroupPile2;
            }
            if (BrowserDetector.IsLondonBrowser(_browserType))
            {
                return zone == BrowserZoneType.Top ? Strings.BrowserZone_KeepShort : Strings.BrowserZone_BottomShort;
            }
            if (BrowserDetector.IsSurveilBrowser(_browserType) && zone == BrowserZoneType.Bottom)
            {
                return Strings.BrowserZone_Surveil_GraveyardShort;
            }
            return zone == BrowserZoneType.Top ? Strings.KeepOnTop : Strings.PutOnBottom;
        }

        /// <summary>
        /// Gets the CardBrowserCardHolder component from a holder GameObject.
        /// </summary>
        private Component GetCardBrowserHolderComponent(GameObject holder)
        {
            if (holder == null) return null;

            foreach (var comp in holder.GetComponents<Component>())
            {
                if (comp != null && comp.GetType().Name == T.CardBrowserCardHolder)
                {
                    return comp;
                }
            }
            return null;
        }

        /// <summary>
        /// Reads RequiredPutbackCount from the game's LondonBrowser via reflection.
        /// Returns 0 if the browser is not available or the property is not found.
        /// </summary>
        public int GetRequiredPutbackCount()
        {
            try
            {
                var browser = GetBrowserController();
                if (browser == null) return 0;

                var prop = browser.GetType().GetProperty("RequiredPutbackCount", PublicInstance);
                if (prop != null)
                {
                    return (int)(uint)prop.GetValue(browser);
                }
            }
            catch (Exception ex)
            {
                Log.Warn("BrowserZoneNavigator", $"Failed to read RequiredPutbackCount: {ex.Message}");
            }
            return 0;
        }

        #endregion

        #region State for BrowserNavigator

        /// <summary>
        /// Gets the initial announcement for London mulligan.
        /// </summary>
        public string GetLondonEntryAnnouncement(int cardCount)
        {
            int required = GetRequiredPutbackCount();
            if (required > 0)
            {
                return Strings.Duel_SelectForBottom(required, cardCount);
            }
            // Fallback to mod-tracked count if game property not available
            if (_mulliganCount > 0)
            {
                return Strings.Duel_SelectForBottom(_mulliganCount, cardCount);
            }
            return null;
        }

        /// <summary>
        /// Gets zone-specific position info for a card (1-based index and zone total).
        /// Returns false if card zone could not be determined or lists are empty.
        /// </summary>
        public bool TryGetCardZonePosition(GameObject card, out int indexInZone, out int zoneTotal)
        {
            indexInZone = 0;
            zoneTotal = 0;
            if (card == null) return false;

            var zone = DetectCardZone(card);
            if (zone == BrowserZoneType.None) return false;

            var list = zone == BrowserZoneType.Top ? _topCards : _bottomCards;
            zoneTotal = list.Count;
            int idx = list.IndexOf(card);
            if (idx >= 0)
            {
                indexInZone = idx + 1;
                return true;
            }

            // Card is in this zone but not in our tracked list (e.g. lists not yet refreshed)
            return false;
        }

        /// <summary>
        /// Gets card selection state for announcement (which zone a card is in).
        /// </summary>
        public string GetCardSelectionState(GameObject card)
        {
            if (card == null) return null;

            var zone = DetectCardZone(card);
            if (zone == BrowserZoneType.Top)
            {
                return GetShortZoneName(BrowserZoneType.Top);
            }
            if (zone == BrowserZoneType.Bottom)
            {
                return GetShortZoneName(BrowserZoneType.Bottom);
            }

            return null;
        }

        /// <summary>
        /// Detects which browser zone a card is in.
        /// For Scry: checks parent hierarchy for holder names.
        /// For London: uses LondonBrowser's IsInHand/IsInLibrary methods.
        /// </summary>
        private BrowserZoneType DetectCardZone(GameObject card)
        {
            if (card == null) return BrowserZoneType.None;

            // Check if card is in our tracked lists first
            if (_topCards.Contains(card)) return BrowserZoneType.Top;
            if (_bottomCards.Contains(card)) return BrowserZoneType.Bottom;

            // For London browser, use LondonBrowser API
            if (BrowserDetector.IsLondonBrowser(_browserType))
            {
                return DetectLondonCardZone(card);
            }

            // For Scry/other: check parent hierarchy
            Transform parent = card.transform.parent;
            while (parent != null)
            {
                if (parent.name == BrowserDetector.HolderDefault)
                {
                    return BrowserZoneType.Top;
                }
                if (parent.name == BrowserDetector.HolderViewDismiss)
                {
                    return BrowserZoneType.Bottom;
                }
                parent = parent.parent;
            }

            return BrowserZoneType.None;
        }

        /// <summary>
        /// Detects zone for a card in London browser using LondonBrowser API.
        /// </summary>
        private BrowserZoneType DetectLondonCardZone(GameObject card)
        {
            try
            {
                var londonBrowser = GetBrowserController();
                if (londonBrowser == null) return BrowserZoneType.None;

                var cardCDC = CardDetector.GetDuelSceneCDC(card);
                if (cardCDC == null) return BrowserZoneType.None;

                // Check IsInHand (keep pile = Top)
                var isInHandMethod = londonBrowser.GetType().GetMethod("IsInHand",
                    PublicInstance);
                if (isInHandMethod != null)
                {
                    bool isInHand = (bool)isInHandMethod.Invoke(londonBrowser, new object[] { cardCDC });
                    if (isInHand) return BrowserZoneType.Top;
                }

                // Check IsInLibrary (bottom pile = Bottom)
                var isInLibraryMethod = londonBrowser.GetType().GetMethod("IsInLibrary",
                    PublicInstance);
                if (isInLibraryMethod != null)
                {
                    bool isInLibrary = (bool)isInLibraryMethod.Invoke(londonBrowser, new object[] { cardCDC });
                    if (isInLibrary) return BrowserZoneType.Bottom;
                }
            }
            catch (Exception ex)
            {
                Log.Warn("BrowserZoneNavigator", $"Error detecting London card zone: {ex.Message}");
            }

            return BrowserZoneType.None;
        }

        /// <summary>
        /// Activates a card from generic (Tab) navigation.
        /// Detects which zone the card is in and moves it to the other zone.
        /// Called by BrowserNavigator when user presses Enter during Tab navigation.
        /// </summary>
        public bool ActivateCardFromGenericNavigation(GameObject card)
        {
            if (card == null) return false;
            if (!_isActive) return false;

            var cardName = CardDetector.GetCardName(card) ?? Strings.NPE_UnknownCard;
            var cardZone = DetectCardZone(card);

            if (cardZone == BrowserZoneType.None)
            {
                Log.Warn("BrowserZoneNavigator", $"Could not detect zone for card: {cardName}");
                return false;
            }

            Log.Msg("BrowserZoneNavigator", $"Generic activation for {cardName}, detected zone: {cardZone}");

            // Temporarily set the current zone so activation methods work correctly
            var previousZone = _currentZone;
            _currentZone = cardZone;

            bool success = TryActivateCardViaDragSimulation(card, cardName);

            // Restore previous zone (or keep new zone if user wasn't in zone navigation)
            if (previousZone != BrowserZoneType.None)
            {
                _currentZone = previousZone;
            }

            if (success)
            {
                // Update our tracked lists immediately so a follow-up Tab + Enter on the
                // same card (the natural "deselect" gesture) sees the new zone instead of
                // the pre-move one and toggles it back. The delayed refresh below is kept
                // as the authoritative reconcile against the game's state.
                MoveCardBetweenZonesEagerly(card, cardZone);

                // Announce the move
                string newZoneName = cardZone == BrowserZoneType.Top
                    ? GetZoneName(BrowserZoneType.Bottom)
                    : GetZoneName(BrowserZoneType.Top);
                _announcer.Announce(Strings.MovedTo(cardName, newZoneName), AnnouncementPriority.Normal);

                // Refresh card lists
                MelonCoroutines.Start(RefreshAfterGenericActivation());
            }

            return success;
        }

        /// <summary>
        /// Refreshes card lists after generic activation.
        /// </summary>
        private IEnumerator RefreshAfterGenericActivation()
        {
            yield return new WaitForSeconds(0.2f);
            RefreshCardLists();
        }

        #endregion
    }
}
