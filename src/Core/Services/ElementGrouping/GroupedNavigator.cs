using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using MelonLoader;
using AccessibleArena.Core.Interfaces;
using AccessibleArena.Core.Models;
using AccessibleArena.Core.Utils;

namespace AccessibleArena.Core.Services.ElementGrouping
{
    /// <summary>
    /// Navigation level for hierarchical menu navigation.
    /// </summary>
    public enum NavigationLevel
    {
        /// <summary>Navigating between groups</summary>
        GroupList,
        /// <summary>Navigating within a single group</summary>
        InsideGroup
    }

    /// <summary>
    /// Represents a navigable UI element with its group assignment.
    /// </summary>
    public struct GroupedElement
    {
        public GameObject GameObject { get; set; }
        public string Label { get; set; }
        public UIElementClassifier.ElementRole Role { get; set; }
        public ElementGroup Group { get; set; }
        /// <summary>
        /// For deck elements, the name of the folder they belong to (e.g., "Meine Decks", "Starterdecks").
        /// Null for non-deck elements.
        /// </summary>
        public string FolderName { get; set; }
        /// <summary>
        /// If set, this element represents a nested subgroup entry (e.g., Objectives within Progress).
        /// Entering this element will navigate into the subgroup.
        /// </summary>
        public ElementGroup? SubgroupType { get; set; }
    }

    /// <summary>
    /// Represents a group of elements for hierarchical navigation.
    /// </summary>
    public struct ElementGroupInfo
    {
        public ElementGroup Group { get; set; }
        public string DisplayName { get; set; }
        public List<GroupedElement> Elements { get; set; }
        public int Count => Elements?.Count ?? 0;
        /// <summary>
        /// For folder groups, the toggle GameObject to activate when entering this group.
        /// </summary>
        public GameObject FolderToggle { get; set; }
        /// <summary>
        /// Whether this is a dynamically created folder group.
        /// </summary>
        public bool IsFolderGroup { get; set; }
        /// <summary>
        /// Whether this is a standalone element shown at group level (e.g., Primary action buttons).
        /// Standalone elements are directly activatable without entering a group.
        /// </summary>
        public bool IsStandaloneElement { get; set; }
    }

    /// <summary>
    /// Provides two-level hierarchical navigation for menus.
    /// Groups → Elements within groups.
    /// Used by GeneralMenuNavigator to provide better accessibility.
    /// </summary>
    public class GroupedNavigator
    {
        private readonly IAnnouncementService _announcer;
        private readonly ElementGroupAssigner _groupAssigner;

        private List<ElementGroupInfo> _groups = new List<ElementGroupInfo>();
        private int _currentGroupIndex = -1;
        private int _currentElementIndex = -1;
        private NavigationLevel _navigationLevel = NavigationLevel.GroupList;

        // ---------------------------------------------------------------------
        // _pending* flags — one-shot auto-entry / restore hints.
        //
        // Invariant for every _pending* field below:
        //   1. Producer: a public Request*() method (or an external helper) sets the
        //      flag to indicate "on the next rescan, auto-enter X" or
        //      "after rebuilding groups, restore cursor to Y".
        //   2. Consumer: the flag is read and CLEARED inside OrganizeIntoGroups
        //      (or its post-processing loop). The consumer is the only site
        //      that resets the flag — do not clear it from anywhere else.
        //   3. Lifetime: strictly one rescan. If the requested state is no
        //      longer reachable (e.g. the target group doesn't exist after
        //      rebuild), the consumer still clears the flag so it doesn't
        //      leak into a later rescan.
        //
        // Keep new _pending* fields in this block and document their specific
        // producer/consumer pair in the individual XML-doc, same as below.
        // ---------------------------------------------------------------------

        /// <summary>
        /// Folder name to auto-enter after a rescan. Set when entering a folder group,
        /// checked and cleared by OrganizeIntoGroups after rebuilding.
        /// </summary>
        private string _pendingFolderEntry = null;

        /// <summary>
        /// When true, auto-enter PlayBladeTabs group after next OrganizeIntoGroups.
        /// Set when PlayBlade opens.
        /// </summary>
        private bool _pendingPlayBladeTabsEntry = false;

        /// <summary>
        /// When true, auto-enter PlayBladeContent group after next OrganizeIntoGroups.
        /// Set when a PlayBlade tab is activated.
        /// </summary>
        private bool _pendingPlayBladeContentEntry = false;
        private int _pendingPlayBladeContentEntryIndex = -1;

        /// <summary>
        /// When true, auto-enter PlayBladeFolders group after next OrganizeIntoGroups.
        /// Set when a play mode is activated in PlayBlade context.
        /// </summary>
        private bool _pendingFoldersEntry = false;
        private string _pendingFoldersEntryRestoreFolder = null;

        /// <summary>
        /// When true, auto-enter PlayBladeEventFilters group after next OrganizeIntoGroups.
        /// Set when the Events tab is activated, or when Backspace exits the event tile list.
        /// </summary>
        private bool _pendingPlayBladeEventFiltersEntry = false;
        private int _pendingPlayBladeEventFiltersEntryIndex = -1;

        /// <summary>
        /// Last selected filter chip index in PlayBladeEventFilters (for Backspace position
        /// restore from the event tile list back to the filter row).
        /// </summary>
        private int _lastEventFilterIndex = -1;

        /// <summary>
        /// Position to restore when the PlayBlade reopens after a transient close —
        /// e.g. the user activated an event tile, the game closed the blade to show the
        /// event page, and now the user has dismissed the event page and the blade is back.
        /// Unlike <see cref="_pendingGroupRestore"/>, this slot SURVIVES the
        /// <see cref="SetPlayBladeContext(bool)"/> false-side clear, because the standard
        /// restore mechanism is intentionally wiped on blade close to avoid bleed between
        /// blade sessions. Single-shot: cleared on successful restoration and on user-
        /// initiated blade close (via <see cref="ClearBladeReopenRestore"/>).
        /// </summary>
        private ElementGroup? _bladeReopenRestoreGroup = null;
        private string _bladeReopenRestoreDisplayName = null;
        private int _bladeReopenRestoreElementIndex = -1;

        /// <summary>
        /// Specific folder name to auto-enter after entering PlayBladeFolders.
        /// Set when user selects a folder from the folders list.
        /// </summary>
        private string _pendingSpecificFolderEntry = null;

        /// <summary>
        /// Whether we're currently in a PlayBlade context (blade is open).
        /// Set by PlayBladeNavigationHelper when blade opens/closes.
        /// Used to determine whether to create PlayBladeFolders wrapper group.
        /// </summary>
        private bool _isPlayBladeContext = false;

        /// <summary>
        /// True while the navigator sits inside a group only because OrganizeIntoGroups found a
        /// single group and auto-entered it. AddVirtualGroup uses it to step back to the group
        /// list when a second group appears (event page: lone pay button + Info/Rewards).
        /// </summary>
        private bool _autoEnteredSingleGroup = false;

        /// <summary>
        /// Whether we're currently in a Challenge context (Direct/Friend Challenge screen).
        /// Set by ChallengeNavigationHelper when challenge opens/closes.
        /// Used to determine whether to create PlayBladeFolders wrapper group for deck selection.
        /// </summary>
        private bool _isChallengeContext = false;

        /// <summary>
        /// When true, auto-enter ChallengeMain group after next OrganizeIntoGroups.
        /// Set when challenge opens or when returning from deck selection.
        /// </summary>
        private bool _pendingChallengeMainEntry = false;

        /// <summary>
        /// Specific element index to restore when entering ChallengeMain.
        /// Used by spinner rescan to preserve position.
        /// </summary>
        private int _pendingChallengeMainEntryIndex = -1;

        /// <summary>
        /// Reference to the FindMatch game tab for proxy clicking when not active.
        /// Stored when building PlayBladeTabs so virtual queue type entries can activate it.
        /// </summary>
        private GameObject _findMatchTabObject = null;

        /// <summary>
        /// Pending queue type to activate after FindMatch becomes active.
        /// Set when user enters a virtual queue type entry and FindMatch blade is not yet open.
        /// </summary>
        private string _pendingQueueTypeActivation = null;

        /// <summary>
        /// Whether post-organize processing requires a follow-up rescan.
        /// Set when a pending queue type activation clicks a real tab that changes content.
        /// </summary>
        public bool NeedsFollowUpRescan { get; private set; }

        /// <summary>
        /// Last selected queue type tab index in PlayBladeTabs (for Backspace position restore).
        /// </summary>
        private int _lastQueueTypeTabIndex = -1;

        /// <summary>
        /// Initial element index to use when entering PlayBladeTabs (for position restore).
        /// When >= 0, overrides the default 0 index on PlayBladeTabs auto-entry.
        /// </summary>
        private int _pendingPlayBladeTabsEntryIndex = -1;

        /// <summary>
        /// Group type to restore after rescan. Set by SaveCurrentGroupForRestore(),
        /// cleared after OrganizeIntoGroups attempts restoration.
        /// </summary>
        private ElementGroup? _pendingGroupRestore = null;

        /// <summary>
        /// Navigation level to restore after rescan.
        /// </summary>
        private NavigationLevel _pendingLevelRestore = NavigationLevel.GroupList;

        /// <summary>
        /// Display name of the group to restore. Used to distinguish folder groups that share
        /// the same ElementGroup type (e.g., "My Decks" and "Starter Decks" are both Content).
        /// </summary>
        private string _pendingGroupRestoreDisplayName = null;

        /// <summary>
        /// Element index within group to restore after rescan.
        /// Used to preserve position when activating deck builder cards.
        /// </summary>
        private int _pendingElementIndexRestore = -1;

        /// <summary>
        /// Subgroup type to restore after rescan (null if not inside a subgroup).
        /// </summary>
        private ElementGroup? _pendingSubgroupRestore = null;

        /// <summary>
        /// Element index within subgroup to restore after rescan.
        /// </summary>
        private int _pendingSubgroupElementIndexRestore = -1;

        /// <summary>
        /// Stores subgroup elements (e.g., Objectives) that are nested within another group.
        /// Key is the subgroup type, value is the list of elements in that subgroup.
        /// </summary>
        private Dictionary<ElementGroup, List<GroupedElement>> _subgroupElements = new Dictionary<ElementGroup, List<GroupedElement>>();

