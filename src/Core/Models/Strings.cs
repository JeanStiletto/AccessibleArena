using System.Collections.Generic;
using System.Linq;
using AccessibleArena.Core.Services;

namespace AccessibleArena.Core.Models
{
    /// <summary>
    /// Centralized storage for all user-facing announcement strings.
    /// All strings are resolved through LocaleManager for localization.
    ///
    /// Adding a new user-facing string — workflow (3 files, always in this order):
    ///   1. Add the key + English value to <c>locales/en.json</c>. The key is the
    ///      identifier consumers will see (e.g. "duel.handZone.summary").
    ///   2. Add a corresponding entry to every other locale JSON under
    ///      <c>locales/</c> (de.json, etc.). Missing translations silently fall
    ///      back to English at runtime, but fail the locale-alignment test.
    ///   3. Expose a typed accessor in this class — a property for parameterless
    ///      strings, a method for formatted ones. Route through <c>L.Get(key)</c>
    ///      or <c>L.Format(key, args)</c> so callers never pass raw keys.
    ///
    /// Callers should use the typed members on <c>Strings.*</c> exclusively.
    /// Raw <c>LocaleManager</c> access elsewhere in the codebase is a smell and
    /// will be flagged by the StringsLocaleAlignment test.
    /// </summary>
    public static class Strings
    {
        // Shorthand for locale manager
        private static LocaleManager L => LocaleManager.Instance;

        // Category filters
        private static bool ShowHints => AccessibleArenaMod.Instance?.Settings?.TutorialMessages ?? true;
        private static bool ShowVerbose => AccessibleArenaMod.Instance?.Settings?.VerboseAnnouncements ?? true;
        private static bool ShowPositionCounts => AccessibleArenaMod.Instance?.Settings?.PositionCounts ?? true;

        /// <summary>
        /// Appends a tutorial hint to a core message if TutorialMessages is enabled.
        /// </summary>
        public static string WithHint(string core, string hintKey) =>
            ShowHints ? $"{core}. {L.Get(hintKey)}" : core;

        /// <summary>
        /// Appends verbose detail to a core message if VerboseAnnouncements is enabled.
        /// </summary>
        public static string WithDetail(string core, string detail) =>
            ShowVerbose ? $"{core}. {detail}" : core;

        // ===========================================
        // GENERAL / SYSTEM
        // ===========================================
        public static string ModLoaded(string version) => L.Format("ModLoaded_Format", version);
        public static string PatchInitFailed(string patchName) => L.Format("PatchInitFailed_Format", patchName);
        public static string SteamOverlayWarning => L.Get("SteamOverlayWarning");
        public static string SteamPaymentNotAvailable => L.Get("SteamPaymentNotAvailable");
        public static string SteamPurchaseWarning => L.Get("SteamPurchaseWarning");
        public static string Back => L.Get("Back");
        public static string NoSelection => L.Get("NoSelection");
        public static string NoAlternateAction => L.Get("NoAlternateAction");
        public static string NoNextItem => L.Get("NoNextItem");
        public static string NoPreviousItem => L.Get("NoPreviousItem");
        public static string ItemDisabled => L.Get("ItemDisabled");

        // ===========================================
        // ACTIVATION
        // ===========================================
        public static string Activating(string name) => L.Format("Activating_Format", name);
        public static string CannotActivate(string name) => L.Format("CannotActivate_Format", name);
        public static string CouldNotPlay(string name) => L.Format("CouldNotPlay_Format", name);
        public static string NoAbilityAvailable(string name) => L.Format("NoAbilityAvailable_Format", name);
        public static string NoCardSelected => L.Get("NoCardSelected");

        // ===========================================
        // MENU NAVIGATION
        // ===========================================
        public static string NavigateWithArrows => L.Get("NavigateWithArrows");
        public static string NavigateHint => L.Get("NavigateHint");
        public static string BeginningOfList => L.Get("BeginningOfList");
        public static string EndOfList => L.Get("EndOfList");
        public static string OpeningPlayModes => L.Get("OpeningPlayModes");
        public static string OpeningDeckManager => L.Get("OpeningDeckManager");
        public static string OpeningStore => L.Get("OpeningStore");
        public static string OpeningMastery => L.Get("OpeningMastery");
        public static string OpeningProfile => L.Get("OpeningProfile");
        public static string OpeningSettings => L.Get("OpeningSettings");
        public static string QuittingGame => L.Get("QuittingGame");
        public static string CannotNavigateHome => L.Get("CannotNavigateHome");
        public static string HomeNotAvailable => L.Get("HomeNotAvailable");
        public static string ReturningHome => L.Get("ReturningHome");
        public static string OpeningColorChallenges => L.Get("OpeningColorChallenges");
        public static string NavigatingBack => L.Get("NavigatingBack");
        public static string ClosingSettings => L.Get("ClosingSettings");
        public static string ClosingPlayBlade => L.Get("ClosingPlayBlade");
        public static string ExitingDeckBuilder => L.Get("ExitingDeckBuilder");
        public static string NewDeck => L.Get("NewDeck");
        public static string DeckActionRename => L.Get("DeckAction_Rename");
        public static string DeckActionDetails => L.Get("DeckAction_Details");
        public static string ChangeDeckDetails => L.Get("ChangeDeckDetails");
        public static string Continue => L.Get("Continue");

        // ===========================================
        // DECK BUILDER INFO
        // ===========================================
        public static string DeckBuilderCommander => L.Get("DeckBuilder_Commander");
        public static string DeckBuilderCompanion => L.Get("DeckBuilder_Companion");
        public static string DeckInfoCardCount => L.Get("DeckInfoCardCount");
        public static string DeckInfoManaCurve => L.Get("DeckInfoManaCurve");
        public static string DeckInfoTypeBreakdown => L.Get("DeckInfoTypeBreakdown");
        public static string DeckInfoColors => L.Get("DeckInfoColors");
        public static string DeckInfoCurveOneOrLess => L.Get("DeckInfoCurveOneOrLess");
        public static string DeckInfoCurveSixOrMore => L.Get("DeckInfoCurveSixOrMore");
        public static string DeckInfoAverage => L.Get("DeckInfoAverage");
        public static string DeckInfoBasicLands(int count) => L.Plural(count, "DeckInfoBasicLands");
        public static string DeckLegalityLegal(string format) => L.Format("DeckLegalityLegal_Format", format);
        public static string DeckLegalityIllegal(string format, string reasons) => L.Format("DeckLegalityIllegal_Format", format, reasons);
        public static string DeckLegalityNowLegal => L.Get("DeckLegalityNowLegal");
        public static string DeckLegalityNowIllegal(string reasons) => L.Format("DeckLegalityNowIllegal_Format", reasons);
        public static string CardLegalityBanned => L.Get("CardLegalityBanned");
        public static string CardLegalityNotInFormat => L.Get("CardLegalityNotInFormat");
        public static string CardLegalityRestricted(int max) => L.Format("CardLegalityRestricted_Format", max);
        public static string CardLegalityCommanderColor => L.Get("CardLegalityCommanderColor");
        public static string SuggestLandsAdded(string list) => L.Format("SuggestLandsAdded_Format", list);
        public static string SuggestLandsRemoved(string list) => L.Format("SuggestLandsRemoved_Format", list);
        public static string SuggestLandsNoChange => L.Get("SuggestLandsNoChange");
        public static string SuggestLandsAutoOff => L.Get("SuggestLandsAutoOff");
        public static string DeckSectionBasicLands => L.Get("DeckSectionBasicLands");
        public static string DeckSectionLands => L.Get("DeckSectionLands");
        public static string DeckSectionManaValue(object value) => L.Format("DeckSectionManaValue_Format", value);

        // ===========================================
        // LOGIN / ACCOUNT
        // ===========================================
        public static string BirthYearField => L.Get("BirthYearField");
        public static string BirthMonthField => L.Get("BirthMonthField");
        public static string BirthDayField => L.Get("BirthDayField");
        public static string CountryField => L.Get("CountryField");
        public static string EmailField => L.Get("EmailField");
        public static string PasswordField => L.Get("PasswordField");
        public static string ConfirmPasswordField => L.Get("ConfirmPasswordField");
        public static string AcceptTermsCheckbox => L.Get("AcceptTermsCheckbox");
        public static string LoggingIn => L.Get("LoggingIn");
        public static string CreatingAccount => L.Get("CreatingAccount");
        public static string SubmittingPasswordReset => L.Get("SubmittingPasswordReset");
        public static string CheckingQueuePosition => L.Get("CheckingQueuePosition");
        public static string OpeningSupportWebsite => L.Get("OpeningSupportWebsite");
        public static string NoTermsContentFound => L.Get("NoTermsContentFound");

        // ===========================================
        // BATTLEFIELD NAVIGATION
        // ===========================================
        public static string EndOfBattlefield => L.Get("EndOfBattlefield");
        public static string BeginningOfBattlefield => L.Get("BeginningOfBattlefield");
        public static string EndOfRow => L.Get("EndOfRow");
        public static string BeginningOfRow => L.Get("BeginningOfRow");
        public static string RowEmpty(string rowName) => L.Format("RowEmpty_Format", rowName);
        public static string RowWithCount(string rowName, int count) =>
            count == 1 ? L.Format("RowWithCount_One", rowName) : L.Format("RowWithCount_Format", rowName, count);
        public static string RowEmptyShort(string rowName) => L.Format("RowEmptyShort_Format", rowName);
        public static string CardType_Artifact => L.Get("CardType_Artifact");
        public static string CardType_Enchantment => L.Get("CardType_Enchantment");
        public static string CardType_Planeswalker => L.Get("CardType_Planeswalker");
        public static string CardType_Battle => L.Get("CardType_Battle");

        // Stack selection (Ctrl+Enter)
        public static string StackSelectUnavailable => L.Get("StackSelect_Unavailable");
        public static string StackSelectClicked(int done, int total) =>
            L.Format("StackSelect_Clicked_Format", done, total);

        // Land summary (M key)
        public static string LandSummaryEmpty(string rowName) => L.Format("LandSummary_Empty_Format", rowName);
        public static string LandSummaryTotal(int count) =>
            count == 1 ? L.Get("LandSummary_Total_One") : L.Format("LandSummary_Total_Format", count);
        public static string LandSummaryAllTapped(string totalPart) => L.Format("LandSummary_AllTapped_Format", totalPart);
        public static string LandSummaryAllUntapped(string totalPart, string untappedList) => L.Format("LandSummary_AllUntapped_Format", totalPart, untappedList);
        public static string LandSummaryMixed(string totalPart, string untappedList) => L.Format("LandSummary_Mixed_Format", totalPart, untappedList);

        // ===========================================
        // ZONE NAVIGATION
        // ===========================================
        public static string EndOfZone => L.Get("EndOfZone");
        public static string BeginningOfZone => L.Get("BeginningOfZone");
        public static string ZoneNotFound(string zoneName) => L.Format("ZoneNotFound_Format", zoneName);
        public static string ZoneEmpty(string zoneName) => L.Format("ZoneEmpty_Format", zoneName);
        public static string ZoneWithCount(string zoneName, int count) =>
            count == 1 ? L.Format("ZoneWithCount_One", zoneName) : L.Format("ZoneWithCount_Format", zoneName, count);

        // ===========================================
        // TARGETING
        // ===========================================
        public static string NoValidTargets => L.Get("NoValidTargets");
        public static string NoTargetSelected => L.Get("NoTargetSelected");
        public static string TargetingCancelled => L.Get("TargetingCancelled");
        public static string SelectTargetNoValid => L.Get("SelectTargetNoValid");
        public static string Targeted(string name) => L.Format("Targeted_Format", name);
        public static string CouldNotTarget(string name) => L.Format("CouldNotTarget_Format", name);

        // ===========================================
        // ZONE NAMES
        // ===========================================
        public static string Zone_Hand => L.Get("Zone_Hand");
        public static string Zone_Battlefield => L.Get("Zone_Battlefield");
        public static string Zone_Graveyard => L.Get("Zone_Graveyard");
        public static string Zone_Exile => L.Get("Zone_Exile");
        public static string Zone_Stack => L.Get("Zone_Stack");
        public static string Zone_Library => L.Get("Zone_Library");
        public static string Zone_Command => L.Get("Zone_Command");
        public static string Zone_OpponentHand => L.Get("Zone_OpponentHand");
        public static string Zone_OpponentGraveyard => L.Get("Zone_OpponentGraveyard");
        public static string Zone_OpponentLibrary => L.Get("Zone_OpponentLibrary");
        public static string Zone_OpponentExile => L.Get("Zone_OpponentExile");
        public static string Zone_OpponentCommand => L.Get("Zone_OpponentCommand");

        public static string GetZoneName(Services.ZoneType zone)
        {
            switch (zone)
            {
                case Services.ZoneType.Hand: return Zone_Hand;
                case Services.ZoneType.Battlefield: return Zone_Battlefield;
                case Services.ZoneType.Graveyard: return Zone_Graveyard;
                case Services.ZoneType.Exile: return Zone_Exile;
                case Services.ZoneType.Stack: return Zone_Stack;
                case Services.ZoneType.Library: return Zone_Library;
                case Services.ZoneType.Command: return Zone_Command;
                case Services.ZoneType.OpponentHand: return Zone_OpponentHand;
                case Services.ZoneType.OpponentGraveyard: return Zone_OpponentGraveyard;
                case Services.ZoneType.OpponentLibrary: return Zone_OpponentLibrary;
                case Services.ZoneType.OpponentExile: return Zone_OpponentExile;
                case Services.ZoneType.OpponentCommand: return Zone_OpponentCommand;
                default: return zone.ToString();
            }
        }

        // ===========================================
        // BATTLEFIELD ROW NAMES
        // ===========================================
        public static string Row_PlayerCreatures => L.Get("Row_PlayerCreatures");
        public static string Row_PlayerNonCreatures => L.Get("Row_PlayerNonCreatures");
        public static string Row_PlayerLands => L.Get("Row_PlayerLands");
        public static string Row_EnemyCreatures => L.Get("Row_EnemyCreatures");
        public static string Row_EnemyNonCreatures => L.Get("Row_EnemyNonCreatures");
        public static string Row_EnemyLands => L.Get("Row_EnemyLands");

        public static string GetRowName(Services.BattlefieldRow row)
        {
            return row switch
            {
                Services.BattlefieldRow.PlayerCreatures => Row_PlayerCreatures,
                Services.BattlefieldRow.PlayerNonCreatures => Row_PlayerNonCreatures,
                Services.BattlefieldRow.PlayerLands => Row_PlayerLands,
                Services.BattlefieldRow.EnemyCreatures => Row_EnemyCreatures,
                Services.BattlefieldRow.EnemyNonCreatures => Row_EnemyNonCreatures,
                Services.BattlefieldRow.EnemyLands => Row_EnemyLands,
                _ => row.ToString()
            };
        }

        // ===========================================
        // BROWSER ZONE NAMES
        // ===========================================
        public static string BrowserZone_KeepOnTop => L.Get("BrowserZone_KeepOnTop");
        public static string BrowserZone_PutOnBottom => L.Get("BrowserZone_PutOnBottom");
        public static string BrowserZone_KeepPile => L.Get("BrowserZone_KeepPile");
        public static string BrowserZone_BottomPile => L.Get("BrowserZone_BottomPile");
        public static string BrowserZone_KeepShort => L.Get("BrowserZone_KeepShort");
        public static string BrowserZone_BottomShort => L.Get("BrowserZone_BottomShort");
        public static string BrowserZone_Surveil_Graveyard => L.Get("BrowserZone_Surveil_Graveyard");
        public static string BrowserZone_Surveil_GraveyardShort => L.Get("BrowserZone_Surveil_GraveyardShort");
        public static string BrowserZoneEmpty(string zoneName) => L.Format("BrowserZone_Empty_Format", zoneName);
        public static string BrowserZoneEntry(string zoneName, int count, string cardName) =>
            L.Format("BrowserZone_Entry_Format", zoneName, count, cardName, count);
        public static string BrowserZoneCard(string cardName, string zoneName, int index, int total) =>
            L.Format("BrowserZone_Card_Format", cardName, zoneName, index, total);
        public static string BrowserZone_NoCardSelected => L.Get("BrowserZone_NoCardSelected");

        // ===========================================
        // BROWSER TYPE NAMES
        // ===========================================
        public static string GetFriendlyBrowserName(string typeName)
        {
            if (string.IsNullOrEmpty(typeName)) return L.Get("Browser_Default");

            if (typeName.Contains("Scryish") || typeName.Contains("Scry")) return L.Get("Browser_Scry");
            if (typeName.Contains("Surveil")) return L.Get("Browser_Surveil");
            if (typeName.Contains("ReadAhead")) return L.Get("Browser_ReadAhead");
            if (typeName.Contains("LibrarySideboard")) return L.Get("Browser_SearchLibrary");
            if (typeName.Contains("London")) return L.Get("Browser_Mulligan");
            if (typeName.Contains("Mulligan")) return L.Get("Browser_Mulligan");
            if (typeName.Contains("OpeningHand")) return L.Get("Browser_OpeningHand");
            if (typeName.Contains("OrderCards")) return L.Get("Browser_OrderCards");
            if (typeName.Contains("SplitCards")) return L.Get("Browser_SplitCards");
            if (typeName.Contains("AssignDamage")) return L.Get("Browser_AssignDamage");
            if (typeName.Contains("Attachment")) return L.Get("Browser_ViewAttachments");
            if (typeName.Contains("LargeScrollList")) return L.Get("Browser_ChooseFromList");
            if (typeName.Contains("RepeatSelection")) return L.Get("Browser_ChooseModes");
            if (typeName.Contains("SelectCards")) return L.Get("Browser_SelectCards");
            if (typeName.Contains("SelectGroup")) return L.Get("Browser_SelectGroup");
            if (typeName.Contains("SelectMana")) return L.Get("Browser_ChooseManaType");
            if (typeName.Contains("Keyword")) return L.Get("Browser_ChooseKeyword");
            if (typeName.Contains("Dungeon")) return L.Get("Browser_ChooseDungeonRoom");
            if (typeName.Contains("Mutate")) return L.Get("Browser_MutateChoice");
            if (typeName.Contains("YesNo")) return L.Get("Browser_ChooseYesOrNo");
            if (typeName == "Riot") return L.Get("Browser_RiotChoice");
            if (typeName.Contains("Optional")) return L.Get("Browser_OptionalAction");
            if (typeName.Contains("Informational")) return L.Get("Browser_Information");
            if (typeName.Contains("Workflow")) return L.Get("Browser_ChooseAction");

            return L.Get("Browser_Default");
        }

