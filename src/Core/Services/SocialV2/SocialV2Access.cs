using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using AccessibleArena.Core.Utils;
using static AccessibleArena.Core.Utils.ReflectionUtils;

namespace AccessibleArena.Core.Services
{
    /// <summary>
    /// Entry points into the SocialV2 system that shipped with the November 2026 client.
    ///
    /// The game runs one of two social UIs, picked in <c>PAPA.LoadWrapperRoutine</c> by the
    /// <c>SocialBladeV2Status</c> feature toggle: the old <c>SocialUI</c> friends panel (what
    /// FriendInfoProvider/ChatNavigator drive) or the new blade, loaded as the "Social" scene and
    /// rooted at <c>GatheringCornerIconControl</c>. Everything here returns null/false while the
    /// old UI is active, so callers can branch on <see cref="IsActive"/>.
    /// </summary>
    public static class SocialV2Access
    {
        private const string Tag = "SocialV2";

        public const string CornerIconTypeName = "Wizards.Arena.Gathering.GatheringCornerIconControl";
        public const string BladeTypeName = "Wizards.Arena.Gathering.SocialBladeTabPopulator";
        private const string BladeControllerTypeName = "SocialV2_SocialBladeController";
        private const string GatheringManagerTypeName = "Core.Meta.MainNavigation.SocialV2.GatheringManager";
        private const string GatheringSelectionMessageTypeName = "Wizards.Arena.Gathering.Message_SocialBladeGatheringSelection";

        private const float LookupIntervalSeconds = 1f;

        private static MonoBehaviour _cornerIcon;
        private static float _nextLookup;

        private static PropertyInfo _bladeOpened;      // SocialV2_SocialBladeController.SocialBladeOpened
        private static MethodInfo _bladeOpen;          // .SocialBladeOpen()
        private static MethodInfo _bladeClose;         // .SocialBladeClose()
        private static PropertyInfo _gatherings;       // GatheringManager.Gatherings (dictionary by id)
        private static PropertyInfo _gatheringName;    // Gathering.Name
        private static bool _handlesResolved;

        /// <summary>
        /// True when the new social UI is running. Looked up at most once a second; the corner
        /// icon lives in the "Social" wrapper scene for the whole logged-in session.
        /// </summary>
        public static bool IsActive
        {
            get
            {
                if (_cornerIcon != null) return true;
                if (Time.unscaledTime < _nextLookup) return false;
                _nextLookup = Time.unscaledTime + LookupIntervalSeconds;

                var type = GameServices.ResolveType(CornerIconTypeName);
                if (type == null) return false;
                _cornerIcon = UnityEngine.Object.FindObjectOfType(type) as MonoBehaviour;
                if (_cornerIcon != null) Log.Msg(Tag, "SocialV2 blade is active (SocialBladeV2Status on)");
                return _cornerIcon != null;
            }
        }

        /// <summary>The open blade (SocialBladeTabPopulator), or null.</summary>
        public static MonoBehaviour FindOpenBlade()
        {
            if (!IsActive) return null;
            var type = GameServices.ResolveType(BladeTypeName);
            if (type == null) return null;
            var blade = UnityEngine.Object.FindObjectOfType(type) as MonoBehaviour;
            return blade != null && blade.gameObject.activeInHierarchy ? blade : null;
        }

        private static object BladeController()
        {
            var controller = GameServices.Get(BladeControllerTypeName);
            if (controller != null && !_handlesResolved) ResolveHandles(controller.GetType());
            return controller;
        }

        private static void ResolveHandles(Type controllerType)
        {
            _handlesResolved = true;
            _bladeOpened = controllerType.GetProperty("SocialBladeOpened", PublicInstance);
            _bladeOpen = controllerType.GetMethod("SocialBladeOpen", PublicInstance);
            _bladeClose = controllerType.GetMethod("SocialBladeClose", PublicInstance);

            var managerType = GameServices.ResolveType(GatheringManagerTypeName);
            _gatherings = managerType?.GetProperty("Gatherings", PublicInstance);
            var gatheringType = GameServices.ResolveType("Core.Meta.MainNavigation.SocialV2.Gathering");
            _gatheringName = gatheringType?.GetProperty("Name", PublicInstance);

            if (_bladeOpened == null || _bladeOpen == null || _bladeClose == null)
                Log.Warn(Tag, "SocialV2_SocialBladeController members not found");
        }

        public static bool IsBladeOpen()
        {
            var controller = BladeController();
            return controller != null && _bladeOpened?.GetValue(controller) is bool open && open;
        }

        /// <summary>Open or close the blade the way the corner icon does. False when SocialV2 isn't running.</summary>
        public static bool ToggleBlade()
        {
            if (!IsActive) return false;
            var controller = BladeController();
            var method = IsBladeOpen() ? _bladeClose : _bladeOpen;
            if (controller == null || method == null) return false;
            method.Invoke(controller, null);
            return true;
        }

        public static bool CloseBlade()
        {
            var controller = BladeController();
            if (controller == null || _bladeClose == null) return false;
            _bladeClose.Invoke(controller, null);
            return true;
        }

        /// <summary>The player's Gatherings sorted by name, the order the blade lists them in.</summary>
        public static List<(object gathering, string name)> GetGatherings()
        {
            var result = new List<(object, string)>();
            BladeController(); // resolves the handles
            var manager = GameServices.Get(GatheringManagerTypeName);
            if (manager == null || _gatherings == null || _gatheringName == null) return result;

            if (_gatherings.GetValue(manager) is IDictionary dict)
            {
                foreach (var gathering in dict.Values)
                {
                    string name = UITextExtractor.CleanText(_gatheringName.GetValue(gathering) as string);
                    result.Add((gathering, name));
                }
            }
            // Same comparer as GatheringListDataSource.SetCell (OrderBy's default, culture-aware).
            return result.OrderBy(g => g.Item2, StringComparer.CurrentCulture).ToList();
        }

        /// <summary>
        /// Open a Gathering's home page. The blade's list is a recycling scroll view, so instead of
        /// finding its row this raises the same message the row's button raises.
        /// </summary>
        public static bool OpenGathering(object gathering)
        {
            var messageType = GameServices.ResolveType(GatheringSelectionMessageTypeName);
            if (messageType == null || gathering == null) return false;
            try
            {
                return GameServices.Raise(Activator.CreateInstance(messageType, gathering));
            }
            catch (Exception ex)
            {
                Log.Warn(Tag, $"Opening Gathering failed: {ex.Message}");
                return false;
            }
        }

        /// <summary>Forget the cached corner icon (scene change).</summary>
        public static void Reset()
        {
            _cornerIcon = null;
            _nextLookup = 0;
        }
    }
}