        /// <summary>
        /// When inside a subgroup, tracks which subgroup we're in.
        /// Null when not inside a subgroup.
        /// </summary>
        private ElementGroup? _currentSubgroup = null;

        /// <summary>
        /// When inside a subgroup, tracks the parent group index to return to on backspace.
        /// </summary>
        private int _subgroupParentIndex = -1;

        /// <summary>
        /// Whether grouped navigation is currently active.
        /// </summary>
        public bool IsActive => _groups.Count > 0;

        /// <summary>
        /// Current navigation level (groups or inside a group).
        /// </summary>
        public NavigationLevel Level => _navigationLevel;

        /// <summary>
        /// Current group index.
        /// </summary>
        public int CurrentGroupIndex => _currentGroupIndex;

        /// <summary>
        /// Current element index within the current group.
        /// </summary>
        public int CurrentElementIndex => _currentElementIndex;

        /// <summary>
        /// Gets the current group info, or null if invalid.
        /// </summary>
        public ElementGroupInfo? CurrentGroup =>
            _currentGroupIndex >= 0 && _currentGroupIndex < _groups.Count
                ? _groups[_currentGroupIndex]
                : null;

        /// <summary>
        /// Gets the current element, or null if not inside a group or invalid.
        /// Handles subgroups - returns subgroup element when inside a subgroup.
        /// </summary>
        public GroupedElement? CurrentElement => GetCurrentElement();

        /// <summary>
        /// Get the current element, handling subgroups.
        /// </summary>
        private GroupedElement? GetCurrentElement()
        {
            if (_navigationLevel != NavigationLevel.InsideGroup)
                return null;

            // If inside a subgroup, return subgroup element
            if (_currentSubgroup.HasValue)
            {
                var subElements = GetCurrentSubgroupElements();
                if (subElements == null || _currentElementIndex < 0 || _currentElementIndex >= subElements.Count)
                    return null;
                return subElements[_currentElementIndex];
            }

            // Normal group element
            var group = CurrentGroup;
            if (group == null || _currentElementIndex < 0 || _currentElementIndex >= group.Value.Count)
                return null;

            return group.Value.Elements[_currentElementIndex];
        }

        /// <summary>
        /// Get the count of elements at the current navigation level (handles subgroups).
        /// </summary>
        private int GetCurrentElementCount()
        {
            if (_currentSubgroup.HasValue)
            {
                var subElements = GetCurrentSubgroupElements();
                return subElements?.Count ?? 0;
            }

            var group = CurrentGroup;
            return group?.Count ?? 0;
        }

        /// <summary>
        /// Whether the current group is a standalone element (directly activatable at group level).
        /// </summary>
        public bool IsCurrentGroupStandalone =>
            CurrentGroup.HasValue && CurrentGroup.Value.IsStandaloneElement;

        /// <summary>
        /// Get the standalone element's GameObject if current group is standalone.
        /// </summary>
        public GameObject GetStandaloneElement()
        {
            if (!IsCurrentGroupStandalone) return null;
            var group = CurrentGroup;
            if (!group.HasValue || group.Value.Elements.Count == 0) return null;
            return group.Value.Elements[0].GameObject;
        }

        /// <summary>
        /// The GameObject the cursor is on: the current element inside a group, or —
        /// at GroupList level, where CurrentElement is null — the standalone group's
        /// element, since standalone groups are activated at group level.
        /// </summary>
        public GameObject CurrentObject =>
            CurrentElement?.GameObject ?? GetStandaloneElement();

        /// <summary>
        /// Total number of groups.
        /// </summary>
        public int GroupCount => _groups.Count;

        public GroupedNavigator(IAnnouncementService announcer, ElementGroupAssigner groupAssigner)
        {
            _announcer = announcer;
            _groupAssigner = groupAssigner;
        }

        /// <summary>
        /// Request auto-entry into PlayBladeTabs group after next rescan.
        /// Call when PlayBlade opens.
        /// Does NOT override a pending content entry (tab was just clicked).
        /// Optionally restores position to the last queue type tab index.
        /// </summary>
        public void RequestPlayBladeTabsEntry()
        {
            // Don't override a deeper-level entry already pending — tab click or
            // chip click that triggered a blade Hide/Show would otherwise reset
            // the cursor to the tab row.
            if (_pendingPlayBladeContentEntry)
            {
                Log.Msg("GroupedNavigator", "Skipping PlayBladeTabs entry - content entry already pending");
                return;
            }
            if (_pendingPlayBladeEventFiltersEntry)
            {
                Log.Msg("GroupedNavigator", "Skipping PlayBladeTabs entry - event filters entry already pending");
                return;
            }
            _pendingPlayBladeTabsEntry = true;
            // Restore position to last queue type tab if available
            _pendingPlayBladeTabsEntryIndex = _lastQueueTypeTabIndex >= 0 ? _lastQueueTypeTabIndex : -1;
            Log.Msg("GroupedNavigator", $"Requested PlayBladeTabs auto-entry (index: {_pendingPlayBladeTabsEntryIndex})");
        }

        /// <summary>
        /// Request auto-entry into PlayBladeContent group after next rescan.
        /// Call when a PlayBlade tab is activated.
        /// </summary>
        public void RequestPlayBladeContentEntry()
        {
            _pendingPlayBladeContentEntry = true;
            _pendingPlayBladeContentEntryIndex = -1; // Start at 0
            _pendingPlayBladeTabsEntry = false; // Clear tabs flag
            _pendingPlayBladeEventFiltersEntry = false; // Clear filters flag
            Log.Msg("GroupedNavigator", "Requested PlayBladeContent auto-entry");
        }

        /// <summary>
        /// Request auto-entry into PlayBladeContent group at a specific element index.
        /// Used by spinner rescan to restore the user's position on their stepper.
        /// </summary>
        public void RequestPlayBladeContentEntryAtIndex(int elementIndex)
        {
            _pendingPlayBladeContentEntry = true;
            _pendingPlayBladeContentEntryIndex = elementIndex;
            _pendingPlayBladeTabsEntry = false;
            _pendingPlayBladeEventFiltersEntry = false;
            Log.Msg("GroupedNavigator", $"Requested PlayBladeContent auto-entry at index {elementIndex}");
        }

        /// <summary>
        /// Request auto-entry into PlayBladeEventFilters group after next rescan.
        /// Call when the Events tab is activated (initial drill-in) or when Backspace
        /// exits the event tile list. Position is restored to the last-selected filter
        /// chip via <see cref="StoreLastEventFilterIndex"/>, falling back to 0.
        /// </summary>
        public void RequestPlayBladeEventFiltersEntry()
        {
            _pendingPlayBladeEventFiltersEntry = true;
            _pendingPlayBladeEventFiltersEntryIndex = _lastEventFilterIndex;
            _pendingPlayBladeTabsEntry = false;
            _pendingPlayBladeContentEntry = false;
            _pendingFoldersEntry = false;
            Log.Msg("GroupedNavigator", $"Requested PlayBladeEventFilters auto-entry (index: {_pendingPlayBladeEventFiltersEntryIndex})");
        }

        /// <summary>
        /// Store the current element index as the last selected event filter chip position.
        /// Used for Backspace position restore from event tiles back to filter chips.
        /// </summary>
        public void StoreLastEventFilterIndex()
        {
            _lastEventFilterIndex = _currentElementIndex;
            Log.Msg("GroupedNavigator", $"Stored last event filter index: {_lastEventFilterIndex}");
        }

        /// <summary>
        /// Capture the current group + element position so it can be restored the next time
        /// the PlayBlade reopens. Call this just before triggering an action that closes the
        /// blade temporarily (event tile activation → event page). Unlike
        /// <see cref="SaveCurrentGroupForRestore"/>, this state outlives the
        /// <see cref="SetPlayBladeContext(bool)"/> false-side clear.
        /// </summary>
        public void SaveBladeReopenRestore()
        {
            if (_currentGroupIndex >= 0 && _currentGroupIndex < _groups.Count
                && _navigationLevel == NavigationLevel.InsideGroup)
            {
                _bladeReopenRestoreGroup = _groups[_currentGroupIndex].Group;
                _bladeReopenRestoreDisplayName = _groups[_currentGroupIndex].DisplayName;
                _bladeReopenRestoreElementIndex = _currentElementIndex;
                Log.Msg("GroupedNavigator", $"Saved blade-reopen restore: {_bladeReopenRestoreGroup} ('{_bladeReopenRestoreDisplayName}') at index {_bladeReopenRestoreElementIndex}");
            }
        }

        /// <summary>
        /// Drop any pending blade-reopen restore. Call when the user genuinely exits the
        /// PlayBlade (e.g. Backspace at PlayBladeTabs → CloseBlade) so the stale position
        /// from a prior session doesn't leak into the next open.
        /// </summary>
        public void ClearBladeReopenRestore()
        {
            if (_bladeReopenRestoreGroup.HasValue)
                Log.Msg("GroupedNavigator", $"Cleared blade-reopen restore (was: {_bladeReopenRestoreGroup})");
            _bladeReopenRestoreGroup = null;
            _bladeReopenRestoreDisplayName = null;
            _bladeReopenRestoreElementIndex = -1;
        }

        /// <summary>
        /// Request auto-entry into PlayBladeFolders group after next rescan.
        /// Call when a play mode is activated in PlayBlade context.
        /// </summary>
        public void RequestFoldersEntry(string restoreToFolder = null)
        {
            _pendingFoldersEntry = true;
            _pendingFoldersEntryRestoreFolder = restoreToFolder;
            _pendingPlayBladeContentEntry = false;
            _pendingPlayBladeTabsEntry = false;
            _pendingPlayBladeEventFiltersEntry = false;
            Log.Msg("GroupedNavigator", $"Requested PlayBladeFolders auto-entry{(restoreToFolder != null ? $" (restore to: {restoreToFolder})" : "")}");
        }

        /// <summary>
        /// Request auto-entry into a specific folder after next rescan.
        /// Call when user selects a folder from the PlayBladeFolders list.
        /// </summary>
        public void RequestSpecificFolderEntry(string folderName)
        {
            _pendingSpecificFolderEntry = folderName;
            _pendingFoldersEntry = false;
            _pendingPlayBladeContentEntry = false;
            _pendingPlayBladeTabsEntry = false;
            _pendingPlayBladeEventFiltersEntry = false;
            Log.Msg("GroupedNavigator", $"Requested specific folder auto-entry: {folderName}");
        }