        // ===========================================
        // DAMAGE ASSIGNMENT BROWSER
        // ===========================================
        public static string DamageAssignEntry(string attackerName, int damage, int blockerCount) =>
            blockerCount == 1
                ? L.Format("DamageAssign_Entry_One_Format", attackerName, damage)
                : L.Format("DamageAssign_Entry_Format", attackerName, damage, blockerCount);
        public static string DamageAssigned(int assigned, int total) =>
            L.Format("DamageAssign_Assigned_Format", assigned, total);
        public static string DamageAssignLethal => L.Get("DamageAssign_Lethal");

        // ===========================================
        // COMBAT STATES
        // ===========================================
        public static string Combat_Attacking => L.Get("Combat_Attacking");
        public static string Combat_AttackingTarget(string target) => L.Format("Combat_Attacking_Format", target);
        public static string Combat_CanAttack => L.Get("Combat_CanAttack");
        public static string Combat_Blocking(string target) => L.Format("Combat_Blocking_Format", target);
        public static string Combat_BlockingSimple => L.Get("Combat_Blocking");
        public static string Combat_BlockedBy(string blocker) => L.Format("Combat_BlockedBy_Format", blocker);
        public static string Combat_BlockedByTwo(string b1, string b2) => L.Format("Combat_BlockedBy_Two_Format", b1, b2);
        public static string Combat_BlockedByMany(string others, string last) => L.Format("Combat_BlockedBy_Many_Format", others, last);
        public static string Combat_SelectedToBlock => L.Get("Combat_SelectedToBlock");
        public static string Combat_CanBlock => L.Get("Combat_CanBlock");
        public static string Combat_Tapped => L.Get("Combat_Tapped");
        public static string Combat_SummoningSickness => L.Get("Combat_SummoningSickness");
        public static string Combat_PTBlocking(int power, int toughness) => L.Format("Combat_PTBlocking_Format", power, toughness);
        public static string Combat_Assigned => L.Get("Combat_Assigned");

        // Target/selection actions
        public static string Target_Targeted(string name) => L.Format("Target_Targeted_Format", name);
        public static string Target_Selected(string name) => L.Format("Target_Selected_Format", name);

        // ===========================================
        // CARD RELATIONSHIP PATTERNS
        // ===========================================
        public static string Card_EnchantedBy(string names) => L.Format("Card_EnchantedBy_One_Format", names);
        public static string Card_AttachedTo(string name) => L.Format("Card_AttachedTo_Format", name);
        public static string Card_Targeting(string name) => L.Format("Card_Targeting_One_Format", name);
        public static string Card_TargetingTwo(string name1, string name2) => L.Format("Card_Targeting_Two_Format", name1, name2);
        public static string Card_TargetingMany(string names) => L.Format("Card_Targeting_Many_Format", names);
        public static string Card_TargetedBy(string name) => L.Format("Card_TargetedBy_One_Format", name);
        public static string Card_TargetedByTwo(string name1, string name2) => L.Format("Card_TargetedBy_Two_Format", name1, name2);
        public static string Card_TargetedByMany(string names) => L.Format("Card_TargetedBy_Many_Format", names);

        // ===========================================
        // DUEL ANNOUNCEMENTS
        // ===========================================
        public static string Duel_Started => L.Get("Duel_Started");
        public static string Duel_Matchup(string a, string b) => L.Format("Duel_Matchup_Format", a, b);
        public static string Duel_YourTurn(int turnNum) => L.Format("Duel_YourTurn_Format", turnNum);
        public static string Duel_OpponentTurn => L.Get("Duel_OpponentTurn");
        public static string Duel_TurnChanged => L.Get("Duel_TurnChanged");
        public static string Duel_PriorityReceived => L.Get("Duel_PriorityReceived");

        public static string Duel_Drew(int count) =>
            count == 1 ? L.Get("Duel_Drew_One") : L.Format("Duel_Drew_Format", count);
        // Local-player draw announced with card name(s):
        //   one card  -> "<name> drawn"
        //   many cards -> "<count> cards drawn. <name1>, <name2>, ..."
        public static string Duel_DrewCard(string cardName) =>
            L.Format("Duel_DrewCard_Format", cardName);
        public static string Duel_DrewCards(int count, string cardNames) =>
            L.Format("Duel_DrewCards_Format", count, cardNames);
        public static string Duel_OpponentDrew(int count) =>
            count == 1 ? L.Get("Duel_OpponentDrew_One") : L.Format("Duel_OpponentDrew_Format", count);
        public static string Duel_OpponentPlayedCard => L.Get("Duel_OpponentPlayedCard");
        public static string Duel_OpponentEnteredBattlefield(int count) =>
            count == 1 ? L.Get("Duel_OpponentEnteredBattlefield_One") : L.Format("Duel_OpponentEnteredBattlefield_Format", count);
        public static string Duel_LeftBattlefield(int count) =>
            count == 1 ? L.Get("Duel_LeftBattlefield_One") : L.Format("Duel_LeftBattlefield_Format", count);
        public static string Duel_CardToYourGraveyard => L.Get("Duel_CardToYourGraveyard");
        public static string Duel_CardToOpponentGraveyard => L.Get("Duel_CardToOpponentGraveyard");
        public static string Duel_SpellResolved => L.Get("Duel_SpellResolved");
        public static string Duel_Resolved(string name) => L.Format("Duel_Resolved_Format", name);
        public static string Duel_AbilityResolved(string name) => L.Format("Duel_AbilityResolved_Format", name);

        // Phase announcement strings
        public static string Duel_Phase_FirstMain => L.Get("Duel_Phase_FirstMain");
        public static string Duel_Phase_SecondMain => L.Get("Duel_Phase_SecondMain");
        public static string Duel_Phase_DeclareAttackers => L.Get("Duel_Phase_DeclareAttackers");
        public static string Duel_Phase_DeclareBlockers => L.Get("Duel_Phase_DeclareBlockers");
        public static string Duel_Phase_CombatDamage => L.Get("Duel_Phase_CombatDamage");
        public static string Duel_Phase_EndOfCombat => L.Get("Duel_Phase_EndOfCombat");
        public static string Duel_Phase_Combat => L.Get("Duel_Phase_Combat");
        public static string Duel_Phase_Upkeep => L.Get("Duel_Phase_Upkeep");
        public static string Duel_Phase_Draw => L.Get("Duel_Phase_Draw");
        public static string Duel_Phase_EndStep => L.Get("Duel_Phase_EndStep");

        // Phase descriptions (lowercase for "Your first main phase, turn 5")
        public static string Duel_PhaseDesc_Turn => L.Get("Duel_PhaseDesc_Turn");
        public static string GetPhaseDescription(string phase, string step)
        {
            if (string.IsNullOrEmpty(phase)) return null;

            switch (phase)
            {
                case "Main1": return L.Get("Duel_PhaseDesc_FirstMain");
                case "Main2": return L.Get("Duel_PhaseDesc_SecondMain");
                case "Combat":
                    switch (step)
                    {
                        case "DeclareAttack": return L.Get("Duel_PhaseDesc_DeclareAttackers");
                        case "DeclareBlock": return L.Get("Duel_PhaseDesc_DeclareBlockers");
                        case "CombatDamage": return L.Get("Duel_PhaseDesc_CombatDamage");
                        case "EndCombat": return L.Get("Duel_PhaseDesc_EndOfCombat");
                        default: return L.Get("Duel_PhaseDesc_Combat");
                    }
                case "Beginning":
                    if (step == "Upkeep") return L.Get("Duel_PhaseDesc_Upkeep");
                    if (step == "Draw") return L.Get("Duel_PhaseDesc_Draw");
                    return L.Get("Duel_PhaseDesc_Beginning");
                case "Ending":
                    if (step == "End") return L.Get("Duel_PhaseDesc_EndStep");
                    return L.Get("Duel_PhaseDesc_Ending");
                default: return phase.ToLower();
            }
        }

        public static string Duel_TurnPhase(string owner, string phaseDesc, int turnCount) =>
            turnCount > 0 ? L.Format("Duel_TurnPhase_Format", owner, phaseDesc, turnCount)
                          : L.Format("Duel_TurnPhaseNoCount_Format", owner, phaseDesc);
        public static string Duel_Your => L.Get("Duel_Your");
        public static string Duel_Opponents => L.Get("Duel_Opponents");
        public static string Duel_You => L.Get("Duel_You");
        public static string Duel_Opponent => L.Get("Duel_Opponent");

        // Life changes
        public static string Duel_LifeGained(string who, int amount) => L.Format("Duel_LifeGained_Format", who, amount);
        public static string Duel_LifeLost(string who, int amount) => L.Format("Duel_LifeLost_Format", who, amount);

        // Damage
        public static string Duel_DamageDeals(string source, int amount, string target) => L.Format("Duel_DamageDeals_Format", source, amount, target);
        public static string Duel_DamageAmount(int amount, string target) => L.Format("Duel_DamageAmount_Format", amount, target);
        public static string Duel_DamageToYou => L.Get("Duel_DamageToYou");
        public static string Duel_DamageToOpponent => L.Get("Duel_DamageToOpponent");
        public static string Duel_DamageTarget => L.Get("Duel_DamageTarget");
        public static string Duel_CombatDamageSource => L.Get("Duel_CombatDamageSource");

        // Reveals and counters
        public static string Duel_Revealed(string name) => L.Format("Duel_Revealed_Format", name);
        public static string Duel_CounterChanged(string target, int absChange, string counterType, bool gained) =>
            gained
                ? (absChange == 1 ? L.Format("Duel_CounterGained_Format", target, absChange, counterType)
                                  : L.Format("Duel_CounterGainedPlural_Format", target, absChange, counterType))
                : (absChange == 1 ? L.Format("Duel_CounterLost_Format", target, absChange, counterType)
                                  : L.Format("Duel_CounterLostPlural_Format", target, absChange, counterType));
        public static string Duel_CounterCreature => L.Get("Duel_CounterCreature");
        public static string Duel_NoCounters => L.Get("Duel_NoCounters");
        public static string Duel_NothingResolving => L.Get("Duel_NothingResolving");
        public static string Duel_CounterEntry(int count, string type) =>
            count == 1 ? L.Format("Duel_CounterEntry_Format", count, type)
                       : L.Format("Duel_CounterEntryPlural_Format", count, type);
        public static string StationLevel(string counters) => L.Format("StationLevel_Format", counters);
        public static string StationLevelInactive => L.Get("StationLevelInactive");
        public static string Duel_Loyalty(int value) => L.Format("Duel_Loyalty_Format", value);
        public static string Duel_DamageEntry(int amount) =>
            amount == 1 ? L.Format("Duel_DamageEntry_Format", amount)
                        : L.Format("Duel_DamageEntryPlural_Format", amount);

        // J key (jump to related card)
        public static string Duel_NoJumpTarget => L.Get("Duel_NoJumpTarget");
        public static string Duel_JumpTargetGone(string name) => L.Format("Duel_JumpTargetGone_Format", name);
        public static string Duel_JumpTargetGoneUnknown => L.Get("Duel_JumpTargetGoneUnknown");
        public static string Duel_JumpUnreachable(string name, string zone) => L.Format("Duel_JumpUnreachable_Format", name, zone);

        // Game end
        public static string Duel_Victory => L.Get("Duel_Victory");
        public static string Duel_Defeat => L.Get("Duel_Defeat");
        public static string Duel_GameEnded => L.Get("Duel_GameEnded");

        // Combat events
        public static string Duel_CombatBegins => L.Get("Duel_CombatBegins");
        public static string Duel_AttackerDeclared => L.Get("Duel_AttackerDeclared");
        public static string Duel_OpponentAttackerDeclared => L.Get("Duel_OpponentAttackerDeclared");
        public static string Duel_Attacking(string name) => L.Format("Duel_Attacking_Format", name);
        public static string Duel_AttackingPT(string name, string pt) => L.Format("Duel_AttackingPT_Format", name, pt);
        public static string Duel_AttackerRemoved => L.Get("Duel_AttackerRemoved");
        public static string Duel_Attackers(int count) =>
            count == 1 ? L.Get("Duel_Attackers_One") : L.Format("Duel_Attackers_Format", count);

        // Zone transfers - battlefield entry
        public static string Duel_TokenCreated(string name) => L.Format("Duel_TokenCreated_Format", name);
        public static string Duel_Played(string owner, string name) => L.Format("Duel_Played_Format", owner, name);
        public static string Duel_Enchanted(string name, string target) => L.Format("Duel_Enchanted_Format", name, target);
        public static string Duel_EntersBattlefield(string name) => L.Format("Duel_EntersBattlefield_Format", name);
        public static string Duel_ReturnedFromGraveyard(string name) => L.Format("Duel_ReturnedFromGraveyard_Format", name);
        public static string Duel_ReturnedFromGraveyardEnchanting(string name, string target) => L.Format("Duel_ReturnedFromGraveyardEnchanting_Format", name, target);
        public static string Duel_ReturnedFromExile(string name) => L.Format("Duel_ReturnedFromExile_Format", name);
        public static string Duel_ReturnedFromExileEnchanting(string name, string target) => L.Format("Duel_ReturnedFromExileEnchanting_Format", name, target);
        public static string Duel_EntersBattlefieldFromLibrary(string name) => L.Format("Duel_EntersBattlefieldFromLibrary_Format", name);
        public static string Duel_EntersBattlefieldFromLibraryEnchanting(string name, string target) => L.Format("Duel_EntersBattlefieldFromLibraryEnchanting_Format", name, target);

        // Zone transfers - graveyard
        public static string Duel_Died(string owner, string name) => L.Format("Duel_Died_Format", owner, name);
        public static string Duel_Destroyed(string owner, string name) => L.Format("Duel_Destroyed_Format", owner, name);
        public static string Duel_Sacrificed(string owner, string name) => L.Format("Duel_Sacrificed_Format", owner, name);
        public static string Duel_Countered(string owner, string name) => L.Format("Duel_Countered_Format", owner, name);
        public static string Duel_Discarded(string owner, string name) => L.Format("Duel_Discarded_Format", owner, name);
        public static string Duel_Milled(string owner, string name) => L.Format("Duel_Milled_Format", owner, name);
        public static string Duel_WentToGraveyard(string owner, string name) => L.Format("Duel_WentToGraveyard_Format", owner, name);
        public static string Duel_LegendRule(string owner, string name) => L.Format("Duel_LegendRule_Format", owner, name);

        // Zone transfers - mass removal (board wipes, mass mill/discard): owner prefix, count, names
        public static string Duel_DiedMany(string owner, int count, string names) => L.Format("Duel_DiedMany_Format", owner, count, names);
        public static string Duel_DestroyedMany(string owner, int count, string names) => L.Format("Duel_DestroyedMany_Format", owner, count, names);
        public static string Duel_SacrificedMany(string owner, int count, string names) => L.Format("Duel_SacrificedMany_Format", owner, count, names);
        public static string Duel_ExiledMany(string owner, int count, string names) => L.Format("Duel_ExiledMany_Format", owner, count, names);
        public static string Duel_PutToGraveyardMany(string owner, int count, string names) => L.Format("Duel_PutToGraveyardMany_Format", owner, count, names);
        public static string Duel_MilledMany(string owner, int count, string names) => L.Format("Duel_MilledMany_Format", owner, count, names);
        public static string Duel_DiscardedMany(string owner, int count, string names) => L.Format("Duel_DiscardedMany_Format", owner, count, names);

        // Zone transfers - exile
        public static string Duel_Exiled(string owner, string name) => L.Format("Duel_Exiled_Format", owner, name);
        public static string Duel_ExiledFromGraveyard(string owner, string name) => L.Format("Duel_ExiledFromGraveyard_Format", owner, name);
        public static string Duel_ExiledFromHand(string owner, string name) => L.Format("Duel_ExiledFromHand_Format", owner, name);
        public static string Duel_ExiledFromLibrary(string owner, string name) => L.Format("Duel_ExiledFromLibrary_Format", owner, name);
        public static string Duel_CounteredAndExiled(string owner, string name) => L.Format("Duel_CounteredAndExiled_Format", owner, name);
        public static string Duel_CounteredBy(string owner, string name, string source) => L.Format("Duel_CounteredBy_Format", owner, name, source);
        public static string Duel_CounteredAndExiledBy(string owner, string name, string source) => L.Format("Duel_CounteredAndExiledBy_Format", owner, name, source);
        public static string Duel_AbilityCountered(string owner, string name) => L.Format("Duel_AbilityCountered_Format", owner, name);
        public static string Duel_AbilityCounteredBy(string owner, string name, string source) => L.Format("Duel_AbilityCounteredBy_Format", owner, name, source);

        // Zone transfers - hand (bounce)
        public static string Duel_ReturnedToHand(string owner, string name) => L.Format("Duel_ReturnedToHand_Format", owner, name);
        public static string Duel_ReturnedToHandFromGraveyard(string owner, string name) => L.Format("Duel_ReturnedToHandFromGraveyard_Format", owner, name);
        public static string Duel_ReturnedToHandFromExile(string owner, string name) => L.Format("Duel_ReturnedToHandFromExile_Format", owner, name);

        // Library effects
        public static string Duel_ScryHint => L.Get("Duel_ScryHint");
        public static string Duel_SurveilHint => L.Get("Duel_SurveilHint");
        public static string Duel_EffectHint(string name) =>
            ShowHints ? L.Format("Duel_EffectHint_Format", name) : name;
        public static string Duel_LookAtTopCard => L.Get("Duel_LookAtTopCard");

        // London mulligan
        public static string Duel_SelectForBottom(int count, int cardCount) =>
            count == 1 ? L.Format("Duel_SelectForBottom_One", cardCount) : L.Format("Duel_SelectForBottom_Format", count, cardCount);
        public static string Duel_SelectedForBottom(int selected, int required) => L.Format("Duel_SelectedForBottom_Format", selected, required);
        public static string Duel_NeedMoreForBottom(int remaining) => L.Format("Duel_NeedMoreForBottom_Format", remaining);

