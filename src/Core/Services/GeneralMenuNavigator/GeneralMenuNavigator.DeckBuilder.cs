using UnityEngine;
using MelonLoader;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Services.ElementGrouping;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using T = AccessibleArena.Core.Constants.GameTypeNames;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    public partial class GeneralMenuNavigator
    {
        // Deck builder card count announcement - when true, PerformRescan announces just the card count
        // instead of the full rescan announcement (set when adding/removing a card)
        private bool _announceDeckCountOnRescan;
        // Card count captured BEFORE activation (before game processes add/remove)
        // so we can detect actual changes in PerformRescan
        private string _deckCountBeforeActivation;

        // ReadOnly deck builder mode (starter/precon decks)
        private bool _isDeckBuilderReadOnly;

        // Deck legality at the last check; null = no baseline yet. Set silently when
        // entering the builder, compared after every add/remove so only TRANSITIONS
        // are announced ("Deck is now legal" / "Deck no longer legal: <reasons>")
        private bool? _deckWasLegal;

        // Suggest-lands feedback state. The game's land suggester rewrites the mana base
        // silently: when the toggle is turned on, and again after every deck edit while
        // it stays on; it also switches ITSELF off the moment the user edits a basic land
        // manually. Basic-land counts are snapshotted per rescan so the game-made changes
        // can be spoken as a diff.
        private Dictionary<string, uint> _lastBasicLandCounts;
        private bool? _autoLandsWasOn;
        private bool _autoLandsToggleJustPressed;

        // Set by FindDeckListCards when the main-deck holder was found and genuinely
        // holds zero tiles; drives the empty Deck List placeholder group (#120)
        private bool _deckListConfirmedEmpty;

        // Rename edit mode tracking: set when user activates the Rename action
        private bool _isInRenameMode;

        // Cached DeckManagerController reference for reading deck favorite state
        private MonoBehaviour _cachedDeckManagerController;

        // 2D sub-navigation state for DeckBuilderInfo group
        // Rows navigated with Up/Down, entries within rows navigated with Left/Right
        private List<(string label, List<string> entries)> _deckInfoRows;
        private int _deckInfoEntryIndex;

        // Group types to cycle between in the deck builder with Tab/Shift+Tab
        private static readonly ElementGroup[] DeckBuilderCycleGroups = new[]
        {
            ElementGroup.DeckBuilderCollection,  // Card pool (Collection)
            ElementGroup.DeckBuilderSideboard,   // Sideboard cards (draft/sealed)
            ElementGroup.DeckBuilderDeckList,    // Deck list cards (cards in your deck)
            ElementGroup.DeckBuilderInfo,        // Deck info (card count, mana curve, types, colors)
            ElementGroup.Filters,                // Filter controls
            ElementGroup.Content,                // Other deck builder controls
            ElementGroup.PlayBladeContent        // Play options
        };

        /// <summary>
        /// Buttons inside MainButtons that work without a deck selected (standalone).
        /// Everything else in MainButtons is deck-specific and will be hidden from navigation.
        /// </summary>
        private static readonly string[] StandaloneMainButtonNames = { "Import", "Sammlung", "Collection" };

        /// <summary>
        /// Structure to hold deck toolbar buttons for attached actions.
        /// </summary>
        private struct DeckToolbarButtons
        {
            public GameObject EditButton;       // EditDeck_MainButtonBlue
            public GameObject DeleteButton;     // Delete_MainButton_Round
            public GameObject ExportButton;     // Export_MainButton_Round
            public GameObject FavoriteButton;   // Favorite button
            public GameObject CloneButton;      // Clone button
            public GameObject DetailsButton;    // DeckDetails_MainButton_Round
            /// <summary>All deck-specific buttons to hide from top-level navigation.</summary>
            public HashSet<GameObject> AllDeckSpecificButtons;
        }

        /// <summary>
        /// Handle back navigation in the deck builder.
        ///
        /// Editing mode exits through MainButton (labeled "Fertig"/"Done"). The read-only view
        /// that precon decks open in — the Colour Challenge deck, starter decks — has no such
        /// button, because there is nothing to confirm on a deck you cannot change. Hunting for
        /// it there and then falling through to Home dropped the player out of the screen they
        /// had opened the deck from, so the read-only view exits through its own Back button.
        /// </summary>
        private bool HandleDeckBuilderBack()
        {
            if (_isDeckBuilderReadOnly)
            {
                Log.Nav(NavigatorId, $"Read-only deck builder, looking for its Back button");
            }
            else
            {
                Log.Nav(NavigatorId, $"Deck Builder detected, looking for Done button");

                // Find MainButton within DeckBuilderWidget (not the Home page's MainButton)
                // The deck builder's button is at: DeckBuilderWidget_Desktop_16x9/BottomRight/Buttons/MainButton
                var deckBuilderWidget = GameObject.Find("DeckBuilderWidget_Desktop_16x9");
                if (deckBuilderWidget != null)
                {
                    var mainButton = deckBuilderWidget.transform.Find("BottomRight/Buttons/MainButton");
                    if (mainButton != null && mainButton.gameObject.activeInHierarchy)
                    {
                        Log.Nav(NavigatorId, $"Found deck builder Done button: {mainButton.name}");
                        _announcer.Announce(Models.Strings.ExitingDeckBuilder, Models.AnnouncementPriority.High);
                        UIActivator.Activate(mainButton.gameObject);
                        TriggerRescan();
                        return true;
                    }
                    Log.Nav(NavigatorId, $"DeckBuilderWidget found but MainButton not at expected path");
                }
                else
                {
                    Log.Nav(NavigatorId, $"DeckBuilderWidget_Desktop_16x9 not found");
                }
            }

            // Read-only view, or an editing layout we no longer recognise: leave through the
            // screen's own Back button, which returns to wherever the deck was opened from.
            // Scoped to the deck builder panel so it cannot pick up a button from another screen.
            var backButton = FindDismissButtonInPanel(_activeControllerGameObject);
            if (backButton != null)
            {
                Log.Nav(NavigatorId, $"Found deck builder Back button: {backButton.name}");
                _announcer.AnnounceVerbose(Models.Strings.NavigatingBack, Models.AnnouncementPriority.High);
                UIActivator.Activate(backButton);
                TriggerRescan();
                return true;
            }

            // Last resort: no exit button at all, so at least land somewhere predictable.
            Log.Nav(NavigatorId, $"No deck builder exit button found, navigating to Home");
            return NavigateToHome();
        }

        /// <summary>
        /// Trim the read-only deck view down to what is actually usable there.
        ///
        /// Two things in it are already covered by keys that work everywhere: its Back button,
        /// which Backspace now activates, and the play-blade controls ("Spieloptionen") that
        /// belong to the screen the deck was opened from and do nothing while the deck is shown.
        /// Listing either one makes the user arrow past a control that duplicates a key or leads
        /// nowhere, so both are dropped before grouping.
        ///
        /// Editable deck building is untouched — there the same controls are real targets.
        /// </summary>
        private void FilterReadOnlyDeckBuilderElements()
        {
            var backButton = FindDismissButtonInPanel(_activeControllerGameObject);
            int removed = 0;

            for (int i = _elements.Count - 1; i >= 0; i--)
            {
                var obj = _elements[i].GameObject;
                if (obj == null) continue;

                if (!IsSameOrRelated(obj, backButton) &&
                    _groupAssigner.DetermineGroup(obj) != ElementGroup.PlayBladeContent)
                    continue;

                _elements.RemoveAt(i);
                removed++;
            }

            if (removed > 0)
                Log.Nav(NavigatorId, $"Read-only deck view: hid {removed} element(s) already covered by global keys");
        }

        /// <summary>
        /// True when the two objects are the same, or one sits inside the other. The discovered
        /// element is often a hitbox child of the button the back-button search returns.
        /// </summary>
        private static bool IsSameOrRelated(GameObject obj, GameObject other)
        {
            if (obj == null || other == null) return false;
            if (obj == other) return true;
            return obj.transform.IsChildOf(other.transform) || other.transform.IsChildOf(obj.transform);
        }

        /// <summary>
        /// Find the DeckView_Base parent for a deck entry element.
        /// Used to group UI and TextBox elements that belong to the same deck.
        /// </summary>
        private Transform FindDeckViewParent(Transform element)
        {
            Transform current = element;
            int maxLevels = 5;

            while (current != null && maxLevels > 0)
            {
                // Only match DeckView_Base - NOT Blade_ListItem (those are play mode options, not decks)
                if (current.name.Contains("DeckView_Base"))
                {
                    return current;
                }
                current = current.parent;
                maxLevels--;
            }

            return null;
        }

        /// <summary>
        /// Find the deck toolbar buttons in the DeckManager screen.
        /// Collects all deck-specific buttons (for attached actions + filtering from navigation)
        /// and whitelists standalone buttons like Import and Sammlung.
        /// </summary>
        private DeckToolbarButtons FindDeckToolbarButtons()
        {
            var result = new DeckToolbarButtons();
            result.AllDeckSpecificButtons = new HashSet<GameObject>();

            // Find MainButtons container in DeckManager
            var mainButtonsContainer = GameObject.FindObjectsOfType<Transform>()
                .FirstOrDefault(t => t.name == "MainButtons" &&
                                    t.parent != null &&
                                    t.parent.name == "SafeArea" &&
                                    t.gameObject.activeInHierarchy);

            if (mainButtonsContainer == null)
            {
                Log.Msg("{NavigatorId}", $"DeckManager MainButtons container not found");
                return result;
            }

            // Categorize each button: standalone (keep) vs deck-specific (hide + use as actions)
            foreach (Transform child in mainButtonsContainer)
            {
                if (!child.gameObject.activeInHierarchy) continue;

                // Check if this is a standalone button (works without a deck selected)
                bool isStandalone = StandaloneMainButtonNames.Any(s =>
                    child.name.IndexOf(s, System.StringComparison.OrdinalIgnoreCase) >= 0);

                if (isStandalone)
                    continue; // Keep in navigation

                // Deck-specific button - collect for filtering and actions
                result.AllDeckSpecificButtons.Add(child.gameObject);

                if (child.name.Contains("Delete"))
                    result.DeleteButton = child.gameObject;
                else if (child.name.Contains("EditDeck"))
                    result.EditButton = child.gameObject;
                else if (child.name.Contains("Export"))
                    result.ExportButton = child.gameObject;
                else if (child.name.Contains("Favorite"))
                    result.FavoriteButton = child.gameObject;
                else if (child.name.Contains("Clone"))
                    result.CloneButton = child.gameObject;
                else if (child.name.Contains("DeckDetails"))
                    result.DetailsButton = child.gameObject;
            }

            if (result.AllDeckSpecificButtons.Count > 0)
                Log.Msg("{NavigatorId}", $"DeckManager: {result.AllDeckSpecificButtons.Count} deck-specific buttons hidden from navigation");

            return result;
        }

        /// <summary>
        /// Build attached actions list for a deck element.
        /// </summary>
        private List<AttachedAction> BuildDeckAttachedActions(DeckToolbarButtons toolbarButtons, GameObject renameButton)
        {
            var actions = new List<AttachedAction>();

            // Rename (TextBox button on the deck) — no game loc key, use our lang file
            if (renameButton != null)
                actions.Add(new AttachedAction { Id = "Rename", Label = Models.Strings.DeckActionRename, TargetButton = renameButton });

            // Edit (open deck builder) — game reads button text via SetText with loc key
            if (toolbarButtons.EditButton != null)
                actions.Add(new AttachedAction { Id = "Edit", Label = ResolveDeckActionLabel("MainNav/DeckManager/DeckManager_Top_Edit", toolbarButtons.EditButton, "Edit"), TargetButton = toolbarButtons.EditButton });

            // Deck Details — no game loc key, use our lang file
            if (toolbarButtons.DetailsButton != null)
                actions.Add(new AttachedAction { Id = "Details", Label = Models.Strings.DeckActionDetails, TargetButton = toolbarButtons.DetailsButton });

            // Favorite
            if (toolbarButtons.FavoriteButton != null)
                actions.Add(new AttachedAction { Id = "Favorite", Label = ResolveDeckActionLabel("MainNav/DeckManager/DeckManager_Top_Favorite", toolbarButtons.FavoriteButton, "Favorite"), TargetButton = toolbarButtons.FavoriteButton });

            // Clone
            if (toolbarButtons.CloneButton != null)
                actions.Add(new AttachedAction { Id = "Clone", Label = ResolveDeckActionLabel("MainNav/DeckManager/DeckManager_Top_Clone", toolbarButtons.CloneButton, "Clone"), TargetButton = toolbarButtons.CloneButton });

            // Export
            if (toolbarButtons.ExportButton != null)
                actions.Add(new AttachedAction { Id = "Export", Label = ResolveDeckActionLabel("MainNav/DeckManager/DeckManager_Top_Export", toolbarButtons.ExportButton, "Export"), TargetButton = toolbarButtons.ExportButton });

            // Delete (last, as it's destructive)
            if (toolbarButtons.DeleteButton != null)
                actions.Add(new AttachedAction { Id = "Delete", Label = ResolveDeckActionLabel("MainNav/DeckManager/DeckManager_Top_Delete", toolbarButtons.DeleteButton, "Delete"), TargetButton = toolbarButtons.DeleteButton });

            return actions;
        }

        /// <summary>
        /// Resolve a deck action label: try game loc key first, then read button text, then English fallback.
        /// </summary>
        private static string ResolveDeckActionLabel(string locKey, GameObject button, string fallback)
        {
            // Try game's localization system
            string resolved = UITextExtractor.ResolveLocKey(locKey);
            if (!string.IsNullOrEmpty(resolved))
                return resolved;

            // Try reading text already set on the button (game may have called SetText)
            if (button != null)
            {
                var tmp = button.GetComponentInChildren<TMPro.TMP_Text>();
                if (tmp != null)
                {
                    string text = tmp.text?.Trim();
                    if (!string.IsNullOrEmpty(text))
                        return text;
                }
            }

            return fallback;
        }

        /// <summary>
        /// Handle Rename and Favorite specially.
        /// Rename: enter edit mode directly on the embedded TMP_InputField instead of clicking TextBox,
        ///   to avoid anti-autofocus code immediately deactivating the field.
        /// Favorite: read current IsFavorite state before activating, then announce the new state.
        /// </summary>
        protected override bool HandleAttachedAction(AttachedAction action)
        {
            string id = action.Id ?? action.Label;

            if (id == "Rename" && action.TargetButton != null)
            {
                var inputField = action.TargetButton.GetComponentInChildren<TMPro.TMP_InputField>(true);
                if (inputField != null)
                {
                    string currentName = inputField.text;
                    Log.Msg("{NavigatorId}", $"Rename: entering edit mode on {inputField.gameObject.name}, current name: '{currentName}'");
                    _isInRenameMode = true;
                    EnterInputFieldEditModeDirectly(inputField.gameObject,
                        Models.Strings.DeckRenaming(currentName));
                    return true;
                }
            }

            if (id == "Favorite" && action.TargetButton != null)
            {
                bool? isFavorited = TryGetDeckFavoriteState();
                UIActivator.Activate(action.TargetButton);
                string announcement = isFavorited.HasValue
                    ? (isFavorited.Value ? Models.Strings.DeckFavoriteRemoved : Models.Strings.DeckFavoriteAdded)
                    : Models.Strings.ActivatedBare;
                _announcer.Announce(announcement, AnnouncementPriority.Normal);
                return true;
            }

            if (id == "Clone" && action.TargetButton != null)
            {
                UIActivator.Activate(action.TargetButton);
                _announcer.Announce(Models.Strings.DeckCloned, AnnouncementPriority.Normal);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Intercept Enter during rename edit mode to announce the new deck name.
        /// The key is NOT consumed so the game's TMP_InputField still submits the rename.
        /// </summary>
        protected override void HandleInputFieldNavigation()
        {
            if (_isInRenameMode)
            {
                if (KeyInput.GetKeyDown(KeyCode.Return) || KeyInput.GetKeyDown(KeyCode.KeypadEnter))
                {
                    string newName = GetEditingFieldText()?.Trim() ?? "";
                    _isInRenameMode = false;
                    if (!string.IsNullOrEmpty(newName))
                        _announcer.Announce(Models.Strings.DeckRenamed(newName), AnnouncementPriority.Normal);
                    // Deactivate the field — this fires onEndEdit so the game saves the rename.
                    // We return early so the Enter key is not passed to the now-deactivated field.
                    ForceExitFieldEditMode();
                    return;
                }
                else if (KeyInput.GetKeyDown(KeyCode.Escape))
                {
                    _isInRenameMode = false;
                    // Let base handle Escape (exits edit mode, announces cancelled)
                }
            }
            base.HandleInputFieldNavigation();
        }

        /// <summary>
        /// Read IsFavorite from the selected deck in DeckManagerController via reflection.
        /// Returns null if the state cannot be determined.
        /// </summary>
        private bool? TryGetDeckFavoriteState()
        {
            // Re-use cached reference if still valid
            if (_cachedDeckManagerController == null || !_cachedDeckManagerController)
            {
                _cachedDeckManagerController = null;
                foreach (var mb in GameObject.FindObjectsOfType<MonoBehaviour>())
                {
                    if (mb != null && mb.GetType().Name == "DeckManagerController")
                    {
                        _cachedDeckManagerController = mb;
                        break;
                    }
                }
            }

            if (_cachedDeckManagerController == null) return null;

            try
            {
                var selectedDeckField = _cachedDeckManagerController.GetType()
                    .GetField("_selectedDeck", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var selectedDeck = selectedDeckField?.GetValue(_cachedDeckManagerController);
                if (selectedDeck == null) return null;

                var summaryProp = selectedDeck.GetType()
                    .GetProperty("Summary", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                var summary = summaryProp?.GetValue(selectedDeck);
                if (summary == null) return null;

                var isFavProp = summary.GetType()
                    .GetProperty("IsFavorite", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                if (isFavProp == null) return null;

                return (bool)isFavProp.GetValue(summary);
            }
            catch
            {
                return null;
            }
        }

        // Card elements of the current NPE reward screen
        private readonly HashSet<GameObject> _npeRewardCards = new HashSet<GameObject>();

        /// <summary>
        /// Auto-focus the unlocked card on NPE reward screens for better UX.
        /// The card should be the first thing focused so users can read its info.
        /// </summary>
        private void AutoFocusUnlockedCard()
        {
            // Only on NPE rewards screen
            if (!_screenDetector.IsNPERewardsScreenActive())
                return;

            // Find unlocked card elements (added by FindNPERewardCards)
            for (int i = 0; i < _elements.Count; i++)
            {
                if (_elements[i].GameObject != null && _npeRewardCards.Contains(_elements[i].GameObject))
                {
                    // Move this element to the front
                    if (i > 0)
                    {
                        var cardElement = _elements[i];
                        _elements.RemoveAt(i);
                        _elements.Insert(0, cardElement);
                        Log.Nav(NavigatorId, $"Moved unlocked card to first position: {cardElement.Label}");
                    }
                    _currentIndex = 0;
                    break;
                }
            }
        }

        /// <summary>
        /// Captures deck card count before a collection card click.
        /// Called before UIActivator.Activate so the count reflects pre-click state.
        /// </summary>
        protected override void OnDeckBuilderCardCountCapture()
        {
            if (_activeContentController == T.WrapperDeckBuilder)
            {
                _deckCountBeforeActivation = GetDeckCountForAnnouncement();
            }
        }

        /// <summary>
        /// The card count reported after an add or remove.
        /// While the blade shows the sideboard, DeckMainTitlePanel keeps rendering the
        /// unchanged main-deck total (the game only hides its button, not the panel), so
        /// reading it would report "no change" for every sideboard edit and the
        /// announcement would never fire. Report the sideboard's own total there instead.
        /// </summary>
        internal static string GetDeckCountForAnnouncement()
        {
            if (DeckCardProvider.IsListViewSideboarding())
                return Strings.DeckBuilderSideboardCount(DeckCardProvider.GetSideboardTotalCount());

            return DeckInfoProvider.GetCardCountText();
        }

        /// <summary>
        /// Called after a deck builder card is activated (collection or deck list).
        /// Triggers rescan to update the deck/collection display.
        /// </summary>
        protected override void OnDeckBuilderCardActivated()
        {
            if (_activeContentController == T.WrapperDeckBuilder)
            {
                Log.Nav(NavigatorId, $"Deck builder card activated - scheduling rescan to update lists");
                // _deckCountBeforeActivation already captured by OnDeckBuilderCardCountCapture
                _announceDeckCountOnRescan = true;
                TriggerRescan();

                // Invalidate cached card info so Owned/InDeck/Quantity updates on next arrow press
                AccessibleArenaMod.Instance?.CardNavigator?.InvalidateBlocks();
            }
        }

        /// <summary>
        /// Find NPE (New Player Experience) reward cards that are displayed on screen.
        /// These cards aren't buttons but should be navigable for accessibility.
        /// </summary>
        private void FindNPERewardCards(HashSet<GameObject> addedObjects)
        {
            // Note: Settings check removed - SettingsMenuNavigator takes priority when settings is open

            // Check if we're on the NPE rewards screen
            if (!_screenDetector.IsNPERewardsScreenActive())
                return;

            Log.Nav(NavigatorId, $"NPE Rewards screen detected, searching for reward cards...");

            // Debug: Log the RewardsCONTAINER specifically (where the actual cards are)
            var npeContainer = GameObject.Find("NPE-Rewards_Container");
            if (npeContainer != null)
            {
                var activeContainer = npeContainer.transform.Find("ActiveContainer");
                if (activeContainer != null)
                {
                    var rewardsContainer = activeContainer.Find("RewardsCONTAINER");
                    if (rewardsContainer != null)
                    {
                        Log.Nav(NavigatorId, $"RewardsCONTAINER hierarchy (depth 6):");
                        if (Log.LogNavigation) LogHierarchy(rewardsContainer, "  ", 6);
                    }
                    else
                    {
                        Log.Nav(NavigatorId, $"ActiveContainer hierarchy (depth 5):");
                        if (Log.LogNavigation) LogHierarchy(activeContainer, "  ", 5);
                    }
                }
            }

            // Find NPE reward cards - ONLY inside NPE-Rewards_Container, not deck boxes
            var cardPrefabs = new List<GameObject>();

            if (npeContainer != null)
            {
                // Search within NPE-Rewards_Container only
                foreach (var transform in npeContainer.GetComponentsInChildren<Transform>(false))
                {
                    if (transform == null || !transform.gameObject.activeInHierarchy)
                        continue;

                    string name = transform.name;
                    string path = GetFullPath(transform);

                    // Skip deck box cards (background elements)
                    if (path.Contains("DeckBox") || path.Contains("Deckbox") || path.Contains("RewardChest"))
                        continue;

                    // NPE reward cards - try multiple patterns
                    if (name.Contains("NPERewardPrefab_IndividualCard") ||
                        name.Contains("CardReward") ||
                        name.Contains("CardAnchor") ||
                        name.Contains("RewardCard") ||
                        name.Contains(T.MetaCardView) ||
                        name.Contains("CDC"))
                    {
                        Log.Nav(NavigatorId, $"Found potential NPE card element: {name} at {path}");
                        if (!addedObjects.Contains(transform.gameObject))
                        {
                            cardPrefabs.Add(transform.gameObject);
                        }
                    }
                }
            }

            if (cardPrefabs.Count == 0)
            {
                Log.Nav(NavigatorId, $"No NPE reward cards found in NPE-Rewards_Container");
                return;
            }

            // Sort cards by X position (left to right)
            cardPrefabs = cardPrefabs.OrderBy(c => c.transform.position.x).ToList();

            Log.Nav(NavigatorId, $"Found {cardPrefabs.Count} NPE reward card(s)");

            int cardNum = 1;
            _npeRewardCards.Clear();
            foreach (var cardPrefab in cardPrefabs)
            {
                // Find the CardAnchor child which holds the actual card visuals
                var cardAnchor = cardPrefab.transform.Find("CardAnchor");
                GameObject cardObj = cardAnchor?.gameObject ?? cardPrefab;

                // Extract card info using CardDetector
                var cardInfo = CardDetector.ExtractCardInfo(cardPrefab);
                string cardName = cardInfo.IsValid ? cardInfo.Name : Models.Strings.NPE_UnknownCard;

                // Build label with card number if multiple cards
                string label = cardPrefabs.Count > 1
                    ? Models.Strings.NPE_UnlockedCardNumber(cardNum, cardName)
                    : $"{Models.Strings.ScreenCardUnlocked}: {cardName}";

                // Add type line if available
                if (!string.IsNullOrEmpty(cardInfo.TypeLine))
                {
                    label += $", {cardInfo.TypeLine}";
                }

                Log.Nav(NavigatorId, $"Adding NPE reward card: {label}");

                // Add as navigable element (even though it's not a button)
                // Using the card prefab so arrow up/down can read card info blocks
                AddElement(cardObj, label);
                _npeRewardCards.Add(cardObj);
                addedObjects.Add(cardPrefab);
                cardNum++;
            }

            // Add the NullClaimButton as "Take reward" button
            // This button has a CustomButton that dismisses the reward screen when clicked
            // NOTE: The button name starts with "Null" which is normally filtered out,
            // so we explicitly add it here to make NPE rewards accessible
            // Search within entire npeContainer hierarchy (more robust than Transform.Find)
            if (npeContainer != null)
            {
                Transform claimButton = null;
                foreach (var transform in npeContainer.GetComponentsInChildren<Transform>(false))
                {
                    if (transform != null && transform.name == "NullClaimButton" && transform.gameObject.activeInHierarchy)
                    {
                        claimButton = transform;
                        break;
                    }
                }

                if (claimButton != null && !addedObjects.Contains(claimButton.gameObject))
                {
                    Log.Nav(NavigatorId, $"Adding NullClaimButton as 'Take reward' button (path: {GetFullPath(claimButton)})");
                    AddElement(claimButton.gameObject, ButtonLabel(Models.Strings.GameClaim));
                    addedObjects.Add(claimButton.gameObject);
                }
                else if (claimButton == null)
                {
                    Log.Nav(NavigatorId, $"NullClaimButton not found in NPE-Rewards_Container hierarchy");
                }
                else
                {
                    Log.Nav(NavigatorId, $"NullClaimButton already in addedObjects (ID:{claimButton.gameObject.GetInstanceID()})");
                }
            }
            else
            {
                Log.Nav(NavigatorId, $"NPE-Rewards_Container not found for NullClaimButton lookup");
            }
        }

        /// <summary>
        /// Find collection cards in the deck builder's PoolHolder canvas.
        /// Uses CardPoolAccessor to get only the current page's cards directly from the game's
        /// CardPoolHolder API, instead of scanning the entire hierarchy.
        /// </summary>
        private void FindPoolHolderCards(HashSet<GameObject> addedObjects)
        {
            // Only active in deck builder
            if (_activeContentController != T.WrapperDeckBuilder)
                return;

            Log.Nav(NavigatorId, $"Deck Builder detected, searching for collection cards via CardPoolAccessor...");

            // Try direct API access via CardPoolAccessor
            var poolHolder = CardPoolAccessor.FindCardPoolHolder();
            if (poolHolder == null)
            {
                Log.Nav(NavigatorId, $"CardPoolHolder not found, falling back to hierarchy scan");
                FindPoolHolderCardsFallback(addedObjects);
                return;
            }

            // Get only the current page's cards
            var cardObjects = CardPoolAccessor.GetCurrentPageCards();
            if (cardObjects == null || cardObjects.Count == 0)
            {
                Log.Nav(NavigatorId, $"No cards on current page");
                return;
            }

            int pageIndex = CardPoolAccessor.GetCurrentPageIndex();
            int pageCount = CardPoolAccessor.GetPageCount();
            Log.Nav(NavigatorId, $"Page {pageIndex + 1} of {pageCount}: {cardObjects.Count} card view(s)");

            int cardNum = 1;
            int skippedCount = 0;
            foreach (var cardObj in cardObjects)
            {
                if (cardObj == null || addedObjects.Contains(cardObj)) continue;

                // Extract card info using CardDetector
                var cardInfo = CardDetector.ExtractCardInfo(cardObj);

                // Skip unloaded/placeholder cards (GrpId = 0, typically named "CDC #0")
                if (!cardInfo.IsValid)
                {
                    skippedCount++;
                    continue;
                }

                // Collection style: "CardName, Style?, TypeLine, ManaCost".
                // Style suffix policy:
                //   - Solo / Stacked tiles (normal browsing): only announce style when there's
                //     an explicit skin variant (Showcase, Borderless, …). Otherwise stay silent
                //     so we don't say "M21 247" on every default-art card.
                //   - Expanded variant tiles (Ctrl+Enter fan-out active): always announce the
                //     full Style — that's the only way to tell sibling variants apart by ear,
                //     and cardInfo.Style is guaranteed populated for pool tiles
                //     (DeckCosmeticsReader.GetStyleNameForTile falls back to set+collector).
                string label = cardInfo.Name;
                string styleSuffix = cardInfo.IsExpandedVariant
                    ? cardInfo.Style
                    : DeckCosmeticsReader.GetTileStyleName(cardObj);
                if (!string.IsNullOrEmpty(styleSuffix))
                {
                    label += $", {styleSuffix}";
                }

                if (!string.IsNullOrEmpty(cardInfo.TypeLine))
                {
                    label += $", {cardInfo.TypeLine}";
                }

                if (!string.IsNullOrEmpty(cardInfo.ManaCost))
                {
                    label += $", {cardInfo.ManaCost}";
                }

                addedObjects.Add(cardObj);
                AddElement(cardObj, label);
                cardNum++;
            }

            if (skippedCount > 0)
            {
                Log.Nav(NavigatorId, $"Skipped {skippedCount} placeholder cards");
            }
        }

        /// <summary>
        /// Fallback: scan PoolHolder hierarchy for collection cards.
        /// Used when CardPoolAccessor cannot find the CardPoolHolder component.
        /// </summary>
        private void FindPoolHolderCardsFallback(HashSet<GameObject> addedObjects)
        {
            var poolHolderObj = GameObject.Find("PoolHolder");
            if (poolHolderObj == null)
            {
                Log.Nav(NavigatorId, $"PoolHolder not found");
                return;
            }

            var cardViews = new List<(GameObject obj, float sortOrder)>();

            foreach (var mb in poolHolderObj.GetComponentsInChildren<MonoBehaviour>(false))
            {
                if (mb == null || !mb.gameObject.activeInHierarchy) continue;

                string typeName = mb.GetType().Name;
                if (typeName == T.PagesMetaCardView || typeName == T.MetaCardView)
                {
                    var cardObj = mb.gameObject;
                    if (!addedObjects.Contains(cardObj))
                    {
                        float sortOrder = cardObj.transform.position.x + (-cardObj.transform.position.y * 1000);
                        cardViews.Add((cardObj, sortOrder));
                        addedObjects.Add(cardObj);
                    }
                }
            }

            if (cardViews.Count == 0)
            {
                Log.Nav(NavigatorId, $"No collection cards found in PoolHolder (fallback)");
                return;
            }

            cardViews = cardViews.OrderBy(c => c.sortOrder).ToList();
            Log.Nav(NavigatorId, $"Found {cardViews.Count} collection card(s) in PoolHolder (fallback)");

            foreach (var (cardObj, _) in cardViews)
            {
                var cardInfo = CardDetector.ExtractCardInfo(cardObj);
                if (!cardInfo.IsValid) continue;

                // Same style-suffix policy as the primary path — see comment above.
                string label = cardInfo.Name;
                string styleSuffix = cardInfo.IsExpandedVariant
                    ? cardInfo.Style
                    : DeckCosmeticsReader.GetTileStyleName(cardObj);
                if (!string.IsNullOrEmpty(styleSuffix))
                    label += $", {styleSuffix}";
                if (!string.IsNullOrEmpty(cardInfo.TypeLine))
                    label += $", {cardInfo.TypeLine}";
                if (!string.IsNullOrEmpty(cardInfo.ManaCost))
                    label += $", {cardInfo.ManaCost}";

                AddElement(cardObj, label);
            }
        }

        /// <summary>
        /// Find commander/companion cards in Brawl deck builder (ListCommanderHolder).
        /// These are the commander and companion cards shown in PinnedCards above the deck list.
        /// </summary>
        private void FindCommanderCards(HashSet<GameObject> addedObjects)
        {
            Log.Msg("{NavigatorId}", $"FindCommanderCards: activeCC={_activeContentController}");

            // Only active in deck builder
            if (_activeContentController != T.WrapperDeckBuilder)
                return;

            var commanderCards = DeckCardProvider.GetCommanderCards();
            Log.Msg("{NavigatorId}", $"FindCommanderCards: {commanderCards.Count} commander card(s)");
            if (commanderCards.Count == 0)
                return;

            foreach (var cmdCard in commanderCards)
            {
                if (!cmdCard.IsValid) continue;

                // Use TileButton as the navigable element (same as regular deck list cards)
                var tileBtn = cmdCard.TileButton;
                Log.Msg("{NavigatorId}", $"FindCommanderCards: TileBtn={tileBtn?.name}, inAddedObjects={addedObjects.Contains(tileBtn)}");
                if (tileBtn == null || addedObjects.Contains(tileBtn))
                    continue;

                // Get card name from GrpId
                string cardName = CardModelProvider.GetNameFromGrpId(cmdCard.GrpId);
                if (string.IsNullOrEmpty(cardName))
                    cardName = $"Card #{cmdCard.GrpId}";

                // Build label with commander/companion prefix
                string prefix = cmdCard.IsCompanion
                    ? Models.Strings.DeckBuilderCompanion
                    : Models.Strings.DeckBuilderCommander;
                string label = $"{prefix}: {cardName}";

                Log.Nav(NavigatorId, $"Adding commander card: {label}");

                AddElement(tileBtn, label);
                addedObjects.Add(tileBtn);

                // Mark TagButton and other siblings for exclusion from generic scan
                if (cmdCard.TagButton != null)
                    addedObjects.Add(cmdCard.TagButton);
                if (cmdCard.CardGameObject != null)
                    addedObjects.Add(cmdCard.CardGameObject);
            }
        }

        private void FindDeckListCards(HashSet<GameObject> addedObjects)
        {
            _deckListConfirmedEmpty = false;

            // Only active in deck builder
            if (_activeContentController != T.WrapperDeckBuilder)
                return;

            Log.Nav(NavigatorId, $"Deck Builder detected, searching for deck list cards...");

            // Get deck list cards from CardModelProvider
            var deckCards = DeckCardProvider.GetDeckListCards();
            if (deckCards.Count == 0)
            {
                var lookup = DeckCardProvider.LastDeckListLookup;
                switch (lookup)
                {
                    case DeckCardProvider.DeckListLookup.Empty:
                        // Deck exists but has no cards - show it as empty instead of
                        // letting the group vanish (read-only decks fall through to
                        // FindReadOnlyDeckCards and clear this via _isDeckBuilderReadOnly)
                        _deckListConfirmedEmpty = true;
                        Log.Nav(NavigatorId, $"Deck list holder found but empty (0 tiles)");
                        break;
                    case DeckCardProvider.DeckListLookup.Sideboarding:
                        Log.Nav(NavigatorId, $"Deck list hidden (sideboard blade active)");
                        break;
                    default:
                        // HolderNotFound/ComponentMissing may still be a legitimate
                        // read-only deck (column view without a main-deck holder);
                        // FindReadOnlyDeckCards escalates to a warning if that also fails
                        Log.Nav(NavigatorId, $"No deck list cards found (lookup: {lookup})");
                        break;
                }
                return;
            }

            Log.Nav(NavigatorId, $"Found {deckCards.Count} deck list card(s)");

            // The game marks illegal deck cards only by a tint (identical to the unowned
            // tint) — say WHY the card does not fit instead (banned, not format-legal,
            // restricted, outside commander color identity)
            var legalityChecker = DeckLegalityProvider.CreateCardChecker();

            int cardNum = 1;
            foreach (var deckCard in deckCards)
            {
                if (!deckCard.IsValid) continue;

                // Use the TileButton (card name button) as the navigable element
                var cardObj = deckCard.TileButton;
                if (cardObj == null || addedObjects.Contains(cardObj))
                    continue;

                // Get card name from GrpId
                string cardName = CardModelProvider.GetNameFromGrpId(deckCard.GrpId);
                if (string.IsNullOrEmpty(cardName))
                    cardName = $"Card #{deckCard.GrpId}";

                // Build label with quantity and card name
                string label = $"{deckCard.Quantity}x {cardName}";

                // Append non-default style so the user can tell skinned copies apart from defaults.
                string style = DeckCosmeticsReader.GetTileStyleName(deckCard.ViewGameObject);
                if (!string.IsNullOrEmpty(style))
                    label += $", {style}";

                string legality = legalityChecker?.GetReason(deckCard.GrpId);
                if (!string.IsNullOrEmpty(legality))
                    label += $", {legality}";

                Log.Nav(NavigatorId, $"Adding deck list card {cardNum}: {label}");

                // Add as navigable element
                AddElement(cardObj, label);
                addedObjects.Add(cardObj);
                cardNum++;
            }
        }

        /// <summary>
        /// Find sideboard cards.
        /// Constructed: the SideboardListCardHolder that replaces the main deck list while the
        /// "Sideboard" toggle is on. Draft/sealed: non-MainDeck holders in MetaCardHolders_Container.
        /// </summary>
        private void FindSideboardCards(HashSet<GameObject> addedObjects)
        {
            // Only active in deck builder
            if (_activeContentController != T.WrapperDeckBuilder)
                return;

            var sideboardCards = DeckCardProvider.GetSideboardCards();

            // Put the count on the sideboard title panel so an empty sideboard is still
            // announced - otherwise the toggle produces no navigable feedback at all.
            AnnotateSideboardTitlePanel(DeckCardProvider.GetSideboardTotalCount());

            if (sideboardCards.Count == 0)
                return;

            Log.Nav(NavigatorId, $"Found {sideboardCards.Count} sideboard card(s)");

            // Same per-card legality reasons as the main deck list
            var legalityChecker = DeckLegalityProvider.CreateCardChecker();

            int cardNum = 1;
            foreach (var sideCard in sideboardCards)
            {
                if (!sideCard.IsValid) continue;

                var cardObj = sideCard.TileButton;
                if (cardObj == null || addedObjects.Contains(cardObj))
                    continue;

                string cardName = CardModelProvider.GetNameFromGrpId(sideCard.GrpId);
                if (string.IsNullOrEmpty(cardName))
                    cardName = $"Card #{sideCard.GrpId}";

                string label = $"{sideCard.Quantity}x {cardName}";

                string style = DeckCosmeticsReader.GetTileStyleName(sideCard.ViewGameObject);
                if (!string.IsNullOrEmpty(style))
                    label += $", {style}";

                string legality = legalityChecker?.GetReason(sideCard.GrpId);
                if (!string.IsNullOrEmpty(legality))
                    label += $", {legality}";

                Log.Nav(NavigatorId, $"Adding sideboard card {cardNum}: {label}");

                AddElement(cardObj, label);
                addedObjects.Add(cardObj);
                cardNum++;
            }
        }

        /// <summary>
        /// Rewrites the sideboard title panel's label to include the card count.
        /// The panel is only active while the list blade shows the sideboard, so its
        /// presence in the element list doubles as the "sideboarding is on" cue.
        /// </summary>
        private void AnnotateSideboardTitlePanel(int cardCount)
        {
            for (int i = 0; i < _elements.Count; i++)
            {
                var go = _elements[i].GameObject;
                if (go == null) continue;

                bool isTitlePanel = false;
                foreach (var mb in go.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.GetType().Name == T.DeckSideboardTitlePanel)
                    {
                        isTitlePanel = true;
                        break;
                    }
                }

                if (!isTitlePanel)
                    continue;

                var element = _elements[i];
                element.Label = Strings.DeckBuilderSideboardCount(cardCount);
                _elements[i] = element;
                Log.Nav(NavigatorId, $"Sideboard title panel labelled: {element.Label}");
                return;
            }
        }

        /// <summary>
        /// Find cards in read-only deck builder (StaticColumnMetaCardView in column view).
        /// Only runs when the normal deck list is empty (no MainDeck_MetaCardHolder with list view).
        /// </summary>
        private void FindReadOnlyDeckCards(HashSet<GameObject> addedObjects)
        {
            // Only active in deck builder
            if (_activeContentController != T.WrapperDeckBuilder)
                return;

            // Reset flag each scan - will be re-set if read-only cards found
            _isDeckBuilderReadOnly = false;

            // Only try if the normal deck list didn't find cards
            var normalDeckCards = DeckCardProvider.GetDeckListCards();
            if (normalDeckCards.Count > 0)
                return;

            Log.Nav(NavigatorId, $"Normal deck list empty, checking for read-only column view...");

            var readOnlyCards = DeckCardProvider.GetReadOnlyDeckCards();
            if (readOnlyCards.Count == 0)
            {
                // Neither an editable deck list nor read-only columns. Harmless for an
                // empty editable deck (the placeholder group covers it), but a failed
                // holder lookup on top of this means the game renamed or reworked the
                // deck list - keep that loud so it never reads as an empty deck (#120)
                var lookup = DeckCardProvider.LastDeckListLookup;
                if (lookup == DeckCardProvider.DeckListLookup.HolderNotFound
                    || lookup == DeckCardProvider.DeckListLookup.ComponentMissing)
                    Log.Warn(NavigatorId, $"Deck list unavailable: {lookup} and no read-only columns - possible game rename");
                else
                    Log.Nav(NavigatorId, $"No read-only deck cards found");
                return;
            }

            _isDeckBuilderReadOnly = true;
            Log.Nav(NavigatorId, $"Found {readOnlyCards.Count} read-only deck card(s)");

            int cardNum = 1;
            foreach (var deckCard in readOnlyCards)
            {
                if (!deckCard.IsValid) continue;

                var cardObj = deckCard.CardGameObject;
                if (cardObj == null || addedObjects.Contains(cardObj))
                    continue;

                // Get card name from GrpId
                string cardName = CardModelProvider.GetNameFromGrpId(deckCard.GrpId);
                if (string.IsNullOrEmpty(cardName))
                    cardName = $"Card #{deckCard.GrpId}";

                // Build label with quantity and card name
                string label = $"{deckCard.Quantity}x {cardName}";

                Log.Nav(NavigatorId, $"Adding read-only deck card {cardNum}: {label}");

                AddElement(cardObj, label);
                addedObjects.Add(cardObj);
                cardNum++;
            }
        }

        /// <summary>
        /// Injects a virtual DeckBuilderInfo group into the grouped navigator.
        /// Contains informational elements (card count, mana curve, etc.) read from game UI.
        /// </summary>
        private void InjectDeckInfoGroup()
        {
            if (!_groupedNavigationEnabled || !_groupedNavigator.IsActive)
                return;

            var infoItems = DeckInfoProvider.GetDeckInfoElements();
            if (infoItems == null || infoItems.Count == 0)
            {
                Log.Msg("{NavigatorId}", $"DeckInfoProvider returned no info elements");
                return;
            }
            Log.Msg("{NavigatorId}", $"Injecting {infoItems.Count} deck info elements");

            var virtualElements = new List<GroupedElement>();
            foreach (var (label, text) in infoItems)
            {
                virtualElements.Add(new GroupedElement
                {
                    GameObject = null,
                    // An empty label marks a self-describing row (the card count already
                    // says "Cards"/"Karten") — no prefix, it would just repeat the word
                    Label = string.IsNullOrEmpty(label) ? text : $"{label}: {text}",
                    Group = ElementGroup.DeckBuilderInfo
                });
            }

            _groupedNavigator.AddVirtualGroup(
                ElementGroup.DeckBuilderInfo,
                virtualElements,
                insertAfter: ElementGroup.DeckBuilderDeckList
            );
        }

        /// <summary>
        /// Keeps the Deck List group present while the deck has no cards. Empty groups
        /// are dropped during organization, which made a freshly created deck feel
        /// broken - its most important group silently vanished (#120). Injects a single
        /// virtual element that announces the deck is empty; Enter re-announces it.
        /// Only fires when the main-deck holder was found and genuinely empty, so a
        /// failed holder lookup keeps surfacing as a warning instead of a fake empty deck.
        /// </summary>
        private void InjectEmptyDeckListPlaceholder()
        {
            if (!_groupedNavigationEnabled || !_groupedNavigator.IsActive)
                return;

            if (!_deckListConfirmedEmpty || _isDeckBuilderReadOnly)
                return;

            _groupedNavigator.AddVirtualGroup(
                ElementGroup.DeckBuilderDeckList,
                new List<GroupedElement>
                {
                    new GroupedElement
                    {
                        GameObject = null,
                        Label = Strings.DeckListEmpty,
                        Group = ElementGroup.DeckBuilderDeckList
                    }
                },
                insertAfter: ElementGroup.DeckBuilderCollection
            );
        }

        /// <summary>
        /// Refreshes the labels of all DeckBuilderInfo virtual elements with fresh data.
        /// Called when user presses Enter on an info element to re-read from game UI.
        /// </summary>
        private void RefreshDeckInfoLabels()
        {
            var infoItems = DeckInfoProvider.GetDeckInfoElements();
            if (infoItems == null) return;

            for (int i = 0; i < infoItems.Count; i++)
            {
                var (label, text) = infoItems[i];
                _groupedNavigator.UpdateElementLabel(ElementGroup.DeckBuilderInfo, i,
                    string.IsNullOrEmpty(label) ? text : $"{label}: {text}");
            }

            Log.Nav(NavigatorId, $"Refreshed {infoItems.Count} deck info labels");
        }

        /// <summary>
        /// Check if we're currently in the DeckBuilderInfo group with 2D sub-navigation active.
        /// </summary>
        private bool IsDeckInfoSubNavActive()
        {
            return _groupedNavigationEnabled && _groupedNavigator.IsActive
                && _groupedNavigator.Level == NavigationLevel.InsideGroup
                && _groupedNavigator.CurrentGroup.HasValue
                && _groupedNavigator.CurrentGroup.Value.Group == ElementGroup.DeckBuilderInfo
                && _deckInfoRows != null && _deckInfoRows.Count > 0;
        }

        /// <summary>
        /// Initialize the 2D sub-navigation state when entering the DeckBuilderInfo group.
        /// Loads row data from DeckInfoProvider.
        /// </summary>
        private void InitializeDeckInfoSubNav()
        {
            _deckInfoRows = DeckInfoProvider.GetDeckInfoRows();
            _deckInfoEntryIndex = 0;
            Log.Nav(NavigatorId, $"Initialized DeckInfo sub-nav: {_deckInfoRows.Count} rows");
        }

        /// <summary>
        /// Handle Left/Right navigation within a DeckBuilderInfo row.
        /// Returns true if handled.
        /// </summary>
        private bool HandleDeckInfoEntryNavigation(bool isRight)
        {
            if (_deckInfoRows == null) return false;

            int rowIndex = _groupedNavigator.CurrentElementIndex;
            if (rowIndex < 0 || rowIndex >= _deckInfoRows.Count) return false;

            var entries = _deckInfoRows[rowIndex].entries;
            if (entries == null || entries.Count == 0) return false;

            if (isRight)
            {
                if (_deckInfoEntryIndex >= entries.Count - 1)
                {
                    _announcer.AnnounceVerbose(Models.Strings.EndOfList, Models.AnnouncementPriority.Normal);
                    return true;
                }
                _deckInfoEntryIndex++;
            }
            else
            {
                if (_deckInfoEntryIndex <= 0)
                {
                    _announcer.AnnounceVerbose(Models.Strings.BeginningOfList, Models.AnnouncementPriority.Normal);
                    return true;
                }
                _deckInfoEntryIndex--;
            }

            AnnounceDeckInfoEntry(includeRowName: false);
            return true;
        }

        /// <summary>
        /// Announce the current DeckBuilderInfo sub-entry.
        /// When includeRowName is true, prefixes with row label (e.g., "Cards. 35 von 60").
        /// </summary>
        private void AnnounceDeckInfoEntry(bool includeRowName)
        {
            if (_deckInfoRows == null) return;

            int rowIndex = _groupedNavigator.CurrentElementIndex;
            if (rowIndex < 0 || rowIndex >= _deckInfoRows.Count) return;

            var (label, entries) = _deckInfoRows[rowIndex];
            if (entries == null || entries.Count == 0) return;

            int entryIdx = Math.Min(_deckInfoEntryIndex, entries.Count - 1);
            string entryText = entries[entryIdx];

            // Rows with an empty label are self-describing (card count row) and are
            // announced without a prefix even when the row name is requested
            string announcement;
            if (includeRowName && !string.IsNullOrEmpty(label))
                announcement = $"{label}. {entryText}";
            else
                announcement = entryText;

            _announcer.AnnounceInterrupt(announcement);
        }

        /// <summary>
        /// Handle Shift+Enter on a focused card in the deck builder to open the
        /// card viewer popup (style picker / craft preview), mirroring the sighted
        /// right-click flow. Returns true if the action was dispatched.
        /// </summary>
        private bool TryOpenCardViewerForFocusedCard()
        {
            if (_activeContentController != T.WrapperDeckBuilder) return false;

            GameObject focused = null;
            if (_groupedNavigationEnabled && _groupedNavigator.IsActive)
                focused = _groupedNavigator.CurrentElement?.GameObject;
            else if (IsValidIndex)
                focused = _elements[_currentIndex].GameObject;

            Log.Nav(NavigatorId, $"Shift+Enter: focused={focused?.name ?? "null"}");
            if (focused == null) return false;

            // Walk the focused element + ancestors looking for a MetaCardView component.
            // Collection cards have it directly; deck-list TileButton cards have it on a parent.
            Component metaCardView = FindMetaCardViewOnOrAbove(focused);
            if (metaCardView == null)
            {
                Log.Nav(NavigatorId, $"Shift+Enter: no MetaCardView found on/above {focused.name}");
                return false;
            }

            // Resolve a rollover zoom handler. The card's MetaCardHolder.RolloverZoomView
            // is the same instance WrapperDeckBuilder uses, so we get it for free.
            object zoomHandler = ResolveRolloverZoomHandler(metaCardView);
            if (zoomHandler == null)
            {
                Log.Nav(NavigatorId, $"Shift+Enter: no ICardRolloverZoom available");
                return false;
            }

            object actionsHandler = GetDeckBuilderActionsHandler();
            if (actionsHandler == null)
            {
                Log.Nav(NavigatorId, $"Shift+Enter: DeckBuilderActionsHandler not in Pantry");
                return false;
            }

            try
            {
                var openMethod = actionsHandler.GetType().GetMethods(PublicInstance)
                    .FirstOrDefault(m => m.Name == "OpenCardViewer" && m.GetParameters().Length == 3);
                if (openMethod == null)
                {
                    Log.Nav(NavigatorId, $"Shift+Enter: OpenCardViewer(MetaCardView,ICardRolloverZoom,int) not found");
                    return false;
                }
                // Block the upcoming Return KeyUp from reaching PopupManager.HandleKeyUp,
                // which would call CardViewerController.OnEnter() → OnCraftClicked() and
                // auto-spend wildcards. The plain-Enter / right-click paths already set
                // this via CardTileActivator/UIActivator; this reflection-driven path
                // bypasses both, so we set it here too.
                InputManager.BlockNextEnterKeyUp = true;
                openMethod.Invoke(actionsHandler, new object[] { metaCardView, zoomHandler, 1 });
                _announcer.Announce(Models.Strings.ScreenCardViewer, Models.AnnouncementPriority.Normal);
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn(NavigatorId, $"Shift+Enter OpenCardViewer failed: {ex.Message}");
                return false;
            }
        }

        private static Component FindMetaCardViewOnOrAbove(GameObject element)
        {
            Transform t = element.transform;
            int safety = 8;
            while (t != null && safety-- > 0)
            {
                var found = CardModelProvider.GetMetaCardView(t.gameObject);
                if (found != null) return found;
                t = t.parent;
            }
            return null;
        }

        /// <summary>
        /// Handle Ctrl+Enter on a focused pool card by invoking
        /// PagesMetaCardView.ExpandClicked() — the game's own handler behind the
        /// chevron on the tile's TAG_PreferredPrinting ribbon. The game then
        /// either expands the title (one extra adjacent tile per available
        /// art-style/printing variant) or collapses it back to the single tile.
        /// Only pool tiles support this; deck-list / sideboard tiles silently
        /// no-op. After the click, schedule a rescan so the new tiles enter
        /// the navigation list, and announce expanded/collapsed based on the
        /// post-click state.
        /// </summary>
        private bool TryToggleStyleExpansionForFocusedCard()
        {
            if (_activeContentController != T.WrapperDeckBuilder) return false;

            GameObject focused = null;
            if (_groupedNavigationEnabled && _groupedNavigator.IsActive)
                focused = _groupedNavigator.CurrentElement?.GameObject;
            else if (IsValidIndex)
                focused = _elements[_currentIndex].GameObject;

            Log.Nav(NavigatorId, $"Ctrl+Enter: focused={focused?.name ?? "null"}");
            if (focused == null) return false;

            // Walk to a MetaCardView ancestor first, then narrow to PagesMetaCardView —
            // ExpandClicked() lives only on the pool-tile subclass. Deck-list tiles
            // (ListMetaCardView_Expanding) don't expose this expansion.
            Component metaCardView = FindMetaCardViewOnOrAbove(focused);
            if (metaCardView == null)
            {
                Log.Nav(NavigatorId, $"Ctrl+Enter: no MetaCardView on/above {focused.name}");
                return false;
            }

            Type metaType = metaCardView.GetType();
            if (metaType.Name != T.PagesMetaCardView)
            {
                Log.Nav(NavigatorId, $"Ctrl+Enter: {metaType.Name} is not a pool tile; no style expansion available");
                return false;
            }

            try
            {
                var expandMethod = metaType.GetMethod("ExpandClicked", PublicInstance | BindingFlags.FlattenHierarchy);
                if (expandMethod == null)
                {
                    Log.Nav(NavigatorId, $"Ctrl+Enter: ExpandClicked not found on {metaType.Name}");
                    return false;
                }

                // Decide the announce BEFORE the click. The game's CardExpansionToggled branches
                // on the current ExpandedStyle: Stacked → ExpandCard (fan out), Expanded_* →
                // CollapseCard (fold back), Solo → CollapseCard on a title not in the set
                // (effectively a no-op since there are no alternates). Reading the post-click
                // state via GetIsExpanded() gives the wrong answer because RefreshPoolView is
                // deferred — _lastDisplayInfo.ExpandedStyle isn't repopulated yet when we read it.
                // ExpandedStyle enum: 0=Solo, 1=Stacked, 2/3/4=Expanded_First/Mid/Last.
                int? styleBefore = ReadTileExpandedStyle(metaType, metaCardView);
                Log.Nav(NavigatorId, $"Ctrl+Enter: ExpandedStyle before click = {styleBefore?.ToString() ?? "unknown"}");

                if (styleBefore == 0)
                {
                    // Solo — no alternative styles for this title. Skip the no-op click and
                    // tell the user, rather than announcing a misleading "expanded/collapsed".
                    _announcer.Announce(Strings.CardViewerNoAlternatives, AnnouncementPriority.Normal);
                    return true;
                }

                expandMethod.Invoke(metaCardView, null);

                // Stacked → will expand; everything else (Expanded_*, or unreadable fallback)
                // → will collapse. The unreadable fallback defaulting to "collapsed" is the
                // safer wrong answer: if the user just collapsed, "collapsed" is right; if
                // they just expanded but our reflection failed, the rescan will surface the
                // new variant tiles regardless.
                bool willBeExpanded = styleBefore == 1;
                _announcer.Announce(
                    willBeExpanded ? Strings.CardStylesExpanded : Strings.CardStylesCollapsed,
                    AnnouncementPriority.Normal);

                // RefreshPoolView is already fired by ExpandCard/CollapseCard. Schedule
                // our own rescan so the new tiles populate _elements before the user
                // arrows to them.
                TriggerRescan();
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn(NavigatorId, $"Ctrl+Enter ExpandClicked failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Handle Ctrl+Enter on a focused deck-list or sideboard card by firing the tile's
        /// TAG button — the "4x" quantity chip a sighted user clicks to add another copy.
        /// The game routes it through ListMetaCardView_Expanding.OnAddClicked into
        /// DeckListView.DeckList_OnCardAddClicked, which targets whichever pile the blade is
        /// currently showing: the main deck, or the sideboard while the Sideboard toggle is on.
        /// Enter on the same tile stays "remove one copy" (the TILE button).
        /// Returns true when the keypress was handled (including the "not available" case).
        /// </summary>
        private bool TryAddCopyForFocusedDeckCard()
        {
            if (_activeContentController != T.WrapperDeckBuilder) return false;

            GameObject focused = null;
            if (_groupedNavigationEnabled && _groupedNavigator.IsActive)
                focused = _groupedNavigator.CurrentElement?.GameObject;
            else if (IsValidIndex)
                focused = _elements[_currentIndex].GameObject;

            if (focused == null) return false;

            // Deck-list and sideboard tiles share the ListMetaCardView_Expanding prefab.
            // Pool tiles (PagesMetaCardView) were already handled by the style expansion.
            Component metaCardView = FindMetaCardViewOnOrAbove(focused);
            if (metaCardView == null) return false;

            Type metaType = metaCardView.GetType();
            if (metaType.Name != T.ListMetaCardViewExpanding)
            {
                Log.Nav(NavigatorId, $"Ctrl+Enter: {metaType.Name} is not a deck-blade tile; no add button");
                return false;
            }

            try
            {
                var tagButtonProp = metaType.GetProperty("TagButton", PublicInstance | BindingFlags.FlattenHierarchy);
                var tagButton = tagButtonProp?.GetValue(metaCardView) as Behaviour;
                if (tagButton == null)
                {
                    Log.Nav(NavigatorId, $"Ctrl+Enter: TagButton not found on {metaType.Name}");
                    return false;
                }

                // The game disables the add button per holder (ListMetaCardHolder_Expanding sets
                // TagButton.enabled from ButtonsAreInteractable && !DisableAddButtonOnly) and
                // hides it outright in style mode. Don't fake a click the user couldn't make.
                if (!tagButton.enabled || !tagButton.gameObject.activeInHierarchy)
                {
                    Log.Nav(NavigatorId, $"Ctrl+Enter: add button not interactable on {focused.name}");
                    _announcer.AnnounceInterrupt(Strings.DeckBuilderCannotAddCopy);
                    return true;
                }

                var onClickProp = tagButton.GetType().GetProperty("OnClick", PublicInstance);
                if (!(onClickProp?.GetValue(tagButton) is UnityEngine.Events.UnityEvent onClick))
                {
                    Log.Nav(NavigatorId, $"Ctrl+Enter: OnClick not found on TagButton");
                    return false;
                }

                Log.Nav(NavigatorId, $"Ctrl+Enter: firing add button on {focused.name}");

                // Capture the deck count first, exactly like the collection-card add path.
                OnDeckBuilderCardCountCapture();
                onClick.Invoke();

                // OnDeckBuilderCardActivated announces the new card count after the rescan,
                // the same feedback a collection add or a deck-list remove gives. It only
                // speaks when the count actually moved, so a rejected add (deck limits, or
                // the craft popup opening instead) is never announced as a success.
                OnDeckBuilderCardActivated();
                return true;
            }
            catch (Exception ex)
            {
                Log.Warn(NavigatorId, $"Ctrl+Enter add copy failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>
        /// Read PagesMetaCardView._lastDisplayInfo.ExpandedStyle as an int (the underlying enum
        /// value 0..4). Returns null when reflection can't reach either field. Used by
        /// TryToggleStyleExpansionForFocusedCard to decide the announce BEFORE invoking
        /// ExpandClicked, since the post-click state is stale until RefreshPoolView runs.
        /// </summary>
        private static int? ReadTileExpandedStyle(Type metaType, Component metaCardView)
        {
            try
            {
                var displayInfoField = metaType.GetField("_lastDisplayInfo", PrivateInstance);
                var displayInfo = displayInfoField?.GetValue(metaCardView);
                if (displayInfo == null) return null;

                var expandedStyleField = displayInfo.GetType().GetField("ExpandedStyle");
                var value = expandedStyleField?.GetValue(displayInfo);
                return value == null ? (int?)null : Convert.ToInt32(value);
            }
            catch
            {
                return null;
            }
        }

        private static object ResolveRolloverZoomHandler(Component metaCardView)
        {
            // metaCardView.Holder.RolloverZoomView is the cleanest path.
            try
            {
                var holderProp = metaCardView.GetType().GetProperty("Holder", PublicInstance | BindingFlags.FlattenHierarchy);
                var holder = holderProp?.GetValue(metaCardView);
                if (holder != null)
                {
                    var zoomProp = holder.GetType().GetProperty("RolloverZoomView", PublicInstance | BindingFlags.FlattenHierarchy);
                    var zoom = zoomProp?.GetValue(holder);
                    if (zoom != null) return zoom;
                }
            }
            catch { }

            // Fallback: pull WrapperDeckBuilder's private _zoomHandler field.
            try
            {
                Type wrapperType = FindType("WrapperDeckBuilder");
                if (wrapperType == null) return null;
                var instances = GameObject.FindObjectsOfType(wrapperType);
                if (instances == null || instances.Length == 0) return null;
                var instance = instances[0];
                var field = wrapperType.GetField("_zoomHandler", PrivateInstance);
                return field?.GetValue(instance);
            }
            catch { return null; }
        }

        private static object GetDeckBuilderActionsHandler()
        {
            try
            {
                Type pantryType = FindType("Wizards.Mtga.Pantry");
                if (pantryType == null) return null;
                Type handlerType = FindType("Core.Code.Decks.DeckBuilderActionsHandler");
                if (handlerType == null) return null;

                var get = pantryType.GetMethod("Get", BindingFlags.Public | BindingFlags.Static);
                if (get == null || !get.IsGenericMethod) return null;
                return get.MakeGenericMethod(handlerType).Invoke(null, null);
            }
            catch { return null; }
        }

        /// <summary>
        /// Provide localized labels for cosmetic-selector items (avatar busts, pet rows,
        /// sleeve cards) discovered by base popup-mode button discovery. Without this, the
        /// dozens of sprite-only items inside PetPopUpV2 / CardBackSelectorPopup /
        /// AvatarSelectPanel all fall back to "Button" / "AvatarBust_Select" and dedup
        /// collapses them to a single navigable entry.
        /// </summary>
        protected override bool TryGetCustomPopupButtonLabel(GameObject buttonObj, out string label)
            => CosmeticItemResolver.TryResolve(buttonObj, out label);

        /// <summary>
        /// React to popup-item activations inside the deck-cosmetic flow:
        /// (a) Avatar tile in <c>DeckDetailsPopup</c> → inline-instantiated <c>AvatarSelectPanel</c>
        ///     never registers with PanelStateManager. Locate the now-active panel and treat
        ///     it as a stacked popup.
        /// (b) Avatar bust inside <c>AvatarSelectPanel</c> → previewing a different avatar
        ///     updates the panel's title and bio TMP_Text content silently. Re-discover so
        ///     those text blocks reflect the new preview.
        /// </summary>
        protected override void OnPopupItemActivated(GameObject element)
        {
            base.OnPopupItemActivated(element);
            if (PopupGameObject == null) return;

            // Case (a): activate Avatar tile in DeckDetailsPopup
            if (HasComponentInChildren(PopupGameObject, "DeckDetailsPopup")
                && FindAncestorComponentByName(element, "DisplayItemAvatar") != null)
            {
                var panelMb = FindActiveDescendantComponent(PopupGameObject, "AvatarSelectPanel");
                if (panelMb == null)
                {
                    Log.Nav(NavigatorId, "Avatar tile activated but AvatarSelectPanel not found active");
                    return;
                }
                EnterPopupMode(panelMb.gameObject);
                return;
            }

            // Case (b): activate avatar bust inside AvatarSelectPanel
            if (PopupGameObject.GetComponent("AvatarSelectPanel") != null
                && FindAncestorComponentByName(element, "AvatarSelection") != null)
            {
                RefreshPopupElementsSilently();
                return;
            }
        }

        /// <summary>
        /// Inside the cosmetic-selector popups (PetPopUpV2, CardBackSelectorPopup,
        /// AvatarSelectPanel) the game adds non-actionable hover-area buttons (the
        /// right-side preview hitbox, the store-redirect button when not visible).
        /// They surface as unlabelled "button"/"pet_HitBox" entries in the screen reader.
        /// Skip them when they're not the actual cosmetic-item button or a recognized
        /// popup-level control.
        /// </summary>
        protected override bool ShouldSkipPopupButton(GameObject buttonObj)
        {
            if (PopupGameObject == null) return false;

            // Match only popups whose ROOT component is a cosmetic selector. The
            // deck-details popup contains all five sub-selector prefabs as INACTIVE
            // children (instantiated by DisplayItem*.Init) — checking with
            // GetComponentInChildren would mis-classify it as a cosmetic popup and
            // wipe out its cosmetic tile hitboxes and back button.
            if (!IsRootCosmeticSelector(PopupGameObject)) return false;

            // Inside an actual cosmetic selector popup, keep recognized cosmetic items.
            if (CosmeticItemResolver.TryResolve(buttonObj, out _)) return false;

            // Keep popup-level controls that carry their own text (Bestätigen, Zurück,
            // Profilstandard festlegen). The selector popups all set those via
            // TMP_Text + Localize on a child — no need to chase siblings.
            if (HasMeaningfulTextComponent(buttonObj)) return false;

            return true;
        }

        private static bool IsRootCosmeticSelector(GameObject popup)
        {
            foreach (var mb in popup.GetComponents<MonoBehaviour>())
            {
                if (mb == null) continue;
                string name = mb.GetType().Name;
                if (name == "PetPopUpV2"
                    || name == "CardBackSelectorPopup"
                    || name == "AvatarSelectPanel")
                    return true;
            }
            return false;
        }

        private static bool HasMeaningfulTextComponent(GameObject obj)
        {
            foreach (var tmp in obj.GetComponentsInChildren<TMPro.TMP_Text>(true))
            {
                if (tmp == null || !tmp.gameObject.activeInHierarchy) continue;
                string s = tmp.text?.Trim();
                if (!string.IsNullOrEmpty(s) && s.Length > 1) return true;
            }
            foreach (var legacy in obj.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (legacy == null || !legacy.gameObject.activeInHierarchy) continue;
                string s = legacy.text?.Trim();
                if (!string.IsNullOrEmpty(s) && s.Length > 1) return true;
            }
            return false;
        }

        private static MonoBehaviour FindAncestorComponentByName(GameObject start, string typeName)
        {
            if (start == null) return null;
            Transform t = start.transform;
            int safety = 8;
            while (t != null && safety-- > 0)
            {
                foreach (var mb in t.GetComponents<MonoBehaviour>())
                {
                    if (mb != null && mb.GetType().Name == typeName) return mb;
                }
                t = t.parent;
            }
            return null;
        }

        private static MonoBehaviour FindActiveDescendantComponent(GameObject root, string typeName)
        {
            if (root == null) return null;
            foreach (var mb in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (mb == null || !mb.gameObject.activeInHierarchy) continue;
                if (mb.GetType().Name == typeName) return mb;
            }
            return null;
        }

        /// <summary>
        /// On the DeckDetailsPopup, replace base-discovered generic tile labels (the localized
        /// category text — "Avatare", "Begleiter", "Kartenhüllen", "Emotes", "Titel") with
        /// value-rich labels that announce the current selection. The tile button discovered by
        /// base popup discovery is a child of <c>DisplayItem_*_Desktop_*</c> — walk up to identify
        /// the cosmetic type, then rewrite the label using <see cref="DeckCosmeticsReader"/>.
        /// </summary>
        private void EnrichDeckCosmeticTileLabels()
        {
            for (int i = 0; i < _elements.Count; i++)
            {
                var elem = _elements[i];
                if (elem.GameObject == null) continue;
                if (elem.Role != UIElementClassifier.ElementRole.Button) continue;

                string cosmeticType = ResolveCosmeticTypeFromHierarchy(elem.GameObject);
                if (cosmeticType == null) continue;

                string typeLabel;
                string current;
                switch (cosmeticType)
                {
                    case "Avatar":
                        typeLabel = Models.Strings.CosmeticsAvatar;
                        current = DeckCosmeticsReader.GetCurrentAvatarName();
                        break;
                    case "Sleeve":
                        typeLabel = Models.Strings.CosmeticsSleeve;
                        current = DeckCosmeticsReader.GetCurrentSleeveName();
                        break;
                    case "Pet":
                        typeLabel = Models.Strings.CosmeticsPet;
                        current = DeckCosmeticsReader.GetCurrentPetName();
                        break;
                    case "Emote":
                        typeLabel = Models.Strings.CosmeticsEmote;
                        current = DeckCosmeticsReader.GetCurrentEmoteSummary();
                        break;
                    case "Title":
                        typeLabel = Models.Strings.CosmeticsTitle;
                        current = Models.Strings.ProfileItemDefault;
                        break;
                    default:
                        continue;
                }

                elem.Label = Models.Strings.CosmeticsTile(typeLabel, current);
                _elements[i] = elem;
            }
        }

        private static string ResolveCosmeticTypeFromHierarchy(GameObject element)
        {
            var t = element.transform;
            int safety = 6;
            while (t != null && safety-- > 0)
            {
                string n = t.name;
                if (n.IndexOf("DisplayItem_", StringComparison.Ordinal) >= 0)
                {
                    if (n.IndexOf("Avatar", StringComparison.OrdinalIgnoreCase) >= 0) return "Avatar";
                    if (n.IndexOf("Sleeve", StringComparison.OrdinalIgnoreCase) >= 0) return "Sleeve";
                    if (n.IndexOf("CardBack", StringComparison.OrdinalIgnoreCase) >= 0) return "Sleeve";
                    if (n.IndexOf("Pet", StringComparison.OrdinalIgnoreCase) >= 0) return "Pet";
                    if (n.IndexOf("Emote", StringComparison.OrdinalIgnoreCase) >= 0) return "Emote";
                    if (n.IndexOf("Title", StringComparison.OrdinalIgnoreCase) >= 0) return "Title";
                    return null;
                }
                t = t.parent;
            }
            return null;
        }

        /// <summary>
        /// Announce a legality transition after a deck edit. Runs the game's own deck
        /// validator (via DeckLegalityProvider); speaks only when the legal/illegal state
        /// actually flipped, so building up a new deck stays quiet and the full status
        /// remains available on demand in the Deck Info group. The first call after
        /// entering the builder just records the baseline.
        /// </summary>
        private void AnnounceDeckLegalityTransition()
        {
            var status = DeckLegalityProvider.GetDeckStatus();
            if (status == null) return;

            bool? previous = _deckWasLegal;
            _deckWasLegal = status.IsValid;
            if (previous == null || previous == status.IsValid) return;

            if (status.IsValid)
                _announcer.Announce(Strings.DeckLegalityNowLegal, AnnouncementPriority.Normal);
            else
                _announcer.Announce(Strings.DeckLegalityNowIllegal(status.Reasons ?? string.Empty),
                    AnnouncementPriority.Normal);
        }

        /// <summary>
        /// Speak what the game's land suggester did, and when it turned itself off.
        /// Runs on every deck-builder rescan:
        /// - Toggle ON after the rescan: any basic-land difference since the last snapshot
        ///   was made by the game (a manual basic edit would have switched the toggle off
        ///   first), so it is announced as "Added: ... Removed: ... N basic lands." A
        ///   toggle press that changed nothing says "Lands unchanged."
        /// - Toggle flipped ON→OFF without the user pressing it: the game auto-disabled
        ///   the suggester because a basic land was edited manually — announced, because
        ///   sighted players at least see the checkbox clear itself.
        /// The first call after entering the builder only records the baseline.
        /// </summary>
        private void AnnounceSuggestLandsChanges()
        {
            if (_activeContentController != T.WrapperDeckBuilder) return;

            bool? isOnNow = DeckInfoProvider.IsAutoSuggestLandsOn();
            var newCounts = DeckInfoProvider.GetBasicLandCounts();
            var oldCounts = _lastBasicLandCounts;
            bool? wasOn = _autoLandsWasOn;
            bool justPressed = _autoLandsToggleJustPressed;

            _autoLandsToggleJustPressed = false;
            if (isOnNow != null) _autoLandsWasOn = isOnNow;
            if (newCounts != null) _lastBasicLandCounts = newCounts;

            if (isOnNow == null) return;

            if (wasOn == true && isOnNow == false && !justPressed)
            {
                _announcer.Announce(Strings.SuggestLandsAutoOff, AnnouncementPriority.Normal);
                return;
            }

            if (isOnNow == true && oldCounts != null && newCounts != null)
            {
                string diff = BuildBasicLandDiff(oldCounts, newCounts);
                if (diff != null)
                    _announcer.Announce(diff, AnnouncementPriority.Normal);
                else if (justPressed)
                    _announcer.Announce(Strings.SuggestLandsNoChange, AnnouncementPriority.Normal);
            }
        }

        /// <summary>
        /// Human-readable basic-land diff ("Added: 9 Mountain, 8 Forest. Removed: 4 Island.")
        /// or null when nothing changed. No running total — the change itself is the
        /// information; totals stay available in the Deck Info group's Lands entry.
        /// </summary>
        private static string BuildBasicLandDiff(
            Dictionary<string, uint> before, Dictionary<string, uint> after)
        {
            var added = new List<string>();
            var removed = new List<string>();

            foreach (var kvp in after)
            {
                before.TryGetValue(kvp.Key, out uint old);
                if (kvp.Value > old)
                    added.Add($"{kvp.Value - old} {kvp.Key}");
            }
            foreach (var kvp in before)
            {
                after.TryGetValue(kvp.Key, out uint now);
                if (kvp.Value > now)
                    removed.Add($"{kvp.Value - now} {kvp.Key}");
            }

            if (added.Count == 0 && removed.Count == 0)
                return null;

            var parts = new List<string>();
            if (added.Count > 0)
                parts.Add(Strings.SuggestLandsAdded(string.Join(", ", added)));
            if (removed.Count > 0)
                parts.Add(Strings.SuggestLandsRemoved(string.Join(", ", removed)));

            return string.Join(" ", parts);
        }

        /// <summary>
        /// True when the activated element belongs to the game's Suggest Lands
        /// CustomToggle. The component class is AutoLandsToggle but the prefab
        /// instance is named "AutoLandToggle(Clone)" — match the shorter "AutoLand"
        /// so both spellings hit. The navigable element may be a child of the
        /// prefab root, so ancestors are checked too.
        /// </summary>
        private static bool IsAutoLandsToggleElement(GameObject element)
        {
            var t = element != null ? element.transform : null;
            for (int i = 0; t != null && i < 6; i++, t = t.parent)
            {
                if (t.name.IndexOf("AutoLand", StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Refresh the 2D sub-navigation data for DeckBuilderInfo (re-reads from game UI).
        /// Preserves current row and entry position where possible.
        /// </summary>
        private void RefreshDeckInfoSubNav()
        {
            _deckInfoRows = DeckInfoProvider.GetDeckInfoRows();
            // Clamp entry index to new data bounds
            int rowIndex = _groupedNavigator.CurrentElementIndex;
            if (_deckInfoRows != null && rowIndex >= 0 && rowIndex < _deckInfoRows.Count)
            {
                var entries = _deckInfoRows[rowIndex].entries;
                if (_deckInfoEntryIndex >= entries.Count)
                    _deckInfoEntryIndex = Math.Max(0, entries.Count - 1);
            }
            // Also refresh the element labels for the group
            RefreshDeckInfoLabels();
        }
    }
}
