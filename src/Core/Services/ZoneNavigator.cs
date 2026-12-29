using UnityEngine;
using UnityEngine.EventSystems;
using MelonLoader;
using AccessibleArena.Core.Utils;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Tracks which navigator set the current zone.
    /// Higher priority owners can override lower priority settings.
    /// Priority order: HotHighlightNavigator > BattlefieldNavigator > ZoneNavigator
    /// </summary>
    public enum ZoneOwner
    {
        None,
        ZoneNavigator,
        BattlefieldNavigator,
        HighlightNavigator,      // Used by HotHighlightNavigator
    }

    /// <summary>
    /// Handles navigation through game zones and cards within zones.
    /// Zone shortcuts: C (Hand), B (Battlefield), G (Graveyard), X (Exile), S (Stack)
    /// Opponent zones: Shift+G (Opponent Graveyard), Shift+X (Opponent Exile)
    /// Card navigation: Left/Right arrows to move between cards in current zone.
    ///
    /// Zone holder names discovered from game code analysis:
    /// - LocalHand_Desktop_16x9, OpponentHand_Desktop_16x9
    /// - BattlefieldCardHolder
    /// - LocalGraveyard, OpponentGraveyard
    /// - ExileCardHolder, StackCardHolder_Desktop_16x9
    /// - LocalLibrary, OpponentLibrary, CommandCardHolder
    /// </summary>
    public class ZoneNavigator
    {
        private readonly IAnnouncementService _announcer;

        private Dictionary<ZoneType, ZoneInfo> _zones = new Dictionary<ZoneType, ZoneInfo>();
        private readonly Dictionary<ZoneType, int> _lastLoggedLibraryCount = new Dictionary<ZoneType, int>();
        private ZoneType _currentZone = ZoneType.Hand;
        private ZoneOwner _zoneOwner = ZoneOwner.None;
        private int _cardIndexInZone = 0;

        // Focus is tied to the announced card, not to its position (same idea as
        // BattlefieldNavigator's anchor)
        private uint _anchorId;
        private ZoneType _anchorZone;
        private bool _anchorLeftZone; // the announced card is gone, the index points at one not read out yet
        private bool _isActive;
        private bool _dirty;
        private bool _browserReturnHintPending;

        // Known zone holder names from game code (discovered via log analysis).
        // NOTE: Exile and Command have no separate "Opponent*" GameObjects. The game creates a single
        // shared wrapper (ExileCardHolder / GlobalCommandCardHolder) with per-player sub-holders
        // named "Exile PlayerId: #<id>" and "Command PlayerId: #<id>". Those are resolved later in
        // DiscoverPerPlayerSubHolders() using the local player id.
        private static readonly Dictionary<string, ZoneType> ZoneHolderPatterns = new Dictionary<string, ZoneType>
        {
            { "LocalHand", ZoneType.Hand },
            { "BattlefieldCardHolder", ZoneType.Battlefield },
            { "LocalGraveyard", ZoneType.Graveyard },
            { "StackCardHolder", ZoneType.Stack },
            { "LocalLibrary", ZoneType.Library },
            { "OpponentHand", ZoneType.OpponentHand },
            { "OpponentGraveyard", ZoneType.OpponentGraveyard },
            { "OpponentLibrary", ZoneType.OpponentLibrary }
        };

        // Matches sub-holder GameObjects created by CardHolderProvider (Core.dll).
        // Example names: "Exile PlayerId: #1", "Command PlayerId: #2".
        private static readonly Regex SubHolderNamePattern =
            new Regex(@"^(Exile|Command) PlayerId:\s*#(\d+)$", RegexOptions.Compiled);

        public bool IsActive => _isActive;
        public ZoneType CurrentZone => _currentZone;
        public ZoneOwner CurrentZoneOwner => _zoneOwner;
        public int CardCount => _zones.ContainsKey(_currentZone) ? _zones[_currentZone].Cards.Count : 0;
        public int HandCardCount => _zones.ContainsKey(ZoneType.Hand) ? _zones[ZoneType.Hand].Cards.Count : 0;
        /// <summary>
        /// Gets the cached stack card count. May be stale between DiscoverZones() calls.
        /// For timing-sensitive checks, use GetFreshStackCount() instead.
        /// </summary>
        public int StackCardCount => _zones.ContainsKey(ZoneType.Stack) ? _zones[ZoneType.Stack].Cards.Count : 0;

        /// <summary>
        /// Gets a fresh count of cards on the stack by scanning the cached stack holder.
        /// Use this for timing-sensitive checks where the cached StackCardCount may be stale.
        /// This is lightweight - only counts cards, doesn't discover full zone info.
        /// </summary>
        public int GetFreshStackCount()
        {
            var holder = DuelHolderCache.GetHolder("StackCardHolder");
            if (holder == null) return 0;

            int count = 0;
            foreach (Transform child in holder.GetComponentsInChildren<Transform>(true))
            {
                if (child != null && child.gameObject.activeInHierarchy && child.name.Contains("CDC #"))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Gets the local player's ID from the discovered zones.
        /// Uses the OwnerId from LocalHand or LocalLibrary zone.
        /// Call this after Activate() to ensure zones are discovered.
        /// </summary>
        public uint GetLocalPlayerId()
        {
            // Try Hand zone first (most reliable)
            if (_zones.TryGetValue(ZoneType.Hand, out var handZone) && handZone.OwnerId > 0)
            {
                Log.Msg("ZoneNavigator", $"Local player ID from Hand zone: #{handZone.OwnerId}");
                return (uint)handZone.OwnerId;
            }

            // Fallback to Library zone
            if (_zones.TryGetValue(ZoneType.Library, out var libZone) && libZone.OwnerId > 0)
            {
                Log.Msg("ZoneNavigator", $"Local player ID from Library zone: #{libZone.OwnerId}");
                return (uint)libZone.OwnerId;
            }

            // Default to 1 if not found
            Log.Warn("ZoneNavigator", "Could not detect local player ID from zones, defaulting to #1");
            return 1;
        }

        /// <summary>
        /// Sets the EventSystem focus to a GameObject with logging.
        /// All navigators should use this instead of direct EventSystem.SetSelectedGameObject calls.
        /// </summary>
        /// <param name="gameObject">The GameObject to focus, or null to clear focus</param>
        /// <param name="caller">Name of the calling class for debugging</param>
        public static void SetFocusedGameObject(GameObject gameObject, string caller)
        {
            var eventSystem = EventSystem.current;
            if (eventSystem == null) return;

            var current = eventSystem.currentSelectedGameObject;
            if (current != gameObject)
            {
                string fromName = current != null ? current.name : "null";
                string toName = gameObject != null ? gameObject.name : "null";
                Log.Msg("Navigation", $"Focus change: {fromName} -> {toName} (by {caller})");
            }
            eventSystem.SetSelectedGameObject(gameObject);
        }

        /// <summary>
        /// Convenience alias for SetFocusedGameObject(null, caller). Prefer this over a direct
        /// EventSystem.SetSelectedGameObject(null) so focus changes are logged consistently.
        /// </summary>
        public static void ClearFocus(string caller) => SetFocusedGameObject(null, caller);

        /// <summary>
        /// Sets the current zone without full navigation (used by BattlefieldNavigator, HotHighlightNavigator, etc).
        /// Tracks which navigator set the zone for debugging race conditions.
        /// </summary>
        /// <param name="zone">The zone to set</param>
        /// <param name="caller">Optional caller name for debugging zone change tracking</param>
        public void SetCurrentZone(ZoneType zone, string caller = null)
        {
            // Determine zone owner from caller string
            ZoneOwner newOwner = ParseZoneOwner(caller);

            // Log if zone or owner changed
            if (_currentZone != zone || _zoneOwner != newOwner)
            {
                string ownerChange = _zoneOwner != newOwner ? $", owner: {_zoneOwner} -> {newOwner}" : "";
                Log.Msg("ZoneNavigator", $"Zone change: {_currentZone} -> {zone}{ownerChange}{(caller != null ? $" (by {caller})" : "")}");
            }

            // Hint when navigating away from browser while it's still active
            if (_currentZone == ZoneType.Browser && zone != ZoneType.Browser && BrowserNavigator.IsActive)
            {
                _browserReturnHintPending = true;
            }

            _currentZone = zone;
            _zoneOwner = newOwner;
        }

        /// <summary>
        /// Announces "Tab to return to cards" hint if the user just navigated away from an active browser.
        /// Call this after zone/row announcements so the hint queues after the zone info.
        /// </summary>
        public void AnnounceBrowserReturnHintIfNeeded()
        {
            if (_browserReturnHintPending)
            {
                _browserReturnHintPending = false;
                _announcer.Announce(LocaleManager.Instance.Get("BrowserReturnHint"));
            }
        }

        /// <summary>
        /// Parses the caller string to determine which navigator is setting the zone.
        /// </summary>
        private ZoneOwner ParseZoneOwner(string caller)
        {
            if (string.IsNullOrEmpty(caller)) return ZoneOwner.None;

            // HotHighlightNavigator uses HighlightNavigator owner for zone ownership
            if (caller.Contains("HotHighlightNavigator")) return ZoneOwner.HighlightNavigator;
            if (caller.Contains("HighlightNavigator")) return ZoneOwner.HighlightNavigator;
            if (caller.Contains("BattlefieldNavigator")) return ZoneOwner.BattlefieldNavigator;
            if (caller.Contains("ZoneNavigator") || caller.Contains("NavigateToZone")) return ZoneOwner.ZoneNavigator;

            return ZoneOwner.None;
        }

        /// <summary>
        /// Reclaims zone ownership when the user navigates with arrows/Home/End.
        /// Prevents HotHighlightNavigator from activating a stale card on Enter
        /// after the user navigated away from the Tab-highlighted card.
        /// </summary>
        public void ReclaimZoneOwnership()
        {
            if (_zoneOwner == ZoneOwner.HighlightNavigator)
                _zoneOwner = _currentZone == ZoneType.Battlefield
                    ? ZoneOwner.BattlefieldNavigator
                    : ZoneOwner.ZoneNavigator;
        }

        private CombatNavigator _combatNavigator;

        // Reference to HotHighlightNavigator for clearing state on zone navigation
        private HotHighlightNavigator _hotHighlightNavigator;

        public ZoneNavigator(IAnnouncementService announcer)
        {
            _announcer = announcer;
        }

        /// <summary>
        /// Sets the CombatNavigator reference for attacker state announcements.
        /// </summary>
        public void SetCombatNavigator(CombatNavigator navigator)
        {
            _combatNavigator = navigator;
        }

        /// <summary>
        /// Sets the HotHighlightNavigator reference for clearing state on zone navigation.
        /// </summary>
        public void SetHotHighlightNavigator(HotHighlightNavigator navigator)
        {
            _hotHighlightNavigator = navigator;
        }

        /// <summary>
        /// Marks zone data as stale. Called by DuelAnnouncer when zone contents change.
        /// The next card navigation input will refresh the active zone before navigating.
        /// </summary>
        public void MarkDirty()
        {
            _dirty = true;
        }

        /// <summary>
        /// Activates zone navigation and discovers all zones.
        /// </summary>
        public void Activate()
        {
            _isActive = true;
            DiscoverZones();
        }

        /// <summary>
        /// Deactivates zone navigation and resets all state.
        /// </summary>
        public void Deactivate()
        {
            _isActive = false;
            _zones.Clear();
            _cardIndexInZone = 0;
            _anchorId = 0;
            _anchorLeftZone = false;
            _zoneOwner = ZoneOwner.None;
        }

        /// <summary>
        /// Handles zone navigation input.
        /// Returns true if input was consumed.
        /// </summary>
        public bool HandleInput()
        {
            if (!_isActive) return false;

            // Check shift state FIRST for all key handlers
            bool shift = KeyInput.GetKey(KeyCode.LeftShift) || KeyInput.GetKey(KeyCode.RightShift);

            // Hand key: Hand navigation (no shift) or Opponent hand count (with shift)
            if (Keybinds.DownAny(KeybindAction.Hand))
            {
                if (shift)
                {
                    // Shift+C: Opponent's hand — count + navigate revealed cards if any
                    NavigateToOpponentHand();
                }
                else
                {
                    // C: Navigate to your hand
                    _hotHighlightNavigator?.ClearState();
                    NavigateToZone(ZoneType.Hand);
                }
                return true;
            }

            // Creatures/battlefield key handled by BattlefieldNavigator (row-based navigation)

            if (Keybinds.DownAny(KeybindAction.Graveyard))
            {
                _hotHighlightNavigator?.ClearState();
                if (shift)
                    NavigateToZone(ZoneType.OpponentGraveyard);
                else
                    NavigateToZone(ZoneType.Graveyard);
                return true;
            }

            if (Keybinds.DownAny(KeybindAction.Exile))
            {
                _hotHighlightNavigator?.ClearState();
                if (shift)
                    NavigateToZone(ZoneType.OpponentExile);
                else
                    NavigateToZone(ZoneType.Exile);
                return true;
            }

            if (Keybinds.Down(KeybindAction.StackZone))
            {
                _hotHighlightNavigator?.ClearState();
                NavigateToZone(ZoneType.Stack);
                return true;
            }

            if (Keybinds.DownAny(KeybindAction.CommandZone))
            {
                _hotHighlightNavigator?.ClearState();
                if (shift)
                    AnnounceOpponentCommander();
                else
                    NavigateToZone(ZoneType.Command);
                return true;
            }

            // Library key for library navigation (with revealed cards) or count-only
            if (Keybinds.DownAny(KeybindAction.Library))
            {
                _hotHighlightNavigator?.ClearState();
                if (shift)
                    NavigateToLibraryZone(ZoneType.OpponentLibrary);
                else
                    NavigateToLibraryZone(ZoneType.Library);
                return true;
            }

            // Left/Right arrows for navigating cards within current zone
            // Skip if current zone is Battlefield or Browser - handled by their own navigators
            if (_currentZone != ZoneType.Battlefield && _currentZone != ZoneType.Browser)
            {
                if (KeyInput.GetKeyDown(KeyCode.LeftArrow))
                {
                    ReclaimZoneOwnership();
                    RefreshIfDirty();
                    ClearEventSystemSelection();
                    if (HasCardsInCurrentZone())
                    {
                        PreviousCard();
                    }
                    else
                    {
                        // Announce empty zone so user knows why nothing happened
                        _announcer.AnnounceInterrupt(Strings.ZoneEmpty(GetZoneName(_currentZone)));
                    }
                    return true;
                }

                if (KeyInput.GetKeyDown(KeyCode.RightArrow))
                {
                    ReclaimZoneOwnership();
                    RefreshIfDirty();
                    ClearEventSystemSelection();
                    if (HasCardsInCurrentZone())
                    {
                        NextCard();
                    }
                    else
                    {
                        // Announce empty zone so user knows why nothing happened
                        _announcer.AnnounceInterrupt(Strings.ZoneEmpty(GetZoneName(_currentZone)));
                    }
                    return true;
                }
            }

            // Up/Down arrows - consume for non-Battlefield/Browser zones to prevent menu navigation
            // Battlefield and Browser have their own Up/Down handling
            if (_currentZone != ZoneType.Battlefield && _currentZone != ZoneType.Browser)
            {
                if (KeyInput.GetKeyDown(KeyCode.UpArrow) || KeyInput.GetKeyDown(KeyCode.DownArrow))
                {
                    ReclaimZoneOwnership();
                    RefreshIfDirty();
                    // For zones with cards, CardInfoNavigator handles Up/Down for card details
                    // For empty zones, just announce empty and consume the input
                    if (!HasCardsInCurrentZone())
                    {
                        _announcer.AnnounceInterrupt(Strings.ZoneEmpty(GetZoneName(_currentZone)));
                    }
                    // If zone has cards but CardInfoNavigator isn't active, re-announce current card
                    else
                    {
                        AnnounceCurrentCard();
                    }
                    return true;
                }
            }

            // Home/End for jumping to first/last card in zone
            // Skip for Browser - handled by BrowserNavigator
            if (_currentZone != ZoneType.Browser)
            {
                if (KeyInput.GetKeyDown(KeyCode.Home))
                {
                    ReclaimZoneOwnership();
                    RefreshIfDirty();
                    ClearEventSystemSelection();
                    if (HasCardsInCurrentZone())
                    {
                        FirstCard();
                    }
                    else
                    {
                        _announcer.AnnounceInterrupt(Strings.ZoneEmpty(GetZoneName(_currentZone)));
                    }
                    return true;
                }

                if (KeyInput.GetKeyDown(KeyCode.End))
                {
                    ReclaimZoneOwnership();
                    RefreshIfDirty();
                    ClearEventSystemSelection();
                    if (HasCardsInCurrentZone())
                    {
                        LastCard();
                    }
                    else
                    {
                        _announcer.AnnounceInterrupt(Strings.ZoneEmpty(GetZoneName(_currentZone)));
                    }
                    return true;
                }
            }

            // Enter key - play/activate current card
            // Skip for Browser - handled by BrowserNavigator
            if (_currentZone != ZoneType.Browser && (KeyInput.GetKeyDown(KeyCode.Return) || KeyInput.GetKeyDown(KeyCode.KeypadEnter)))
            {
                RefreshIfDirty();
                if (HasCardsInCurrentZone())
                {
                    if (_anchorLeftZone && _anchorZone == _currentZone)
                        AnnounceCurrentCard();
                    else
                        ActivateCurrentCard();
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Discovers all zone holders and their cards.
        /// Uses DuelHolderCache for cached holder lookups instead of full scene scans.
        /// </summary>
        public void DiscoverZones()
        {
            _zones.Clear();
            Log.Msg("ZoneNavigator", "Discovering zones...");

            foreach (var pattern in ZoneHolderPatterns)
            {
                var go = DuelHolderCache.GetHolder(pattern.Key);
                if (go == null) continue;

                var zoneType = pattern.Value;
                var zoneInfo = new ZoneInfo
                {
                    Type = zoneType,
                    Holder = go,
                    ZoneId = ParseZoneId(go.name),
                    OwnerId = ParseOwnerId(go.name)
                };

                DiscoverCardsInZone(zoneInfo);
                _zones[zoneType] = zoneInfo;
            }

            // Exile and Command each have a single shared wrapper but the real cards live in
            // per-player sub-holders ("Exile PlayerId: #<id>", "Command PlayerId: #<id>"). Resolve
            // those into Exile/OpponentExile/Command/OpponentCommand entries.
            DiscoverPerPlayerSubHolders();

            // MTGA places commanders visually in the hand holder, not CommandCardHolder.
            // Populate the Command zone from hand cards whose model ZoneType is "Command".
            PopulateCommandZoneFromHand();
        }

        /// <summary>
        /// Exile and Command are architecturally like Battlefield: a single shared wrapper with
        /// per-player sub-holders. The sub-holders are named "Exile PlayerId: #<id>" /
        /// "Command PlayerId: #<id>" (see CardHolderProvider in Core.dll). Map them onto the
        /// local/opponent zone types so X/Shift+X and commander navigation find the right cards.
        /// </summary>
        private void DiscoverPerPlayerSubHolders()
        {
            int localId = 0;
            if (_zones.TryGetValue(ZoneType.Hand, out var hand) && hand.OwnerId > 0)
                localId = hand.OwnerId;
            else if (_zones.TryGetValue(ZoneType.Library, out var lib) && lib.OwnerId > 0)
                localId = lib.OwnerId;

            // Scene scan — these sub-holders are re-parented on creation, so there's no stable
            // ancestor we could descend from without losing generality. Names are stable though.
            foreach (var go in GameObject.FindObjectsOfType<GameObject>())
            {
                if (go == null || !go.activeInHierarchy) continue;

                var match = SubHolderNamePattern.Match(go.name);
                if (!match.Success) continue;

                string kind = match.Groups[1].Value; // "Exile" or "Command"
                if (!int.TryParse(match.Groups[2].Value, out int playerId)) continue;

                bool isLocal = localId > 0 && playerId == localId;
                ZoneType zoneType = kind == "Exile"
                    ? (isLocal ? ZoneType.Exile : ZoneType.OpponentExile)
                    : (isLocal ? ZoneType.Command : ZoneType.OpponentCommand);

                // If we've already seen a sub-holder for this zone type, skip — first match wins.
                if (_zones.ContainsKey(zoneType)) continue;

                var zoneInfo = new ZoneInfo
                {
                    Type = zoneType,
                    Holder = go,
                    ZoneId = 0,
                    OwnerId = playerId
                };
                DiscoverCardsInZone(zoneInfo);
                _zones[zoneType] = zoneInfo;
                Log.Msg("ZoneNavigator",
                    $"Sub-holder '{go.name}' → {zoneType} ({zoneInfo.Cards.Count} cards, local={isLocal})");
            }
        }

        /// <summary>
        /// Finds commander cards in the hand holder (model ZoneType=="Command")
        /// and adds them to the Command zone. MTGA always places castable commanders
        /// in the hand holder visually, leaving CommandCardHolder empty.
        /// </summary>
        private void PopulateCommandZoneFromHand()
        {
            if (_zones.TryGetValue(ZoneType.Command, out var commandZone))
                AddCommandersFromHand(commandZone);
        }

        /// <summary>
        /// Adds the local player's castable commander(s) (hand cards whose model zone is "Command")
        /// to the given Command zone, deduped by instance id. Operates on the passed zone directly
        /// so it works both during sub-holder discovery (before the zone is in <see cref="_zones"/>)
        /// and on refresh.
        /// </summary>
        private void AddCommandersFromHand(ZoneInfo commandZone)
        {
            if (!_zones.TryGetValue(ZoneType.Hand, out var handZone)) return;

            foreach (var card in handZone.Cards)
            {
                if (CardStateProvider.GetCardZoneTypeName(card) != "Command") continue;

                // Dedup — the zone may already hold emblems or a commander from a prior pass.
                uint id = CardStateProvider.GetCardInstanceId(card);
                if (commandZone.Cards.Exists(c => CardStateProvider.GetCardInstanceId(c) == id))
                    continue;

                commandZone.Cards.Add(card);
                string cardName = CardDetector.GetCardName(card);
                Log.Msg("ZoneNavigator", $"Added commander {cardName} to Command zone from hand");
            }
        }

        /// <summary>
        /// Discovers cards within a zone holder.
        /// </summary>
        private void DiscoverCardsInZone(ZoneInfo zone)
        {
            zone.Cards.Clear();

            // The opponent's commander is never a card under the (empty) "Command PlayerId: #<opp>"
            // holder — Arena renders it as a portrait overlay. Source it from the live game state
            // instead, so we get the real card view when one exists. Holder-independent and
            // refresh-safe (RefreshIfDirty re-derives the same way).
            if (zone.Type == ZoneType.OpponentCommand)
            {
                PopulateOpponentCommandZone(zone);
                return;
            }

            if (zone.Holder == null) return;

            foreach (Transform child in zone.Holder.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || !child.gameObject.activeInHierarchy)
                    continue;

                var go = child.gameObject;

                if (CardDetector.IsCard(go))
                {
                    if (!zone.Cards.Any(c => c.transform.IsChildOf(go.transform) || go.transform.IsChildOf(c.transform)))
                    {
                        zone.Cards.Add(go);
                    }
                }
            }

            // Sort cards by position (left to right) for spatially-arranged zones.
            // Graveyards and stack are LIFO — reverse hierarchy order so the
            // top item (newest/next-to-resolve) is position 1 (leftmost).
            bool isGraveyard = zone.Type == ZoneType.Graveyard || zone.Type == ZoneType.OpponentGraveyard;
            bool isStack = zone.Type == ZoneType.Stack;
            if (isGraveyard || isStack)
                zone.Cards.Reverse();
            else
                zone.Cards.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));

            // Battlefield zone: when stacking is enabled, collapse multi-card stacks
            // to one entry (the StackParent). Mirrors BattlefieldNavigator dedup so
            // Tab/Left-Right counts match the B/A/R row navigation counts.
            if (zone.Type == ZoneType.Battlefield
                && AccessibleArenaMod.Instance?.Settings?.BattlefieldStacking == true)
            {
                BattlefieldStackProvider.BuildStackIndex();
                var childIds = BattlefieldStackProvider.StackChildIds;
                if (childIds.Count > 0)
                {
                    zone.Cards.RemoveAll(go =>
                    {
                        uint id = CardStateProvider.GetCardInstanceId(go);
                        return id != 0 && childIds.Contains(id);
                    });
                }
            }

            // Hidden zones — ONLY include cards visible to sighted players. Showing the rest
            // would be cheating. Library: revealed via Vizier/Future Sight/Courser. OpponentHand:
            // revealed via Duress/Inquisitor (face-up) or playable-from-exile (Plot/Foretell).
            // HotHighlight = playable from here; IsDisplayedFaceUp = revealed but not necessarily playable.
            if (zone.Type == ZoneType.Library || zone.Type == ZoneType.OpponentLibrary
                || zone.Type == ZoneType.OpponentHand)
            {
                int count = zone.Cards.Count;
                if (!_lastLoggedLibraryCount.TryGetValue(zone.Type, out var prev) || prev != count)
                {
                    _lastLoggedLibraryCount[zone.Type] = count;
                    Log.Card("ZoneNavigator",
                        $"{zone.Type} zone: {count} CDCs before filter");
                }

                zone.Cards.RemoveAll(c => !CardDetector.HasHotHighlight(c) && !CardDetector.IsDisplayedFaceUp(c));

                // OpponentHand: a CDC whose model zone has moved away (e.g. a card the opponent
                // cast that is now in their graveyard with flashback, or a Plot/Foretell card
                // sitting in exile) often lingers visually under the OpponentHand holder with
                // IsDisplayedFaceUp still true. Without this second filter the revealed-cards
                // list would include those non-hand cards while the hand count (computed via
                // IsRealHandCard) excludes them — producing a stale "Hand, 2 cards. … 1 of 3"
                // mismatch where the list size doesn't match the announced count.
                if (zone.Type == ZoneType.OpponentHand)
                    zone.Cards.RemoveAll(c => !IsRealHandCard(c));
            }

            // Your commander + emblems live in the Command zone but not under its (unreliable)
            // holder — the commander shows in the hand holder, emblems come from the game state.
            // Source both here so W picks them up and they survive RefreshIfDirty. (The opponent
            // side is handled wholesale in PopulateOpponentCommandZone.)
            if (zone.Type == ZoneType.Command)
            {
                AddCommandZoneEmblems(zone, opponent: false);
                AddCommandersFromHand(zone);
            }
        }

        /// <summary>
        /// If dirty, refreshes only the current zone's card list and clamps the index.
        /// Called before card navigation to ensure the list is up-to-date.
        /// </summary>
        private void RefreshIfDirty()
        {
            if (!_dirty) return;
            _dirty = false;

            if (!_zones.TryGetValue(_currentZone, out var zoneInfo)) return;
            if (zoneInfo.Holder == null) return;

            int oldCount = zoneInfo.Cards.Count;
            DiscoverCardsInZone(zoneInfo);
            int newCount = zoneInfo.Cards.Count;

            if (oldCount != newCount)
            {
                Log.Msg("ZoneNavigator", $"Refreshed {_currentZone}: {oldCount} -> {newCount} cards");
            }

            RestoreAnchor(zoneInfo);

            // Clamp index to valid range
            if (newCount == 0)
                _cardIndexInZone = 0;
            else if (_cardIndexInZone >= newCount)
                _cardIndexInZone = newCount - 1;
        }

        /// <summary>Ties the focus to the card being read out in the current zone.</summary>
        private void SetAnchor(GameObject card)
        {
            _anchorId = CardStateProvider.GetCardInstanceId(card);
            _anchorZone = _currentZone;
            _anchorLeftZone = false;
        }

        /// <summary>
        /// Re-points the index at the announced card after the zone was rebuilt. If that card has
        /// left the zone the index stays roughly where it was, which is good for the arrow keys;
        /// Enter reads the card there out first instead of playing it unheard.
        /// </summary>
        private void RestoreAnchor(ZoneInfo zoneInfo)
        {
            if (_anchorId == 0 || _anchorZone != _currentZone) return;

            int index = zoneInfo.Cards.FindIndex(c => c != null && CardStateProvider.GetCardInstanceId(c) == _anchorId);
            if (index >= 0)
            {
                _cardIndexInZone = index;
                return;
            }

            Log.Msg("ZoneNavigator", $"Focused card left {_currentZone}");
            _anchorId = 0;
            _anchorLeftZone = true;
        }

        /// <summary>
        /// Navigates to a specific zone and announces it.
        /// </summary>
        public void NavigateToZone(ZoneType zone)
        {
            DiscoverZones();

            if (!_zones.ContainsKey(zone))
            {
                _announcer.Announce(Strings.ZoneNotFound(GetZoneName(zone)), AnnouncementPriority.High);
                return;
            }

            SetCurrentZone(zone, "NavigateToZone");
            _cardIndexInZone = 0;

            var zoneInfo = _zones[zone];
            int cardCount = zoneInfo.Cards.Count;

            if (cardCount == 0)
            {
                _announcer.Announce(Strings.ZoneEmpty(GetZoneName(zone)), AnnouncementPriority.High);
            }
            else
            {
                // High priority: user explicitly pressed a zone shortcut — always re-announce
                AnnounceCurrentCard(includeZoneName: true, priority: AnnouncementPriority.High);
            }

            AnnounceBrowserReturnHintIfNeeded();
        }

        /// <summary>
        /// Navigates to a specific card in a zone.
        /// Finds the card in the zone's card list, syncs index, and announces.
        /// Used by HotHighlightNavigator to sync zone position on Tab.
        /// </summary>
        /// <param name="zone">The zone the card is in</param>
        /// <param name="card">The card GameObject to navigate to</param>
        /// <param name="announceZoneChange">If true, includes zone name in announcement</param>
        /// <returns>True if the card was found and navigated to</returns>
        public bool NavigateToSpecificCard(ZoneType zone, GameObject card, bool announceZoneChange)
        {
            if (card == null) return false;

            DiscoverZones();

            if (!_zones.ContainsKey(zone))
                return false;

            var zoneInfo = _zones[zone];
            int index = zoneInfo.Cards.IndexOf(card);
            if (index < 0)
                return false;

            bool zoneChanged = _currentZone != zone;
            SetCurrentZone(zone, "HotHighlightNavigator");
            _cardIndexInZone = index;

            // Use High priority to bypass duplicate check - user explicitly pressed Tab
            AnnounceCurrentCard(includeZoneName: announceZoneChange || zoneChanged, priority: AnnouncementPriority.High);
            return true;
        }

        /// <summary>
        /// Moves to the next card in the current zone.
        /// Stops at the right border (last card) without wrapping.
        /// </summary>
        public void NextCard()
        {
            if (!_zones.ContainsKey(_currentZone)) return;

            var zoneInfo = _zones[_currentZone];
            if (zoneInfo.Cards.Count == 0) return;

            if (_cardIndexInZone < zoneInfo.Cards.Count - 1)
            {
                _cardIndexInZone++;
                AnnounceCurrentCard();
            }
            else
            {
                _announcer.AnnounceInterruptVerbose(Strings.EndOfZone);
            }
        }

        /// <summary>
        /// Moves to the previous card in the current zone.
        /// Stops at the left border (first card) without wrapping.
        /// </summary>
        public void PreviousCard()
        {
            if (!_zones.ContainsKey(_currentZone)) return;

            var zoneInfo = _zones[_currentZone];
            if (zoneInfo.Cards.Count == 0) return;

            if (_cardIndexInZone > 0)
            {
                _cardIndexInZone--;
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
        public void FirstCard()
        {
            if (!_zones.ContainsKey(_currentZone)) return;

            var zoneInfo = _zones[_currentZone];
            if (zoneInfo.Cards.Count == 0) return;

            if (_cardIndexInZone == 0)
            {
                _announcer.AnnounceInterruptVerbose(Strings.BeginningOfZone);
                return;
            }

            _cardIndexInZone = 0;
            AnnounceCurrentCard();
        }

        /// <summary>
        /// Jumps to the last card in the current zone.
        /// </summary>
        public void LastCard()
        {
            if (!_zones.ContainsKey(_currentZone)) return;

            var zoneInfo = _zones[_currentZone];
            if (zoneInfo.Cards.Count == 0) return;

            int lastIndex = zoneInfo.Cards.Count - 1;
            if (_cardIndexInZone == lastIndex)
            {
                _announcer.AnnounceInterruptVerbose(Strings.EndOfZone);
                return;
            }

            _cardIndexInZone = lastIndex;
            AnnounceCurrentCard();
        }

        /// <summary>
        /// Gets all cards in the specified zone. Returns null if zone not discovered.
        /// </summary>
        public List<GameObject> GetCardsInZone(ZoneType zone)
        {
            if (_zones.TryGetValue(zone, out var zoneInfo))
                return zoneInfo.Cards;
            return null;
        }

        /// <summary>
        /// Gets the current card in the current zone.
        /// </summary>
        public GameObject GetCurrentCard()
        {
            if (!_zones.ContainsKey(_currentZone)) return null;

            var zoneInfo = _zones[_currentZone];
            if (_cardIndexInZone >= zoneInfo.Cards.Count) return null;

            return zoneInfo.Cards[_cardIndexInZone];
        }

        /// <summary>
        /// Activates (plays/casts) the current card.
        /// For hand, command and library cards: plays via UIActivator, which picks the click
        /// the game accepts for that zone. For other zones: simulates click.
        /// </summary>
        public void ActivateCurrentCard()
        {
            var card = GetCurrentCard();

            if (card == null)
            {
                _announcer.Announce(Strings.NoCardSelected, AnnouncementPriority.High);
                return;
            }

            string cardName = CardDetector.GetCardName(card);
            Log.Msg("ZoneNavigator", $"Activating card: {cardName} ({card.name}) in zone {_currentZone}");

            // Hand, command and library zone cards are all played through UIActivator.PlayCard
            // Command zone cards (commander/companion) are castable just like hand cards
            // Library cards (revealed via effects like Future Sight) are playable from library
            if (_currentZone == ZoneType.Hand || _currentZone == ZoneType.Command || _currentZone == ZoneType.Library)
            {
                // Check if selection mode is active (discard, exile choices, etc.)
                if (_currentZone == ZoneType.Hand && _hotHighlightNavigator != null && _hotHighlightNavigator.TryToggleSelection(card))
                {
                    Log.Msg("ZoneNavigator", $"Selection toggled for {cardName}");
                    return;
                }

                Log.Msg("ZoneNavigator", $"Playing {cardName} from {_currentZone}");

                // Play is async - the result comes via callback once it has been verified
                UIActivator.PlayCard(card, (success, message) =>
                {
                    if (success)
                    {
                        // Don't announce "Played" here - targeting mode will be discovered via Tab
                        Log.Msg("ZoneNavigator", $"Card play succeeded");
                    }
                    else
                    {
                        _announcer.Announce(Strings.CouldNotPlay(cardName), AnnouncementPriority.High);
                        Log.Msg("ZoneNavigator", $"Card play failed: {message}");
                    }
                });
            }
            else
            {
                // For other zones (battlefield, etc.), use click
                var result = UIActivator.SimulatePointerClick(card);

                if (!result.Success)
                {
                    _announcer.Announce(Strings.CannotActivate(cardName), AnnouncementPriority.High);
                    Log.Msg("ZoneNavigator", $"Card activation failed: {result.Message}");
                }
            }
        }

        /// <summary>
        /// Logs a summary of discovered zones.
        /// </summary>
        public void LogZoneSummary()
        {
            Log.Msg("ZoneNavigator", "--- Zone Summary ---");
            foreach (var zone in _zones.Values.OrderBy(z => z.Type.ToString()))
            {
                Log.Msg("ZoneNavigator", $"  {zone.Type}: {zone.Cards.Count} cards (ZoneId: #{zone.ZoneId})");
            }
        }

        private void AnnounceCurrentCard(bool includeZoneName = false, AnnouncementPriority priority = AnnouncementPriority.Normal)
        {
            if (!_zones.ContainsKey(_currentZone)) return;

            var zoneInfo = _zones[_currentZone];
            if (_cardIndexInZone >= zoneInfo.Cards.Count) return;

            var card = zoneInfo.Cards[_cardIndexInZone];
            SetAnchor(card);
            string cardName = CardDetector.GetCardName(card);
            int position = _cardIndexInZone + 1;
            int total = zoneInfo.Cards.Count;

            // Add selection state if in discard/selection mode
            string selectionState = _hotHighlightNavigator?.GetSelectionStateText(card) ?? "";

            // Check if the card's actual game zone differs from the UI holder zone
            // (e.g., commander in Command zone shown in hand, flashback card in Graveyard shown in hand)
            string originZoneText = "";
            if (_currentZone == ZoneType.Hand)
            {
                originZoneText = GetOriginZoneText(card);
            }

            // In selection mode (discard), adjust position/total to only count selectable cards
            // so non-discardable cards (e.g., commander from command zone) don't inflate the count
            bool inSelectionMode = _hotHighlightNavigator?.IsInSelectionMode() ?? false;
            if (inSelectionMode && _currentZone == ZoneType.Hand)
            {
                bool currentIsSelectable = CardDetector.HasHotHighlight(card)
                    || (_hotHighlightNavigator?.IsCardCurrentlySelected(card) ?? false);

                if (currentIsSelectable)
                {
                    int selectablePosition = 0;
                    int selectableTotal = 0;
                    for (int i = 0; i < zoneInfo.Cards.Count; i++)
                    {
                        var c = zoneInfo.Cards[i];
                        if (CardDetector.HasHotHighlight(c) || (_hotHighlightNavigator?.IsCardCurrentlySelected(c) ?? false))
                        {
                            selectableTotal++;
                            if (i < _cardIndexInZone)
                                selectablePosition++;
                            else if (i == _cardIndexInZone)
                                selectablePosition = selectableTotal;
                        }
                    }
                    if (selectableTotal > 0)
                    {
                        position = selectablePosition;
                        total = selectableTotal;
                    }
                }
            }
            else if (_currentZone == ZoneType.Hand)
            {
                // Cards from other zones (flashback/foretell/commander) are visually placed
                // in the hand holder. Exclude them from the hand size and index so the
                // announced count reflects the real hand size. For a non-hand-origin card,
                // suppress the position — the origin zone annotation already tells the user
                // it's not actually in hand.
                if (IsRealHandCard(card))
                {
                    int handPosition = 0;
                    int handTotal = 0;
                    for (int i = 0; i < zoneInfo.Cards.Count; i++)
                    {
                        if (IsRealHandCard(zoneInfo.Cards[i]))
                        {
                            handTotal++;
                            if (i <= _cardIndexInZone)
                                handPosition = handTotal;
                        }
                    }
                    position = handPosition;
                    total = handTotal;
                }
                else
                {
                    total = 0;
                }
            }

            // Add combat state if in declare attackers/blockers phase (battlefield only)
            string combatState = "";
            string attachmentText = "";
            if (_currentZone == ZoneType.Battlefield)
            {
                combatState = _combatNavigator?.GetCombatStateText(card) ?? "";
                attachmentText = CardStateProvider.GetAttachmentText(card);
            }

            // Add targeting info for battlefield and stack cards
            string targetingText = "";
            if (_currentZone == ZoneType.Battlefield || _currentZone == ZoneType.Stack)
            {
                targetingText = CardStateProvider.GetTargetingText(card);
            }

            string prefix = includeZoneName ? $"{GetZoneName(_currentZone)}, " : "";
            string pos = total > 0 ? Strings.PositionOf(position, total, force: true) : "";
            _announcer.Announce($"{prefix}{cardName}{originZoneText}{selectionState}{combatState}{attachmentText}{targetingText}" + (pos != "" ? $", {pos}" : ""), priority);

            // Set EventSystem focus to the card - this ensures other navigators
            // (like PlayerPortrait) detect the focus change and exit their modes
            if (card != null)
            {
                SetFocusedGameObject(card, "ZoneNavigator");
            }

            // Prepare card info navigation with zone context
            var cardNavigator = AccessibleArenaMod.Instance?.CardNavigator;
            if (cardNavigator != null && CardDetector.IsCard(card))
            {
                cardNavigator.PrepareForCard(card, _currentZone);
            }
        }

        /// <summary>
        /// Maps game ZoneType enum names to mod ZoneType for origin zone detection.
        /// Returns null if the zone matches the current UI zone (no annotation needed).
        /// </summary>
        private static readonly Dictionary<string, ZoneType> GameZoneToModZone = new Dictionary<string, ZoneType>
        {
            { "Hand", ZoneType.Hand },
            { "Battlefield", ZoneType.Battlefield },
            { "Graveyard", ZoneType.Graveyard },
            { "Exile", ZoneType.Exile },
            { "Stack", ZoneType.Stack },
            { "Library", ZoneType.Library },
            { "Command", ZoneType.Command }
        };

        /// <summary>
        /// Returns true if the card's model zone is Hand (or unknown). Castable cards from
        /// other zones (flashback/foretell/commander) sit in the hand holder but report a
        /// different ZoneType — we treat those as non-hand so they don't inflate hand size.
        /// </summary>
        private static bool IsRealHandCard(GameObject card)
        {
            string modelZoneName = CardStateProvider.GetCardZoneTypeName(card);
            return string.IsNullOrEmpty(modelZoneName) || modelZoneName == "Hand";
        }

        /// <summary>
        /// Gets origin zone annotation for cards whose game zone differs from UI zone.
        /// E.g., commander in Command zone shown in hand returns ", Kommandozone".
        /// Returns empty string if no annotation needed.
        /// </summary>
        private string GetOriginZoneText(GameObject card)
        {
            string modelZoneName = CardStateProvider.GetCardZoneTypeName(card);
            if (string.IsNullOrEmpty(modelZoneName)) return "";

            if (GameZoneToModZone.TryGetValue(modelZoneName, out var modelZoneType))
            {
                // When viewing opp hand, the model zone "Hand" is the native zone (no annotation).
                bool nativeHandInOppHand = _currentZone == ZoneType.OpponentHand && modelZoneType == ZoneType.Hand;
                if (modelZoneType != _currentZone && !nativeHandInOppHand)
                {
                    return $", {Strings.GetZoneName(modelZoneType)}";
                }
            }

            return "";
        }

        private bool HasCardsInCurrentZone()
        {
            if (!_zones.ContainsKey(_currentZone)) return false;
            return _zones[_currentZone].Cards.Count > 0;
        }

        private void ClearEventSystemSelection() => ClearFocus("ZoneNavigator.Clear");

        /// <summary>
        /// Navigates to a library zone. Announces total count (from DuelAnnouncer's event-driven tracking).
        /// If revealed/playable cards exist (HotHighlight), enters zone navigation.
        /// If none, just announces count without entering zone navigation.
        /// </summary>
        private void NavigateToLibraryZone(ZoneType libraryZone)
        {
            DiscoverZones();

            // Get total count from DuelAnnouncer's event-driven zone tracking (accurate, not affected by HotHighlight filter)
            int totalCount = GetLibraryTotalCount(libraryZone);

            string countText;
            if (libraryZone == ZoneType.Library)
                countText = totalCount >= 0 ? Strings.LibraryCount(totalCount) : Strings.LibraryCountNotAvailable;
            else
                countText = totalCount >= 0 ? Strings.OpponentLibraryCount(totalCount) : Strings.OpponentLibraryCountNotAvailable;

            // Check if any revealed/playable cards exist (filtered by HasHotHighlight in DiscoverCardsInZone)
            if (!_zones.ContainsKey(libraryZone) || _zones[libraryZone].Cards.Count == 0)
            {
                // No revealed cards — just announce count, don't enter zone navigation
                _announcer.Announce(countText, AnnouncementPriority.High);
                return;
            }

            // Revealed cards exist — navigate to zone
            SetCurrentZone(libraryZone, "NavigateToLibrary");
            _cardIndexInZone = 0;

            var zoneInfo = _zones[libraryZone];
            var card = zoneInfo.Cards[0];
            SetAnchor(card);
            string cardName = CardDetector.GetCardName(card);
            string pos = Strings.PositionOf(1, zoneInfo.Cards.Count, force: true);
            _announcer.Announce($"{countText}. {cardName}" + (pos != "" ? $", {pos}" : ""), AnnouncementPriority.High);

            SetFocusedGameObject(card, "ZoneNavigator");
            var cardNavigator = AccessibleArenaMod.Instance?.CardNavigator;
            if (cardNavigator != null && CardDetector.IsCard(card))
                cardNavigator.PrepareForCard(card, libraryZone);
        }

        /// <summary>
        /// Gets the total library card count by scanning the holder directly (unfiltered).
        /// This bypasses the HotHighlight filter to get the real total count.
        /// </summary>
        private int GetLibraryTotalCount(ZoneType libraryZone)
        {
            string holderKey = libraryZone == ZoneType.Library ? "LocalLibrary" : "OpponentLibrary";
            var holder = DuelHolderCache.GetHolder(holderKey);
            if (holder == null) return -1;

            int count = 0;
            foreach (Transform child in holder.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || !child.gameObject.activeInHierarchy) continue;
                if (child.gameObject == holder) continue;
                if (CardDetector.IsCard(child.gameObject))
                    count++;
            }
            return count;
        }

        #region Hidden Zone Count Announcements

        /// <summary>
        /// Gets the card count for a zone, refreshing zones if needed.
        /// </summary>
        private int GetZoneCardCount(ZoneType zone)
        {
            // Refresh zones to get current counts
            DiscoverZones();

            if (_zones.TryGetValue(zone, out var zoneInfo))
            {
                return zoneInfo.Cards.Count;
            }
            return -1;
        }

        /// <summary>
        /// Navigates to opponent's hand (Shift+C). Always announces total count.
        /// If any cards are revealed (Duress/Inquisitor) or playable-from-exile (Plot/Foretell),
        /// enters zone navigation so the user can inspect them. Otherwise announces count only.
        /// Mirrors <see cref="NavigateToLibraryZone"/>.
        /// </summary>
        private void NavigateToOpponentHand()
        {
            DiscoverZones();

            int totalCount = GetOpponentHandTotalCount();
            string countText = totalCount >= 0
                ? Strings.OpponentHandCount(totalCount)
                : Strings.OpponentHandCountNotAvailable;

            if (!_zones.TryGetValue(ZoneType.OpponentHand, out var zoneInfo) || zoneInfo.Cards.Count == 0)
            {
                // No revealed cards — keep the original count-only announcement
                _announcer.Announce(countText, AnnouncementPriority.High);
                return;
            }

            SetCurrentZone(ZoneType.OpponentHand, "NavigateToOpponentHand");
            _cardIndexInZone = 0;

            var card = zoneInfo.Cards[0];
            SetAnchor(card);
            string cardName = CardDetector.GetCardName(card);
            string pos = Strings.PositionOf(1, zoneInfo.Cards.Count, force: true);
            _announcer.Announce(
                $"{countText}. {cardName}{GetOriginZoneText(card)}" + (pos != "" ? $", {pos}" : ""),
                AnnouncementPriority.High);

            SetFocusedGameObject(card, "ZoneNavigator");
            var cardNavigator = AccessibleArenaMod.Instance?.CardNavigator;
            if (cardNavigator != null && CardDetector.IsCard(card))
                cardNavigator.PrepareForCard(card, ZoneType.OpponentHand);
        }

        /// <summary>
        /// True hand size for the opponent: counts card GOs in the OpponentHand holder
        /// whose model zone is Hand. Cards castable from other zones (Plot/Foretell etc.)
        /// may be visually placed in the hand holder but are not actually in the hand.
        /// </summary>
        private int GetOpponentHandTotalCount()
        {
            var holder = DuelHolderCache.GetHolder("OpponentHand");
            if (holder == null) return -1;

            int count = 0;
            foreach (Transform child in holder.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || !child.gameObject.activeInHierarchy) continue;
                if (child.gameObject == holder) continue;
                if (CardDetector.IsCard(child.gameObject) && IsRealHandCard(child.gameObject))
                    count++;
            }
            return count;
        }

        /// <summary>
        /// Navigates the opponent's command zone (Shift+W) for Brawl/Commander.
        /// Prefers the live card path: when the commander has a real card view, it is added to the
        /// zone and navigated like any other card (full info via Arrow Up/Down, I, K, J). Falls back
        /// to a card-database announcement when no live view exists (commander uncast, not yet
        /// instantiated). Supports partner commanders.
        /// </summary>
        private void AnnounceOpponentCommander()
        {
            // (Re)build the OpponentCommand zone from the live game state. Holder-independent —
            // the per-player sub-holder is always empty, so we don't rely on it existing.
            var zoneInfo = EnsureOpponentCommandZone();

            if (zoneInfo.Cards.Count > 0)
            {
                // Live card(s) present — navigate like a normal zone so every card feature works.
                SetCurrentZone(ZoneType.OpponentCommand, "NavigateToZone");
                _cardIndexInZone = 0;
                AnnounceCurrentCard(includeZoneName: true, priority: AnnouncementPriority.High);
                return;
            }

            AnnounceOpponentCommanderFromDatabase();
        }

        /// <summary>
        /// Ensures the OpponentCommand zone exists in <see cref="_zones"/> and is freshly populated
        /// from the live game state. Returns the zone info.
        /// </summary>
        private ZoneInfo EnsureOpponentCommandZone()
        {
            if (!_zones.TryGetValue(ZoneType.OpponentCommand, out var zoneInfo))
            {
                zoneInfo = new ZoneInfo { Type = ZoneType.OpponentCommand, Holder = null, ZoneId = 0, OwnerId = 0 };
                _zones[ZoneType.OpponentCommand] = zoneInfo;
            }
            DiscoverCardsInZone(zoneInfo); // routes to PopulateOpponentCommandZone
            return zoneInfo;
        }

        /// <summary>
        /// Populates a zone with the opponent's commander card view(s) read from the live game state.
        /// Only includes commanders whose model is currently in the Command zone — a cast commander
        /// has a live view elsewhere (battlefield/graveyard) that must not appear under Shift+W.
        /// </summary>
        private void PopulateOpponentCommandZone(ZoneInfo zone)
        {
            zone.Cards.Clear();

            var duelAnnouncer = DuelAnnouncer.Instance;
            if (duelAnnouncer == null) return;

            foreach (var commander in duelAnnouncer.GetOpponentCommanders())
            {
                if (commander.Cdc == null) continue;

                string modelZone = CardStateProvider.GetCardZoneTypeName(commander.Cdc);
                bool inCommandZone = modelZone == "Command";
                Log.Msg("ZoneNavigator",
                    $"OpponentCommand candidate: instanceId={commander.InstanceId}, grpId={commander.GrpId}, " +
                    $"modelZone={modelZone ?? "null"}, active={commander.Cdc.activeInHierarchy}, included={inCommandZone}");

                if (inCommandZone)
                    zone.Cards.Add(commander.Cdc);
            }

            AddCommandZoneEmblems(zone, opponent: true);
        }

        /// <summary>
        /// Adds the command-zone emblems for one side as live navigable cards. Emblems are regular
        /// card objects (no dedicated examine path), so once added they read like any other card.
        /// Deduplicates by instance id against whatever is already in the zone.
        /// </summary>
        private void AddCommandZoneEmblems(ZoneInfo zone, bool opponent)
        {
            var duelAnnouncer = DuelAnnouncer.Instance;
            if (duelAnnouncer == null) return;

            foreach (var emblem in duelAnnouncer.GetCommandZoneEmblems(opponent))
            {
                if (emblem.Cdc == null || !emblem.Cdc.activeInHierarchy) continue;

                bool duplicate = false;
                foreach (var existing in zone.Cards)
                {
                    if (CardStateProvider.GetCardInstanceId(existing) == emblem.InstanceId)
                    {
                        duplicate = true;
                        break;
                    }
                }
                if (duplicate) continue;

                zone.Cards.Add(emblem.Cdc);
                Log.Msg("ZoneNavigator",
                    $"Added emblem to {zone.Type}: instanceId={emblem.InstanceId}, grpId={emblem.GrpId}");
            }
        }

        /// <summary>
        /// Card-database fallback for the opponent's commander when no live card view exists.
        /// Announces the name(s) and prepares card info from the database via GrpId.
        /// </summary>
        private void AnnounceOpponentCommanderFromDatabase()
        {
            var duelAnnouncer = DuelAnnouncer.Instance;
            if (duelAnnouncer == null)
            {
                _announcer.Announce(Strings.ZoneNotFound(Strings.GetZoneName(ZoneType.OpponentCommand)), AnnouncementPriority.High);
                return;
            }

            var allGrpIds = duelAnnouncer.GetAllOpponentCommanderGrpIds();

            // Filter out commanders currently in non-command zones (battlefield, graveyard, exile, stack)
            var inZoneGrpIds = new List<uint>();
            foreach (var grpId in allGrpIds)
            {
                if (!CardStateProvider.IsGrpIdInNonCommandZone(grpId))
                    inZoneGrpIds.Add(grpId);
            }

            if (inZoneGrpIds.Count == 0)
            {
                _announcer.Announce(Strings.ZoneEmpty(Strings.GetZoneName(ZoneType.OpponentCommand)), AnnouncementPriority.High);
                return;
            }

            // Set zone so Left/Right don't navigate the previous zone
            SetCurrentZone(ZoneType.OpponentCommand, "NavigateToZone");

            // Single commander (most common - Brawl)
            if (inZoneGrpIds.Count == 1)
            {
                uint grpId = inZoneGrpIds[0];
                var cardInfo = CardModelProvider.GetCardInfoFromGrpId(grpId);
                string commanderName = cardInfo?.Name ?? CardModelProvider.GetNameFromGrpId(grpId) ?? Strings.NPE_UnknownCard;

                _announcer.Announce($"{Strings.GetZoneName(ZoneType.OpponentCommand)}, {commanderName}", AnnouncementPriority.High);

                if (cardInfo != null)
                {
                    var blocks = CardDetector.BuildInfoBlocks(cardInfo.Value);
                    var cardNavigator = AccessibleArenaMod.Instance?.CardNavigator;
                    cardNavigator?.PrepareForCardInfo(blocks, commanderName);
                }
            }
            else
            {
                // Multiple commanders (partner commanders)
                var names = new List<string>();
                foreach (var grpId in inZoneGrpIds)
                {
                    string name = CardModelProvider.GetNameFromGrpId(grpId) ?? Strings.NPE_UnknownCard;
                    names.Add(name);
                }

                string combined = string.Join(", ", names);
                _announcer.Announce($"{Strings.GetZoneName(ZoneType.OpponentCommand)}, {inZoneGrpIds.Count}: {combined}", AnnouncementPriority.High);

                // Prepare card info for the first commander
                var firstInfo = CardModelProvider.GetCardInfoFromGrpId(inZoneGrpIds[0]);
                if (firstInfo != null)
                {
                    var blocks = CardDetector.BuildInfoBlocks(firstInfo.Value);
                    var cardNavigator = AccessibleArenaMod.Instance?.CardNavigator;
                    cardNavigator?.PrepareForCardInfo(blocks, names[0]);
                }
            }
        }

        #endregion

        private string GetZoneName(ZoneType zone)
        {
            return Strings.GetZoneName(zone);
        }

        private int ParseZoneId(string name)
        {
            var match = Regex.Match(name, @"ZoneId:\s*#(\d+)");
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }

        private int ParseOwnerId(string name)
        {
            var match = Regex.Match(name, @"OwnerId:\s*#(\d+)");
            return match.Success ? int.Parse(match.Groups[1].Value) : 0;
        }
    }

    /// <summary>
    /// Types of zones in the duel scene.
    /// </summary>
    public enum ZoneType
    {
        Hand,
        Battlefield,
        Graveyard,
        Exile,
        Stack,
        Library,
        Command,
        OpponentHand,
        OpponentGraveyard,
        OpponentLibrary,
        OpponentExile,
        OpponentCommand,
        Browser
    }

    /// <summary>
    /// Information about a zone including its cards.
    /// </summary>
    public class ZoneInfo
    {
        public ZoneType Type { get; set; }
        public GameObject Holder { get; set; }
        public int ZoneId { get; set; }
        public int OwnerId { get; set; }
        public List<GameObject> Cards { get; set; } = new List<GameObject>();
    }
}