        public static string Duel_OwnerPrefix_Opponent => L.Get("Duel_OwnerPrefix_Opponent");

        // ===========================================
        // NPE TUTORIAL
        // ===========================================
        public static string NPE_SuggestedCard(string cardNames) => L.Format("NPE_SuggestedCard_Format", cardNames);
        public static string NPE_Tooltip(string tooltipType) => L.Format("NPE_Tooltip_Format", tooltipType);
        public static string NPE_UnknownCard => L.Get("NPE_UnknownCard");
        public static string NPE_UnlockedCardNumber(int num, string name) => L.Format("NPE_UnlockedCardNumber_Format", num, name);
        public static string NPE_TakeReward => L.Get("NPE_TakeReward");
        public static string NPE_RewardClaimed => L.Get("NPE_RewardClaimed");
        public static string NPE_Stage(string roman) => L.Format("NPE_Stage_Format", roman);

        // ===========================================
        // COMBAT
        // ===========================================
        // Combat button activation uses language-agnostic detection (by button name, not text)

        // ===========================================
        // CARD ACTIONS
        // ===========================================
        public static string NoPlayableCards => L.Get("NoPlayableCards");
        public static string SpellCast => L.Get("SpellCast");
        public static string SpellCastPrefix => L.Get("SpellCastPrefix");
        public static string SpellUnknown => L.Get("SpellUnknown");
        public static string SpellCancelled => L.Get("SpellCancelled");
        public static string ResolveStackFirst => L.Get("ResolveStackFirst");

        // Cast action type prefixes (Adventure, MDFC, Split, etc.)
        public static string CastAdventure => L.Get("CastAdventure");
        public static string CastMdfc => L.Get("CastMdfc");
        public static string CastSplitLeft => L.Get("CastSplitLeft");
        public static string CastSplitRight => L.Get("CastSplitRight");
        public static string CastPrototype => L.Get("CastPrototype");
        public static string CastDisturb => L.Get("CastDisturb");
        public static string CastRoom => L.Get("CastRoom");
        public static string CastOmen => L.Get("CastOmen");
        public static string PlayedLand => L.Get("PlayedLand");

        // Ability announcements (for triggered/activated abilities on stack)
        public static string AbilityTriggered => L.Get("AbilityTriggered");
        public static string AbilityActivated => L.Get("AbilityActivated");
        public static string AbilityUnknown => L.Get("AbilityUnknown");

        // ===========================================
        // DISCARD
        // ===========================================
        public static string NoSubmitButtonFound => L.Get("NoSubmitButtonFound");
        public static string CouldNotSubmitDiscard => L.Get("CouldNotSubmitDiscard");
        public static string DiscardCount(int count) =>
            count == 1 ? L.Get("DiscardCount_One") : L.Format("DiscardCount_Format", count);
        public static string CardsSelected(int count) =>
            count == 1 ? L.Get("CardsSelected_One") : L.Format("CardsSelected_Format", count);
        public static string SelectionProgress(int selected, int total) =>
            L.Format("SelectionProgress_Format", selected, total);
        public static string NeedHaveSelected(int required, int selected) =>
            L.Format("NeedHaveSelected_Format", required, selected);
        public static string SubmittingDiscard(int count) => L.Format("SubmittingDiscard_Format", count);
        public static string BackspaceAction(string action) => L.Format("BackspaceAction_Format", action);
        public static string CouldNotSelect(string name) => L.Format("CouldNotSelect_Format", name);

        // ===========================================
        // CARD INFO
        // ===========================================
        public static string EndOfCard => L.Get("EndOfCard");
        public static string BeginningOfCard => L.Get("BeginningOfCard");

        // Extended card info (I key - navigable menu)
        public static string ExtendedInfoTitle => L.Get("ExtendedInfoTitle");
        public static string ExtendedInfoClosed => L.Get("ExtendedInfoClosed");
        public static string CardInfoKeywords => L.Get("CardInfoKeywords");
        public static string NoExtendedCardInfo => L.Get("NoExtendedCardInfo");
        public static string LinkedFaceOtherFace => L.Get("LinkedFace_OtherFace");
        public static string LinkedFaceOtherHalf => L.Get("LinkedFace_OtherHalf");
        public static string LinkedFaceAdventure => L.Get("LinkedFace_Adventure");
        public static string LinkedFaceOtherRoom => L.Get("LinkedFace_OtherRoom");
        public static string LinkedToken => L.Get("LinkedToken");
        public static string HelpIExtendedInfo => L.Get("HelpIExtendedInfo");
        public static string HelpOGameLog => L.Get("HelpOGameLog");
        public static string HelpNCurrentlyResolving => L.Get("HelpNCurrentlyResolving");

        // Game log (O key - navigable announcement history)
        public static string GameLogTitle => L.Get("GameLogTitle");
        public static string GameLogClosed => L.Get("GameLogClosed");
        public static string GameLogEmpty => L.Get("GameLogEmpty");
        public static string ViewGameLog => L.Get("ViewGameLog");

        // Card info block labels
        public static string CardInfoName => L.Get("CardInfoName");
        public static string CardInfoQuantity => L.Get("CardInfoQuantity");
        public static string CardInfoCollection => L.Get("CardInfoCollection");
        public static string CardInfoManaCost => L.Get("CardInfoManaCost");

        // Card info content (localized values inside blocks)
        public static string CardQuantityMissing(int qty) => L.Format("CardQuantityMissing_Format", qty);
        public static string CardOwned(int count) => L.Format("CardOwned_Format", count);
        public static string CardOwnedInDeck(int owned, int inDeck) => L.Format("CardOwnedInDeck_Format", owned, inDeck);

        // Deck status (displayed on deck tiles)
        public static string DeckSelected => L.Get("DeckSelected");
        public static string DeckFavorite => L.Get("DeckFavorite");
        // Type suffix spoken after a deck name in mixed contexts (challenge screen,
        // Recent tab). Not spoken inside deck folders, where every entry is a deck.
        public static string DeckTileSuffix => L.Get("DeckTileSuffix");
        public static string DeckStatusUnavailable => L.Get("DeckStatus_Unavailable");
        public static string DeckStatusInvalid => L.Get("DeckStatus_Invalid");
        public static string DeckStatusInvalidCards(int count) => L.Format("DeckStatus_InvalidCards_Format", count);
        public static string DeckStatusMissingCards => L.Get("DeckStatus_MissingCards");
        public static string DeckStatusMissingCardsCraftable => L.Get("DeckStatus_MissingCardsCraftable");
        public static string DeckStatusInvalidCompanion => L.Get("DeckStatus_InvalidCompanion");
        public static string CardInfoPowerToughness => L.Get("CardInfoPowerToughness");
        public static string CardInfoType => L.Get("CardInfoType");
        public static string CardInfoRules => L.Get("CardInfoRules");
        public static string CardInfoChosen => L.Get("CardInfoChosen");
        public static string CardInfoNamedCard => L.Get("CardInfoNamedCard");
        public static string LoyaltyPlus => L.Get("LoyaltyPlus");
        public static string LoyaltyMinus => L.Get("LoyaltyMinus");
        public static string CardInfoFlavor => L.Get("CardInfoFlavor");
        public static string CardInfoRarity => L.Get("CardInfoRarity");
        public static string CardInfoArtist => L.Get("CardInfoArtist");
        public static string CardInfoSetAndArtist => L.Get("CardInfoSetAndArtist");

        // ===========================================
        // POSITION / COUNTS
        // ===========================================
        public static string PositionOf(int index, int total, bool force = false)
        {
            if (!(force || ShowPositionCounts)) return "";
            return L.Format("PositionOf_Format", index, total);
        }

        public static string CardPosition(string cardName, string state, int position, int total, bool force = false)
        {
            if (!(force || ShowPositionCounts)) return $"{cardName}{state ?? ""}";
            return L.Format("CardPosition_Format", cardName, state ?? "", position, total);
        }

        // ===========================================
        // HIDDEN ZONE INFO (Library, Opponent Hand)
        // ===========================================
        public static string LibraryCount(int count) =>
            count == 1 ? L.Get("LibraryCount_One") : L.Format("LibraryCount_Format", count);
        public static string OpponentLibraryCount(int count) =>
            count == 1 ? L.Get("OpponentLibraryCount_One") : L.Format("OpponentLibraryCount_Format", count);
        public static string OpponentHandCount(int count) =>
            count == 1 ? L.Get("OpponentHandCount_One") : L.Format("OpponentHandCount_Format", count);
        public static string LibraryCountNotAvailable => L.Get("LibraryCountNotAvailable");
        public static string OpponentLibraryCountNotAvailable => L.Get("OpponentLibraryCountNotAvailable");
        public static string OpponentHandCountNotAvailable => L.Get("OpponentHandCountNotAvailable");

        // ===========================================
        // PLAYER INFO ZONE
        // ===========================================
        public static string PlayerInfo => L.Get("PlayerInfo");
        public static string You => L.Get("You");
        public static string Opponent => L.Get("Opponent");
        public static string EndOfProperties => L.Get("EndOfProperties");
        public static string PlayerType => L.Get("PlayerType");

        // Property announcements
        public static string Life(int amount) => L.Format("Life_Format", amount);
        public static string LifeNotAvailable => L.Get("LifeNotAvailable");
        public static string Timer(string formatted) => formatted;
        public static string TimerNotAvailable => L.Get("TimerNotAvailable");
        public static string Timeouts(int count) =>
            count == 1 ? L.Get("Timeouts_One") : L.Format("Timeouts_Format", count);

        // Timer event announcements
        public static string TimerTimeoutUsed(uint timeouts) =>
            L.Format("Timer_Timeout_Used", Timeouts((int)timeouts));
        public static string TimerOpponentTimeout(uint timeouts) =>
            L.Format("Timer_Opponent_Timeout", Timeouts((int)timeouts));
        public static string TimerLowTime => L.Get("Timer_LowTime");
        public static string TimerOpponentLowTime => L.Get("Timer_Opponent_LowTime");
        public static string TimerAnnounce(string timerText, int timeouts) =>
            L.Format("Timer_Announce_Format", timerText, Timeouts(timeouts));
        public static string TimerOpponentAnnounce(string timerText, int timeouts) =>
            L.Format("Timer_Opponent_Announce_Format", timerText, Timeouts(timeouts));
        public static string TimerNoMatchClock => L.Get("Timer_NoMatchClock");
        public static string TimerRopeAnnounce(string timerText, int timeouts) =>
            L.Format("Timer_Rope_Format", timerText, Timeouts(timeouts));
        public static string TimerOpponentRopeAnnounce(string timerText, int timeouts) =>
            L.Format("Timer_Opponent_Rope_Format", timerText, Timeouts(timeouts));
        public static string TimerNoTimeLeft => L.Get("Timer_NoTimeLeft");
        public static string TimerServerActed => L.Get("Timer_ServerActed");
        public static string TimerMinutes(int count) => L.Plural(count, "Timer_Minutes");
        public static string TimerSeconds(int count) => L.Plural(count, "Timer_Seconds");
        public static string TimerMinutesSeconds(int minutes, int seconds) =>
            L.Format("Timer_MinutesSeconds_Format", TimerMinutes(minutes), TimerSeconds(seconds));
        public static string GamesWon(int count) =>
            count == 1 ? L.Get("GamesWon_One") : L.Format("GamesWon_Format", count);
        public static string WinsNotAvailable => L.Get("WinsNotAvailable");
        public static string Rank(string rank) => rank;
        public static string RankNotAvailable => L.Get("RankNotAvailable");
        public static string RankStepsProgress(int current, int total) => L.Format("RankStepsProgress_Format", current, total);
        public static string RankUp(string newRank) => L.Format("RankUp_Format", newRank);
        public static string RankDown(string newRank) => L.Format("RankDown_Format", newRank);
        public static string RankMythicPercent(int percent) => L.Format("RankMythicPercent_Format", percent);
        public static string RankMythicPlacement(int placement) => L.Format("RankMythicPlacement_Format", placement);

        // Player effects
        public static string PlayerEffects => L.Get("PlayerEffects");
        public static string NoActiveEffects => L.Get("NoActiveEffects");
        public static string LifeCounter(int count, string type) => L.Format("LifeCounter_Format", count, type);
        public static string DesignationMonarch => L.Get("Designation_Monarch");
        public static string DesignationSpeed(int level) => L.Format("Designation_Speed_Format", level);
        public static string DesignationDay => L.Get("Designation_Day");
        public static string DesignationNight => L.Get("Designation_Night");
        public static string DesignationCitysBlessing => L.Get("Designation_CitysBlessing");
        public static string PlayerAbilityCount(int count) =>
            count == 1 ? L.Get("PlayerAbilityCount_One") : L.Format("PlayerAbilityCount_Format", count);
        public static string DungeonStatus(string dungeon, string room) => L.Format("Dungeon_Format", dungeon, room);
        public static string DungeonsCompleted(int count) =>
            count == 1 ? L.Get("DungeonsCompleted_One") : L.Format("DungeonsCompleted_Format", count);

        // Emote menu
        public static string Emotes => L.Get("Emotes");
        public static string EmoteSent(string emoteName) => L.Format("EmoteSent_Format", emoteName);
        public static string EmotesNotAvailable => L.Get("EmotesNotAvailable");

        // Opponent emote / mute
        public static string OpponentEmoted(string text) => L.Format("OpponentEmoted_Format", text);
        public static string OpponentMuted => L.Get("OpponentMuted");
        public static string OpponentUnmuted => L.Get("OpponentUnmuted");
        public static string OpponentMuteUnavailable => L.Get("OpponentMuteUnavailable");

        // Pet interaction menu
        public static string PetMenu => L.Get("PetMenu");
        public static string PetMenuOpened(string petName) => L.Format("PetMenuOpened_Format", petName);
        public static string PetNotAvailable => L.Get("PetNotAvailable");
        public static string PetNotEquipped => L.Get("PetNotEquipped");
        public static string PetHasNoInteractions => L.Get("PetHasNoInteractions");
        public static string PetActionTriggered(string label) => L.Format("PetActionTriggered_Format", label);
        public static string PetActionStroke => L.Get("PetActionStroke");
        public static string PetActionTap => L.Get("PetActionTap");
        public static string PetActionChest => L.Get("PetActionChest");
        public static string PetActionArm => L.Get("PetActionArm");
        public static string PetActionLeg => L.Get("PetActionLeg");
        public static string PetActionHead => L.Get("PetActionHead");

        // ===========================================
        // INPUT FIELD NAVIGATION
        // ===========================================
        public static string TextField => L.Get("TextField");
        public static string InputFieldHint => L.Get("InputFieldHint");
        public static string InputFieldEmpty => L.Get("InputFieldEmpty");
        public static string InputFieldStart => L.Get("InputFieldStart");
        public static string InputFieldEnd => L.Get("InputFieldEnd");
        public static string InputFieldStar => L.Get("InputFieldStar");
        public static string InputFieldCharacterCount(int count) =>
            count == 1 ? L.Get("InputFieldCharacterCount_One") : L.Format("InputFieldCharacterCount_Format", count);
        public static string InputFieldContent(string label, string content) =>
            L.Format("InputFieldContent_Format", label, content);
        public static string InputFieldEmptyWithLabel(string label) =>
            L.Format("InputFieldEmptyWithLabel_Format", label);
        public static string InputFieldPasswordWithCount(string label, int count) =>
            L.Format("InputFieldPasswordWithCount_Format", label, count);

        // Character names for cursor navigation
        public static string CharSpace => L.Get("CharSpace");
        public static string CharDot => L.Get("CharDot");
        public static string CharComma => L.Get("CharComma");
        public static string CharExclamation => L.Get("CharExclamation");
        public static string CharQuestion => L.Get("CharQuestion");
        public static string CharAt => L.Get("CharAt");
        public static string CharHash => L.Get("CharHash");
        public static string CharDollar => L.Get("CharDollar");
        public static string CharPercent => L.Get("CharPercent");
        public static string CharAnd => L.Get("CharAnd");
        public static string CharStar => L.Get("CharStar");
        public static string CharDash => L.Get("CharDash");
        public static string CharUnderscore => L.Get("CharUnderscore");
        public static string CharPlus => L.Get("CharPlus");
        public static string CharEquals => L.Get("CharEquals");
        public static string CharSlash => L.Get("CharSlash");
        public static string CharBackslash => L.Get("CharBackslash");
        public static string CharColon => L.Get("CharColon");
        public static string CharSemicolon => L.Get("CharSemicolon");
        public static string CharQuote => L.Get("CharQuote");
        public static string CharApostrophe => L.Get("CharApostrophe");
        public static string CharOpenParen => L.Get("CharOpenParen");
        public static string CharCloseParen => L.Get("CharCloseParen");
        public static string CharOpenBracket => L.Get("CharOpenBracket");
        public static string CharCloseBracket => L.Get("CharCloseBracket");
        public static string CharOpenBrace => L.Get("CharOpenBrace");
        public static string CharCloseBrace => L.Get("CharCloseBrace");
        public static string CharLessThan => L.Get("CharLessThan");
        public static string CharGreaterThan => L.Get("CharGreaterThan");
        public static string CharPipe => L.Get("CharPipe");
        public static string CharTilde => L.Get("CharTilde");
        public static string CharBacktick => L.Get("CharBacktick");
        public static string CharCaret => L.Get("CharCaret");

        /// <summary>
        /// Get a speakable name for a character (handles spaces, punctuation, etc.)
        /// Used for input field cursor navigation announcements.
        /// </summary>
        public static string GetCharacterName(char c)
        {
            if (char.IsWhiteSpace(c))
                return CharSpace;
            if (char.IsDigit(c))
                return c.ToString();
            if (char.IsLetter(c))
                return c.ToString();

            // Common punctuation - mapped to locale keys
            return c switch
            {
                '.' => CharDot,
                ',' => CharComma,
                '!' => CharExclamation,
                '?' => CharQuestion,
                '@' => CharAt,
                '#' => CharHash,
                '$' => CharDollar,
                '%' => CharPercent,
                '&' => CharAnd,
                '*' => CharStar,
                '-' => CharDash,
                '_' => CharUnderscore,
                '+' => CharPlus,
                '=' => CharEquals,
                '/' => CharSlash,
                '\\' => CharBackslash,
                ':' => CharColon,
                ';' => CharSemicolon,
                '"' => CharQuote,
                '\'' => CharApostrophe,
                '(' => CharOpenParen,
                ')' => CharCloseParen,
                '[' => CharOpenBracket,
                ']' => CharCloseBracket,
                '{' => CharOpenBrace,
                '}' => CharCloseBrace,
                '<' => CharLessThan,
                '>' => CharGreaterThan,
                '|' => CharPipe,
                '~' => CharTilde,
                '`' => CharBacktick,
                '^' => CharCaret,
                _ => c.ToString()
            };
        }