        /// <summary>
        /// Set pending queue type activation after FindMatch tab is clicked.
        /// The queue type tab will be clicked on the next rescan when it becomes available.
        /// </summary>
        public void SetPendingQueueTypeActivation(string queueType)
        {
            _pendingQueueTypeActivation = queueType;
            Log.Msg("GroupedNavigator", $"Set pending queue type activation: {queueType}");
        }

        /// <summary>
        /// Get the FindMatch tab GameObject for proxy clicking.
        /// Returns the stored reference from the last PlayBladeTabs build.
        /// </summary>
        public GameObject GetFindMatchTabObject()
        {
            return _findMatchTabObject;
        }

        /// <summary>
        /// Store the current element index as the last queue type tab position.
        /// Used for Backspace position restore from PlayBladeContent back to tabs.
        /// </summary>
        public void StoreLastQueueTypeTabIndex()
        {
            _lastQueueTypeTabIndex = _currentElementIndex;
            Log.Msg("GroupedNavigator", $"Stored last queue type tab index: {_lastQueueTypeTabIndex}");
        }

        /// <summary>
        /// Set whether we're in a PlayBlade context.
        /// Call when PlayBlade opens (true) or closes (false).
        /// </summary>
        public void SetPlayBladeContext(bool isActive)
        {
            _isPlayBladeContext = isActive;

            // When blade closes, clear stale restore state but NOT the auto-entry flags
            // The auto-entry flags (content, folders, etc.) may have just been set by a tab/mode activation
            // and are needed for the brief close/open cycle that happens during tab switching
            if (!isActive)
            {
                // Clear group restore so stale state doesn't overwrite auto-entries on reopen.
                ClearPendingGroupRestore();
                Log.Msg("GroupedNavigator", $"PlayBlade context set to: {isActive} - cleared group restore");
            }
            else
            {
                Log.Msg("GroupedNavigator", $"PlayBlade context set to: {isActive}");
            }
        }

        /// <summary>
        /// Whether we're currently in a PlayBlade context.
        /// </summary>
        public bool IsPlayBladeContext => _isPlayBladeContext;

        /// <summary>
        /// Whether we're currently in a Challenge context.
        /// </summary>
        public bool IsChallengeContext => _isChallengeContext;

        /// <summary>
        /// Set whether we're in a Challenge context.
        /// Call when challenge screen opens (true) or closes (false).
        /// </summary>
        public void SetChallengeContext(bool isActive)
        {
            _isChallengeContext = isActive;

            if (!isActive)
            {
                _pendingChallengeMainEntry = false;
                _pendingChallengeMainEntryIndex = -1;
                ClearPendingGroupRestore();
                Log.Msg("GroupedNavigator", $"Challenge context set to: {isActive} - cleared pending state");
            }
            else
            {
                Log.Msg("GroupedNavigator", $"Challenge context set to: {isActive}");
            }
        }

        /// <summary>
        /// Request auto-entry into ChallengeMain group after next rescan.
        /// Call when challenge opens or when returning from deck selection.
        /// </summary>
        public void RequestChallengeMainEntry()
        {
            _pendingChallengeMainEntry = true;
            _pendingChallengeMainEntryIndex = -1;
            _pendingPlayBladeTabsEntry = false;
            _pendingPlayBladeContentEntry = false;
            _pendingFoldersEntry = false;
            Log.Msg("GroupedNavigator", "Requested ChallengeMain auto-entry");
        }

        /// <summary>
        /// Request auto-entry into ChallengeMain group at a specific element index.
        /// Used by spinner rescan to restore the user's position on their stepper.
        /// </summary>
        public void RequestChallengeMainEntryAtIndex(int elementIndex)
        {
            _pendingChallengeMainEntry = true;
            _pendingChallengeMainEntryIndex = elementIndex;
            _pendingPlayBladeTabsEntry = false;
            _pendingPlayBladeContentEntry = false;
            _pendingFoldersEntry = false;
            Log.Msg("GroupedNavigator", $"Requested ChallengeMain auto-entry at index {elementIndex}");
        }

        /// <summary>
        /// Save the current group state for restoration after rescan.
        /// Call this before triggering a rescan to preserve the user's position.
        /// </summary>
        public void SaveCurrentGroupForRestore()
        {
            if (_currentGroupIndex >= 0 && _currentGroupIndex < _groups.Count)
            {
                _pendingGroupRestore = _groups[_currentGroupIndex].Group;
                _pendingGroupRestoreDisplayName = _groups[_currentGroupIndex].DisplayName;
                _pendingLevelRestore = _navigationLevel;

                // Save subgroup state if inside one
                _pendingSubgroupRestore = _currentSubgroup;
                if (_currentSubgroup.HasValue)
                {
                    // Inside a subgroup: _currentElementIndex is the subgroup element index.
                    // For the parent group, store -1 (restore will find the subgroup entry).
                    _pendingSubgroupElementIndexRestore = _currentElementIndex;
                    _pendingElementIndexRestore = -1;
                }
                else
                {
                    _pendingElementIndexRestore = _currentElementIndex;
                    _pendingSubgroupElementIndexRestore = -1;
                }

                string subgroupInfo = _currentSubgroup.HasValue
                    ? $", subgroup: {_currentSubgroup.Value}, subgroupIndex: {_pendingSubgroupElementIndexRestore}"
                    : "";
                Log.Msg("GroupedNavigator", $"Saved group for restore: {_pendingGroupRestore} ('{_pendingGroupRestoreDisplayName}'), level: {_pendingLevelRestore}, elementIndex: {_pendingElementIndexRestore}{subgroupInfo}");
            }
            else
            {
                ClearPendingGroupRestore();
            }
        }

        /// <summary>
        /// Whether a group restore is already pending.
        /// </summary>
        public bool HasPendingRestore => _pendingGroupRestore.HasValue;

        /// <summary>
        /// True if the last OrganizeIntoGroups successfully restored position.
        /// Checked by PerformRescan to skip redundant screen announcements.
        /// </summary>
        public bool PositionWasRestored { get; private set; }

        /// <summary>
        /// Reset the pending element index to 0 (start of group).
        /// Call after SaveCurrentGroupForRestore() when you want to restore the group but not the position.
        /// </summary>
        public void ResetPendingElementIndex()
        {
            _pendingElementIndexRestore = 0;
        }

        /// <summary>
        /// Set the element index to restore to after the next rescan (clamped to the
        /// restored group's size). Call after SaveCurrentGroupForRestore() when the
        /// target position is known in advance (e.g. a Ctrl+Page section jump that
        /// lands on a different collection page).
        /// </summary>
        public void SetPendingElementIndex(int index)
        {
            _pendingElementIndexRestore = Math.Max(0, index);
        }

        /// <summary>
        /// Clear the pending group restore (use when you don't want to restore after rescan).
        /// </summary>
        public void ClearPendingGroupRestore()
        {
            _pendingGroupRestore = null;
            _pendingGroupRestoreDisplayName = null;
            _pendingLevelRestore = NavigationLevel.GroupList;
            _pendingElementIndexRestore = -1;
            _pendingSubgroupRestore = null;
            _pendingSubgroupElementIndexRestore = -1;
        }

