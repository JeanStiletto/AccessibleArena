namespace AccessibleArena.Core.Constants
{
    /// <summary>
    /// Constants for game type names used in reflection lookups and type detection.
    /// Organized by category. Only includes names referenced in 2+ locations.
    /// </summary>
    public static class GameTypeNames
    {
        // --- CDC / Card View Types ---
        public const string DuelSceneCDC = "DuelScene_CDC";
        public const string MetaCDC = "Meta_CDC";
        public const string MetaCardView = "MetaCardView";
        public const string PagesMetaCardView = "PagesMetaCardView";
        public const string ListMetaCardViewExpanding = "ListMetaCardView_Expanding";
        public const string BoosterMetaCardView = "BoosterMetaCardView";
        public const string DraftPackCardView = "DraftPackCardView";
        public const string CardView = "CardView";
        public const string DuelCardView = "DuelCardView";
        public const string RewardDisplayCard = "RewardDisplayCard";
        public const string CardRolloverZoomHandler = "CardRolloverZoomHandler";
        public const string StaticColumnMetaCardHolder = "StaticColumnMetaCardHolder";
        public const string CommanderSlotCardHolder = "CommanderSlotCardHolder";
        public const string ListCommanderHolder = "ListCommanderHolder";

        // --- UI Component Types ---
        public const string CustomButton = "CustomButton";
        public const string CustomButtonWithTooltip = "CustomButtonWithTooltip";
        public const string CustomToggle = "CustomToggle";
        public const string SystemMessageButtonView = "SystemMessageButtonView";
        public const string CustomTMPDropdown = "cTMP_Dropdown";
        public const string OpenUrlBehaviour = "OpenUrlBehaviour";

        // --- Booster Chamber Types ---
        public const string BoosterOpenToScrollListController = "BoosterOpenToScrollListController";
        public const string BoosterCardHolder = "BoosterCardHolder";
        public const string SealedBoosterOpenAnimation = "SealedBoosterOpenAnimation";

        // --- Card Holder Types ---
        public const string CardPoolHolder = "CardPoolHolder";
        public const string ScrollCardPoolHolder = "ScrollCardPoolHolder";
        public const string CardBrowserCardHolder = "CardBrowserCardHolder";
        public const string ListMetaCardHolder = "ListMetaCardHolder";
        public const string SideboardListCardHolder = "SideboardListCardHolder";
        public const string DeckListView = "DeckListView";
        public const string DeckSideboardTitlePanel = "DeckSideboardTitlePanel";

        // --- Content Controllers ---
        public const string HomePageContentController = "HomePageContentController";
        public const string EventPageContentController = "EventPageContentController";
        public const string FactionalizedEventTemplate = "FactionalizedEventTemplate";
        public const string MainButtonComponent = "MainButtonComponent";
        public const string ObjectiveTrackComponent = "ObjectiveTrackComponent";
        public const string PacketSelectContentController = "PacketSelectContentController";
        public const string CampaignGraphContentController = "CampaignGraphContentController";
        public const string LearnToPlayControllerV2 = "LearnToPlayControllerV2";
        public const string DeckManagerController = "DeckManagerController";
        public const string DraftContentController = "DraftContentController";
        public const string DraftDeckView = "DraftDeckView";
        public const string DraftPackHolder = "DraftPackHolder";
        public const string TableDraftQueueContentController = "TableDraftQueueContentController";
        public const string ProgressionTracksContentController = "ProgressionTracksContentController";
        public const string ContentControllerStoreCarousel = "ContentController_StoreCarousel";
        public const string WrapperDeckBuilder = "WrapperDeckBuilder";
        public const string BoosterChamberController = "BoosterChamberController";
        public const string AchievementsContentController = "AchievementsContentController";
        public const string MasteryContentController = "MasteryContentController";
        public const string PackOpeningController = "PackOpeningController";
        public const string ConstructedDeckSelectController = "ConstructedDeckSelectController";
        public const string SealedBoosterOpenController = "SealedBoosterOpenController";

        // --- Color Challenge Types ---
        public const string CampaignGraphTrackModule = "CampaignGraphTrackModule";
        public const string CampaignGraphObjectiveBubble = "CampaignGraphObjectiveBubble";

        // --- Panel / Blade Types ---
        public const string PlayBladeController = "PlayBladeController";
        public const string DeckSelectBlade = "DeckSelectBlade";
        public const string NavContentController = "NavContentController";
        public const string SettingsMenu = "SettingsMenu";
        public const string SocialUI = "SocialUI";
        public const string NavBarController = "NavBarController";
        public const string DeckMainTitlePanel = "DeckMainTitlePanel";

        // --- Sideboard Types ---
        public const string SideboardInterface = "SideboardInterface";
        public const string SideboardNavBar = "SideboardNavBar";
        public const string DeckBuilderWidget = "DeckBuilderWidget";

        // --- Spinner Types (counter distribution) ---
        public const string SpinnerAnimated = "SpinnerAnimated";
        public const string SpinnerGroup = "SpinnerGroup";

        // --- Game / Duel Types ---
        public const string GameManager = "GameManager";
        public const string MatchManager = "MatchManager";
        public const string MatchTimer = "MatchTimer";
        public const string LowTimeWarning = "LowTimeWarning";

        // --- Social Types ---
        public const string FriendTile = "FriendTile";
        public const string InviteOutgoingTile = "InviteOutgoingTile";
        public const string InviteIncomingTile = "InviteIncomingTile";
        public const string BlockTile = "BlockTile";
        public const string IncomingChallengeRequestTile = "IncomingChallengeRequestTile";
        public const string CurrentChallengeTile = "CurrentChallengeTile";
        // Since the Nov 2026 update, invite popups share InviteWindowPopupBase (ChallengeInviteWindowPopup and
        // others derive from it); the read-only "invited" entry was renamed from
        // ChallengeInviteWindowEntityInvited to InviteWindowEntityInvited.
        public const string InviteWindowPopupBase = "InviteWindowPopupBase";
        public const string GatheringInvitePopup = "GatheringInvitePopup";
        public const string SocialV2FriendInvitePanel = "SocialV2FriendInvitePanel";
        public const string ChallengeInviteWindowEntityPlayer = "ChallengeInviteWindowEntityPlayer";
        public const string InviteWindowEntityInvited = "InviteWindowEntityInvited";
        public const string FriendsWidget = "FriendsWidget";
        public const string ChatWindow = "ChatWindow";
        public const string ChatManager = "ChatManager";
        public const string SocialMessagesView = "SocialMessagesView";
        public const string MessageTile = "MessageTile";
        public const string Conversation = "Conversation";
        public const string SocialMessage = "SocialMessage";

        // --- Profile Types ---
        public const string ProfileContentController = "ProfileContentController";
        public const string ProfileDetailsPanel = "ProfileDetailsPanel";
        public const string RankDisplay = "RankDisplay";
        public const string AvatarSelectPanel = "AvatarSelectPanel";
        public const string EmoteSelectionScreenView = "EmoteSelectionScreenView";
        public const string ObjectiveBubble = "ObjectiveBubble";
        public const string SetBadge = "SetBadge";
        public const string SetCollectionScreenView = "SetCollectionScreenView";
        public const string SetCollectionControllerLogic = "SetCollectionControllerLogic";
        public const string MetricMeter = "MetricMeter";

        // --- Fully-Qualified Type Names (for FindType lookups) ---
        public const string NavContentControllerFQ = "Wotc.Mtga.Wrapper.NavContentController";
        public const string TableDraftQueueContentControllerFQ = "Wotc.Mtga.Wrapper.Draft.TableDraftQueueContentController";
        public const string SettingsMenuFQ = "Wotc.Mtga.Wrapper.SettingsMenu";
        public const string BladeContentViewFQ = "Wizards.Mtga.PlayBlade.BladeContentView";
        public const string BladeContentView = "BladeContentView";
        public const string PlayBladeV3FQ = "Wizards.Mtga.PlayBlade.PlayBladeV3";
        public const string PlayBladeV3 = "PlayBladeV3";
        public const string EventBladeContentViewFQ = "Wizards.Mtga.PlayBlade.EventBladeContentView";
        public const string EventBladeContentView = "EventBladeContentView";
        public const string ContentControllerPlayerInboxFQ = "Wotc.Mtga.Wrapper.Mailbox.ContentControllerPlayerInbox";
        public const string PlayerInboxContentViewFQ = "Wotc.Mtga.Wrapper.Mailbox.PlayerInboxContentView";
        public const string DraftContentControllerFQ = "Wotc.Mtga.Wrapper.Draft.DraftContentController";
        public const string DraftDeckViewFQ = "Wotc.Mtga.Wrapper.Draft.DraftDeckView";
        public const string DraftDeckManagerFQ = "Wotc.Mtga.Wrapper.Draft.DraftDeckManager";
        public const string DraftPackHolderFQ = "Wotc.Mtga.Wrapper.Draft.DraftPackHolder";
        public const string BotDraftPodFQ = "Wotc.Mtga.Wrapper.Draft.BotDraftPod";
        public const string HumanDraftPodFQ = "Wotc.Mtga.Wrapper.Draft.HumanDraftPod";
        public const string IDraftPodFQ = "Wotc.Mtga.Wrapper.Draft.IDraftPod";
        // Event page component manager: single broadcast point for in-place event page state
        // changes (SetProgressBarState / UpdateComponents). No panel event fires for these.
        public const string EventComponentManagerFQ = "EventPage.Components.EventComponentManager";
        public const string UXEventQueueFQ = "Wotc.Mtga.DuelScene.UXEvents.UXEventQueue";
        public const string UXEventFQ = "Wotc.Mtga.DuelScene.UXEvents.UXEvent";
    }
}