        // ===========================================
        // CURRENCY LABELS
        // ===========================================
        public static string CurrencyGold => L.Get("CurrencyGold");
        public static string CurrencyGems => L.Get("CurrencyGems");
        public static string CurrencyWildcards => L.Get("CurrencyWildcards");
        public static string OpenVault => L.Get("OpenVault");
        public static string NavMail => L.Get("GroupMail");

        // ===========================================
        // MANA SYMBOLS (for rules text parsing)
        // ===========================================
        public static string ManaTap => L.Get("ManaTap");
        public static string ManaUntap => L.Get("ManaUntap");
        public static string ManaWhite => L.Get("ManaWhite");
        public static string ManaBlue => L.Get("ManaBlue");
        public static string ManaBlack => L.Get("ManaBlack");
        public static string ManaRed => L.Get("ManaRed");
        public static string ManaGreen => L.Get("ManaGreen");
        public static string ManaColorless => L.Get("ManaColorless");
        public static string ManaMulticolor => L.Get("ManaMulticolor");
        public static string ManaX => L.Get("ManaX");
        public static string ManaSnow => L.Get("ManaSnow");
        public static string ManaEnergy => L.Get("ManaEnergy");
        public static string ManaGeneric => L.Get("ManaGeneric");
        public static string ManaFree => L.Get("ManaFree");
        public static string ManaPhyrexianBare => L.Get("ManaPhyrexian");
        public static string ManaPhyrexian(string color) => L.Format("ManaPhyrexian_Format", color);
        public static string ManaHybrid(string color1, string color2) => L.Format("ManaHybrid_Format", color1, color2);

        // ===========================================
        // MANA COLOR PICKER (any-color mana source popup)
        // ===========================================
        public static string ManaColorPickerFormat(string colorList) => L.Format("ManaColorPicker_Format", colorList);
        public static string ManaColorPickerOptionFormat(string number, string colorName) => L.Format("ManaColorPicker_Option_Format", number, colorName);
        public static string ManaColorPickerSelectedFormat(string colorName, string current, string total) => L.Format("ManaColorPicker_Selected_Format", colorName, current, total);
        public static string ManaColorPickerSelectionProgress(int current, int total) => L.Format("ManaColorPicker_SelectionProgress_Format", current, total);
        public static string ManaColorPickerDoneFormat(string colorName) => L.Format("ManaColorPicker_Done_Format", colorName);
        public static string ManaColorPickerCancelled => L.Get("ManaColorPicker_Cancelled");
        public static string ManaColorPickerInvalidKey => L.Get("ManaColorPicker_InvalidKey");

        // ===========================================
        // CHOOSE X (X-cost spells, choose amount, die roll)
        // ===========================================
        public static string ChooseXEntry(string currentValue) => L.Format("ChooseX_Entry_Format", currentValue);
        public static string ChooseXEntryWithMax(string currentValue, uint max) => L.Format("ChooseX_Entry_WithMax_Format", currentValue, max);
        public static string ChooseXConfirmed(string value) => L.Format("ChooseX_Confirmed_Format", value);
        public static string ChooseXCancelled => L.Get("ChooseX_Cancelled");
        public static string ChooseXAtMax => L.Get("ChooseX_AtMax");
        public static string ChooseXAtMin => L.Get("ChooseX_AtMin");
        public static string ChooseXCannotSubmit => L.Get("ChooseX_CannotSubmit");
        public static string ChooseXPageHint => L.Get("ChooseX_PageHint");
        /// <summary>The payment step has no automatic payment: usually not enough mana.</summary>
        public static string NoAutoPayment => L.Get("NoAutoPayment");

        // ===========================================
        // SPINNER NAVIGATOR (counter distribution)
        // ===========================================
        public static string SpinnerEntry(int total, string cardName, int value) => L.Format("Spinner_Entry_Format", total, cardName, value);
        public static string SpinnerCard(string cardName, int value, int index, int total) => L.Format("Spinner_Card_Format", cardName, value, index, total);
        public static string SpinnerAdjusted(int value, int remaining) => L.Format("Spinner_Adjusted_Format", value, remaining);
        public static string SpinnerAtMax => L.Get("Spinner_AtMax");
        public static string SpinnerAtMin => L.Get("Spinner_AtMin");
        public static string SpinnerConfirmed(int distributed) => L.Format("Spinner_Confirmed_Format", distributed);
        public static string SpinnerCannotSubmit => L.Get("Spinner_CannotSubmit");

        // ===========================================
        // KEYWORD SELECTION BROWSER (creature type picker)
        // ===========================================
        public static string KeywordSelectionEntry(int count) => L.Format("KeywordSelection_Entry_Format", count);
        public static string KeywordSelectionSelected => L.Get("KeywordSelection_Selected");
        public static string KeywordSelectionToggled(string keyword, string state) => L.Format("KeywordSelection_Toggled_Format", keyword, state);

        // ===========================================
        // SELECTGROUP BROWSER (Fact or Fiction pile selection)
        // ===========================================
        public static string SelectGroupPile1 => L.Get("SelectGroup_Pile1");
        public static string SelectGroupPile2 => L.Get("SelectGroup_Pile2");
        public static string SelectGroupFaceDown => L.Get("SelectGroup_FaceDown");
        public static string SelectGroupChoosePile(string pileName, int cardCount) => L.Format("SelectGroup_ChoosePile_Format", pileName, cardCount);
        public static string SelectGroupEntry(int pile1Count, int pile2Count) => L.Format("SelectGroup_Entry_Format", pile1Count, pile2Count);
        public static string SelectGroupCardInPile(string cardName, string pileName, int index, int total)
        {
            return L.Format("SelectGroup_CardInPile_Format", cardName, pileName, index, total);
        }

        // ===========================================
        // SETTINGS MENU
        // ===========================================
        public static string SettingsMenuTitle => L.Get("SettingsMenuTitle");
        public static string SettingsMenuInstructions => L.Get("SettingsMenuInstructions");
        public static string SettingsMenuClosed => L.Get("SettingsMenuClosed");
        public static string SettingLanguage => L.Get("SettingLanguage");
        public static string SettingTutorialMessages => L.Get("SettingTutorialMessages");
        public static string SettingTutorialMessagesDesc => L.Get("SettingTutorialMessagesDesc");
        public static string SettingVerboseAnnouncements => L.Get("SettingVerboseAnnouncements");
        public static string SettingVerboseAnnouncementsDesc => L.Get("SettingVerboseAnnouncementsDesc");
        public static string SettingBriefCastAnnouncements => L.Get("SettingBriefCastAnnouncements");
        public static string SettingBriefCastAnnouncementsDesc => L.Get("SettingBriefCastAnnouncementsDesc");
        public static string SettingBriefOpponentAnnouncements => L.Get("SettingBriefOpponentAnnouncements");
        public static string SettingBriefOpponentAnnouncementsDesc => L.Get("SettingBriefOpponentAnnouncementsDesc");
        public static string SettingPhaseSkipWarning => L.Get("SettingPhaseSkipWarning");
        public static string SettingPriorityAnnouncements => L.Get("SettingPriorityAnnouncements");
        public static string SettingPriorityAnnouncementsDesc => L.Get("SettingPriorityAnnouncementsDesc");
        public static string SettingPriorityAlarm => L.Get("SettingPriorityAlarm");
        public static string SettingPriorityAlarmDesc => L.Get("SettingPriorityAlarmDesc");
        public static string SettingPositionCounts => L.Get("SettingPositionCounts");
        public static string SettingPositionCountsDesc => L.Get("SettingPositionCountsDesc");
        public static string SettingManaColorlessLabel => L.Get("SettingManaColorlessLabel");
        public static string SettingManaColorlessLabelDesc => L.Get("SettingManaColorlessLabelDesc");
        public static string SettingManaGroupColors => L.Get("SettingManaGroupColors");
        public static string SettingManaGroupColorsDesc => L.Get("SettingManaGroupColorsDesc");
        public static string SettingBattlefieldStacking => L.Get("SettingBattlefieldStacking");
        public static string SettingBattlefieldStackingDesc => L.Get("SettingBattlefieldStackingDesc");
        public static string SettingSpeechBackend => L.Get("SettingSpeechBackend");
        public static string SettingSpeechBackendDesc => L.Get("SettingSpeechBackendDesc");
        public static string SettingSpeechBackendAuto(string active) => L.Format("SettingSpeechBackendAuto_Format", active);
        public static string SettingSpeechBackendUnavailable(string preferred, string active) =>
            L.Format("SettingSpeechBackendUnavailable_Format", preferred, active);
        public static string SettingCriticalViaSystemVoice => L.Get("SettingCriticalViaSystemVoice");
        public static string SettingCriticalViaSystemVoiceDesc => L.Get("SettingCriticalViaSystemVoiceDesc");
        public static string SettingSpeechRate => L.Get("SettingSpeechRate");
        public static string SettingSpeechRateDesc => L.Get("SettingSpeechRateDesc");
        public static string SettingSpeechRateValue(int rate) =>
            rate == 0 ? L.Get("SettingSpeechRateDefault") : (rate > 0 ? "+" + rate : rate.ToString());
        public static string SettingUrgentSpeechVolume => L.Get("SettingUrgentSpeechVolume");
        public static string SettingUrgentSpeechVolumeDesc => L.Get("SettingUrgentSpeechVolumeDesc");
        public static string SettingVolumePercent(int percent) => L.Format("SettingVolumePercent_Format", percent);
        public static string SettingOn => L.Get("SettingOn");
        public static string SettingOff => L.Get("SettingOff");
        public static string SettingChanged(string name, string value) => L.Format("SettingChanged_Format", name, value);
        public static string SettingItemPosition(int index, int total, string text)
        {
            if (!ShowPositionCounts) return text;
            return L.Format("SettingItemPosition_Format", index, total, text);
        }

        // ===========================================
        // AUTO-UPDATE
        // ===========================================
        public static string UpdateAvailable(string version) => L.Format("UpdateAvailable_Format", version);
        public static string UpdateDownloading => L.Get("UpdateDownloading");
        public static string UpdateLinuxRunInstaller(string version) => L.Format("UpdateLinuxRunInstaller_Format", version);
        public static string UpdateDownloaded => L.Get("UpdateDownloaded");
        public static string UpdateFailed => L.Get("UpdateFailed");
        public static string UpdateNotAvailable(string version) => L.Format("UpdateNotAvailable_Format", version);
        public static string UpdateNotInMenu => L.Get("UpdateNotInMenu");
        public static string SettingCheckForUpdates => L.Get("SettingCheckForUpdates");
        public static string SettingCheckForUpdatesDesc => L.Get("SettingCheckForUpdatesDesc");
        public static string SettingUpdateNotes => L.Get("SettingUpdateNotes");
        public static string SettingUpdateNotesDesc => L.Get("SettingUpdateNotesDesc");
        public static string SettingSupport => L.Get("SettingSupport");
        public static string SettingSupportDesc => L.Get("SettingSupportDesc");
        public static string SettingActionOpen => L.Get("SettingActionOpen");
        public static string SettingOpeningBrowser(string name) => L.Format("SettingOpeningBrowser_Format", name);

        // ===========================================
        // MOD KEYBINDS MENU
        // ===========================================
        public static string SettingModKeybinds => L.Get("SettingModKeybinds");
        public static string SettingModKeybindsDesc => L.Get("SettingModKeybindsDesc");
        public static string KeybindMenuTitle => L.Get("KeybindMenuTitle");
        public static string KeybindResetAllItem => L.Get("KeybindResetAllItem");
        public static string KeybindResetAllDone => L.Get("KeybindResetAllDone");
        public static string KeybindUnbound => L.Get("KeybindUnbound");
        public static string KeybindCustomizedTag => L.Get("KeybindCustomizedTag");
        public static string KeybindItem(string name, string keyLabel) => L.Format("KeybindItem_Format", name, keyLabel);
        public static string KeybindVariantOpponent(string keyLabel) => L.Format("KeybindVariantOpponent_Format", keyLabel);
        public static string KeybindVariantLock(string keyLabel) => L.Format("KeybindVariantLock_Format", keyLabel);
        public static string KeybindCapturePrompt(string name, string current) => L.Format("KeybindCapturePrompt_Format", name, current);
        public static string KeybindReservedNavigation(string keyLabel) => L.Format("KeybindReservedNavigation_Format", keyLabel);
        public static string KeybindReservedGameKey(string keyLabel) => L.Format("KeybindReservedGameKey_Format", keyLabel);
        public static string KeybindGlobalNeedsCtrl => L.Get("KeybindGlobalNeedsCtrl");
        public static string KeybindTwoModifiers => L.Get("KeybindTwoModifiers");
        public static string KeybindShiftReserved => L.Get("KeybindShiftReserved");
        public static string KeybindAltNotAllowed => L.Get("KeybindAltNotAllowed");
        public static string KeybindConflict(string keyLabel, string otherName) => L.Format("KeybindConflict_Format", keyLabel, otherName);
        public static string KeybindApplied(string name, string keyLabel) => L.Format("KeybindApplied_Format", name, keyLabel);
        public static string KeybindUnboundOther(string otherName) => L.Format("KeybindUnboundOther_Format", otherName);
        public static string KeybindSame(string name, string keyLabel) => L.Format("KeybindSame_Format", name, keyLabel);
        public static string KeybindResetDone(string name, string keyLabel) => L.Format("KeybindResetDone_Format", name, keyLabel);
        public static string KeybindCaptureCancelled => L.Get("KeybindCaptureCancelled");
        public static string KeybindsCustomizedNotice => L.Get("KeybindsCustomizedNotice");

        /// <summary>Localized display name of a rebindable action ("Graveyard",
        /// "Repeat last announcement"). Keys follow the pattern KeybindAction_&lt;enum&gt;.</summary>
        public static string KeybindActionName(KeybindAction action) => L.Get($"KeybindAction_{action}");

        /// <summary>Localized keybind category name. Keys: KeybindCategory_&lt;enum&gt;.</summary>
        public static string KeybindCategoryName(KeybindCategory category) => L.Get($"KeybindCategory_{category}");

        /// <summary>
        /// Spoken name of a single key. Letters, digits and F-keys speak as
        /// themselves; numpad and navigation keys have localized names
        /// (KeyName_&lt;enum&gt; keys); anything else falls back to the enum name.
        /// </summary>
        public static string KeyName(UnityEngine.KeyCode key)
        {
            if (key >= UnityEngine.KeyCode.A && key <= UnityEngine.KeyCode.Z) return key.ToString();
            if (key >= UnityEngine.KeyCode.Alpha0 && key <= UnityEngine.KeyCode.Alpha9)
                return ((int)(key - UnityEngine.KeyCode.Alpha0)).ToString();
            if (key >= UnityEngine.KeyCode.F1 && key <= UnityEngine.KeyCode.F15) return key.ToString();
            if (key >= UnityEngine.KeyCode.Keypad0 && key <= UnityEngine.KeyCode.Keypad9)
                return L.Format("KeyName_Numpad_Format", (int)(key - UnityEngine.KeyCode.Keypad0));

            switch (key)
            {
                case UnityEngine.KeyCode.UpArrow: return L.Get("KeyName_UpArrow");
                case UnityEngine.KeyCode.DownArrow: return L.Get("KeyName_DownArrow");
                case UnityEngine.KeyCode.LeftArrow: return L.Get("KeyName_LeftArrow");
                case UnityEngine.KeyCode.RightArrow: return L.Get("KeyName_RightArrow");
                case UnityEngine.KeyCode.Return: return L.Get("KeyName_Enter");
                case UnityEngine.KeyCode.KeypadEnter: return L.Get("KeyName_NumpadEnter");
                case UnityEngine.KeyCode.Space: return L.Get("KeyName_Space");
                case UnityEngine.KeyCode.Escape: return L.Get("KeyName_Escape");
                case UnityEngine.KeyCode.Backspace: return L.Get("KeyName_Backspace");
                case UnityEngine.KeyCode.Tab: return L.Get("KeyName_Tab");
                case UnityEngine.KeyCode.Home: return L.Get("KeyName_Home");
                case UnityEngine.KeyCode.End: return L.Get("KeyName_End");
                case UnityEngine.KeyCode.PageUp: return L.Get("KeyName_PageUp");
                case UnityEngine.KeyCode.PageDown: return L.Get("KeyName_PageDown");
                case UnityEngine.KeyCode.Insert: return L.Get("KeyName_Insert");
                case UnityEngine.KeyCode.Delete: return L.Get("KeyName_Delete");
                default: return key.ToString();
            }
        }

        /// <summary>Spoken form of a chord: "G", "Ctrl+G", "Shift+F4", or the
        /// localized "not bound" for an unbound action.</summary>
        public static string KeyChordLabel(KeyChord chord)
        {
            if (!chord.IsBound) return KeybindUnbound;
            string name = KeyName(chord.Key);
            if (chord.Ctrl) return $"{L.Get("KeyName_Ctrl")}+{name}";
            if (chord.Shift) return $"{L.Get("KeyName_Shift")}+{name}";
            return name;
        }

        // ===========================================
        // HELP MENU
        // ===========================================
        public static string HelpMenuTitle => L.Get("HelpMenuTitle");
        public static string HelpMenuInstructions => L.Get("HelpMenuInstructions");
        public static string HelpItemPosition(int index, int total, string text, bool force = false)
        {
            if (!(force || ShowPositionCounts)) return text;
            return L.Format("HelpItemPosition_Format", index, total, text);
        }
        public static string HelpMenuClosed => L.Get("HelpMenuClosed");