        /// <summary>
        /// Organize discovered elements into groups.
        /// Call this after DiscoverElements() populates the raw element list.
        /// Supports folder-based grouping for Decks screen.
        /// </summary>
        public void OrganizeIntoGroups(IEnumerable<(GameObject obj, string label, UIElementClassifier.ElementRole role)> elements)
        {
            _groups.Clear();
            _currentGroupIndex = -1;
            _currentElementIndex = -1;
            _navigationLevel = NavigationLevel.GroupList;
            PositionWasRestored = false;
            _currentSubgroup = null;

            // First pass: identify folder toggles and their names
            var folderToggles = new Dictionary<string, GameObject>(); // folderName -> toggle GameObject
            var folderDecks = new Dictionary<string, List<GroupedElement>>(); // folderName -> decks in that folder
            var folderExtraElements = new List<GroupedElement>(); // non-folder, non-deck elements assigned to PlayBladeFolders (e.g. NewDeck, EditDeck)
            var nonFolderElements = new Dictionary<ElementGroup, List<GroupedElement>>(); // standard groups

            foreach (var (obj, label, role) in elements)
            {
                if (obj == null) continue;

                // Skip Tag buttons (quantity indicators like "4x" in deck list)
                if (obj.name == "CustomButton - Tag")
                    continue;

                var group = _groupAssigner.DetermineGroup(obj);

                // Skip elements that should be hidden from navigation
                if (group == ElementGroup.Unknown)
                    continue;

                // Check if this is a folder toggle
                if (ElementGroupAssigner.IsFolderToggle(obj))
                {
                    string folderName = ElementGroupAssigner.GetFolderNameFromToggle(obj);
                    if (!string.IsNullOrEmpty(folderName) && !folderToggles.ContainsKey(folderName))
                    {
                        folderToggles[folderName] = obj;
                        folderDecks[folderName] = new List<GroupedElement>();
                        Log.Msg("GroupedNavigator", $"Found folder toggle: {folderName}");
                    }
                    continue; // Don't add folder toggles as navigable elements
                }

                // Check if this is a deck element
                if (ElementGroupAssigner.IsDeckElement(obj))
                {
                    string folderName = ElementGroupAssigner.GetFolderNameForDeck(obj);
                    if (!string.IsNullOrEmpty(folderName))
                    {
                        // Ensure folder exists in our tracking
                        if (!folderDecks.ContainsKey(folderName))
                            folderDecks[folderName] = new List<GroupedElement>();

                        folderDecks[folderName].Add(new GroupedElement
                        {
                            GameObject = obj,
                            Label = label,
                            Role = role,
                            Group = group,
                            FolderName = folderName
                        });
                        continue; // Don't add to standard Content group
                    }
                }

                // PlayBladeFolders extra elements (NewDeck, EditDeck) - collect separately
                // These are added to the folder group alongside folder toggles
                if (group == ElementGroup.PlayBladeFolders)
                {
                    folderExtraElements.Add(new GroupedElement
                    {
                        GameObject = obj,
                        Label = label,
                        Role = role,
                        Group = group
                    });
                    continue;
                }

                // Standard element - add to its group
                var groupedElement = new GroupedElement
                {
                    GameObject = obj,
                    Label = label,
                    Role = role,
                    Group = group
                };

                if (!nonFolderElements.ContainsKey(group))
                    nonFolderElements[group] = new List<GroupedElement>();

                nonFolderElements[group].Add(groupedElement);
            }

            // Extract subgroups (e.g., Objectives) and store separately
            _subgroupElements.Clear();
            if (nonFolderElements.TryGetValue(ElementGroup.Objectives, out var objectivesElements) && objectivesElements.Count > 0)
            {
                _subgroupElements[ElementGroup.Objectives] = new List<GroupedElement>(objectivesElements);
                nonFolderElements.Remove(ElementGroup.Objectives);
                Log.Msg("GroupedNavigator", $"Stored {objectivesElements.Count} objectives as subgroup");
            }

            // Build ordered group list
            // Note: PlayBladeTabs comes before PlayBladeContent so tabs are shown first
            var groupOrder = new[]
            {
                ElementGroup.Play,
                ElementGroup.Progress,
                // Objectives is handled as a subgroup within Progress, not top-level
                ElementGroup.Social,
                ElementGroup.Primary,
                ElementGroup.Content,
                ElementGroup.Settings,
                ElementGroup.Filters,
                ElementGroup.Secondary,
                ElementGroup.Popup,
                ElementGroup.FriendsPanel,
                ElementGroup.FriendsPanelChallenge,
                ElementGroup.FriendsPanelAddFriend,
                ElementGroup.FriendSectionFriends,
                ElementGroup.FriendSectionIncoming,
                ElementGroup.FriendSectionOutgoing,
                ElementGroup.FriendSectionBlocked,
                ElementGroup.FriendsPanelProfile,
                ElementGroup.MailboxList,
                ElementGroup.MailboxContent,
                ElementGroup.PlayBladeTabs,
                ElementGroup.PlayBladeEventFilters,
                ElementGroup.PlayBladeContent,
                ElementGroup.ChallengeMain,
                ElementGroup.SettingsMenu,
                ElementGroup.NPE,
                ElementGroup.DeckBuilderCollection,
                ElementGroup.DeckBuilderSideboard,
                ElementGroup.DeckBuilderDeckList,
                ElementGroup.Unknown
            };

            // Add standard groups (except Content if we have folders)
            bool hasFolders = folderDecks.Values.Any(list => list.Count > 0);

            foreach (var groupType in groupOrder)
            {
                // Note: We no longer skip Content when hasFolders is true.
                // Deck elements in folders are already excluded from nonFolderElements (they hit 'continue' earlier).
                // Content may still have non-deck elements (dropdowns, color filters, buttons) that should be accessible.

                if (nonFolderElements.TryGetValue(groupType, out var elementList) && elementList.Count > 0)
                {
                    // Primary and Content elements become standalone items at group level
                    // Note: Play is a regular group (not standalone) containing all play-related elements
                    if (groupType == ElementGroup.Primary || groupType == ElementGroup.Content)
                    {
                        foreach (var element in elementList)
                        {
                            _groups.Add(new ElementGroupInfo
                            {
                                Group = groupType,
                                DisplayName = element.Label, // Use element's label as display name
                                Elements = new List<GroupedElement> { element },
                                IsFolderGroup = false,
                                FolderToggle = null,
                                IsStandaloneElement = true
                            });
                        }
                    }
                    else if (elementList.Count == 1 && !groupType.IsFriendSectionGroup() && !groupType.IsDeckBuilderCardGroup())
                    {
                        // Single element - show standalone instead of creating a group
                        // Exception: Friend section groups always show as proper groups
                        // (section name provides context, left/right sub-navigation for actions)
                        // Exception: Deck builder card groups always show as proper groups
                        // (group name like "Sideboard" / "Deck List" provides essential context)
                        _groups.Add(new ElementGroupInfo
                        {
                            Group = groupType,
                            DisplayName = elementList[0].Label,
                            Elements = elementList,
                            IsFolderGroup = false,
                            FolderToggle = null,
                            IsStandaloneElement = true
                        });
                    }
                    else
                    {
                        // For Progress group, add Objectives as a subgroup entry if we have objectives
                        if (groupType == ElementGroup.Progress && _subgroupElements.TryGetValue(ElementGroup.Objectives, out var objectives) && objectives.Count > 0)
                        {
                            // Create a copy of the element list and add Objectives subgroup entry
                            var elementsWithSubgroup = new List<GroupedElement>(elementList);
                            elementsWithSubgroup.Add(new GroupedElement
                            {
                                GameObject = null, // No physical object, this is a virtual entry
                                Label = Strings.ObjectivesEntry(Strings.ItemCount(objectives.Count)),
                                Group = ElementGroup.Progress,
                                SubgroupType = ElementGroup.Objectives
                            });

                            _groups.Add(new ElementGroupInfo
                            {
                                Group = groupType,
                                DisplayName = groupType.GetDisplayName(),
                                Elements = elementsWithSubgroup,
                                IsFolderGroup = false,
                                FolderToggle = null,
                                IsStandaloneElement = false
                            });
                        }
                        else
                        {
                            _groups.Add(new ElementGroupInfo
                            {
                                Group = groupType,
                                DisplayName = groupType.GetDisplayName(),
                                Elements = elementList,
                                IsFolderGroup = false,
                                FolderToggle = null,
                                IsStandaloneElement = false
                            });
                        }
                    }
                }
            }

            // Add folder groups
            // In PlayBlade context: Create a single PlayBladeFolders group containing folder selectors
            // Outside PlayBlade: Each folder becomes its own group (current behavior for Decks screen)
            if ((_isPlayBladeContext || _isChallengeContext) && folderToggles.Count > 0)
            {
                // Create folder selector elements for the PlayBladeFolders group
                var folderSelectors = new List<GroupedElement>();
                foreach (var kvp in folderToggles.OrderBy(x => x.Key))
                {
                    string folderName = kvp.Key;
                    var toggle = kvp.Value;
                    int deckCount = folderDecks.TryGetValue(folderName, out var decks) ? decks.Count : 0;

                    folderSelectors.Add(new GroupedElement
                    {
                        GameObject = toggle,
                        Label = Models.Strings.FolderDecks(folderName, deckCount),
                        Group = ElementGroup.PlayBladeFolders,
                        FolderName = folderName
                    });
                }

                // Append extra elements (NewDeck, EditDeck) after folder toggles
                if (folderExtraElements.Count > 0)
                    folderSelectors.AddRange(folderExtraElements);

                if (folderSelectors.Count > 0)
                {
                    _groups.Add(new ElementGroupInfo
                    {
                        Group = ElementGroup.PlayBladeFolders,
                        DisplayName = ElementGroup.PlayBladeFolders.GetDisplayName(),
                        Elements = folderSelectors,
                        IsFolderGroup = false,
                        FolderToggle = null,
                        IsStandaloneElement = false
                    });
                    Log.Msg("GroupedNavigator", $"Created PlayBladeFolders group with {folderSelectors.Count} folders");
                }

                // Also create individual folder groups (hidden at top level, but needed for folder entry)
                foreach (var kvp in folderDecks.OrderBy(x => x.Key))
                {
                    string folderName = kvp.Key;
                    var deckList = kvp.Value;
                    GameObject toggle = folderToggles.TryGetValue(folderName, out var t) ? t : null;
                    if (toggle == null && deckList.Count == 0) continue;

                    _groups.Add(new ElementGroupInfo
                    {
                        Group = ElementGroup.Content,
                        DisplayName = folderName,
                        Elements = deckList,
                        IsFolderGroup = true,
                        FolderToggle = toggle,
                        IsStandaloneElement = false
                    });
                    Log.Msg("GroupedNavigator", $"Created folder group: {folderName} with {deckList.Count} decks");
                }
            }
            else
            {
                // Not in PlayBlade context: each folder becomes its own group at top level
                // NOTE: We create folder groups even when they appear empty, because the decks inside
                // may not be activeInHierarchy when the folder toggle is OFF (collapsed).
                foreach (var kvp in folderDecks.OrderBy(x => x.Key))
                {
                    string folderName = kvp.Key;
                    var deckList = kvp.Value;

                    GameObject toggle = folderToggles.TryGetValue(folderName, out var t) ? t : null;
                    if (toggle == null && deckList.Count == 0) continue;

                    _groups.Add(new ElementGroupInfo
                    {
                        Group = ElementGroup.Content,
                        DisplayName = folderName,
                        Elements = deckList,
                        IsFolderGroup = true,
                        FolderToggle = toggle,
                        IsStandaloneElement = false
                    });

                    Log.Msg("GroupedNavigator", $"Created folder group: {folderName} with {deckList.Count} decks (toggle: {(toggle != null ? "found" : "none")})");
                }
            }

            // Post-process PlayBladeTabs: inject queue type subgroup entries
            NeedsFollowUpRescan = false;
            PostProcessPlayBladeTabs();

            // Set initial position
            _autoEnteredSingleGroup = false;
            if (_groups.Count > 0)
            {
                _currentGroupIndex = 0;
                // Auto-enter only when there's a single group
                if (_groups.Count == 1)
                {
                    _navigationLevel = NavigationLevel.InsideGroup;
                    _currentElementIndex = 0;
                    _autoEnteredSingleGroup = true;
                }
            }

            // Track whether any pending auto-entry was processed.
            // When true, the group restore is skipped (auto-entries take precedence).
            bool autoEntryPerformed = false;

            // Check for pending folder entry (set by EnterGroup before rescan)
            if (!string.IsNullOrEmpty(_pendingFolderEntry))
            {
                // Find the folder and auto-enter it
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].IsFolderGroup && _groups[i].DisplayName == _pendingFolderEntry)
                    {
                        _currentGroupIndex = i;
                        _navigationLevel = NavigationLevel.InsideGroup;
                        _currentElementIndex = 0;
                        autoEntryPerformed = true;
                        Log.Msg("GroupedNavigator", $"Auto-entered pending folder: {_pendingFolderEntry} with {_groups[i].Count} items");
                        break;
                    }
                }
                _pendingFolderEntry = null; // Clear after processing
            }

            // Check for pending PlayBlade tabs entry (set when PlayBlade opens)
            if (_pendingPlayBladeTabsEntry)
            {
                _pendingPlayBladeTabsEntry = false;
                int restoreIndex = _pendingPlayBladeTabsEntryIndex;
                _pendingPlayBladeTabsEntryIndex = -1;
                // Find PlayBladeTabs group and auto-enter it
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].Group == ElementGroup.PlayBladeTabs && _groups[i].Count > 0)
                    {
                        _currentGroupIndex = i;
                        _navigationLevel = NavigationLevel.InsideGroup;
                        // Use restore index if valid, otherwise start at 0
                        int maxIdx = _groups[i].Count - 1;
                        _currentElementIndex = (restoreIndex >= 0 && restoreIndex <= maxIdx) ? restoreIndex : 0;
                        autoEntryPerformed = true;
                        Log.Msg("GroupedNavigator", $"Auto-entered PlayBladeTabs with {_groups[i].Count} items at index {_currentElementIndex}");
                        break;
                    }
                }
            }

            // Check for pending PlayBladeEventFilters entry (set when Events tab activated
            // or when Backspace exits the event tile list). Position restores to the last
            // selected filter chip; falls back to index 0 when there was no prior selection.
            if (_pendingPlayBladeEventFiltersEntry)
            {
                _pendingPlayBladeEventFiltersEntry = false;
                int requestedIndex = _pendingPlayBladeEventFiltersEntryIndex;
                _pendingPlayBladeEventFiltersEntryIndex = -1;
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].Group == ElementGroup.PlayBladeEventFilters && _groups[i].Count > 0)
                    {
                        _currentGroupIndex = i;
                        _navigationLevel = NavigationLevel.InsideGroup;
                        int maxIdx = _groups[i].Count - 1;
                        _currentElementIndex = (requestedIndex >= 0 && requestedIndex <= maxIdx) ? requestedIndex : 0;
                        autoEntryPerformed = true;
                        Log.Msg("GroupedNavigator", $"Auto-entered PlayBladeEventFilters with {_groups[i].Count} items at index {_currentElementIndex}");
                        break;
                    }
                }
            }

            // Check for pending PlayBlade content entry (set when a tab is activated or spinner rescan)
            if (_pendingPlayBladeContentEntry)
            {
                _pendingPlayBladeContentEntry = false;
                int requestedIndex = _pendingPlayBladeContentEntryIndex;
                _pendingPlayBladeContentEntryIndex = -1;
                // Find PlayBladeContent group and auto-enter it
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].Group == ElementGroup.PlayBladeContent && _groups[i].Count > 0)
                    {
                        _currentGroupIndex = i;
                        _navigationLevel = NavigationLevel.InsideGroup;
                        // Use requested index if valid, otherwise start at 0
                        int maxIdx = _groups[i].Count - 1;
                        _currentElementIndex = (requestedIndex >= 0 && requestedIndex <= maxIdx) ? requestedIndex : 0;
                        autoEntryPerformed = true;
                        Log.Msg("GroupedNavigator", $"Auto-entered PlayBladeContent with {_groups[i].Count} items at index {_currentElementIndex}");
                        break;
                    }
                }
            }

            // Check for pending ChallengeMain entry (set when challenge opens or returning from deck selection)
            if (_pendingChallengeMainEntry)
            {
                _pendingChallengeMainEntry = false;
                int requestedIndex = _pendingChallengeMainEntryIndex;
                _pendingChallengeMainEntryIndex = -1;
                // Find ChallengeMain group and auto-enter it
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].Group == ElementGroup.ChallengeMain && _groups[i].Count > 0)
                    {
                        _currentGroupIndex = i;
                        _navigationLevel = NavigationLevel.InsideGroup;
                        int maxIdx = _groups[i].Count - 1;
                        _currentElementIndex = (requestedIndex >= 0 && requestedIndex <= maxIdx) ? requestedIndex : 0;
                        autoEntryPerformed = true;
                        Log.Msg("GroupedNavigator", $"Auto-entered ChallengeMain with {_groups[i].Count} items at index {_currentElementIndex}");
                        break;
                    }
                }
            }

            // Check for pending queue type activation (set when user enters a virtual queue type entry)
            if (_pendingQueueTypeActivation != null)
            {
                string queueType = _pendingQueueTypeActivation;
                _pendingQueueTypeActivation = null;

                // Find the real queue type tab in PlayBladeTabs
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].Group != ElementGroup.PlayBladeTabs) continue;
                    for (int j = 0; j < _groups[i].Elements.Count; j++)
                    {
                        var elem = _groups[i].Elements[j];
                        if (elem.FolderName == queueType && elem.GameObject != null)
                        {
                            UIActivator.Activate(elem.GameObject);
                            _pendingPlayBladeContentEntry = true;
                            _lastQueueTypeTabIndex = j;
                            NeedsFollowUpRescan = true;
                            Log.Msg("GroupedNavigator", $"Pending queue type '{queueType}' found at index {j}, clicked and requesting content entry");
                            break;
                        }
                    }
                    break;
                }
            }

            // Check for pending PlayBladeFolders entry (set when a play mode is activated in PlayBlade)
            if (_pendingFoldersEntry)
            {
                _pendingFoldersEntry = false;
                string restoreFolder = _pendingFoldersEntryRestoreFolder;
                _pendingFoldersEntryRestoreFolder = null;
                // Find PlayBladeFolders group and auto-enter it
                bool foundFolders = false;
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].Group == ElementGroup.PlayBladeFolders)
                    {
                        if (_groups[i].Count > 0)
                        {
                            _currentGroupIndex = i;
                            _navigationLevel = NavigationLevel.InsideGroup;
                            _currentElementIndex = 0;
                            // Restore to specific folder if requested (e.g., after exiting a folder with backspace)
                            if (restoreFolder != null)
                            {
                                for (int j = 0; j < _groups[i].Elements.Count; j++)
                                {
                                    if (_groups[i].Elements[j].FolderName == restoreFolder)
                                    {
                                        _currentElementIndex = j;
                                        break;
                                    }
                                }
                            }
                            Log.Msg("GroupedNavigator", $"Auto-entered PlayBladeFolders with {_groups[i].Count} folders at index {_currentElementIndex}");
                            foundFolders = true;
                            autoEntryPerformed = true;
                        }
                        else
                        {
                            Log.Msg("GroupedNavigator", $"PlayBladeFolders group exists but is empty - cannot auto-enter");
                        }
                        break;
                    }
                }
                if (!foundFolders)
                {
                    Log.Msg("GroupedNavigator", $"PlayBladeFolders group not found - pending folders entry ignored");
                }
            }

            // Check for pending specific folder entry (set when user selects a folder from PlayBladeFolders)
            if (!string.IsNullOrEmpty(_pendingSpecificFolderEntry))
            {
                string folderName = _pendingSpecificFolderEntry;
                _pendingSpecificFolderEntry = null;
                // Find the specific folder group and auto-enter it
                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].IsFolderGroup && _groups[i].DisplayName == folderName)
                    {
                        _currentGroupIndex = i;
                        _navigationLevel = NavigationLevel.InsideGroup;
                        _currentElementIndex = 0;
                        autoEntryPerformed = true;
                        Log.Msg("GroupedNavigator", $"Auto-entered specific folder '{folderName}' with {_groups[i].Count} items");
                        break;
                    }
                }
            }

            // Blade-reopen restore: if the PlayBlade just came back from an event-page
            // round-trip (or any other transient close that captured a position via
            // SaveBladeReopenRestore), drop the cursor back where the user was. Only runs
            // when no Request*Entry already chose a position, and only inside PlayBlade —
            // the same gate the standard restore uses to avoid bleeding into other screens.
            if (!autoEntryPerformed && _isPlayBladeContext && _bladeReopenRestoreGroup.HasValue)
            {
                var targetGroup = _bladeReopenRestoreGroup.Value;
                var targetName = _bladeReopenRestoreDisplayName;
                int targetIdx = _bladeReopenRestoreElementIndex;
                ClearBladeReopenRestore(); // single-shot

                for (int i = 0; i < _groups.Count; i++)
                {
                    if (_groups[i].Group != targetGroup) continue;
                    if (targetName != null && _groups[i].DisplayName != targetName) continue;
                    if (_groups[i].Count == 0) break;

                    _currentGroupIndex = i;
                    _navigationLevel = NavigationLevel.InsideGroup;
                    int maxIdx = _groups[i].Count - 1;
                    _currentElementIndex = (targetIdx >= 0 && targetIdx <= maxIdx) ? targetIdx : 0;
                    autoEntryPerformed = true;
                    PositionWasRestored = true;
                    Log.Msg("GroupedNavigator", $"Restored blade-reopen position: {targetGroup} ('{targetName}') at index {_currentElementIndex}");
                    break;
                }
            }

            // Check for pending group restore (set by SaveCurrentGroupForRestore before rescan)
            // Skip group restore in PlayBlade context or when we just entered a pending folder
            // Restoring old state would interfere with the intended navigation flow
            if (_pendingGroupRestore.HasValue)
            {
                bool isPopupRestore = _pendingGroupRestore.Value == ElementGroup.Popup;
                if (!isPopupRestore && (_isPlayBladeContext || autoEntryPerformed))
                {
                    // Clear stale restore state - auto-entries take precedence
                    Log.Msg("GroupedNavigator", $"Skipping group restore (was: {_pendingGroupRestore.Value}, autoEntry={autoEntryPerformed}, playBlade={_isPlayBladeContext})");
                    ClearPendingGroupRestore();
                }
                else
                {
                    var groupToRestore = _pendingGroupRestore.Value;
                    var displayNameToRestore = _pendingGroupRestoreDisplayName;
                    var levelToRestore = _pendingLevelRestore;
                    var elementIndexToRestore = _pendingElementIndexRestore;
                    var subgroupToRestore = _pendingSubgroupRestore;
                    var subgroupElementIndexToRestore = _pendingSubgroupElementIndexRestore;
                    ClearPendingGroupRestore();

                    // Find the group to restore by exact type + display name match.
                    // Display name must match to avoid landing on a same-typed group from a
                    // different screen (e.g. closing the mailbox must not restore to "Decks"
                    // just because both use ElementGroup.Content).
                    bool found = false;
                    for (int i = 0; i < _groups.Count; i++)
                    {
                        if (_groups[i].Group != groupToRestore) continue;
                        if (displayNameToRestore != null &&
                            _groups[i].DisplayName == displayNameToRestore)
                        {
                            _currentGroupIndex = i;
                            found = true;
                            break;
                        }
                    }

                    if (found)
                    {
                        int i = _currentGroupIndex;
                        PositionWasRestored = true;
                        if (levelToRestore == NavigationLevel.InsideGroup)
                        {
                            _navigationLevel = NavigationLevel.InsideGroup;

                            // Check if we need to restore into a subgroup
                            if (subgroupToRestore.HasValue &&
                                _subgroupElements.TryGetValue(subgroupToRestore.Value, out var subElements) &&
                                subElements.Count > 0)
                            {
                                // Enter the subgroup directly
                                _subgroupParentIndex = _currentGroupIndex;
                                _currentSubgroup = subgroupToRestore.Value;
                                int subMax = subElements.Count - 1;
                                _currentElementIndex = subgroupElementIndexToRestore >= 0
                                    ? Math.Min(subgroupElementIndexToRestore, subMax)
                                    : 0;
                                Log.Msg("GroupedNavigator", $"Restored into subgroup '{subgroupToRestore.Value}' at index {_currentElementIndex} (requested {subgroupElementIndexToRestore}, max {subMax})");
                            }
                            else
                            {
                                // Restore element index, clamped to valid range (in case group shrunk)
                                int maxIndex = _groups[i].Count - 1;
                                if (elementIndexToRestore >= 0 && maxIndex >= 0)
                                {
                                    _currentElementIndex = Math.Min(elementIndexToRestore, maxIndex);
                                }
                                else
                                {
                                    _currentElementIndex = 0;
                                }
                                Log.Msg("GroupedNavigator", $"Restored into group '{_groups[i].DisplayName}' at index {_currentElementIndex} (requested {elementIndexToRestore}, max {maxIndex})");
                            }
                        }
                        else
                        {
                            _navigationLevel = NavigationLevel.GroupList;
                            Log.Msg("GroupedNavigator", $"Restored to group list at '{_groups[i].DisplayName}'");
                        }
                    }
                    else
                    {
                        Log.Msg("GroupedNavigator", $"Could not restore group {groupToRestore} - not found after rescan");
                    }
                }
            }

            Log.Msg("GroupedNavigator", $"Organized into {_groups.Count} groups");
            foreach (var g in _groups)
            {
                string folderInfo = g.IsFolderGroup ? " (folder)" : "";
                MelonLogger.Msg($"  - {g.DisplayName}: {g.Count} items{folderInfo}");
            }
        }

        /// <summary>
        /// Post-process PlayBladeTabs group after initial build:
        /// 1. Find and store the FindMatch nav tab reference (even though it's excluded from tabs)
        /// 2. Mark real queue type tabs as subgroup entries (if FindMatch is active)
        /// 3. Inject virtual subgroup entries for queue types (if FindMatch is not active)
        /// </summary>
        private void PostProcessPlayBladeTabs()
        {
            // Find the PlayBladeTabs group
            int tabsGroupIdx = -1;
            for (int i = 0; i < _groups.Count; i++)
            {
                if (_groups[i].Group == ElementGroup.PlayBladeTabs)
                {
                    tabsGroupIdx = i;
                    break;
                }
            }

            if (tabsGroupIdx < 0)
                return; // No PlayBladeTabs group - nothing to do

            var tabsGroup = _groups[tabsGroupIdx];

            // Try to find FindMatch tab object by scanning all discovered elements
            // (it was excluded from PlayBladeTabs by IsPlayBladeTab, but we still need its GameObject)
            if (_findMatchTabObject == null || !_findMatchTabObject.activeInHierarchy)
            {
                _findMatchTabObject = FindMatchTabInHierarchy();
            }

            // Check if real queue type tabs are present (FindMatch is active)
            bool hasRealQueueTabs = false;
            for (int j = 0; j < tabsGroup.Elements.Count; j++)
            {
                var elem = tabsGroup.Elements[j];
                if (elem.GameObject != null &&
                    (elem.GameObject.name.StartsWith("Blade_Tab_Ranked") ||
                     elem.GameObject.name.StartsWith("Blade_Tab_Deluxe")))
                {
                    hasRealQueueTabs = true;
                    break;
                }
            }

            if (hasRealQueueTabs)
            {
                // Mark real queue type tabs with SubgroupType and FolderName
                var updatedElements = new List<GroupedElement>(tabsGroup.Elements);
                for (int j = 0; j < updatedElements.Count; j++)
                {
                    var elem = updatedElements[j];
                    if (elem.GameObject == null) continue;

                    string queueType = GetQueueTypeFromTabName(elem.GameObject.name);
                    if (queueType != null)
                    {
                        elem.SubgroupType = ElementGroup.PlayBladeContent;
                        elem.FolderName = queueType;
                        updatedElements[j] = elem;
                        Log.Msg("GroupedNavigator", $"Marked real queue tab '{elem.Label}' as subgroup entry (FolderName={queueType})");
                    }
                }

                // Update the group with modified elements
                tabsGroup.Elements = updatedElements;
                _groups[tabsGroupIdx] = tabsGroup;
            }
            else
            {
                // No real queue tabs - inject virtual subgroup entries
                // Find insertion point: after last nav tab (Events) and before Recent
                var updatedElements = new List<GroupedElement>(tabsGroup.Elements);
                int insertIdx = FindQueueTypeInsertionIndex(updatedElements);

                var virtualEntries = new[]
                {
                    new GroupedElement
                    {
                        GameObject = null,
                        Label = Models.Strings.GameQueueType("Ranked"),
                        Group = ElementGroup.PlayBladeTabs,
                        SubgroupType = ElementGroup.PlayBladeContent,
                        FolderName = "Ranked"
                    },
                    new GroupedElement
                    {
                        GameObject = null,
                        Label = Models.Strings.GameQueueType("OpenPlay"),
                        Group = ElementGroup.PlayBladeTabs,
                        SubgroupType = ElementGroup.PlayBladeContent,
                        FolderName = "OpenPlay"
                    },
                    new GroupedElement
                    {
                        GameObject = null,
                        Label = Models.Strings.GameQueueType("Brawl"),
                        Group = ElementGroup.PlayBladeTabs,
                        SubgroupType = ElementGroup.PlayBladeContent,
                        FolderName = "Brawl"
                    }
                };

                for (int k = 0; k < virtualEntries.Length; k++)
                {
                    updatedElements.Insert(insertIdx + k, virtualEntries[k]);
                }

                // Update the group
                tabsGroup.Elements = updatedElements;
                _groups[tabsGroupIdx] = tabsGroup;
                Log.Msg("GroupedNavigator", $"Injected 3 virtual queue type entries at index {insertIdx}");
            }
        }

        /// <summary>
        /// Map a tab GameObject name to a queue type identifier.
        /// Returns null if the tab is not a queue type tab.
        /// </summary>
        private static string GetQueueTypeFromTabName(string tabName)
        {
            if (tabName.StartsWith("Blade_Tab_Ranked"))
                return "Ranked";
            if (tabName.StartsWith("Blade_Tab_Deluxe"))
            {
                // "Blade_Tab_Deluxe (OpenPlay)" or "Blade_Tab_Deluxe (Brawl)"
                int parenStart = tabName.IndexOf('(');
                int parenEnd = tabName.IndexOf(')');
                if (parenStart > 0 && parenEnd > parenStart)
                {
                    string mode = tabName.Substring(parenStart + 1, parenEnd - parenStart - 1);
                    switch (mode.ToLowerInvariant())
                    {
                        case "openplay": return "OpenPlay";
                        case "brawl": return "Brawl";
                        default: return mode;
                    }
                }
                return "OpenPlay"; // Default for unrecognized Deluxe tab
            }
            return null;
        }

        /// <summary>
        /// Find the insertion index for virtual queue type entries in the tabs list.
        /// Inserts after the first nav tab (Events) and before the last (Recent).
        /// If only one nav tab exists, inserts after it.
        /// </summary>
        private static int FindQueueTypeInsertionIndex(List<GroupedElement> elements)
        {
            // Find the last element that looks like a "non-Recent" nav tab
            // Recent is typically the last nav tab. Events is typically the first.
            // Insert after Events (index 1) if we have at least one tab.
            if (elements.Count == 0)
                return 0;

            // The first element should be Events. Insert after it.
            // If there are 2+ elements, the last is typically Recent - insert before it.
            if (elements.Count >= 2)
                return elements.Count - 1; // Before last element (Recent)

            return elements.Count; // After the only element
        }

        /// <summary>
        /// Try to find the FindMatch tab by walking the Unity hierarchy.
        /// Looks for inactive or excluded FindMatch nav tab GameObjects.
        /// </summary>
        private static GameObject FindMatchTabInHierarchy()
        {
            // Search for Blade_Tab_Nav objects that contain "FindMatch"
            var allObjects = UnityEngine.Object.FindObjectsOfType<RectTransform>(true);
            foreach (var rt in allObjects)
            {
                if (rt.gameObject.name.Contains("Blade_Tab_Nav") &&
                    rt.gameObject.name.Contains("FindMatch"))
                {
                    Log.Msg("GroupedNavigator", $"Found FindMatch tab: {rt.gameObject.name}");
                    return rt.gameObject;
                }
            }
            return null;
        }

        /// <summary>
        /// Add a virtual group (no physical GameObjects) after OrganizeIntoGroups.
        /// Virtual groups contain informational elements that exist only for
        /// screen reader navigation, not tied to any Unity GameObject.
        /// Inserts after the specified target group type, or at end if not found.
        /// </summary>
        public void AddVirtualGroup(ElementGroup group, List<GroupedElement> elements,
            ElementGroup? insertAfter = null, bool isStandalone = false, string displayName = null)
        {
            if (elements == null || elements.Count == 0)
                return;

            // OrganizeIntoGroups auto-entered the page's only group (typically a lone pay or
            // play button). A second group makes that premise false: staying inside the first
            // one leaves Up/Down bouncing on the single button while the new groups are
            // unreachable until something else resets the level. Step back to the group list.
            if (_autoEnteredSingleGroup && _groups.Count == 1)
            {
                _navigationLevel = NavigationLevel.GroupList;
                _currentElementIndex = -1;
                _autoEnteredSingleGroup = false;
                Log.Msg("GroupedNavigator", "Virtual group added after single-group auto-entry - back to group list");
            }

            var groupInfo = new ElementGroupInfo
            {
                Group = group,
                DisplayName = displayName ?? group.GetDisplayName(),
                Elements = elements,
                IsFolderGroup = false,
                FolderToggle = null,
                IsStandaloneElement = isStandalone
            };

            if (insertAfter.HasValue)
            {
                // Find the last group matching insertAfter type and insert after it
                for (int i = _groups.Count - 1; i >= 0; i--)
                {
                    if (_groups[i].Group == insertAfter.Value)
                    {
                        _groups.Insert(i + 1, groupInfo);
                        Log.Msg("GroupedNavigator", $"Added virtual group '{group.GetDisplayName()}' with {elements.Count} items after {insertAfter.Value.GetDisplayName()}");
                        return;
                    }
                }
            }

            // Fallback: append at end
            _groups.Add(groupInfo);
            Log.Msg("GroupedNavigator", $"Added virtual group '{group.GetDisplayName()}' with {elements.Count} items at end");
        }

        /// <summary>
        /// Append a virtual element (no GameObject) to an existing group.
        /// Used to add informational text blocks inside a group's element list.
        /// </summary>
        public void AppendElementToGroup(ElementGroup groupType, string label)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                if (_groups[i].Group == groupType)
                {
                    _groups[i].Elements.Add(new GroupedElement
                    {
                        GameObject = null,
                        Label = label,
                        Group = groupType
                    });
                    return;
                }
            }
        }

        /// <summary>
        /// Update the label of an element within a group.
        /// Used to refresh virtual element labels with fresh data.
        /// Handles struct semantics by writing back to the list index.
        /// </summary>
        public void UpdateElementLabel(ElementGroup groupType, int elementIndex, string newLabel)
        {
            for (int i = 0; i < _groups.Count; i++)
            {
                if (_groups[i].Group == groupType && elementIndex >= 0 && elementIndex < _groups[i].Count)
                {
                    var element = _groups[i].Elements[elementIndex];
                    element.Label = newLabel;
                    _groups[i].Elements[elementIndex] = element;
                    return;
                }
            }
        }

        /// <summary>
        /// Clear all groups and reset state.
        /// </summary>
        public void Clear()
        {
            _groups.Clear();
            _currentGroupIndex = -1;
            _currentElementIndex = -1;
            _navigationLevel = NavigationLevel.GroupList;
        }

        /// <summary>
        /// Move to next item (group or element depending on level).
        /// </summary>
        /// <returns>True if moved, false if at end.</returns>
        public bool MoveNext()
        {
            if (_navigationLevel == NavigationLevel.GroupList)
                return MoveNextGroup();
            else
                return MoveNextElement();
        }

        /// <summary>
        /// Move to previous item (group or element depending on level).
        /// </summary>
        /// <returns>True if moved, false if at beginning.</returns>
        public bool MovePrevious()
        {
            if (_navigationLevel == NavigationLevel.GroupList)
                return MovePreviousGroup();
            else
                return MovePreviousElement();
        }

        /// <summary>
        /// Move to first item at current level.
        /// </summary>
        public void MoveFirst()
        {
            if (_navigationLevel == NavigationLevel.GroupList)
            {
                if (_groups.Count > 0)
                    _currentGroupIndex = 0;
            }
            else
            {
                _currentElementIndex = 0;
            }
        }

        /// <summary>
        /// Move to last item at current level.
        /// </summary>
        public void MoveLast()
        {
            if (_navigationLevel == NavigationLevel.GroupList)
            {
                if (_groups.Count > 0)
                    _currentGroupIndex = _groups.Count - 1;
            }
            else
            {
                int count = GetCurrentElementCount();
                if (count > 0)
                    _currentElementIndex = count - 1;
            }
        }

        /// <summary>
        /// Enter the current group (start navigating its elements).
        /// </summary>
        /// <returns>True if entered, false if already inside or invalid.</returns>
        public bool EnterGroup()
        {
            if (_navigationLevel == NavigationLevel.InsideGroup)
                return false;

            if (_currentGroupIndex < 0 || _currentGroupIndex >= _groups.Count)
                return false;

            var group = _groups[_currentGroupIndex];

            // Note: Folder toggle activation is now handled by GeneralMenuNavigator.HandleGroupedEnter()
            // which activates the toggle through the normal element activation path (triggering rescans).

            // For folder groups, set pending entry so we auto-enter after the rescan
            // (the rescan resets navigation state, so we need to remember where to go)
            if (group.IsFolderGroup)
            {
                _pendingFolderEntry = group.DisplayName;
                Log.Msg("GroupedNavigator", $"Set pending folder entry: {_pendingFolderEntry}");
            }

            // Allow entering even if currently empty - folder toggle activation
            // may reveal elements that weren't visible before
            if (group.Count == 0 && !group.IsFolderGroup)
                return false; // Only block entry for non-folder empty groups

            _navigationLevel = NavigationLevel.InsideGroup;
            _currentElementIndex = 0;
            return true;
        }

        /// <summary>
        /// Exit the current group (return to group list).
        /// </summary>
        /// <returns>True if exited, false if already at group level.</returns>
        public bool ExitGroup()
        {
            if (_navigationLevel == NavigationLevel.GroupList)
                return false;

            _navigationLevel = NavigationLevel.GroupList;
            _currentElementIndex = -1;
            return true;
        }

        /// <summary>
        /// Check if the current element is a subgroup entry (e.g., Objectives within Progress).
        /// </summary>
        public bool IsCurrentElementSubgroupEntry()
        {
            if (_navigationLevel != NavigationLevel.InsideGroup)
                return false;

            var element = GetCurrentElement();
            return element.HasValue && element.Value.SubgroupType.HasValue;
        }

        /// <summary>
        /// Check if currently inside a subgroup.
        /// </summary>
        public bool IsInsideSubgroup => _currentSubgroup.HasValue;

        /// <summary>
        /// Enter a subgroup from the current element.
        /// </summary>
        /// <returns>True if entered subgroup, false otherwise.</returns>
        public bool EnterSubgroup()
        {
            if (_navigationLevel != NavigationLevel.InsideGroup)
                return false;

            var element = GetCurrentElement();
            if (!element.HasValue || !element.Value.SubgroupType.HasValue)
                return false;

            var subgroupType = element.Value.SubgroupType.Value;
            if (!_subgroupElements.TryGetValue(subgroupType, out var subgroupElements) || subgroupElements.Count == 0)
                return false;

            // Store parent state for returning
            _subgroupParentIndex = _currentGroupIndex;
            _currentSubgroup = subgroupType;
            _currentElementIndex = 0;

            Log.Msg("GroupedNavigator", $"Entered subgroup: {subgroupType.GetDisplayName()} with {subgroupElements.Count} items");
            return true;
        }

        /// <summary>
        /// Exit the current subgroup and return to the parent group.
        /// </summary>
        /// <returns>True if exited subgroup, false if not in a subgroup.</returns>
        public bool ExitSubgroup()
        {
            if (!_currentSubgroup.HasValue)
                return false;

            Log.Msg("GroupedNavigator", $"Exiting subgroup: {_currentSubgroup.Value.GetDisplayName()}");

            // Restore parent group state
            _currentGroupIndex = _subgroupParentIndex;
            _currentSubgroup = null;
            _subgroupParentIndex = -1;

            // Find the subgroup entry element index in the parent group
            var group = _groups[_currentGroupIndex];
            for (int i = 0; i < group.Elements.Count; i++)
            {
                if (group.Elements[i].SubgroupType.HasValue)
                {
                    _currentElementIndex = i;
                    break;
                }
            }

            return true;
        }

        /// <summary>
        /// Get the elements for the current subgroup.
        /// </summary>
        private List<GroupedElement> GetCurrentSubgroupElements()
        {
            if (!_currentSubgroup.HasValue)
                return null;

            _subgroupElements.TryGetValue(_currentSubgroup.Value, out var elements);
            return elements;
        }

        /// <summary>
        /// Get announcement for current position.
        /// </summary>
        public string GetCurrentAnnouncement()
        {
            if (_navigationLevel == NavigationLevel.GroupList)
                return GetGroupAnnouncement();
            else
                return GetElementAnnouncement();
        }

        /// <summary>
        /// Get the screen/menu announcement with group summary.
        /// </summary>
        public string GetActivationAnnouncement(string screenName)
        {
            if (_groups.Count == 0)
                return $"{screenName}. {Strings.NoItemsFound}";

            if (_groups.Count == 1)
            {
                // Single group - auto-entered, announce first element
                var group = _groups[0];
                var firstElem = group.Elements.Count > 0 ? group.Elements[0] : (GroupedElement?)null;
                string firstLabel = firstElem.HasValue
                    ? BaseNavigator.RefreshElementLabel(firstElem.Value.GameObject, firstElem.Value.Label, firstElem.Value.Role)
                    : "";
                Log.Msg("GroupedNavigator", $"Screen '{screenName}': 1 group '{group.DisplayName}', {Strings.ItemCount(group.Count)}");
                return Strings.ItemPositionOf(1, group.Count, firstLabel);
            }

            string currentAnnouncement = GetCurrentAnnouncement();
            Log.Msg("GroupedNavigator", $"Screen '{screenName}': {Strings.GroupCount(_groups.Count)}, current='{currentAnnouncement}'");
            return $"{screenName}. {currentAnnouncement}";
        }

        private bool MoveNextGroup()
        {
            if (_currentGroupIndex >= _groups.Count - 1)
            {
                // Single group: re-announce it before saying end of list
                if (_groups.Count == 1)
                    AnnounceCurrentGroup();
                _announcer.AnnounceVerbose(Strings.EndOfList, AnnouncementPriority.Normal);
                return false;
            }

            _currentGroupIndex++;
            AnnounceCurrentGroup();
            return true;
        }

        private bool MovePreviousGroup()
        {
            if (_currentGroupIndex <= 0)
            {
                // Single group: re-announce it before saying beginning of list
                if (_groups.Count == 1)
                    AnnounceCurrentGroup();
                _announcer.AnnounceVerbose(Strings.BeginningOfList, AnnouncementPriority.Normal);
                return false;
            }

            _currentGroupIndex--;
            AnnounceCurrentGroup();
            return true;
        }

        private bool MoveNextElement()
        {
            int count = GetCurrentElementCount();
            if (count == 0) return false;

            if (_currentElementIndex >= count - 1)
            {
                // Single element: re-announce it before saying end of list
                if (count == 1)
                    AnnounceCurrentElement();
                _announcer.AnnounceVerbose(Strings.EndOfList, AnnouncementPriority.Normal);
                return false;
            }

            _currentElementIndex++;
            AnnounceCurrentElement();
            return true;
        }

        private bool MovePreviousElement()
        {
            if (_currentElementIndex <= 0)
            {
                // Single element: re-announce it before saying beginning of list
                int count = GetCurrentElementCount();
                if (count == 1)
                    AnnounceCurrentElement();
                _announcer.AnnounceVerbose(Strings.BeginningOfList, AnnouncementPriority.Normal);
                return false;
            }

            _currentElementIndex--;
            AnnounceCurrentElement();
            return true;
        }

        private string GetGroupAnnouncement()
        {
            if (_currentGroupIndex < 0 || _currentGroupIndex >= _groups.Count)
                return "";

            var group = _groups[_currentGroupIndex];

            // Standalone elements: refresh label from live UI state (e.g., input field text
            // may have changed while a popup was open). Matches GetElementAnnouncement() pattern.
            if (group.IsStandaloneElement && group.Elements.Count > 0)
            {
                var elem = group.Elements[0];
                return BaseNavigator.RefreshElementLabel(elem.GameObject, elem.Label, elem.Role);
            }

            Log.Msg("GroupedNavigator", $"Group '{group.DisplayName}': {Strings.ItemCount(group.Count)}");
            if (group.Group.IsFriendSectionGroup())
                return $"{group.DisplayName} {group.Count}";
            return group.DisplayName;
        }

        private string GetElementAnnouncement()
        {
            var element = CurrentElement;
            if (!element.HasValue) return "";

            int count = GetCurrentElementCount();
            string label = BaseNavigator.RefreshElementLabel(element.Value.GameObject, element.Value.Label, element.Value.Role);
            return Strings.ItemPositionOf(_currentElementIndex + 1, count, label);
        }

        private void AnnounceCurrentGroup()
        {
            _announcer.AnnounceInterrupt(GetGroupAnnouncement());
        }

        private void AnnounceCurrentElement()
        {
            _announcer.AnnounceInterrupt(GetElementAnnouncement());
        }

        /// <summary>
        /// Announce the current element with a leading context label (e.g. the section
        /// name a Ctrl+Page jump landed in). A null/empty prefix announces plainly.
        /// </summary>
        public void AnnounceCurrentElementWithPrefix(string prefix)
        {
            string element = GetElementAnnouncement();
            _announcer.AnnounceInterrupt(string.IsNullOrEmpty(prefix) ? element : $"{prefix}: {element}");
        }

        /// <summary>
        /// Jump to a specific group by index. Sets navigation to group level.
        /// </summary>
        public bool JumpToGroupByIndex(int index)
        {
            if (index < 0 || index >= _groups.Count) return false;
            _currentGroupIndex = index;
            _navigationLevel = NavigationLevel.GroupList;
            _currentElementIndex = -1;
            return true;
        }

        /// <summary>
        /// Jump to a specific element by index within the current group (InsideGroup level).
        /// </summary>
        public bool JumpToElementByIndex(int index)
        {
            if (_navigationLevel != NavigationLevel.InsideGroup) return false;
            var group = CurrentGroup;
            if (!group.HasValue || index < 0 || index >= group.Value.Count) return false;
            _currentElementIndex = index;
            return true;
        }

        /// <summary>
        /// Get display names of all groups as a list (for letter search).
        /// </summary>
        public List<string> GetGroupDisplayNames()
        {
            var names = new List<string>(_groups.Count);
            for (int i = 0; i < _groups.Count; i++)
                names.Add(_groups[i].DisplayName);
            return names;
        }

        /// <summary>
        /// Get labels of all elements in the current group (for letter search).
        /// </summary>
        public List<string> GetCurrentGroupElementLabels()
        {
            var group = CurrentGroup;
            if (!group.HasValue) return new List<string>();
            var elements = group.Value.Elements;
            var labels = new List<string>(elements.Count);
            for (int i = 0; i < elements.Count; i++)
                labels.Add(elements[i].Label);
            return labels;
        }

        /// <summary>
        /// Get group info by ElementGroup type.
        /// </summary>
        public ElementGroupInfo? GetGroupByType(ElementGroup groupType)
        {
            // Note: cannot use LINQ FirstOrDefault here. ElementGroupInfo is a struct,
            // so FirstOrDefault returns a zero-initialized struct (Group=Unknown, Elements=null)
            // when no match exists. That struct gets implicitly boxed into a non-null
            // ElementGroupInfo?, making HasValue return true for missing groups — every caller
            // that gates on .HasValue would then walk the false-positive path.
            for (int i = 0; i < _groups.Count; i++)
            {
                if (_groups[i].Group == groupType)
                    return _groups[i];
            }
            return null;
        }

        /// <summary>
        /// Get element at index from a specific group.
        /// </summary>
        /// <returns>The element's GameObject, or null if not found.</returns>
        public GameObject GetElementFromGroup(ElementGroup groupType, int index)
        {
            var group = GetGroupByType(groupType);
            if (group.HasValue && index >= 0 && index < group.Value.Count)
            {
                return group.Value.Elements[index].GameObject;
            }
            return null;
        }

        /// <summary>
        /// Get element count for a specific group type.
        /// </summary>
        public int GetGroupElementCount(ElementGroup groupType)
        {
            var group = GetGroupByType(groupType);
            return group?.Count ?? 0;
        }

        /// <summary>
        /// Returns indices of groups whose type is in <paramref name="allowedGroups"/> and that
        /// are eligible for Tab cycling: not a standalone element, and either multi-element or
        /// an always-cyclable group (deck-builder card groups, event Info / Rewards — see
        /// <see cref="ElementGroupExtensions.IsAlwaysTabCyclable"/>). Additionally, a standalone
        /// group whose element satisfies <paramref name="standaloneStop"/> is a Tab stop
        /// regardless of <paramref name="allowedGroups"/> (the event page's pay/play button).
        /// </summary>
        private List<int> ComputeCyclableGroupIndices(ElementGroup[] allowedGroups, System.Func<GameObject, bool> standaloneStop)
        {
            var indices = new List<int>();
            for (int i = 0; i < _groups.Count; i++)
            {
                var g = _groups[i];
                if (g.IsStandaloneElement)
                {
                    if (standaloneStop != null && g.Elements.Count > 0 && standaloneStop(g.Elements[0].GameObject))
                        indices.Add(i);
                }
                else if (System.Array.IndexOf(allowedGroups, g.Group) >= 0 &&
                         (g.Count > 1 || g.Group.IsAlwaysTabCyclable()))
                    indices.Add(i);
            }
            return indices;
        }

        /// <summary>
        /// Moves <see cref="_currentGroupIndex"/> to the next/previous cyclable group, wraps
        /// around, and auto-enters it — or, for a standalone stop, lands on it at group level
        /// (standalone elements are activated from the group list, never entered). Returns
        /// false when no cyclable groups match.
        /// </summary>
        private bool CycleGroup(ElementGroup[] allowedGroups, System.Func<GameObject, bool> standaloneStop, int step, string direction)
        {
            if (allowedGroups == null || allowedGroups.Length == 0)
                return false;

            var allowedIndices = ComputeCyclableGroupIndices(allowedGroups, standaloneStop);
            if (allowedIndices.Count == 0)
                return false;

            int currentAllowedIndex = allowedIndices.IndexOf(_currentGroupIndex);
            int nextAllowedIndex = ((currentAllowedIndex + step) % allowedIndices.Count + allowedIndices.Count) % allowedIndices.Count;
            _currentGroupIndex = allowedIndices[nextAllowedIndex];

            if (_groups[_currentGroupIndex].IsStandaloneElement)
            {
                _navigationLevel = NavigationLevel.GroupList;
                _currentElementIndex = -1;
                Log.Msg("GroupedNavigator", $"Cycled to {direction} standalone stop: {_groups[_currentGroupIndex].DisplayName}");
            }
            else
            {
                _navigationLevel = NavigationLevel.InsideGroup;
                _currentElementIndex = 0;
                Log.Msg("GroupedNavigator", $"Cycled to {direction} group and entered: {_groups[_currentGroupIndex].DisplayName}");
            }
            return true;
        }

        /// <summary>
        /// Cycle to the next group from a list of allowed group types.
        /// Skips standalone elements (only cycles between actual groups).
        /// Auto-enters the group after cycling.
        /// </summary>
        public bool CycleToNextGroup(params ElementGroup[] allowedGroups)
            => CycleGroup(allowedGroups, null, +1, "next");

        /// <summary>
        /// Cycle to the previous group from a list of allowed group types.
        /// Skips standalone elements (only cycles between actual groups).
        /// Auto-enters the group after cycling.
        /// </summary>
        public bool CycleToPreviousGroup(params ElementGroup[] allowedGroups)
            => CycleGroup(allowedGroups, null, -1, "previous");

        /// <summary>
        /// Like <see cref="CycleToNextGroup(ElementGroup[])"/>, but standalone groups whose
        /// element satisfies <paramref name="standaloneStop"/> are Tab stops too (landed on at
        /// group level, ready for Enter).
        /// </summary>
        public bool CycleToNextGroup(ElementGroup[] allowedGroups, System.Func<GameObject, bool> standaloneStop)
            => CycleGroup(allowedGroups, standaloneStop, +1, "next");

        /// <summary>Previous-direction counterpart of the standalone-aware cycle.</summary>
        public bool CycleToPreviousGroup(ElementGroup[] allowedGroups, System.Func<GameObject, bool> standaloneStop)
            => CycleGroup(allowedGroups, standaloneStop, -1, "previous");
    }
}
