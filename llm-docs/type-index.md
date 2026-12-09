# Game Type Index

Maps commonly-referenced game types to their full namespace and DLL location.
Used by `tools/decompile.ps1` and `tools/decompile-all.ps1`.

**DLL abbreviations:**
- `Core` = `Core.dll`
- `Asm` = `Assembly-CSharp.dll`
- `Gre` = `Wizards.MDN.GreProtobuf.dll`
- `Shared` = `SharedClientCore.dll`
- `Models` = `Wizards.Arena.Models.dll`
- `Enums` = `Wizards.Arena.Enums.dll`

Any other value in the DLL column is taken as a literal assembly name from the
managed directory (with or without the `.dll` suffix).

**DLL location:** `C:\Program Files\Wizards of the Coast\MTGA\MTGA_Data\Managed\`

## Store Types

| Short Name | Full Namespace | DLL |
|---|---|---|
| DraftContentController | Wotc.Mtga.Wrapper.Draft.DraftContentController | Core |
| DraftTimer | Wotc.Mtga.Wrapper.Draft.DraftTimer | Core |
| IDraftPod | Wotc.Mtga.Wrapper.Draft.IDraftPod | Core |
| HumanDraftPod | Wotc.Mtga.Wrapper.Draft.HumanDraftPod | Core |
| DraftModes | Wotc.Mtga.Wrapper.Draft.DraftModes | Core |
| TableDraftQueueContentController | Wotc.Mtga.Wrapper.Draft.TableDraftQueueContentController | Core |
| TableDraftQueueView | Wotc.Mtga.Wrapper.Draft.TableDraftQueueView | Core |
| TableDraftQueueFunctions | Wotc.Mtga.Wrapper.Draft.TableDraftQueueFunctions | Core |
| TableDraftSeatView | Wotc.Mtga.Wrapper.Draft.TableDraftSeatView | Core |
| TextChronometer | TextChronometer | Core |
| PodQueueNotification | Wizards.Unification.Models.Draft.PodQueueNotification | Wizards.Arena.Models |
| DraftNotification | Wizards.Unification.Models.Draft.DraftNotification | Wizards.Arena.Models |
| EDraftNotificationType | Wizards.Unification.Models.Draft.EDraftNotificationType | Wizards.Arena.Models |
| ContentController_StoreCarousel | ContentController_StoreCarousel | Core |
| StoreItemBase | StoreItemBase | Core |
| StoreConfirmationModal | StoreConfirmationModal | Core |
| StoreItemDisplay | StoreItemDisplay | Core |
| StoreDisplayPreconDeck | Core.Meta.MainNavigation.Store.StoreDisplayPreconDeck | Core |
| StoreDisplayCardViewBundle | StoreDisplayCardViewBundle | Core |
| StoreSetFilterToggles | Core.Meta.MainNavigation.Store.StoreSetFilterToggles | Core |
| StoreSetFilterModel | Core.Meta.MainNavigation.Store.Data.StoreSetFilterModel | Core |
| StoreSetFilterToggle | Core.Meta.MainNavigation.Store.StoreSetFilterToggle | Core |
| StoreSetFilterDropdown | StoreSetFilterDropdown | Core |
| StoreSetFilterDropdownItem | StoreSetFilterDropdownItem | Core |
| StoreSetUtils | Core.Meta.MainNavigation.Store.Utils.StoreSetUtils | Core |
| CardDataForTile | Wizards.MDN.Store.CardDataForTile | Core |
| StoreSection | Wizards.Unification.Models.StoreSection | Models |

## Card Data & Display Types

| Short Name | Full Namespace | DLL |
|---|---|---|
| CardData | GreClient.CardData.CardData | Shared |
| CardPrintingData | GreClient.CardData.CardPrintingData | Shared |
| AbilityPrintingData | GreClient.CardData.AbilityPrintingData | Shared |
| AbilityPrintingRecord | (removed in 2026 Unity 6 update; only AbilityPrintingRecordConverter/SqlHelper remain, see AbilityPrintingData) | Shared |
| DynamicAbilityPrintingData | GreClient.CardData.DynamicAbilityPrintingData | Shared |
| AbilityTextProvider | Wotc.Mtga.Cards.Database.AbilityTextProvider | Shared |
| IAbilityTextProvider | Wotc.Mtga.Cards.Database.IAbilityTextProvider | Shared |
| CardTitleProvider | Wotc.Mtga.Cards.Database.CardTitleProvider | Shared |
| ICardTitleProvider | Wotc.Mtga.Cards.Database.ICardTitleProvider | Shared |
| CardNameTextProvider | (removed in 2026 Unity 6 update; use CardTitleProvider) | Shared |
| DynamicAbilityDataProvider | Wotc.Mtga.Cards.Database.DynamicAbilityDataProvider | Shared |
| CardDatabase | Wotc.Mtga.Cards.Database.CardDatabase | Shared |
| MtgCardInstance | (runtime only, not easily decompiled) | Core |
| DuelScene_CDC | DuelScene_CDC | Core |
| BASE_CDC | BASE_CDC | Core |
| CDCPart_Highlights | CDCPart_Highlights | Core |
| HighlightType (enum) | HighlightType | Core |
| MetaCardView | MetaCardView | Core |
| PagesMetaCardView | PagesMetaCardView | Core |
| BoosterMetaCardView | BoosterMetaCardView | Core |
| DraftPackCardView | DraftPackCardView | Core |
| CardView | (removed in 2026 Unity 6 update; CardView is now a namespace, see ICardView) | Core |
| DuelCardView | (removed in 2026 Unity 6 update) | Core |
| RewardDisplayCard | RewardDisplayCard | Core |
| CardRolloverZoomHandler | CardRolloverZoomHandler | Core |
| StaticColumnMetaCardHolder | StaticColumnMetaCardHolder | Core |
| StaticColumnMetaCardView | StaticColumnMetaCardView | Core |
| CDCViewMetadata | Wotc.Mtga.CardParts.CDCViewMetadata | Core |
| CardHolderType | CardHolderType | Shared |

## Card Holders & Browsers

| Short Name | Full Namespace | DLL |
|---|---|---|
| CardPoolHolder | CardPoolHolder | Core |
| ScrollCardPoolHolder | ScrollCardPoolHolder | Core |
| CardBrowserCardHolder | CardBrowserCardHolder | Core |
| ListMetaCardHolder | (removed in 2026 Unity 6 update; see ListMetaCardHolder_Expanding, MetaCardHolder) | Core |
| UniversalBattlefieldStack | UniversalBattlefieldStack | Core |
| UniversalBattlefieldCardHolder | Wotc.Mtga.DuelScene.Universal.UniversalBattlefieldCardHolder | Core |
| UniversalBattlefieldLayout | Wotc.Mtga.DuelScene.Universal.UniversalBattlefieldLayout | Core |
| UniversalBattlefieldRegion | Wotc.Mtga.DuelScene.Universal.UniversalBattlefieldRegion | Core |
| CardBrowserBase | Wotc.Mtga.DuelScene.Browsers.CardBrowserBase | Core |
| SelectCardsBrowser | Wotc.Mtga.DuelScene.Browsers.SelectCardsBrowser | Core |
| SelectCardsWorkflow\<T\> | SelectCardsWorkflow | Core |
| PayCostWorkflow | Wotc.Mtga.DuelScene.Interactions.PayCostWorkflow | Core |
| SelectionWorkflow | Wotc.Mtga.DuelScene.Interactions.SelectN.SelectionWorkflow | Core |
| CastingTimeOptionTranslator | Wotc.Mtga.DuelScene.Interactions.CastingTimeOption.CastingTimeOptionTranslator | Core |

## UI Components

| Short Name | Full Namespace | DLL |
|---|---|---|
| CustomButton | CustomButton | Core |
| CustomButtonWithTooltip | CustomButtonWithTooltip | Core |
| CustomToggle | CustomToggle | Core |
| AutoLandsToggle | AutoLandsToggle | Core |
| BasicLandSuggester | BasicLandSuggester | Core |
| SystemMessageButtonView | SystemMessageButtonView | Core |
| cTMP_Dropdown | cTMP.cTMP_Dropdown | Core |
| TooltipTrigger | TooltipTrigger | Core |
| MainButton | MainButton | Core |
| Spinner_OptionSelector | Spinner_OptionSelector | Core |

## Input (game-side, Unity 6 Input System since 2026-08)

| Short Name | Full Namespace | DLL |
|---|---|---|
| KeyboardManager | MTGA.KeyboardManager.KeyboardManager | Core |
| NewInputHandler | Core.Code.Input.NewInputHandler | Core |
| ActionSystem | Core.Code.Input.ActionSystem | Core |
| ActionSystemFactory | Core.Code.Input.ActionSystemFactory | Core |
| CustomInputModule | Wotc.Mtga.CustomInput.CustomInputModule | Core |
| CustomUIInputModule | Wotc.Mtga.CustomInput.CustomUIInputModule | Core |
| MTGAInput | Core.Code.Input.Generated.MTGAInput | Core |
| OldInputHandler | (removed in 2026 Unity 6 update; NewInputHandler is unconditional) | Core |

## Navigation & Controllers

| Short Name | Full Namespace | DLL |
|---|---|---|
| NavContentController | NavContentController | Core |
| NavBarController | NavBarController | Core |
| HomePageContentController | HomePageContentController | Core |
| EventPageContentController | EventPageContentController | Core |
| FactionalizedEventTemplate | Core.Meta.MainNavigation.EventPageV2.FactionalizedEventTemplate | Core |
| PacketSelectContentController | PacketSelectContentController | Core |
| CampaignGraphContentController | CampaignGraphContentController | Core |
| LearnToPlayControllerV2 | LearnToPlayControllerV2 | Core |
| DeckManagerController | DeckManagerController | Core |
| PlayBladeController | PlayBladeController | Core |
| PlayBladeV3 | Wizards.Mtga.PlayBlade.PlayBladeV3 | Core |
| DeckSelectBlade | DeckSelectBlade | Core |
| SettingsMenu | SettingsMenu | Core |
| GameManager | GameManager | Core |
| MatchManager | MatchManager | Core |
| MatchTimer | MatchTimer | Core |
| LowTimeWarning | LowTimeWarning | Core |
| PlayerTimeoutDisplay | PlayerTimeoutDisplay | Core |
| TimeoutNotificationDisplay | TimeoutNotificationDisplay | Core |
| MtgTimer | GreClient.Rules.MtgTimer | Shared |
| TimeoutNotification | GreClient.Rules.TimeoutNotification | Shared |
| TimeoutNotificationHandler | Wotc.Mtga.DuelScene.TimeoutNotificationHandler | Core |
| TimerUpdate | GreClient.Rules.TimerUpdate | Shared |
| ClientUpdateBase | GreClient.Rules.ClientUpdateBase | Shared |
| TimerType (enum) | Wotc.Mtgo.Gre.External.Messaging.TimerType | Gre |
| TimerBehavior (enum) | Wotc.Mtgo.Gre.External.Messaging.TimerBehavior | Gre |
| MatchWinCondition (enum) | Wotc.Mtgo.Gre.External.Messaging.MatchWinCondition | Gre |
| WrapperController | WrapperController | Core |

## Play Blade & Events

| Short Name | Full Namespace | DLL |
|---|---|---|
| BladeContentView | Wizards.Mtga.PlayBlade.BladeContentView | Core |
| EventBladeContentView | Wizards.Mtga.PlayBlade.EventBladeContentView | Core |
| LastPlayedBladeContentView | LastPlayedBladeContentView | Core |

## Event Page

One page for every event; the widget set is data-driven from `EventComponentData`.
See `docs/investigations/unsupported-events.md`.

| Short Name | Full Namespace | DLL |
|---|---|---|
| EventPageContentController | EventPage.EventPageContentController | Core |
| EventPageScaffolding | EventPage.EventPageScaffolding | Core |
| EventPageComponentFactory | EventPage.Components.EventPageComponentFactory | Core |
| EventComponentManager | EventPage.Components.EventComponentManager | Core |
| EventPageRewardsController | EventPage.EventPageRewardsController | Core |
| EventPageStates | EventPage.Components.EventPageStates | Core |
| MainButtonComponent | EventPage.Components.MainButtonComponent | Core |
| MainButtonComponentController | EventPage.Components.MainButtonComponentController | Core |
| CashTournamentComponent | EventPage.Components.CashTournamentComponent | Core |
| PrizeWallComponent | EventPage.Components.PrizeWallComponent | Core |
| PrizeWallComponentController | EventPage.Components.PrizeWallComponentController | Core |
| TimerComponent | EventPage.Components.TimerComponent | Core |
| TimerComponentController | EventPage.Components.TimerComponentController | Core |
| ObjectiveTrackComponent | EventPage.Components.ObjectiveTrackComponent | Core |
| LossDetailsComponent | EventPage.Components.LossDetailsComponent | Core |
| SelectedDeckComponent | EventPage.Components.SelectedDeckComponent | Core |
| TournamentController | Core.Meta.MainNavigation.Tournaments.TournamentController | Core |
| PlayerEventModule | Wizards.Mtga.FrontDoorModels.PlayerEventModule | Shared |
| MDNEFormatType | Wizards.Mtga.FrontDoorModels.MDNEFormatType | Shared |
| EventTag | Wizards.Arena.Enums.Event.EventTag | Enums |

## Draft (pick screen & pods)

| Short Name | Full Namespace | DLL |
|---|---|---|
| DraftModes | Wotc.Mtga.Wrapper.Draft.DraftModes | Core |
| DraftState | Wotc.Mtga.Wrapper.Draft.DraftState | Core |
| DraftPackHolder | Wotc.Mtga.Wrapper.Draft.DraftPackHolder | Core |
| DraftDeckView | Wotc.Mtga.Wrapper.Draft.DraftDeckView | Core |
| BotDraftPod | Wotc.Mtga.Wrapper.Draft.BotDraftPod | Core |
| DynamicDraftStateVisualData | Wotc.Mtga.Wrapper.Draft.DynamicDraftStateVisualData | Core |
| StaticDraftStateVisualData | Wotc.Mtga.Wrapper.Draft.StaticDraftStateVisualData | Core |
| PickInfo | Wizards.Unification.Models.Draft.PickInfo | Models |
| TableInfo | Wizards.Unification.Models.Draft.TableInfo | Models |

## Deck Builder

| Short Name | Full Namespace | DLL |
|---|---|---|
| DeckBuilderModelProvider | Core.Code.Decks.DeckBuilderModelProvider | Core |
| DeckBuilderActionsHandler | Core.Code.Decks.DeckBuilderActionsHandler | Core |
| DeckMainTitlePanel | DeckMainTitlePanel | Core |
| DeckCostsDetails | DeckCostsDetails | Core |
| DeckTypesDetails | DeckTypesDetails | Core |

## Social / Friends

| Short Name | Full Namespace | DLL |
|---|---|---|
| SocialUI | SocialUI | Core |
| FriendsWidget | FriendsWidget | Core |
| SocialEntityListHeader | SocialEntityListHeader | Core |
| FriendTile | FriendTile | Core |
| InviteOutgoingTile | InviteOutgoingTile | Core |
| InviteIncomingTile | InviteIncomingTile | Core |
| BlockTile | BlockTile | Core |
| ChatWindow | ChatWindow | Core |
| ChatManager | MTGA.Social.ChatManager | Core |
| SocialMessagesView | SocialMessagesView | Core |
| MessageTile | MessageTile | Core |
| Conversation | MTGA.Social.Conversation | Core |
| SocialMessage | MTGA.Social.SocialMessage | Core |
| SocialEntity | MTGA.Social.SocialEntity | Core |
| ISocialManager | MTGA.Social.ISocialManager | Core |
| Direction | MTGA.Social.Direction | Core |
| MessageType | MTGA.Social.MessageType | Core |
| MessageSeen | MTGA.Social.MessageSeen | Core |
| PresenceStatus | MTGA.Social.PresenceStatus | Core |

## Challenge / Private Game

| Short Name | Full Namespace | DLL |
|---|---|---|
| UnifiedChallengeDisplay | UnifiedChallengeDisplay | Core |
| ChallengePlayerDisplay | Wizards.Mtga.PrivateGame.ChallengePlayerDisplay | Core |
| UnifiedChallengeBladeWidget | UnifiedChallengeBladeWidget | Core |
| ChallengeInviteWindowPopup | Wizards.Mtga.UnifiedChallenges.ChallengeInviteWindowPopup | Core |
| ChallengeInviteWindowEntityPlayer | Core.Meta.MainNavigation.PopoutMenu.Challenges.ChallengeInviteWindowEntityPlayer | Core |
| InviteWindowEntityInvited | Core.Meta.MainNavigation.PopoutMenu.Challenges.InviteWindowEntityInvited | Core |
| InviteWindowPlayer | Core.Meta.MainNavigation.PopoutMenu.Challenges.InviteWindowPlayer | Core |
| InviteWindowPlayerData | Core.Meta.MainNavigation.PopoutMenu.Challenges.InviteWindowPlayerData | Core |

## Social V2 Blade, Gatherings, Discord (shipped 2026-11, behind server toggles)

Gated by feature toggles: `SocialBladeV2Status` (new blade replaces SocialUI; PAPA.LoadWrapperRoutine picks one), `SocialGatheringStatus` (Gatherings tab). Discord needs a DiscordAppId from the front door. The Gathering page prefabs (home page, create wizard, invite popup, members list) were not in the downloaded bundles as of 2026-11-14; only SocialBladePrefab, SocialChatWindowPrefab and SocialV2FriendInvitePanelPrefab ship. See docs/SOCIAL_V2.md.

| Short Name | Full Namespace | DLL |
|---|---|---|
| GatheringInvitePopup | Core.Meta.MainNavigation.PopoutMenu.Invites.GatheringInvitePopup | Core |
| InviteWindowPopupBase | Core.Meta.MainNavigation.PopoutMenu.Invites.InviteWindowPopupBase | Core |
| ChatController | Core.Meta.MainNavigation.SocialV2.ChatController | Core |
| CreateCacheGathering | Core.Meta.MainNavigation.SocialV2.CreateCacheGathering | Core |
| ExternalChatFriendType | Core.Meta.MainNavigation.SocialV2.ExternalChatFriendType | Core |
| Gathering | Core.Meta.MainNavigation.SocialV2.Gathering | Core |
| GatheringAccess | Core.Meta.MainNavigation.SocialV2.GatheringAccess | Core |
| GatheringField | Core.Meta.MainNavigation.SocialV2.GatheringField | Core |
| GatheringFocus | Core.Meta.MainNavigation.SocialV2.GatheringFocus | Core |
| GatheringManager | Core.Meta.MainNavigation.SocialV2.GatheringManager | Core |
| GatheringPlayer | Core.Meta.MainNavigation.SocialV2.GatheringPlayer | Core |
| GatheringPlayerPresence | Core.Meta.MainNavigation.SocialV2.GatheringPlayerPresence | Core |
| GatheringPrivilegeLevel | Core.Meta.MainNavigation.SocialV2.GatheringPrivilegeLevel | Core |
| ChatMessage | Core.Meta.MainNavigation.SocialV2.Models.ChatMessage | Core |
| SocialNotificationController | Core.Meta.MainNavigation.SocialV2.SocialNotificationController | Core |
| GatheringIcon | GatheringIcon | Core |
| GatheringInviteCodePanel | GatheringInviteCodePanel | Core |
| AvatarThumbnailSpriteProvider | Wizards.Mtga.Social.AvatarThumbnailSpriteProvider | Core |
| CustomListPrefab | Wizards.Mtga.Social.CustomListPrefab | Core |
| ESocialMessageInteractionType | Wizards.Mtga.Social.ESocialMessageInteractionType | Core |
| ISocialUserCustomListItem | Wizards.Mtga.Social.ISocialUserCustomListItem | Core |
| ISocialUserListItem | Wizards.Mtga.Social.ISocialUserListItem | Core |
| ISocialUserState | Wizards.Mtga.Social.ISocialUserState | Core |
| LocalPlayerStatusDisplay | Wizards.Mtga.Social.LocalPlayerStatusDisplay | Core |
| SocialClickBacker | Wizards.Mtga.Social.SocialClickBacker | Core |
| SocialGatheringMembersList | Wizards.Mtga.Social.SocialGatheringMembersList | Core |
| SocialModeValidity | MTGA.Social.SocialModeValidity | Core |
| SocialReportPlayer | Wizards.Mtga.Social.SocialReportPlayer | Core |
| SocialUser | Wizards.Mtga.Social.SocialUser | Core |
| SocialUserChatInput | Wizards.Mtga.Social.SocialUserChatInput | Core |
| SocialUserChatMessage | Wizards.Mtga.Social.SocialUserChatMessage | Core |
| SocialUserChatWindow | Wizards.Mtga.Social.SocialUserChatWindow | Core |
| SocialUserFolder | Wizards.Mtga.Social.SocialUserFolder | Core |
| SocialUserFolderInfo | Wizards.Mtga.Social.SocialUserFolderInfo | Core |
| SocialUserFolderType | Wizards.Mtga.Social.SocialUserFolderType | Core |
| SocialUserFriendsList | Wizards.Mtga.Social.SocialUserFriendsList | Core |
| SocialUserInfoPanel | Wizards.Mtga.Social.SocialUserInfoPanel | Core |
| SocialUserList | Wizards.Mtga.Social.SocialUserList | Core |
| SocialUserMessage | Wizards.Mtga.Social.SocialUserMessage | Core |
| SocialUserNotification | Wizards.Mtga.Social.SocialUserNotification | Core |
| SocialUserNotificationViewController | Wizards.Mtga.Social.SocialUserNotificationViewController | Core |
| SocialUserPart_Avatar | Wizards.Mtga.Social.SocialUserPart_Avatar | Core |
| SocialUserPart_Text | Wizards.Mtga.Social.SocialUserPart_Text | Core |
| SocialUserPart_VisualState | Wizards.Mtga.Social.SocialUserPart_VisualState | Core |
| SocialUserState | Wizards.Mtga.Social.SocialUserState | Core |
| SocialUserUtils | Wizards.Mtga.Social.SocialUserUtils | Core |
| SocialUser_ButtonListItem | Wizards.Mtga.Social.SocialUser_ButtonListItem | Core |
| SocialUser_ChallengeData | Wizards.Mtga.Social.SocialUser_ChallengeData | Core |
| SocialUser_ChallengeMessage | Wizards.Mtga.Social.SocialUser_ChallengeMessage | Core |
| SocialUser_GatheringMember | Wizards.Mtga.Social.SocialUser_GatheringMember | Core |
| SocialUser_StaticListItem | Wizards.Mtga.Social.SocialUser_StaticListItem | Core |
| eSocialUserInspectInteractionType | Wizards.Mtga.Social.eSocialUserInspectInteractionType | Core |
| eSocialUserInteractionType | Wizards.Mtga.Social.eSocialUserInteractionType | Core |
| eSocialUserItemType | Wizards.Mtga.Social.eSocialUserItemType | Core |
| eSocialUserListUxContext | Wizards.Mtga.Social.eSocialUserListUxContext | Core |
| SocialHeader | SocialHeader | Core |
| SocialV2_CurrentChallengeTile | SocialV2_CurrentChallengeTile | Core |
| SocialV2_IncomingChallengeRequestTile | SocialV2_IncomingChallengeRequestTile | Core |
| SocialV2_Notifications | SocialV2_Notifications | Core |
| SocialV2_SocialBladeChallengeController | SocialV2_SocialBladeChallengeController | Core |
| SocialV2_SocialBladeChallengeSection | SocialV2_SocialBladeChallengeSection | Core |
| SocialV2_SocialBladeController | SocialV2_SocialBladeController | Core |
| EGatheringAction | Wizards.Arena.Gathering.EGatheringAction | Core |
| FriendContextDropdown | Wizards.Arena.Gathering.FriendContextDropdown | Core |
| GatheringAboutTab | Wizards.Arena.Gathering.GatheringAboutTab | Core |
| GatheringBlockTile | Wizards.Arena.Gathering.GatheringBlockTile | Core |
| GatheringChatTab | Wizards.Arena.Gathering.GatheringChatTab | Core |
| GatheringCornerIconControl | Wizards.Arena.Gathering.GatheringCornerIconControl | Core |
| GatheringCreateAboutStep | Wizards.Arena.Gathering.GatheringCreateAboutStep | Core |
| GatheringCreateController | Wizards.Arena.Gathering.GatheringCreateController | Core |
| GatheringCreateFocusStep | Wizards.Arena.Gathering.GatheringCreateFocusStep | Core |
| GatheringCreateIconStep | Wizards.Arena.Gathering.GatheringCreateIconStep | Core |
| GatheringCreateLanguageStep | Wizards.Arena.Gathering.GatheringCreateLanguageStep | Core |
| GatheringCreateOrJoin | Wizards.Arena.Gathering.GatheringCreateOrJoin | Core |
| GatheringCreateStep | Wizards.Arena.Gathering.GatheringCreateStep | Core |
| GatheringFriendTile | Wizards.Arena.Gathering.GatheringFriendTile | Core |
| GatheringHomePageTabHeader | Wizards.Arena.Gathering.GatheringHomePageTabHeader | Core |
| GatheringHomePageTabPopulator | Wizards.Arena.Gathering.GatheringHomePageTabPopulator | Core |
| GatheringInviteIncomingTile | Wizards.Arena.Gathering.GatheringInviteIncomingTile | Core |
| GatheringInviteOutgoingTile | Wizards.Arena.Gathering.GatheringInviteOutgoingTile | Core |
| GatheringListDataSource | Wizards.Arena.Gathering.GatheringListDataSource | Core |
| GatheringListItem | Wizards.Arena.Gathering.GatheringListItem | Core |
| GatheringTileIcon | Wizards.Arena.Gathering.GatheringTileIcon | Core |
| GatheringUserStatusDropdown | Wizards.Arena.Gathering.GatheringUserStatusDropdown | Core |
| GatheringValidation | Wizards.Arena.Gathering.GatheringValidation | Core |
| GatheringsContentController | Wizards.Arena.Gathering.GatheringsContentController | Core |
| IGatheringMainPageSection | Wizards.Arena.Gathering.IGatheringMainPageSection | Core |
| Message_ClearCurrentGatheringContent | Wizards.Arena.Gathering.Message_ClearCurrentGatheringContent | Core |
| Message_GatheringActionSelection | Wizards.Arena.Gathering.Message_GatheringActionSelection | Core |
| Message_SocialBladeGatheringSelection | Wizards.Arena.Gathering.Message_SocialBladeGatheringSelection | Core |
| SocialBladeTabHeader | Wizards.Arena.Gathering.SocialBladeTabHeader | Core |
| SocialBladeTabPopulator | Wizards.Arena.Gathering.SocialBladeTabPopulator | Core |
| SocialGatheringList | Wizards.Arena.Gathering.SocialGatheringList | Core |
| SocialUserStatus | Wizards.Arena.Gathering.SocialUserStatus | Core |
| SocialV2FriendInvitePanel | Wizards.Arena.Gathering.SocialV2FriendInvitePanel | Core |
| ISocialUser | Wizards.Mtga.Social.ISocialUser | Core |
| UnifiedSocialUser | Wizards.Mtga.Social.UnifiedSocialUser | Core |
| eSocialUserStatus | Wizards.Mtga.Social.eSocialUserStatus | Core |
| DiscordManager | _3rdParty.Discord.DiscordManager | Discord |
| IExternalChatManager | _3rdParty.ExternalChat.IExternalChatManager | Shared |
| ExternalChatUser | _3rdParty.ExternalChat.ExternalChatUser | Shared |
| ExternalRelationship | _3rdParty.ExternalChat.ExternalRelationship | Shared |
| ExternalStatusType | _3rdParty.ExternalChat.ExternalStatusType | Shared |
| ExternalRelationshipType | _3rdParty.ExternalChat.ExternalRelationshipType | Shared |
| ExternalChatProfile | _3rdParty.ExternalChat.ExternalChatProfile | Shared |

## Duel Scene

| Short Name | Full Namespace | DLL |
|---|---|---|
| UXEventQueue | Wotc.Mtga.DuelScene.UXEvents.UXEventQueue | Core |
| UXEvent | Wotc.Mtga.DuelScene.UXEvents.UXEvent | Core |
| CardInput | CardInput | Core |
| GameInteractionSystem | InteractionSystem.GameInteractionSystem | Core |
| BattlefieldSecondaryRaycaster | BattlefieldSecondaryRaycaster | Core |
| ButtonPhaseLadder | ButtonPhaseLadder | Core |
| ManaColorSelector | ManaColorSelector | Core |
| View_ChooseXInterface | View_ChooseXInterface | Core |
| DuelSceneBrowserType | DuelSceneBrowserType | Core |
| NumericInputVisualState | Wotc.Mtga.DuelScene.Interactions.NumericInputVisualState | Core |
| NumericInputType | Wotc.Mtgo.Gre.External.Messaging.NumericInputType | Gre |
| NumericInputReq | Wotc.Mtgo.Gre.External.Messaging.NumericInputReq | Gre |
| PresetManaWheel | Wotc.Mtga.DuelScene.UI.PresetManaWheel | Core |
| Spinner_OptionSelector | Spinner_OptionSelector | Core |
| RevealCardsUXEvent | Wotc.Mtga.DuelScene.UXEvents.RevealCardsUXEvent | Core |
| UpdateRevealedCardUXEvent | Wotc.Mtga.DuelScene.UXEvents.UpdateRevealedCardUXEvent | Core |
| CardRevealedEvent | GreClient.Rules.CardRevealedEvent | Shared |
| RevealEventType | GreClient.Rules.RevealEventType | Shared |
| MtgCardInstance | GreClient.Rules.MtgCardInstance | Shared |

## NPE Tutorial (Duel)

| Short Name | Full Namespace | DLL |
|---|---|---|
| NPEController | NPEController | Core |
| NPE_Game (abstract) | NPE_Game | Core |
| F1_NPEGame1_Combined | F1_NPEGame1_Combined | Core |
| NPEDirector | NPEDirector | Core |
| NPEReminder | NPEReminder | Core |
| NPEDismissableDeluxeTooltipUXEvent | Wotc.Mtga.DuelScene.UXEvents.NPEDismissableDeluxeTooltipUXEvent | Core |
| NPEDialogUXEvent | Wotc.Mtga.DuelScene.UXEvents.NPEDialogUXEvent | Core |
| NPEReminderUXEvent | Wotc.Mtga.DuelScene.UXEvents.NPEReminderUXEvent | Core |
| NPEPauseUXEvent | Wotc.Mtga.DuelScene.UXEvents.NPEPauseUXEvent | Core |
| NPEShowBattlefieldHangerUXEvent | Wotc.Mtga.DuelScene.UXEvents.NPEShowBattlefieldHangerUXEvent | Core |
| NPEWarningUXEvent | Wotc.Mtga.DuelScene.UXEvents.NPEWarningUXEvent | Core |
| NPEUXEventWithDuration | Wotc.Mtga.DuelScene.UXEvents.NPEUXEventWithDuration | Core |
| DeluxeTooltipType (enum) | DeluxeTooltipType | Core |
| DeluxeTooltip | DeluxeTooltip | Core |
| DismissableDeluxeTooltip | DismissableDeluxeTooltip | Core |
| ManaDeluxeTooltipController | ManaDeluxeTooltipController | Core |
| CombatDeluxeTooltipController | CombatDeluxeTooltipController | Core |
| ElfDeluxeTooltipController | ElfDeluxeTooltipController | Core |
| NPEContentControllerRewards | NPEContentControllerRewards | Core |
| NPEObjective | NPEObjective | Core |

## Home Page / Objectives

| Short Name | Full Namespace | DLL |
|---|---|---|
| HomePageBillboardDefinition | Core.Meta.MainNavigation.Home.HomePageBillboardDefinition | Core |
| HomePageBillboard_Event | Core.Meta.MainNavigation.Home.HomePageBillboard_Event | Core |
| ObjectiveBubble | ObjectiveBubble | Core |
| ContentControllerObjectives | ContentControllerObjectives | Core |
| NotificationPopup | NotificationPopup | Core |
| NotificationPopup.PopupData | (nested in NotificationPopup; covered by NotificationPopup.cs) | Core |
| MTGALocalizedString | MTGALocalizedString | Core |
| EBillboardType (enum) | EBillboardType | Core |
| EventTimerState (enum) | EventTimerState | Core |
| BillboardData | BillboardData | Core |

## Mastery / Rewards

| Short Name | Full Namespace | DLL |
|---|---|---|
| ProgressionTrackLevel | Core.MainNavigation.RewardTrack.ProgressionTrackLevel | Core |
| ClientTrackLevelInfo | Core.MainNavigation.RewardTrack.ClientTrackLevelInfo | Core |
| RewardDisplayData | Wizards.MDN.Objectives.RewardDisplayData | Core |
| ProgressionTracksContentController | ProgressionTracksContentController | Core |
| ContentController_PrizeWall | ContentController_PrizeWall | Core |

## Color Challenge (Campaign Graph)

| Short Name | Full Namespace | DLL |
|---|---|---|
| CampaignGraphContentController | CampaignGraphContentController | Core |
| CampaignGraphTrackModule | CampaignGraphTrackModule | Core |
| CampaignGraphObjectiveBubble | CampaignGraphObjectiveBubble | Core |
| IColorChallengeStrategy | (interface, from _strategy field on controller) | Core |
| Client_ColorChallengeMatchNode | (from strategy.CurrentTrack.Nodes) | Core |

## Login / Registration

| Short Name | Full Namespace | DLL |
|---|---|---|
| LoginScene | Wotc.Mtga.Login.LoginScene | Core |
| RegistrationPanel | Wotc.Mtga.Login.RegistrationPanel | Core |
| LoginPanel | Wotc.Mtga.Login.LoginPanel | Core |
| RegisterOrLoginPanel | Wotc.Mtga.Login.RegisterOrLoginPanel | Core |
| Panel (login base) | Wotc.Mtga.Login.Panel | Core |
| UIWidget_InputField_Registration | UIWidget_InputField_Registration | Core |
| LoginFlowAnalytics | (in Core.dll, has SendEvent_Registration) | Core |
| AccountError | (in Core.dll, has ErrorTypes enum: Email, Password, DisplayName, Token, Age) | Core |
| CountryCodes | (in Core.dll, has DataShareCountries dictionary) | Core |

## Codex / Learn to Play

| Short Name | Full Namespace | DLL |
|---|---|---|
| TableOfContentsSection | Assets.Core.Meta.LearnMore.TableOfContentsSection | Core |
| LearnMoreSection | Wotc.Mtga.LearnMore.LearnMoreSection | Core |

## Mailbox

| Short Name | Full Namespace | DLL |
|---|---|---|
| ContentControllerPlayerInbox | Wotc.Mtga.Wrapper.Mailbox.ContentControllerPlayerInbox | Core |
| PlayerInboxContentView | Wotc.Mtga.Wrapper.Mailbox.PlayerInboxContentView | Core |
| Message_InboxLetterSelected | Wotc.Mtga.Wrapper.Mailbox.Message_InboxLetterSelected | Core |
| PlayerInboxTabPopulator | Wotc.Mtga.Wrapper.Mailbox.PlayerInboxTabPopulator | Core |
| PlayerInboxTabHeader | Wotc.Mtga.Wrapper.Mailbox.PlayerInboxTabHeader | Core |
| PlayerInboxLetterFeed | Wotc.Mtga.Wrapper.Mailbox.PlayerInboxLetterFeed | Core |
| PlayerInboxWpnLetterFeed | Wotc.Mtga.Wrapper.Mailbox.PlayerInboxWpnLetterFeed | Core |
| PlayerInboxLetterList | Wotc.Mtga.Wrapper.Mailbox.PlayerInboxLetterList | Core |

## Tab System (shared by inbox, profile, social, home)

| Short Name | Full Namespace | DLL |
|---|---|---|
| TabController | Wizards.GeneralUtilities.TabSystem.TabController | Wizards.GeneralUtilities |
| TabHeader | Wizards.GeneralUtilities.TabSystem.TabHeader | Wizards.GeneralUtilities |
| TabEntry | Wizards.GeneralUtilities.TabSystem.TabEntry | Wizards.GeneralUtilities |
| ITabSection | Wizards.GeneralUtilities.TabSystem.ITabSection | Wizards.GeneralUtilities |
| AdvancedButton | Wizards.GeneralUtilities.AdvancedButton.AdvancedButton | Wizards.GeneralUtilities |
| ProfileNavTabHeader | Core.Meta.MainNavigation.Profile.ProfileNavTabHeader | Core |

## Favorite Stores (Wizards Play Network, 2026.63.10)

| Short Name | Full Namespace | DLL |
|---|---|---|
| FavoriteStorePanel | Core.Meta.MainNavigation.Profile.FavoriteStorePanel | Core |
| FavoriteStoreManager | Core.Meta.MainNavigation.Profile.FavoriteStoreManager | Core |
| FavoriteStoreListDataSource | Core.Meta.MainNavigation.Profile.FavoriteStoreListDataSource | Core |
| FavoriteStoreListItem | Core.Meta.MainNavigation.Profile.FavoriteStoreListItem | Core |
| FavoriteStoreRefresh | Core.Meta.MainNavigation.Profile.FavoriteStoreRefresh | Core |
| FavoriteStoreToggleFields | Core.Meta.MainNavigation.Profile.FavoriteStoreToggleFields | Core |
| PhysicalStore | Core.Meta.MainNavigation.Profile.PhysicalStore | Core |
| StoreEventCarouselItem | Core.Meta.MainNavigation.Profile.StoreEventCarouselItem | Core |
| WpnNotificationPreferenceProvider | Core.Code.Wpn.WpnNotificationPreferenceProvider | Core |
| WpnStoreMessagePreference | Core.Code.Wpn.WpnStoreMessagePreference | Core |
| HomeCarouselController | HomeCarouselController | Core |

## System / Popups

| Short Name | Full Namespace | DLL |
|---|---|---|
| PopupManager | Core.Meta.MainNavigation.PopUps.PopupManager | Core |
| SystemMessageManager | SystemMessageManager | Core |
| SystemMessageView | SystemMessageView | Core |

## Localization

| Short Name | Full Namespace | DLL |
|---|---|---|
| LocalizedString | Wotc.Mtga.Loc.LocalizedString | Core |
| Languages | Wotc.Mtga.Loc.Languages | Shared |
| MTGALocalizedString | MTGALocalizedString | Core |

## GRE Protocol Enums

| Short Name | Full Namespace | DLL |
|---|---|---|
| EventContext | Wizards.MDN.EventContext | Core |
| StopType | (check Gre) | Gre |
| SettingStatus | (check Gre) | Gre |

## Set Metadata

| Short Name | Full Namespace | DLL |
|---|---|---|
| ISetMetadataProvider | SharedClientCore.SharedClientCore.Code.Providers.ISetMetadataProvider | Shared |
| SetMetadataProvider | Core.Shared.Code.CardFilters.SetMetadataProvider | Core |
| SetMetadataCollection | (referenced by ISetMetadataProvider.LoadData, not yet decompiled) | Shared |
| ClientSetMetadata | Core.Code.Collations.ClientSetMetadata | Shared |
| ClientSetCollation | Core.Code.Collations.ClientSetCollation | Shared |
| CollationMapping | Wotc.Mtga.Wrapper.CollationMapping | Shared |
| CollationMappingExtensions | Wotc.Mtga.Wrapper.CollationMappingExtensions | Shared |

## Profile Screen (reworked 2026-08-10)

The per-cosmetic buttons and text fields on ProfileContentController were replaced by two display
components and a CustomizationPanel holding five CosmeticSelectorOpener subclasses. Each opener
instantiates its selector prefab on first Open(), keeps it in a private field (`_selector`, or
`_view` for emotes), and hides it again through `HideSelector()` / `HandleSelectorClosed()`.
`GoBackToPreviousMode` is gone — the screen-level equivalent is `GoToProfileDetails()`.

| Short Name | Full Namespace | DLL |
|---|---|---|
| ProfileContentController | Core.Meta.MainNavigation.Profile.ProfileContentController | Core |
| ProfileScreenMode | Core.Meta.MainNavigation.Profile.ProfileScreenMode | Core |
| ProfileUsernameDisplay | Core.Meta.MainNavigation.Profile.ProfileUsernameDisplay | Core |
| ProfileAvatarDisplay | Core.Meta.MainNavigation.Profile.ProfileAvatarDisplay | Core |
| CustomizationPanel | Core.Meta.MainNavigation.Profile.CustomizationPanel | Core |
| CosmeticSelectorOpener | Core.Meta.MainNavigation.Profile.CosmeticSelectorOpener | Core |
| AvatarSelectorOpener | Core.Meta.MainNavigation.Profile.AvatarSelectorOpener | Core |
| TitleSelectorOpener | Core.Meta.MainNavigation.Profile.TitleSelectorOpener | Core |
| EmoteSelectorOpener | Core.Meta.MainNavigation.Profile.EmoteSelectorOpener | Core |
| PetSelectorOpener | Core.Meta.MainNavigation.Profile.PetSelectorOpener | Core |
| SleeveSelectorOpener | Core.Meta.MainNavigation.Profile.SleeveSelectorOpener | Core |
| ProfileDetailsPanel | ProfileUI.ProfileDetailsPanel | Core |
| AvatarSelectPanel | ProfileUI.AvatarSelectPanel | Core |
| TitleSelectPanel | ProfileUI.TitleSelectPanel | Core |
| PetPopUpV2 | Core.Meta.MainNavigation.Profile.PetPopUpV2 | Core |
| CardBackSelectorPopup | CardBackSelectorPopup | Core |
| EmoteSelectionController | EmoteSelectionController | Core |
| EmoteSelectionScreenView | EmoteSelectionScreenView | Core |
| SetCollectionControllerLogic | SetCollectionControllerLogic | Core |
| SetCollectionScreenView | SetCollectionScreenView | Core |

## Provider / Utility Types

| Short Name | Full Namespace | DLL |
|---|---|---|
| Pantry | Wizards.Mtga.Pantry | Core |
| ICardRolloverZoom | Wotc.Mtga.ICardRolloverZoom | Core |
| AbilityHangerBaseConfigProvider | Wotc.Mtga.Hangers.AbilityHangers.AbilityHangerBaseConfigProvider | Core |
| AbilityHangerConfigProvider | Wotc.Mtga.Hangers.AbilityHangers.AbilityHangerConfigProvider | Core |
| AbilityHangerBase | AbilityHangerBase | Core |
| AbilityHanger | AbilityHanger | Core |
| ParameterizedHangerConfigProvider | Wotc.Mtga.Hangers.ParameterizedHangerConfigProvider | Core |
| ALTQueryProvider | Wotc.Mtga.Hangers.AbilityHangers.ALTQueryProvider | Core |
| IHangerLookupProvider | Wotc.Mtga.Hangers.AbilityHangers.IHangerLookupProvider | Core |
| HangerConfig | Wotc.Mtga.Hangers.HangerConfig | Core |
| HangerUtilities | Wotc.Mtga.Hangers.HangerUtilities | Core |
| HangerPayload | Wotc.Mtga.Hangers.AbilityHangers.HangerPayload | Core |
| AbilityBadgeUtil | AbilityBadgeUtil | Core |
| AbilityHangerData | AbilityHangerData | Core |

## Critical Field/Property Notes

Some types have members that are fields (not properties) - reflection with `GetProperty()` will fail:

- **MtgCardInstance**: `AttachedToId` (uint field), `IsTapped` (bool field), `HasSummoningSickness` (bool field)
- **EventContext**: `PlayerEvent` (IPlayerEvent field)
- **TooltipTrigger**: `TooltipData` (public field), but `TooltipData.Text` IS a property
- **StoreSetFilterModel**: `SetSymbol` (string field), `Availability` (field), `Sets` (List\<CollationMapping\>)
- **StoreSetFilterToggle**: UI is icon-only (Image `_symbol`), no text — set names must come from elsewhere
- **CollationMappingExtensions.GetName()**: just returns `.ToString()` (the 3-letter code), NOT a localized name
- **ClientSetCollation**: has `FlavorId` (string) — EMPTY at runtime, not populated by game data
- **StoreSetFilterDropdownItem**: only `Image _symbol` + `RawImage _logo` (no text) — set names are image textures
- **ClientSetMetadata**: has `SetCode` (string), no display name field
- **Set name localization**: Use `Languages.ActiveLocProvider.GetLocalizedText("General/Sets/" + setCode)` — see `docs/SET_NAME_LOCALIZATION.md`
- **cTMP_Dropdown**: extends `Selectable`, NOT `TMP_Dropdown` - use type name reflection
- **CampaignGraphContentController**: `_strategy` (private field) → IColorChallengeStrategy. Strategy has `CurrentTrack` property → track with `Name`, `Completed`, `UnlockedMatchNodeCount`, `Nodes` (list of Client_ColorChallengeMatchNode)
- **Client_ColorChallengeMatchNode**: `Id` (string field), `IsPvpMatch` (bool field), `DeckUpgradeData` (field, null if none), `Reward` (field → RewardDisplayData with `MainText`/`RewardText` fields)
- **CampaignGraphObjectiveBubble**: `ID` (public property), `_circleText` (private TMP field, roman numeral), `_animator` (private, use GetBool for "Locked"/"Completed"/"Selected"), `_notificationPopup` (private, has `_titleLabel`/`_descriptionLabel` Localize fields)
- **RegistrationPanel**: 5 serialized `UIWidget_InputField_Registration` fields (`displayName_inputField`, `email_inputField`, `email2_inputField`, `password_inputField`, `password2_inputField`), 5 serialized `Toggle` fields (`receiveOffers_Toggle`, `dataShare_Toggle`, `termsAndConditions_Toggle`, `codeOfConduct_Toggle`, `privacyPolicy_Toggle`), `submitButton` (GameObject), `generalError` (TMP), `_validDisplayName` (private bool, default false)
- **ObjectiveBubble**: `_popupData` (protected field, type `NotificationPopup.PopupData`) holds localization keys for popup text. Timer type sets `HeaderString1="MainNav/Quest/Quest_Wait_Text"`, `FooterString="MainNav/Popups/QuestRewardPopupDetailsForWaiting"`. Reward types set `HeaderString1="MainNav/EventRewards/Reward"`, `HeaderString2=reward.MainText` (localized reward description). Read via `_popupData` → field access on PopupData fields
- **NotificationPopup.PopupData**: Public fields: `HeaderString1`, `HeaderString2`, `DescriptionString`, `FooterString`, `ProgressString`, `RefreshButtonString` (all MTGALocalizedString). `ApplyData(NotificationPopup)` pushes data to the visual popup
- **MTGALocalizedString**: `Key` is a PUBLIC FIELD (not property!). `ToString()` resolves localization via `Languages.ActiveLocProvider.GetLocalizedText(Key, Parameters)`. Implicit string operators exist
- **HomePageBillboardDefinition** (2026.63; replaced `HomePageBillboard`, subclasses `HomePageBillboard_Event`, `HomePageBillboard_Filter`, `HomePageBillboard_Rotating`; spawned by `HomePageBillboardController`): all private serialized fields `_locTitle` (Localize), `_timerRow`, `_timerText` (TMP), `_button` (CustomButton). Still no description text - only the title and the timer row. Timer text set in `Update()` from `HomePageBillboardUtils.ComputeTimerDisplay(_eventContext).TextLocKey`
- **RegistrationPanel._checkFields()**: runs in `Update()` every frame, controls button enabled state. Required: `_validDisplayName==true`, displayname 3-23 chars, email non-empty, email1==email2, password>=8, password1==password2, password rules, `termsAndConditions_Toggle.isOn && codeOfConduct_Toggle.isOn && privacyPolicy_Toggle.isOn`. Offers and Data toggles are NOT required.
- **RegistrationPanel._validDisplayName**: only set to `true` by `Coroutine_ValidateUsername` (server call), triggered by `_displayName_endEdit`. Reset to `false` by `_displayName_select`. If displayname validation fails (taken, invalid), button stays permanently disabled.
- **RegistrationPanel.Show()**: Data toggle visibility depends on `CountryCodes.DataShareCountries.ContainsKey(selectedCountry)` — shown for EU/GDPR countries, hidden (auto-checked) otherwise
- **RegistrationPanel.OnButton_SubmitRegistration()**: does NOT check validation — directly calls `DoRegistration()`. Button disabling is done by `_checkFields()` + `EnableButton(false)`
- **BASE_CDC**: base class for all card display controllers. `CurrentHighlight()` is a METHOD (not property), returns `HighlightType` enum. `UpdateHighlight(HighlightType)` sets it. Uses `CDCPart_Highlights` internally via `_cachedHighlightPart`, falls back to `_mostRecentHighlight` field.
- **HighlightType (enum)**: None=0, Cold=1, Tepid=2, Hot=3, AutoPay=4, **Selected=5**, OpponentHover=8, Invalid=9, ColdMana=10, Hover=11. Gaps at 6,7. No localized text — just visual glow states.
- **SelectCardsBrowser** (extends CardBrowserBase): selection tracked via `currentSelections` list (List\<DuelScene_CDC\>) on workflow, NOT on CDC. But `GetBrowserHighlights()` sets `HighlightType.Selected` on selected CDCs, so `CurrentHighlight()` reliably reflects toggle state.
- **SelectCardsWorkflow\<T\>**: generic type, cannot be decompiled with ilspycmd 8.x. Maintains `selectable`, `currentSelections`, `nonSelectable` lists. Toggle logic in `CardBrowser_OnCardViewSelected`. `GetBrowserHighlights()` maps: selectable→Hot, nonSelectable→None, currentSelections→Selected.
- **MatchManager**: accessed via `GameManager.MatchManager` (public property). Has `LocalPlayerInfo` and `OpponentInfo` (public properties → nested `PlayerInfo` class). `PlayerInfo.CommanderGrpIds` (`IReadOnlyList<uint>`, property) — commander GrpIds, available from match start even for opponents. MTGA never fires zone transfer events for opponent commanders, so this is the only reliable source.
- **CardInput**: MonoBehaviour on every CDC root. `_cardViewCache` (DuelScene_CDC) set in `OnEnable()`. Implements all pointer interfaces. `OnPointerClick` → `HandleClick` (checks `IsVisible` + `ScreenRect.Contains`) → `ProcessInteraction` → `GameManager.InteractionSystem.OnCardClicked(_cardViewCache)`. For hand cards, delegates to `BaseHandCardHolder.HandleClick` instead.
- **GameInteractionSystem** (`InteractionSystem.GameInteractionSystem`): `OnCardClicked` is **deferred** — stores in `_currentInteraction` (dropped if already set). `ProcessInteraction()` dispatches per frame via `HandleCardViewClick`. Processing order: browser → reveal → drag → `UniversalBattlefieldCardHolder.HandleCardClick` → stack attachment browser → `workflow.OnClick` → fallbacks. `HandleHover(cardView, hoverTarget)` controls visual hover only.
- **IRoundTripWorkflow** (`Wotc.Mtga.DuelScene.Interactions`): `CanHandleRequest`, `OnRoundTrip(req)`, `IsWaitingForRoundTrip()`, `CanCleanupAfterOutboundMessage`. Implemented by `SelectTargetsWorkflow` and friends. **Every accepted click is a server round trip**: `OnClick` → `ApplyTheSelection` → `UpdateTarget` sets `_submitted = true`; `IsWaitingForRoundTrip()` returns `_submitted`; `CanClick` returns false while it is set; `OnRoundTrip` clears it. Consequence for the mod: multi-click sequences must gate on `IsWaitingForRoundTrip()` + `CanClick`, never on a fixed timer — intermediate clicks are silently refused (invalid sfx only).
- **WorkflowBase.TryRerouteClick(instanceId, battlefieldHolder, isSelecting, out view)** (protected static): a click on any card of a battlefield stack is rerouted to `IBattlefieldStack.OldestCard` when selecting and `YoungestCard` when unselecting. Skipped by `CanRerouteClick` when the stack has attachments/exile, is a block stack, or the parent is distinguished. So clicking specific stack members only works if you walk them oldest-first (lowest InstanceId) and let the stack re-split between clicks — the selected copy leaves the stack because `IStackableWorkflow.CanStack` refuses to group cards whose `Target.LegalAction`/`Highlight` differ.
- **IClickableWorkflow**: `CanClick(IEntityView, SimpleInteractionType)`, `OnClick`, `CanClickStack(CdcStackCounterView, SimpleInteractionType)`, `OnClickStack`, `OnBattlefieldClick`. Parent workflows expose children via a `ChildWorkflows` property; `ActionsAvailableWorkflow` forwards to its `_currentVariant` itself.
- **PayCostWorkflow** (`IParentWorkflow`): runs costs paid *while casting* — ward, additional costs. Its `SetButtons()` merges child buttons and, when the children contribute none, promotes **Cancel to `ButtonStyle.StyleType.Main`** — so the scene's `PromptButton_Primary` reads "Cancel" and there is **no counted confirm button**. The child doing the actual picking is a `SelectionWorkflow` (SelectNRequest), reachable through `ChildWorkflows`; its `CanClick` → `IsSelectable(instanceId)` is the only reliable way to find the selectable cards, because the affected hand cards get no `HotHighlight` object in this state. Detecting "the game wants a card picked" by button count or by visual highlight both fail here — see `HotHighlightNavigator.GetPaymentClickTargets`.
- **SelectionWorkflow** (`Wotc.Mtga.DuelScene.Interactions.SelectN`): `SelectNHighlightsGenerator` gives selectable ids `HighlightType.Hot` normally, but `Cold` whenever `HotIds` is non-empty (or the Birthing Ritual special case) — so "selectable" does not always imply a HotHighlight. `OnClick` submits directly when min == max == 1, which is why a ward discard needs no confirm press.
- **BattlefieldSecondaryRaycaster**: Runs in `Update()`, uses `Physics.Raycast` with `Input.mousePosition` (real cursor). Dispatches `OnPointerEnter`/`OnPointerClick` to 3D objects under cursor. Only fires clicks on `Input.GetMouseButtonUp(0)` — does NOT interfere with keyboard-simulated clicks.
- **UniversalBattlefieldCardHolder**: `HandleCardClick(cardView)` delegates to `UniversalBattlefieldLayout.HandleCardClick(cardView, currentWorkflow)`. Can consume clicks for collapsed group expansion or stack attachment viewing before the workflow sees them.
- **UniversalBattlefieldRegion.HandleCardClick**: Skipped for DeclareAttackers/DeclareBlockers workflows. Checks `ITargetCDCListProviderWorkflow.GetTargetCDCs()` to determine if card is a valid target. Single target in stack → passes through. Multiple targets with attachments → expands stack, consumes click. Non-target with attachments → expands, consumes. Non-target without attachments → passes through.