        // Help categories
        public static string HelpCategoryGlobal => L.Get("HelpCategoryGlobal");
        public static string HelpCategoryMenuNavigation => L.Get("HelpCategoryMenuNavigation");
        public static string HelpCategoryDuelZones => L.Get("HelpCategoryDuelZones");
        public static string HelpCategoryDeckBuilder => L.Get("HelpCategoryDeckBuilder");
        public static string HelpShiftEnterCardViewer => L.Get("HelpShiftEnterCardViewer");
        public static string HelpCtrlEnterCardStyles => L.Get("HelpCtrlEnterCardStyles");
        public static string HelpCtrlPageSections => L.Get("HelpCtrlPageSections");
        public static string HelpCategoryDuelInfo => L.Get("HelpCategoryDuelInfo");
        public static string HelpCategoryCardNavigation => L.Get("HelpCategoryCardNavigation");
        public static string HelpCategoryCardDetails => L.Get("HelpCategoryCardDetails");
        public static string HelpCategoryCombat => L.Get("HelpCategoryCombat");
        public static string HelpCategoryBrowser => L.Get("HelpCategoryBrowser");

        // Global shortcuts
        public static string HelpF1Help => L.Get("HelpF1Help");
        public static string HelpF2Settings => L.Get("HelpF2Settings");
        public static string HelpF3Context => L.Get("HelpF3Context");
        public static string HelpF5Update => L.Get("HelpF5Update");
        public static string HelpCtrlF1Tutorial => L.Get("HelpCtrlF1Tutorial");
        public static string HelpCtrlRRepeat => L.Get("HelpCtrlRRepeat");
        public static string HelpCtrlRightCopy => L.Get("HelpCtrlRightCopy");
        public static string HelpBackspace => L.Get("HelpBackspace");

        // Menu navigation
        public static string HelpArrowUpDown => L.Get("HelpArrowUpDown");
        public static string HelpTabNavigation => L.Get("HelpTabNavigation");
        public static string HelpArrowLeftRight => L.Get("HelpArrowLeftRight");
        public static string HelpHomeEnd => L.Get("HelpHomeEnd");
        public static string HelpPageUpDown => L.Get("HelpPageUpDown");
        public static string HelpNumberKeysFilters => L.Get("HelpNumberKeysFilters");
        public static string HelpEnterSpace => L.Get("HelpEnterSpace");

        // Input fields (text entry)
        public static string HelpCategoryInputFields => L.Get("HelpCategoryInputFields");
        public static string HelpEnterEditField => L.Get("HelpEnterEditField");
        public static string HelpEscapeExitField => L.Get("HelpEscapeExitField");
        public static string HelpTabNextField => L.Get("HelpTabNextField");
        public static string HelpShiftTabPrevField => L.Get("HelpShiftTabPrevField");
        public static string HelpArrowsInField => L.Get("HelpArrowsInField");

        // Zones (yours and opponent)
        public static string HelpCHand => L.Get("HelpCHand");
        public static string HelpBBattlefield => L.Get("HelpBBattlefield");
        public static string HelpALands => L.Get("HelpALands");
        public static string HelpRNonCreatures => L.Get("HelpRNonCreatures");
        public static string HelpGGraveyard => L.Get("HelpGGraveyard");
        public static string HelpXExile => L.Get("HelpXExile");
        public static string HelpSStack => L.Get("HelpSStack");
        public static string HelpDLibrary => L.Get("HelpDLibrary");

        // Duel info
        public static string HelpLLifeTotals => L.Get("HelpLLifeTotals");
        public static string HelpTTurnPhase => L.Get("HelpTTurnPhase");
        public static string HelpVPlayerInfo => L.Get("HelpVPlayerInfo");
        public static string HelpMLandSummary => L.Get("HelpMLandSummary");
        public static string HelpETimer => L.Get("HelpETimer");
        public static string HelpKCounters => L.Get("HelpKCounters");
        public static string HelpJJumpRelated => L.Get("HelpJJumpRelated");

        // Card navigation
        public static string HelpLeftRightCards => L.Get("HelpLeftRightCards");
        public static string HelpHomeEndCards => L.Get("HelpHomeEndCards");
        public static string HelpEnterPlay => L.Get("HelpEnterPlay");
        public static string HelpCtrlEnterStack => L.Get("HelpCtrlEnterStack");
        public static string HelpTabTargets => L.Get("HelpTabTargets");

        // Card details
        public static string HelpUpDownDetails => L.Get("HelpUpDownDetails");

        // General duel commands
        public static string HelpCategoryDuelGeneral => L.Get("HelpCategoryDuelGeneral");
        public static string HelpSpaceAdvance => L.Get("HelpSpaceAdvance");
        public static string HelpBackspaceCancel => L.Get("HelpBackspaceCancel");
        public static string HelpEnterSelect => L.Get("HelpEnterSelect");
        public static string HelpYUndo => L.Get("HelpYUndo");
        public static string HelpQQFloatMana => L.Get("HelpQQFloatMana");

        // Combat
        public static string HelpSpaceCombat => L.Get("HelpSpaceCombat");
        public static string HelpBackspaceCombat => L.Get("HelpBackspaceCombat");

        // Browser
        public static string HelpTabBrowser => L.Get("HelpTabBrowser");
        public static string HelpCDZones => L.Get("HelpCDZones");
        public static string HelpEnterToggle => L.Get("HelpEnterToggle");
        public static string HelpSpaceConfirm => L.Get("HelpSpaceConfirm");

        public static string HelpF4Friends => L.Get("HelpF4Friends");

        // Debug keys
        public static string HelpCategoryDebug => L.Get("HelpCategoryDebug");
        public static string HelpF11CardDump => L.Get("HelpF11CardDump");
        public static string HelpF12UIDump => L.Get("HelpF12UIDump");
        public static string HelpShiftF12DebugLog => L.Get("HelpShiftF12DebugLog");
        public static string DebugLogEmpty => L.Get("DebugLogEmpty");
        public static string DebugLogHeader(int count) => L.Format("DebugLogHeader_Format", count);

        // Tips for new users
        public static string HelpCategoryTips => L.Get("HelpCategoryTips");
        public static string HelpTipSpaceAdvance => L.Get("HelpTipSpaceAdvance");
        public static string HelpTipBackspaceCancel => L.Get("HelpTipBackspaceCancel");
        public static string HelpTipCombatBlocking => L.Get("HelpTipCombatBlocking");
        public static string HelpTipExtendedInfo => L.Get("HelpTipExtendedInfo");
        public static string HelpTipManaColorPicker => L.Get("HelpTipManaColorPicker");
        public static string HelpTipCommandZone => L.Get("HelpTipCommandZone");
        public static string HelpTipFullControlPhases => L.Get("HelpTipFullControlPhases");

        // ===========================================
        // BROWSER (Scry, Surveil, Mulligan, etc.)
        // ===========================================
        public static string NoCards => L.Get("NoCards");
        public static string NoButtonSelected => L.Get("NoButtonSelected");
        public static string NoButtonsAvailable => L.Get("NoButtonsAvailable");
        public static string CouldNotTogglePosition => L.Get("CouldNotTogglePosition");
        public static string Selected => L.Get("Selected");
        public static string Deselected => L.Get("Deselected");
        public static string InHand => L.Get("InHand");
        public static string OnStack => L.Get("OnStack");
        public static string Confirmed => L.Get("Confirmed");
        public static string Cancelled => L.Get("Cancelled");
        public static string OrderCardsPickedUp => L.Get("OrderCards_PickedUp");
        public static string OrderCardsCancelled => L.Get("OrderCards_Cancelled");
        public static string OrderCardsPlaced(int position, int total) =>
            L.Format("OrderCards_Placed_Format", position, total);
        public static string NoConfirmButton => L.Get("NoConfirmButton");
        public static string BrowserConfirmGuard => L.Get("BrowserConfirmGuard");
        public static string BrowserDeclineGuard => L.Get("BrowserDeclineGuard");
        public static string KeepOnTop => L.Get("KeepOnTop");
        public static string PutOnBottom => L.Get("PutOnBottom");
        public static string ZoneChange => L.Get("ZoneChange");
        public static string CouldNotClick(string label) => L.Format("CouldNotClick_Format", label);
        public static string BrowserCards(int count, string browserName) =>
            count == 1
                ? L.Format("BrowserCards_One_Base", browserName)
                : L.Format("BrowserCards_Format_Base", browserName, count);
        public static string MulliganEntry(string handSummary) =>
            L.Format("MulliganEntry_Format_Base", handSummary);
        public static string BrowserOptions(string browserName) =>
            L.Format("BrowserOptions_Format_Base", browserName);
        public static string RepeatSelectionSelected => L.Get("RepeatSelection_Selected");
        public static string RepeatSelectionEntry(string browserName, int optionCount, int selectedCount, string subheaderText)
        {
            string entry = optionCount == 1
                ? L.Format("RepeatSelection_Entry_One", browserName)
                : L.Format("RepeatSelection_Entry_Format", browserName, optionCount);
            if (selectedCount > 0)
                entry += ", " + L.Format("RepeatSelection_SelectedCount_Format", selectedCount);
            if (!string.IsNullOrEmpty(subheaderText))
                entry += ". " + subheaderText;
            return entry;
        }

        // ===========================================
        // MASTERY SCREEN
        // ===========================================
        public static string MasteryActivation(string trackName, int level, int total, string xp) =>
            L.Format("MasteryActivation_Format", trackName, level, total, xp);
        public static string MasteryLevel(int level, string reward, string status) =>
            string.IsNullOrEmpty(status)
                ? L.Format("MasteryLevel_Format", level, reward)
                : L.Format("MasteryLevelWithStatus_Format", level, reward, status);
        public static string MasteryTier(string tierName, string reward, int quantity) =>
            quantity > 1 ? L.Format("MasteryTierWithQuantity_Format", tierName, quantity, reward) : L.Format("MasteryTier_Format", tierName, reward);
        public static string MasteryPage(int current, int total) => L.Format("MasteryPage_Format", current, total);
        public static string MasteryLevelDetail(int level, string tiers, string status) =>
            string.IsNullOrEmpty(status)
                ? L.Format("MasteryLevelDetail_Format", level, tiers)
                : L.Format("MasteryLevelDetailWithStatus_Format", level, tiers, status);
        public static string MasteryCompleted => L.Get("MasteryCompleted");
        public static string MasteryCurrentLevel => L.Get("MasteryCurrentLevel");
        public static string MasteryPremiumLocked => L.Get("MasteryPremiumLocked");
        public static string MasteryFree => L.Get("MasteryFree");
        public static string MasteryPremium => L.Get("MasteryPremium");
        public static string MasteryRenewal => L.Get("MasteryRenewal");
        public static string MasteryNoReward => L.Get("MasteryNoReward");
        public static string MasteryStatus => L.Get("MasteryStatus");
        public static string MasteryStatusInfo(int level, int total, string xp) =>
            string.IsNullOrEmpty(xp)
                ? L.Format("MasteryStatusInfo_Format", level, total)
                : L.Format("MasteryStatusInfoWithXP_Format", level, total, xp);

        // ===========================================
        // PRIZE WALL
        // ===========================================
        public static string PrizeWallActivation(int itemCount, string spheres) =>
            L.Format("PrizeWallActivation_Format", itemCount, spheres);
        public static string PrizeWallItem(int index, int total, string name) =>
            L.Format("PrizeWallItem_Format", index, total, name);
        public static string PrizeWallSphereStatus(string spheres) =>
            L.Format("PrizeWallSphereStatus_Format", spheres);
        public static string PrizeWallSphereCost => L.Get("PrizeWallSphereCost");
        public static string PopupCancel => L.Get("PopupCancel");

        // ===========================================
        // ACHIEVEMENTS SCREEN
        // ===========================================
        public static string AchievementsActivation(int tabCount) =>
            L.Format("AchievementsActivation_Format", tabCount);
        public static string AchievementsGroups(string tabName, int groupCount) =>
            L.Format("AchievementsGroups_Format", tabName, groupCount);
        public static string AchievementsInGroup(string groupName, int achievementCount) =>
            L.Format("AchievementsInGroup_Format", groupName, achievementCount);
        public static string AchievementGroup(string title, string description, int completed, int total, int claimable) =>
            string.IsNullOrEmpty(description)
                ? L.Format("AchievementGroup_Format", title, completed, total, claimable)
                : L.Format("AchievementGroupDesc_Format", title, description, completed, total, claimable);
        public static string AchievementEntry(string title, string description, string status, bool favorite) =>
            favorite
                ? L.Format("AchievementEntryFavorite_Format", title, description, status)
                : L.Format("AchievementEntry_Format", title, description, status);
        public static string AchievementCompleted => L.Get("AchievementCompleted");
        public static string AchievementClaimed => L.Get("AchievementClaimed");
        public static string AchievementReadyToClaim => L.Get("AchievementReadyToClaim");
        public static string AchievementTracked => L.Get("AchievementTracked");
        public static string AchievementUntracked => L.Get("AchievementUntracked");
        public static string AchievementActionClaim => L.Get("AchievementActionClaim");
        public static string AchievementActionTrack => L.Get("AchievementActionTrack");
        public static string AchievementActionUntrack => L.Get("AchievementActionUntrack");
        public static string AchievementActionGeneric => L.Get("AchievementActionGeneric");
        public static string AchievementActionPosition(string label, int index, int total) =>
            L.Format("AchievementActionPosition_Format", label, index, total);
        public static string AchievementSummaryTab => L.Get("AchievementSummaryTab");
        public static string AchievementSectionTracked => L.Get("AchievementSectionTracked");
        public static string AchievementSectionUpNext => L.Get("AchievementSectionUpNext");
        public static string AchievementSectionEmpty => L.Get("AchievementSectionEmpty");

        // ===========================================
        // INLINE STRING MIGRATIONS
        // ===========================================
        public static string SearchResults(int count) => L.Format("SearchResults_Format", count);
        public static string SearchResultsItems(int count) => L.Format("SearchResultsItems_Format", count);
        public static string ExitedEditMode => L.Get("ExitedEditMode");
        public static string DropdownClosed => L.Get("DropdownClosed");
        public static string PopupClosed => L.Get("PopupClosed");
        public static string Percent(int value) => L.Format("Percent_Format", value);
        public static string ActionNotAvailable => L.Get("ActionNotAvailable");
        public static string EditingTextField => L.Get("EditingTextField");
        public static string ManaAmount(string mana) => L.Format("Mana_Format", mana);
        public static string FirstSection => L.Get("FirstSection");
        public static string LastSection => L.Get("LastSection");
        public static string StartOfRow => L.Get("StartOfRow");
        public static string EndOfRowNav => L.Get("EndOfRowNav");
        public static string ApplyingFilters => L.Get("ApplyingFilters");
        public static string FiltersReset => L.Get("FiltersReset");
        public static string FiltersCancelled => L.Get("FiltersCancelled");
        public static string FiltersDismissed => L.Get("FiltersDismissed");
        public static string FilterRowColors => L.Get("FilterRowColors");
        public static string FilterRowManaCost => L.Get("FilterRowManaCost");
        public static string FilterRowTypes => L.Get("FilterRowTypes");
        public static string FilterRowRarity => L.Get("FilterRowRarity");
        public static string FilterRowSets => L.Get("FilterRowSets");
        public static string FilterRowActions => L.Get("FilterRowActions");
        public static string FilterAllSets => L.Get("FilterAllSets");
        public static string FilterRowsCount(int count) => L.Format("FilterRowsCount", count.ToString());
        public static string CouldNotClosePopup => L.Get("CouldNotClosePopup");
        public static string Opening(string name) => L.Format("Opening_Format", name);
        public static string Toggled(string label) => L.Format("Toggled_Format", label);
        public static string FirstPack => L.Get("FirstPack");
        public static string LastPack => L.Get("LastPack");

        // Pack type labels (appended to pack name in booster carousel)
        public static string PackTypeMythic => L.Get("PackTypeMythic");
        public static string PackTypeAlchemy => L.Get("PackTypeAlchemy");
        public static string PackTypeBonus => L.Get("PackTypeBonus");
        public static string ExitedInputField => L.Get("ExitedInputField");
        public static string PageOf(int current, int total) => L.Format("Page_Format", current, total);
        public static string PageLabel(string label) => L.Format("PageLabel_Format", label);
        public static string FilterLabel(string label, string state) => L.Format("FilterLabel_Format", label, state);
        public static string ActivatedBare => L.Get("Activated");
        public static string Activated(string label) => L.Format("Activated_Format", label);
        public static string NoFilter(int index, int count) => L.Format("NoFilter_Format", index, count);
        public static string NoFiltersAvailable => L.Get("NoFiltersAvailable");
        public static string BackToMailList => L.Get("BackToMailList");
        public static string AtTopLevel => L.Get("AtTopLevel");
        public static string NoItemsAvailable(string name) => L.Format("NoItemsAvailable_Format", name);
        public static string Loading(string name) => L.Format("Loading_Format", name);
        public static string TabItems(string name, int count) => L.Format("TabItems_Format", name, count);
        public static string TabNoItems(string name) => L.Format("TabNoItems_Format", name);
        public static string NoPurchaseOption => L.Get("NoPurchaseOption");
        public static string StoreSwitchesToTab(string tab) => L.Format("StoreSwitchesToTab_Format", tab);
        public static string StoreConfirmPurchase => L.Get("StoreConfirmPurchase");
        public static string StoreConfirmPurchaseItem(string item) => L.Format("StoreConfirmPurchase_Format", item);

        // Store set filter (Packs tab)
        public static string StoreSetFilterPosition(string name, int index, int total) =>
            L.Format("StoreSetFilter_Position_Format", name, index, total);
        public static string StoreSetFilterItems(string name, int count) =>
            count == 1 ? L.Format("StoreSetFilter_Items_One", name) : L.Format("StoreSetFilter_Items_Format", name, count);
        public static string StoreSetFilterEnterItems(string name, int count) =>
            count == 1 ? L.Format("StoreSetFilter_EnterItems_One", name) : L.Format("StoreSetFilter_EnterItems_Format", name, count);
        public static string NoDetailsAvailable => L.Get("NoDetailsAvailable");
        public static string NoCardDetails => L.Get("NoCardDetails");
        public static string TabsCount(int count) => L.Format("Tabs_Format", count);
        public static string TabPositionOf(int index, int total, string label)
        {
            if (!ShowPositionCounts) return label;
            return L.Format("TabPositionOf_Format", index, total, label);
        }
        public static string OptionsAvailable(int count, string hint) => L.Format("OptionsAvailable_Format", count, hint);
        public static string Continuing => L.Get("Continuing");
        public static string SeasonRevealing => L.Get("SeasonRevealing");
        public static string FoundRewards(int count) => L.Format("FoundRewards_Format", count);
        // Reward-tile labels. The reward *nouns* the game itself knows (Gold, Gems,
        // Packs, ...) are read from the client's localization instead; these are the
        // wrappers the mod adds around them.
        public static string RewardCardIndex(int index) => L.Format("RewardCardIndex_Format", index);
        public static string RewardEmote(string name) => L.Format("RewardEmote_Format", name);
        public static string RewardAvatar(string name) => L.Format("RewardAvatar_Format", name);
        public static string RewardPet(string name) => L.Format("RewardPet_Format", name);
        public static string RewardGeneric(int index) => L.Format("RewardGeneric_Format", index);
        public static string PaymentPage(int count) => L.Format("PaymentPage_Format", count);
        public static string DropdownOpened => L.Get("DropdownOpened");

        public static string CouldNotMove(string name) => L.Format("CouldNotMove_Format", name);
        public static string MovedTo(string card, string zone) => L.Format("MovedTo_Format", card, zone);
        public static string ZoneEntry(string zoneName, int count, string cardName) =>
            L.Format("ZoneEntry_Format", zoneName, count, cardName, count);
        public static string ZoneEntryEmpty(string zoneName) => L.Format("ZoneEntryEmpty_Format", zoneName);
        public static string CardInZone(string cardName, string zoneName, int index, int total) =>
            L.Format("CardInZone_Format", cardName, zoneName, index, total);
        public static string CouldNotSend(string name) => L.Format("CouldNotSend_Format", name);
        public static string PortraitNotFound => L.Get("PortraitNotFound");
        public static string PortraitNotAvailable => L.Get("PortraitNotAvailable");
        public static string PortraitButtonNotFound => L.Get("PortraitButtonNotFound");
        public static string NoActiveScreen => L.Get("NoActiveScreen");
        public static string CopiedToClipboard(string text) => L.Format("CopiedToClipboard_Format", text);
        public static string NothingToCopy => L.Get("NothingToCopy");
        public static string CopyFailed => L.Get("CopyFailed");
        public static string NoCardToInspect => L.Get("NoCardToInspect");
        public static string NoElementSelected => L.Get("NoElementSelected");
        public static string DebugDumpComplete => L.Get("DebugDumpComplete");
        public static string CardDetailsDumped => L.Get("CardDetailsDumped");
        public static string NoPackToInspect => L.Get("NoPackToInspect");
        public static string CouldNotFindPackParent => L.Get("CouldNotFindPackParent");
        public static string PackDetailsDumped => L.Get("PackDetailsDumped");
        public static string WaitingForPlayable => L.Get("WaitingForPlayable");
        public static string NoSearchResults => L.Get("NoSearchResults");
        public static string SearchInvalid => L.Get("SearchInvalid");
        public static string EnterToSelect => L.Get("EnterToSelect");
        public static string LetterSearchNoMatch(string prefix) => L.Format("LetterSearch_NoMatch_Format", prefix);

        // ===========================================
        // SCREEN TITLES
        // ===========================================
        public static string ScreenHome => L.Get("ScreenHome");
        public static string ScreenDecks => L.Get("ScreenDecks");
        public static string ScreenProfile => L.Get("ScreenProfile");
        public static string ScreenStore => L.Get("ScreenStore");
        public static string ScreenMastery => L.Get("ScreenMastery");
        public static string ScreenAchievements => L.Get("ScreenAchievements");
        public static string ScreenLearnToPlay => L.Get("ScreenLearnToPlay");
        public static string ScreenPackOpening => L.Get("ScreenPackOpening");
        public static string ScreenSealedPackOpening => L.Get("ScreenSealedPackOpening");
        public static string ScreenColorChallenge => L.Get("ScreenColorChallenge");
        public static string ScreenDeckBuilder => L.Get("ScreenDeckBuilder");
        public static string ScreenDeckBuilderReadOnly => L.Get("ScreenDeckBuilderReadOnly");
        public static string ReadOnlyDeckWarning => L.Get("ReadOnlyDeckWarning");
        public static string ScreenDeckSelection => L.Get("ScreenDeckSelection");
        public static string ScreenEvent => L.Get("ScreenEvent");
        public static string ScreenRewards => L.Get("ScreenRewards");
        public static string ScreenPacks => L.Get("ScreenPacks");
        public static string ScreenCardUnlocked => L.Get("ScreenCardUnlocked");
        public static string ScreenCardUnlockedCount(int count) =>
            count == 1 ? L.Get("ScreenCardUnlocked_One") : L.Format("ScreenCardUnlocked_Format", count);
        public static string ScreenDecksUnlocked => L.Get("ScreenDecksUnlocked");
        public static string ScreenDecksUnlockedCount(int count) =>
            count == 1 ? L.Get("ScreenDecksUnlocked_One") : L.Format("ScreenDecksUnlocked_Format", count);
        public static string DeckNumber(int n) => L.Format("Deck_Format", n);
        public static string HiddenCard => L.Get("HiddenCard");
        public static string ScreenPackContents => L.Get("ScreenPackContents");
        public static string ScreenPackContentsCount(int count) =>
            count == 1 ? L.Get("ScreenPackContents_One") : L.Format("ScreenPackContents_Format", count);
        public static string ScreenDraft => L.Get("ScreenDraft");
        public static string ScreenDraftPick => L.Get("ScreenDraftPick");
        public static string ScreenDraftPickCount(int count) =>
            count == 1 ? L.Get("ScreenDraftPick_One") : L.Format("ScreenDraftPick_Format", count);
        public static string ScreenDraftPopup => L.Get("ScreenDraftPopup");
        public static string DraftPickedCount(int count) =>
            count == 1 ? L.Get("DraftPickedCount_One") : L.Format("DraftPickedCount_Format", count);
        public static string DraftWaitingForPlayers => L.Get("DraftWaitingForPlayers");
        // Position in the draft. Sighted players read this off the pack header.
        public static string DraftPackPick(int pack, int pick) => L.Format("DraftPackPick_Format", pack, pick);
        // Pick quota. Only announced when it is greater than 1 — "take 1 card" on every pack
        // of every ordinary draft would be dead information.
        public static string DraftTakeCards(int count) => L.Format("DraftTakeCards_Format", count);
        public static string DraftSelectMore(int count) =>
            count == 1 ? L.Get("DraftSelectMore_One") : L.Format("DraftSelectMore_Format", count);
        public static string DraftConfirmSelection => L.Get("DraftConfirmSelection");
        public static string DraftNoConfirmButton => L.Get("DraftNoConfirmButton");
        public static string DraftPackNotReady => L.Get("DraftPackNotReady");
        public static string DraftPickTooFast => L.Get("DraftPickTooFast");
        // Selecting past the pick quota evicts the oldest unlocked reservation. Only reported
        // in multi-pick drafts, where the dropped card is otherwise lost without a word.
        public static string DraftReplacedCard(string cardName) => L.Format("DraftReplacedCard_Format", cardName);
        // Human-draft pick timer (auto-pick countdown). Only meaningful in HumanDraft mode.
        public static string DraftTimerRemaining(int seconds) =>
            seconds == 1 ? L.Get("DraftTimerRemaining_One") : L.Format("DraftTimerRemaining_Format", seconds);
        public static string DraftTimerWarning(int seconds) => L.Format("DraftTimerWarning_Format", seconds);
        public static string DraftTimerHurry => L.Get("DraftTimerHurry");
        public static string DraftTimerTimeUp => L.Get("DraftTimerTimeUp");
        public static string DraftTimerNoLimit => L.Get("DraftTimerNoLimit");
        public static string DraftTimerUnavailable => L.Get("DraftTimerUnavailable");
        // Human ("table") draft queue / ready-up lobby
        public static string ScreenTableDraftQueue => L.Get("ScreenTableDraftQueue");
        public static string TableDraftQueueStatusQueueing => L.Get("TableDraftQueueStatusQueueing");
        public static string TableDraftQueueStatusReadyUp => L.Get("TableDraftQueueStatusReadyUp");
        public static string TableDraftQueueStatusConfirmed => L.Get("TableDraftQueueStatusConfirmed");
        public static string TableDraftQueueStatusStarting => L.Get("TableDraftQueueStatusStarting");
        public static string TableDraftQueuePlayers(int inPod, int capacity) => L.Format("TableDraftQueuePlayers_Format", inPod, capacity);
        public static string TableDraftQueuePlayersNoCap(int inPod) => L.Format("TableDraftQueuePlayersNoCap_Format", inPod);
        public static string TableDraftQueueReadyCount(int ready, int total) => L.Format("TableDraftQueueReadyCount_Format", ready, total);
        public static string TableDraftQueueTimeQueue(string time) => L.Format("TableDraftQueueTimeQueue_Format", time);
        public static string TableDraftQueueTimeReady(string time) => L.Format("TableDraftQueueTimeReady_Format", time);
        public static string TableDraftQueueReadyButton => L.Get("TableDraftQueueReadyButton");
        public static string TableDraftQueueCancelButton => L.Get("TableDraftQueueCancelButton");
        public static string UpDownForMore(int count) => L.Format("UpDownForMore_Format", count);
        public static string ScreenFriends => L.Get("ScreenFriends");
        public static string ScreenHomeWithEvents => L.Get("ScreenHomeWithEvents");
        public static string ScreenHomeWithColorChallenge => L.Get("ScreenHomeWithColorChallenge");
        public static string ScreenNavigationBar => L.Get("ScreenNavigationBar");
        public static string ScreenCollection => L.Get("ScreenCollection");
        public static string ScreenSettings => L.Get("ScreenSettings");
        public static string ScreenMenu => L.Get("ScreenMenu");
        public static string ScreenPlayModeSelection => L.Get("ScreenPlayModeSelection");
        public static string ScreenDirectChallenge => L.Get("ScreenDirectChallenge");
        public static string ScreenFriendChallenge => L.Get("ScreenFriendChallenge");
        public static string ChallengeYou => L.Get("ChallengeYou");
        public static string ChallengeOpponent => L.Get("ChallengeOpponent");
        public static string ChallengeNotInvited => L.Get("ChallengeNotInvited");
        public static string ChallengeInvited => L.Get("ChallengeInvited");
        public static string ChallengeInviteRecentOpponents => L.Get("ChallengeInviteRecentOpponents");
        public static string ChallengeSettingsLocked => L.Get("ChallengeSettingsLocked");
        public static string ChallengeLocked(string label) => L.Format("ChallengeLocked_Format", label);
        public static string ChallengeOpponentJoined(string name) => L.Format("ChallengeOpponentJoined_Format", name);
        public static string ChallengeOpponentLeft => L.Get("ChallengeOpponentLeft");
        public static string ChallengeMatchStarting => L.Get("ChallengeMatchStarting");
        public static string ChallengeCountdownCancelled => L.Get("ChallengeCountdownCancelled");
        public static string ChallengeKickOpponent => L.Get("ChallengeKickOpponent");
        public static string ChallengeBlockOpponent => L.Get("ChallengeBlockOpponent");
        public static string ChallengeAddFriend => L.Get("ChallengeAddFriend");
        public static string ScreenConfirmation => L.Get("ScreenConfirmation");
        public static string ScreenInviteFriend => L.Get("ScreenInviteFriend");
        public static string ScreenSocial => L.Get("ScreenSocial");
        public static string ScreenPlay => L.Get("ScreenPlay");
        public static string ScreenEvents => L.Get("ScreenEvents");
        public static string ScreenFindMatch => L.Get("ScreenFindMatch");
        public static string ScreenMatchEnded => L.Get("ScreenMatchEnded");
        public static string ScreenSearchingForMatch => L.Get("ScreenSearchingForMatch");
        public static string ScreenLoading => L.Get("ScreenLoading");
        public static string ScreenSettingsGameplay => L.Get("ScreenSettingsGameplay");
        public static string ScreenSettingsGraphics => L.Get("ScreenSettingsGraphics");
        public static string ScreenSettingsAudio => L.Get("ScreenSettingsAudio");
        public static string ScreenSettingsAccount => L.Get("ScreenSettingsAccount");
        public static string ScreenQuickMenu => L.Get("ScreenQuickMenu");
        public static string QuickMenuOptions => L.Get("QuickMenuOptions");
        public static string ScreenDownload => L.Get("ScreenDownload");
        public static string ScreenAdvancedFilters => L.Get("ScreenAdvancedFilters");
        public static string ScreenPrizeWall => L.Get("ScreenPrizeWall");
        public static string ScreenDuel => L.Get("ScreenDuel");
        public static string ScreenSideboard => L.Get("ScreenSideboard");
        public static string ScreenPreGame => L.Get("ScreenPreGame");
        public static string ScreenWhatsNew => L.Get("ScreenWhatsNew");
        public static string ScreenAnnouncement => L.Get("ScreenAnnouncement");
        public static string ScreenRewardPopup => L.Get("ScreenRewardPopup");
        public static string ScreenOverlay => L.Get("ScreenOverlay");
        public static string WaitingForServer => L.Get("WaitingForServer");

        // ===========================================
        // DECK BUILDER SIDEBOARD (constructed)

        /// <summary>
        /// Label for the deck builder's sideboard title panel, e.g. "Sideboard, 4 cards".
        /// Carries the count so an empty sideboard is still announced when the toggle is on.
        /// </summary>
        public static string DeckBuilderSideboardCount(int count) =>
            count == 1 ? L.Get("DeckBuilderSideboardCount_One")
                       : L.Format("DeckBuilderSideboardCount_Format", count);

        /// <summary>
        /// Spoken when Ctrl+Enter cannot add a copy because the game disabled the tile's
        /// add button (read-only decks, style mode).
        /// </summary>
        public static string DeckBuilderCannotAddCopy => L.Get("DeckBuilderCannotAddCopy");

        /// <summary>
        /// Sole entry of the Deck List placeholder group shown while the deck is empty.
        /// </summary>
        public static string DeckListEmpty => L.Get("DeckListEmpty");

        // SIDEBOARD (Bo3)
        // ===========================================
        public static string Sideboard_Activated(string playerName, int playerWins, string opponentName, int opponentWins, int poolCount, int deckCount) =>
            L.Format("Sideboard_Activated_Format", playerName, playerWins, opponentName, opponentWins, poolCount, deckCount);
        public static string Sideboard_Timer(string timeRemaining) => L.Format("Sideboard_Timer_Format", timeRemaining);
        public static string Sideboard_Score(string playerName, int playerWins, string opponentName, int opponentWins) =>
            L.Format("Sideboard_Score_Format", playerName, playerWins, opponentName, opponentWins);
        public static string Sideboard_PoolZone(int count) =>
            count == 1 ? L.Get("Sideboard_PoolZone_One") : L.Format("Sideboard_PoolZone_Format", count);
        public static string Sideboard_DeckZone(int count) =>
            count == 1 ? L.Get("Sideboard_DeckZone_One") : L.Format("Sideboard_DeckZone_Format", count);
        public static string Sideboard_CardAdded(string cardName) => L.Format("Sideboard_CardAdded_Format", cardName);
        public static string Sideboard_CardRemoved(string cardName) => L.Format("Sideboard_CardRemoved_Format", cardName);
        public static string Sideboard_Submitted => L.Get("Sideboard_Submitted");
        public static string Sideboard_ViewBattlefield => L.Get("Sideboard_ViewBattlefield");
        public static string Sideboard_ViewDeck => L.Get("Sideboard_ViewDeck");
        public static string Sideboard_PageInfo(int current, int total) => L.Format("Sideboard_PageInfo_Format", current, total);
        public static string Sideboard_InfoZone => L.Get("Sideboard_InfoZone");

        // ===========================================
        // SURVEY POPUP
        // ===========================================
        public static string SurveyGood => L.Get("SurveyGood");
        public static string SurveyBad => L.Get("SurveyBad");
        public static string SurveyHint => L.Get("SurveyHint");

        // ===========================================
        // ELEMENT GROUPS
        // ===========================================
        public static string GroupName(Services.ElementGrouping.ElementGroup group)
        {
            switch (group)
            {
                case Services.ElementGrouping.ElementGroup.Primary: return L.Get("GroupPrimaryActions");
                case Services.ElementGrouping.ElementGroup.Play: return L.Get("GroupPlay");
                case Services.ElementGrouping.ElementGroup.Progress: return L.Get("GroupProgress");
                case Services.ElementGrouping.ElementGroup.Objectives: return L.Get("GroupObjectives");
                case Services.ElementGrouping.ElementGroup.Social: return L.Get("GroupSocial");
                case Services.ElementGrouping.ElementGroup.Filters: return L.Get("GroupFilters");
                case Services.ElementGrouping.ElementGroup.Content: return L.Get("GroupContent");
                case Services.ElementGrouping.ElementGroup.Settings: return L.Get("GroupSettings");
                case Services.ElementGrouping.ElementGroup.Secondary: return L.Get("GroupSecondaryActions");
                case Services.ElementGrouping.ElementGroup.Popup: return L.Get("GroupDialog");
                case Services.ElementGrouping.ElementGroup.FriendsPanel: return L.Get("GroupFriends");
                case Services.ElementGrouping.ElementGroup.PlayBladeTabs: return L.Get("GroupTabs");
                case Services.ElementGrouping.ElementGroup.PlayBladeContent: return L.Get("GroupPlayOptions");
                case Services.ElementGrouping.ElementGroup.PlayBladeFolders: return L.Get("GroupFolders");
                case Services.ElementGrouping.ElementGroup.PlayBladeEventFilters: return L.Get("GroupEventFilters");
                case Services.ElementGrouping.ElementGroup.SettingsMenu: return L.Get("GroupSettingsMenu");
                case Services.ElementGrouping.ElementGroup.NPE: return L.Get("GroupTutorial");
                case Services.ElementGrouping.ElementGroup.DeckBuilderCollection: return L.Get("GroupCollection");
                case Services.ElementGrouping.ElementGroup.DeckBuilderDeckList: return L.Get("GroupDeckList");
                case Services.ElementGrouping.ElementGroup.DeckBuilderSideboard: return L.Get("GroupSideboard");
                case Services.ElementGrouping.ElementGroup.DeckBuilderInfo: return L.Get("GroupDeckInfo");
                case Services.ElementGrouping.ElementGroup.EventInfo: return L.Get("GroupEventInfo");
                case Services.ElementGrouping.ElementGroup.EventRewards: return L.Get("GroupRewards");
                case Services.ElementGrouping.ElementGroup.MailboxList: return L.Get("GroupMailList");
                case Services.ElementGrouping.ElementGroup.MailboxContent: return L.Get("GroupMail");
                case Services.ElementGrouping.ElementGroup.RewardsPopup: return L.Get("GroupRewards");
                case Services.ElementGrouping.ElementGroup.FriendsPanelChallenge: return L.Get("GroupFriendsPanelChallenge");
                case Services.ElementGrouping.ElementGroup.FriendsPanelAddFriend: return L.Get("GroupFriendsPanelAddFriend");
                case Services.ElementGrouping.ElementGroup.FriendSectionFriends: return L.Get("GroupFriendSectionFriends");
                case Services.ElementGrouping.ElementGroup.FriendSectionIncoming: return L.Get("GroupFriendSectionIncoming");
                case Services.ElementGrouping.ElementGroup.FriendSectionOutgoing: return L.Get("GroupFriendSectionOutgoing");
                case Services.ElementGrouping.ElementGroup.FriendSectionBlocked: return L.Get("GroupFriendSectionBlocked");
                case Services.ElementGrouping.ElementGroup.FriendSectionChallenges: return L.Get("GroupFriendSectionChallenges");
                case Services.ElementGrouping.ElementGroup.FriendsPanelProfile: return L.Get("GroupFriendsPanelProfile");
                case Services.ElementGrouping.ElementGroup.ChallengeMain: return L.Get("GroupChallengeMain");
                case Services.ElementGrouping.ElementGroup.ChatWindow: return L.Get("GroupChatWindow");
                default: return L.Get("GroupOther");
            }
        }

        public static string NoItemsFound => L.Get("NoItemsFound");
        public static string NoNavigableItemsFound => L.Get("NoNavigableItemsFound");
        public static string ItemCount(int count) =>
            count == 1 ? L.Get("ItemCount_One") : L.Format("ItemCount_Format", count);
        public static string GroupCount(int count) => L.Format("GroupCount_Format", count);
        public static string GroupItemCount(string groupName, string itemCount) =>
            L.Format("GroupItemCount_Format", groupName, itemCount);
        public static string ItemPositionOf(int index, int total, string label, bool force = false)
        {
            if (!(force || ShowPositionCounts)) return label;
            return L.Format("ItemPositionOf_Format", index, total, label);
        }
        public static string ScreenGroupsSummary(string screenName, string groupCount, string currentAnnouncement) =>
            L.Format("ScreenGroupsSummary_Format", screenName, groupCount, currentAnnouncement);
        public static string ScreenItemsSummary(string screenName, string itemCount, string firstElement) =>
            L.Format("ScreenItemsSummary_Format", screenName, itemCount, firstElement);
        public static string ObjectivesEntry(string itemCount) =>
            L.Format("ObjectivesEntry_Format", itemCount);
        public static string Bo3Toggle() => L.Get("Bo3Toggle");

        // ===========================================
        // EVENT / PACKET ACCESSIBILITY
        // ===========================================
        public static string ScreenPacketSelect => L.Get("ScreenPacketSelect");
        public static string EventTileRanked => L.Get("EventTileRanked");
        public static string EventTileBo3 => L.Get("EventTileBo3");
        public static string EventTileInProgress => L.Get("EventTileInProgress");
        public static string EventTileProgress(int wins, int maxWins) => L.Format("EventTileProgress_Format", wins, maxWins);
        public static string EventPageSummary(int wins, int maxWins) => L.Format("EventPageSummary_Format", wins, maxWins);
        public static string EventScreenTitle(string eventName) => L.Format("EventScreenTitle_Format", eventName);
        public static string PacketOf(int current, int total) => L.Format("PacketOf_Format", current, total);
        public static string EventInfoLabel => L.Get("EventInfoLabel");
        // Win-reward ladder on the event page (one element per tier inside the Rewards
        // group). The markers mirror the bubble the game highlights.
        public static string EventRewardCurrent => L.Get("EventRewardCurrent");
        public static string EventRewardEarned => L.Get("EventRewardEarned");
        // Paid event entry. Gold and token entries are charged the moment the button is
        // clicked — the game only opens a confirmation dialog for gem entries.
        public static string EventEntryFeeConfirm(string price) => L.Format("EventEntryFeeConfirm_Format", price);
        public static string EventEntryFeeConfirmUnknown => L.Get("EventEntryFeeConfirmUnknown");
        // Pay button shown but not interactable (event not started yet, entry already used).
        public static string EventEntryUnavailable => L.Get("EventEntryUnavailable");
        // Arena Direct physical-prize confirmation popup.
        public static string PhysicalPrizeNoDismiss => L.Get("PhysicalPrizeNoDismiss");
        // Appended to any control that leaves the game for a web page.
        public static string OpensWebBrowser => L.Get("OpensWebBrowser");
        public static string ColorChallengeProgress(string trackName, int unlocked, int total, bool completed, int aiCount = 0, int pvpCount = 0)
        {
            bool hasTrack = !string.IsNullOrEmpty(trackName);
            if (completed)
                return hasTrack ? L.Format("ColorChallengeTrackComplete_Format", trackName) : L.Get("ColorChallengeComplete");
            if (total > 0)
            {
                string progress = hasTrack
                    ? L.Format("ColorChallengeProgress_Format", trackName, unlocked, total)
                    : L.Format("ColorChallengeProgressNoTrack_Format", unlocked, total);
                if (aiCount > 0 || pvpCount > 0)
                    progress += ", " + L.Format("ColorChallengeMatchBreakdown_Format", aiCount, pvpCount);
                return progress;
            }
            return hasTrack ? trackName : null;
        }
        public static string ColorChallengeNode(string roman) => L.Format("ColorChallengeNode_Format", roman);
        public static string ColorChallengeNodeCompleted => L.Get("ColorChallengeNodeCompleted");
        public static string ColorChallengeNodeCurrent => L.Get("ColorChallengeNodeCurrent");
        public static string ColorChallengeNodeLocked => L.Get("ColorChallengeNodeLocked");
        public static string ColorChallengeNodeAvailable => L.Get("ColorChallengeNodeAvailable");
        public static string ColorChallengeMatchPvP => L.Get("ColorChallengeMatchPvP");
        public static string ColorChallengeMatchAI => L.Get("ColorChallengeMatchAI");
        public static string ColorChallengeDeckUpgrade => L.Get("ColorChallengeDeckUpgrade");
        public static string ColorChallengeReward(string reward)
            => L.Format("ColorChallengeReward_Format", reward);

        // ===========================================
        // FULL CONTROL & PHASE STOPS
        // ===========================================
        public static string FullControl_On => L.Get("FullControl_On");
        public static string FullControl_Off => L.Get("FullControl_Off");
        public static string FullControl_Locked => L.Get("FullControl_Locked");
        public static string FullControl_Unlocked => L.Get("FullControl_Unlocked");
        public static string PassUntilResponse_On => L.Get("PassUntilResponse_On");
        public static string PassUntilResponse_Off => L.Get("PassUntilResponse_Off");
        public static string SkipTurn_On => L.Get("SkipTurn_On");
        public static string SkipTurn_Off => L.Get("SkipTurn_Off");
        public static string PhaseSkipGuard_Warning => L.Get("PhaseSkipGuard_Warning");
        public static string BlockSkipGuard_Warning => L.Get("BlockSkipGuard_Warning");
        public static string PhaseStop_Set(string phase) => L.Format("PhaseStop_Set_Format", phase);
        public static string PhaseStop_Cleared(string phase) => L.Format("PhaseStop_Cleared_Format", phase);

        // Phase stop names (for announcements)
        public static string PhaseStop_Upkeep => L.Get("PhaseStop_Upkeep");
        public static string PhaseStop_Draw => L.Get("PhaseStop_Draw");
        public static string PhaseStop_FirstMain => L.Get("PhaseStop_FirstMain");
        public static string PhaseStop_BeginCombat => L.Get("PhaseStop_BeginCombat");
        public static string PhaseStop_DeclareAttackers => L.Get("PhaseStop_DeclareAttackers");
        public static string PhaseStop_DeclareBlockers => L.Get("PhaseStop_DeclareBlockers");
        public static string PhaseStop_CombatDamage => L.Get("PhaseStop_CombatDamage");
        public static string PhaseStop_EndCombat => L.Get("PhaseStop_EndCombat");
        public static string PhaseStop_SecondMain => L.Get("PhaseStop_SecondMain");
        public static string PhaseStop_EndStep => L.Get("PhaseStop_EndStep");

        // Help entries for full control and phase stops
        public static string HelpPFullControl => L.Get("HelpPFullControl");
        public static string HelpNumberPhaseStops => L.Get("HelpNumberPhaseStops");
        public static string HelpSkipKeys => L.Get("HelpSkipKeys");

        // ===========================================
        // UI ROLE LABELS (for screen reader announcements)
        // ===========================================
        public static string RoleButton => L.Get("RoleButton");
        public static string RoleLink => L.Get("RoleLink");
        public static string RoleCheckbox => L.Get("RoleCheckbox");
        public static string RoleChecked => L.Get("RoleChecked");
        public static string RoleUnchecked => L.Get("RoleUnchecked");
        public static string RoleDropdown => L.Get("RoleDropdown");
        public static string RoleSlider => L.Get("RoleSlider");
        public static string RoleStepper => L.Get("RoleStepper");
        public static string RoleCarousel => L.Get("RoleCarousel");
        public static string RoleCard => L.Get("RoleCard");
        public static string RoleNavigation => L.Get("RoleNavigation");
        public static string RoleScrollbar => L.Get("RoleScrollbar");
        public static string RoleProgress => L.Get("RoleProgress");
        public static string RoleControl => L.Get("RoleControl");
        public static string RoleTab => L.Get("RoleTab");
        public static string HintUseLeftRightArrows => L.Get("HintUseLeftRightArrows");

        /// <summary>Combined checkbox state: "checkbox, checked" or "checkbox, unchecked"</summary>
        public static string RoleCheckboxState(bool isOn) =>
            $"{RoleCheckbox}, {(isOn ? RoleChecked : RoleUnchecked)}";

        /// <summary>Combined slider value: "slider, 50 percent, use left and right arrows"</summary>
        public static string RoleSliderValue(int percent) =>
            $"{RoleSlider}, {percent} {L.Get("RoleSliderPercent")}, {HintUseLeftRightArrows}";

        /// <summary>Stepper with hint: "stepper, use left and right arrows"</summary>
        public static string RoleStepperHint => $"{RoleStepper}, {HintUseLeftRightArrows}";

        /// <summary>Carousel with hint: "carousel, use left and right arrows"</summary>
        public static string RoleCarouselHint => $"{RoleCarousel}, {HintUseLeftRightArrows}";

        // ===========================================
        // CODEX (Learn to Play / Codex of the Multiverse)
        // ===========================================
        public static string ScreenCodex => L.Get("ScreenCodex");
        public static string CodexActivation(int topicCount) => L.Format("CodexActivation_Format", topicCount);
        public static string CodexContentOpened(int paragraphCount) => L.Format("CodexContentOpened_Format", paragraphCount);
        public static string CodexContentBlock(int current, int total) => L.Format("CodexContentBlock_Format", current, total);
        public static string CodexCreditsOpened => L.Get("CodexCreditsOpened");
        public static string CodexExpanded(string topicName) => L.Format("CodexExpanded_Format", topicName);
        public static string CodexCollapsed(string topicName) => L.Format("CodexCollapsed_Format", topicName);
        public static string CodexSection => L.Get("CodexSection");
        public static string CodexNoContent => L.Get("CodexNoContent");
        public static string CodexUnread => L.Get("CodexUnread");
        public static string CodexExampleCard(string cardName) => L.Format("CodexExampleCard_Format", cardName);
        public static string CodexLink(string label) => L.Format("CodexLink_Format", label);
        public static string CodexCreditsJumpHint(string buttonLabel) => L.Format("CodexCreditsJumpHint_Format", buttonLabel);

        // ===========================================
        // PROFILE SCREEN
        // ===========================================
        public static string ProfileActivation(string playerInfo, int itemCount) =>
            L.Format("ProfileActivation_Format", playerInfo, itemCount);
        public static string ProfilePlayer(string name, string title) =>
            L.Format("ProfilePlayer_Format", name, title);
        public static string ProfileAvatar(string name, string bio) =>
            L.Format("ProfileAvatar_Format", name, bio);
        public static string ProfileRankConstructed(string rank) =>
            L.Format("ProfileRankConstructed_Format", rank);
        public static string ProfileRankLimited(string rank) =>
            L.Format("ProfileRankLimited_Format", rank);
        public static string ProfileRankMythic(string rank, string placement) =>
            L.Format("ProfileRankMythic_Format", rank, placement);
        public static string ProfileMastery(string info) =>
            L.Format("ProfileMastery_Format", info);
        public static string ProfileMasteryDetail(string level, string xp, string reward) =>
            L.Format("ProfileMasteryDetail_Format", level, xp, reward);
        public static string ProfileCollection(string setName, int owned, int available, int percent)
        {
            string core = L.Format("ProfileCollection_Format", setName, owned, available, percent);
            return WithHint(core, "ProfileCollectionHint");
        }
        /// <summary>Profile collection line for a set already complete at one-of, so it tracks playsets.</summary>
        public static string ProfileCollectionPlayset(string setName, int owned, int available, int percent)
        {
            string core = L.Format("ProfileCollectionPlayset_Format", setName, owned, available, percent);
            return WithHint(core, "ProfileCollectionHint");
        }
        public static string ProfileSeason(string name) =>
            L.Format("ProfileSeason_Format", name);
        public static string ProfileCosmeticCurrent(string category, string current) =>
            L.Format("ProfileCosmeticCurrent_Format", category, current);
        public static string ProfileCosmeticNone => L.Get("ProfileCosmeticNone");
        public static string ProfileSubPanelOpened(string name, int count) =>
            L.Format("ProfileSubPanelOpened_Format", name, count);
        public static string ProfileSubPanelItem(string name, int index, int total)
        {
            if (!ShowPositionCounts) return name;
            return L.Format("ProfileSubPanelItem_Format", name, index, total);
        }
        public static string ProfileItemOwned => L.Get("ProfileItemOwned");
        public static string ProfileItemLocked => L.Get("ProfileItemLocked");
        public static string ProfileItemSelected => L.Get("ProfileItemSelected");
        public static string ProfileItemDefault => L.Get("ProfileItemDefault");
        public static string ProfileItemEquipped => L.Get("ProfileItemEquipped");
        public static string ProfileItemNotEquipped => L.Get("ProfileItemNotEquipped");
        public static string ProfileItemStore => L.Get("ProfileItemStore");

        /// <summary>A cosmetic selector could not be opened, so there is no panel to navigate.</summary>
        public static string CosmeticOpenFailed(string category) =>
            L.Format("CosmeticOpenFailed_Format", category);

        // Emote selection panel (deferred commit: toggles are batched, saved on exit)
        public static string ProfileEmoteSaveBlocked => L.Get("ProfileEmoteSaveBlocked");
        public static string ProfileEmoteChangesDiscarded => L.Get("ProfileEmoteChangesDiscarded");
        public static string ProfileEmoteAlwaysEquipped(string name) =>
            L.Format("ProfileEmoteAlwaysEquipped", name);
        public static string ProfileEmoteToggleFailed(string name) =>
            L.Format("ProfileEmoteToggleFailed", name);

        // ===========================================
        // FAVORITE STORES SCREEN (Profile → Favorite Stores tab)
        // ===========================================
        public static string ScreenFavoriteStores => L.Get("ScreenFavoriteStores");
        public static string FavoriteStoresActivation(int storeCount)
        {
            string core = storeCount == 0
                ? L.Get("FavoriteStoresActivation_None")
                : L.Plural(storeCount, "FavoriteStoresActivation");
            return WithHint(core, "FavoriteStoresActivationHint");
        }
        public static string FavoriteStoreEntry(string name, string address, bool premium, bool messagesOn)
        {
            string entry = string.IsNullOrEmpty(address) ? name : $"{name}, {address}";
            if (premium) entry += $", {L.Get("FavoriteStorePremium")}";
            string messages = messagesOn ? L.Get("FavoriteStoreMessagesOn") : L.Get("FavoriteStoreMessagesOff");
            return $"{entry}, {messages}";
        }
        public static string FavoriteStoreTurnMessages(bool turnOn) =>
            turnOn ? L.Get("FavoriteStoreTurnMessagesOn") : L.Get("FavoriteStoreTurnMessagesOff");
        public static string FavoriteStoreMessagesChanged(string storeName, bool nowOn) =>
            nowOn
                ? L.Format("FavoriteStoreMessagesNowOn_Format", storeName)
                : L.Format("FavoriteStoreMessagesNowOff_Format", storeName);
        public static string FavoriteStoreMessagesUnchanged => L.Get("FavoriteStoreMessagesUnchanged");
        public static string FavoriteStoreWebsite => $"{L.Get("FavoriteStoreWebsite")}, {OpensWebBrowser}";
        public static string FavoriteStoreMap => $"{L.Get("FavoriteStoreMap")}, {OpensWebBrowser}";
        public static string FavoriteStoresRefresh => L.Get("FavoriteStoresRefresh");
        public static string FavoriteStoresRefreshing => L.Get("FavoriteStoresRefreshing");
        public static string FavoriteStoresCount(int storeCount) =>
            storeCount == 0 ? L.Get("FavoriteStoresActivation_None") : L.Plural(storeCount, "FavoriteStoresCount");

        // ===========================================
        // MAILBOX (inbox: tabs → letters → letter)
        // ===========================================
        public static string ScreenMailbox => L.Get("ScreenMailbox");
        public static string MailboxTabLetters(string listName, int count) =>
            count == 0 ? L.Format("MailboxTabLetters_None", listName) : L.Plural(count, "MailboxTabLetters", listName);
        public static string TabNew => L.Get("TabHasNew");

        // Tab headers built on the game's shared TabSystem (inbox and profile tab strips).
        public static string TabHeaderRole(bool selected, bool hasNew)
        {
            string role = selected ? $"{RoleTab}, {Selected}" : RoleTab;
            return hasNew ? $"{role}, {L.Get("TabHasNew")}" : role;
        }

        // ===========================================
        // SET COLLECTION SCREEN
        // ===========================================
        public static string ScreenSetCollection => L.Get("ScreenSetCollection");
        public static string SetCollectionActivation(int setCount)
        {
            string core = L.Format("SetCollectionActivation_Format", setCount);
            return WithHint(core, "SetCollectionActivationHint");
        }

        // Filters level
        public static string SetCollectionFilterSort => L.Get("SetCollectionFilterSort");
        public static string SetCollectionFilterFormat => L.Get("SetCollectionFilterFormat");
        public static string SetCollectionFilterStandard => L.Get("SetCollectionFilterStandard");
        public static string SetCollectionFilterHistoric => L.Get("SetCollectionFilterHistoric");
        public static string SetCollectionFilterAlchemy => L.Get("SetCollectionFilterAlchemy");
        public static string SetCollectionFilterValue(string label, string value, int index, int total)
        {
            if (!ShowPositionCounts) return L.Format("SetCollectionFilterValue_Format", label, value);
            return L.Format("SetCollectionFilterValuePosition_Format", label, value, index, total);
        }
        /// <summary>Filter control announcement plus the resulting number of visible sets.</summary>
        public static string SetCollectionFilterApplied(string label, string value, int setCount) =>
            L.Format("SetCollectionFilterApplied_Format", label, value, setCount);
        public static string SetCollectionToggleOn => L.Get("SetCollectionToggleOn");
        public static string SetCollectionToggleOff => L.Get("SetCollectionToggleOff");
        public static string SetCollectionNoSetsMatch => L.Get("SetCollectionNoSetsMatch");

        // Sets level
        public static string SetCollectionSetHeadline(string name, int owned, int available, int percent, int index, int total)
        {
            if (!ShowPositionCounts) return L.Format("SetCollectionSetHeadline_Format", name, owned, available, percent);
            return L.Format("SetCollectionSetHeadlinePosition_Format", name, owned, available, percent, index, total);
        }
        /// <summary>
        /// Headline for a set the player already owns at least one of every card in. The game
        /// silently switches such sets to playset (4-of) tracking, so the numbers mean something
        /// different and have to say so.
        /// </summary>
        public static string SetCollectionSetHeadlinePlayset(string name, int owned, int available, int percent, int index, int total)
        {
            if (!ShowPositionCounts) return L.Format("SetCollectionSetHeadlinePlayset_Format", name, owned, available, percent);
            return L.Format("SetCollectionSetHeadlinePlaysetPosition_Format", name, owned, available, percent, index, total);
        }
        public static string SetCollectionMetric(string label, int owned, int available, int percent) =>
            L.Format("SetCollectionMetric_Format", label, owned, available, percent);
        public static string SetCollectionMetricPlayset(string label, int owned, int available, int percent) =>
            L.Format("SetCollectionMetricPlayset_Format", label, owned, available, percent);
        public static string SetCollectionReleaseDate(string date) =>
            L.Format("SetCollectionReleaseDate_Format", date);
        public static string SetCollectionSetTypes(string types) =>
            L.Format("SetCollectionSetTypes_Format", types);

        // Metric labels
        public static string SetCollectionMetricTotal => L.Get("SetCollectionMetricTotal");
        public static string SetCollectionMetricCommon => L.Get("SetCollectionMetricCommon");
        public static string SetCollectionMetricUncommon => L.Get("SetCollectionMetricUncommon");
        public static string SetCollectionMetricRare => L.Get("SetCollectionMetricRare");
        public static string SetCollectionMetricMythicRare => L.Get("SetCollectionMetricMythicRare");
        public static string SetCollectionMetricWhite => L.Get("SetCollectionMetricWhite");
        public static string SetCollectionMetricBlue => L.Get("SetCollectionMetricBlue");
        public static string SetCollectionMetricBlack => L.Get("SetCollectionMetricBlack");
        public static string SetCollectionMetricRed => L.Get("SetCollectionMetricRed");
        public static string SetCollectionMetricGreen => L.Get("SetCollectionMetricGreen");
        public static string SetCollectionMetricColorless => L.Get("SetCollectionMetricColorless");

        // Set type flags
        public static string SetCollectionTypeStandard => L.Get("SetCollectionTypeStandard");
        public static string SetCollectionTypeHistoric => L.Get("SetCollectionTypeHistoric");
        public static string SetCollectionTypeAlchemy => L.Get("SetCollectionTypeAlchemy");
        public static string SetCollectionTypeUniversesBeyond => L.Get("SetCollectionTypeUniversesBeyond");

        // Actions level
        public static string SetCollectionActionsOpened(string setName, int count) =>
            L.Format("SetCollectionActionsOpened_Format", setName, count);
        public static string SetCollectionActionDeckBuilder => L.Get("SetCollectionActionDeckBuilder");
        public static string SetCollectionActionBuyPacks => L.Get("SetCollectionActionBuyPacks");
        public static string SetCollectionActionFailed => L.Get("SetCollectionActionFailed");

        // ===========================================
        // DECK COSMETICS / CARD STYLES
        // ===========================================
        public static string ScreenDeckDetails => L.Get("ScreenDeckDetails");
        public static string ScreenCardViewer => L.Get("ScreenCardViewer");
        public static string CosmeticsAvatar => L.Get("CosmeticsAvatar");

        // --- The game's own words, read from its localization so they match what is on screen ---

        private static string Game(string locKey, string english) =>
            Services.UITextExtractor.ResolveLocKey(locKey) ?? english;

        public static string GameContinue => Game("MainNav/BoosterChamber/DismissCards", "Continue");
        public static string GameSkipToEnd => Game("MainNav/BoosterChamber/SkipToEnd", "Skip to End");
        public static string GameSkip => Game("DuelScene/EndMatch/PostMatchSurvey_Skip", "Skip");
        public static string GameClaim => Game("MainNav/Landing/Claim", "Claim");
        public static string GameMore => Game("MainNav/Shared/More", "More");
        public static string GameOK => Game("MainNav/Popups/Modal/ModalOptions_OK", "OK");
        public static string GameCancel => Game("MainNav/Shared/Cancel", "Cancel");
        public static string GameReset => Game("MainNav/Popups/CollectionFilterPopup/CollectionFilterPopup_Reset_Text", "Reset");
        public static string GameSettings => Game("DuelScene/EscapeMenu/Settings_Button_Text", "Settings");
        public static string GameAdvancedFilters => Game("MainNav/Popups/CollectionFilterPopup/CollectionFilterPopup_Title", "Advanced Filters");
        public static string GameNext => Game("Gatherings/Button/Next", "Next");
        public static string GamePrevious => Game("Gatherings/Button/Previous", "Previous");
        public static string GamePassword => Game("MainNav/Login/Password", "Password");
        public static string GamePack => Game("MainNav/EventRewards/Booster_Pack_Generic", "Pack");
        public static string GamePacks => Game("MainNav/NavBar/NavBar_Packs_Text", "Packs");
        public static string GamePet => Game("MainNav/EventRewards/Pet", "Companion");
        public static string GameMastery => Game("MainNav/BattlePass/Mastery", "Mastery");
        public static string GameCreature => Game("Enum/CardType/CardType_Creature", "Creature");
        public static string GameSparkRank => Game("Codex/WaysToPlay/Formats/Precons_SparkRank_Header", "Spark Rank");
        public static string GameChangePaymentMethod => Game("MainNav/Store/ChangePaymentMethod", "Change payment method");
        public static string GameRedeemCode => Game("MainNav/Store/Redeem_Code", "Redeem code");
        public static string GameDropRates => Game("MainNav/Settings/DropRates", "Drop rates");
        public static string GamePackProgress => Game("MainNav/PackProgressMeter/RewardTitle", "Golden Pack");
        /// <summary>The sentence the game writes into the bonus pack meter.</summary>
        public static string GamePacksRemaining(int remaining) =>
            Services.UITextExtractor.ResolveLocKey("MainNav/PackProgressMeter/CallToAction", ("remaining", remaining.ToString()));
        public static string GameDownload => Game("Boot/Bootscene_DownloadButton", "Download");
        public static string GameRetry => Game("Boot/BootScene_Button_Retry", "Retry");
        public static string GamePleaseWait => Game("Boot/BootScene_Loading", "Loading, please wait...");

        /// <summary>"XP" as the game writes it: its only text for it carries a number.</summary>
        public static string GameXP =>
            Services.UITextExtractor.ResolveLocKey("MainNav/EventRewards/XP", ("number1", ""))?.Trim() ?? "XP";

        public static string GameCardCount(int count) =>
            Services.UITextExtractor.ResolveLocKey(
                count == 1 ? "DuelScene/Browsers/Card_Text" : "DuelScene/Browsers/Cards_Text",
                ("numCards", count.ToString()))
            ?? (count == 1 ? "1 card" : $"{count} cards");

        /// <summary>Name of a CardRarity enum value (Land, Common, Uncommon, Rare, MythicRare).</summary>
        public static string GameRarity(string rarity)
        {
            if (rarity == "Land") return Game("Enum/TypeKind/TypeKind_Land", "Land");
            return Game("MainNav/General/Rarity/" + rarity, rarity == "MythicRare" ? "Mythic Rare" : rarity);
        }

        /// <summary>Name of a RankingClassType enum value, with its tier when it has one.</summary>
        public static string GameRank(string rankingClass, int tier = 0)
        {
            string name = Game("Rank/Rank_" + rankingClass, rankingClass);
            if (tier <= 0) return name;
            return Services.UITextExtractor.ResolveLocKey("Rank/Rank_Tier_Tooltip",
                       ("rankDisplayName", name), ("playerTier", tier.ToString()))
                   ?? $"{name} Tier {tier}";
        }

        /// <summary>Title of a Find Match queue type (Ranked, OpenPlay, Brawl) as on its tab.</summary>
        public static string GameQueueType(string queueType)
        {
            switch (queueType)
            {
                case "Ranked": return Game("PlayBlade/FindMatch/PlayBlade_FindMatch_Title_Ranked", "Ranked");
                case "OpenPlay": return Game("PlayBlade/FindMatch/PlayBlade_FindMatch_Title_UnRanked", "Play");
                case "Brawl": return Game("PlayBlade/FindMatch/PlayBlade_FindMatch_Title_Brawl", "Brawl");
                default: return queueType;
            }
        }

        // --- Words the game has no text for ---

        public static string Popup => L.Get("Popup");
        public static string PopupEntry(string title, int count) =>
            string.IsNullOrEmpty(title) ? $"{Popup}. {ItemCount(count)}." : $"{Popup}: {title}. {ItemCount(count)}.";
        public static string Survey => L.Get("Survey");
        public static string Unknown => L.Get("Unknown");
        public static string ClearSearch => L.Get("ClearSearch");
        public static string Volume => L.Get("Volume");
        public static string LargeCards => L.Get("LargeCards");
        public static string PageFirst => L.Get("PageFirst");
        public static string PageLast => L.Get("PageLast");
        public static string DeckCloned => L.Get("DeckCloned");
        public static string DeckRenaming(string name) => L.Format("DeckRenaming_Format", name);
        public static string DeckRenamed(string name) => L.Format("DeckRenamed_Format", name);
        public static string DeckFavoriteAdded => L.Get("DeckFavoriteAdded");
        public static string DeckFavoriteRemoved => L.Get("DeckFavoriteRemoved");
        public static string FolderDecks(string folder, int count) => $"{folder}, {L.Plural(count, "FolderDecks")}";
        public static string RewardDeckBox => L.Get("RewardDeckBox");
        public static string RewardVoucher => L.Get("RewardVoucher");
        public static string RewardEventToken => L.Get("RewardEventToken");
        public static string RewardEventTicket => L.Get("RewardEventTicket");
        public static string RewardMythicQualifier => L.Get("RewardMythicQualifier");
        public static string RewardPrizeWallToken => L.Get("RewardPrizeWallToken");
        public static string RewardCompleteSet => L.Get("RewardCompleteSet");

        /// <summary>"A", "A and B", "A, B and C".</summary>
        public static string ListAnd(IReadOnlyList<string> names)
        {
            if (names.Count == 1) return names[0];
            string others = string.Join(", ", names.Take(names.Count - 1));
            return L.Format("ListAnd_Format", others, names[names.Count - 1]);
        }
        public static string CosmeticsSleeve => L.Get("CosmeticsSleeve");
        public static string CosmeticsPet => L.Get("CosmeticsPet");
        public static string CosmeticsEmote => L.Get("CosmeticsEmote");
        public static string CosmeticsTitle => L.Get("CosmeticsTitle");
        public static string CosmeticsDefaultArt => L.Get("CosmeticsDefaultArt");
        public static string CosmeticsTile(string label, string current) =>
            L.Format("CosmeticsTileFormat", label, current);
        public static string CardStyleLine(string styleName) => L.Format("CardStyleLineFormat", styleName);
        public static string CardStylesExpanded => L.Get("CardStylesExpanded");
        public static string CardStylesCollapsed => L.Get("CardStylesCollapsed");
        public static string CardViewerCosmeticMode(string current) => L.Format("CardViewerCosmeticMode", current);
        public static string CardViewerCraftMode(int qty) => L.Format("CardViewerCraftMode", qty);
        public static string CardViewerReadOnly => L.Get("CardViewerReadOnly");
        public static string CardViewerStyleApplied(string style) => L.Format("CardViewerStyleApplied", style);
        public static string CardViewerNoAlternatives => L.Get("CardViewerNoAlternatives");
        public static string CardViewerStyleStatusOwned => L.Get("CardViewerStyleStatus_Owned");
        public static string CardViewerStyleStatusNotOwned => L.Get("CardViewerStyleStatus_NotOwned");
        public static string CardViewerStyleStatusActive => L.Get("CardViewerStyleStatus_Active");
        public static string CardViewerStyleSourceBattlePass => L.Get("CardViewerStyleSource_BattlePass");
        public static string CardViewerStyleSourceCode => L.Get("CardViewerStyleSource_Code");
        public static string CardViewerStyleSourceEvent => L.Get("CardViewerStyleSource_Event");
        public static string CardViewerStyleSourceSeasonReward => L.Get("CardViewerStyleSource_SeasonReward");
        public static string CardViewerPriceGems(string amount) => L.Format("CardViewerPriceGems", amount);
        public static string CardViewerPriceGold(string amount) => L.Format("CardViewerPriceGold", amount);
        public static string DeckDetailsRescanned => L.Get("DeckDetailsRescanned");
        public static string DeckDetailsClosed => L.Get("DeckDetailsClosed");
        public static string ShiftEnterNotApplicable => L.Get("ShiftEnterNotApplicable");

        // ===========================================
        // FRIEND ACTIONS
        // ===========================================
        public static string FriendActionChat => L.Get("FriendActionChat");
        public static string FriendActionChallenge => L.Get("FriendActionChallenge");
        public static string FriendActionUnfriend => L.Get("FriendActionUnfriend");
        public static string FriendActionBlock => L.Get("FriendActionBlock");
        public static string FriendActionAccept => L.Get("FriendActionAccept");
        public static string FriendActionDecline => L.Get("FriendActionDecline");
        public static string FriendActionRevoke => L.Get("FriendActionRevoke");
        public static string FriendActionUnblock => L.Get("FriendActionUnblock");
        public static string FriendActionAddFriend => L.Get("FriendActionAddFriend");
        public static string FriendActionOpenChallenge => L.Get("FriendActionOpenChallenge");

        // ===========================================
        // CHAT
        // ===========================================
        public static string ScreenChat => L.Get("ScreenChat");
        public static string ChatWith(string name) => L.Format("ChatWith_Format", name);
        public static string ChatMessageIncoming(string name, string message) => L.Format("ChatMessageIncoming_Format", name, message);
        public static string ChatMessageOutgoing(string message) => L.Format("ChatMessageOutgoing_Format", message);
        public static string ChatMessageSent => L.Get("ChatMessageSent");
        public static string ChatNextConversation => L.Get("ChatNextConversation");
        public static string ChatPreviousConversation => L.Get("ChatPreviousConversation");
        public static string ChatMessages(int count) => L.Format("ChatMessages_Format", count);
        public static string ChatInputField => L.Get("ChatInputField");
        public static string ChatSendButton => L.Get("ChatSendButton");
        public static string ChatClosed => L.Get("ChatClosed");
        public static string ChatNoConversation => L.Get("ChatNoConversation");
        public static string ChatUnavailable => L.Get("ChatUnavailable");
        public static string ReturnedToDuel => L.Get("ReturnedToDuel");

        // ===========================================
        // SOCIAL V2 (new social blade, Discord friends, Gatherings)
        // Hint keys used via WithHint: SocialBladeHint, SocialFolderHint, SocialStatusHint,
        // SocialChatHint, GatheringTabsHint, GatheringContentHint, GatheringCreateHint, GatheringJoinHint
        // ===========================================
        public static string SocialYourStatus(string name, string status) => L.Format("SocialYourStatus_Format", name, status);
        public static string SocialStatusSet(string status) => L.Format("SocialStatusSet_Format", status);
        public static string SocialBlocked => L.Get("SocialBlocked");
        public static string SocialUnreadMessages => L.Get("SocialUnreadMessages");
        public static string SocialClosed => L.Get("SocialClosed");
        public static string SocialUseActions => L.Get("SocialUseActions");
        public static string SocialToastClose => L.Get("SocialToastClose");
        public static string SocialDiscordReward(string reward) => L.Format("SocialDiscordReward_Format", reward);
        // TEMPORARY: the game ships this key untranslated (see TemporaryLocFixes in UITextExtractor.Localization.cs).
        public static string TempFixCreateChallenge => L.Get("TempFix_CreateChallenge");
        public static string SocialGatheringChat => L.Get("SocialGatheringChat");
        public static string SocialNewMessage(string line) => L.Format("SocialNewMessage_Format", line);
        public static string ScreenGathering(string name) => L.Format("ScreenGathering_Format", name);
        public static string GatheringClose => L.Get("GatheringClose");
        public static string GatheringIcon(int number) => L.Format("GatheringIcon_Format", number);
        public static string GatheringRecentInvitees => L.Get("GatheringRecentInvitees");
    }
}
