extends Control

const Profiles := preload("res://LocalProfiles.gd")

const ExecutiveOfficeCatalog = preload("res://ExecutiveOfficeCatalog.gd")

## ExecutiveOffice.gd
## Controller for the rich, interactive Executive Presidential Office main screen in Republic.
## Provides decoupled visual office environment layers (Window, Flag, Portrait, Desk, Decor,
## Lighting, Seating, Carpets) and four-edge interface HUD docking spaces connected directly
## to authoritative Republic.Core state and persistent player office customisation.

signal state_loaded(state: Dictionary)
signal state_cleared()
signal customization_applied(customization: Dictionary)
signal customization_saved(customization: Dictionary)

## Navigation Sections matching PresidentialDesk.Section enum
enum Section { OVERVIEW, CABINET, ECONOMY, CAMPAIGN, DIPLOMACY, BRIEFINGS, CUSTOMISE, GOVERNMENT, POLICY, DEVELOPMENT, SECURITY, MESSAGES, BUFFS, COMMAND_CENTRE }
var active_nav_section: Section = Section.OVERVIEW

# ==============================================================================
# 1. OFFICE ENVIRONMENT REFERENCES (DECOUPLED VISUAL LAYERS)
# ==============================================================================
@onready var office_environment: Control = _get_node_safe("OfficeEnvironment") as Control
@onready var room_backdrop: Control = _get_node_safe("OfficeEnvironment/RoomBackdrop") as Control
@onready var wall_backdrop: ColorRect = _get_node_safe("OfficeEnvironment/RoomBackdrop/WallBackdrop") as ColorRect
@onready var molding_strip: ColorRect = _get_node_safe("OfficeEnvironment/RoomBackdrop/MoldingStrip") as ColorRect
@onready var floor_backdrop: ColorRect = _get_node_safe("OfficeEnvironment/RoomBackdrop/FloorBackdrop") as ColorRect

@onready var office_carpet: PanelContainer = _get_node_safe("OfficeEnvironment/OfficeCarpet") as PanelContainer
@onready var ceiling_lighting: Control = _get_node_safe("OfficeEnvironment/CeilingLighting") as Control
@onready var chandelier_label: Label = _get_node_safe("OfficeEnvironment/CeilingLighting/ChandelierLabel") as Label

@onready var bookshelves_and_decor: Control = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor") as Control
@onready var bookshelf_visual: PanelContainer = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor/BookshelfVisual") as PanelContainer
@onready var bookshelf_icon_label: Label = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor/BookshelfVisual/BookshelfVBox/BookshelfIconLabel") as Label
@onready var bookshelf_label: Label = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor/BookshelfVisual/BookshelfVBox/BookshelfLabel") as Label

@onready var artwork_and_gifts: Control = _get_node_safe("OfficeEnvironment/ArtworkAndGifts") as Control
@onready var artwork_visual: PanelContainer = _get_node_safe("OfficeEnvironment/ArtworkAndGifts/ArtworkVisual") as PanelContainer
@onready var artwork_icon_label: Label = _get_node_safe("OfficeEnvironment/ArtworkAndGifts/ArtworkVisual/ArtworkVBox/ArtworkIconLabel") as Label
@onready var artwork_label: Label = _get_node_safe("OfficeEnvironment/ArtworkAndGifts/ArtworkVisual/ArtworkVBox/ArtworkLabel") as Label

@onready var visitor_seating: Control = _get_node_safe("OfficeEnvironment/VisitorSeating") as Control
@onready var visitor_table: PanelContainer = _get_node_safe("OfficeEnvironment/VisitorSeating/VisitorTable") as PanelContainer
@onready var visitor_chair1: PanelContainer = _get_node_safe("OfficeEnvironment/VisitorSeating/VisitorChair1") as PanelContainer
@onready var visitor_chair2: PanelContainer = _get_node_safe("OfficeEnvironment/VisitorSeating/VisitorChair2") as PanelContainer

@onready var capital_window: Control = _get_node_safe("OfficeEnvironment/CapitalWindow") as Control
@onready var city_scenery: Control = _get_node_safe("OfficeEnvironment/CapitalWindow/CityScenery") as Control
@onready var window_frame: Control = _get_node_safe("OfficeEnvironment/CapitalWindow/WindowFrame") as Control
@onready var window_button: Button = _get_node_safe("OfficeEnvironment/CapitalWindow/WindowButton") as Button
@onready var active_project_marker_button: Button = _get_node_safe("OfficeEnvironment/CapitalWindow/ActiveProjectMarkerButton") as Button
@onready var completed_project_marker_button: Button = _get_node_safe("OfficeEnvironment/CapitalWindow/CompletedProjectMarkerButton") as Button

@onready var country_flag: Control = _get_node_safe("OfficeEnvironment/CountryFlag") as Control
@onready var flag_pole: Control = _get_node_safe("OfficeEnvironment/CountryFlag/FlagPole") as Control
@onready var flag_banner: Control = _get_node_safe("OfficeEnvironment/CountryFlag/FlagBanner") as Control
@onready var flag_emblem_label: Label = _get_node_safe("OfficeEnvironment/CountryFlag/FlagBanner/FlagEmblemLabel") as Label

@onready var presidential_portrait: Control = _get_node_safe("OfficeEnvironment/PresidentialPortrait") as Control
@onready var portrait_frame: Control = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame") as Control
@onready var portrait_canvas: Control = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame/PortraitCanvas") as Control
@onready var portrait_icon_label: Label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame/PortraitCanvas/PortraitVBox/PortraitIconLabel") as Label
@onready var portrait_placeholder_label: Label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame/PortraitCanvas/PortraitVBox/PortraitPlaceholderLabel") as Label
@onready var portrait_name_label: Label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/Plaque/PortraitNameLabel") as Label
@onready var portrait_party_label: Label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/Plaque/PortraitPartyLabel") as Label
@onready var portrait_button: Button = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitButton") as Button

@onready var executive_desk: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk") as Control
@onready var presidential_chair: PanelContainer = _get_node_safe("OfficeEnvironment/ExecutiveDesk/PresidentialChair") as PanelContainer
@onready var desk_surface: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DeskSurface") as Control
@onready var desk_blotter: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DeskBlotter") as Control
@onready var blotter_button: Button = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DeskBlotter/BlotterButton") as Button
@onready var hotline_phone: Button = _get_node_safe("OfficeEnvironment/ExecutiveDesk/HotlinePhoneButton") as Button
@onready var hotline_badge: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk/HotlinePhoneButton/HotlineNotificationBadge") as Control
@onready var hotline_badge_label: Label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/HotlinePhoneButton/HotlineNotificationBadge/HotlineBadgeLabel") as Label
@onready var intelligence_dossier: Button = _get_node_safe("OfficeEnvironment/ExecutiveDesk/IntelligenceDossierButton") as Button
@onready var dossier_badge: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk/IntelligenceDossierButton/DossierNotificationBadge") as Control
@onready var dossier_badge_label: Label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/IntelligenceDossierButton/DossierNotificationBadge/DossierBadgeLabel") as Label
@onready var executive_inbox: Button = _get_node_safe("OfficeEnvironment/ExecutiveDesk/ExecutiveInboxButton") as Button
@onready var inbox_badge: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk/ExecutiveInboxButton/InboxNotificationBadge") as Control
@onready var inbox_badge_label: Label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/ExecutiveInboxButton/InboxNotificationBadge/InboxBadgeLabel") as Label
@onready var diplomatic_folder: Button = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DiplomaticFolderButton") as Button
@onready var diplomatic_badge: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DiplomaticFolderButton/DiplomaticNotificationBadge") as Control
@onready var diplomatic_badge_label: Label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DiplomaticFolderButton/DiplomaticNotificationBadge/DiplomaticBadgeLabel") as Label
@onready var presidential_seal: Control = _get_node_safe("OfficeEnvironment/ExecutiveDesk/PresidentialSeal") as Control

# ==============================================================================
# 2. INTERFACE HUD DOCK REFERENCES (TOP, NAV, LEFT, RIGHT, BOTTOM)
# ==============================================================================
@onready var interface_layer: Control = _get_node_safe("InterfaceLayer") as Control

# Top HUD Bar
@onready var top_bar: PanelContainer = _get_node_safe("InterfaceLayer/TopBar") as PanelContainer
@onready var country_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CountryLabel") as Label
@onready var president_card: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard") as PanelContainer
@onready var card_treasury: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTreasury") as PanelContainer
@onready var card_approval: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardApproval") as PanelContainer
@onready var card_stability: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardStability") as PanelContainer
@onready var card_economy: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardEconomy") as PanelContainer
@onready var card_yield: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardYield") as PanelContainer
@onready var card_tax: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTax") as PanelContainer
@onready var card_capacity_top: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity") as PanelContainer
@onready var card_corruption: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption") as PanelContainer
@onready var corruption_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption/CorruptionVBox/CorruptionLabel") as Label
@onready var corruption_delta: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption/CorruptionVBox/CorruptionHeaderHBox/CorruptionDelta") as PanelContainer
@onready var corruption_delta_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption/CorruptionVBox/CorruptionHeaderHBox/CorruptionDelta/CorruptionDeltaLabel") as Label
var previous_corruption_val: float = -1.0
@onready var card_business_confidence: PanelContainer = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardBusinessConfidence") as PanelContainer
@onready var business_confidence_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardBusinessConfidence/BusinessConfidenceVBox/BusinessConfidenceLabel") as Label
@onready var yield_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardYield/YieldVBox/YieldLabel") as Label
@onready var tax_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTax/TaxVBox/TaxLabel") as Label
@onready var capacity_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity/CapacityVBox/CapacityLabel") as Label
@onready var office_flag_banner: Control = _get_node_safe("OfficeEnvironment/CountryFlag/FlagBanner") as Control
@onready var simulation_time_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SimulationTimeLabel") as Label
@onready var speed_pause_btn: Button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SpeedHBox/SpeedPauseBtn") as Button
@onready var speed_play_btn: Button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SpeedHBox/SpeedPlayBtn") as Button
@onready var speed_fast_btn: Button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SpeedHBox/SpeedFastBtn") as Button
var simulation_speed: int = 1 # 0 = Pause, 1 = 1x, 2 = 2x
@onready var treasury_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TreasuryLabel") as Label
@onready var approval_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/ApprovalLabel") as Label
@onready var stability_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/StabilityLabel") as Label
@onready var defcon_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/DefconLabel") as Label
@onready var switch_to_desk_button: Button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/SwitchToDeskButton") as Button
@onready var sign_out_button: Button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/SignOutButton") as Button
@onready var refresh_button: Button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/RefreshButton") as Button

# Navigation Tab Bar
@onready var nav_bar_panel: PanelContainer = _get_node_safe("InterfaceLayer/NavBarPanel") as PanelContainer
@onready var nav_overview_button: Button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavOverviewButton") as Button
@onready var nav_cabinet_button: Button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavCabinetButton") as Button
@onready var nav_economy_button: Button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavEconomyButton") as Button
@onready var nav_campaign_button: Button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavCampaignButton") as Button
@onready var nav_diplomacy_button: Button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavDiplomacyButton") as Button
@onready var nav_briefings_button: Button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavBriefingsButton") as Button
@onready var nav_customise_button: Button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavCustomiseButton") as Button

# Left Dock: Domestic Governance & Cabinet
@onready var left_dock: PanelContainer = _get_node_safe("InterfaceLayer/LeftDock") as PanelContainer
@onready var toggle_left_dock_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockHeader/ToggleLeftDockButton") as Button
@onready var cabinet_summary_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetSummaryLabel") as Label
@onready var civil_service_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CivilServiceLabel") as Label
@onready var corruption_control_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CorruptionControlLabel") as Label
@onready var ruling_party_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/RulingPartyLabel") as Label
@onready var polling_support_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PollingSupportLabel") as Label
@onready var open_cabinet_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/OpenCabinetButton") as Button

# Phase 4 Cabinet & Ministries Dock References
@onready var cabinet_scroll: ScrollContainer = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll") as ScrollContainer
@onready var cabinet_portfolios_vbox: VBoxContainer = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox") as VBoxContainer

# Finance Portfolio Card
@onready var finance_card: Control = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance") as Control
@onready var finance_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceHeaderHBox/FinanceStatusLabel") as Label
@onready var finance_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceMinisterLabel") as Label
@onready var finance_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceRatingsLabel") as Label
@onready var finance_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceEffectLabel") as Label
@onready var appoint_finance_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/AppointFinanceButton") as Button

# Defense Portfolio Card
@onready var defense_card: Control = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense") as Control
@onready var defense_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseHeaderHBox/DefenseStatusLabel") as Label
@onready var defense_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseMinisterLabel") as Label
@onready var defense_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseRatingsLabel") as Label
@onready var defense_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseEffectLabel") as Label
@onready var appoint_defense_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/AppointDefenseButton") as Button

# Foreign Affairs Portfolio Card
@onready var foreign_affairs_card: Control = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs") as Control
@onready var foreign_affairs_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsHeaderHBox/ForeignAffairsStatusLabel") as Label
@onready var foreign_affairs_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsMinisterLabel") as Label
@onready var foreign_affairs_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsRatingsLabel") as Label
@onready var foreign_affairs_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsEffectLabel") as Label
@onready var appoint_foreign_affairs_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/AppointForeignAffairsButton") as Button

# Interior Portfolio Card
@onready var interior_card: Control = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior") as Control
@onready var interior_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorHeaderHBox/InteriorStatusLabel") as Label
@onready var interior_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorMinisterLabel") as Label
@onready var interior_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorRatingsLabel") as Label
@onready var interior_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorEffectLabel") as Label
@onready var appoint_interior_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/AppointInteriorButton") as Button

# Health Portfolio Card
@onready var health_card: Control = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health") as Control
@onready var health_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthHeaderHBox/HealthStatusLabel") as Label
@onready var health_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthMinisterLabel") as Label
@onready var health_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthRatingsLabel") as Label
@onready var health_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthEffectLabel") as Label
@onready var appoint_health_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/AppointHealthButton") as Button

# Infrastructure Portfolio Card
@onready var infrastructure_card: Control = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure") as Control
@onready var infrastructure_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureHeaderHBox/InfrastructureStatusLabel") as Label
@onready var infrastructure_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureMinisterLabel") as Label
@onready var infrastructure_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureRatingsLabel") as Label
@onready var infrastructure_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureEffectLabel") as Label
@onready var appoint_infrastructure_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/AppointInfrastructureButton") as Button

# Active Ministerial Appointment Timer Card
@onready var appointment_timer_card: PanelContainer = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard") as PanelContainer
@onready var appointment_timer_badge: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentTimerHeaderHBox/AppointmentTimerBadge") as Label
@onready var appointment_progress_bar: ProgressBar = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentProgressBar") as ProgressBar
@onready var appointment_details_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentDetailsLabel") as Label
@onready var appointment_lock_notice_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentLockNoticeLabel") as Label

var active_appointment_portfolio: String = ""
var active_appointment_minister_name: String = ""
var active_appointment_time_remaining: float = 0.0
var is_appointment_active: bool = false

# Ongoing Expenses Card
@onready var ongoing_expenses_card: PanelContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard") as PanelContainer
@onready var ongoing_expenses_total_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesHeaderHBox/OngoingExpensesTotalLabel") as Label
@onready var salaries_expense_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesGrid/SalariesExpenseLabel") as Label
@onready var governance_expense_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesGrid/GovernanceExpenseLabel") as Label
@onready var maintenance_expense_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesGrid/MaintenanceExpenseLabel") as Label

# Revenue Activities Card
@onready var revenue_activities_card: PanelContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/RevenueActivitiesCard") as PanelContainer
@onready var revenue_activities_boost_badge: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/RevenueActivitiesCard/RevenueActivitiesVBox/RevenueActivitiesHeaderHBox/RevenueActivitiesBoostBadge") as Label
@onready var revenue_activities_container: VBoxContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/RevenueActivitiesCard/RevenueActivitiesVBox/RevenueActivitiesContainer") as VBoxContainer

# Finance Minister Advisory Card
@onready var finance_minister_advisory_card: PanelContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard") as PanelContainer
@onready var finance_minister_active_badge: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceMinisterHeaderHBox/FinanceMinisterActiveBadge") as Label
@onready var finance_minister_headline_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceMinisterHeadlineLabel") as Label
@onready var finance_expenditure_advice_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceAdviceHBox/FinanceExpenditureAdviceCard/FinanceExpenditureAdviceVBox/FinanceExpenditureAdviceLabel") as Label
@onready var finance_revenue_advice_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceAdviceHBox/FinanceRevenueAdviceCard/FinanceRevenueAdviceVBox/FinanceRevenueAdviceLabel") as Label
@onready var finance_loan_rec_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceLoanRecCard/FinanceLoanRecHBox/FinanceLoanRecLabel") as Label
@onready var btn_take_recommended_loan: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceLoanRecCard/FinanceLoanRecHBox/BtnTakeRecommendedLoan") as Button
@onready var finance_repayment_plan_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentPlanLabel") as Label
@onready var btn_plan_standard: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentButtonsHBox/BtnPlanStandard") as Button
@onready var btn_plan_accelerated: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentButtonsHBox/BtnPlanAccelerated") as Button
@onready var btn_plan_surplus: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentButtonsHBox/BtnPlanSurplus") as Button
@onready var finance_repayment_advice_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentAdviceLabel") as Label

# Left Dock Bottlenecks & Friction
@onready var finance_bottleneck_badge: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceHeaderHBox/FinanceBottleneckBadge") as Label
@onready var interior_bottleneck_badge: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorHeaderHBox/InteriorBottleneckBadge") as Label
@onready var infrastructure_bottleneck_badge: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureHeaderHBox/InfrastructureBottleneckBadge") as Label
@onready var cabinet_friction_panel: PanelContainer = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetFrictionPanel") as PanelContainer
@onready var cabinet_friction_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetFrictionPanel/FrictionVBox/CabinetFrictionLabel") as Label
@onready var resolve_friction_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetFrictionPanel/FrictionVBox/ResolveFrictionButton") as Button

# Right Dock: Foreign Affairs & Intelligence
@onready var right_dock: PanelContainer = _get_node_safe("InterfaceLayer/RightDock") as PanelContainer
@onready var toggle_right_dock_button: Button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockHeader/ToggleRightDockButton") as Button
@onready var military_readiness_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/MilitaryReadinessLabel") as Label
@onready var active_crisis_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/ActiveCrisisLabel") as Label
@onready var gdp_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/GdpLabel") as Label
@onready var offline_briefing_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/OfflineBriefingLabel") as Label
@onready var open_diplomacy_button: Button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/OpenDiplomacyButton") as Button

# Right Dock Diplomatic Dossier
@onready var diplomatic_dossier_title: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierTitleLabel") as Label
@onready var diplomatic_dossier_card: PanelContainer = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard") as PanelContainer
@onready var dossier_partner_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierPartnerLabel") as Label
@onready var dossier_terms_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierTermsLabel") as Label
@onready var accept_dossier_proposal_button: Button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierCardActionsHBox/AcceptDossierProposalButton") as Button
@onready var reject_dossier_proposal_button: Button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierCardActionsHBox/RejectDossierProposalButton") as Button
@onready var dossier_status_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierStatusLabel") as Label

# Bottom Dock: Situation Ticker & Infrastructure Projects
@onready var bottom_dock: PanelContainer = _get_node_safe("InterfaceLayer/BottomDock") as PanelContainer
@onready var status_ticker_label: Label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/StatusTickerLabel") as Label
@onready var active_project_label: Label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ActiveProjectLabel") as Label
@onready var open_projects_button: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/OpenProjectsButton") as Button
@onready var state_status_label: Label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/StateStatusLabel") as Label

# Session Briefing Toast
@onready var session_briefing_toast: PanelContainer = _get_node_safe("InterfaceLayer/SessionBriefingToast") as PanelContainer
@onready var session_briefing_title: Label = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/ToastHeader/SessionBriefingTitle") as Label
@onready var dismiss_briefing_toast_button: Button = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/ToastHeader/DismissBriefingToastButton") as Button
@onready var session_briefing_metrics_label: Label = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/SessionBriefingMetricsLabel") as Label
@onready var session_briefing_status_label: Label = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/SessionBriefingStatusLabel") as Label

# Project Completion Toast
@onready var project_completion_toast: PanelContainer = _get_node_safe("InterfaceLayer/ProjectCompletionToast") as PanelContainer
@onready var project_completion_title: Label = _get_node_safe("InterfaceLayer/ProjectCompletionToast/ToastVBox/ToastHeader/ProjectCompletionTitle") as Label
@onready var dismiss_project_toast_button: Button = _get_node_safe("InterfaceLayer/ProjectCompletionToast/ToastVBox/ToastHeader/DismissProjectToastButton") as Button
@onready var project_completion_details_label: Label = _get_node_safe("InterfaceLayer/ProjectCompletionToast/ToastVBox/ProjectCompletionDetailsLabel") as Label

# Capital Project Card
@onready var capital_project_card: PanelContainer = _get_node_safe("InterfaceLayer/CapitalProjectCard") as PanelContainer
@onready var capital_project_title: Label = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardHeader/CapitalProjectTitle") as Label
@onready var close_capital_project_button: Button = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardHeader/CloseCapitalProjectButton") as Button
@onready var capital_project_status_label: Label = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CapitalProjectStatusLabel") as Label
@onready var capital_project_eta_label: Label = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CapitalProjectEtaLabel") as Label
@onready var capital_project_capacity_label: Label = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CapitalProjectCapacityLabel") as Label
@onready var capital_project_desk_button: Button = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardActions/CapitalProjectDeskButton") as Button
@onready var dismiss_project_card_button: Button = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardActions/DismissProjectCardButton") as Button

# ==============================================================================
# 3. INTERACTIVE MODAL PANELS (BRIEFING, HOTLINE, DOSSIER, CUSTOMISATION)
# ==============================================================================
@onready var modal_backdrop: ColorRect = _get_node_safe("InterfaceLayer/ModalBackdrop") as ColorRect

# Briefing Modal
@onready var briefing_modal: PanelContainer = _get_node_safe("InterfaceLayer/BriefingModal") as PanelContainer
@onready var close_briefing_x_button: Button = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingHeaderHBox/CloseBriefingXButton") as Button
@onready var briefing_active_project_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingActiveProjectLabel") as Label
@onready var briefing_decisions_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingDecisionsLabel") as Label
@onready var briefing_crisis_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingCrisisLabel") as Label
@onready var briefing_capacity_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingCapacityLabel") as Label
@onready var briefing_fiscal_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingFiscalLabel") as Label
@onready var briefing_defense_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingDefenseLabel") as Label
@onready var briefing_offline_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingOfflineLabel") as Label
@onready var briefing_unsupported_label: Label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingUnsupportedLabel") as Label
@onready var briefing_desk_button: Button = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingActionsHBox/BriefingDeskButton") as Button
@onready var close_briefing_button: Button = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingActionsHBox/CloseBriefingButton") as Button

# Media Desk Modal
@onready var open_media_desk_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/OpenMediaDeskButton") as Button
@onready var media_desk_modal: PanelContainer = _get_node_safe("InterfaceLayer/MediaDeskModal") as PanelContainer
@onready var close_media_desk_x_button: Button = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskHeaderHBox/CloseMediaDeskXButton") as Button
@onready var close_media_desk_button: Button = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskActionsHBox/CloseMediaDeskButton") as Button
@onready var media_desk_corruption_label: Label = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskCorruptionHBox/MediaDeskCorruptionLabel") as Label
@onready var media_desk_feedback_label: Label = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskFeedbackLabel") as Label
@onready var pending_stories_vbox: VBoxContainer = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskScroll/PendingStoriesVBox") as VBoxContainer
@onready var empty_pending_stories_label: Label = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskScroll/PendingStoriesVBox/EmptyPendingStoriesLabel") as Label
var media_auto_publish_timer: Timer = null

# Hotline Modal
@onready var hotline_modal: PanelContainer = _get_node_safe("InterfaceLayer/HotlineModal") as PanelContainer
@onready var close_hotline_x_button: Button = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineHeaderHBox/CloseHotlineXButton") as Button
@onready var hotline_status_label: Label = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineStatusLabel") as Label
@onready var hotline_standing_label: Label = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineStandingLabel") as Label
@onready var hotline_desk_button: Button = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineActionsHBox/HotlineDeskButton") as Button
@onready var close_hotline_button: Button = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineActionsHBox/CloseHotlineButton") as Button

# Classified Dossier Modal
@onready var dossier_modal: PanelContainer = _get_node_safe("InterfaceLayer/DossierModal") as PanelContainer
@onready var close_dossier_x_button: Button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierHeaderHBox/CloseDossierXButton") as Button
@onready var dossier_defense_label: Label = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierDefenseLabel") as Label
@onready var dossier_crisis_label: Label = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierCrisisLabel") as Label
@onready var dossier_espionage_label: Label = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierEspionageLabel") as Label
@onready var dossier_desk_button: Button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/DossierDeskButton") as Button
@onready var close_dossier_button: Button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/CloseDossierButton") as Button
@onready var civic_relief_button: Button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/CivicReliefButton") as Button
@onready var austerity_decree_button: Button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/AusterityDecreeButton") as Button

# Enhanced Modern Telemetry Deck and Visual Overlay Bindings
@onready var deck_yield_card: PanelContainer = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckYieldCard") as PanelContainer
@onready var deck_tax_card: PanelContainer = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckTaxCard") as PanelContainer
@onready var deck_capacity_card: PanelContainer = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckCapacityCard") as PanelContainer
@onready var deck_welfare_card: PanelContainer = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckWelfareCard") as PanelContainer
@onready var deck_decisions_card: PanelContainer = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckDecisionsCard") as PanelContainer
@onready var card_objectives: PanelContainer = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives") as PanelContainer
@onready var events_view_all: LinkButton = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardEvents/EventsVBox/EventsHeaderHBox/EventsViewAll") as LinkButton
@onready var top_president_name: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard/PresidentHBox/PresidentVBox/PresidentNameLabel") as Label
@onready var top_president_term: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard/PresidentHBox/PresidentVBox/PresidentTermLabel") as Label
@onready var deck_yield_val: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckYieldCard/YieldCardVBox/YieldVal") as Label
@onready var deck_tax_val: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckTaxCard/TaxCardVBox/TaxVal") as Label
@onready var deck_cap_val: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckCapacityCard/CapCardVBox/CapVal") as Label
@onready var deck_cap_bar: ProgressBar = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckCapacityCard/CapCardVBox/CapBar") as ProgressBar
@onready var deck_welfare_val: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckWelfareCard/WelfareCardVBox/WelfareVal") as Label
@onready var deck_welfare_bar: ProgressBar = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckWelfareCard/WelfareCardVBox/WelfareBar") as ProgressBar
@onready var deck_dec_name1: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckDecisionsCard/DecCardVBox/DecItem1HBox/DecVBox1/DecName1") as Label
@onready var deck_dec_status1: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckDecisionsCard/DecCardVBox/DecItem1HBox/DecVBox1/DecStatus1") as Label
@onready var deck_dec_name2: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckDecisionsCard/DecCardVBox/DecItem2HBox/DecVBox2/DecName2") as Label
@onready var deck_dec_status2: Label = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckDecisionsCard/DecCardVBox/DecItem2HBox/DecVBox2/DecStatus2") as Label
@onready var obj_val1: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem1/ObjItem1HBox/ObjVal1") as Label
@onready var obj_bar1: ProgressBar = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem1/ObjBar1") as ProgressBar
@onready var obj_val2: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem2/ObjItem2HBox/ObjVal2") as Label
@onready var obj_bar2: ProgressBar = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem2/ObjBar2") as ProgressBar
@onready var obj_val3: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem3/ObjItem3HBox/ObjVal3") as Label
@onready var obj_bar3: ProgressBar = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem3/ObjBar3") as ProgressBar
@onready var obj_val4: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem4/ObjItem4HBox/ObjVal4") as Label
@onready var obj_bar4: ProgressBar = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives/ObjVBox/ObjItem4/ObjBar4") as ProgressBar

# Phase 3 Customisation Modal
@onready var customisation_modal: PanelContainer = _get_node_safe("InterfaceLayer/CustomisationModal") as PanelContainer
@onready var close_customisation_x_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationHeaderHBox/CloseCustomisationXButton") as Button
@onready var customisation_treasury_label: Label = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationHeaderHBox/CustomisationTreasuryLabel") as Label
@onready var tab_portraits_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabPortraitsButton") as Button
@onready var tab_desks_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabDesksButton") as Button
@onready var tab_seating_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabSeatingButton") as Button
@onready var tab_walls_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabWallsButton") as Button
@onready var tab_carpets_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabCarpetsButton") as Button
@onready var tab_bookshelves_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabBookshelvesButton") as Button
@onready var tab_artwork_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabArtworkButton") as Button
@onready var catalog_grid: VBoxContainer = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CatalogScroll/CatalogGrid") as VBoxContainer
@onready var customisation_status_label: Label = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/CustomisationStatusLabel") as Label
@onready var save_customisation_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/SaveCustomisationButton") as Button
@onready var reset_customisation_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/ResetCustomisationButton") as Button
@onready var close_customisation_button: Button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/CloseCustomisationButton") as Button

# Phase 3 Purchase Confirmation Modal
@onready var purchase_confirm_modal: PanelContainer = _get_node_safe("InterfaceLayer/PurchaseConfirmModal") as PanelContainer
@onready var purchase_item_name_label: Label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseItemNameLabel") as Label
@onready var purchase_item_desc_label: Label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseItemDescLabel") as Label
@onready var purchase_price_label: Label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchasePriceLabel") as Label
@onready var purchase_approval_label: Label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseApprovalLabel") as Label
@onready var purchase_install_time_label: Label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseInstallTimeLabel") as Label
@onready var purchase_treasury_impact_label: Label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseTreasuryImpactLabel") as Label
@onready var purchase_notice_label: Label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseNoticeLabel") as Label
@onready var confirm_purchase_button: Button = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseActionsHBox/ConfirmPurchaseButton") as Button
@onready var cancel_purchase_button: Button = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseActionsHBox/CancelPurchaseButton") as Button

# Phase 4 Cabinet Appointment Modal References
@onready var cabinet_appointment_modal: PanelContainer = _get_node_safe("InterfaceLayer/CabinetAppointmentModal") as PanelContainer
@onready var close_cabinet_appointment_x_button: Button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentHeaderHBox/CloseCabinetAppointmentXButton") as Button
@onready var appointment_portfolio_label: Label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentPortfolioLabel") as Label
@onready var appointment_current_minister_label: Label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentCurrentMinisterLabel") as Label
@onready var candidate_technocrat_button: Button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetCandidateChoiceHBox/CandidateTechnocratButton") as Button
@onready var candidate_loyalist_button: Button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetCandidateChoiceHBox/CandidateLoyalistButton") as Button
@onready var candidate_dismiss_button: Button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetCandidateChoiceHBox/CandidateDismissButton") as Button
@onready var candidate_preview_name_label: Label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewNameLabel") as Label
@onready var candidate_preview_ratings_label: Label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewRatingsLabel") as Label
@onready var candidate_preview_salary_label: Label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewSalaryLabel") as Label
@onready var candidate_preview_consequences_label: Label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewConsequencesLabel") as Label
@onready var appointment_status_label: Label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentStatusLabel") as Label
@onready var confirm_appointment_button: Button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentActionsHBox/ConfirmAppointmentButton") as Button
@onready var cancel_appointment_button: Button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentActionsHBox/CancelAppointmentButton") as Button

# TopBar Delta Pills
@onready var top_treasury_delta: Control = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTreasury/TreasuryVBox/TreasuryHeaderHBox/TreasuryDelta") as Control
@onready var top_treasury_delta_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTreasury/TreasuryVBox/TreasuryHeaderHBox/TreasuryDelta/TreasuryDeltaLabel") as Label
@onready var top_approval_delta: Control = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardApproval/ApprovalVBox/ApprovalHeaderHBox/ApprovalDelta") as Control
@onready var top_approval_delta_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardApproval/ApprovalVBox/ApprovalHeaderHBox/ApprovalDelta/ApprovalDeltaLabel") as Label
@onready var top_stability_delta: Control = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardStability/StabilityVBox/StabilityHeaderHBox/StabilityDelta") as Control
@onready var top_stability_delta_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardStability/StabilityVBox/StabilityHeaderHBox/StabilityDelta/StabilityDeltaLabel") as Label
@onready var top_economy_delta: Control = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardEconomy/EconomyVBox/EconomyHeaderHBox/EconomyDelta") as Control
@onready var top_economy_delta_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardEconomy/EconomyVBox/EconomyHeaderHBox/EconomyDelta/EconomyDeltaLabel") as Label
@onready var top_capacity_delta: Control = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity/CapacityVBox/CapacityHeaderHBox/CapacityDelta") as Control
@onready var top_capacity_delta_label: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity/CapacityVBox/CapacityHeaderHBox/CapacityDelta/CapacityDeltaLabel") as Label

# Persistent Chat Shortcut & Badge
@onready var chat_shortcut_button: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ChatShortcutButton") as Button
@onready var chat_unread_badge: Control = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ChatShortcutButton/ChatShortcutHBox/ChatUnreadBadge") as Control
@onready var chat_unread_count_label: Label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ChatShortcutButton/ChatShortcutHBox/ChatUnreadBadge/ChatUnreadCountLabel") as Label

# BottomDock 10 Primary Navigation Buttons
@onready var btn_nav_overview: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavOverview") as Button
@onready var btn_nav_government: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavGovernment") as Button
@onready var btn_nav_economy: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavEconomy") as Button
@onready var btn_nav_policy: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavPolicy") as Button
@onready var btn_nav_development: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavDevelopment") as Button
@onready var btn_nav_diplomacy: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavDiplomacy") as Button
@onready var btn_nav_security: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavSecurity") as Button
@onready var btn_nav_messages: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavMessages") as Button
@onready var btn_nav_buffs: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavBuffs") as Button
@onready var btn_nav_command: Button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavCommand") as Button

# LeftDock Constitutional Portfolio Additions: Education, Oil & Gas, Resources
@onready var education_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationHeaderHBox/EducationStatusLabel") as Label
@onready var education_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationMinisterLabel") as Label
@onready var education_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationRatingsLabel") as Label
@onready var education_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationEffectLabel") as Label
@onready var appoint_education_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/AppointEducationButton") as Button

@onready var oil_and_gas_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasHeaderHBox/OilAndGasStatusLabel") as Label
@onready var oil_and_gas_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasMinisterLabel") as Label
@onready var oil_and_gas_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasRatingsLabel") as Label
@onready var oil_and_gas_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasEffectLabel") as Label
@onready var appoint_oil_and_gas_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/AppointOilAndGasButton") as Button

@onready var resources_status_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesHeaderHBox/ResourcesStatusLabel") as Label
@onready var resources_minister_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesMinisterLabel") as Label
@onready var resources_ratings_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesRatingsLabel") as Label
@onready var resources_effect_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesEffectLabel") as Label
@onready var appoint_resources_button: Button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/AppointResourcesButton") as Button

# Press Secretary Bindings
@onready var press_sec_name_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/PressSecNameLabel") as Label
@onready var press_briefing_headline_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/PressBriefingHeadlineLabel") as Label
@onready var press_briefing_summary_label: Label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/PressBriefingSummaryLabel") as Label

# Dynamic Events References
@onready var empty_events_label: Label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardEvents/EventsVBox/EmptyEventsLabel") as Label
@onready var dynamic_events_vbox: VBoxContainer = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardEvents/EventsVBox/DynamicEventsVBox") as VBoxContainer

# Modals
@onready var chat_popup_modal: PanelContainer = _get_node_safe("InterfaceLayer/ChatPopupModal") as PanelContainer
@onready var close_chat_popup_x_button: Button = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatPopupHeader/CloseChatPopupXButton") as Button
@onready var chat_messages_vbox: VBoxContainer = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatPopupScroll/ChatMessagesVBox") as VBoxContainer
@onready var chat_line_edit: LineEdit = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatInputHBox/ChatLineEdit") as LineEdit
@onready var send_chat_button: Button = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatInputHBox/SendChatButton") as Button

@onready var command_centre_modal: PanelContainer = _get_node_safe("InterfaceLayer/CommandCentreModal") as PanelContainer
@onready var close_cmd_x_button: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdHeaderHBox/CloseCmdXButton") as Button

# Military & Security Navigation Tabs
@onready var btn_cmd_tab_forces: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabForces") as Button
@onready var btn_cmd_tab_internal: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabInternal") as Button
@onready var btn_cmd_tab_intel_ai: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabIntelAi") as Button
@onready var btn_cmd_tab_warfare: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabWarfare") as Button

# Views
@onready var cmd_forces_view: VBoxContainer = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView") as VBoxContainer
@onready var cmd_internal_view: VBoxContainer = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView") as VBoxContainer
@onready var cmd_intel_ai_view: VBoxContainer = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView") as VBoxContainer
@onready var cmd_warfare_view: VBoxContainer = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView") as VBoxContainer

# Armed Forces Summary & Branches
@onready var cmd_total_personnel_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdTotalPersonnelLabel") as Label
@onready var cmd_total_equipment_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdTotalEquipmentLabel") as Label
@onready var cmd_composite_readiness_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdCompositeReadinessLabel") as Label
@onready var cmd_total_budget_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdTotalBudgetLabel") as Label

@onready var army_stats_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/ArmyCard/ArmyVBox/ArmyStatsLabel") as Label
@onready var btn_recruit_army: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/ArmyCard/ArmyVBox/ArmyActionsHBox/BtnRecruitArmy") as Button
@onready var btn_procure_army: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/ArmyCard/ArmyVBox/ArmyActionsHBox/BtnProcureArmy") as Button

@onready var navy_stats_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/NavyCard/NavyVBox/NavyStatsLabel") as Label
@onready var btn_recruit_navy: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/NavyCard/NavyVBox/NavyActionsHBox/BtnRecruitNavy") as Button
@onready var btn_procure_navy: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/NavyCard/NavyVBox/NavyActionsHBox/BtnProcureNavy") as Button

@onready var air_stats_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/AirForceCard/AirVBox/AirStatsLabel") as Label
@onready var btn_recruit_air: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/AirForceCard/AirVBox/AirActionsHBox/BtnRecruitAir") as Button
@onready var btn_procure_air: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/AirForceCard/AirVBox/AirActionsHBox/BtnProcureAir") as Button

@onready var army_budget_slider: HSlider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/ArmyBudgetSlider") as HSlider
@onready var army_budget_slider_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/ArmyBudgetSliderLabel") as Label
@onready var navy_budget_slider: HSlider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/NavyBudgetSlider") as HSlider
@onready var navy_budget_slider_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/NavyBudgetSliderLabel") as Label
@onready var air_budget_slider: HSlider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/AirBudgetSlider") as HSlider
@onready var air_budget_slider_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/AirBudgetSliderLabel") as Label
@onready var btn_apply_military_budget: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BtnApplyMilitaryBudget") as Button

# Border & Police View
@onready var border_metrics_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/BorderCard/BorderVBox/BorderMetricsLabel") as Label
@onready var border_status_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/BorderCard/BorderVBox/BorderStatusLabel") as Label
@onready var btn_fund_border: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/BorderCard/BorderVBox/BorderHeaderHBox/BtnFundBorder") as Button

@onready var police_metrics_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/PoliceCard/PoliceVBox/PoliceMetricsLabel") as Label
@onready var police_status_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/PoliceCard/PoliceVBox/PoliceStatusLabel") as Label
@onready var btn_expand_police: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/PoliceCard/PoliceVBox/PoliceHeaderHBox/BtnExpandPolice") as Button

# SIB & Military AI View
@onready var sib_metrics_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/SibCard/SibVBox/SibMetricsLabel") as Label
@onready var sib_status_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/SibCard/SibVBox/SibStatusLabel") as Label
@onready var btn_commission_sib: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/SibCard/SibVBox/SibHeaderHBox/BtnCommissionSib") as Button

@onready var ai_metrics_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/AiCard/AiVBox/AiMetricsLabel") as Label
@onready var ai_threat_feed_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/AiCard/AiVBox/AiThreatFeedLabel") as Label
@onready var btn_upgrade_ai: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/AiCard/AiVBox/AiHeaderHBox/BtnUpgradeAi") as Button

# Warfare & Ops View
@onready var military_readiness_stat_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/MilitaryReadinessStatLabel") as Label
@onready var military_personnel_stat_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/MilitaryPersonnelStatLabel") as Label
@onready var weapons_inventory_stat_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/WeaponsInventoryStatLabel") as Label
@onready var defcon_posture_stat_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/DefconPostureStatLabel") as Label
@onready var target_country_option: OptionButton = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/TargetCountryOption") as OptionButton
@onready var operation_type_option: OptionButton = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/OperationTypeOption") as OptionButton
@onready var troops_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/TroopsSliderHBox/TroopsLabel") as Label
@onready var troops_slider: HSlider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/TroopsSlider") as HSlider
@onready var execute_attack_button: Button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/ExecuteAttackButton") as Button
@onready var cmd_result_label: Label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/CmdResultLabel") as Label

@onready var start_sib_project_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectInvestigativeBureau/SibHBox/StartSibProjectButton") as Button

@onready var development_modal: PanelContainer = _get_node_safe("InterfaceLayer/DevelopmentModal") as PanelContainer
@onready var close_dev_x_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevHeaderHBox/CloseDevXButton") as Button
@onready var uni_requirement_label: Label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectUniversity/UniHBox/UniInfoVBox/UniRequirementLabel") as Label
@onready var ref_requirement_label: Label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRefinery/RefHBox/RefInfoVBox/RefRequirementLabel") as Label
@onready var mine_requirement_label: Label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectMine/MineHBox/MineInfoVBox/MineRequirementLabel") as Label
@onready var start_roads_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRoads/RoadsHBox/StartRoadsButton") as Button
@onready var start_university_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectUniversity/UniHBox/StartUniversityButton") as Button
@onready var start_refinery_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRefinery/RefHBox/StartRefineryButton") as Button
@onready var start_mine_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectMine/MineHBox/StartMineButton") as Button
@onready var start_rail_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRail/RailHBox/StartRailButton") as Button
@onready var start_port_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectPort/PortHBox/StartPortButton") as Button
@onready var start_renewable_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRenewable/RenewableHBox/StartRenewableButton") as Button
@onready var start_hospital_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectHospital/HospHBox/StartHospitalButton") as Button
@onready var start_sez_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectSEZ/SEZHBox/StartSEZButton") as Button
@onready var start_supercomputer_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectSupercomputer/SCHBox/StartSupercomputerButton") as Button
@onready var start_dam_button: Button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectDam/DamHBox/StartDamButton") as Button

@onready var ruling_seats_badge: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberSeatsHBox/RulingSeatsBadge") as Label
@onready var opposition_seats_badge: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberSeatsHBox/OppositionSeatsBadge") as Label
@onready var independent_seats_badge: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberSeatsHBox/IndependentSeatsBadge") as Label
@onready var chamber_status_badge: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberStatusBadge") as Label
@onready var lawmakers_vbox: VBoxContainer = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LawmakersScroll/LawmakersVBox") as VBoxContainer
@onready var top_president_avatar: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard/PresidentHBox/PresidentAvatar") as Label
@onready var top_president_role: Label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard/PresidentHBox/PresidentVBox/PresidentRoleLabel") as Label
@onready var dev_status_label: Label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevStatusLabel") as Label

@onready var policy_modal: PanelContainer = _get_node_safe("InterfaceLayer/PolicyModal") as PanelContainer
@onready var close_pol_x_button: Button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolHeaderHBox/ClosePolXButton") as Button
@onready var bill_title_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillTitleLabel") as Label
@onready var bill_category_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillCategoryLabel") as Label
@onready var bill_positive_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillPositiveLabel") as Label
@onready var bill_negative_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillNegativeLabel") as Label
@onready var bill_principle_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillPrincipleLabel") as Label
@onready var bill_votes_tally_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillVotesTallyLabel") as Label
@onready var propose_bill_button: Button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolActionsHBox/ProposeBillButton") as Button
@onready var vote_bill_button: Button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolActionsHBox/VoteBillButton") as Button
@onready var veto_bill_button: Button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolActionsHBox/VetoBillButton") as Button
@onready var pol_status_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolStatusLabel") as Label

@onready var economy_modal: PanelContainer = _get_node_safe("InterfaceLayer/EconomyModal") as PanelContainer
@onready var close_econ_x_button: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconHeaderHBox/CloseEconXButton") as Button
@onready var governor_name_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/GovernorNameLabel") as Label
@onready var interest_rate_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InterestRateHBox/InterestRateLabel") as Label
@onready var rate_cut_button: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InterestRateHBox/RateCutButton") as Button
@onready var rate_hike_button: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InterestRateHBox/RateHikeButton") as Button
@onready var inflation_rate_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InflationHBox/InflationRateLabel") as Label
@onready var inflation_cost_multiplier_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InflationHBox/InflationCostMultiplierLabel") as Label

@onready var stock_market_name_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockTitleHBox/StockMarketNameLabel") as Label
@onready var stock_market_direction_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockTitleHBox/StockMarketDirectionLabel") as Label
@onready var stock_market_points_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockDetailsHBox/StockMarketPointsLabel") as Label
@onready var stock_market_sentiment_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockDetailsHBox/StockMarketSentimentLabel") as Label
@onready var stock_sectors_container: VBoxContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockSectorsContainer") as VBoxContainer
@onready var stock_drivers_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockDriversLabel") as Label

@onready var foreign_reserves_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexHeaderHBox/ForeignReservesLabel") as Label
@onready var forex_unlock_badge: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexHeaderHBox/ForexUnlockBadge") as Label
@onready var forex_progress_bar: ProgressBar = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexProgressHBox/ForexProgressBar") as ProgressBar
@onready var forex_progress_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexProgressHBox/ForexProgressLabel") as Label
@onready var currency_regime_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/CurrencyRegimeLabel") as Label
@onready var btn_regime_managed: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/BtnRegimeManaged") as Button
@onready var btn_regime_pegged: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/BtnRegimePegged") as Button
@onready var btn_regime_floating: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/BtnRegimeFloating") as Button
@onready var btn_inject_reserves: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ReserveOpsHBox/BtnInjectReserves") as Button
@onready var reserve_amount := get_node_or_null("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ReserveAmount") as SpinBox
@onready var reserve_feedback := get_node_or_null("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ReserveFeedback") as Label
@onready var reserve_pressure := get_node_or_null("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ReservePressure") as Label
@onready var btn_sterilize_reserves: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ReserveOpsHBox/BtnSterilizeReserves") as Button
@onready var forex_intervention_hbox: HBoxContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox") as HBoxContainer
@onready var forex_competitiveness_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox/ForexCompetitivenessLabel") as Label
@onready var btn_defend_currency: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox/BtnDefendCurrency") as Button
@onready var btn_boost_exports: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox/BtnBoostExports") as Button

@onready var budget_revenue_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BudgetSummaryHBox/BudgetRevenueLabel") as Label
@onready var budget_expenditure_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BudgetSummaryHBox/BudgetExpenditureLabel") as Label
@onready var budget_balance_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BudgetSummaryHBox/BudgetBalanceLabel") as Label
@onready var budget_defense_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetDefenseLabel") as Label
@onready var budget_health_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetHealthLabel") as Label
@onready var budget_education_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetEducationLabel") as Label
@onready var budget_infra_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetInfraLabel") as Label
@onready var budget_science_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetScienceLabel") as Label
@onready var btn_rebalance_budget: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BtnRebalanceBudget") as Button
@onready var trade_tariff_hbox: HBoxContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox") as HBoxContainer
@onready var trade_balance_details_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/TradeBalanceDetailsLabel") as Label
@onready var tariff_rate_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/TariffRateLabel") as Label
@onready var btn_tariff_cut: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/BtnTariffCut") as Button
@onready var btn_tariff_hike: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/BtnTariffHike") as Button

@onready var debt_total_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtSummaryHBox/DebtTotalLabel") as Label
@onready var debt_service_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtSummaryHBox/DebtServiceLabel") as Label
@onready var debt_sustainability_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtSustainabilityLabel") as Label
@onready var btn_take_domestic_loan: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtActionsHBox/BtnTakeDomesticLoan") as Button
@onready var btn_take_external_loan: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtActionsHBox/BtnTakeExternalLoan") as Button
@onready var btn_repay_debt: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtActionsHBox/BtnRepayDebt") as Button
@onready var econ_desk_link_button: Button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconDeskLinkButton") as Button
@onready var global_businesses_card: PanelContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard") as PanelContainer
@onready var biz_status_badge: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/BizHeaderHBox/BizStatusBadge") as Label
@onready var biz_metrics_summary_label: Label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/BizMetricsSummaryLabel") as Label
@onready var pending_biz_container: VBoxContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/PendingBizContainer") as VBoxContainer
@onready var operating_biz_container: VBoxContainer = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/OperatingBizContainer") as VBoxContainer

@onready var messages_modal: PanelContainer = _get_node_safe("InterfaceLayer/MessagesModal") as PanelContainer
@onready var close_msg_x_button: Button = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgHeaderHBox/CloseMsgXButton") as Button
@onready var msg_summary_label: Label = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgSummaryLabel") as Label
@onready var btn_msg_filter_all: Button = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterAll") as Button
@onready var btn_msg_filter_legislative: Button = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterLegislative") as Button
@onready var btn_msg_filter_diplomatic: Button = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterDiplomatic") as Button
@onready var btn_msg_filter_executive: Button = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterExecutive") as Button
@onready var emails_list_vbox: VBoxContainer = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/EmailsScroll/EmailsListVBox") as VBoxContainer
@onready var empty_emails_label: Label = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/EmailsScroll/EmailsListVBox/EmptyEmailsLabel") as Label

@onready var legislator_whisper_card: PanelContainer = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LegislatorWhisperCard") as PanelContainer
@onready var legislator_whisper_label: Label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LegislatorWhisperCard/WhisperVBox/LegislatorWhisperLabel") as Label
@onready var btn_open_legislative_dispatches: Button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LegislatorWhisperCard/WhisperVBox/WhisperHeaderHBox/BtnOpenLegislativeDispatches") as Button

var active_message_filter: String = "All"

@onready var buffs_modal: PanelContainer = _get_node_safe("InterfaceLayer/BuffsModal") as PanelContainer
@onready var close_buffs_x_button: Button = _get_node_safe("InterfaceLayer/BuffsModal/BuffsVBox/BuffsHeaderHBox/CloseBuffsXButton") as Button
@onready var buy_buff1_button: Button = _get_node_safe("InterfaceLayer/BuffsModal/BuffsVBox/BuffsScroll/BuffsListVBox/CardBuff1/Buff1HBox/BuyBuff1Button") as Button


# ==============================================================================
# 4. STATE & PERSISTENCE VARIABLES
# ==============================================================================
const DEFAULT_STATE_FILE := "res://presidential_desk_state.json"
const USER_STATE_FILE := "user://presidential_desk_state.json"

var current_state_path: String = DEFAULT_STATE_FILE
var latest_state: Dictionary = {}
var last_modified_time: int = 0
var poll_timer: Timer

# Phase 3 Customisation Tracking
var active_customization: Dictionary = {}
var current_customization_category: String = "portraits"
var pending_purchase_item: Dictionary = {}
var custom_save_path: String = ""

# Phase 4 Cabinet Appointment Tracking
var pending_appointment_request_id: String = ""
var pending_appointment_request_time: int = 0

# Living Feedback & Notification State
const DEFAULT_NOTIFICATION_LEDGER_PATH := "user://executive_office_notifications.json"
const FALLBACK_NOTIFICATION_LEDGER_PATH := "res://client/godot/executive_office_notifications.json"

var notification_save_path: String = ""
var notification_ledger: Dictionary = {
	"read_email_ids": [],
	"read_recommendation_ids": [],
	"inbox_dismissed": false,
	"inbox_seen_decision": "",
	"emails_dismissed": false,
	"updated_at_utc": ""
}

var hotline_badge_dismissed: bool = false
var dossier_badge_dismissed: bool = false
var inbox_badge_dismissed: bool = false

var flag_sway_time: float = 0.0
var flag_sway_amplitude: float = 1.2
var flag_sway_frequency: float = 1.5

var left_dock_pinned: bool = false
var right_dock_pinned: bool = false

# Engagement & Delta Tracking State
var previous_state: Dictionary = {}
var last_session_delta_summary: String = ""
var diplomatic_badge_dismissed: bool = false
var current_diplomatic_proposal: Dictionary = {}
var previous_active_project: String = ""
var previous_completed_projects: String = ""
var project_toast_timer: Timer = null

# Phase 4 Cabinet Appointment Tracking & Honest Simulation Rules
var current_appointment_portfolio: String = "Finance"
var selected_candidate_type: String = "technocrat"
var request_file_override: String = ""

const CANDIDATE_DEFINITIONS := {
	"Finance": {
		"capacity_metric": "Civil Service Quality",
		"technocrat": {
			"name": "Dr. Elena Rostova",
			"competence": 0.90,
			"integrity": 0.90,
			"loyalty": 0.50,
			"experience": 0.85,
			"connections": 0.40,
			"salary": 150000,
			"consequences": "• Public Approval: +1.5%\n• Ruling Party Polling: -3.0% (Discontented party base)\n• Civil Service Quality: 90%\n• High fiscal discipline with reduced factional loyalty."
		},
		"loyalist": {
			"name": "Senator Donald Vance",
			"competence": 0.45,
			"integrity": 0.45,
			"loyalty": 0.95,
			"experience": 0.50,
			"connections": 0.90,
			"salary": 150000,
			"consequences": "• Public Approval: -1.5%\n• Ruling Party Polling: +3.0% (Rallied party base)\n• Civil Service Quality: Capped at 45%\n• Strong legislative loyalty with compromised administrative rigor."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Civil Service Quality: Reverts to emergency baseline (30%)\n• Ministerial salary removed (R 0/mo)\n• Public Approval & Polling: No immediate delta."
		}
	},
	"Interior": {
		"capacity_metric": "Corruption Control",
		"technocrat": {
			"name": "Dr. Alistair Finch",
			"competence": 0.90,
			"integrity": 0.90,
			"loyalty": 0.50,
			"experience": 0.85,
			"connections": 0.40,
			"salary": 150000,
			"consequences": "• Public Approval: +1.5%\n• Ruling Party Polling: -3.0% (Discontented party base)\n• Corruption Control: 90%\n• Strict rule of law enforcement with lower political deference."
		},
		"loyalist": {
			"name": "Party Whip Thomas Sterling",
			"competence": 0.45,
			"integrity": 0.45,
			"loyalty": 0.95,
			"experience": 0.50,
			"connections": 0.90,
			"salary": 150000,
			"consequences": "• Public Approval: -1.5%\n• Ruling Party Polling: +3.0% (Rallied party base)\n• Corruption Control: Capped at 45%\n• High domestic security loyalty with compromised anti-corruption enforcement."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Corruption Control: Reverts to emergency baseline (30%)\n• Ministerial salary removed (R 0/mo)\n• Public Approval & Polling: No immediate delta."
		}
	},
	"Infrastructure": {
		"capacity_metric": "Infrastructure Condition",
		"technocrat": {
			"name": "Eng. Marcus Bennett",
			"competence": 0.90,
			"integrity": 0.90,
			"loyalty": 0.50,
			"experience": 0.85,
			"connections": 0.40,
			"salary": 150000,
			"consequences": "• Public Approval: +1.5%\n• Ruling Party Polling: -3.0% (Discontented party base)\n• Infrastructure Condition: 85% (Competence 90%, Experience 85%)\n• Expert engineering oversight with lower political patronage."
		},
		"loyalist": {
			"name": "Alderman Gregory Cross",
			"competence": 0.45,
			"integrity": 0.45,
			"loyalty": 0.95,
			"experience": 0.50,
			"connections": 0.90,
			"salary": 150000,
			"consequences": "• Public Approval: -1.5%\n• Ruling Party Polling: +3.0% (Rallied party base)\n• Infrastructure Condition: Capped at 45%\n• High political patronage with compromised engineering standards."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Infrastructure Condition: Reverts to emergency baseline (30%)\n• Ministerial salary removed (R 0/mo)\n• Public Approval & Polling: No immediate delta."
		}
	},
	"Education": {
		"capacity_metric": "Educational Quality",
		"technocrat": {
			"name": "Dr. Beatrice Ward",
			"competence": 0.92,
			"integrity": 0.90,
			"loyalty": 0.50,
			"experience": 0.85,
			"connections": 0.40,
			"salary": 150000,
			"consequences": "• Required to construct National University.\n• Boosts academic innovation and research rate.\n• Meritocratic administration."
		},
		"loyalist": {
			"name": "Director Marcus Cole",
			"competence": 0.50,
			"integrity": 0.50,
			"loyalty": 0.92,
			"experience": 0.55,
			"connections": 0.88,
			"salary": 150000,
			"consequences": "• Required to construct National University.\n• High party alignment with moderate educational rigor."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Prevents initiation of National University projects.\n• Ministerial salary removed."
		}
	},
	"OilAndGas": {
		"capacity_metric": "Energy & Petrochemical Yield",
		"technocrat": {
			"name": "Eng. Tariq Al-Mansoor",
			"competence": 0.94,
			"integrity": 0.88,
			"loyalty": 0.45,
			"experience": 0.90,
			"connections": 0.50,
			"salary": 180000,
			"consequences": "• Required to construct Sovereign Petrochemical Refinery.\n• Maximizes refinery throughput and energy reserves."
		},
		"loyalist": {
			"name": "Chief Executive Victor Sterling",
			"competence": 0.48,
			"integrity": 0.45,
			"loyalty": 0.95,
			"experience": 0.50,
			"connections": 0.92,
			"salary": 180000,
			"consequences": "• Required to construct Sovereign Petrochemical Refinery.\n• Party patronage and strategic loyalty."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Prevents initiation of National Refinery projects.\n• Ministerial salary removed."
		}
	},
	"Resources": {
		"capacity_metric": "Mineral & Resource Extraction",
		"technocrat": {
			"name": "Dr. Nathaniel Vance",
			"competence": 0.90,
			"integrity": 0.90,
			"loyalty": 0.48,
			"experience": 0.86,
			"connections": 0.45,
			"salary": 160000,
			"consequences": "• Required to construct Strategic Mineral & Resource Mine.\n• Optimizes national mining output and resource exports."
		},
		"loyalist": {
			"name": "Commissioner James Kelly",
			"competence": 0.46,
			"integrity": 0.48,
			"loyalty": 0.94,
			"experience": 0.52,
			"connections": 0.90,
			"salary": 160000,
			"consequences": "• Required to construct Strategic Mineral & Resource Mine.\n• Political alignment with resource workers union."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Prevents initiation of Strategic Mine projects.\n• Ministerial salary removed."
		}
	},
	"Defense": {
		"capacity_metric": "Military Readiness",
		"technocrat": {
			"name": "General Sean Vance",
			"competence": 0.90,
			"integrity": 0.90,
			"loyalty": 0.50,
			"experience": 0.85,
			"connections": 0.40,
			"salary": 160000,
			"consequences": "• Public Approval: +1.5%\n• Ruling Party Polling: -3.0%\n• Defense Readiness: 90%\n• Professional military doctrine and strategic deterrence."
		},
		"loyalist": {
			"name": "Colonel Donald Briggs",
			"competence": 0.45,
			"integrity": 0.45,
			"loyalty": 0.95,
			"experience": 0.50,
			"connections": 0.90,
			"salary": 160000,
			"consequences": "• Public Approval: -1.5%\n• Ruling Party Polling: +3.0%\n• Defense Readiness: Capped at 45%\n• Strong armed forces loyalty to executive leadership."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Defense Readiness: Reverts to emergency baseline (30%)\n• Ministerial salary removed."
		}
	},
	"ForeignAffairs": {
		"capacity_metric": "Diplomatic Standing",
		"technocrat": {
			"name": "Ambassador Nadia Al-Mansoor",
			"competence": 0.90,
			"integrity": 0.90,
			"loyalty": 0.50,
			"experience": 0.85,
			"connections": 0.40,
			"salary": 150000,
			"consequences": "• Public Approval: +1.5%\n• Ruling Party Polling: -3.0%\n• Diplomatic Influence: 90%\n• Enhanced bilateral accord success and global prestige."
		},
		"loyalist": {
			"name": "Consul Perry Vance",
			"competence": 0.45,
			"integrity": 0.45,
			"loyalty": 0.95,
			"experience": 0.50,
			"connections": 0.90,
			"salary": 150000,
			"consequences": "• Public Approval: -1.5%\n• Ruling Party Polling: +3.0%\n• Diplomatic Influence: Capped at 45%\n• Uncompromising defense of party foreign policy line."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Diplomatic Influence: Reverts to neutral baseline (30%)\n• Ministerial salary removed."
		}
	},
	"Health": {
		"capacity_metric": "Public Healthcare Quality",
		"technocrat": {
			"name": "Dr. Miriam Osei",
			"competence": 0.90,
			"integrity": 0.90,
			"loyalty": 0.50,
			"experience": 0.85,
			"connections": 0.40,
			"salary": 150000,
			"consequences": "• Public Approval: +1.5%\n• Ruling Party Polling: -3.0%\n• Healthcare Quality: 90%\n• Robust epidemic response and clinic infrastructure."
		},
		"loyalist": {
			"name": "Director Kyle Henderson",
			"competence": 0.45,
			"integrity": 0.45,
			"loyalty": 0.95,
			"experience": 0.50,
			"connections": 0.90,
			"salary": 150000,
			"consequences": "• Public Approval: -1.5%\n• Ruling Party Polling: +3.0%\n• Healthcare Quality: Capped at 45%\n• Direct executive control over national health board."
		},
		"dismiss": {
			"name": "Vacate Portfolio (Dismiss Minister)",
			"competence": 0.0,
			"integrity": 0.0,
			"loyalty": 0.0,
			"experience": 0.0,
			"connections": 0.0,
			"salary": 0,
			"consequences": "• Healthcare Quality: Reverts to baseline (30%)\n• Ministerial salary removed."
		}
	}
}

var session_briefing_timer: Timer = null
var dock_flash_timer: Timer = null
var flashing_dock: PanelContainer = null

func _get_node_safe(path: String) -> Node:
	var n := get_node_or_null(path)
	if n == null:
		var node_name := path.get_file()
		n = find_child(node_name, true, false)
	return n

func _init_controls() -> void:
	if office_environment == null:
		office_environment = _get_node_safe("OfficeEnvironment") as Control
	if room_backdrop == null:
		room_backdrop = _get_node_safe("OfficeEnvironment/RoomBackdrop") as Control
	if wall_backdrop == null:
		wall_backdrop = _get_node_safe("OfficeEnvironment/RoomBackdrop/WallBackdrop") as ColorRect
	if molding_strip == null:
		molding_strip = _get_node_safe("OfficeEnvironment/RoomBackdrop/MoldingStrip") as ColorRect
	if floor_backdrop == null:
		floor_backdrop = _get_node_safe("OfficeEnvironment/RoomBackdrop/FloorBackdrop") as ColorRect

	if office_carpet == null:
		office_carpet = _get_node_safe("OfficeEnvironment/OfficeCarpet") as PanelContainer
	if ceiling_lighting == null:
		ceiling_lighting = _get_node_safe("OfficeEnvironment/CeilingLighting") as Control
	if chandelier_label == null:
		chandelier_label = _get_node_safe("OfficeEnvironment/CeilingLighting/ChandelierLabel") as Label

	if bookshelves_and_decor == null:
		bookshelves_and_decor = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor") as Control
	if bookshelf_visual == null:
		bookshelf_visual = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor/BookshelfVisual") as PanelContainer
	if bookshelf_icon_label == null:
		bookshelf_icon_label = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor/BookshelfVisual/BookshelfVBox/BookshelfIconLabel") as Label
	if bookshelf_label == null:
		bookshelf_label = _get_node_safe("OfficeEnvironment/BookshelvesAndDecor/BookshelfVisual/BookshelfVBox/BookshelfLabel") as Label

	if artwork_and_gifts == null:
		artwork_and_gifts = _get_node_safe("OfficeEnvironment/ArtworkAndGifts") as Control
	if artwork_visual == null:
		artwork_visual = _get_node_safe("OfficeEnvironment/ArtworkAndGifts/ArtworkVisual") as PanelContainer
	if artwork_icon_label == null:
		artwork_icon_label = _get_node_safe("OfficeEnvironment/ArtworkAndGifts/ArtworkVisual/ArtworkVBox/ArtworkIconLabel") as Label
	if artwork_label == null:
		artwork_label = _get_node_safe("OfficeEnvironment/ArtworkAndGifts/ArtworkVisual/ArtworkVBox/ArtworkLabel") as Label

	if visitor_seating == null:
		visitor_seating = _get_node_safe("OfficeEnvironment/VisitorSeating") as Control
	if visitor_table == null:
		visitor_table = _get_node_safe("OfficeEnvironment/VisitorSeating/VisitorTable") as PanelContainer
	if visitor_chair1 == null:
		visitor_chair1 = _get_node_safe("OfficeEnvironment/VisitorSeating/VisitorChair1") as PanelContainer
	if visitor_chair2 == null:
		visitor_chair2 = _get_node_safe("OfficeEnvironment/VisitorSeating/VisitorChair2") as PanelContainer

	if capital_window == null:
		capital_window = _get_node_safe("OfficeEnvironment/CapitalWindow") as Control
	if city_scenery == null:
		city_scenery = _get_node_safe("OfficeEnvironment/CapitalWindow/CityScenery") as Control
	if window_frame == null:
		window_frame = _get_node_safe("OfficeEnvironment/CapitalWindow/WindowFrame") as Control
	if window_button == null:
		window_button = _get_node_safe("OfficeEnvironment/CapitalWindow/WindowButton") as Button
	if active_project_marker_button == null:
		active_project_marker_button = _get_node_safe("OfficeEnvironment/CapitalWindow/ActiveProjectMarkerButton") as Button
	if completed_project_marker_button == null:
		completed_project_marker_button = _get_node_safe("OfficeEnvironment/CapitalWindow/CompletedProjectMarkerButton") as Button

	if country_flag == null:
		country_flag = _get_node_safe("OfficeEnvironment/CountryFlag") as Control
	if flag_pole == null:
		flag_pole = _get_node_safe("OfficeEnvironment/CountryFlag/FlagPole") as Control
	if flag_banner == null:
		flag_banner = _get_node_safe("OfficeEnvironment/CountryFlag/FlagBanner") as Control
	if flag_emblem_label == null:
		flag_emblem_label = _get_node_safe("OfficeEnvironment/CountryFlag/FlagBanner/FlagEmblemLabel") as Label

	if presidential_portrait == null:
		presidential_portrait = _get_node_safe("OfficeEnvironment/PresidentialPortrait") as Control
	if portrait_frame == null:
		portrait_frame = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame") as Control
	if portrait_canvas == null:
		portrait_canvas = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame/PortraitCanvas") as Control
	if portrait_icon_label == null:
		portrait_icon_label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame/PortraitCanvas/PortraitVBox/PortraitIconLabel") as Label
	if portrait_placeholder_label == null:
		portrait_placeholder_label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitFrame/PortraitCanvas/PortraitVBox/PortraitPlaceholderLabel") as Label
	if portrait_name_label == null:
		portrait_name_label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/Plaque/PortraitNameLabel") as Label
	if portrait_party_label == null:
		portrait_party_label = _get_node_safe("OfficeEnvironment/PresidentialPortrait/Plaque/PortraitPartyLabel") as Label
	if portrait_button == null:
		portrait_button = _get_node_safe("OfficeEnvironment/PresidentialPortrait/PortraitButton") as Button

	if executive_desk == null:
		executive_desk = _get_node_safe("OfficeEnvironment/ExecutiveDesk") as Control
	if presidential_chair == null:
		presidential_chair = _get_node_safe("OfficeEnvironment/ExecutiveDesk/PresidentialChair") as PanelContainer
	if desk_surface == null:
		desk_surface = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DeskSurface") as Control
	if desk_blotter == null:
		desk_blotter = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DeskBlotter") as Control
	if blotter_button == null:
		blotter_button = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DeskBlotter/BlotterButton") as Button
	if hotline_phone == null:
		hotline_phone = _get_node_safe("OfficeEnvironment/ExecutiveDesk/HotlinePhoneButton") as Button
	if hotline_badge == null:
		hotline_badge = _get_node_safe("OfficeEnvironment/ExecutiveDesk/HotlinePhoneButton/HotlineNotificationBadge") as Control
	if hotline_badge_label == null:
		hotline_badge_label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/HotlinePhoneButton/HotlineNotificationBadge/HotlineBadgeLabel") as Label
	if intelligence_dossier == null:
		intelligence_dossier = _get_node_safe("OfficeEnvironment/ExecutiveDesk/IntelligenceDossierButton") as Button
	if dossier_badge == null:
		dossier_badge = _get_node_safe("OfficeEnvironment/ExecutiveDesk/IntelligenceDossierButton/DossierNotificationBadge") as Control
	if dossier_badge_label == null:
		dossier_badge_label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/IntelligenceDossierButton/DossierNotificationBadge/DossierBadgeLabel") as Label
	if executive_inbox == null:
		executive_inbox = _get_node_safe("OfficeEnvironment/ExecutiveDesk/ExecutiveInboxButton") as Button
	if inbox_badge == null:
		inbox_badge = _get_node_safe("OfficeEnvironment/ExecutiveDesk/ExecutiveInboxButton/InboxNotificationBadge") as Control
	if inbox_badge_label == null:
		inbox_badge_label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/ExecutiveInboxButton/InboxNotificationBadge/InboxBadgeLabel") as Label
	if diplomatic_folder == null:
		diplomatic_folder = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DiplomaticFolderButton") as Button
	if diplomatic_badge == null:
		diplomatic_badge = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DiplomaticFolderButton/DiplomaticNotificationBadge") as Control
	if diplomatic_badge_label == null:
		diplomatic_badge_label = _get_node_safe("OfficeEnvironment/ExecutiveDesk/DiplomaticFolderButton/DiplomaticNotificationBadge/DiplomaticBadgeLabel") as Label
	if presidential_seal == null:
		presidential_seal = _get_node_safe("OfficeEnvironment/ExecutiveDesk/PresidentialSeal") as Control

	if interface_layer == null:
		interface_layer = _get_node_safe("InterfaceLayer") as Control

	if top_bar == null:
		top_bar = _get_node_safe("InterfaceLayer/TopBar") as PanelContainer
	if country_label == null:
		country_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CountryLabel") as Label
	if president_card == null:
		president_card = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard") as PanelContainer
	if card_treasury == null:
		card_treasury = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTreasury") as PanelContainer
	if card_approval == null:
		card_approval = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardApproval") as PanelContainer
	if card_stability == null:
		card_stability = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardStability") as PanelContainer
	if card_business_confidence == null:
		card_business_confidence = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardBusinessConfidence") as PanelContainer
	if business_confidence_label == null:
		business_confidence_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardBusinessConfidence/BusinessConfidenceVBox/BusinessConfidenceLabel") as Label
	if card_corruption == null:
		card_corruption = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption") as PanelContainer
	if corruption_label == null:
		corruption_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption/CorruptionVBox/CorruptionLabel") as Label
	if corruption_delta == null:
		corruption_delta = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption/CorruptionVBox/CorruptionHeaderHBox/CorruptionDelta") as PanelContainer
	if corruption_delta_label == null:
		corruption_delta_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCorruption/CorruptionVBox/CorruptionHeaderHBox/CorruptionDelta/CorruptionDeltaLabel") as Label
	if card_economy == null:
		card_economy = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardEconomy") as PanelContainer
	if simulation_time_label == null:
		card_yield = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardYield") as PanelContainer
		card_tax = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTax") as PanelContainer
		card_capacity_top = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity") as PanelContainer
		yield_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardYield/YieldVBox/YieldLabel") as Label
		tax_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTax/TaxVBox/TaxLabel") as Label
		capacity_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity/CapacityVBox/CapacityLabel") as Label
		office_flag_banner = _get_node_safe("OfficeEnvironment/CountryFlag/FlagBanner") as Control
		simulation_time_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SimulationTimeLabel") as Label
	if speed_pause_btn == null:
		speed_pause_btn = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SpeedHBox/SpeedPauseBtn") as Button
	if speed_play_btn == null:
		speed_play_btn = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SpeedHBox/SpeedPlayBtn") as Button
	if speed_fast_btn == null:
		speed_fast_btn = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TimeSection/SpeedHBox/SpeedFastBtn") as Button
	if treasury_label == null:
		treasury_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/TreasuryLabel") as Label
	if approval_label == null:
		approval_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/ApprovalLabel") as Label
	if stability_label == null:
		stability_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/StabilityLabel") as Label
	if defcon_label == null:
		defcon_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/DefconLabel") as Label
	if switch_to_desk_button == null:
		switch_to_desk_button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/SwitchToDeskButton") as Button
	if sign_out_button == null:
		sign_out_button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/SignOutButton") as Button
	if refresh_button == null:
		refresh_button = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/RefreshButton") as Button

	if nav_bar_panel == null:
		nav_bar_panel = _get_node_safe("InterfaceLayer/NavBarPanel") as PanelContainer
	if nav_overview_button == null:
		nav_overview_button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavOverviewButton") as Button
	if nav_cabinet_button == null:
		nav_cabinet_button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavCabinetButton") as Button
	if nav_economy_button == null:
		nav_economy_button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavEconomyButton") as Button
	if nav_campaign_button == null:
		nav_campaign_button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavCampaignButton") as Button
	if nav_diplomacy_button == null:
		nav_diplomacy_button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavDiplomacyButton") as Button
	if nav_briefings_button == null:
		nav_briefings_button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavBriefingsButton") as Button
	if nav_customise_button == null:
		nav_customise_button = _get_node_safe("InterfaceLayer/NavBarPanel/NavBarHBox/NavCustomiseButton") as Button

	if left_dock == null:
		left_dock = _get_node_safe("InterfaceLayer/LeftDock") as PanelContainer
	if toggle_left_dock_button == null:
		toggle_left_dock_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockHeader/ToggleLeftDockButton") as Button
	if cabinet_summary_label == null:
		cabinet_summary_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetSummaryLabel") as Label
	if civil_service_label == null:
		civil_service_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CivilServiceLabel") as Label
	if corruption_control_label == null:
		corruption_control_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CorruptionControlLabel") as Label
	if ruling_party_label == null:
		ruling_party_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/RulingPartyLabel") as Label
	if polling_support_label == null:
		polling_support_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PollingSupportLabel") as Label
	if open_cabinet_button == null:
		open_cabinet_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/OpenCabinetButton") as Button

	if right_dock == null:
		right_dock = _get_node_safe("InterfaceLayer/RightDock") as PanelContainer
	if toggle_right_dock_button == null:
		toggle_right_dock_button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockHeader/ToggleRightDockButton") as Button
	if military_readiness_label == null:
		military_readiness_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/MilitaryReadinessLabel") as Label
	if active_crisis_label == null:
		active_crisis_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/ActiveCrisisLabel") as Label
	if gdp_label == null:
		gdp_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/GdpLabel") as Label
	if offline_briefing_label == null:
		offline_briefing_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/OfflineBriefingLabel") as Label
	if open_diplomacy_button == null:
		open_diplomacy_button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/OpenDiplomacyButton") as Button

	if bottom_dock == null:
		bottom_dock = _get_node_safe("InterfaceLayer/BottomDock") as PanelContainer
	if status_ticker_label == null:
		status_ticker_label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/StatusTickerLabel") as Label
	if active_project_label == null:
		active_project_label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ActiveProjectLabel") as Label
	if open_projects_button == null:
		open_projects_button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/OpenProjectsButton") as Button
	if state_status_label == null:
		state_status_label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/StateStatusLabel") as Label

	if modal_backdrop == null:
		modal_backdrop = _get_node_safe("InterfaceLayer/ModalBackdrop") as ColorRect
	if briefing_modal == null:
		briefing_modal = _get_node_safe("InterfaceLayer/BriefingModal") as PanelContainer
	if close_briefing_x_button == null:
		close_briefing_x_button = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingHeaderHBox/CloseBriefingXButton") as Button
	if briefing_active_project_label == null:
		briefing_active_project_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingActiveProjectLabel") as Label
	if briefing_decisions_label == null:
		briefing_decisions_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingDecisionsLabel") as Label
	if briefing_crisis_label == null:
		briefing_crisis_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingCrisisLabel") as Label
	if briefing_capacity_label == null:
		briefing_capacity_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingCapacityLabel") as Label
	if briefing_fiscal_label == null:
		briefing_fiscal_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingFiscalLabel") as Label
	if briefing_defense_label == null:
		briefing_defense_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingDefenseLabel") as Label
	if briefing_offline_label == null:
		briefing_offline_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingOfflineLabel") as Label
	if briefing_unsupported_label == null:
		briefing_unsupported_label = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox/BriefingUnsupportedLabel") as Label
	if briefing_desk_button == null:
		briefing_desk_button = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingActionsHBox/BriefingDeskButton") as Button
	if close_briefing_button == null:
		close_briefing_button = _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingActionsHBox/CloseBriefingButton") as Button

	if hotline_modal == null:
		hotline_modal = _get_node_safe("InterfaceLayer/HotlineModal") as PanelContainer
	if close_hotline_x_button == null:
		close_hotline_x_button = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineHeaderHBox/CloseHotlineXButton") as Button
	if hotline_status_label == null:
		hotline_status_label = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineStatusLabel") as Label
	if hotline_standing_label == null:
		hotline_standing_label = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineStandingLabel") as Label
	if hotline_desk_button == null:
		hotline_desk_button = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineActionsHBox/HotlineDeskButton") as Button
	if close_hotline_button == null:
		close_hotline_button = _get_node_safe("InterfaceLayer/HotlineModal/HotlineVBox/HotlineActionsHBox/CloseHotlineButton") as Button

	if dossier_modal == null:
		dossier_modal = _get_node_safe("InterfaceLayer/DossierModal") as PanelContainer
	if close_dossier_x_button == null:
		close_dossier_x_button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierHeaderHBox/CloseDossierXButton") as Button
	if dossier_defense_label == null:
		dossier_defense_label = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierDefenseLabel") as Label
	if dossier_crisis_label == null:
		dossier_crisis_label = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierCrisisLabel") as Label
	if dossier_espionage_label == null:
		dossier_espionage_label = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierEspionageLabel") as Label
	if dossier_desk_button == null:
		dossier_desk_button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/DossierDeskButton") as Button
	if close_dossier_button == null:
		close_dossier_button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/CloseDossierButton") as Button

	if customisation_modal == null:
		customisation_modal = _get_node_safe("InterfaceLayer/CustomisationModal") as PanelContainer
	if close_customisation_x_button == null:
		close_customisation_x_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationHeaderHBox/CloseCustomisationXButton") as Button
	if customisation_treasury_label == null:
		customisation_treasury_label = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationHeaderHBox/CustomisationTreasuryLabel") as Label
	if tab_portraits_button == null:
		tab_portraits_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabPortraitsButton") as Button
	if tab_desks_button == null:
		tab_desks_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabDesksButton") as Button
	if tab_seating_button == null:
		tab_seating_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabSeatingButton") as Button
	if tab_walls_button == null:
		tab_walls_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabWallsButton") as Button
	if tab_carpets_button == null:
		tab_carpets_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabCarpetsButton") as Button
	if tab_bookshelves_button == null:
		tab_bookshelves_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabBookshelvesButton") as Button
	if tab_artwork_button == null:
		tab_artwork_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CategoryTabBarScroll/CategoryTabBarHBox/TabArtworkButton") as Button
	if catalog_grid == null:
		catalog_grid = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CatalogScroll/CatalogGrid") as VBoxContainer
	if customisation_status_label == null:
		customisation_status_label = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/CustomisationStatusLabel") as Label
	if save_customisation_button == null:
		save_customisation_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/SaveCustomisationButton") as Button
	if reset_customisation_button == null:
		reset_customisation_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/ResetCustomisationButton") as Button
	if close_customisation_button == null:
		close_customisation_button = _get_node_safe("InterfaceLayer/CustomisationModal/CustomisationVBox/CustomisationFooterHBox/CloseCustomisationButton") as Button

	if purchase_confirm_modal == null:
		purchase_confirm_modal = _get_node_safe("InterfaceLayer/PurchaseConfirmModal") as PanelContainer
	if purchase_item_name_label == null:
		purchase_item_name_label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseItemNameLabel") as Label
	if purchase_item_desc_label == null:
		purchase_item_desc_label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseItemDescLabel") as Label
	if purchase_price_label == null:
		purchase_price_label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchasePriceLabel") as Label
	if purchase_approval_label == null:
		purchase_approval_label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseApprovalLabel") as Label
	if purchase_install_time_label == null:
		purchase_install_time_label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseInstallTimeLabel") as Label
	if purchase_treasury_impact_label == null:
		purchase_treasury_impact_label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseTreasuryImpactLabel") as Label
	if purchase_notice_label == null:
		purchase_notice_label = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseNoticeLabel") as Label
	if confirm_purchase_button == null:
		confirm_purchase_button = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseActionsHBox/ConfirmPurchaseButton") as Button
	if cancel_purchase_button == null:
		cancel_purchase_button = _get_node_safe("InterfaceLayer/PurchaseConfirmModal/PurchaseConfirmVBox/PurchaseActionsHBox/CancelPurchaseButton") as Button

	if session_briefing_toast == null:
		session_briefing_toast = _get_node_safe("InterfaceLayer/SessionBriefingToast") as PanelContainer
	if session_briefing_title == null:
		session_briefing_title = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/ToastHeader/SessionBriefingTitle") as Label
	if dismiss_briefing_toast_button == null:
		dismiss_briefing_toast_button = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/ToastHeader/DismissBriefingToastButton") as Button
	if session_briefing_metrics_label == null:
		session_briefing_metrics_label = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/SessionBriefingMetricsLabel") as Label
	if session_briefing_status_label == null:
		session_briefing_status_label = _get_node_safe("InterfaceLayer/SessionBriefingToast/ToastVBox/SessionBriefingStatusLabel") as Label

	# Phase 4 Left Dock Portfolio Lookups
	if cabinet_scroll == null:
		cabinet_scroll = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll") as ScrollContainer
	if cabinet_portfolios_vbox == null:
		cabinet_portfolios_vbox = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox") as VBoxContainer

	# Finance
	if finance_card == null:
		finance_card = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance") as Control
	if finance_status_label == null:
		finance_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceHeaderHBox/FinanceStatusLabel") as Label
	if finance_minister_label == null:
		finance_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceMinisterLabel") as Label
	if finance_ratings_label == null:
		finance_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceRatingsLabel") as Label
	if finance_effect_label == null:
		finance_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceEffectLabel") as Label
	if appoint_finance_button == null:
		appoint_finance_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/AppointFinanceButton") as Button

	# Defense
	if defense_card == null:
		defense_card = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense") as Control
	if defense_status_label == null:
		defense_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseHeaderHBox/DefenseStatusLabel") as Label
	if defense_minister_label == null:
		defense_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseMinisterLabel") as Label
	if defense_ratings_label == null:
		defense_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseRatingsLabel") as Label
	if defense_effect_label == null:
		defense_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/DefenseEffectLabel") as Label

	# Foreign Affairs
	if foreign_affairs_card == null:
		foreign_affairs_card = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs") as Control
	if foreign_affairs_status_label == null:
		foreign_affairs_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsHeaderHBox/ForeignAffairsStatusLabel") as Label
	if foreign_affairs_minister_label == null:
		foreign_affairs_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsMinisterLabel") as Label
	if foreign_affairs_ratings_label == null:
		foreign_affairs_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsRatingsLabel") as Label
	if foreign_affairs_effect_label == null:
		foreign_affairs_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/ForeignAffairsEffectLabel") as Label

	# Interior
	if interior_card == null:
		interior_card = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior") as Control
	if interior_status_label == null:
		interior_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorHeaderHBox/InteriorStatusLabel") as Label
	if interior_minister_label == null:
		interior_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorMinisterLabel") as Label
	if interior_ratings_label == null:
		interior_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorRatingsLabel") as Label
	if interior_effect_label == null:
		interior_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorEffectLabel") as Label
	if appoint_interior_button == null:
		appoint_interior_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/AppointInteriorButton") as Button

	# Health
	if health_card == null:
		health_card = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health") as Control
	if health_status_label == null:
		health_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthHeaderHBox/HealthStatusLabel") as Label
	if health_minister_label == null:
		health_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthMinisterLabel") as Label
	if health_ratings_label == null:
		health_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthRatingsLabel") as Label
	if health_effect_label == null:
		health_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/HealthEffectLabel") as Label

	# Infrastructure
	if infrastructure_card == null:
		infrastructure_card = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure") as Control
	if infrastructure_status_label == null:
		infrastructure_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureHeaderHBox/InfrastructureStatusLabel") as Label
	if infrastructure_minister_label == null:
		infrastructure_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureMinisterLabel") as Label
	if infrastructure_ratings_label == null:
		infrastructure_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureRatingsLabel") as Label
	if infrastructure_effect_label == null:
		infrastructure_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureEffectLabel") as Label
	if appoint_infrastructure_button == null:
		appoint_infrastructure_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/AppointInfrastructureButton") as Button

	# Phase 4 Cabinet Appointment Modal Lookups
	if cabinet_appointment_modal == null:
		cabinet_appointment_modal = _get_node_safe("InterfaceLayer/CabinetAppointmentModal") as PanelContainer
	if close_cabinet_appointment_x_button == null:
		close_cabinet_appointment_x_button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentHeaderHBox/CloseCabinetAppointmentXButton") as Button
	if appointment_portfolio_label == null:
		appointment_portfolio_label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentPortfolioLabel") as Label
	if appointment_current_minister_label == null:
		appointment_current_minister_label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentCurrentMinisterLabel") as Label
	if candidate_technocrat_button == null:
		candidate_technocrat_button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetCandidateChoiceHBox/CandidateTechnocratButton") as Button
	if candidate_loyalist_button == null:
		candidate_loyalist_button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetCandidateChoiceHBox/CandidateLoyalistButton") as Button
	if candidate_dismiss_button == null:
		candidate_dismiss_button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetCandidateChoiceHBox/CandidateDismissButton") as Button
	if candidate_preview_name_label == null:
		candidate_preview_name_label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewNameLabel") as Label
	if candidate_preview_ratings_label == null:
		candidate_preview_ratings_label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewRatingsLabel") as Label
	if candidate_preview_salary_label == null:
		candidate_preview_salary_label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewSalaryLabel") as Label
	if candidate_preview_consequences_label == null:
		candidate_preview_consequences_label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CandidatePreviewCard/CandidatePreviewVBox/CandidatePreviewConsequencesLabel") as Label
	if appointment_status_label == null:
		appointment_status_label = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentStatusLabel") as Label
	if confirm_appointment_button == null:
		confirm_appointment_button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentActionsHBox/ConfirmAppointmentButton") as Button
	if cancel_appointment_button == null:
		cancel_appointment_button = _get_node_safe("InterfaceLayer/CabinetAppointmentModal/CabinetAppointmentVBox/CabinetAppointmentActionsHBox/CancelAppointmentButton") as Button

	# Active Ministerial Appointment Timer Card Lookups
	if appointment_timer_card == null:
		appointment_timer_card = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard") as PanelContainer
	if appointment_timer_badge == null:
		appointment_timer_badge = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentTimerHeaderHBox/AppointmentTimerBadge") as Label
	if appointment_progress_bar == null:
		appointment_progress_bar = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentProgressBar") as ProgressBar
	if appointment_details_label == null:
		appointment_details_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentDetailsLabel") as Label
	if appointment_lock_notice_label == null:
		appointment_lock_notice_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/AppointmentTimerCard/AppointmentTimerVBox/AppointmentLockNoticeLabel") as Label

	# Ongoing Expenses Card Lookups
	if ongoing_expenses_card == null:
		ongoing_expenses_card = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard") as PanelContainer
	if ongoing_expenses_total_label == null:
		ongoing_expenses_total_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesHeaderHBox/OngoingExpensesTotalLabel") as Label
	if salaries_expense_label == null:
		salaries_expense_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesGrid/SalariesExpenseLabel") as Label
	if governance_expense_label == null:
		governance_expense_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesGrid/GovernanceExpenseLabel") as Label
	if maintenance_expense_label == null:
		maintenance_expense_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/OngoingExpensesCard/OngoingExpensesVBox/OngoingExpensesGrid/MaintenanceExpenseLabel") as Label

	# Revenue Activities Card Lookups
	if revenue_activities_card == null:
		revenue_activities_card = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/RevenueActivitiesCard") as PanelContainer
	if revenue_activities_boost_badge == null:
		revenue_activities_boost_badge = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/RevenueActivitiesCard/RevenueActivitiesVBox/RevenueActivitiesHeaderHBox/RevenueActivitiesBoostBadge") as Label
	if revenue_activities_container == null:
		revenue_activities_container = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/RevenueActivitiesCard/RevenueActivitiesVBox/RevenueActivitiesContainer") as VBoxContainer

	# Finance Minister Advisory Card Lookups
	if finance_minister_advisory_card == null:
		finance_minister_advisory_card = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard") as PanelContainer
	if finance_minister_active_badge == null:
		finance_minister_active_badge = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceMinisterHeaderHBox/FinanceMinisterActiveBadge") as Label
	if finance_minister_headline_label == null:
		finance_minister_headline_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceMinisterHeadlineLabel") as Label
	if finance_expenditure_advice_label == null:
		finance_expenditure_advice_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceAdviceHBox/FinanceExpenditureAdviceCard/FinanceExpenditureAdviceVBox/FinanceExpenditureAdviceLabel") as Label
	if finance_revenue_advice_label == null:
		finance_revenue_advice_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceAdviceHBox/FinanceRevenueAdviceCard/FinanceRevenueAdviceVBox/FinanceRevenueAdviceLabel") as Label
	if finance_loan_rec_label == null:
		finance_loan_rec_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceLoanRecCard/FinanceLoanRecHBox/FinanceLoanRecLabel") as Label
	if btn_take_recommended_loan == null:
		btn_take_recommended_loan = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceLoanRecCard/FinanceLoanRecHBox/BtnTakeRecommendedLoan") as Button
	if finance_repayment_plan_label == null:
		finance_repayment_plan_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentPlanLabel") as Label
	if btn_plan_standard == null:
		btn_plan_standard = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentButtonsHBox/BtnPlanStandard") as Button
	if btn_plan_accelerated == null:
		btn_plan_accelerated = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentButtonsHBox/BtnPlanAccelerated") as Button
	if btn_plan_surplus == null:
		btn_plan_surplus = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentButtonsHBox/BtnPlanSurplus") as Button
	if finance_repayment_advice_label == null:
		finance_repayment_advice_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/FinanceMinisterAdvisoryCard/FinanceMinisterAdvisoryVBox/FinanceRepaymentPlanVBox/FinanceRepaymentAdviceLabel") as Label

# Left Dock Bottlenecks & Friction Lookups
	if finance_bottleneck_badge == null:
		finance_bottleneck_badge = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Finance/FinanceVBox/FinanceHeaderHBox/FinanceBottleneckBadge") as Label
	if interior_bottleneck_badge == null:
		interior_bottleneck_badge = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Interior/InteriorVBox/InteriorHeaderHBox/InteriorBottleneckBadge") as Label
	if infrastructure_bottleneck_badge == null:
		infrastructure_bottleneck_badge = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Infrastructure/InfrastructureVBox/InfrastructureHeaderHBox/InfrastructureBottleneckBadge") as Label
	if cabinet_friction_panel == null:
		cabinet_friction_panel = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetFrictionPanel") as PanelContainer
	if cabinet_friction_label == null:
		cabinet_friction_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetFrictionPanel/FrictionVBox/CabinetFrictionLabel") as Label
	if resolve_friction_button == null:
		resolve_friction_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetFrictionPanel/FrictionVBox/ResolveFrictionButton") as Button

	# Right Dock Diplomatic Dossier Lookups
	if diplomatic_dossier_title == null:
		diplomatic_dossier_title = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierTitleLabel") as Label
	if diplomatic_dossier_card == null:
		diplomatic_dossier_card = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard") as PanelContainer
	if dossier_partner_label == null:
		dossier_partner_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierPartnerLabel") as Label
	if dossier_terms_label == null:
		dossier_terms_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierTermsLabel") as Label
	if accept_dossier_proposal_button == null:
		accept_dossier_proposal_button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierCardActionsHBox/AcceptDossierProposalButton") as Button
	if reject_dossier_proposal_button == null:
		reject_dossier_proposal_button = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierCardActionsHBox/RejectDossierProposalButton") as Button
	if dossier_status_label == null:
		dossier_status_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/DiplomaticDossierCard/DossierCardVBox/DossierStatusLabel") as Label

	# Project Completion Toast Lookups
	if project_completion_toast == null:
		project_completion_toast = _get_node_safe("InterfaceLayer/ProjectCompletionToast") as PanelContainer
	if project_completion_title == null:
		project_completion_title = _get_node_safe("InterfaceLayer/ProjectCompletionToast/ToastVBox/ToastHeader/ProjectCompletionTitle") as Label
	if dismiss_project_toast_button == null:
		dismiss_project_toast_button = _get_node_safe("InterfaceLayer/ProjectCompletionToast/ToastVBox/ToastHeader/DismissProjectToastButton") as Button
	if project_completion_details_label == null:
		project_completion_details_label = _get_node_safe("InterfaceLayer/ProjectCompletionToast/ToastVBox/ProjectCompletionDetailsLabel") as Label

	# Capital Project Card Lookups
	if capital_project_card == null:
		capital_project_card = _get_node_safe("InterfaceLayer/CapitalProjectCard") as PanelContainer
	if capital_project_title == null:
		capital_project_title = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardHeader/CapitalProjectTitle") as Label
	if close_capital_project_button == null:
		close_capital_project_button = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardHeader/CloseCapitalProjectButton") as Button
	if capital_project_status_label == null:
		capital_project_status_label = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CapitalProjectStatusLabel") as Label
	if capital_project_eta_label == null:
		capital_project_eta_label = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CapitalProjectEtaLabel") as Label
	if capital_project_capacity_label == null:
		capital_project_capacity_label = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CapitalProjectCapacityLabel") as Label
	if capital_project_desk_button == null:
		capital_project_desk_button = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardActions/CapitalProjectDeskButton") as Button
	if dismiss_project_card_button == null:
		dismiss_project_card_button = _get_node_safe("InterfaceLayer/CapitalProjectCard/CardVBox/CardActions/DismissProjectCardButton") as Button

	# Dossier Modal Crisis Decree Buttons
	if civic_relief_button == null:
		civic_relief_button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/CivicReliefButton") as Button
	if austerity_decree_button == null:
		austerity_decree_button = _get_node_safe("InterfaceLayer/DossierModal/DossierVBox/DossierActionsHBox/AusterityDecreeButton") as Button

	# TopBar Deltas
	if top_treasury_delta == null:
		top_treasury_delta = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTreasury/TreasuryVBox/TreasuryHeaderHBox/TreasuryDelta") as Control
	if top_treasury_delta_label == null:
		top_treasury_delta_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardTreasury/TreasuryVBox/TreasuryHeaderHBox/TreasuryDelta/TreasuryDeltaLabel") as Label
	if top_approval_delta == null:
		top_approval_delta = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardApproval/ApprovalVBox/ApprovalHeaderHBox/ApprovalDelta") as Control
	if top_approval_delta_label == null:
		top_approval_delta_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardApproval/ApprovalVBox/ApprovalHeaderHBox/ApprovalDelta/ApprovalDeltaLabel") as Label
	if top_stability_delta == null:
		top_stability_delta = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardStability/StabilityVBox/StabilityHeaderHBox/StabilityDelta") as Control
	if top_stability_delta_label == null:
		top_stability_delta_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardStability/StabilityVBox/StabilityHeaderHBox/StabilityDelta/StabilityDeltaLabel") as Label
	if top_economy_delta == null:
		top_economy_delta = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardEconomy/EconomyVBox/EconomyHeaderHBox/EconomyDelta") as Control
	if top_economy_delta_label == null:
		top_economy_delta_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardEconomy/EconomyVBox/EconomyHeaderHBox/EconomyDelta/EconomyDeltaLabel") as Label
	if top_capacity_delta == null:
		top_capacity_delta = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity/CapacityVBox/CapacityHeaderHBox/CapacityDelta") as Control
	if top_capacity_delta_label == null:
		top_capacity_delta_label = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/CardCapacity/CapacityVBox/CapacityHeaderHBox/CapacityDelta/CapacityDeltaLabel") as Label

	# Chat Shortcut
	if chat_shortcut_button == null:
		chat_shortcut_button = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ChatShortcutButton") as Button
	if chat_unread_badge == null:
		chat_unread_badge = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ChatShortcutButton/ChatShortcutHBox/ChatUnreadBadge") as Control
	if chat_unread_count_label == null:
		chat_unread_count_label = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/ChatShortcutButton/ChatShortcutHBox/ChatUnreadBadge/ChatUnreadCountLabel") as Label

	# 10 Bottom Navigation Buttons
	if btn_nav_overview == null:
		btn_nav_overview = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavOverview") as Button
	if btn_nav_government == null:
		btn_nav_government = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavGovernment") as Button
	if btn_nav_economy == null:
		btn_nav_economy = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavEconomy") as Button
	if btn_nav_policy == null:
		btn_nav_policy = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavPolicy") as Button
	if btn_nav_development == null:
		btn_nav_development = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavDevelopment") as Button
	if btn_nav_diplomacy == null:
		btn_nav_diplomacy = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavDiplomacy") as Button
	if btn_nav_security == null:
		btn_nav_security = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavSecurity") as Button
	if btn_nav_messages == null:
		btn_nav_messages = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavMessages") as Button
	if btn_nav_buffs == null:
		btn_nav_buffs = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavBuffs") as Button
	if btn_nav_command == null:
		btn_nav_command = _get_node_safe("InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills/BtnNavCommand") as Button

	# LeftDock New Portfolios
	if appoint_education_button == null:
		appoint_education_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/AppointEducationButton") as Button
	if education_status_label == null:
		education_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationHeaderHBox/EducationStatusLabel") as Label
	if education_minister_label == null:
		education_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationMinisterLabel") as Label
	if education_ratings_label == null:
		education_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationRatingsLabel") as Label
	if education_effect_label == null:
		education_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Education/EducationVBox/EducationEffectLabel") as Label

	if appoint_oil_and_gas_button == null:
		appoint_oil_and_gas_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/AppointOilAndGasButton") as Button
	if oil_and_gas_status_label == null:
		oil_and_gas_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasHeaderHBox/OilAndGasStatusLabel") as Label
	if oil_and_gas_minister_label == null:
		oil_and_gas_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasMinisterLabel") as Label
	if oil_and_gas_ratings_label == null:
		oil_and_gas_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasRatingsLabel") as Label
	if oil_and_gas_effect_label == null:
		oil_and_gas_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_OilAndGas/OilAndGasVBox/OilAndGasEffectLabel") as Label

	if appoint_resources_button == null:
		appoint_resources_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/AppointResourcesButton") as Button
	if resources_status_label == null:
		resources_status_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesHeaderHBox/ResourcesStatusLabel") as Label
	if resources_minister_label == null:
		resources_minister_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesMinisterLabel") as Label
	if resources_ratings_label == null:
		resources_ratings_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesRatingsLabel") as Label
	if resources_effect_label == null:
		resources_effect_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Resources/ResourcesVBox/ResourcesEffectLabel") as Label

	if appoint_defense_button == null:
		appoint_defense_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Defense/DefenseVBox/AppointDefenseButton") as Button
	if appoint_foreign_affairs_button == null:
		appoint_foreign_affairs_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_ForeignAffairs/ForeignAffairsVBox/AppointForeignAffairsButton") as Button
	if appoint_health_button == null:
		appoint_health_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/CabinetScroll/CabinetPortfoliosVBox/PortfolioCard_Health/HealthVBox/AppointHealthButton") as Button

	if deck_yield_card == null:
		deck_yield_card = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckYieldCard") as PanelContainer
	if deck_tax_card == null:
		deck_tax_card = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckTaxCard") as PanelContainer
	if deck_capacity_card == null:
		deck_capacity_card = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckCapacityCard") as PanelContainer
	if deck_welfare_card == null:
		deck_welfare_card = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckWelfareCard") as PanelContainer
	if deck_decisions_card == null:
		deck_decisions_card = _get_node_safe("InterfaceLayer/FloatingTelemetryDeck/DeckDecisionsCard") as PanelContainer
	if card_objectives == null:
		card_objectives = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardObjectives") as PanelContainer
	if events_view_all == null:
		events_view_all = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardEvents/EventsVBox/EventsHeaderHBox/EventsViewAll") as LinkButton

	# Press Secretary & Media Desk
	if press_sec_name_label == null:
		press_sec_name_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/PressSecNameLabel") as Label
	if press_briefing_headline_label == null:
		press_briefing_headline_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/PressBriefingHeadlineLabel") as Label
	if press_briefing_summary_label == null:
		press_briefing_summary_label = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/PressBriefingSummaryLabel") as Label
	if open_media_desk_button == null:
		open_media_desk_button = _get_node_safe("InterfaceLayer/LeftDock/LeftDockVBox/LeftDockContent/PressSecretaryCard/PressSecVBox/OpenMediaDeskButton") as Button
	if media_desk_modal == null:
		media_desk_modal = _get_node_safe("InterfaceLayer/MediaDeskModal") as PanelContainer
	if close_media_desk_x_button == null:
		close_media_desk_x_button = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskHeaderHBox/CloseMediaDeskXButton") as Button
	if close_media_desk_button == null:
		close_media_desk_button = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskActionsHBox/CloseMediaDeskButton") as Button
	if media_desk_corruption_label == null:
		media_desk_corruption_label = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskCorruptionHBox/MediaDeskCorruptionLabel") as Label
	if media_desk_feedback_label == null:
		media_desk_feedback_label = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskFeedbackLabel") as Label
	if pending_stories_vbox == null:
		pending_stories_vbox = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskScroll/PendingStoriesVBox") as VBoxContainer
	if empty_pending_stories_label == null:
		empty_pending_stories_label = _get_node_safe("InterfaceLayer/MediaDeskModal/MediaDeskVBox/MediaDeskScroll/PendingStoriesVBox/EmptyPendingStoriesLabel") as Label

	if media_auto_publish_timer == null:
		media_auto_publish_timer = Timer.new()
		media_auto_publish_timer.name = "MediaAutoPublishTimer"
		media_auto_publish_timer.wait_time = 20.0
		media_auto_publish_timer.one_shot = false
		media_auto_publish_timer.autostart = true
		media_auto_publish_timer.timeout.connect(_on_media_auto_publish_timeout)
		add_child(media_auto_publish_timer)

	# Dynamic Events
	if empty_events_label == null:
		empty_events_label = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardEvents/EventsVBox/EmptyEventsLabel") as Label
	if dynamic_events_vbox == null:
		dynamic_events_vbox = _get_node_safe("InterfaceLayer/RightDock/RightDockVBox/RightDockContent/CardEvents/EventsVBox/DynamicEventsVBox") as VBoxContainer

	# Modals
	if chat_popup_modal == null:
		chat_popup_modal = _get_node_safe("InterfaceLayer/ChatPopupModal") as PanelContainer
	if close_chat_popup_x_button == null:
		close_chat_popup_x_button = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatPopupHeader/CloseChatPopupXButton") as Button
	if chat_messages_vbox == null:
		chat_messages_vbox = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatPopupScroll/ChatMessagesVBox") as VBoxContainer
	if chat_line_edit == null:
		chat_line_edit = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatInputHBox/ChatLineEdit") as LineEdit
	if send_chat_button == null:
		send_chat_button = _get_node_safe("InterfaceLayer/ChatPopupModal/ChatPopupVBox/ChatInputHBox/SendChatButton") as Button

	if command_centre_modal == null:
		command_centre_modal = _get_node_safe("InterfaceLayer/CommandCentreModal") as PanelContainer
	if close_cmd_x_button == null:
		close_cmd_x_button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdHeaderHBox/CloseCmdXButton") as Button

	if btn_cmd_tab_forces == null:
		btn_cmd_tab_forces = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabForces") as Button
	if btn_cmd_tab_internal == null:
		btn_cmd_tab_internal = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabInternal") as Button
	if btn_cmd_tab_intel_ai == null:
		btn_cmd_tab_intel_ai = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabIntelAi") as Button
	if btn_cmd_tab_warfare == null:
		btn_cmd_tab_warfare = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdNavHBox/BtnCmdTabWarfare") as Button

	if cmd_forces_view == null:
		cmd_forces_view = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView") as VBoxContainer
	if cmd_internal_view == null:
		cmd_internal_view = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView") as VBoxContainer
	if cmd_intel_ai_view == null:
		cmd_intel_ai_view = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView") as VBoxContainer
	if cmd_warfare_view == null:
		cmd_warfare_view = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView") as VBoxContainer

	if cmd_total_personnel_label == null:
		cmd_total_personnel_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdTotalPersonnelLabel") as Label
	if cmd_total_equipment_label == null:
		cmd_total_equipment_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdTotalEquipmentLabel") as Label
	if cmd_composite_readiness_label == null:
		cmd_composite_readiness_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdCompositeReadinessLabel") as Label
	if cmd_total_budget_label == null:
		cmd_total_budget_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/ForcesSummaryCard/ForcesSummaryHBox/CmdTotalBudgetLabel") as Label

	if army_stats_label == null:
		army_stats_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/ArmyCard/ArmyVBox/ArmyStatsLabel") as Label
	if btn_recruit_army == null:
		btn_recruit_army = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/ArmyCard/ArmyVBox/ArmyActionsHBox/BtnRecruitArmy") as Button
	if btn_procure_army == null:
		btn_procure_army = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/ArmyCard/ArmyVBox/ArmyActionsHBox/BtnProcureArmy") as Button

	if navy_stats_label == null:
		navy_stats_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/NavyCard/NavyVBox/NavyStatsLabel") as Label
	if btn_recruit_navy == null:
		btn_recruit_navy = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/NavyCard/NavyVBox/NavyActionsHBox/BtnRecruitNavy") as Button
	if btn_procure_navy == null:
		btn_procure_navy = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/NavyCard/NavyVBox/NavyActionsHBox/BtnProcureNavy") as Button

	if air_stats_label == null:
		air_stats_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/AirForceCard/AirVBox/AirStatsLabel") as Label
	if btn_recruit_air == null:
		btn_recruit_air = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/AirForceCard/AirVBox/AirActionsHBox/BtnRecruitAir") as Button
	if btn_procure_air == null:
		btn_procure_air = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BranchesHBox/AirForceCard/AirVBox/AirActionsHBox/BtnProcureAir") as Button

	if army_budget_slider == null:
		army_budget_slider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/ArmyBudgetSlider") as HSlider
	if army_budget_slider_label == null:
		army_budget_slider_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/ArmyBudgetSliderLabel") as Label
	if navy_budget_slider == null:
		navy_budget_slider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/NavyBudgetSlider") as HSlider
	if navy_budget_slider_label == null:
		navy_budget_slider_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/NavyBudgetSliderLabel") as Label
	if air_budget_slider == null:
		air_budget_slider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/AirBudgetSlider") as HSlider
	if air_budget_slider_label == null:
		air_budget_slider_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BudgetSlidersVBox/AirBudgetSliderLabel") as Label
	if btn_apply_military_budget == null:
		btn_apply_military_budget = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdForcesView/BudgetReallocCard/BudgetReallocHBox/BtnApplyMilitaryBudget") as Button

	if border_metrics_label == null:
		border_metrics_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/BorderCard/BorderVBox/BorderMetricsLabel") as Label
	if border_status_label == null:
		border_status_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/BorderCard/BorderVBox/BorderStatusLabel") as Label
	if btn_fund_border == null:
		btn_fund_border = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/BorderCard/BorderVBox/BorderHeaderHBox/BtnFundBorder") as Button

	if police_metrics_label == null:
		police_metrics_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/PoliceCard/PoliceVBox/PoliceMetricsLabel") as Label
	if police_status_label == null:
		police_status_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/PoliceCard/PoliceVBox/PoliceStatusLabel") as Label
	if btn_expand_police == null:
		btn_expand_police = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdInternalView/PoliceCard/PoliceVBox/PoliceHeaderHBox/BtnExpandPolice") as Button

	if sib_metrics_label == null:
		sib_metrics_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/SibCard/SibVBox/SibMetricsLabel") as Label
	if sib_status_label == null:
		sib_status_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/SibCard/SibVBox/SibStatusLabel") as Label
	if btn_commission_sib == null:
		btn_commission_sib = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/SibCard/SibVBox/SibHeaderHBox/BtnCommissionSib") as Button

	if ai_metrics_label == null:
		ai_metrics_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/AiCard/AiVBox/AiMetricsLabel") as Label
	if ai_threat_feed_label == null:
		ai_threat_feed_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/AiCard/AiVBox/AiThreatFeedLabel") as Label
	if btn_upgrade_ai == null:
		btn_upgrade_ai = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdIntelAiView/AiCard/AiVBox/AiHeaderHBox/BtnUpgradeAi") as Button

	if military_readiness_stat_label == null:
		military_readiness_stat_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/MilitaryReadinessStatLabel") as Label
	if military_personnel_stat_label == null:
		military_personnel_stat_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/MilitaryPersonnelStatLabel") as Label
	if weapons_inventory_stat_label == null:
		weapons_inventory_stat_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/WeaponsInventoryStatLabel") as Label
	if defcon_posture_stat_label == null:
		defcon_posture_stat_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdReadinessCard/ReadinessVBox/DefconPostureStatLabel") as Label
	if target_country_option == null:
		target_country_option = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/TargetCountryOption") as OptionButton
	if operation_type_option == null:
		operation_type_option = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/OperationTypeOption") as OptionButton
	if troops_label == null:
		troops_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/TroopsSliderHBox/TroopsLabel") as Label
	if troops_slider == null:
		troops_slider = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/TroopsSlider") as HSlider
	if execute_attack_button == null:
		execute_attack_button = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/ExecuteAttackButton") as Button
	if cmd_result_label == null:
		cmd_result_label = _get_node_safe("InterfaceLayer/CommandCentreModal/CmdVBox/CmdContentScroll/CmdContentVBox/CmdWarfareView/CmdBodyHBox/CmdOperationsCard/OpsVBox/CmdResultLabel") as Label

	if start_sib_project_button == null:
		start_sib_project_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectInvestigativeBureau/SibHBox/StartSibProjectButton") as Button

	if development_modal == null:
		development_modal = _get_node_safe("InterfaceLayer/DevelopmentModal") as PanelContainer
	if close_dev_x_button == null:
		close_dev_x_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevHeaderHBox/CloseDevXButton") as Button
	if uni_requirement_label == null:
		uni_requirement_label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectUniversity/UniHBox/UniInfoVBox/UniRequirementLabel") as Label
	if ref_requirement_label == null:
		ref_requirement_label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRefinery/RefHBox/RefInfoVBox/RefRequirementLabel") as Label
	if mine_requirement_label == null:
		mine_requirement_label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectMine/MineHBox/MineInfoVBox/MineRequirementLabel") as Label
	if start_roads_button == null:
		start_roads_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRoads/RoadsHBox/StartRoadsButton") as Button
	if start_university_button == null:
		start_university_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectUniversity/UniHBox/StartUniversityButton") as Button
	if start_refinery_button == null:
		start_refinery_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRefinery/RefHBox/StartRefineryButton") as Button
	if start_mine_button == null:
		start_mine_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectMine/MineHBox/StartMineButton") as Button
	if start_rail_button == null:
		start_rail_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRail/RailHBox/StartRailButton") as Button
	if start_port_button == null:
		start_port_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectPort/PortHBox/StartPortButton") as Button
	if start_renewable_button == null:
		start_renewable_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectRenewable/RenewableHBox/StartRenewableButton") as Button
	if start_hospital_button == null:
		start_hospital_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectHospital/HospHBox/StartHospitalButton") as Button
	if start_sez_button == null:
		start_sez_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectSEZ/SEZHBox/StartSEZButton") as Button
	if start_supercomputer_button == null:
		start_supercomputer_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectSupercomputer/SCHBox/StartSupercomputerButton") as Button
	if start_dam_button == null:
		start_dam_button = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevProjectsScroll/ProjectsListVBox/CardProjectDam/DamHBox/StartDamButton") as Button
	if ruling_seats_badge == null:
		ruling_seats_badge = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberSeatsHBox/RulingSeatsBadge") as Label
	if opposition_seats_badge == null:
		opposition_seats_badge = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberSeatsHBox/OppositionSeatsBadge") as Label
	if independent_seats_badge == null:
		independent_seats_badge = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberSeatsHBox/IndependentSeatsBadge") as Label
	if chamber_status_badge == null:
		chamber_status_badge = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/ChamberCard/ChamberVBox/ChamberStatusBadge") as Label
	if lawmakers_vbox == null:
		lawmakers_vbox = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LawmakersScroll/LawmakersVBox") as VBoxContainer
	if top_president_avatar == null:
		top_president_avatar = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard/PresidentHBox/PresidentAvatar") as Label
	if top_president_role == null:
		top_president_role = _get_node_safe("InterfaceLayer/TopBar/TopBarHBox/PresidentCard/PresidentHBox/PresidentVBox/PresidentRoleLabel") as Label
	if dev_status_label == null:
		dev_status_label = _get_node_safe("InterfaceLayer/DevelopmentModal/DevVBox/DevStatusLabel") as Label

	if policy_modal == null:
		policy_modal = _get_node_safe("InterfaceLayer/PolicyModal") as PanelContainer
	if close_pol_x_button == null:
		close_pol_x_button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolHeaderHBox/ClosePolXButton") as Button
	if bill_title_label == null:
		bill_title_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillTitleLabel") as Label
	if bill_category_label == null:
		bill_category_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillCategoryLabel") as Label
	if bill_positive_label == null:
		bill_positive_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillPositiveLabel") as Label
	if bill_negative_label == null:
		bill_negative_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillNegativeLabel") as Label
	if bill_principle_label == null:
		bill_principle_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillPrincipleLabel") as Label
	if bill_votes_tally_label == null:
		bill_votes_tally_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolBillCard/BillVBox/BillVotesTallyLabel") as Label
	if propose_bill_button == null:
		propose_bill_button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolActionsHBox/ProposeBillButton") as Button
	if vote_bill_button == null:
		vote_bill_button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolActionsHBox/VoteBillButton") as Button
	if veto_bill_button == null:
		veto_bill_button = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolActionsHBox/VetoBillButton") as Button
	if pol_status_label == null:
		pol_status_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/PolStatusLabel") as Label

	if economy_modal == null:
		economy_modal = _get_node_safe("InterfaceLayer/EconomyModal") as PanelContainer
	if close_econ_x_button == null:
		close_econ_x_button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconHeaderHBox/CloseEconXButton") as Button
	if governor_name_label == null:
		governor_name_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/GovernorNameLabel") as Label
		if governor_name_label == null:
			governor_name_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/CentralBankCard/BankVBox/GovernorNameLabel") as Label
	if interest_rate_label == null:
		interest_rate_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InterestRateHBox/InterestRateLabel") as Label
		if interest_rate_label == null:
			interest_rate_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/CentralBankCard/BankVBox/InterestRateLabel") as Label
	if rate_cut_button == null:
		rate_cut_button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InterestRateHBox/RateCutButton") as Button
	if rate_hike_button == null:
		rate_hike_button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InterestRateHBox/RateHikeButton") as Button
	if inflation_rate_label == null:
		inflation_rate_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InflationHBox/InflationRateLabel") as Label
	if inflation_cost_multiplier_label == null:
		inflation_cost_multiplier_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/CentralBankCard/BankVBox/InflationHBox/InflationCostMultiplierLabel") as Label
	if stock_market_name_label == null:
		stock_market_name_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockTitleHBox/StockMarketNameLabel") as Label
	if stock_market_direction_label == null:
		stock_market_direction_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockTitleHBox/StockMarketDirectionLabel") as Label
	if stock_market_points_label == null:
		stock_market_points_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockDetailsHBox/StockMarketPointsLabel") as Label
	if stock_market_sentiment_label == null:
		stock_market_sentiment_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockDetailsHBox/StockMarketSentimentLabel") as Label
	if foreign_reserves_label == null:
		foreign_reserves_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexHeaderHBox/ForeignReservesLabel") as Label
		if foreign_reserves_label == null:
			foreign_reserves_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/CentralBankCard/BankVBox/ForeignReservesLabel") as Label
	if forex_unlock_badge == null:
		forex_unlock_badge = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexHeaderHBox/ForexUnlockBadge") as Label
	if forex_progress_bar == null:
		forex_progress_bar = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexProgressHBox/ForexProgressBar") as ProgressBar
	if forex_progress_label == null:
		forex_progress_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexProgressHBox/ForexProgressLabel") as Label
	if currency_regime_label == null:
		currency_regime_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/CurrencyRegimeLabel") as Label
	if btn_regime_managed == null:
		btn_regime_managed = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/BtnRegimeManaged") as Button
	if btn_regime_pegged == null:
		btn_regime_pegged = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/BtnRegimePegged") as Button
	if btn_regime_floating == null:
		btn_regime_floating = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/CurrencyRegimeHBox/BtnRegimeFloating") as Button
	if btn_inject_reserves == null:
		btn_inject_reserves = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ReserveOpsHBox/BtnInjectReserves") as Button
	if btn_sterilize_reserves == null:
		btn_sterilize_reserves = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ReserveOpsHBox/BtnSterilizeReserves") as Button
	if stock_sectors_container == null:
		stock_sectors_container = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockSectorsContainer") as VBoxContainer
	if stock_drivers_label == null:
		stock_drivers_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/StockMarketCard/StockVBox/StockDriversLabel") as Label
	if forex_intervention_hbox == null:
		forex_intervention_hbox = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox") as HBoxContainer
	if forex_competitiveness_label == null:
		forex_competitiveness_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox/ForexCompetitivenessLabel") as Label
	if btn_defend_currency == null:
		btn_defend_currency = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox/BtnDefendCurrency") as Button
	if btn_boost_exports == null:
		btn_boost_exports = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/ForexCard/ForexVBox/ForexInterventionHBox/BtnBoostExports") as Button
	if trade_tariff_hbox == null:
		trade_tariff_hbox = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox") as HBoxContainer
	if trade_balance_details_label == null:
		trade_balance_details_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/TradeBalanceDetailsLabel") as Label
	if tariff_rate_label == null:
		tariff_rate_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/TariffRateLabel") as Label
	if btn_tariff_cut == null:
		btn_tariff_cut = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/BtnTariffCut") as Button
	if btn_tariff_hike == null:
		btn_tariff_hike = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/TradeTariffHBox/BtnTariffHike") as Button
	if debt_sustainability_label == null:
		debt_sustainability_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtSustainabilityLabel") as Label
	if budget_revenue_label == null:
		budget_revenue_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BudgetSummaryHBox/BudgetRevenueLabel") as Label
	if budget_expenditure_label == null:
		budget_expenditure_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BudgetSummaryHBox/BudgetExpenditureLabel") as Label
	if budget_balance_label == null:
		budget_balance_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BudgetSummaryHBox/BudgetBalanceLabel") as Label
	if budget_defense_label == null:
		budget_defense_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetDefenseLabel") as Label
	if budget_health_label == null:
		budget_health_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetHealthLabel") as Label
	if budget_education_label == null:
		budget_education_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetEducationLabel") as Label
	if budget_infra_label == null:
		budget_infra_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetInfraLabel") as Label
	if budget_science_label == null:
		budget_science_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/AllocationsGridHBox/BudgetScienceLabel") as Label
	if btn_rebalance_budget == null:
		btn_rebalance_budget = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/BudgetCard/BudgetVBox/BtnRebalanceBudget") as Button
	if debt_total_label == null:
		debt_total_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtSummaryHBox/DebtTotalLabel") as Label
	if debt_service_label == null:
		debt_service_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtSummaryHBox/DebtServiceLabel") as Label
	if btn_take_domestic_loan == null:
		btn_take_domestic_loan = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtActionsHBox/BtnTakeDomesticLoan") as Button
	if btn_take_external_loan == null:
		btn_take_external_loan = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtActionsHBox/BtnTakeExternalLoan") as Button
	if btn_repay_debt == null:
		btn_repay_debt = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/DebtCard/DebtVBox/DebtActionsHBox/BtnRepayDebt") as Button
	if econ_desk_link_button == null:
		econ_desk_link_button = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconDeskLinkButton") as Button
	if global_businesses_card == null:
		global_businesses_card = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard") as PanelContainer
	if biz_status_badge == null:
		biz_status_badge = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/BizHeaderHBox/BizStatusBadge") as Label
	if biz_metrics_summary_label == null:
		biz_metrics_summary_label = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/BizMetricsSummaryLabel") as Label
	if pending_biz_container == null:
		pending_biz_container = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/PendingBizContainer") as VBoxContainer
	if operating_biz_container == null:
		operating_biz_container = _get_node_safe("InterfaceLayer/EconomyModal/EconVBox/EconScroll/EconCardsVBox/GlobalBusinessesCard/BizVBox/OperatingBizContainer") as VBoxContainer

	if messages_modal == null:
		messages_modal = _get_node_safe("InterfaceLayer/MessagesModal") as PanelContainer
	if close_msg_x_button == null:
		close_msg_x_button = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgHeaderHBox/CloseMsgXButton") as Button
	if msg_summary_label == null:
		msg_summary_label = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgSummaryLabel") as Label
	if btn_msg_filter_all == null:
		btn_msg_filter_all = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterAll") as Button
	if btn_msg_filter_legislative == null:
		btn_msg_filter_legislative = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterLegislative") as Button
	if btn_msg_filter_diplomatic == null:
		btn_msg_filter_diplomatic = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterDiplomatic") as Button
	if btn_msg_filter_executive == null:
		btn_msg_filter_executive = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/MsgFilterHBox/BtnMsgFilterExecutive") as Button
	if emails_list_vbox == null:
		emails_list_vbox = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/EmailsScroll/EmailsListVBox") as VBoxContainer
	if empty_emails_label == null:
		empty_emails_label = _get_node_safe("InterfaceLayer/MessagesModal/MsgVBox/EmailsScroll/EmailsListVBox/EmptyEmailsLabel") as Label

	if legislator_whisper_card == null:
		legislator_whisper_card = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LegislatorWhisperCard") as PanelContainer
	if legislator_whisper_label == null:
		legislator_whisper_label = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LegislatorWhisperCard/WhisperVBox/LegislatorWhisperLabel") as Label
	if btn_open_legislative_dispatches == null:
		btn_open_legislative_dispatches = _get_node_safe("InterfaceLayer/PolicyModal/PolVBox/LegislatorWhisperCard/WhisperVBox/WhisperHeaderHBox/BtnOpenLegislativeDispatches") as Button

	if buffs_modal == null:
		buffs_modal = _get_node_safe("InterfaceLayer/BuffsModal") as PanelContainer
	if close_buffs_x_button == null:
		close_buffs_x_button = _get_node_safe("InterfaceLayer/BuffsModal/BuffsVBox/BuffsHeaderHBox/CloseBuffsXButton") as Button
	if buy_buff1_button == null:
		buy_buff1_button = _get_node_safe("InterfaceLayer/BuffsModal/BuffsVBox/BuffsScroll/BuffsListVBox/CardBuff1/Buff1HBox/BuyBuff1Button") as Button

const Curves := preload("res://RepublicCurves.gd")

func _enter_tree() -> void:
	Curves.apply(self)

const PlayClock := preload("res://PlayingTime.gd")
var playing := PlayClock.new()

func _send_playtime(value: int) -> bool:
	if not office_directive_id.is_empty() or not pending_appointment_request_id.is_empty() or not study_order.is_empty() or FileAccess.file_exists(_resolve_request_path()):
		return false
	_submit_office_directive({"action":"play_clock","played_seconds":value})
	return not office_directive_id.is_empty()

var journal := preload("res://PresidentialJournal.gd").new()
var news_rail := preload("res://OfficeNews.gd").new()

func _layout_header() -> void:
	if preview_return and preview_return.visible:
		return
	var layer := $InterfaceLayer
	var below: float = layer.get_node("TopBar").size.y + 2
	var room := $OfficeEnvironment as Control
	room.offset_top = below
	room.offset_bottom = -100
	room.offset_left = 0 if journal.compact else 142
	room.offset_right = 0 if journal.compact else -300
	nav_bar_panel.position = Vector2(0, below)
	nav_bar_panel.size = Vector2(142, room.size.y)
	news_rail.position = Vector2(room.position.x + room.size.x, below)
	news_rail.size = Vector2(300, room.size.y)
	_resize_dock(left_dock, is_left_dock_expanded())
	_resize_dock(right_dock, is_right_dock_expanded())
	layer.get_node("SessionBriefingToast").position.y = below
	layer.get_node("SessionBriefingToast").size.y = 92
	layer.get_node("ProjectCompletionToast").size.y = 92
	layer.get_node("ProjectCompletionToast").position.y = below + 96

const Decision := preload("res://DecisionStyle.gd")
const Nav := preload("res://RepublicNavigation.gd")
var guide := preload("res://PlayerGuide.gd").new()

func _ready() -> void:
	add_child(guide)
	if not Profiles.active().is_empty():
		custom_save_path = Profiles.active().path_join("office.json")
	$InterfaceLayer.add_child(news_rail)
	$InterfaceLayer.move_child(news_rail, nav_bar_panel.get_index())
	news_rail.size = Vector2(300, 880)
	news_rail.setup()
	Nav.install($InterfaceLayer/NavBarPanel/NavBarHBox, Nav.RAIL, Nav.ICONS, 52)
	Nav.install($InterfaceLayer/BottomDock/BottomDockHBox/BottomNavPills, Nav.DOCK, Nav.SYMBOLS, 48)
	bottom_dock.offset_top = -100
	$InterfaceLayer/NavBarPanel/NavBarHBox.add_theme_constant_override("separation", 3)
	news_rail.share_project.connect(func(id: String):
		_submit_office_directive({"action": "publish_project", "project_id": id}))
	news_rail.minimum_size_changed.connect(_layout_header.call_deferred)
	left_dock.find_child("LeftDockTitle", true, false).hide()
	toggle_left_dock_button.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	toggle_left_dock_button.icon = nav_briefings_button.icon
	toggle_left_dock_button.add_theme_font_size_override("font_size", 16)
	resized.connect(_layout_header)
	$InterfaceLayer/TopBar.resized.connect(_layout_header)
	_layout_header.call_deferred()
	$InterfaceLayer/TopBar/TopBarHBox.add_child(preload("res://DisplayModeButton.gd").new())
	_install_office_scene_details()
	_init_controls()
	_connect_signals()
	_apply_tooltips()
	_update_speed_controls_ui()

	# Customisation & notification initialization
	load_saved_customization()
	load_notification_ledger()

	# Setup 0.5s state polling
	poll_timer = Timer.new()
	poll_timer.wait_time = 0.5
	poll_timer.autostart = true
	poll_timer.timeout.connect(_on_poll_timer_timeout)
	add_child(poll_timer)

	# Session Briefing Timer
	session_briefing_timer = Timer.new()
	session_briefing_timer.wait_time = 5.0
	session_briefing_timer.one_shot = true
	session_briefing_timer.timeout.connect(dismiss_session_briefing)
	add_child(session_briefing_timer)

	# Dock Alert Flash Timer
	dock_flash_timer = Timer.new()
	dock_flash_timer.wait_time = 2.5
	dock_flash_timer.one_shot = true
	dock_flash_timer.timeout.connect(_on_dock_flash_timeout)
	add_child(dock_flash_timer)

	# Project Completion Toast Timer
	project_toast_timer = Timer.new()
	project_toast_timer.wait_time = 6.0
	project_toast_timer.one_shot = true
	project_toast_timer.timeout.connect(dismiss_project_completion_toast)
	add_child(project_toast_timer)

	# Progressive Disclosure: Start docks collapsed
	collapse_all_docks()
	playing.attach(self,_send_playtime)
	add_child(journal)
	journal.setup(self, "user://journal.cfg" if custom_save_path.is_empty() else custom_save_path.get_base_dir().path_join("journal.cfg"))
	load_live_state()

const Study = preload("res://PresidentialStudy.gd")
var study: Study
var office_colours: Control
var founding_flag := {}
var preview_return: Button
var study_order := {}
var study_order_started := 0
var furnished_country := ""

func _install_office_scene_details() -> void:
	var room := $OfficeEnvironment
	# Retain the original node paths for the simulation, badges and keyboard actions.
	for child in room.get_children():
		if child != $OfficeEnvironment/ExecutiveDesk:
			child.hide()
	study = Study.new()
	office_colours = preload("res://FlagRenderer.gd").header($InterfaceLayer/TopBar/TopBarHBox, 1)
	study.name = "PresidentialStudy"
	room.add_child(study)
	room.move_child(study, 0)
	study.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	var desk := $OfficeEnvironment/ExecutiveDesk
	desk.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	desk.mouse_filter = Control.MOUSE_FILTER_IGNORE
	presidential_chair.hide()
	desk_surface.hide()
	desk.get_node("PresidentialSeal").hide()
	desk_blotter.self_modulate.a = 0.0
	study.place(desk_blotter, Rect2(441, 677, 818, 144))
	study.hotspot("Presidential diary", Rect2(), Callable(), blotter_button)
	study.hotspot("Presidential hotline", Rect2(475, 543, 123, 102), Callable(), hotline_phone)
	study.hotspot("Diplomatic correspondence", Rect2(601, 569, 122, 73), Callable(), diplomatic_folder)
	study.hotspot("Intelligence briefing", Rect2(731, 571, 285, 72), Callable(), intelligence_dossier)
	study.hotspot("Executive inbox", Rect2(1052, 534, 146, 109), Callable(), executive_inbox)
	study.hotspot("Capital view", Rect2(750, 234, 172, 196), _on_capital_window_pressed)
	study.hotspot("National archive", Rect2(30, 203, 264, 320), journal.open.bind("Legacy"))
	study.hotspot("Cabinet meeting", Rect2(90, 585, 251, 235), journal.open.bind("Cabinet"))
	study.hotspot("Visitor seating", Rect2(1340, 583, 225, 241), open_customisation_modal.bind("visitor_seating"))
	study.hotspot("Desk and presidential chair", Rect2(747, 436, 184, 134), open_customisation_modal.bind("desk_and_chair"))
	study.hotspot("State flag and portrait", Rect2(622, 202, 116, 357), _on_presidential_portrait_pressed)
	study.hotspot("Artwork and gifts", Rect2(1494, 220, 162, 242), open_customisation_modal.bind("artwork_and_gifts"))
	study.hotspot("Shelves and decor", Rect2(1371, 238, 115, 286), open_customisation_modal.bind("bookshelves_and_decor"))
	study.hotspot("Walls and flooring", Rect2(1268, 211, 95, 301), open_customisation_modal.bind("wall_and_flooring"))
	study.hotspot("Carpets and lighting", Rect2(430, 843, 823, 75), open_customisation_modal.bind("carpets_and_lighting"))
	preview_return = Button.new()
	var blocker := Control.new()
	blocker.name = "PreviewShield"
	add_child(blocker)
	blocker.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	blocker.hide()
	preview_return.visibility_changed.connect(func(): blocker.visible = preview_return.visible)
	preview_return.name = "ReturnToCatalogue"
	preview_return.hide()
	preview_return.pressed.connect(_finish_study_preview)
	add_child(preview_return)
	preview_return.set_anchors_and_offsets_preset(Control.PRESET_CENTER_TOP)
	preview_return.offset_top = 36
	preview_return.offset_bottom = 90
	preview_return.offset_left = -360
	preview_return.offset_right = 360

	var officials := preload("res://assets/offices/government_officials.png")
	_add_official_illustration(finance_status_label, officials, Vector2i(0, 0), "Finance ministry illustration")
	_add_official_illustration(infrastructure_status_label, officials, Vector2i(1, 0), "Infrastructure ministry illustration")
	_add_official_illustration(cmd_total_personnel_label, officials, Vector2i(0, 1), "Command centre illustration")
	_add_official_illustration(briefing_decisions_label, officials, Vector2i(1, 1), "Chief of Staff office illustration")

	var ministries := preload("res://assets/offices/ministerial_officials.png")
	_add_official_illustration(foreign_affairs_status_label, ministries, Vector2i(0, 0), "Foreign affairs ministry illustration")
	_add_official_illustration(health_status_label, ministries, Vector2i(1, 0), "Health ministry illustration")
	_add_official_illustration(interior_status_label, ministries, Vector2i(0, 1), "Interior ministry illustration")
	_add_official_illustration(reserve_pressure, ministries, Vector2i(1, 1), "Central Bank office illustration")

func _add_official_illustration(anchor: Control, source: Texture2D, tile: Vector2i, description: String) -> void:
	if not anchor:
		return
	var tile_size := source.get_size() / 2.0
	var portrait := AtlasTexture.new()
	portrait.atlas = source
	portrait.region = Rect2(Vector2(tile) * tile_size, tile_size)
	portrait.filter_clip = true
	var frame := TextureRect.new()
	frame.texture = portrait
	frame.custom_minimum_size = Vector2(72, 64)
	frame.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	frame.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	frame.mouse_filter = Control.MOUSE_FILTER_IGNORE
	frame.accessibility_name = description
	anchor.get_parent().add_child(frame)
	anchor.get_parent().move_child(frame, 0)

func _process(delta: float) -> void:
	_poll_office_directive(delta)
	# 1. Subtle flag flutter / sway reacting to national stability
	if flag_banner:
		flag_sway_time += delta * flag_sway_frequency
		flag_banner.rotation_degrees = sin(flag_sway_time) * flag_sway_amplitude

	# 2. Subtle pulse on active desk notification badges
	var pulse := 0.70 + 0.30 * sin(Time.get_ticks_msec() * 0.006)
	if hotline_badge and hotline_badge.visible:
		hotline_badge.modulate.a = pulse
	if inbox_badge and inbox_badge.visible:
		inbox_badge.modulate.a = pulse
	if dossier_badge and dossier_badge.visible:
		dossier_badge.modulate.a = pulse
	if diplomatic_badge and diplomatic_badge.visible:
		diplomatic_badge.modulate.a = pulse

	# 3. Active Ministerial Appointment Countdown Timer (at least 10 minutes / 600s)
	if is_appointment_active and active_appointment_time_remaining > 0.0:
		active_appointment_time_remaining = max(0.0, active_appointment_time_remaining - delta)
		var mins := int(active_appointment_time_remaining) / 60
		var secs := int(active_appointment_time_remaining) % 60
		if appointment_timer_badge:
			appointment_timer_badge.text = "⏱️ %02d:%02d" % [mins, secs]
		if appointment_progress_bar:
			appointment_progress_bar.value = active_appointment_time_remaining
		if active_appointment_time_remaining <= 0.0:
			is_appointment_active = false
			if appointment_timer_badge:
				appointment_timer_badge.text = "✅ Hearing Concluded"
			if appointment_details_label:
				appointment_details_label.text = "Ministerial hearing concluded. Appointment enacted."
			_update_cabinet_portfolios_ui(latest_state)

func _unhandled_input(event: InputEvent) -> void:
	if event.is_action_pressed("ui_cancel"):
		if preview_return and preview_return.visible:
			_finish_study_preview()
			get_viewport().set_input_as_handled()
			return
		if purchase_confirm_modal and purchase_confirm_modal.visible:
			_close_purchase_confirm_modal()
			get_viewport().set_input_as_handled()
		elif customisation_modal and customisation_modal.visible:
			close_customisation_modal()
			get_viewport().set_input_as_handled()
		elif is_any_modal_open():
			close_all_modals()
			get_viewport().set_input_as_handled()

func _connect_signals() -> void:
	if switch_to_desk_button and not switch_to_desk_button.pressed.is_connected(_on_switch_to_desk_button_pressed):
		switch_to_desk_button.pressed.connect(_on_switch_to_desk_button_pressed)
	if sign_out_button and not sign_out_button.pressed.is_connected(_on_sign_out_button_pressed):
		sign_out_button.pressed.connect(_on_sign_out_button_pressed)
	if refresh_button and not refresh_button.pressed.is_connected(_on_refresh_button_pressed):
		refresh_button.pressed.connect(_on_refresh_button_pressed)

	# Time Speed Controls
	if speed_pause_btn and not speed_pause_btn.pressed.is_connected(_on_speed_pause_pressed):
		speed_pause_btn.pressed.connect(_on_speed_pause_pressed)
	if speed_play_btn and not speed_play_btn.pressed.is_connected(_on_speed_play_pressed):
		speed_play_btn.pressed.connect(_on_speed_play_pressed)
	if speed_fast_btn and not speed_fast_btn.pressed.is_connected(_on_speed_fast_pressed):
		speed_fast_btn.pressed.connect(_on_speed_fast_pressed)

	# Top HUD Telemetry Cards Direct 1-Click Inspection
	if card_yield and not card_yield.gui_input.is_connected(_on_card_yield_gui_input):
		card_yield.gui_input.connect(_on_card_yield_gui_input)
	if card_tax and not card_tax.gui_input.is_connected(_on_card_tax_gui_input):
		card_tax.gui_input.connect(_on_card_tax_gui_input)
	if card_capacity_top and not card_capacity_top.gui_input.is_connected(_on_card_capacity_gui_input):
		card_capacity_top.gui_input.connect(_on_card_capacity_gui_input)
	if card_treasury and not card_treasury.gui_input.is_connected(_on_card_treasury_gui_input):
		card_treasury.gui_input.connect(_on_card_treasury_gui_input)
	if card_approval and not card_approval.gui_input.is_connected(_on_card_approval_gui_input):
		card_approval.gui_input.connect(_on_card_approval_gui_input)
	if card_stability and not card_stability.gui_input.is_connected(_on_card_stability_gui_input):
		card_stability.gui_input.connect(_on_card_stability_gui_input)
	if card_corruption and not card_corruption.gui_input.is_connected(_on_card_corruption_gui_input):
		card_corruption.gui_input.connect(_on_card_corruption_gui_input)
	if card_economy and not card_economy.gui_input.is_connected(_on_card_economy_gui_input):
		card_economy.gui_input.connect(_on_card_economy_gui_input)
	if president_card and not president_card.gui_input.is_connected(_on_president_card_gui_input):
		president_card.gui_input.connect(_on_president_card_gui_input)

	# Floating Telemetry Deck Direct 1-Click Inspection
	if deck_yield_card and not deck_yield_card.gui_input.is_connected(_on_deck_yield_card_gui_input):
		deck_yield_card.gui_input.connect(_on_deck_yield_card_gui_input)
	if deck_tax_card and not deck_tax_card.gui_input.is_connected(_on_deck_tax_card_gui_input):
		deck_tax_card.gui_input.connect(_on_deck_tax_card_gui_input)
	if deck_capacity_card and not deck_capacity_card.gui_input.is_connected(_on_deck_capacity_card_gui_input):
		deck_capacity_card.gui_input.connect(_on_deck_capacity_card_gui_input)
	if deck_welfare_card and not deck_welfare_card.gui_input.is_connected(_on_deck_welfare_card_gui_input):
		deck_welfare_card.gui_input.connect(_on_deck_welfare_card_gui_input)
	if deck_decisions_card and not deck_decisions_card.gui_input.is_connected(_on_deck_decisions_card_gui_input):
		deck_decisions_card.gui_input.connect(_on_deck_decisions_card_gui_input)
	if card_objectives and not card_objectives.gui_input.is_connected(_on_card_objectives_gui_input):
		card_objectives.gui_input.connect(_on_card_objectives_gui_input)
	if events_view_all and not events_view_all.pressed.is_connected(_on_events_view_all_pressed):
		events_view_all.pressed.connect(_on_events_view_all_pressed)

	if nav_overview_button and not nav_overview_button.pressed.is_connected(_on_nav_overview_pressed):
		nav_overview_button.pressed.connect(_on_nav_overview_pressed)
	if nav_cabinet_button and not nav_cabinet_button.pressed.is_connected(_on_nav_cabinet_pressed):
		nav_cabinet_button.pressed.connect(_on_nav_cabinet_pressed)
	if nav_economy_button and not nav_economy_button.pressed.is_connected(_on_nav_economy_pressed):
		nav_economy_button.pressed.connect(_on_nav_economy_pressed)
	if nav_campaign_button and not nav_campaign_button.pressed.is_connected(_on_nav_campaign_pressed):
		nav_campaign_button.pressed.connect(_on_nav_campaign_pressed)
	if nav_diplomacy_button and not nav_diplomacy_button.pressed.is_connected(_on_nav_diplomacy_pressed):
		nav_diplomacy_button.pressed.connect(_on_nav_diplomacy_pressed)
	if nav_briefings_button and not nav_briefings_button.pressed.is_connected(_on_nav_briefings_pressed):
		nav_briefings_button.pressed.connect(_on_nav_briefings_pressed)
	if nav_customise_button and not nav_customise_button.pressed.is_connected(_on_nav_customise_pressed):
		nav_customise_button.pressed.connect(_on_nav_customise_pressed)

	if hotline_phone and not hotline_phone.pressed.is_connected(_on_hotline_phone_pressed):
		hotline_phone.pressed.connect(_on_hotline_phone_pressed)
	if intelligence_dossier and not intelligence_dossier.pressed.is_connected(_on_intelligence_dossier_pressed):
		intelligence_dossier.pressed.connect(_on_intelligence_dossier_pressed)
	if executive_inbox and not executive_inbox.pressed.is_connected(_on_executive_inbox_pressed):
		executive_inbox.pressed.connect(_on_executive_inbox_pressed)
	if blotter_button and not blotter_button.pressed.is_connected(_on_blotter_button_pressed):
		blotter_button.pressed.connect(_on_blotter_button_pressed)
	if window_button and not window_button.pressed.is_connected(_on_capital_window_pressed):
		window_button.pressed.connect(_on_capital_window_pressed)
	if portrait_button and not portrait_button.pressed.is_connected(_on_presidential_portrait_pressed):
		portrait_button.pressed.connect(_on_presidential_portrait_pressed)

	if dismiss_briefing_toast_button and not dismiss_briefing_toast_button.pressed.is_connected(dismiss_session_briefing):
		dismiss_briefing_toast_button.pressed.connect(dismiss_session_briefing)
	if session_briefing_toast and not session_briefing_toast.gui_input.is_connected(_on_session_briefing_toast_gui_input):
		session_briefing_toast.gui_input.connect(_on_session_briefing_toast_gui_input)

	if right_dock and not right_dock.mouse_entered.is_connected(_on_right_dock_mouse_entered):
		right_dock.mouse_entered.connect(_on_right_dock_mouse_entered)
	if right_dock and not right_dock.mouse_exited.is_connected(_on_right_dock_mouse_exited):
		right_dock.mouse_exited.connect(_on_right_dock_mouse_exited)

	if toggle_left_dock_button and not toggle_left_dock_button.pressed.is_connected(_on_toggle_left_dock_pressed):
		toggle_left_dock_button.pressed.connect(_on_toggle_left_dock_pressed)
	if toggle_right_dock_button and not toggle_right_dock_button.pressed.is_connected(_on_toggle_right_dock_pressed):
		toggle_right_dock_button.pressed.connect(_on_toggle_right_dock_pressed)
	if open_cabinet_button and not open_cabinet_button.pressed.is_connected(_on_nav_cabinet_pressed):
		open_cabinet_button.pressed.connect(_on_nav_cabinet_pressed)
	if open_diplomacy_button and not open_diplomacy_button.pressed.is_connected(_on_nav_diplomacy_pressed):
		open_diplomacy_button.pressed.connect(_on_nav_diplomacy_pressed)
	if open_projects_button and not open_projects_button.pressed.is_connected(open_development_modal):
		open_projects_button.pressed.connect(open_development_modal)

	if modal_backdrop and not modal_backdrop.gui_input.is_connected(_on_modal_backdrop_gui_input):
		modal_backdrop.gui_input.connect(_on_modal_backdrop_gui_input)

	if close_briefing_x_button and not close_briefing_x_button.pressed.is_connected(close_all_modals):
		close_briefing_x_button.pressed.connect(close_all_modals)
	if close_briefing_button and not close_briefing_button.pressed.is_connected(close_all_modals):
		close_briefing_button.pressed.connect(close_all_modals)
	if briefing_desk_button and not briefing_desk_button.pressed.is_connected(_on_briefing_desk_button_pressed):
		briefing_desk_button.pressed.connect(_on_briefing_desk_button_pressed)

	if close_hotline_x_button and not close_hotline_x_button.pressed.is_connected(close_all_modals):
		close_hotline_x_button.pressed.connect(close_all_modals)
	if close_hotline_button and not close_hotline_button.pressed.is_connected(close_all_modals):
		close_hotline_button.pressed.connect(close_all_modals)
	if hotline_desk_button and not hotline_desk_button.pressed.is_connected(_on_hotline_desk_button_pressed):
		hotline_desk_button.pressed.connect(_on_hotline_desk_button_pressed)

	if close_dossier_x_button and not close_dossier_x_button.pressed.is_connected(close_all_modals):
		close_dossier_x_button.pressed.connect(close_all_modals)
	if close_dossier_button and not close_dossier_button.pressed.is_connected(close_all_modals):
		close_dossier_button.pressed.connect(close_all_modals)
	if dossier_desk_button and not dossier_desk_button.pressed.is_connected(_on_dossier_desk_button_pressed):
		dossier_desk_button.pressed.connect(_on_dossier_desk_button_pressed)

	# Customisation Modal Signals
	if close_customisation_x_button and not close_customisation_x_button.pressed.is_connected(close_customisation_modal):
		close_customisation_x_button.pressed.connect(close_customisation_modal)
	if close_customisation_button and not close_customisation_button.pressed.is_connected(close_customisation_modal):
		close_customisation_button.pressed.connect(close_customisation_modal)
	if save_customisation_button and not save_customisation_button.pressed.is_connected(save_current_customization):
		save_customisation_button.pressed.connect(save_current_customization)
	if reset_customisation_button and not reset_customisation_button.pressed.is_connected(reset_customization_to_default):
		reset_customisation_button.pressed.connect(reset_customization_to_default)

	if tab_portraits_button and not tab_portraits_button.pressed.is_connected(_on_tab_portraits_pressed):
		tab_portraits_button.pressed.connect(_on_tab_portraits_pressed)
	if tab_desks_button and not tab_desks_button.pressed.is_connected(_on_tab_desks_pressed):
		tab_desks_button.pressed.connect(_on_tab_desks_pressed)
	if tab_seating_button and not tab_seating_button.pressed.is_connected(_on_tab_seating_pressed):
		tab_seating_button.pressed.connect(_on_tab_seating_pressed)
	if tab_walls_button and not tab_walls_button.pressed.is_connected(_on_tab_walls_pressed):
		tab_walls_button.pressed.connect(_on_tab_walls_pressed)
	if tab_carpets_button and not tab_carpets_button.pressed.is_connected(_on_tab_carpets_pressed):
		tab_carpets_button.pressed.connect(_on_tab_carpets_pressed)
	if tab_bookshelves_button and not tab_bookshelves_button.pressed.is_connected(_on_tab_bookshelves_pressed):
		tab_bookshelves_button.pressed.connect(_on_tab_bookshelves_pressed)
	if tab_artwork_button and not tab_artwork_button.pressed.is_connected(_on_tab_artwork_pressed):
		tab_artwork_button.pressed.connect(_on_tab_artwork_pressed)

	# Purchase Modal Signals
	if confirm_purchase_button and not confirm_purchase_button.pressed.is_connected(confirm_purchase_pending_item):
		confirm_purchase_button.pressed.connect(confirm_purchase_pending_item)
	if cancel_purchase_button and not cancel_purchase_button.pressed.is_connected(_close_purchase_confirm_modal):
		cancel_purchase_button.pressed.connect(_close_purchase_confirm_modal)

	# Phase 4 Cabinet Signals
	if appoint_finance_button and not appoint_finance_button.pressed.is_connected(_on_appoint_finance_pressed):
		appoint_finance_button.pressed.connect(_on_appoint_finance_pressed)
	if appoint_interior_button and not appoint_interior_button.pressed.is_connected(_on_appoint_interior_pressed):
		appoint_interior_button.pressed.connect(_on_appoint_interior_pressed)
	if appoint_infrastructure_button and not appoint_infrastructure_button.pressed.is_connected(_on_appoint_infrastructure_pressed):
		appoint_infrastructure_button.pressed.connect(_on_appoint_infrastructure_pressed)

	# Media Desk Signals
	if open_media_desk_button and not open_media_desk_button.pressed.is_connected(open_media_desk_modal):
		open_media_desk_button.pressed.connect(open_media_desk_modal)
	if close_media_desk_x_button and not close_media_desk_x_button.pressed.is_connected(close_media_desk_modal):
		close_media_desk_x_button.pressed.connect(close_media_desk_modal)
	if close_media_desk_button and not close_media_desk_button.pressed.is_connected(close_media_desk_modal):
		close_media_desk_button.pressed.connect(close_media_desk_modal)

	if close_cabinet_appointment_x_button and not close_cabinet_appointment_x_button.pressed.is_connected(close_all_modals):
		close_cabinet_appointment_x_button.pressed.connect(close_all_modals)
	if cancel_appointment_button and not cancel_appointment_button.pressed.is_connected(close_all_modals):
		cancel_appointment_button.pressed.connect(close_all_modals)
	if confirm_appointment_button and not confirm_appointment_button.pressed.is_connected(_on_confirm_appointment_pressed):
		confirm_appointment_button.pressed.connect(_on_confirm_appointment_pressed)

	if candidate_technocrat_button and not candidate_technocrat_button.pressed.is_connected(_on_candidate_technocrat_pressed):
		candidate_technocrat_button.pressed.connect(_on_candidate_technocrat_pressed)
	if candidate_loyalist_button and not candidate_loyalist_button.pressed.is_connected(_on_candidate_loyalist_pressed):
		candidate_loyalist_button.pressed.connect(_on_candidate_loyalist_pressed)
	if candidate_dismiss_button and not candidate_dismiss_button.pressed.is_connected(_on_candidate_dismiss_pressed):
		candidate_dismiss_button.pressed.connect(_on_candidate_dismiss_pressed)

	# Engagement Feature Signals
	if city_scenery and city_scenery.has_signal("project_marker_clicked") and not city_scenery.project_marker_clicked.is_connected(_on_city_scenery_project_marker_clicked):
		city_scenery.project_marker_clicked.connect(_on_city_scenery_project_marker_clicked)
	if active_project_marker_button and not active_project_marker_button.pressed.is_connected(_on_active_project_marker_pressed):
		active_project_marker_button.pressed.connect(_on_active_project_marker_pressed)
	if completed_project_marker_button and not completed_project_marker_button.pressed.is_connected(_on_completed_project_marker_pressed):
		completed_project_marker_button.pressed.connect(_on_completed_project_marker_pressed)

	if diplomatic_folder and not diplomatic_folder.pressed.is_connected(_on_diplomatic_folder_pressed):
		diplomatic_folder.pressed.connect(_on_diplomatic_folder_pressed)
	if accept_dossier_proposal_button and not accept_dossier_proposal_button.pressed.is_connected(_on_accept_dossier_proposal_pressed):
		accept_dossier_proposal_button.pressed.connect(_on_accept_dossier_proposal_pressed)
	if reject_dossier_proposal_button and not reject_dossier_proposal_button.pressed.is_connected(_on_reject_dossier_proposal_pressed):
		reject_dossier_proposal_button.pressed.connect(_on_reject_dossier_proposal_pressed)

	if resolve_friction_button and not resolve_friction_button.pressed.is_connected(_on_resolve_friction_pressed):
		resolve_friction_button.pressed.connect(_on_resolve_friction_pressed)

	if dismiss_project_toast_button and not dismiss_project_toast_button.pressed.is_connected(dismiss_project_completion_toast):
		dismiss_project_toast_button.pressed.connect(dismiss_project_completion_toast)
	if project_completion_toast and not project_completion_toast.gui_input.is_connected(_on_project_completion_toast_gui_input):
		project_completion_toast.gui_input.connect(_on_project_completion_toast_gui_input)

	if close_capital_project_button and not close_capital_project_button.pressed.is_connected(dismiss_capital_project_card):
		close_capital_project_button.pressed.connect(dismiss_capital_project_card)
	if dismiss_project_card_button and not dismiss_project_card_button.pressed.is_connected(dismiss_capital_project_card):
		dismiss_project_card_button.pressed.connect(dismiss_capital_project_card)
	if capital_project_desk_button and not capital_project_desk_button.pressed.is_connected(_on_capital_project_desk_button_pressed):
		capital_project_desk_button.pressed.connect(_on_capital_project_desk_button_pressed)

	if civic_relief_button and not civic_relief_button.pressed.is_connected(_on_civic_relief_pressed):
		civic_relief_button.pressed.connect(_on_civic_relief_pressed)
	if austerity_decree_button and not austerity_decree_button.pressed.is_connected(_on_austerity_decree_pressed):
		austerity_decree_button.pressed.connect(_on_austerity_decree_pressed)

	# Chat Shortcut
	if chat_shortcut_button and not chat_shortcut_button.pressed.is_connected(_on_chat_shortcut_pressed):
		chat_shortcut_button.pressed.connect(_on_chat_shortcut_pressed)
	if close_chat_popup_x_button and not close_chat_popup_x_button.pressed.is_connected(close_all_modals):
		close_chat_popup_x_button.pressed.connect(close_all_modals)
	if send_chat_button and not send_chat_button.pressed.is_connected(_on_send_chat_button_pressed):
		send_chat_button.pressed.connect(_on_send_chat_button_pressed)

	# 10 Bottom Navigation Buttons
	if btn_nav_overview and not btn_nav_overview.pressed.is_connected(_on_btn_nav_overview_pressed):
		btn_nav_overview.pressed.connect(_on_btn_nav_overview_pressed)
	if btn_nav_government and not btn_nav_government.pressed.is_connected(_on_btn_nav_government_pressed):
		btn_nav_government.pressed.connect(_on_btn_nav_government_pressed)
	if btn_nav_economy and not btn_nav_economy.pressed.is_connected(_on_btn_nav_economy_pressed):
		btn_nav_economy.pressed.connect(_on_btn_nav_economy_pressed)
	if btn_nav_policy and not btn_nav_policy.pressed.is_connected(_on_btn_nav_policy_pressed):
		btn_nav_policy.pressed.connect(_on_btn_nav_policy_pressed)
	if btn_nav_development and not btn_nav_development.pressed.is_connected(_on_btn_nav_development_pressed):
		btn_nav_development.pressed.connect(_on_btn_nav_development_pressed)
	if btn_nav_diplomacy and not btn_nav_diplomacy.pressed.is_connected(_on_btn_nav_diplomacy_pressed):
		btn_nav_diplomacy.pressed.connect(_on_btn_nav_diplomacy_pressed)
	if btn_nav_security and not btn_nav_security.pressed.is_connected(_on_btn_nav_security_pressed):
		btn_nav_security.pressed.connect(_on_btn_nav_security_pressed)
	if btn_nav_messages and not btn_nav_messages.pressed.is_connected(_on_btn_nav_messages_pressed):
		btn_nav_messages.pressed.connect(_on_btn_nav_messages_pressed)
	if btn_nav_buffs and not btn_nav_buffs.pressed.is_connected(_on_btn_nav_buffs_pressed):
		btn_nav_buffs.pressed.connect(_on_btn_nav_buffs_pressed)
	if btn_nav_command and not btn_nav_command.pressed.is_connected(_on_btn_nav_command_pressed):
		btn_nav_command.pressed.connect(_on_btn_nav_command_pressed)

	# New Constitutional Portfolio Buttons
	if appoint_defense_button and not appoint_defense_button.pressed.is_connected(_on_appoint_defense_pressed):
		appoint_defense_button.pressed.connect(_on_appoint_defense_pressed)
	if appoint_foreign_affairs_button and not appoint_foreign_affairs_button.pressed.is_connected(_on_appoint_foreign_affairs_pressed):
		appoint_foreign_affairs_button.pressed.connect(_on_appoint_foreign_affairs_pressed)
	if appoint_health_button and not appoint_health_button.pressed.is_connected(_on_appoint_health_pressed):
		appoint_health_button.pressed.connect(_on_appoint_health_pressed)
	if appoint_education_button and not appoint_education_button.pressed.is_connected(_on_appoint_education_pressed):
		appoint_education_button.pressed.connect(_on_appoint_education_pressed)
	if appoint_oil_and_gas_button and not appoint_oil_and_gas_button.pressed.is_connected(_on_appoint_oil_and_gas_pressed):
		appoint_oil_and_gas_button.pressed.connect(_on_appoint_oil_and_gas_pressed)
	if appoint_resources_button and not appoint_resources_button.pressed.is_connected(_on_appoint_resources_pressed):
		appoint_resources_button.pressed.connect(_on_appoint_resources_pressed)

	# Modal Dismiss Buttons
	if close_cmd_x_button and not close_cmd_x_button.pressed.is_connected(close_all_modals):
		close_cmd_x_button.pressed.connect(close_all_modals)

	if btn_cmd_tab_forces and not btn_cmd_tab_forces.pressed.is_connected(_on_cmd_tab_forces_pressed):
		btn_cmd_tab_forces.pressed.connect(_on_cmd_tab_forces_pressed)
	if btn_cmd_tab_internal and not btn_cmd_tab_internal.pressed.is_connected(_on_cmd_tab_internal_pressed):
		btn_cmd_tab_internal.pressed.connect(_on_cmd_tab_internal_pressed)
	if btn_cmd_tab_intel_ai and not btn_cmd_tab_intel_ai.pressed.is_connected(_on_cmd_tab_intel_ai_pressed):
		btn_cmd_tab_intel_ai.pressed.connect(_on_cmd_tab_intel_ai_pressed)
	if btn_cmd_tab_warfare and not btn_cmd_tab_warfare.pressed.is_connected(_on_cmd_tab_warfare_pressed):
		btn_cmd_tab_warfare.pressed.connect(_on_cmd_tab_warfare_pressed)

	if btn_recruit_army and not btn_recruit_army.pressed.is_connected(_on_recruit_army_pressed):
		btn_recruit_army.pressed.connect(_on_recruit_army_pressed)
	if btn_procure_army and not btn_procure_army.pressed.is_connected(_on_procure_army_pressed):
		btn_procure_army.pressed.connect(_on_procure_army_pressed)

	if btn_recruit_navy and not btn_recruit_navy.pressed.is_connected(_on_recruit_navy_pressed):
		btn_recruit_navy.pressed.connect(_on_recruit_navy_pressed)
	if btn_procure_navy and not btn_procure_navy.pressed.is_connected(_on_procure_navy_pressed):
		btn_procure_navy.pressed.connect(_on_procure_navy_pressed)

	if btn_recruit_air and not btn_recruit_air.pressed.is_connected(_on_recruit_air_pressed):
		btn_recruit_air.pressed.connect(_on_recruit_air_pressed)
	if btn_procure_air and not btn_procure_air.pressed.is_connected(_on_procure_air_pressed):
		btn_procure_air.pressed.connect(_on_procure_air_pressed)

	if army_budget_slider and not army_budget_slider.value_changed.is_connected(_on_army_budget_changed):
		army_budget_slider.value_changed.connect(_on_army_budget_changed)
	if navy_budget_slider and not navy_budget_slider.value_changed.is_connected(_on_navy_budget_changed):
		navy_budget_slider.value_changed.connect(_on_navy_budget_changed)
	if air_budget_slider and not air_budget_slider.value_changed.is_connected(_on_air_budget_changed):
		air_budget_slider.value_changed.connect(_on_air_budget_changed)

	if btn_apply_military_budget and not btn_apply_military_budget.pressed.is_connected(_on_apply_military_budget_pressed):
		btn_apply_military_budget.pressed.connect(_on_apply_military_budget_pressed)

	if btn_fund_border and not btn_fund_border.pressed.is_connected(_on_fund_border_pressed):
		btn_fund_border.pressed.connect(_on_fund_border_pressed)
	if btn_expand_police and not btn_expand_police.pressed.is_connected(_on_expand_police_pressed):
		btn_expand_police.pressed.connect(_on_expand_police_pressed)

	if btn_commission_sib and not btn_commission_sib.pressed.is_connected(_on_commission_sib_pressed):
		btn_commission_sib.pressed.connect(_on_commission_sib_pressed)
	if start_sib_project_button and not start_sib_project_button.pressed.is_connected(_on_start_sib_project_pressed):
		start_sib_project_button.pressed.connect(_on_start_sib_project_pressed)

	if btn_upgrade_ai and not btn_upgrade_ai.pressed.is_connected(_on_upgrade_military_ai_pressed):
		btn_upgrade_ai.pressed.connect(_on_upgrade_military_ai_pressed)
	if close_dev_x_button and not close_dev_x_button.pressed.is_connected(close_all_modals):
		close_dev_x_button.pressed.connect(close_all_modals)
	if close_pol_x_button and not close_pol_x_button.pressed.is_connected(close_all_modals):
		close_pol_x_button.pressed.connect(close_all_modals)
	if close_econ_x_button and not close_econ_x_button.pressed.is_connected(close_all_modals):
		close_econ_x_button.pressed.connect(close_all_modals)
	if rate_cut_button and not rate_cut_button.pressed.is_connected(_on_rate_cut_pressed):
		rate_cut_button.pressed.connect(_on_rate_cut_pressed)
	if rate_hike_button and not rate_hike_button.pressed.is_connected(_on_rate_hike_pressed):
		rate_hike_button.pressed.connect(_on_rate_hike_pressed)
	if btn_regime_managed and not btn_regime_managed.pressed.is_connected(_on_regime_managed_pressed):
		btn_regime_managed.pressed.connect(_on_regime_managed_pressed)
	if btn_regime_pegged and not btn_regime_pegged.pressed.is_connected(_on_regime_pegged_pressed):
		btn_regime_pegged.pressed.connect(_on_regime_pegged_pressed)
	if btn_regime_floating and not btn_regime_floating.pressed.is_connected(_on_regime_floating_pressed):
		btn_regime_floating.pressed.connect(_on_regime_floating_pressed)
	if btn_inject_reserves and not btn_inject_reserves.pressed.is_connected(_on_inject_reserves_pressed):
		btn_inject_reserves.pressed.connect(_on_inject_reserves_pressed)
	if btn_sterilize_reserves and not btn_sterilize_reserves.pressed.is_connected(_on_sterilize_reserves_pressed):
		btn_sterilize_reserves.pressed.connect(_on_sterilize_reserves_pressed)
	if btn_defend_currency and not btn_defend_currency.pressed.is_connected(_on_defend_currency_pressed):
		btn_defend_currency.pressed.connect(_on_defend_currency_pressed)
	if btn_boost_exports and not btn_boost_exports.pressed.is_connected(_on_boost_exports_pressed):
		btn_boost_exports.pressed.connect(_on_boost_exports_pressed)
	if btn_tariff_cut and not btn_tariff_cut.pressed.is_connected(_on_tariff_cut_pressed):
		btn_tariff_cut.pressed.connect(_on_tariff_cut_pressed)
	if btn_tariff_hike and not btn_tariff_hike.pressed.is_connected(_on_tariff_hike_pressed):
		btn_tariff_hike.pressed.connect(_on_tariff_hike_pressed)
	if btn_rebalance_budget and not btn_rebalance_budget.pressed.is_connected(_on_rebalance_budget_pressed):
		btn_rebalance_budget.pressed.connect(_on_rebalance_budget_pressed)
	if btn_take_domestic_loan and not btn_take_domestic_loan.pressed.is_connected(_on_take_domestic_loan_pressed):
		btn_take_domestic_loan.pressed.connect(_on_take_domestic_loan_pressed)
	if btn_take_external_loan and not btn_take_external_loan.pressed.is_connected(_on_take_external_loan_pressed):
		btn_take_external_loan.pressed.connect(_on_take_external_loan_pressed)
	if btn_repay_debt and not btn_repay_debt.pressed.is_connected(_on_repay_debt_pressed):
		btn_repay_debt.pressed.connect(_on_repay_debt_pressed)
	if btn_take_recommended_loan and not btn_take_recommended_loan.pressed.is_connected(_on_take_recommended_loan_pressed):
		btn_take_recommended_loan.pressed.connect(_on_take_recommended_loan_pressed)
	if btn_plan_standard and not btn_plan_standard.pressed.is_connected(_on_plan_standard_pressed):
		btn_plan_standard.pressed.connect(_on_plan_standard_pressed)
	if btn_plan_accelerated and not btn_plan_accelerated.pressed.is_connected(_on_plan_accelerated_pressed):
		btn_plan_accelerated.pressed.connect(_on_plan_accelerated_pressed)
	if btn_plan_surplus and not btn_plan_surplus.pressed.is_connected(_on_plan_surplus_pressed):
		btn_plan_surplus.pressed.connect(_on_plan_surplus_pressed)
	if close_msg_x_button and not close_msg_x_button.pressed.is_connected(close_all_modals):
		close_msg_x_button.pressed.connect(close_all_modals)
	if btn_msg_filter_all and not btn_msg_filter_all.pressed.is_connected(_on_msg_filter_all_pressed):
		btn_msg_filter_all.pressed.connect(_on_msg_filter_all_pressed)
	if btn_msg_filter_legislative and not btn_msg_filter_legislative.pressed.is_connected(_on_msg_filter_legislative_pressed):
		btn_msg_filter_legislative.pressed.connect(_on_msg_filter_legislative_pressed)
	if btn_msg_filter_diplomatic and not btn_msg_filter_diplomatic.pressed.is_connected(_on_msg_filter_diplomatic_pressed):
		btn_msg_filter_diplomatic.pressed.connect(_on_msg_filter_diplomatic_pressed)
	if btn_msg_filter_executive and not btn_msg_filter_executive.pressed.is_connected(_on_msg_filter_executive_pressed):
		btn_msg_filter_executive.pressed.connect(_on_msg_filter_executive_pressed)

	if btn_open_legislative_dispatches and not btn_open_legislative_dispatches.pressed.is_connected(_on_open_legislative_dispatches_pressed):
		btn_open_legislative_dispatches.pressed.connect(_on_open_legislative_dispatches_pressed)
	if close_buffs_x_button and not close_buffs_x_button.pressed.is_connected(close_all_modals):
		close_buffs_x_button.pressed.connect(close_all_modals)

	# Modal Action Buttons
	if execute_attack_button and not execute_attack_button.pressed.is_connected(_on_execute_attack_pressed):
		execute_attack_button.pressed.connect(_on_execute_attack_pressed)
	if start_roads_button and not start_roads_button.pressed.is_connected(_on_start_roads_pressed):
		start_roads_button.pressed.connect(_on_start_roads_pressed)
	if start_university_button and not start_university_button.pressed.is_connected(_on_start_university_pressed):
		start_university_button.pressed.connect(_on_start_university_pressed)
	if start_refinery_button and not start_refinery_button.pressed.is_connected(_on_start_refinery_pressed):
		start_refinery_button.pressed.connect(_on_start_refinery_pressed)
	if start_mine_button and not start_mine_button.pressed.is_connected(_on_start_mine_pressed):
		start_mine_button.pressed.connect(_on_start_mine_pressed)
	if start_rail_button and not start_rail_button.pressed.is_connected(_on_start_rail_pressed):
		start_rail_button.pressed.connect(_on_start_rail_pressed)
	if start_port_button and not start_port_button.pressed.is_connected(_on_start_port_pressed):
		start_port_button.pressed.connect(_on_start_port_pressed)
	if start_renewable_button and not start_renewable_button.pressed.is_connected(_on_start_renewable_pressed):
		start_renewable_button.pressed.connect(_on_start_renewable_pressed)
	if start_hospital_button and not start_hospital_button.pressed.is_connected(_on_start_hospital_pressed):
		start_hospital_button.pressed.connect(_on_start_hospital_pressed)
	if start_sez_button and not start_sez_button.pressed.is_connected(_on_start_sez_pressed):
		start_sez_button.pressed.connect(_on_start_sez_pressed)
	if start_supercomputer_button and not start_supercomputer_button.pressed.is_connected(_on_start_supercomputer_pressed):
		start_supercomputer_button.pressed.connect(_on_start_supercomputer_pressed)
	if start_dam_button and not start_dam_button.pressed.is_connected(_on_start_dam_pressed):
		start_dam_button.pressed.connect(_on_start_dam_pressed)
	if propose_bill_button and not propose_bill_button.pressed.is_connected(_on_propose_bill_pressed):
		propose_bill_button.pressed.connect(_on_propose_bill_pressed)
	if vote_bill_button and not vote_bill_button.pressed.is_connected(_on_vote_bill_pressed):
		vote_bill_button.pressed.connect(_on_vote_bill_pressed)
	if veto_bill_button and not veto_bill_button.pressed.is_connected(_on_veto_bill_pressed):
		veto_bill_button.pressed.connect(_on_veto_bill_pressed)
	if buy_buff1_button and not buy_buff1_button.pressed.is_connected(_on_buy_buff1_pressed):
		buy_buff1_button.pressed.connect(_on_buy_buff1_pressed)
	if econ_desk_link_button and not econ_desk_link_button.pressed.is_connected(_on_econ_desk_link_pressed):
		econ_desk_link_button.pressed.connect(_on_econ_desk_link_pressed)
	if troops_slider and not troops_slider.value_changed.is_connected(_on_troops_slider_changed):
		troops_slider.value_changed.connect(_on_troops_slider_changed)

func _apply_tooltips() -> void:
	if window_button:
		window_button.tooltip_text = "Capital Vista: Inspect current capital development and atmospheric lighting."
	if portrait_button:
		portrait_button.tooltip_text = "Presidential Portrait: View executive mandate and customize presidential portrait & flag."
	if hotline_phone:
		hotline_phone.tooltip_text = "Presidential Hotline: Access secure diplomatic lines to foreign heads of state."
	if intelligence_dossier:
		intelligence_dossier.tooltip_text = "Classified Dossier: Review defense readiness and sovereign threats."
	if executive_inbox:
		executive_inbox.tooltip_text = "Executive Memoranda: Review comprehensive presidential situation briefing."
	if blotter_button:
		blotter_button.tooltip_text = "Executive Blotter: Click to inspect presidential briefing or daily schedule."
	if nav_customise_button:
		nav_customise_button.tooltip_text = "Office Décor: Customise presidential portrait, flag, furniture, and interior architecture."

	# Time Speed Controls Tooltips
	if speed_pause_btn:
		speed_pause_btn.tooltip_text = "Pause simulation time (⏸)"
		speed_pause_btn.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	if speed_play_btn:
		speed_play_btn.tooltip_text = "Run simulation at normal speed (► 1.0x)"
		speed_play_btn.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	if speed_fast_btn:
		speed_fast_btn.tooltip_text = "Fast-forward simulation (►► 2.0x)"
		speed_fast_btn.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND

	if events_view_all:
		events_view_all.tooltip_text = "Open full Situation Briefing and Intel Reports"
		events_view_all.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
	if open_projects_button:
		open_projects_button.tooltip_text = "National Infrastructure Projects: Construct roads, university, refinery, and mines."

	# Interactive HUD and Telemetry Cards
	var clickable_cards := [
		{"node": president_card, "tip": "Presidential Profile: View executive mandate and customize portrait."},
		{"node": card_treasury, "tip": "National Treasury: View central bank reserves and fiscal policy."},
		{"node": card_approval, "tip": "Public Approval: View public sentiment and situation briefing."},
		{"node": card_stability, "tip": "National Stability: View stability metrics and security reports."},
		{"node": card_corruption, "tip": "Corruption Index: National integrity, transparency rating, and anti-corruption control."},
		{"node": card_economy, "tip": "Military & Defense: View military readiness and command operations."},
		{"node": deck_yield_card, "tip": "National Yield: View economic output and GDP breakdown."},
		{"node": deck_tax_card, "tip": "Taxation: View tax revenue and fiscal adjustments."},
		{"node": deck_capacity_card, "tip": "State Capacity: View infrastructure projects and civil service."},
		{"node": deck_welfare_card, "tip": "Public Welfare: View health, education, and social programs."},
		{"node": deck_decisions_card, "tip": "Strategic Decrees: Propose or enact legislative bills."},
		{"node": card_objectives, "tip": "National Objectives: View priority milestones and infrastructure development."}
	]
	for item in clickable_cards:
		var n: Control = item.get("node") as Control
		if n:
			n.mouse_filter = Control.MOUSE_FILTER_STOP
			n.mouse_default_cursor_shape = Control.CURSOR_POINTING_HAND
			n.tooltip_text = str(item.get("tip"))

# ==============================================================================
# 5. STATE CONNECTOR & SYNCHRONIZATION
# ==============================================================================
func load_live_state() -> bool:
	if not Profiles.active().is_empty():
		return load_state_from_file(Profiles.active().path_join(Profiles.STATE))
	var path_to_load := DEFAULT_STATE_FILE
	var cl_args := OS.get_cmdline_args()
	for arg in cl_args:
		if arg.begins_with("--state-file="):
			path_to_load = arg.split("=")[1].strip_edges()
			break

	var env_path := OS.get_environment("REPUBLIC_STATE_FILE")
	if not env_path.is_empty():
		path_to_load = env_path

	if not FileAccess.file_exists(path_to_load) and FileAccess.file_exists(USER_STATE_FILE):
		path_to_load = USER_STATE_FILE

	return load_state_from_file(path_to_load)

func load_state_from_file(file_path: String) -> bool:
	current_state_path = file_path
	if not FileAccess.file_exists(file_path):
		display_missing_state()
		return false

	var file := FileAccess.open(file_path, FileAccess.READ)
	if file == null:
		display_missing_state()
		return false

	var text := file.get_as_text()
	file.close()

	if text.strip_edges().is_empty():
		display_missing_state()
		return false

	var json_res: Variant = JSON.parse_string(text)
	if not (json_res is Dictionary):
		display_corrupted_state()
		return false

	var state: Dictionary = json_res
	if state.is_empty():
		display_missing_state()
		return false

	apply_state(state)
	return true

func display_missing_state() -> void:
	if journal.is_inside_tree():
		playing.enabled = false
		journal.sync({})
		if study:
			study.update_capital({})
	latest_state = {}
	if country_label:
		country_label.text = "Country: [No State Loaded]"
	if treasury_label:
		treasury_label.text = "Treasury: [No State Loaded]"
	if approval_label:
		approval_label.text = "Approval: [No State Loaded]"
	if stability_label:
		stability_label.text = "Stability: [No State Loaded]"
	if corruption_label:
		corruption_label.text = "Corruption: [No State Loaded]"
	if business_confidence_label:
		business_confidence_label.text = "BCI: [No State Loaded]"
	if defcon_label:
		defcon_label.text = "Defense: [No State Loaded]"
	if simulation_time_label:
		simulation_time_label.text = "Simulation Time: [No State Loaded]"

	if cabinet_summary_label:
		cabinet_summary_label.text = "Cabinet: [No State Loaded]"
	if civil_service_label:
		civil_service_label.text = "Civil Service Merit: [No State Loaded]"
	if corruption_control_label:
		corruption_control_label.text = "Corruption Control: [No State Loaded]"
	if ruling_party_label:
		ruling_party_label.text = "Ruling Party: [No State Loaded]"
	if polling_support_label:
		polling_support_label.text = "National Polling: [No State Loaded]"

	_clear_cabinet_portfolios_ui()

	if military_readiness_label:
		military_readiness_label.text = "Readiness: [No State Loaded]"
	if active_crisis_label:
		active_crisis_label.text = "Active Crisis: [No State Loaded]"
	if gdp_label:
		gdp_label.text = "GDP: [No State Loaded]"
	if offline_briefing_label:
		offline_briefing_label.text = "Simulation: [No State Loaded]"

	if active_project_label:
		active_project_label.text = "Active Project: None"
	if status_ticker_label:
		status_ticker_label.text = "Executive Briefing: No Republic state loaded. Launch simulation watcher daemon."
	if state_status_label:
		state_status_label.text = "Status: [No State Loaded]"

	if customisation_treasury_label:
		customisation_treasury_label.text = "Available Treasury: [No State Loaded]"

	# Ensure decor plaque indicates uninitialized state
	if portrait_name_label:
		var p_id: String = str(active_customization.get("selected_portrait_id", "portrait_m1"))
		var p: Dictionary = ExecutiveOfficeCatalog.get_portrait(p_id)
		portrait_name_label.text = "PRES. " + str(p.get("name", "ALEXANDER VANCE")).to_upper()
	if portrait_party_label:
		portrait_party_label.text = "Party: [No State Loaded]"
	if flag_emblem_label:
		flag_emblem_label.text = "REPUBLIC"

	# Scenery and living visual feedback resets
	if city_scenery and city_scenery.has_method("set_state_metrics"):
		city_scenery.set_state_metrics(50.0, 50.0, "None", "None")
	update_portrait_state_feedback(50.0, 50.0, false)
	update_flag_state_feedback(50.0, false)
	set_hotline_badge(false)
	_reset_modern_office_visuals_to_missing()
	set_dossier_badge(false)
	set_inbox_badge(false)
	dismiss_session_briefing()

	state_cleared.emit()

func display_corrupted_state() -> void:
	display_missing_state()
	if status_ticker_label:
		status_ticker_label.text = "Executive Warning: Corrupted JSON encountered in simulation state file."
	if state_status_label:
		state_status_label.text = "Status: Corrupt State JSON"

func apply_state(state: Dictionary) -> void:
	if journal.is_inside_tree():
		playing.start(current_state_path,PlayClock.report(state))
		journal.sync(state)
	if study:
		study.update_capital(state)
	if guide.is_inside_tree():
		guide.office(state, latest_state)
	if journal.compact:
		guide.dismiss()
	news_rail.publish(state)
	latest_state = state
	var design = state.get("flag_data")
	founding_flag = design.duplicate() if design is Dictionary else {}
	_sync_national_flag()
	var country_id := str(state.get("country_id", "player-country"))
	if study and not country_id.is_empty() and country_id != furnished_country:
		_finish_study_preview()
		load_saved_customization(country_id)
		if customisation_modal.visible:
			_populate_catalog_category(current_customization_category)

	# 1. Top HUD Bar: Live authoritatively connected values
	var country_name := str(state.get("country_name", "[No State Loaded]"))
	if country_label:
		country_label.text = "Country: " + country_name

	if treasury_label:
		var treas := str(state.get("treasury", ""))
		if treas.is_empty() and state.has("treasury_balance"):
			var bal: float = float(state.get("treasury_balance", 0.0))
			treas = "R " + _format_number_commas(bal)
		treasury_label.text = "Treasury: " + (treas if not treas.is_empty() else "[No State Loaded]")

	if customisation_treasury_label:
		var treas_val := str(state.get("treasury", ""))
		if treas_val.is_empty() and state.has("treasury_balance"):
			treas_val = "R " + _format_number_commas(float(state.get("treasury_balance", 0.0)))
		customisation_treasury_label.text = "Available Treasury: " + (treas_val if not treas_val.is_empty() else "[No State Loaded]")

	if approval_label:
		var appr := str(state.get("approval", ""))
		if appr.is_empty() and state.has("approval_rating"):
			appr = str(state.get("approval_rating", 0.0)) + "%"
		approval_label.text = "Approval: " + (appr if not appr.is_empty() else "[No State Loaded]")

	if stability_label:
		var stab := str(state.get("stability", ""))
		if stab.is_empty() and state.has("stability_rating"):
			stab = str(state.get("stability_rating", 0.0)) + "%"
		stability_label.text = "Stability: " + (stab if not stab.is_empty() else "[No State Loaded]")

	if corruption_label:
		var corr_val: float = float(state.get("corruption_index", 25.0))
		var corr_str: String = str(state.get("corruption", ""))
		if corr_str.is_empty():
			corr_str = "%0.1f%%" % corr_val
		corruption_label.text = "Corruption: " + corr_str

		if corr_val < 25.0:
			corruption_label.set("theme_override_colors/font_color", Color(0.2, 0.85, 0.45))
		elif corr_val <= 50.0:
			corruption_label.set("theme_override_colors/font_color", Color(0.95, 0.75, 0.2))
		else:
			corruption_label.set("theme_override_colors/font_color", Color(0.95, 0.3, 0.3))

		if corruption_delta and corruption_delta_label:
			if previous_corruption_val >= 0.0 and abs(corr_val - previous_corruption_val) > 0.05:
				var d: float = corr_val - previous_corruption_val
				corruption_delta.visible = true
				if d > 0:
					corruption_delta_label.text = "+%0.1f%%" % d
					corruption_delta_label.set("theme_override_colors/font_color", Color(0.95, 0.3, 0.3))
				else:
					corruption_delta_label.text = "%0.1f%%" % d
					corruption_delta_label.set("theme_override_colors/font_color", Color(0.2, 0.85, 0.45))

			else:
				corruption_delta.visible = false
			previous_corruption_val = corr_val

	if business_confidence_label:
		var bci_score: float = float(state.get("business_confidence_score", 65.0))
		var bci_status: String = str(state.get("business_confidence_status", "Moderate Growth 🟡"))
		business_confidence_label.text = "BCI: %0.1f (%s)" % [bci_score, bci_status]
		if bci_score >= 70.0:
			business_confidence_label.set("theme_override_colors/font_color", Color(0.2, 0.85, 0.45))
		elif bci_score >= 50.0:
			business_confidence_label.set("theme_override_colors/font_color", Color(0.95, 0.75, 0.2))
		else:
			business_confidence_label.set("theme_override_colors/font_color", Color(0.95, 0.3, 0.3))

	if simulation_time_label:
		var stime := str(state.get("simulation_time", "[No State Loaded]"))
		simulation_time_label.text = "Simulation Time: " + stime

	if defcon_label:
		var defcon := str(state.get("defcon_level", ""))
		var mil_readiness := str(state.get("military_readiness", ""))
		var defense_str := ""
		if not defcon.is_empty() and not mil_readiness.is_empty():
			defense_str = "%s | %s" % [defcon, mil_readiness]
		elif not defcon.is_empty():
			defense_str = defcon
		elif not mil_readiness.is_empty():
			defense_str = mil_readiness
		else:
			defense_str = "[No State Loaded]"
		defcon_label.text = "Defense: " + defense_str

	# 2. Left Dock: Domestic Governance
	if cabinet_summary_label:
		cabinet_summary_label.text = str(state.get("cabinet_summary", "Finance: Vacant | Interior: Vacant"))
	if civil_service_label:
		var cs_val := float(state.get("civil_service_quality", 0.3)) * 100.0
		civil_service_label.text = "Civil Service Merit: %0.0f%%" % cs_val
	if corruption_control_label:
		var cc_val := float(state.get("corruption_control", 0.3)) * 100.0
		corruption_control_label.text = "Corruption Control: %0.0f%%" % cc_val
	if ruling_party_label:
		ruling_party_label.text = "Ruling Party: " + str(state.get("ruling_party", "None"))
	if polling_support_label:
		var poll_val := float(state.get("polling_support", 0.0))
		polling_support_label.text = "National Polling: %0.1f%%" % poll_val

	_update_cabinet_portfolios_ui(state)

	# 3. Right Dock: Geopolitics & Foreign Affairs
	if military_readiness_label:
		military_readiness_label.text = "Military Readiness: " + str(state.get("military_readiness", "85% Operational"))
	if active_crisis_label:
		var crisis := str(state.get("active_crisis", "None"))
		active_crisis_label.text = "Active Crisis: " + crisis
	if gdp_label:
		gdp_label.text = "GDP: " + str(state.get("gdp_formatted", "R 450B"))
	if offline_briefing_label:
		offline_briefing_label.text = str(state.get("offline_briefing_summary", "Simulation aligned."))

	# 4. Bottom Dock: Projects & Ticker
	if active_project_label:
		var proj := str(state.get("active_project", "None"))
		active_project_label.text = "Active Project: " + proj
	if status_ticker_label:
		var latest_result := str(state.get("latest_decision_result", ""))
		if latest_result.is_empty():
			latest_result = str(state.get("status_message", "Presidential executive office online."))
		status_ticker_label.text = "Executive Briefing: " + latest_result
	if state_status_label:
		state_status_label.text = "Status: Connected to live Republic simulation state"

	# 5. Environment Decor Dynamic Updates (Respecting selected portrait & flag)
	if portrait_name_label:
		var p_id: String = str(active_customization.get("selected_portrait_id", "portrait_m1"))
		var p: Dictionary = ExecutiveOfficeCatalog.get_portrait(p_id)
		var p_name: String = str(p.get("name", "Alexander Vance")).to_upper()
		portrait_name_label.text = "PRES. " + p_name
	if portrait_party_label:
		portrait_party_label.text = "Party: " + str(state.get("ruling_party", "Independent Sovereign"))
	if flag_emblem_label:
		var code := country_name.replace("Federal Republic of ", "").replace("Republic of ", "").strip_edges()
		flag_emblem_label.text = code.to_upper() if not code.is_empty() else "REPUBLIC"

	# 6. Presidential Situation Briefing Modal Updates
	if briefing_active_project_label:
		var proj_name := str(state.get("active_project", "None"))
		briefing_active_project_label.text = "Active Project: " + proj_name + (" (In Progress)" if proj_name != "None" else " (Zero active infrastructure programs)")
	if briefing_decisions_label:
		var dec := str(state.get("latest_decision_result", ""))
		if dec.is_empty():
			dec = str(state.get("status_message", "No recent executive decrees issued."))
		briefing_decisions_label.text = "Latest Decision: " + dec
	if briefing_crisis_label:
		var cr := str(state.get("active_crisis", "None"))
		var cr_details := str(state.get("active_crisis_details", "State institutions stable. Sovereign order maintained."))
		briefing_crisis_label.text = "Crisis Status: %s — %s" % [cr, cr_details]
	if briefing_capacity_label:
		briefing_capacity_label.text = "State Capacity: " + str(state.get("state_capacity_summary", "Civil Service: 80% | Corruption: 30% | Infrastructure: 30%"))
	if briefing_fiscal_label:
		var fisc := str(state.get("fiscal_report_summary", "No quarterly fiscal reports recorded"))
		var treas := str(state.get("treasury", "[No State Loaded]"))
		briefing_fiscal_label.text = "Fiscal Report: %s | Liquid Reserves: %s" % [fisc, treas]
	if briefing_defense_label:
		briefing_defense_label.text = "Defense Posture: %s | %s" % [str(state.get("defcon_level", "DEFCON 5 (Peacetime Watch)")), str(state.get("military_readiness", "Armed Forces Operational"))]
	if briefing_offline_label:
		briefing_offline_label.text = str(state.get("offline_briefing_summary", "Offline Status: Real-time simulation aligned. Zero pending offline cycles."))
	if briefing_unsupported_label:
		briefing_unsupported_label.text = "Global Intelligence Wire: [Live simulation feed offline / pending support]"

	# Phase 2: Proactive Chief of Staff Briefing & Recommendations
	_update_chief_of_staff_briefing_ui(state)

	# Phase 3: Living Media Environment & Action Management
	_update_media_environment_briefing_ui(state)

	# Media Desk Modal Updates
	_update_media_desk_modal(state)

	# Phase 3: Private Sector Inbound Proposals & Investment
	_update_private_sector_investment_briefing_ui(state)

	# 7. Hotline & Classified Dossier Modal Updates
	if hotline_status_label:
		hotline_status_label.text = "Secure diplomatic line operational. Connects directly to foreign heads of state."
	if hotline_standing_label:
		hotline_standing_label.text = "Diplomatic Standing: %s | Bilateral recognition & trade managed in Foreign Affairs." % str(state.get("status_message", "Connected to live simulation"))

	# Phase 2: Proactive National Security Leadership & Assessment
	_update_security_leadership_dossier_ui(state)

	if dossier_defense_label:
		var defcon_dossier := str(state.get("defcon_level", "DEFCON 5 (Peacetime Watch)"))
		var readiness_dossier := str(state.get("military_readiness", "85.0% Operational"))
		var sec_summary := str(state.get("security_assessment_summary", ""))
		if not sec_summary.is_empty():
			dossier_defense_label.text = "Defense Readiness: %s | %s\nAssessment: %s" % [defcon_dossier, readiness_dossier, sec_summary]
		else:
			dossier_defense_label.text = "Defense Readiness: %s | %s" % [defcon_dossier, readiness_dossier]
	if dossier_crisis_label:
		var sec_threats_list = state.get("security_threats", [])
		var threat_summary := ""
		if sec_threats_list is Array and not sec_threats_list.is_empty():
			threat_summary = "Active Security Threats: %d tracked by National Command." % sec_threats_list.size()
		else:
			threat_summary = "State institutions stable. Sovereign order maintained."
		dossier_crisis_label.text = "Active National Threat: %s — %s" % [str(state.get("active_crisis", "None")), threat_summary]
	if dossier_espionage_label:
		dossier_espionage_label.text = "Covert Intelligence Operations: [Feature not yet supported by simulation engine]"

	# 8. Living Capital Window Scenery: state-driven skyline reaction
	var curr_active_proj := str(state.get("active_project", "None"))
	var curr_completed_summary := ""
	if state.has("completed_projects_summary"):
		curr_completed_summary = str(state.get("completed_projects_summary"))
	elif state.has("completed_projects"):
		var cp = state.get("completed_projects")
		if cp is Array:
			curr_completed_summary = ", ".join(PackedStringArray(cp))
		else:
			curr_completed_summary = str(cp)
	if curr_completed_summary.is_empty():
		curr_completed_summary = "None"

	if city_scenery and city_scenery.has_method("set_state_metrics"):
		var app_val := float(state.get("approval_rating", 68.5))
		var stab_val := float(state.get("stability_rating", 85.0))
		var act_proj := str(state.get("active_project", "None"))
		var act_crisis := str(state.get("active_crisis", "None"))
		var first_comp := curr_completed_summary.split(",")[0].strip_edges()
		city_scenery.set_state_metrics(app_val, stab_val, act_proj, act_crisis, first_comp)

	if active_project_marker_button:
		active_project_marker_button.visible = (curr_active_proj != "None" and not curr_active_proj.is_empty())
	if completed_project_marker_button:
		completed_project_marker_button.visible = (curr_completed_summary != "None" and not curr_completed_summary.is_empty())

	# 8b. Project Completion Moment Detection
	var latest_dec := str(state.get("latest_decision_result", ""))
	var is_project_finished := false
	var finished_name := ""

	if not previous_active_project.is_empty() and previous_active_project != "None" and (curr_active_proj != previous_active_project or curr_active_proj == "None"):
		if curr_completed_summary.contains(previous_active_project) or (state.has("completed_projects") and state.get("completed_projects") is Array and state.get("completed_projects").has(previous_active_project)) or latest_dec.contains("Completed") or latest_dec.contains("commissioned"):
			is_project_finished = true
			finished_name = previous_active_project
	elif not previous_completed_projects.is_empty() and curr_completed_summary != previous_completed_projects and curr_completed_summary != "None":
		is_project_finished = true
		finished_name = curr_completed_summary.split(",")[0].strip_edges()

	if is_project_finished and not finished_name.is_empty():
		var app_delta_str := ""
		if state.has("latest_approval_delta"):
			app_delta_str = str(state.get("latest_approval_delta"))
		elif not previous_state.is_empty() and previous_state.has("approval_rating") and state.has("approval_rating"):
			var diff := float(state.get("approval_rating", 0.0)) - float(previous_state.get("approval_rating", 0.0))
			app_delta_str = ("+" if diff >= 0 else "") + "%0.1f%%" % diff

		var stab_delta_str := ""
		if state.has("latest_stability_delta"):
			stab_delta_str = str(state.get("latest_stability_delta"))
		elif not previous_state.is_empty() and previous_state.has("stability_rating") and state.has("stability_rating"):
			var diff := float(state.get("stability_rating", 0.0)) - float(previous_state.get("stability_rating", 0.0))
			stab_delta_str = ("+" if diff >= 0 else "") + "%0.1f%%" % diff

		var cap_delta_str := ""
		if state.has("latest_capacity_delta"):
			cap_delta_str = str(state.get("latest_capacity_delta"))
		elif state.has("infrastructure_condition"):
			var ic_val := float(state.get("infrastructure_condition", 0.85))
			if ic_val <= 1.0:
				ic_val *= 100.0
			cap_delta_str = "%0.1f%% Condition" % ic_val

		trigger_project_completion(finished_name, app_delta_str, stab_delta_str, cap_delta_str)

	previous_active_project = curr_active_proj
	previous_completed_projects = curr_completed_summary

	# 9. Soft Identity Feedback (Portrait Frame Glow & Flag Dynamic Sway)
	var appr_num := float(state.get("approval_rating", 68.5))
	var stab_num := float(state.get("stability_rating", 85.0))
	var cr_name := str(state.get("active_crisis", "None"))
	var has_crisis := (not cr_name.is_empty() and cr_name != "None" and cr_name != "[No State Loaded]")
	update_portrait_state_feedback(appr_num, stab_num, has_crisis)
	update_flag_state_feedback(stab_num, has_crisis)

	# 10. Desk Notification Badges & Diplomatic Dossiers
	var defcon := str(state.get("defcon_level", "DEFCON 5"))
	var mil_threat := (not defcon.begins_with("DEFCON 5") and not defcon.is_empty() and defcon != "[No State Loaded]")

	var sec_threats_arr = state.get("security_threats", [])
	var has_urgent_security_threat := false
	if sec_threats_arr is Array:
		for t in sec_threats_arr:
			if t is Dictionary:
				var sev_str: String = str(t.get("severity", ""))
				var conf_str: String = str(t.get("confidence", ""))
				if sev_str == "Critical" or sev_str == "Severe" or conf_str == "Confirmed":
					has_urgent_security_threat = true
					break

	if has_crisis:
		if not hotline_badge_dismissed:
			set_hotline_badge(true, "!")
	else:
		set_hotline_badge(false)

	if mil_threat or has_crisis or has_urgent_security_threat:
		if not dossier_badge_dismissed:
			set_dossier_badge(true, "!")
	else:
		set_dossier_badge(false)

	var dec_res := str(state.get("latest_decision_result", ""))
	var has_pending := dec_res.contains("Pending") or state.has("pending_decision")
	var recs_val = state.get("chief_of_staff_recommendations", [])
	var read_recs: Array = notification_ledger.get("read_recommendation_ids", [])
	var pending_cos_count := 0
	var unread_cos_count := 0
	if recs_val is Array:
		for r in recs_val:
			if r is Dictionary and str(r.get("status", "Pending")) == "Pending":
				pending_cos_count += 1
				var r_id := str(r.get("id", ""))
				if r_id.is_empty():
					r_id = str(r.get("title", ""))
				if not read_recs.has(r_id):
					unread_cos_count += 1

	var current_dec_sig := ""
	if has_pending:
		current_dec_sig = dec_res + "|" + str(state.get("active_crisis", "")) + "|" + str(state.get("pending_decision", ""))
	var seen_dec_sig := str(notification_ledger.get("inbox_seen_decision", ""))
	var has_new_pending_decision: bool = has_pending and (current_dec_sig != seen_dec_sig)

	if unread_cos_count > 0 or has_new_pending_decision:
		inbox_badge_dismissed = false
		notification_ledger["inbox_dismissed"] = false

	if (pending_cos_count > 0 or has_pending) and unread_cos_count == 0 and not has_new_pending_decision and bool(notification_ledger.get("inbox_dismissed", false)):
		inbox_badge_dismissed = true

	if not inbox_badge_dismissed and (has_pending or pending_cos_count > 0):
		var effective_unread: int = unread_cos_count + (1 if has_new_pending_decision else 0)
		var badge_count: int = int(max(1, effective_unread if effective_unread > 0 else pending_cos_count))
		set_inbox_badge(true, str(badge_count))
	else:
		set_inbox_badge(false)

	_update_diplomatic_dossiers_ui(state)

	# 11. Session Briefing Toast Update
	update_session_briefing(state)
	if session_briefing_toast and not session_briefing_toast.visible:
		if not journal.compact:
			show_session_briefing(true)

	# 12. Critical Alert Trigger
	if has_crisis and not journal.compact:
		trigger_dock_alert("right")

	_update_modern_office_visuals(state)
	previous_state = state.duplicate(true)
	state_loaded.emit(state)

func _update_modern_office_visuals(state: Dictionary) -> void:
	# 1. TopBar President Card
	if top_president_name:
		var p_name := str(state.get("current_president", "")).strip_edges()
		if p_name.is_empty():
			p_name = str(state.get("president_name", "")).strip_edges()
		if p_name.is_empty():
			top_president_name.text = str(state.get("player_display_name", "[Unavailable]"))
		else:
			top_president_name.text = p_name

	var player_gender: String = str(state.get("player_gender", "Female"))
	var player_title: String = str(state.get("player_title", "Madam President" if player_gender.to_lower() == "female" else "Mr. President"))
	var player_avatar: String = str(state.get("player_avatar", "👩‍💼" if player_gender.to_lower() == "female" else "👨‍💼"))
	if top_president_avatar:
		var serving := str(state.get("current_president",""))
		if not serving.is_empty() and serving != str(state.get("player_display_name","")):
			player_avatar = "★"
			player_title = "President"
		top_president_avatar.text = player_avatar
	if top_president_role:
		top_president_role.text = player_title

	if top_president_term:
		if state.has("simulation_day"):
			var terms: Array = state.get("presidential_terms", [])
			var serving := str(state.get("current_president",""))
			var count := 0
			for term in terms:
				if term.get("President", term.get("president", "")) == serving:
					count += 1
			top_president_term.text = ("Term %d   |   " % count if count and not serving.is_empty() else "") + "Day %d" % state.simulation_day
		else:
			top_president_term.text = "[Unavailable]"

	# 2. Honest TopBar Delta Pills (Computed dynamically against previous_state; zero mock numbers)
	_update_topbar_delta_pills(state)

	# 3. Floating Telemetry Deck (Zero mock numbers; honest data display)
	if deck_yield_val:
		var y_val := str(state.get("gdp_formatted", "")).strip_edges()
		deck_yield_val.text = y_val if not y_val.is_empty() else "[Unavailable]"

	if deck_tax_val:
		var tax_rate := str(state.get("income_tax_rate_formatted", "")).strip_edges()
		var tax_rev := str(state.get("tax_revenue_formatted", "")).strip_edges()
		if not tax_rate.is_empty() and not tax_rev.is_empty():
			deck_tax_val.text = "%s (%s)" % [tax_rate, tax_rev]
		elif not tax_rate.is_empty():
			deck_tax_val.text = tax_rate
		else:
			deck_tax_val.text = "[Unavailable]"

	if deck_cap_val and deck_cap_bar:
		if state.has("civil_service_quality"):
			var cs_val: float = float(state.get("civil_service_quality", 0.0)) * 100.0
			deck_cap_val.text = "%0.0f%%" % cs_val
			deck_cap_bar.value = cs_val
		else:
			deck_cap_val.text = "[Unavailable]"
			deck_cap_bar.value = 0.0

	if deck_welfare_val and deck_welfare_bar:
		if state.has("approval_rating"):
			var app_val: float = float(state.get("approval_rating", 0.0))
			deck_welfare_val.text = "%0.0f%%" % app_val
			deck_welfare_bar.value = app_val
		else:
			deck_welfare_val.text = "[Unavailable]"
			deck_welfare_bar.value = 0.0

	if deck_dec_name1 and deck_dec_status1:
		var latest_dec := str(state.get("latest_decision_result", "")).strip_edges()
		if latest_dec.is_empty() or latest_dec == "None":
			deck_dec_name1.text = "[No Decisions]"
			deck_dec_status1.text = "Idle"
		else:
			deck_dec_name1.text = latest_dec if latest_dec.length() <= 26 else (latest_dec.substr(0, 23) + "...")
			deck_dec_status1.text = "Processed"

	if deck_dec_name2 and deck_dec_status2:
		var active_p := str(state.get("active_project", "")).strip_edges()
		if active_p.is_empty() or active_p == "None":
			deck_dec_name2.text = "None"
			deck_dec_status2.text = "Idle"
		else:
			deck_dec_name2.text = active_p
			deck_dec_status2.text = "In Progress"

	# 4. Right Side Current Objectives (Honest states without mock fallbacks)
	if obj_val1 and obj_bar1:
		if state.has("approval_rating"):
			var cur_app: float = float(state.get("approval_rating", 0.0))
			obj_val1.text = "%0.0f%%" % cur_app
			obj_bar1.value = min(100.0, (cur_app / 70.0) * 100.0)
		else:
			obj_val1.text = "[Unavailable]"
			obj_bar1.value = 0.0

	if obj_val2 and obj_bar2:
		var p_name := str(state.get("active_project", "")).strip_edges()
		if not p_name.is_empty() and p_name != "None":
			var p_prog: float = float(state.get("active_project_progress", 0.0))
			obj_val2.text = "%0.0f%%" % p_prog
			obj_bar2.value = p_prog
		elif p_name == "None":
			obj_val2.text = "None"
			obj_bar2.value = 0.0
		else:
			obj_val2.text = "[Unavailable]"
			obj_bar2.value = 0.0

	if obj_val3 and obj_bar3:
		var career := PlayClock.report(state)
		if not career.is_empty():
			obj_val3.text = "%dh" % ceili(float(career.seconds_remaining)/3600)
			obj_bar3.value = 100.0 * (1.0 - float(career.seconds_remaining)/PlayClock.PERIOD)
		else:
			obj_val3.text = "[Unavailable]"
			obj_bar3.value = 0.0

	if obj_val4 and obj_bar4:
		if state.has("treasury_balance"):
			var treas_bal: float = float(state.get("treasury_balance", 0.0))
			var t_millions: float = treas_bal / 1000000.0
			obj_val4.text = "%0.1fM" % t_millions
			obj_bar4.value = min(100.0, (treas_bal / 300000000.0) * 100.0)
		else:
			obj_val4.text = "[Unavailable]"
			obj_bar4.value = 0.0

	# 5. Populate Dynamic Events
	_populate_dynamic_events(state)

	# 6. Update Constitutional Portfolios: Education, Oil & Gas, Resources
	_update_portfolio_card_education(state)
	_update_portfolio_card_oil_and_gas(state)
	_update_portfolio_card_resources(state)

	# 7. Update Press Secretary Section
	_update_press_secretary(state)

	# 8. Update Subsystem Modals
	_update_command_centre_modal(state)
	_update_development_modal_requirements(state)
	_update_policy_and_bills_modal(state)
	_update_economy_central_bank_modal(state)
	_update_rural_road_briefing(state)
	_update_national_record(state)
	_update_messages_modal(state)

func _update_topbar_delta_pills(state: Dictionary) -> void:
	if previous_state.is_empty():
		if top_treasury_delta: top_treasury_delta.visible = false
		if top_approval_delta: top_approval_delta.visible = false
		if top_stability_delta: top_stability_delta.visible = false
		if top_economy_delta: top_economy_delta.visible = false
		if top_capacity_delta: top_capacity_delta.visible = false
		return

	# Treasury Delta
	if top_treasury_delta and top_treasury_delta_label:
		if previous_state.has("treasury_balance") and state.has("treasury_balance"):
			var diff: float = float(state["treasury_balance"]) - float(previous_state["treasury_balance"])
			if abs(diff) >= 1000.0:
				var diff_m := diff / 1000000.0
				top_treasury_delta_label.text = ("+%.1fM" % diff_m) if diff > 0 else ("%.1fM" % diff_m)
				top_treasury_delta.visible = true
			else:
				top_treasury_delta.visible = false
		else:
			top_treasury_delta.visible = false

	# Approval Delta
	if top_approval_delta and top_approval_delta_label:
		if previous_state.has("approval_rating") and state.has("approval_rating"):
			var diff_a: float = float(state["approval_rating"]) - float(previous_state["approval_rating"])
			if abs(diff_a) >= 0.1:
				top_approval_delta_label.text = ("+%.1f%%" % diff_a) if diff_a > 0 else ("%.1f%%" % diff_a)
				top_approval_delta.visible = true
			else:
				top_approval_delta.visible = false
		else:
			top_approval_delta.visible = false

	# Stability Delta
	if top_stability_delta and top_stability_delta_label:
		if previous_state.has("stability_score") and state.has("stability_score"):
			var diff_s: float = float(state["stability_score"]) - float(previous_state["stability_score"])
			if abs(diff_s) >= 0.1:
				top_stability_delta_label.text = ("+%.1f%%" % diff_s) if diff_s > 0 else ("%.1f%%" % diff_s)
				top_stability_delta.visible = true
			else:
				top_stability_delta.visible = false
		else:
			top_stability_delta.visible = false

	# Economy Delta
	if top_economy_delta and top_economy_delta_label:
		if previous_state.has("gdp_value") and state.has("gdp_value"):
			var diff_e: float = float(state["gdp_value"]) - float(previous_state["gdp_value"])
			if abs(diff_e) >= 1000.0:
				top_economy_delta_label.text = ("+%.1fM" % (diff_e / 1000000.0)) if diff_e > 0 else ("%.1fM" % (diff_e / 1000000.0))
				top_economy_delta.visible = true
			else:
				top_economy_delta.visible = false
		else:
			top_economy_delta.visible = false

	# Capacity Delta
	if top_capacity_delta and top_capacity_delta_label:
		if previous_state.has("civil_service_quality") and state.has("civil_service_quality"):
			var diff_c: float = (float(state["civil_service_quality"]) - float(previous_state["civil_service_quality"])) * 100.0
			if abs(diff_c) >= 0.1:
				top_capacity_delta_label.text = ("+%.0f%%" % diff_c) if diff_c > 0 else ("%.0f%%" % diff_c)
				top_capacity_delta.visible = true
			else:
				top_capacity_delta.visible = false
		else:
			top_capacity_delta.visible = false

func _populate_dynamic_events(state: Dictionary) -> void:
	if dynamic_events_vbox == null or empty_events_label == null:
		return

	# Clear existing dynamic events
	for child in dynamic_events_vbox.get_children():
		child.queue_free()

	var events_count: int = 0

	# 1. Press Secretary Briefing
	var press_headline := str(state.get("press_briefing_headline", "")).strip_edges()
	var press_summary := str(state.get("press_briefing_summary", "")).strip_edges()
	if not press_headline.is_empty():
		var card := _create_event_card("🎙️", press_headline, press_summary, "Today")
		dynamic_events_vbox.add_child(card)
		events_count += 1

	# 2. Latest Decision Result
	var latest_dec := str(state.get("latest_decision_result", "")).strip_edges()
	if not latest_dec.is_empty() and latest_dec != "None":
		var card := _create_event_card("⚖️", "Executive Action Enacted", latest_dec, "Recent")
		dynamic_events_vbox.add_child(card)
		events_count += 1

	# 3. Active Project Progress
	var active_p := str(state.get("active_project", "")).strip_edges()
	if not active_p.is_empty() and active_p != "None":
		var p_prog: float = float(state.get("active_project_progress", 0.0))
		var card := _create_event_card("🏗️", "Construction Update", "%s: %0.0f%% complete" % [active_p, p_prog], "Active")
		dynamic_events_vbox.add_child(card)
		events_count += 1

	# 4. Diplomatic Proposals
	var proposals = state.get("diplomatic_proposals", [])
	if proposals is Array and not proposals.is_empty():
		for prop in proposals:
			if prop is Dictionary:
				var sender := str(prop.get("from_country", "Foreign State"))
				var card := _create_event_card("🌐", "Diplomatic Proposal", "Bilateral terms received from %s" % sender, "Pending")
				dynamic_events_vbox.add_child(card)
				events_count += 1
				break

	# 5. Background Ordinary News Reports (Published automatically by simulation)
	var reports = state.get("media_reports", [])
	if reports is Array:
		for rep in reports:
			if rep is Dictionary and not bool(rep.get("is_suppressed", false)) and not bool(rep.get("requires_decision", false)):
				var h := str(rep.get("headline", "")).strip_edges()
				var o := str(rep.get("outlet_name", "Press Wire")).strip_edges()
				if not h.is_empty():
					var card := _create_event_card("📰", h, o, "Press")
					dynamic_events_vbox.add_child(card)
					events_count += 1
					if events_count >= 6:
						break

	empty_events_label.visible = (events_count == 0)

func _create_event_card(icon: String, title: String, subtitle: String, timestamp: String) -> Control:
	var hbox := HBoxContainer.new()
	hbox.add_theme_constant_override("separation", 6)

	var ic_lbl := Label.new()
	ic_lbl.text = icon
	ic_lbl.add_theme_font_size_override("font_size", 11)
	hbox.add_child(ic_lbl)

	var vbox := VBoxContainer.new()
	vbox.size_flags_horizontal = Control.SIZE_EXPAND_FILL

	var t_lbl := Label.new()
	t_lbl.text = title
	t_lbl.add_theme_font_size_override("font_size", 9)
	t_lbl.add_theme_color_override("font_color", Color(1, 1, 1, 1))
	vbox.add_child(t_lbl)

	var s_lbl := Label.new()
	s_lbl.text = subtitle
	s_lbl.add_theme_font_size_override("font_size", 8)
	s_lbl.add_theme_color_override("font_color", Color(0.65, 0.75, 0.85, 1))
	s_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	vbox.add_child(s_lbl)
	hbox.add_child(vbox)

	var time_lbl := Label.new()
	time_lbl.text = timestamp
	time_lbl.add_theme_font_size_override("font_size", 8)
	time_lbl.add_theme_color_override("font_color", Color(0.55, 0.65, 0.75, 1))
	hbox.add_child(time_lbl)

	return hbox

func _update_portfolio_card_education(state: Dictionary) -> void:
	var is_app: bool = has_minister("Education", state)
	var m_name := _get_minister_name("Education", state)
	if education_status_label:
		education_status_label.text = "Appointed" if is_app else "Vacant"
		education_status_label.modulate = Color(0.2, 0.9, 0.4, 1.0) if is_app else Color(0.85, 0.4, 0.4, 1.0)
	if education_minister_label:
		education_minister_label.text = m_name if is_app else "Vacant"
	if education_ratings_label:
		education_ratings_label.text = "Competence: 92% | Integrity: 90%" if is_app else "[No Ratings - Vacant]"
	if education_effect_label:
		education_effect_label.text = "✅ Enables National University" if is_app else "⚠️ Required for National University"

func _update_portfolio_card_oil_and_gas(state: Dictionary) -> void:
	var is_app: bool = has_minister("OilAndGas", state)
	var m_name := _get_minister_name("OilAndGas", state)
	if oil_and_gas_status_label:
		oil_and_gas_status_label.text = "Appointed" if is_app else "Vacant"
		oil_and_gas_status_label.modulate = Color(0.2, 0.9, 0.4, 1.0) if is_app else Color(0.85, 0.4, 0.4, 1.0)
	if oil_and_gas_minister_label:
		oil_and_gas_minister_label.text = m_name if is_app else "Vacant"
	if oil_and_gas_ratings_label:
		oil_and_gas_ratings_label.text = "Competence: 94% | Integrity: 88%" if is_app else "[No Ratings - Vacant]"
	if oil_and_gas_effect_label:
		oil_and_gas_effect_label.text = "✅ Enables National Refinery" if is_app else "⚠️ Required for National Refinery"

func _update_portfolio_card_resources(state: Dictionary) -> void:
	var is_app: bool = has_minister("Resources", state)
	var m_name := _get_minister_name("Resources", state)
	if resources_status_label:
		resources_status_label.text = "Appointed" if is_app else "Vacant"
		resources_status_label.modulate = Color(0.2, 0.9, 0.4, 1.0) if is_app else Color(0.85, 0.4, 0.4, 1.0)
	if resources_minister_label:
		resources_minister_label.text = m_name if is_app else "Vacant"
	if resources_ratings_label:
		resources_ratings_label.text = "Competence: 90% | Integrity: 90%" if is_app else "[No Ratings - Vacant]"
	if resources_effect_label:
		resources_effect_label.text = "✅ Enables National Mine" if is_app else "⚠️ Required for National Mine"

func _update_press_secretary(state: Dictionary) -> void:
	var sec_name := str(state.get("press_secretary_name", "Elena Vance")).strip_edges()
	var headline := str(state.get("press_briefing_headline", "Executive Briefing")).strip_edges()
	var summary := str(state.get("press_briefing_summary", "Government operations proceeding normally.")).strip_edges()
	if press_sec_name_label: press_sec_name_label.text = "Press Secretary: %s" % sec_name
	if press_briefing_headline_label: press_briefing_headline_label.text = headline
	if press_briefing_summary_label: press_briefing_summary_label.text = summary
	var pending_count: int = get_pending_media_decisions().size()
	if open_media_desk_button:
		if pending_count > 0:
			open_media_desk_button.text = "📰 Media Desk (%d Pending)" % pending_count
		else:
			open_media_desk_button.text = "📰 Media Desk"

func _update_command_centre_modal(state: Dictionary) -> void:
	# 1. Armed Forces
	var armed_forces: Dictionary = state.get("armed_forces", state.get("ArmedForces", {}))
	var army: Dictionary = armed_forces.get("army", armed_forces.get("Army", {}))
	var navy: Dictionary = armed_forces.get("navy", armed_forces.get("Navy", {}))
	var air: Dictionary = armed_forces.get("air_force", armed_forces.get("AirForce", {}))

	var total_personnel: int = int(armed_forces.get("total_personnel", armed_forces.get("TotalPersonnel", state.get("military_personnel", 75000))))
	var total_equipment: int = int(armed_forces.get("total_equipment", armed_forces.get("TotalEquipmentCount", state.get("military_weapons_inventory", 703))))
	var composite_readiness: float = float(armed_forces.get("composite_readiness", armed_forces.get("CompositeReadiness", 81.7)))
	var total_budget: float = float(armed_forces.get("total_budget", armed_forces.get("TotalQuarterlyDefenseBudget", 500000000.0)))

	if cmd_total_personnel_label:
		cmd_total_personnel_label.text = "Standing Forces: %s" % _format_number_commas(total_personnel)
	if cmd_total_equipment_label:
		cmd_total_equipment_label.text = "Hardware: %s Units" % _format_number_commas(total_equipment)
	if cmd_composite_readiness_label:
		cmd_composite_readiness_label.text = "Readiness: %.1f%%" % composite_readiness
	if cmd_total_budget_label:
		cmd_total_budget_label.text = "Defense Budget: R %s" % _format_number_commas(int(total_budget))

	if army_stats_label:
		army_stats_label.text = "Troops: %s | Armor: %s\nReadiness: %.1f%% | Budget: R %s" % [
			_format_number_commas(int(army.get("personnel_count", army.get("ActivePersonnel", 45000)))),
			_format_number_commas(int(army.get("equipment_count", army.get("EquipmentCount", 520)))),
			float(army.get("readiness_score", army.get("Readiness", 82.0))),
			_format_number_commas(int(army.get("quarterly_funding", army.get("QuarterlyFunding", 200000000.0))))
		]

	if navy_stats_label:
		navy_stats_label.text = "Sailors: %s | Ships: %s\nReadiness: %.1f%% | Budget: R %s" % [
			_format_number_commas(int(navy.get("personnel_count", navy.get("ActivePersonnel", 14000)))),
			_format_number_commas(int(navy.get("equipment_count", navy.get("EquipmentCount", 48)))),
			float(navy.get("readiness_score", navy.get("Readiness", 78.0))),
			_format_number_commas(int(navy.get("quarterly_funding", navy.get("QuarterlyFunding", 150000000.0))))
		]

	if air_stats_label:
		air_stats_label.text = "Airmen: %s | Aircraft: %s\nReadiness: %.1f%% | Budget: R %s" % [
			_format_number_commas(int(air.get("personnel_count", air.get("ActivePersonnel", 16000)))),
			_format_number_commas(int(air.get("equipment_count", air.get("EquipmentCount", 135)))),
			float(air.get("readiness_score", air.get("Readiness", 85.0))),
			_format_number_commas(int(air.get("quarterly_funding", air.get("QuarterlyFunding", 150000000.0))))
		]

	# 2. Border Security
	var border: Dictionary = state.get("border_security", state.get("BorderSecurity", {}))
	if border_metrics_label:
		border_metrics_label.text = "Funding: R %s/Qtr | Patrol Strength: %s Agents | Tech: %.1f%%\nContraband Interception: %.1f%% | Infiltration Detection: %.1f%%" % [
			_format_number_commas(int(border.get("funding_level", border.get("BorderFundingLevel", 35000000.0)))),
			_format_number_commas(int(border.get("patrol_strength", border.get("PatrolPersonnel", 3500)))),
			float(border.get("surveillance_tech_level", border.get("SurveillanceRating", 65.0))),
			float(border.get("contraband_interception_rate", border.get("ContrabandInterceptionRate", 70.3))),
			float(border.get("infiltration_detection_chance", border.get("InfiltrationDetectionChance", 86.0)))
		]
	if border_status_label:
		border_status_label.text = str(border.get("status_summary", "Frontiers Fortified 🟢"))

	# 3. Police Force
	var police: Dictionary = state.get("police_force", state.get("PoliceForce", {}))
	if police_metrics_label:
		police_metrics_label.text = "Officers: %s | Funding: R %s/Qtr | Trust: %.1f%%\nCrime Index: %.1f | Public Order: %.1f%%" % [
			_format_number_commas(int(police.get("officer_count", police.get("ActiveOfficers", 28000)))),
			_format_number_commas(int(police.get("quarterly_funding", police.get("FundingLevel", 45000000.0)))),
			float(police.get("community_trust_score", police.get("CommunityTrustScore", 72.0))),
			float(police.get("crime_rate_index", police.get("CrimeRateIndex", 16.3))),
			float(police.get("public_order_score", police.get("PublicOrderScore", 95.6)))
		]
	if police_status_label:
		police_status_label.text = str(police.get("status_summary", "Civil Order Secure 🟢"))

	# 4. SIB & Military AI
	var sib: Dictionary = state.get("investigative_bureau", state.get("InvestigativeBureau", {}))
	var sib_commissioned: bool = bool(sib.get("is_commissioned", sib.get("IsEstablished", false)))
	if sib_metrics_label:
		sib_metrics_label.text = "Counter-Intel: %.1f%% | Spy Detection: %.1f%% | Threat Audit: %.1f%%\nNeutralized Spies: %d | Profile: %s" % [
			float(sib.get("counter_intelligence_rating", sib.get("CounterIntelligenceRating", 40.0))),
			float(sib.get("foreign_spy_detection_rate", sib.get("ForeignSpyDetectionRate", 20.0))),
			float(sib.get("internal_threat_audit_score", sib.get("InternalThreatAuditScore", 25.0))),
			int(sib.get("neutralized_foreign_spies_count", sib.get("NeutralizedForeignSpies", 0))),
			"Classified / Concealed" if bool(sib.get("is_concealed", sib.get("IsConcealed", true))) else "Public"
		]
	if sib_status_label:
		sib_status_label.text = str(sib.get("status_summary", "Uncommissioned 🔒"))
	if btn_commission_sib:
		btn_commission_sib.disabled = sib_commissioned
		btn_commission_sib.text = "✅ SIB Operational" if sib_commissioned else "Commission SIB (National Project)"
	if start_sib_project_button:
		start_sib_project_button.disabled = sib_commissioned
		start_sib_project_button.text = "Operational" if sib_commissioned else "Commission SIB"

	var ai: Dictionary = state.get("military_ai", state.get("MilitaryAi", {}))
	var ai_tier: int = int(ai.get("analysis_level", ai.get("AnalysisLevel", 1)))
	if ai_metrics_label:
		ai_metrics_label.text = "%s [Tier %d] | Computing: R %s/Qtr | Tactical Bonus: +%.1f%%" % [
			str(ai.get("ai_system_name", ai.get("AiSystemName", "Aegis-9 Sovereign Defense Neural Grid"))),
			ai_tier,
			_format_number_commas(int(ai.get("computing_funding_level", ai.get("ComputingFundingLevel", 25000000.0)))),
			float(ai.get("threat_detection_bonus", ai.get("ThreatDetectionBonus", 23.5)))
		]
	if ai_threat_feed_label:
		var summaries = ai.get("predictive_threat_summaries", ai.get("RecentThreatAssessments", []))
		if summaries is Array and summaries.size() > 0:
			ai_threat_feed_label.text = "Threat Analysis: " + str(summaries[summaries.size() - 1])
		else:
			ai_threat_feed_label.text = str(ai.get("status_summary", "Online 🤖"))

	# 5. Warfare & Operations Legacy/Targeting
	if military_readiness_stat_label:
		military_readiness_stat_label.text = "Readiness: %.1f%%" % composite_readiness
	if military_personnel_stat_label:
		military_personnel_stat_label.text = "Armed Forces: %s Troops" % _format_number_commas(total_personnel)
	if weapons_inventory_stat_label:
		weapons_inventory_stat_label.text = "Hardware: %s Units" % _format_number_commas(total_equipment)
	if defcon_posture_stat_label:
		defcon_posture_stat_label.text = "DEFCON Posture: %s" % str(state.get("defcon_level", "DEFCON 5 (Peacetime)"))

	if target_country_option and target_country_option.item_count == 0:
		var targets = state.get("target_countries", ["Republic of Azuria", "Kingdom of Westoria", "Federation of Southland", "Ostmark"])
		if targets is Array:
			for t in targets:
				target_country_option.add_item(str(t))

	if operation_type_option and operation_type_option.item_count == 0:
		operation_type_option.add_item("MilitaryReconnaissance")
		operation_type_option.add_item("IndustrialSabotage")
		operation_type_option.add_item("CyberIntrusion")
		operation_type_option.add_item("StrategicIntelligence")
		operation_type_option.add_item("PoliticalInfiltration")
		operation_type_option.add_item("AdvancedEspionage")
		operation_type_option.add_item("BorderIncursion")
		operation_type_option.add_item("AirStrike")

func _update_development_modal_requirements(state: Dictionary) -> void:
	# 1. National University requires Minister of Education
	var has_edu := has_minister("Education", state)
	if uni_requirement_label:
		if has_edu:
			uni_requirement_label.text = "✅ Minister of Education Appointed"
			uni_requirement_label.modulate = Color(0.2, 0.9, 0.4, 1.0)
		else:
			uni_requirement_label.text = "⚠️ Requires Appointed Minister of Education"
			uni_requirement_label.modulate = Color(1.0, 0.7, 0.3, 1.0)
	if start_university_button:
		start_university_button.disabled = not has_edu

	# 2. National Refinery requires Minister of Oil & Gas
	var has_oil := has_minister("OilAndGas", state)
	if ref_requirement_label:
		if has_oil:
			ref_requirement_label.text = "✅ Minister of Oil & Gas Appointed"
			ref_requirement_label.modulate = Color(0.2, 0.9, 0.4, 1.0)
		else:
			ref_requirement_label.text = "⚠️ Requires Appointed Minister of Oil & Gas"
			ref_requirement_label.modulate = Color(1.0, 0.7, 0.3, 1.0)
	if start_refinery_button:
		start_refinery_button.disabled = not has_oil

	# 3. National Mine requires Minister of Resources
	var has_res := has_minister("Resources", state)
	if mine_requirement_label:
		if has_res:
			mine_requirement_label.text = "✅ Minister of Resources Appointed"
			mine_requirement_label.modulate = Color(0.2, 0.9, 0.4, 1.0)
		else:
			mine_requirement_label.text = "⚠️ Requires Appointed Minister of Resources"
			mine_requirement_label.modulate = Color(1.0, 0.7, 0.3, 1.0)
	if start_mine_button:
		start_mine_button.disabled = not has_res

func _update_policy_and_bills_modal(state: Dictionary) -> void:
	# Update Chamber composition
	var ruling_seats: int = int(state.get("legislature_seats_ruling", 48))
	var opp_seats: int = int(state.get("legislature_seats_opposition", 42))
	var ind_seats: int = int(state.get("legislature_seats_independent", 10))
	var has_maj: bool = bool(state.get("legislature_has_majority", ruling_seats >= 51))
	var chamber_status: String = str(state.get("legislature_chamber_status", "Hung Parliament / Minority"))

	if ruling_seats_badge:
		ruling_seats_badge.text = "🏛️ President's Coalition: %d Seats" % ruling_seats
	if opposition_seats_badge:
		opposition_seats_badge.text = "⚖️ Opposition: %d Seats" % opp_seats
	if independent_seats_badge:
		independent_seats_badge.text = "🕊️ Crossbench: %d Seats" % ind_seats
	if chamber_status_badge:
		if has_maj:
			chamber_status_badge.text = "⭐ Working Majority (%d/100 Seats) — Legislative stability achieved; bills pass reliably." % ruling_seats
			chamber_status_badge.modulate = Color(0.3, 1.0, 0.5)
		else:
			chamber_status_badge.text = "⚠️ Minority Government (%d/100 Seats) — Obstruction risk! Court legislators to reach 51-seat majority." % ruling_seats
			chamber_status_badge.modulate = Color(1.0, 0.75, 0.3)

	if legislator_whisper_label:
		var whisper := str(state.get("latest_legislator_whisper", ""))
		if whisper.is_empty():
			whisper = "Opposition whips are canvassing the backbenches. Court key lawmakers to expand coalition stability."
		legislator_whisper_label.text = whisper

	# Update Lawmakers Floor Roster
	var lawmakers_list = state.get("lawmakers", [])
	if lawmakers_vbox and lawmakers_list is Array and not lawmakers_list.is_empty():
		for child in lawmakers_vbox.get_children():
			child.queue_free()

		for lmk in lawmakers_list:
			if lmk is Dictionary:
				var l_id: String = str(lmk.get("id", ""))
				var l_name: String = str(lmk.get("name", "Hon. Lawmaker"))
				var l_const: String = str(lmk.get("constituency", ""))
				var l_party: String = str(lmk.get("current_party", "Opposition"))
				var l_orig: String = str(lmk.get("original_party", "Opposition"))
				var l_weight: int = int(lmk.get("seat_weight", 1))
				var l_stance: String = str(lmk.get("stance", ""))
				var l_defected: bool = bool(lmk.get("has_defected", false))
				var l_inc: String = str(lmk.get("defection_incentive", ""))

				var card := PanelContainer.new()
				var hbox := HBoxContainer.new()
				hbox.add_theme_constant_override("separation", 8)
				card.add_child(hbox)

				var info_vbox := VBoxContainer.new()
				info_vbox.size_flags_horizontal = Control.SIZE_EXPAND_FILL

				var name_lbl := Label.new()
				name_lbl.add_theme_font_size_override("font_size", 10)
				name_lbl.add_theme_color_override("font_color", Color(0.92, 0.85, 0.4, 1.0))
				name_lbl.text = "%s (%s | %s | +%d Seat%s)" % [l_name, l_party, l_const, l_weight, "s" if l_weight > 1 else ""]
				info_vbox.add_child(name_lbl)

				var stance_lbl := Label.new()
				stance_lbl.add_theme_font_size_override("font_size", 8)
				stance_lbl.add_theme_color_override("font_color", Color(0.7, 0.8, 0.9, 1.0))
				stance_lbl.text = "Stance: %s" % l_stance
				info_vbox.add_child(stance_lbl)

				hbox.add_child(info_vbox)

				if l_defected:
					var defect_badge := Label.new()
					defect_badge.add_theme_font_size_override("font_size", 9)
					defect_badge.add_theme_color_override("font_color", Color(0.2, 0.9, 0.4, 1.0))
					defect_badge.text = "✅ Party Ally (%s)" % (l_inc if not l_inc.is_empty() else "Defected")
					hbox.add_child(defect_badge)
				else:
					var btn_grant := Button.new()
					btn_grant.add_theme_font_size_override("font_size", 8)
					btn_grant.text = "🏛️ District Grant (R250k | 0% Corrup)"
					btn_grant.pressed.connect(func(): _on_court_lawmaker_pressed(l_id, "district_grant"))
					hbox.add_child(btn_grant)

					var btn_chair := Button.new()
					btn_chair.add_theme_font_size_override("font_size", 8)
					btn_chair.text = "📜 Comm. Chair (Free | -1% Frict)"
					btn_chair.pressed.connect(func(): _on_court_lawmaker_pressed(l_id, "committee_chair"))
					hbox.add_child(btn_chair)

					var btn_pat := Button.new()
					btn_pat.add_theme_font_size_override("font_size", 8)
					btn_pat.text = "💼 Patronage (R150k | +2.5% Corrup)"
					btn_pat.pressed.connect(func(): _on_court_lawmaker_pressed(l_id, "executive_patronage"))
					hbox.add_child(btn_pat)

				lawmakers_vbox.add_child(card)

	var pending_bill = state.get("pending_bill", null)
	if pending_bill is Dictionary:
		if bill_title_label: bill_title_label.text = "Pending Bill: %s" % str(pending_bill.get("title", "National Policy Act"))
		if bill_category_label: bill_category_label.text = "Category: %s | Required: %d%% Majority" % [str(pending_bill.get("category", "General")), int(pending_bill.get("required_majority", 50))]
		if bill_positive_label: bill_positive_label.text = "🟢 Positive: %s" % str(pending_bill.get("positive_consequence", "Improves national metrics."))
		if bill_negative_label: bill_negative_label.text = "🔴 Negative: %s" % str(pending_bill.get("negative_consequence", "Increases public expenditure."))
		if bill_principle_label: bill_principle_label.text = "📚 Principle: %s" % str(pending_bill.get("governance_principle", "Democratic Governance"))
		if bill_votes_tally_label:
			var ayes: int = int(pending_bill.get("ayes_count", 0))
			var nays: int = int(pending_bill.get("nays_count", 0))
			if ayes > 0 or nays > 0:
				bill_votes_tally_label.text = "Roll-Call Tally: Ayes: %d | Nays: %d" % [ayes, nays]
			else:
				bill_votes_tally_label.text = "Roll-Call Status: Awaiting legislative vote."

func _update_economy_central_bank_modal(state: Dictionary) -> void:
	# 1. Central Bank & Inflation
	if governor_name_label:
		var gov := str(state.get("central_bank_governor_name", "Dr. Marcus Thorne"))
		governor_name_label.text = "Central Bank Governor: %s" % gov
	if interest_rate_label:
		var rate_val: Variant = state.get("central_bank_interest_rate", 4.5)
		var rate_str: String = "%.1f%%" % float(rate_val) if (rate_val is float or rate_val is int) else str(rate_val)
		interest_rate_label.text = "Benchmark Interest Rate: %s" % rate_str
	if inflation_rate_label:
		var inf_val: Variant = state.get("inflation_rate", 3.5)
		var inf_fmt: String = str(state.get("inflation_rate_formatted", "%.1f%%" % float(inf_val)))
		inflation_rate_label.text = "Inflation Rate: %s" % inf_fmt
	if inflation_cost_multiplier_label:
		var impact_str: String = str(state.get("inflation_impact_on_costs", "+0.0% Project Cost Index"))
		var mult_val: float = float(state.get("inflation_cost_multiplier", 1.0))
		inflation_cost_multiplier_label.text = "Cost Index: %.2fx (%s)" % [mult_val, impact_str]

	# 2. Stock Market
	if stock_market_name_label:
		stock_market_name_label.text = str(state.get("stock_market_name", "Republic Composite Index (RCI)"))
	if stock_market_points_label:
		var pts: float = float(state.get("stock_market_points", 2500.0))
		stock_market_points_label.text = "Current Index: %.1f pts" % pts
	if stock_market_direction_label:
		var dir_str: String = str(state.get("stock_market_direction", "Bullish ↗️"))
		var chg_pct: float = float(state.get("stock_market_change_pct", 0.0))
		stock_market_direction_label.text = "%s (%+.1f%%)" % [dir_str, chg_pct]
		if "Bullish" in dir_str:
			stock_market_direction_label.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5, 1.0))
		elif "Bearish" in dir_str:
			stock_market_direction_label.add_theme_color_override("font_color", Color(1.0, 0.45, 0.4, 1.0))
		else:
			stock_market_direction_label.add_theme_color_override("font_color", Color(0.8, 0.8, 0.8, 1.0))
	if stock_market_sentiment_label:
		stock_market_sentiment_label.text = "Sentiment: %s" % str(state.get("stock_market_sentiment", "Moderate Expansion"))
	if stock_sectors_container:
		for c in stock_sectors_container.get_children():
			stock_sectors_container.remove_child(c)
			c.queue_free()
		var sectors: Array = state.get("stock_sectors", [])
		if sectors is Array and not sectors.is_empty():
			for sec in sectors:
				if sec is Dictionary:
					var s_label := Label.new()
					var sec_name: String = str(sec.get("sector_name", "Sector"))
					var sec_pts: float = float(sec.get("sector_points", 1000.0))
					var sec_chg: float = float(sec.get("sector_change_pct", 0.0))
					var sec_sent: String = str(sec.get("sector_sentiment", "Neutral"))
					s_label.text = "• %s: %.1f pts (%+.1f%%) | %s" % [sec_name, sec_pts, sec_chg, sec_sent]
					s_label.add_theme_font_size_override("font_size", 9)
					if sec_chg > 0:
						s_label.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5, 1.0))
					elif sec_chg < 0:
						s_label.add_theme_color_override("font_color", Color(1.0, 0.45, 0.4, 1.0))
					else:
						s_label.add_theme_color_override("font_color", Color(0.75, 0.85, 0.95, 1.0))
					stock_sectors_container.add_child(s_label)
	if stock_drivers_label:
		var drivers: Array = state.get("stock_market_drivers", [])
		if drivers is Array and not drivers.is_empty():
			var driver_strs: Array[String] = []
			for d in drivers:
				driver_strs.append(str(d))
			stock_drivers_label.text = "Key Drivers: %s" % ", ".join(driver_strs)
		else:
			stock_drivers_label.text = "Key Drivers: Price stability, capital liquidity, private corporate confidence"

	# 3. Foreign Exchange & Reserves
	var f_reserves_fmt: String = str(state.get("foreign_reserves_formatted", ""))
	if f_reserves_fmt.is_empty():
		f_reserves_fmt = str(state.get("central_bank_foreign_reserves", "R 45.0M"))
	if foreign_reserves_label:
		foreign_reserves_label.text = "🌐 Sovereign Foreign Reserves: %s" % f_reserves_fmt

	var is_unlocked: bool = bool(state.get("forex_unlocked", false))
	if forex_unlock_badge:
		if is_unlocked:
			forex_unlock_badge.text = "⭐ UNLOCKED: Sovereign Currency & Forex Active"
			forex_unlock_badge.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5, 1.0))
		else:
			forex_unlock_badge.text = "🔒 LOCKED (Reach R 50B to Launch Currency)"
			forex_unlock_badge.add_theme_color_override("font_color", Color(1.0, 0.5, 0.5, 1.0))

	if forex_progress_bar:
		var prog_pct: float = float(state.get("forex_unlock_progress_pct", 0.0))
		forex_progress_bar.value = prog_pct
	if forex_progress_label:
		var prog_pct: float = float(state.get("forex_unlock_progress_pct", 0.0))
		forex_progress_label.text = "%.1f%% of R 50B Unlock Milestone" % prog_pct

	if currency_regime_label:
		var regime: String = str(state.get("currency_regime", "Sovereign Managed Float"))
		var ex_rate: float = float(state.get("exchange_rate_usd", 1.25))
		if reserve_pressure:
			var support := float(state.get("reserve_supported_rate", ex_rate))
			reserve_pressure.text = "Reserve support: %.3f REPU per USD. Market rate adjusts over time." % support
		currency_regime_label.text = "Regime: %s (1 USD = %.2f REPU)" % [regime, ex_rate]

	if btn_regime_managed:
		btn_regime_managed.disabled = not is_unlocked
	if btn_regime_pegged:
		btn_regime_pegged.disabled = not is_unlocked
	if btn_regime_floating:
		btn_regime_floating.disabled = not is_unlocked
	if forex_competitiveness_label:
		var comp_str: String = str(state.get("forex_export_competitiveness", "1.00x"))
		var cost_str: String = str(state.get("forex_import_cost_multiplier", "1.00x"))
		forex_competitiveness_label.text = "Competitiveness: %s | Import Impact: %s" % [comp_str, cost_str]
	if btn_defend_currency:
		btn_defend_currency.disabled = not is_unlocked
	if btn_boost_exports:
		btn_boost_exports.disabled = not is_unlocked

	# 4. National Budget
	if budget_revenue_label:
		budget_revenue_label.text = "Quarterly Rev: %s" % str(state.get("budget_revenue_formatted", "R 2,250.0M / Qtr"))
	if budget_expenditure_label:
		budget_expenditure_label.text = "Quarterly Outlays: %s" % str(state.get("budget_expenditure_formatted", "R 2,103.6M / Qtr"))
	if budget_balance_label:
		var bal_str: String = str(state.get("budget_balance_formatted", "+R 146.4M Surplus"))
		budget_balance_label.text = "Fiscal Balance: %s" % bal_str
		if "Surplus" in bal_str:
			budget_balance_label.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5, 1.0))
		else:
			budget_balance_label.add_theme_color_override("font_color", Color(1.0, 0.45, 0.4, 1.0))

	if budget_defense_label:
		budget_defense_label.text = "Defense: R %.0fM" % (float(state.get("budget_defense_allocation", 500000000.0)) / 1000000.0)
	if budget_health_label:
		budget_health_label.text = "Health: R %.0fM" % (float(state.get("budget_healthcare_allocation", 400000000.0)) / 1000000.0)
	if budget_education_label:
		budget_education_label.text = "Education: R %.0fM" % (float(state.get("budget_education_allocation", 350000000.0)) / 1000000.0)
	if budget_infra_label:
		budget_infra_label.text = "Infra: R %.0fM" % (float(state.get("budget_infrastructure_allocation", 600000000.0)) / 1000000.0)
	if budget_science_label:
		budget_science_label.text = "Science: R %.0fM" % (float(state.get("budget_science_allocation", 250000000.0)) / 1000000.0)
	if trade_balance_details_label:
		var exp_str: String = str(state.get("quarterly_exports_formatted", "R 3,500M / Qtr"))
		var imp_str: String = str(state.get("quarterly_imports_formatted", "R 2,800M / Qtr"))
		var net_str: String = str(state.get("net_trade_balance_formatted", "+R 700M Surplus"))
		trade_balance_details_label.text = "Trade: Exp %s | Imp %s | Net: %s" % [exp_str, imp_str, net_str]
	if tariff_rate_label:
		tariff_rate_label.text = "Tariff: %s" % str(state.get("import_tariff_rate_formatted", "5.0%"))

	# 4b. Ongoing Governance Expenses (Salaries, Ops, Maintenance)
	var sal_val: float = float(state.get("budget_salaries_allocation", 85000000.0)) / 1000000.0
	var gov_val: float = float(state.get("budget_governance_allocation", 140000000.0)) / 1000000.0
	var maint_val: float = float(state.get("budget_maintenance_allocation", 180000000.0)) / 1000000.0
	var tot_ong: float = float(state.get("budget_ongoing_governance_total", 405000000.0)) / 1000000.0

	if ongoing_expenses_total_label:
		ongoing_expenses_total_label.text = "Total Ongoing: R %.1fM / Qtr" % tot_ong
	if salaries_expense_label:
		salaries_expense_label.text = "👥 Civil Service Salaries: R %.1fM" % sal_val
	if governance_expense_label:
		governance_expense_label.text = "🏛️ Cost of Governance: R %.1fM" % gov_val
	if maintenance_expense_label:
		maintenance_expense_label.text = "🛠️ Public Maintenance: R %.1fM" % maint_val

	# 4c. In-Country Revenue Enhancement Initiatives
	var add_rev_fmt: String = str(state.get("additional_quarterly_revenue_formatted", "+R 0 / Qtr"))
	if revenue_activities_boost_badge:
		revenue_activities_boost_badge.text = "Active Revenue Boost: %s" % add_rev_fmt

	if revenue_activities_container:
		for c in revenue_activities_container.get_children():
			revenue_activities_container.remove_child(c)
			c.queue_free()

		var raw_acts: Variant = state.get("available_revenue_activities", [])
		var acts: Array = []
		if raw_acts is Array and not raw_acts.is_empty():
			acts = raw_acts as Array
		else:
			acts = [
				{
					"id": "rev_digital_tax_audit",
					"title": "E-Invoicing & Automated Tax Audits",
					"description": "Deploy automated digital VAT and corporate audit reconciliation. Boosts quarterly tax collection.",
					"revenue_boost_formatted": "+R 65M / Qtr",
					"implementation_cost_formatted": "R 30M",
					"is_enacted": false
				},
				{
					"id": "rev_commercial_concessions",
					"title": "Port & Logistics Commercial Concessions",
					"description": "Lease sovereign deepwater terminal and freight warehouse slots under concession fees.",
					"revenue_boost_formatted": "+R 90M / Qtr",
					"implementation_cost_formatted": "R 45M",
					"is_enacted": false
				},
				{
					"id": "rev_export_corridor",
					"title": "National Export Corridor Processing Fee",
					"description": "Monetize heavy mineral and bulk trade transit corridors with automated processing tariffs.",
					"revenue_boost_formatted": "+R 75M / Qtr",
					"implementation_cost_formatted": "R 35M",
					"is_enacted": false
				},
				{
					"id": "rev_procurement_reform",
					"title": "Centralized Procurement Anti-Waste Protocol",
					"description": "Consolidate ministerial bulk purchasing into unified tenders, recovering unspent budget funds.",
					"revenue_boost_formatted": "+R 50M / Qtr",
					"implementation_cost_formatted": "R 20M",
					"is_enacted": false
				}
			]

		for a in acts:
			if not (a is Dictionary):
				continue
			var act_id: String = str(a.get("id", ""))
			var act_title: String = str(a.get("title", "Revenue Initiative"))
			var act_desc: String = str(a.get("description", ""))
			var act_boost: String = str(a.get("revenue_boost_formatted", "+R 0 / Qtr"))
			var act_cost: String = str(a.get("implementation_cost_formatted", "R 0"))
			var is_en: bool = bool(a.get("is_enacted", false))

			var card := PanelContainer.new()
			var c_style := StyleBoxFlat.new()
			c_style.bg_color = Color(0.08, 0.12, 0.18, 0.9)
			c_style.border_color = Color(0.2, 0.45, 0.35, 0.7) if is_en else Color(0.25, 0.35, 0.5, 0.6)
			c_style.set_border_width_all(1)
			c_style.set_corner_radius_all(Curves.CARD)
			c_style.content_margin_left = 8
			c_style.content_margin_right = 8
			c_style.content_margin_top = 4
			c_style.content_margin_bottom = 4
			card.add_theme_stylebox_override("panel", c_style)

			var r_hbox := HBoxContainer.new()
			r_hbox.add_theme_constant_override("separation", 8)
			card.add_child(r_hbox)

			var t_vbox := VBoxContainer.new()
			t_vbox.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			t_vbox.add_theme_constant_override("separation", 2)
			r_hbox.add_child(t_vbox)

			var t_lbl := Label.new()
			t_lbl.text = ("✅ " if is_en else "⚡ ") + act_title
			t_lbl.add_theme_font_size_override("font_size", 10)
			t_lbl.add_theme_color_override("font_color", Color(0.4, 0.9, 0.6, 1.0) if is_en else Color(0.95, 0.85, 0.4, 1.0))
			t_vbox.add_child(t_lbl)

			var d_lbl := Label.new()
			d_lbl.text = act_desc
			d_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
			d_lbl.add_theme_font_size_override("font_size", 8)
			d_lbl.add_theme_color_override("font_color", Color(0.7, 0.75, 0.85, 1.0))
			t_vbox.add_child(d_lbl)

			var m_lbl := Label.new()
			m_lbl.text = "Yield: %s | Cost: %s" % [act_boost, act_cost]
			m_lbl.add_theme_font_size_override("font_size", 8)
			m_lbl.add_theme_color_override("font_color", Color(0.4, 0.85, 0.5, 1.0))
			t_vbox.add_child(m_lbl)

			var e_btn := Button.new()
			e_btn.text = "✓ Enacted" if is_en else "Enact Drive"
			e_btn.disabled = is_en
			e_btn.custom_minimum_size = Vector2(90, 0)
			e_btn.add_theme_font_size_override("font_size", 9)
			if not is_en:
				e_btn.pressed.connect(func(): _on_enact_revenue_activity_pressed(act_id))
			r_hbox.add_child(e_btn)

			revenue_activities_container.add_child(card)

	# 5. Sovereign Debt & Loans
	if debt_total_label:
		var tot_fmt: String = str(state.get("national_debt_total_formatted", "R 250,000,000"))
		var dom_val: float = float(state.get("national_debt_domestic", 150000000.0)) / 1000000.0
		var ext_val: float = float(state.get("national_debt_external", 100000000.0)) / 1000000.0
		debt_total_label.text = "Total Debt: %s (Dom: R %.0fM | Ext: R %.0fM)" % [tot_fmt, dom_val, ext_val]
	if debt_service_label:
		debt_service_label.text = "Debt Service: %s" % str(state.get("debt_service_quarterly_formatted", "R 3.63M / Qtr"))
	if debt_sustainability_label:
		var s_status: String = str(state.get("debt_sustainability_status", "Sustainable 🟢"))
		var gdp_ratio: String = str(state.get("debt_to_gdp_ratio_formatted", "2.5%"))
		var svc_ratio: String = str(state.get("debt_service_to_revenue_ratio_formatted", "0.2%"))
		debt_sustainability_label.text = "Sustainability: %s (Debt/GDP: %s | Svc/Rev: %s)" % [s_status, gdp_ratio, svc_ratio]
		if "Sustainable" in s_status:
			debt_sustainability_label.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5, 1.0))
		elif "Critical" in s_status:
			debt_sustainability_label.add_theme_color_override("font_color", Color(1.0, 0.45, 0.4, 1.0))
		else:
			debt_sustainability_label.add_theme_color_override("font_color", Color(0.95, 0.8, 0.35, 1.0))

	# 5b. Finance Minister Strategic Advisory & Debt Repayment Plan
	var is_fm_appointed: bool = bool(state.get("is_finance_minister_appointed", false))
	var fm_name: String = str(state.get("finance_minister_name", ""))
	if not is_fm_appointed:
		var top_fm = str(state.get("finance_minister", ""))
		if top_fm != "" and top_fm.to_lower() != "vacant" and top_fm != "[No State Loaded]":
			is_fm_appointed = true
			fm_name = top_fm

	if finance_minister_active_badge:
		if is_fm_appointed:
			finance_minister_active_badge.text = "Minister: %s (Active)" % fm_name
			finance_minister_active_badge.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5, 1.0))
		else:
			finance_minister_active_badge.text = "⚠️ Position Vacant — Appoint Minister of Finance"
			finance_minister_active_badge.add_theme_color_override("font_color", Color(1.0, 0.5, 0.4, 1.0))

	var fm_headline: String = str(state.get("finance_minister_advice_headline", "Awaiting ministerial appointment."))
	if finance_minister_headline_label:
		finance_minister_headline_label.text = fm_headline

	var exp_adv: String = str(state.get("finance_minister_expenditure_advice", "Appoint a Finance Minister to receive tailored expenditure reviews."))
	if finance_expenditure_advice_label:
		finance_expenditure_advice_label.text = exp_adv

	var rev_adv: String = str(state.get("finance_minister_revenue_advice", "Appoint a Finance Minister to evaluate national revenue drives."))
	if finance_revenue_advice_label:
		finance_revenue_advice_label.text = rev_adv

	var loan_rec: String = str(state.get("finance_minister_loan_recommendation", "Loan facility recommendation will appear here."))
	if finance_loan_rec_label:
		finance_loan_rec_label.text = loan_rec

	if btn_take_recommended_loan:
		btn_take_recommended_loan.disabled = not is_fm_appointed
		var rec_type: String = str(state.get("finance_minister_recommended_loan_type", "domestic"))
		var rec_amt: float = float(state.get("finance_minister_recommended_loan_amount", 50000000.0)) / 1000000.0
		btn_take_recommended_loan.text = "🏛️ Accept Recommended %s Facility (+R %.0fM)" % [rec_type.capitalize(), rec_amt]

	var cur_plan: String = str(state.get("current_debt_repayment_plan", "Standard Amortization"))
	if finance_repayment_plan_label:
		finance_repayment_plan_label.text = "Active Debt Repayment Plan: %s" % cur_plan

	var plan_adv: String = str(state.get("finance_minister_repayment_plan_advice", "Standard 10-year amortization protects baseline operating liquidity."))
	if finance_repayment_advice_label:
		finance_repayment_advice_label.text = plan_adv

	if btn_plan_standard:
		btn_plan_standard.disabled = (cur_plan == "Standard Amortization") or not is_fm_appointed
	if btn_plan_accelerated:
		btn_plan_accelerated.disabled = (cur_plan == "Accelerated Debt Paydown") or not is_fm_appointed
	if btn_plan_surplus:
		btn_plan_surplus.disabled = (cur_plan == "Surplus-Linked Paydown") or not is_fm_appointed

	# 6. Global Businesses & Inbound Industrialists
	var op_count: int = int(state.get("operating_businesses_count", 0))
	var pend_count: int = int(state.get("pending_business_proposals_count", 0))
	if biz_status_badge:
		biz_status_badge.text = "Operating: %d | Pending Proposals: %d" % [op_count, pend_count]

	if biz_metrics_summary_label:
		var tax_str: String = str(state.get("total_business_quarterly_tax_formatted", "R 0 / Qtr"))
		var jobs_val: int = int(state.get("total_business_jobs_created", 0))
		var gdp_val: float = float(state.get("total_business_gdp_boost", 0.0)) / 1000000.0
		biz_metrics_summary_label.text = "Quarterly Tax: %s | Direct Jobs: %s | Total GDP Boost: +R %.1fM" % [
			tax_str, _format_number_commas(jobs_val), gdp_val
		]

	var all_biz: Variant = state.get("global_businesses", [])
	var biz_list: Array = []
	if all_biz is Array:
		biz_list = all_biz as Array

	# Populate Pending Proposals
	if pending_biz_container:
		for child in pending_biz_container.get_children():
			pending_biz_container.remove_child(child)
			child.queue_free()

		var has_pending: bool = false
		for b in biz_list:
			if not (b is Dictionary):
				continue
			var status_str: String = str(b.get("status", "Pending"))
			if status_str != "Pending":
				continue

			has_pending = true
			var b_id: String = str(b.get("id", ""))
			var b_name: String = str(b.get("business_name", "Global Enterprise"))
			var b_ind: String = str(b.get("industry", "Manufacturing"))
			var b_minister: String = str(b.get("presenting_minister", "Minister of Finance"))
			var b_title: String = str(b.get("proposal_title", ""))
			var b_desc: String = str(b.get("description", ""))
			var b_cap: String = str(b.get("capital_investment_formatted", "R 0"))
			var b_jobs: int = int(b.get("projected_jobs", 0))
			var b_tax: String = str(b.get("quarterly_tax_contribution_formatted", "R 0"))

			var p_card := PanelContainer.new()
			var p_style := StyleBoxFlat.new()
			p_style.bg_color = Color(0.08, 0.11, 0.16, 0.95)
			p_style.border_color = Color(0.28, 0.42, 0.6, 0.8)
			p_style.set_border_width_all(1)
			p_style.set_corner_radius_all(Curves.CARD)
			p_style.content_margin_left = 8
			p_style.content_margin_right = 8
			p_style.content_margin_top = 6
			p_style.content_margin_bottom = 6
			p_card.add_theme_stylebox_override("panel", p_style)

			var p_vbox := VBoxContainer.new()
			p_vbox.add_theme_constant_override("separation", 4)
			p_card.add_child(p_vbox)

			var top_row := HBoxContainer.new()
			p_vbox.add_child(top_row)

			var name_lbl := Label.new()
			name_lbl.text = "🏛️ %s  [%s]" % [b_name, b_ind]
			name_lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			name_lbl.add_theme_font_size_override("font_size", 11)
			name_lbl.add_theme_color_override("font_color", Color(0.95, 0.82, 0.35, 1.0))
			top_row.add_child(name_lbl)

			var min_lbl := Label.new()
			min_lbl.text = "Sponsored by: %s" % b_minister
			min_lbl.add_theme_font_size_override("font_size", 9)
			min_lbl.add_theme_color_override("font_color", Color(0.65, 0.8, 1.0, 1.0))
			top_row.add_child(min_lbl)

			if not b_title.is_empty():
				var t_lbl := Label.new()
				t_lbl.text = b_title
				t_lbl.add_theme_font_size_override("font_size", 10)
				t_lbl.add_theme_color_override("font_color", Color(0.85, 0.9, 0.95, 1.0))
				p_vbox.add_child(t_lbl)

			if not b_desc.is_empty():
				var d_lbl := Label.new()
				d_lbl.text = b_desc
				d_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
				d_lbl.add_theme_font_size_override("font_size", 9)
				d_lbl.add_theme_color_override("font_color", Color(0.7, 0.75, 0.8, 1.0))
				p_vbox.add_child(d_lbl)

			var metrics_lbl := Label.new()
			metrics_lbl.text = "💰 Direct Investment: %s | 👥 Jobs: %s | 📈 Quarterly Tax: %s / Qtr" % [
				b_cap, _format_number_commas(b_jobs), b_tax
			]
			metrics_lbl.add_theme_font_size_override("font_size", 9)
			metrics_lbl.add_theme_color_override("font_color", Color(0.4, 0.9, 0.55, 1.0))
			p_vbox.add_child(metrics_lbl)

			var btn_row := HBoxContainer.new()
			btn_row.add_theme_constant_override("separation", 8)
			p_vbox.add_child(btn_row)

			var accept_btn := Button.new()
			accept_btn.text = "✓ Authorize Commercial Entry (Accept)"
			accept_btn.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			accept_btn.add_theme_font_size_override("font_size", 9)
			var acc_style := StyleBoxFlat.new()
			acc_style.bg_color = Color(0.12, 0.38, 0.22, 0.9)
			acc_style.set_corner_radius_all(Curves.ACTION)
			accept_btn.add_theme_stylebox_override("normal", acc_style)
			accept_btn.pressed.connect(func(): _on_accept_global_business_pressed(b_id))
			Decision.apply(accept_btn, Decision.Action.APPROVE)
			btn_row.add_child(accept_btn)

			var decline_btn := Button.new()
			decline_btn.text = "✗ Decline Delegation"
			decline_btn.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			decline_btn.add_theme_font_size_override("font_size", 9)
			var dec_style := StyleBoxFlat.new()
			dec_style.bg_color = Color(0.4, 0.14, 0.16, 0.9)
			dec_style.set_corner_radius_all(Curves.ACTION)
			decline_btn.add_theme_stylebox_override("normal", dec_style)
			decline_btn.pressed.connect(func(): _on_decline_global_business_pressed(b_id))
			btn_row.add_child(decline_btn)

			pending_biz_container.add_child(p_card)

		if not has_pending:
			var empty_lbl := Label.new()
			empty_lbl.text = "No pending inbound proposals. Global enterprises arrive as the term progresses."
			empty_lbl.add_theme_font_size_override("font_size", 9)
			empty_lbl.add_theme_color_override("font_color", Color(0.6, 0.65, 0.7, 0.8))
			pending_biz_container.add_child(empty_lbl)

	# Populate Operating Roster
	if operating_biz_container:
		for child in operating_biz_container.get_children():
			operating_biz_container.remove_child(child)
			child.queue_free()

		var has_operating: bool = false
		for b in biz_list:
			if not (b is Dictionary):
				continue
			var status_str: String = str(b.get("status", "Pending"))
			if status_str != "Accepted":
				continue

			has_operating = true
			var b_name: String = str(b.get("business_name", "Global Enterprise"))
			var b_ind: String = str(b.get("industry", "Manufacturing"))
			var b_jobs: int = int(b.get("projected_jobs", 0))
			var b_tax: String = str(b.get("quarterly_tax_contribution_formatted", "R 0"))
			var day_dec: int = int(b.get("decided_on_day", 1))

			var row_lbl := Label.new()
			row_lbl.text = "• %s (%s) — Operating since Day %d | Yielding: %s / Qtr | %s Jobs" % [
				b_name, b_ind, day_dec, b_tax, _format_number_commas(b_jobs)
			]
			row_lbl.add_theme_font_size_override("font_size", 9)
			row_lbl.add_theme_color_override("font_color", Color(0.5, 0.85, 1.0, 1.0))
			operating_biz_container.add_child(row_lbl)

		if not has_operating:
			var empty_op_lbl := Label.new()
			empty_op_lbl.text = "No multinational corporations currently operating domestically."
			empty_op_lbl.add_theme_font_size_override("font_size", 9)
			empty_op_lbl.add_theme_color_override("font_color", Color(0.55, 0.6, 0.65, 0.8))
			operating_biz_container.add_child(empty_op_lbl)

func _update_messages_modal(state: Dictionary) -> void:
	var emails: Variant = state.get("emails", [])
	var email_list: Array = []
	if emails is Array:
		email_list = emails as Array

	var unread_total: int = get_unread_email_count(state)
	if chat_unread_count_label:
		chat_unread_count_label.text = str(max(1, unread_total))
	if chat_unread_badge:
		chat_unread_badge.visible = unread_total > 0

	# Count per channel
	var count_leg: int = 0
	var count_dip: int = 0
	var count_exec: int = 0
	for em in email_list:
		if em is Dictionary:
			var ch: String = str(em.get("channel", "Executive")).to_lower()
			if ch == "legislative":
				count_leg += 1
			elif ch == "diplomatic":
				count_dip += 1
			else:
				count_exec += 1

	if btn_msg_filter_all:
		btn_msg_filter_all.text = "All (%d)" % email_list.size()
		btn_msg_filter_all.modulate = Color(1.0, 0.9, 0.4) if active_message_filter == "All" else Color(0.85, 0.85, 0.9)
	if btn_msg_filter_legislative:
		btn_msg_filter_legislative.text = "🏛️ Legislative (%d)" % count_leg
		btn_msg_filter_legislative.modulate = Color(1.0, 0.9, 0.4) if active_message_filter == "Legislative" else Color(0.85, 0.85, 0.9)
	if btn_msg_filter_diplomatic:
		btn_msg_filter_diplomatic.text = "🌐 Bilateral (%d)" % count_dip
		btn_msg_filter_diplomatic.modulate = Color(1.0, 0.9, 0.4) if active_message_filter == "Diplomatic" else Color(0.85, 0.85, 0.9)
	if btn_msg_filter_executive:
		btn_msg_filter_executive.text = "📋 Cabinet (%d)" % count_exec
		btn_msg_filter_executive.modulate = Color(1.0, 0.9, 0.4) if active_message_filter == "Executive" else Color(0.85, 0.85, 0.9)

	var filtered_emails: Array = []
	for em in email_list:
		if em is Dictionary:
			var ch: String = str(em.get("channel", "Executive")).to_lower()
			if active_message_filter == "All":
				filtered_emails.append(em)
			elif active_message_filter == "Legislative" and ch == "legislative":
				filtered_emails.append(em)
			elif active_message_filter == "Diplomatic" and ch == "diplomatic":
				filtered_emails.append(em)
			elif active_message_filter == "Executive" and ch != "legislative" and ch != "diplomatic":
				filtered_emails.append(em)

	if msg_summary_label:
		msg_summary_label.text = "Sovereign In-Box • Showing %s Communications (%d of %d total, %d unread)" % [
			active_message_filter, filtered_emails.size(), email_list.size(), unread_total
		]

	if emails_list_vbox and empty_emails_label:
		for child in emails_list_vbox.get_children():
			if child != empty_emails_label:
				emails_list_vbox.remove_child(child)
				child.queue_free()

		if not filtered_emails.is_empty():
			empty_emails_label.visible = false
			for em in filtered_emails:
				var card := _create_email_item(em)
				emails_list_vbox.add_child(card)
		else:
			empty_emails_label.visible = true
			empty_emails_label.text = "[No incoming %s communications or dispatches]" % active_message_filter

func _create_email_item(email: Dictionary) -> Control:
	var email_id: String = _get_email_id(email)
	var is_read := is_email_read(email)
	var channel := str(email.get("channel", "Executive"))
	var urgency := str(email.get("urgency", "Routine"))
	var action_type := str(email.get("action_type", ""))
	var related_id := str(email.get("related_entity_id", ""))
	var avatar := str(email.get("avatar_symbol", "✉️"))
	var sender := str(email.get("sender", "Republic Official"))
	var sender_title := str(email.get("sender_title", "Official"))
	var subject := str(email.get("subject", "Executive Memo"))
	var body_txt := str(email.get("body", ""))
	var date_sent := str(email.get("date_sent", ""))

	var panel := PanelContainer.new()
	panel.size_flags_horizontal = Control.SIZE_EXPAND_FILL

	# Card Style
	var box_style := StyleBoxFlat.new()
	if not is_read:
		box_style.bg_color = Color(0.10, 0.14, 0.22, 0.95)
		box_style.border_color = Color(0.92, 0.80, 0.35, 0.85)
		box_style.set_border_width_all(1)
	else:
		box_style.bg_color = Color(0.08, 0.11, 0.16, 0.85)
		box_style.border_color = Color(0.20, 0.28, 0.38, 0.6)
		box_style.set_border_width_all(1)
	box_style.set_corner_radius_all(Curves.CARD)
	box_style.content_margin_left = 8
	box_style.content_margin_right = 8
	box_style.content_margin_top = 6
	box_style.content_margin_bottom = 6
	panel.add_theme_stylebox_override("panel", box_style)

	var vb := VBoxContainer.new()
	vb.add_theme_constant_override("separation", 4)
	panel.add_child(vb)

	# Row 1: Header HBox (Channel Pill, Urgency Tag, Subject, Date, Status Icon)
	var header_hbox := HBoxContainer.new()
	header_hbox.add_theme_constant_override("separation", 6)

	var ch_lbl := Label.new()
	ch_lbl.add_theme_font_size_override("font_size", 8)
	var ch_low := channel.to_lower()
	if ch_low == "legislative":
		ch_lbl.text = "[ 🏛️ LEGISLATIVE ]"
		ch_lbl.add_theme_color_override("font_color", Color(0.95, 0.82, 0.35, 1.0))
	elif ch_low == "diplomatic":
		ch_lbl.text = "[ 🌐 BILATERAL DEAL ]"
		ch_lbl.add_theme_color_override("font_color", Color(0.35, 0.85, 1.0, 1.0))
	elif ch_low == "security":
		ch_lbl.text = "[ ⚡ SECURITY INTEL ]"
		ch_lbl.add_theme_color_override("font_color", Color(1.0, 0.45, 0.45, 1.0))
	elif ch_low == "cabinet":
		ch_lbl.text = "[ 📋 CABINET MEMO ]"
		ch_lbl.add_theme_color_override("font_color", Color(0.65, 0.88, 0.65, 1.0))
	else:
		ch_lbl.text = "[ 📋 EXECUTIVE ]"
		ch_lbl.add_theme_color_override("font_color", Color(0.75, 0.82, 0.95, 1.0))
	header_hbox.add_child(ch_lbl)

	if urgency in ["Urgent", "Confidential", "Priority"]:
		var urg_lbl := Label.new()
		urg_lbl.add_theme_font_size_override("font_size", 8)
		if urgency == "Urgent":
			urg_lbl.text = "[ ⚠️ URGENT ]"
			urg_lbl.add_theme_color_override("font_color", Color(1.0, 0.35, 0.35, 1.0))
		elif urgency == "Confidential":
			urg_lbl.text = "[ 🔒 CONFIDENTIAL ]"
			urg_lbl.add_theme_color_override("font_color", Color(0.95, 0.70, 0.25, 1.0))
		else:
			urg_lbl.text = "[ ⚡ PRIORITY ]"
			urg_lbl.add_theme_color_override("font_color", Color(1.0, 0.90, 0.30, 1.0))
		header_hbox.add_child(urg_lbl)

	var subj_lbl := Label.new()
	subj_lbl.text = "%s %s" % [avatar, subject]
	subj_lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	subj_lbl.add_theme_font_size_override("font_size", 10)
	if not is_read:
		subj_lbl.add_theme_color_override("font_color", Color(0.96, 0.90, 0.45, 1.0))
	else:
		subj_lbl.add_theme_color_override("font_color", Color(0.72, 0.74, 0.80, 0.85))
	header_hbox.add_child(subj_lbl)

	if not date_sent.is_empty():
		var date_lbl := Label.new()
		date_lbl.text = date_sent
		date_lbl.add_theme_font_size_override("font_size", 8)
		date_lbl.add_theme_color_override("font_color", Color(0.55, 0.62, 0.72, 0.8))
		header_hbox.add_child(date_lbl)

	var status_icon := Label.new()
	status_icon.text = "✉️ NEW" if not is_read else "📭 Read"
	status_icon.add_theme_font_size_override("font_size", 8)
	status_icon.add_theme_color_override("font_color", Color(0.4, 0.95, 0.55, 1.0) if not is_read else Color(0.50, 0.55, 0.65, 0.7))
	header_hbox.add_child(status_icon)

	vb.add_child(header_hbox)

	# Row 2: Sender Details
	var sender_lbl := Label.new()
	sender_lbl.text = "From: %s  •  %s" % [sender, sender_title]
	sender_lbl.add_theme_font_size_override("font_size", 8)
	sender_lbl.add_theme_color_override("font_color", Color(0.45, 0.80, 0.95, 0.9))
	vb.add_child(sender_lbl)

	# Row 3: Body Text
	var body_lbl := Label.new()
	body_lbl.text = body_txt
	body_lbl.add_theme_font_size_override("font_size", 9)
	body_lbl.add_theme_color_override("font_color", Color(0.88, 0.90, 0.95, 0.95))
	body_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	vb.add_child(body_lbl)

	# Row 4: Action Buttons (if actionable or mark read)
	var act_hbox := HBoxContainer.new()
	act_hbox.add_theme_constant_override("separation", 8)

	if action_type == "view_chamber":
		var btn_view := Button.new()
		btn_view.add_theme_font_size_override("font_size", 8)
		btn_view.text = "🏛️ View Chamber & Floor Roster"
		btn_view.pressed.connect(func():
			open_policy_modal()
		)
		act_hbox.add_child(btn_view)

	elif action_type == "review_bilateral_deal":
		var p_id := related_id if not related_id.is_empty() else "prop_foreign_trade"
		var btn_accept := Button.new()
		btn_accept.add_theme_font_size_override("font_size", 8)
		btn_accept.text = "✅ Ratify Bilateral Accord"
		btn_accept.modulate = Color(0.4, 1.0, 0.6)
		btn_accept.pressed.connect(func():
			_on_email_deal_action_pressed(p_id, "accept", email_id)
		)
		act_hbox.add_child(btn_accept)

		var btn_decline := Button.new()
		btn_decline.add_theme_font_size_override("font_size", 8)
		btn_decline.text = "❌ Decline Accord"
		btn_decline.modulate = Color(1.0, 0.45, 0.45)
		btn_decline.pressed.connect(func():
			_on_email_deal_action_pressed(p_id, "reject", email_id)
		)
		act_hbox.add_child(btn_decline)

		var btn_folder := Button.new()
		btn_folder.add_theme_font_size_override("font_size", 8)
		btn_folder.text = "🌐 Bilateral Desk"
		btn_folder.pressed.connect(func():
			navigate_to_section(Section.DIPLOMACY)
		)
		act_hbox.add_child(btn_folder)

	if not is_read:
		var btn_mark := Button.new()
		btn_mark.add_theme_font_size_override("font_size", 8)
		btn_mark.text = "📭 Mark as Read"
		btn_mark.pressed.connect(func():
			_on_mark_single_email_read_pressed(email_id)
		)
		act_hbox.add_child(btn_mark)
	else:
		var read_conf := Label.new()
		read_conf.text = "✓ Read"
		read_conf.add_theme_font_size_override("font_size", 8)
		read_conf.add_theme_color_override("font_color", Color(0.48, 0.55, 0.65, 0.8))
		act_hbox.add_child(read_conf)

	vb.add_child(act_hbox)
	return panel

func _on_msg_filter_all_pressed() -> void:
	active_message_filter = "All"
	_update_messages_modal(latest_state)

func _on_msg_filter_legislative_pressed() -> void:
	active_message_filter = "Legislative"
	_update_messages_modal(latest_state)

func _on_msg_filter_diplomatic_pressed() -> void:
	active_message_filter = "Diplomatic"
	_update_messages_modal(latest_state)

func _on_msg_filter_executive_pressed() -> void:
	active_message_filter = "Executive"
	_update_messages_modal(latest_state)

func _on_open_legislative_dispatches_pressed() -> void:
	open_messages_modal("Legislative")

func _on_email_deal_action_pressed(proposal_id: String, decision: String, email_id: String) -> void:
	execute_diplomatic_response(proposal_id, decision, true)
	if not email_id.is_empty():
		mark_email_as_read(email_id)
		_update_messages_modal(latest_state)
	if status_ticker_label:
		status_ticker_label.text = "Bilateral Accord: Proposal %s %sed by presidential cable." % [proposal_id, decision]

func _on_mark_single_email_read_pressed(email_id: String) -> void:
	if email_id.is_empty():
		return
	mark_email_as_read(email_id)
	var req := {
		"action": "mark_email_read",
		"email_id": email_id,
		"request_id": "req_email_read_" + str(Time.get_ticks_msec())
	}
	_write_request_file(req)
	_update_messages_modal(latest_state)

func has_minister(portfolio_name: String, state: Dictionary) -> bool:
	var cab = state.get("cabinet", [])
	if cab is Array:
		for m in cab:
			if m is Dictionary:
				var p: String = str(m.get("portfolio", "")).to_lower().replace(" ", "").replace("&", "and")
				var target: String = portfolio_name.to_lower().replace(" ", "").replace("&", "and")
				if p == target:
					var m_name: String = str(m.get("minister_name", ""))
					var is_app: bool = bool(m.get("is_appointed", false))
					return is_app and not m_name.is_empty() and m_name != "Vacant"
	var field := portfolio_name.to_lower() + "_minister"
	if state.has(field):
		var val := str(state[field])
		return not val.is_empty() and val != "Vacant"
	return false

func _get_minister_name(portfolio_name: String, state: Dictionary) -> String:
	var cab = state.get("cabinet", [])
	if cab is Array:
		for m in cab:
			if m is Dictionary:
				var p: String = str(m.get("portfolio", "")).to_lower().replace(" ", "").replace("&", "and")
				var target: String = portfolio_name.to_lower().replace(" ", "").replace("&", "and")
				if p == target:
					return str(m.get("minister_name", "Vacant"))
	var field := portfolio_name.to_lower() + "_minister"
	if state.has(field):
		return str(state[field])
	return "Vacant"

func _reset_modern_office_visuals_to_missing() -> void:
	if top_president_name:
		top_president_name.text = "[No State Loaded]"
	if top_president_term:
		top_president_term.text = "[No State Loaded]"
	if top_treasury_delta: top_treasury_delta.visible = false
	if top_approval_delta: top_approval_delta.visible = false
	if top_stability_delta: top_stability_delta.visible = false
	if top_economy_delta: top_economy_delta.visible = false
	if top_capacity_delta: top_capacity_delta.visible = false
	if deck_yield_val:
		deck_yield_val.text = "[Unavailable]"
	if deck_tax_val:
		deck_tax_val.text = "[Unavailable]"
	if deck_cap_val:
		deck_cap_val.text = "[Unavailable]"
	if deck_cap_bar:
		deck_cap_bar.value = 0.0
	if deck_welfare_val:
		deck_welfare_val.text = "[Unavailable]"
	if deck_welfare_bar:
		deck_welfare_bar.value = 0.0
	if deck_dec_name1:
		deck_dec_name1.text = "[No Decisions]"
	if deck_dec_status1:
		deck_dec_status1.text = "Idle"
	if deck_dec_name2:
		deck_dec_name2.text = "None"
	if deck_dec_status2:
		deck_dec_status2.text = "Idle"
	if obj_val1:
		obj_val1.text = "[Unavailable]"
	if obj_bar1:
		obj_bar1.value = 0.0
	if obj_val2:
		obj_val2.text = "[Unavailable]"
	if obj_bar2:
		obj_bar2.value = 0.0
	if obj_val3:
		obj_val3.text = "[Unavailable]"
	if obj_bar3:
		obj_bar3.value = 0.0
	if obj_val4:
		obj_val4.text = "[Unavailable]"
	if obj_bar4:
		obj_bar4.value = 0.0
	if empty_events_label:
		empty_events_label.visible = true
	if dynamic_events_vbox:
		for child in dynamic_events_vbox.get_children():
			child.queue_free()

func _on_poll_timer_timeout() -> void:
	check_for_decision_results()
	if not study_order.is_empty() and Time.get_ticks_msec() - study_order_started > 15000:
		var notice := "Still awaiting treasury confirmation. Check the simulation watcher."
		if not FileAccess.file_exists(_resolve_request_path()):
			study_order = {}
			notice = "No confirmation received. You can retry without paying twice."
		else:
			study_order_started = Time.get_ticks_msec()
		customisation_status_label.text = notice
		status_ticker_label.text = notice

	if not pending_appointment_request_id.is_empty():
		if Time.get_ticks_msec() - pending_appointment_request_time > 15000:
			var timeout_msg := "Order Warning: Cabinet appointment request timed out without response from simulation processor. (Start watcher: dotnet run --project src/Republic.Cli -- --watch-requests)"
			if appointment_status_label:
				appointment_status_label.text = timeout_msg
			if status_ticker_label:
				status_ticker_label.text = timeout_msg
			pending_appointment_request_id = ""

	if not FileAccess.file_exists(current_state_path):
		return
	var mtime := FileAccess.get_modified_time(current_state_path)
	if mtime != last_modified_time:
		last_modified_time = mtime
		load_state_from_file(current_state_path)

func _format_number_commas(val: float) -> String:
	var rounded := int(round(val))
	var s := str(rounded)
	var is_neg := s.begins_with("-")
	if is_neg:
		s = s.substr(1)
	var formatted := ""
	var count := 0
	for i in range(s.length() - 1, -1, -1):
		if count > 0 and count % 3 == 0:
			formatted = "," + formatted
		formatted = s[i] + formatted
		count += 1
	return ("-" if is_neg else "") + formatted

# ==============================================================================
# 6. PHASE 3 CUSTOMISATION & PERSISTENCE API
# ==============================================================================

## Loads saved customisation for the active country/session from persistent disk
func load_saved_customization(target_country_id: String = "") -> void:
	var c_id := target_country_id
	if c_id.is_empty():
		c_id = str(latest_state.get("country_id", "player-country"))
	furnished_country = c_id
	active_customization = ExecutiveOfficeCatalog.load_customization(custom_save_path, c_id)
	apply_customization(active_customization)

## Saves current customisation choices to disk persistently
func save_current_customization() -> bool:
	var c_id := str(latest_state.get("country_id", "player-country"))
	if active_customization != null:
		active_customization["notification_ledger"] = notification_ledger.duplicate(true)
	var success := ExecutiveOfficeCatalog.save_customization(active_customization, custom_save_path, c_id)
	if success:
		if customisation_status_label:
			customisation_status_label.text = "Office Décor Saved: Design and portraits safely persisted to disk."
		if status_ticker_label:
			status_ticker_label.text = "Executive Office: Customised presidential office saved successfully."
		customization_saved.emit(active_customization)
	else:
		if customisation_status_label:
			customisation_status_label.text = "Save Error: Unable to write customisation file to disk."
	return success

## Applies an entire customisation dictionary to the decoupled visual layers
func apply_customization(custom_data: Dictionary) -> void:
	active_customization = custom_data

	# Synchronize notification ledger if present in custom_data
	if custom_data.has("notification_ledger") and custom_data["notification_ledger"] is Dictionary:
		var n_dict: Dictionary = custom_data["notification_ledger"]
		var email_ids = n_dict.get("read_email_ids", [])
		if email_ids is Array and not email_ids.is_empty():
			notification_ledger["read_email_ids"] = email_ids.duplicate()
		var rec_ids = n_dict.get("read_recommendation_ids", [])
		if rec_ids is Array and not rec_ids.is_empty():
			notification_ledger["read_recommendation_ids"] = rec_ids.duplicate()
		if n_dict.has("inbox_dismissed"):
			notification_ledger["inbox_dismissed"] = bool(n_dict.get("inbox_dismissed", false))
			inbox_badge_dismissed = notification_ledger["inbox_dismissed"]
		if n_dict.has("inbox_seen_decision"):
			notification_ledger["inbox_seen_decision"] = str(n_dict.get("inbox_seen_decision", ""))
		if n_dict.has("emails_dismissed"):
			notification_ledger["emails_dismissed"] = bool(n_dict.get("emails_dismissed", false))

	# 1. Portrait
	var portrait_id: String = str(custom_data.get("selected_portrait_id", "portrait_m1"))
	set_portrait_by_id(portrait_id)

	# 2. Flag
	var flag_id: String = str(custom_data.get("selected_flag_id", "flag_navy_gold"))
	set_flag_by_id(flag_id)

	# 3. Furniture Categories
	var installed: Dictionary = custom_data.get("installed_items", {})
	for cat in installed.keys():
		var item_id: String = installed[cat]
		_apply_item_visuals(item_id)

	if study:
		study.furnish(installed)
	customization_applied.emit(active_customization)

# ==============================================================================
# NOTIFICATION & MESSAGE READ/UNREAD PERSISTENCE LEDGER
# ==============================================================================

func _resolve_notification_ledger_path(override_path: String = "") -> String:
	if not override_path.is_empty():
		return override_path
	if not notification_save_path.is_empty():
		return notification_save_path
	if not custom_save_path.is_empty():
		return custom_save_path.replace(".json", "_notifications.json")
	return DEFAULT_NOTIFICATION_LEDGER_PATH

func load_notification_ledger(custom_path: String = "") -> Dictionary:
	var path := _resolve_notification_ledger_path(custom_path)
	var loaded_data: Dictionary = {}
	if FileAccess.file_exists(path):
		var file := FileAccess.open(path, FileAccess.READ)
		if file:
			var text := file.get_as_text()
			file.close()
			var parsed: Variant = JSON.parse_string(text)
			if parsed is Dictionary:
				loaded_data = parsed

	if loaded_data.is_empty() and active_customization != null and active_customization.has("notification_ledger") and active_customization["notification_ledger"] is Dictionary:
		loaded_data = active_customization["notification_ledger"]

	var email_ids: Variant = loaded_data.get("read_email_ids", [])
	notification_ledger["read_email_ids"] = (email_ids.duplicate() if email_ids is Array else [])
	var rec_ids: Variant = loaded_data.get("read_recommendation_ids", [])
	notification_ledger["read_recommendation_ids"] = (rec_ids.duplicate() if rec_ids is Array else [])
	notification_ledger["inbox_dismissed"] = bool(loaded_data.get("inbox_dismissed", false))
	notification_ledger["inbox_seen_decision"] = str(loaded_data.get("inbox_seen_decision", ""))
	notification_ledger["emails_dismissed"] = bool(loaded_data.get("emails_dismissed", false))
	notification_ledger["updated_at_utc"] = str(loaded_data.get("updated_at_utc", ""))

	inbox_badge_dismissed = notification_ledger["inbox_dismissed"]
	return notification_ledger

func save_notification_ledger(custom_path: String = "") -> bool:
	var path := _resolve_notification_ledger_path(custom_path)
	notification_ledger["updated_at_utc"] = Time.get_datetime_string_from_system(true)
	notification_ledger["inbox_dismissed"] = inbox_badge_dismissed

	if active_customization != null:
		active_customization["notification_ledger"] = notification_ledger.duplicate(true)

	var file := FileAccess.open(path, FileAccess.WRITE)
	if file == null:
		var fallback_path := FALLBACK_NOTIFICATION_LEDGER_PATH
		file = FileAccess.open(fallback_path, FileAccess.WRITE)
		if file == null:
			return false

	var json_str := JSON.stringify(notification_ledger, "\t")
	file.store_string(json_str)
	file.close()
	return true

func clear_notification_ledger(custom_path: String = "") -> void:
	notification_ledger = {
		"read_email_ids": [],
		"read_recommendation_ids": [],
		"inbox_dismissed": false,
		"inbox_seen_decision": "",
		"emails_dismissed": false,
		"updated_at_utc": ""
	}
	inbox_badge_dismissed = false
	var path := _resolve_notification_ledger_path(custom_path)
	if FileAccess.file_exists(path):
		var dir := DirAccess.open("user://")
		if dir:
			dir.remove(path.replace("user://", ""))

func _get_email_id(email: Dictionary) -> String:
	var id_val := str(email.get("id", "")).strip_edges()
	if not id_val.is_empty():
		return id_val
	var subj := str(email.get("subject", "")).strip_edges()
	var sender := str(email.get("sender", "")).strip_edges()
	return subj + "_" + sender

func is_email_read(email: Dictionary) -> bool:
	var m_id := _get_email_id(email)
	var read_ids: Array = notification_ledger.get("read_email_ids", [])
	return bool(email.get("is_read", false)) or read_ids.has(m_id)

func get_unread_email_count(state: Dictionary = {}) -> int:
	var state_to_use: Dictionary = state if not state.is_empty() else latest_state
	var emails: Variant = state_to_use.get("emails", [])
	var read_ids: Array = notification_ledger.get("read_email_ids", [])
	if emails is Array and not (emails as Array).is_empty():
		var unread: int = 0
		for em in (emails as Array):
			if em is Dictionary:
				var m_id: String = _get_email_id(em)
				var is_read_in_email: bool = bool(em.get("is_read", false))
				if not is_read_in_email and not read_ids.has(m_id):
					unread += 1
		return unread
	else:
		if bool(notification_ledger.get("emails_dismissed", false)):
			return 0
		return int(state_to_use.get("unread_email_count", 0))

func mark_email_as_read(email_id: String) -> void:
	if email_id.is_empty(): return
	var read_ids: Array = notification_ledger.get("read_email_ids", [])
	if not read_ids.has(email_id):
		read_ids.append(email_id)
		notification_ledger["read_email_ids"] = read_ids
		save_notification_ledger()
	var unread: int = get_unread_email_count(latest_state)
	if chat_unread_count_label:
		chat_unread_count_label.text = str(max(1, unread))
	if chat_unread_badge:
		chat_unread_badge.visible = unread > 0

func mark_all_emails_as_read() -> void:
	var emails: Variant = latest_state.get("emails", [])
	var read_ids: Array = notification_ledger.get("read_email_ids", [])
	if emails is Array and not (emails as Array).is_empty():
		for em in (emails as Array):
			if em is Dictionary:
				var m_id: String = _get_email_id(em)
				if not m_id.is_empty() and not read_ids.has(m_id):
					read_ids.append(m_id)
	notification_ledger["read_email_ids"] = read_ids
	notification_ledger["emails_dismissed"] = true
	save_notification_ledger()

	if chat_unread_badge:
		chat_unread_badge.visible = false
	if chat_unread_count_label:
		chat_unread_count_label.text = "1"

func mark_inbox_as_read() -> void:
	inbox_badge_dismissed = true
	notification_ledger["inbox_dismissed"] = true
	set_inbox_badge(false)

	var recs_val: Variant = latest_state.get("chief_of_staff_recommendations", [])
	var read_recs: Array = notification_ledger.get("read_recommendation_ids", [])
	if recs_val is Array:
		for r in (recs_val as Array):
			if r is Dictionary:
				var r_id: String = str(r.get("id", ""))
				if r_id.is_empty():
					r_id = str(r.get("title", ""))
				if not r_id.is_empty() and not read_recs.has(r_id):
					read_recs.append(r_id)
	notification_ledger["read_recommendation_ids"] = read_recs

	var dec_res := str(latest_state.get("latest_decision_result", ""))
	var has_pending := dec_res.contains("Pending") or latest_state.has("pending_decision")
	if has_pending:
		var current_sig := dec_res + "|" + str(latest_state.get("active_crisis", "")) + "|" + str(latest_state.get("pending_decision", ""))
		notification_ledger["inbox_seen_decision"] = current_sig

	save_notification_ledger()

## Updates the office with a specific presidential portrait by catalogue ID (5 male, 3 female)
func set_portrait_by_id(portrait_id: String) -> void:
	var p: Dictionary = ExecutiveOfficeCatalog.get_portrait(portrait_id)
	if p.is_empty():
		return

	active_customization["selected_portrait_id"] = portrait_id

	if portrait_name_label:
		portrait_name_label.text = "PRES. " + str(p.get("name", "")).to_upper()
	if portrait_placeholder_label:
		portrait_placeholder_label.text = str(p.get("archetype", "")).to_upper()
	if portrait_icon_label:
		portrait_icon_label.text = str(p.get("icon", ""))

	if portrait_canvas:
		var s := portrait_canvas.get_theme_stylebox("panel")
		var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
		new_s.bg_color = Color(p.get("accent_color", Color(0.15, 0.22, 0.36, 1.0)))
		portrait_canvas.add_theme_stylebox_override("panel", new_s)

## Updates the country flag using a catalogue flag ID
func set_flag_by_id(flag_id: String) -> void:
	var f: Dictionary = ExecutiveOfficeCatalog.get_flag(flag_id)
	if f.is_empty():
		return

	active_customization["selected_flag_id"] = flag_id

	if flag_banner:
		set_country_flag(Color(f.get("banner_color", Color(0.12, 0.22, 0.38, 1.0))))

	if flag_emblem_label:
		var c_name := str(latest_state.get("country_name", "REPUBLIC"))
		var code := c_name.replace("Federal Republic of ", "").replace("Republic of ", "").strip_edges()
		flag_emblem_label.text = code.to_upper() if not code.is_empty() and code != "[No State Loaded]" else "REPUBLIC"

## Applies an item to the visual room layers
func _apply_item_visuals(item_id: String) -> void:
	var item: Dictionary = ExecutiveOfficeCatalog.get_item(item_id)
	if item.is_empty():
		return

	var cat: String = str(item.get("category", ""))
	match cat:
		"desk_and_chair":
			if desk_surface and item.has("surface_color"):
				var s := desk_surface.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.surface_color
				desk_surface.add_theme_stylebox_override("panel", new_s)
			if desk_blotter and item.has("blotter_color"):
				var s := desk_blotter.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.blotter_color
				desk_blotter.add_theme_stylebox_override("panel", new_s)
			if presidential_chair and item.has("chair_color"):
				var s := presidential_chair.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.chair_color
				presidential_chair.add_theme_stylebox_override("panel", new_s)

		"visitor_seating":
			if visitor_table and item.has("table_color"):
				var s := visitor_table.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.table_color
				visitor_table.add_theme_stylebox_override("panel", new_s)
			if visitor_chair1 and item.has("seating_color"):
				var s := visitor_chair1.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.seating_color
				visitor_chair1.add_theme_stylebox_override("panel", new_s)
			if visitor_chair2 and item.has("seating_color"):
				var s := visitor_chair2.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.seating_color
				visitor_chair2.add_theme_stylebox_override("panel", new_s)

		"wall_and_flooring":
			if wall_backdrop and item.has("wall_color"):
				wall_backdrop.color = item.wall_color
			if floor_backdrop and item.has("floor_color"):
				floor_backdrop.color = item.floor_color

		"carpets_and_lighting":
			if office_carpet and item.has("carpet_color"):
				var s := office_carpet.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.carpet_color
				office_carpet.add_theme_stylebox_override("panel", new_s)
			if chandelier_label and item.has("light_color"):
				chandelier_label.set("theme_override_colors/font_color", item.light_color)

		"bookshelves_and_decor":
			if bookshelf_visual and item.has("decor_color"):
				var s := bookshelf_visual.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.decor_color
				bookshelf_visual.add_theme_stylebox_override("panel", new_s)
			if bookshelf_icon_label and item.has("decor_symbol"):
				bookshelf_icon_label.text = item.decor_symbol
			if bookshelf_label and item.has("decor_title"):
				bookshelf_label.text = item.decor_title

		"artwork_and_gifts":
			if artwork_visual and item.has("art_color"):
				var s := artwork_visual.get_theme_stylebox("panel")
				var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
				new_s.bg_color = item.art_color
				artwork_visual.add_theme_stylebox_override("panel", new_s)
			if artwork_icon_label and item.has("art_symbol"):
				artwork_icon_label.text = item.art_symbol
			if artwork_label and item.has("art_title"):
				artwork_label.text = item.art_title

## Temporarily previews an item in the office without saving
func preview_furniture_item(item_id: String) -> void:
	var item: Dictionary = ExecutiveOfficeCatalog.get_item(item_id)
	if item.is_empty():
		return
	var trial: Dictionary = active_customization.get("installed_items", {}).duplicate()
	trial[item.category] = item_id
	study.furnish(trial)
	if customisation_modal.visible:
		_show_study_preview(item.name)
	var name_str := str(item.get("name", item_id))
	if customisation_status_label:
		customisation_status_label.text = "Previewing: %s. Click Install/Equip to apply." % name_str
	if status_ticker_label:
		status_ticker_label.text = "Office Décor Preview: Previewing %s." % name_str

## Show the current trial without altering the saved design.
func _show_study_preview(title: String) -> void:
	$InterfaceLayer.hide()
	$OfficeEnvironment.process_mode = Node.PROCESS_MODE_DISABLED
	$OfficeEnvironment.offset_top = 0
	$OfficeEnvironment.offset_left = 0
	$OfficeEnvironment.offset_right = 0
	$OfficeEnvironment.offset_bottom = 0
	preview_return.text = "Preview   /   " + title + "       |       Return to catalog  [Esc]"
	preview_return.show()
	preview_return.grab_focus()

func _finish_study_preview() -> void:
	if not study:
		return
	study.furnish(active_customization.get("installed_items", {}))
	set_flag_by_id(active_customization.get("selected_flag_id", "flag_navy_gold"))
	set_portrait_by_id(active_customization.get("selected_portrait_id", "portrait_m1"))
	if preview_return.visible:
		preview_return.hide()
		$OfficeEnvironment.process_mode = Node.PROCESS_MODE_INHERIT
		$InterfaceLayer.show()
		_layout_header()
		status_ticker_label.text = "Office decor: showing installed furniture."

func preview_portrait(portrait_id: String) -> void:
	var previous = active_customization.get("selected_portrait_id", "portrait_m1")
	set_portrait_by_id(portrait_id)
	active_customization.selected_portrait_id = previous
	var p: Dictionary = ExecutiveOfficeCatalog.get_portrait(portrait_id)
	var name_str := str(p.get("name", portrait_id))
	if customisation_status_label:
		customisation_status_label.text = "Previewing Portrait: Pres. %s (%s)." % [name_str, p.get("archetype", "Leader")]
	if status_ticker_label:
		status_ticker_label.text = "Office Décor Preview: Previewing Pres. %s." % name_str

## Temporarily previews a flag
func preview_flag(flag_id: String) -> void:
	var previous = active_customization.get("selected_flag_id", "flag_navy_gold")
	set_flag_by_id(flag_id)
	active_customization.selected_flag_id = previous
	var f: Dictionary = ExecutiveOfficeCatalog.get_flag(flag_id)
	if customisation_modal.visible and not f.is_empty():
		_show_study_preview(f.name)
	var name_str := str(f.get("name", flag_id))
	if customisation_status_label:
		customisation_status_label.text = "Previewing Flag: %s." % name_str
	if status_ticker_label:
		status_ticker_label.text = "Office Décor Preview: Previewing %s." % name_str

## Selects, equips, and persists an item
func select_and_install_item(item_id: String) -> void:
	var item: Dictionary = ExecutiveOfficeCatalog.get_item(item_id)
	if item.is_empty():
		return

	var cat: String = str(item.get("category", ""))
	var installed: Dictionary = active_customization.get("installed_items", {})
	installed[cat] = item_id
	active_customization["installed_items"] = installed

	_apply_item_visuals(item_id)
	study.furnish(installed)
	save_current_customization()

	if customisation_status_label:
		customisation_status_label.text = "Installed: '%s' is now equipped in the presidential office." % str(item.get("name", item_id))
	if status_ticker_label:
		status_ticker_label.text = "Office Décor: Equipped %s." % str(item.get("name", item_id))

	_populate_catalog_category(current_customization_category)

## Selects, equips, and persists a portrait
func select_and_install_portrait(portrait_id: String) -> void:
	set_portrait_by_id(portrait_id)
	save_current_customization()
	var p: Dictionary = ExecutiveOfficeCatalog.get_portrait(portrait_id)
	if customisation_status_label:
		customisation_status_label.text = "Installed: Pres. %s is now displayed in the office." % str(p.get("name", portrait_id))
	if status_ticker_label:
		status_ticker_label.text = "Office Décor: Displaying portrait of Pres. %s." % str(p.get("name", portrait_id))
	_populate_catalog_category("portraits")

## Selects, equips, and persists a flag
func select_and_install_flag(flag_id: String) -> void:
	set_flag_by_id(flag_id)
	save_current_customization()
	var f: Dictionary = ExecutiveOfficeCatalog.get_flag(flag_id)
	if customisation_status_label:
		customisation_status_label.text = "Installed: Flag '%s' is now displayed on the stanchion." % f.name
	if status_ticker_label:
		status_ticker_label.text = "Office Décor: National flag updated to %s." % f.name
	_populate_catalog_category("portraits")

## Prompts purchase confirmation modal for an unowned item
func prompt_purchase_item(item: Dictionary) -> void:
	pending_purchase_item = item

	var price: int = int(item.get("price_repu", 0))
	var treas_val: float = float(latest_state.get("treasury_balance", 0.0))
	var remaining: float = treas_val - float(price)

	if purchase_item_name_label:
		purchase_item_name_label.text = "Item: " + str(item.get("name", "Unknown Item"))
	if purchase_item_desc_label:
		purchase_item_desc_label.text = str(item.get("description", ""))
	if purchase_price_label:
		purchase_price_label.text = "REPU Price: R " + _format_number_commas(price)
	if purchase_approval_label:
		purchase_approval_label.text = "Approval: " + str(item.get("approval_required", "Presidential Facilities Cleared"))
	if purchase_install_time_label:
		purchase_install_time_label.text = "Installation Time: " + str(item.get("install_time_wat", "Immediate"))
	if purchase_treasury_impact_label:
		purchase_treasury_impact_label.text = "Treasury: R %s | Projected: R %s" % [_format_number_commas(int(treas_val)), _format_number_commas(int(remaining))]

	if purchase_notice_label:
		purchase_notice_label.text = "Authoritative Accounting: Submits formal procurement order. Real simulation balance verified."

	if purchase_confirm_modal:
		purchase_confirm_modal.visible = true

func _close_purchase_confirm_modal() -> void:
	pending_purchase_item = {}
	if purchase_confirm_modal:
		purchase_confirm_modal.visible = false

## Executes purchase confirmation using authoritative economy validation
func confirm_purchase_pending_item() -> Dictionary:
	if pending_purchase_item.is_empty():
		return { "success": false, "message": "No pending purchase item selected." }

	var item := pending_purchase_item
	var owned: Array = active_customization.get("owned_items", [])
	var check := ExecutiveOfficeCatalog.check_item_availability(item, latest_state, owned)

	if not check.can_purchase and not check.can_install:
		if customisation_status_label:
			customisation_status_label.text = "Purchase Rejected: " + check.reason
		_close_purchase_confirm_modal()
		return { "success": false, "message": check.reason }

	if check.can_install:
		_close_purchase_confirm_modal()
		select_and_install_item(item.id)
		return {"success": true, "message": "Installed."}

	if not study_order.is_empty() or not office_directive_id.is_empty() or not pending_appointment_request_id.is_empty() or FileAccess.file_exists(_resolve_request_path()):
		customisation_status_label.text = "Another decision is awaiting confirmation."
		return {"success": false, "message": customisation_status_label.text}
	var request := {
		"request_id": "req_furniture_" + str(Time.get_ticks_usec()),
		"action": "purchase_furniture", "item_id": item.id,
		"category": item.category, "price_repu": item.price_repu,
		"country_name": latest_state.get("country_name", ""),
		"country_id": latest_state.get("country_id", "player-country")
	}
	study_order = request
	study_order_started = Time.get_ticks_msec()
	if not _write_request_file(request):
		study_order = {}
		return {"success": false, "message": "Could not submit the furniture request."}
	_close_purchase_confirm_modal()
	var message := "Awaiting treasury confirmation for %s." % item.name
	customisation_status_label.text = message
	return {"success": true, "pending": true, "message": message}

func _complete_study_order(result: Dictionary) -> void:
	var order := study_order
	study_order = {}
	if order.country_id != latest_state.get("country_id", "player-country"):
		return
	if result.get("success", result.get("Success", false)) != true:
		customisation_status_label.text = str(result.get("message", "Purchase declined."))
		return
	var owned: Array = active_customization.get("owned_items", [])
	if not owned.has(order.item_id):
		owned.append(order.item_id)
	active_customization.owned_items = owned
	select_and_install_item(order.item_id)
	if result.has("treasury_balance"):
		latest_state.treasury_balance = result.treasury_balance
		latest_state.treasury = "R " + _format_number_commas(float(result.treasury_balance))
		customisation_treasury_label.text = "Available Treasury: " + latest_state.treasury

## Resets all office customisation to default
func reset_customization_to_default() -> void:
	var def := ExecutiveOfficeCatalog.get_default_customization()
	def.owned_items = active_customization.get("owned_items", def.owned_items).duplicate()
	apply_customization(def)
	save_current_customization()
	if customisation_status_label:
		customisation_status_label.text = "Office Décor: Reset to standard presidential office specifications."
	if status_ticker_label:
		status_ticker_label.text = "Executive Office: Reset office customisation to default."
	_populate_catalog_category(current_customization_category)

# ==============================================================================
# 7. DECOUPLED VISUAL LAYER CUSTOMIZATION API (PRESERVED)
# ==============================================================================
## Updates the capital window view with custom scenery art
func set_city_scenery_texture(texture: Texture2D) -> void:
	if city_scenery and city_scenery.has_method("update_scenery"):
		city_scenery.update_scenery(texture)

## Updates the framed presidential portrait in the office
func set_presidential_portrait(portrait_texture: Texture2D, president_name: String = "", party_name: String = "") -> void:
	if portrait_name_label and not president_name.is_empty():
		portrait_name_label.text = president_name
	if portrait_party_label and not party_name.is_empty():
		portrait_party_label.text = "Party: " + party_name
	if portrait_canvas:
		var tr := portrait_canvas.find_child("PortraitTexture", true, false) as TextureRect
		if tr:
			tr.texture = portrait_texture

## Updates the country flag colors and heraldry in the office
func _sync_national_flag() -> void:
	if not study or not study.national_standard:
		return
	var design := founding_flag
	if design.is_empty():
		design = flag_banner.to_flag_data()
	study.national_standard.set_flag_data(design)
	office_colours.set_flag_data(design)

func set_country_flag(banner_color: Color, emblem_text: String = "") -> void:
	if flag_banner:
		flag_banner.set("primary_color", banner_color)
	_sync_national_flag()
	if flag_emblem_label and not emblem_text.is_empty():
		flag_emblem_label.text = emblem_text

## Updates desk surface materials
func set_desk_style(surface_color: Color, blotter_color: Color) -> void:
	if desk_surface:
		var style := desk_surface.get_theme_stylebox("panel") as StyleBoxFlat
		if style:
			style.bg_color = surface_color
	if desk_blotter:
		var style := desk_blotter.get_theme_stylebox("panel") as StyleBoxFlat
		if style:
			style.bg_color = blotter_color

# ==============================================================================
# 8. INTERACTIVE NAVIGATION (GAME SECTIONS)
# ==============================================================================
func _on_switch_to_desk_button_pressed() -> void:
	navigate_to_section(Section.OVERVIEW)
	get_tree().change_scene_to_file("res://PresidentialDesk.tscn")

func _on_sign_out_button_pressed() -> void:
	print("[EXECUTIVE OFFICE]: Signing out. Returning to Sovereign Gateway (Auth.tscn).")
	if is_inside_tree() and get_tree() != null:
		get_tree().change_scene_to_file("res://Auth.tscn")

func _on_refresh_button_pressed() -> void:
	if load_live_state():
		_submit_office_directive({"action": "refresh_governance"})
	if status_ticker_label:
		if office_directive_id.is_empty():
			status_ticker_label.text = "Executive Briefing: Showing the latest available simulation state."

func _on_nav_overview_pressed() -> void:
	navigate_to_section(Section.OVERVIEW)

func _on_nav_cabinet_pressed() -> void:
	navigate_to_section(Section.CABINET)

func _on_nav_economy_pressed() -> void:
	navigate_to_section(Section.ECONOMY)

func _on_nav_campaign_pressed() -> void:
	navigate_to_section(Section.CAMPAIGN)

func _on_nav_diplomacy_pressed() -> void:
	navigate_to_section(Section.DIPLOMACY)

func _on_nav_briefings_pressed() -> void:
	navigate_to_section(Section.BRIEFINGS)

func _on_nav_customise_pressed() -> void:
	navigate_to_section(Section.CUSTOMISE)

## Navigates to a specific game section reusing existing PresidentialDesk functionality
func navigate_to_section(section: Section) -> void:
	close_all_modals(false)
	collapse_all_docks()
	left_dock_pinned = false
	right_dock_pinned = false
	active_nav_section = section
	_update_nav_button_highlights()

	if section == Section.OVERVIEW:
		if status_ticker_label:
			status_ticker_label.text = "Executive Office: Main presidential workspace and situational telemetry."
		return

	if section == Section.GOVERNMENT or section == Section.CABINET:
		set_left_dock_expanded(true)
		if status_ticker_label:
			status_ticker_label.text = "Government: Reviewing Executive Cabinet, Constitutional Portfolios, and Press Briefings."
		return

	if section == Section.ECONOMY:
		open_economy_modal()
		return

	if section == Section.POLICY:
		open_policy_modal()
		return

	if section == Section.DEVELOPMENT:
		open_development_modal()
		return

	if section == Section.DIPLOMACY:
		set_right_dock_expanded(true)
		open_dossier_modal()
		active_nav_section = Section.DIPLOMACY
		_update_nav_button_highlights()
		return

	if section == Section.SECURITY:
		open_security_modal()
		return

	if section == Section.MESSAGES:
		open_messages_modal()
		return

	if section == Section.BUFFS:
		open_buffs_modal()
		return

	if section == Section.COMMAND_CENTRE:
		open_command_centre_modal()
		return

	if section == Section.BRIEFINGS:
		open_briefing_modal()
		return

	if section == Section.CUSTOMISE:
		open_customisation_modal()
		return

	# Reuses PresidentialDesk functionality without duplicating simulation logic
	var desk_script = load("res://PresidentialDesk.gd")
	if desk_script:
		desk_script.requested_section = int(section)
	get_tree().change_scene_to_file("res://PresidentialDesk.tscn")

func _update_nav_button_highlights() -> void:
	# Primary 10 Bottom Nav Buttons
	var btm_buttons := [
		btn_nav_overview,
		btn_nav_government,
		btn_nav_economy,
		btn_nav_policy,
		btn_nav_development,
		btn_nav_diplomacy,
		btn_nav_security,
		btn_nav_messages,
		btn_nav_buffs,
		btn_nav_command
	]

	var section_to_btm_idx := {
		Section.OVERVIEW: 0,
		Section.GOVERNMENT: 1,
		Section.CABINET: 1,
		Section.ECONOMY: 2,
		Section.POLICY: 3,
		Section.CAMPAIGN: 3,
		Section.DEVELOPMENT: 4,
		Section.DIPLOMACY: 5,
		Section.SECURITY: 6,
		Section.MESSAGES: 7,
		Section.BUFFS: 8,
		Section.COMMAND_CENTRE: 9
	}

	var active_btm_idx = section_to_btm_idx.get(active_nav_section, 0)
	for i in range(btm_buttons.size()):
		var btn: Button = btm_buttons[i]
		if btn:
			Nav.select(btn, i == active_btm_idx)

	# Office navigation rail
	var rail_buttons := [nav_overview_button, nav_cabinet_button, nav_economy_button, nav_campaign_button, nav_diplomacy_button, nav_briefings_button, nav_customise_button]
	for i in range(rail_buttons.size()):
		var b: Button = rail_buttons[i]
		if b:
			Nav.select(b, i == int(active_nav_section))


func _on_hotline_phone_pressed() -> void:
	set_hotline_badge(false)
	hotline_badge_dismissed = true
	open_hotline_modal()

func _on_executive_inbox_pressed() -> void:
	mark_inbox_as_read()
	open_briefing_modal()

func _on_intelligence_dossier_pressed() -> void:
	set_dossier_badge(false)
	dossier_badge_dismissed = true
	open_dossier_modal()

func _on_blotter_button_pressed() -> void:
	if journal.compact:
		status_ticker_label.text = "Executive Desk: Presidential agenda."
		if journal.is_inside_tree():
			journal.open("Today")
		return
	if is_session_briefing_visible():
		dismiss_session_briefing()
	else:
		if latest_state.is_empty():
			load_live_state()
		update_session_briefing(latest_state)
		show_session_briefing(false)
	if status_ticker_label:
		status_ticker_label.text = "Executive Desk: Presidential blotter and schedule reviewed."

func _on_capital_window_pressed() -> void:
	if journal.compact:
		if journal.is_inside_tree():
			journal.open("Nation")
		return
	var time_str := str(latest_state.get("simulation_time", "Day 0, 00:00 WAT"))
	var stab_str := str(latest_state.get("stability", "Stable"))
	if status_ticker_label:
		status_ticker_label.text = "Capital Vista: Overlooking Arcadia capital district. Simulation time: %s | Stability: %s." % [time_str, stab_str]

func _on_presidential_portrait_pressed() -> void:
	if status_ticker_label:
		status_ticker_label.text = "Presidential Mandate: Viewing head of state executive portrait and office customisation."
	open_customisation_modal("portraits")

func open_briefing_modal() -> void:
	mark_inbox_as_read()
	close_all_modals()
	active_nav_section = Section.BRIEFINGS
	_update_nav_button_highlights()
	if modal_backdrop:
		modal_backdrop.visible = true
	if briefing_modal:
		briefing_modal.visible = true
	if latest_state.has("reserve_supported_rate") and not current_state_path.is_empty():
		_submit_office_directive({"action": "refresh_governance"})
	if status_ticker_label and office_directive_id.is_empty():
		status_ticker_label.text = "Executive Briefing: Presidential situation report and active memoranda opened."

func open_media_desk_modal() -> void:
	close_all_modals()
	if modal_backdrop:
		modal_backdrop.visible = true
	if media_desk_modal:
		media_desk_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Media Desk: Presidential review of pending sensitive news dispatches."
	_update_media_desk_modal(latest_state)

func close_media_desk_modal() -> void:
	if media_desk_modal:
		media_desk_modal.visible = false
	if modal_backdrop and not is_any_modal_open():
		modal_backdrop.visible = false

func open_hotline_modal() -> void:
	close_all_modals()
	if modal_backdrop:
		modal_backdrop.visible = true
	if hotline_modal:
		hotline_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Hotline Console: Secure diplomatic channel opened."

func open_dossier_modal() -> void:
	close_all_modals(false)
	if modal_backdrop:
		modal_backdrop.visible = true
	if dossier_modal:
		dossier_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Intelligence Dossier: National security posture and military readiness reviewed."

func open_customisation_modal(category_id: String = "portraits") -> void:
	close_all_modals()
	active_nav_section = Section.CUSTOMISE
	_update_nav_button_highlights()
	if modal_backdrop:
		modal_backdrop.visible = true
	if customisation_modal:
		customisation_modal.visible = true

	# Update live treasury balance display in modal header
	if customisation_treasury_label:
		var treas := str(latest_state.get("treasury", ""))
		if treas.is_empty() and latest_state.has("treasury_balance"):
			treas = "R " + _format_number_commas(float(latest_state.get("treasury_balance", 0.0)))
		customisation_treasury_label.text = "Available Treasury: " + (treas if not treas.is_empty() else "[No State Loaded]")

	_populate_catalog_category(category_id)

func close_customisation_modal() -> void:
	_finish_study_preview()
	if customisation_modal:
		customisation_modal.visible = false
	if purchase_confirm_modal:
		purchase_confirm_modal.visible = false
	if modal_backdrop:
		modal_backdrop.visible = false
	active_nav_section = Section.OVERVIEW
	_update_nav_button_highlights()

func close_all_modals(reset_nav: bool = true) -> void:
	if customisation_modal and customisation_modal.visible:
		_finish_study_preview()
	if modal_backdrop: modal_backdrop.visible = false
	if briefing_modal: briefing_modal.visible = false
	if media_desk_modal: media_desk_modal.visible = false
	if hotline_modal: hotline_modal.visible = false
	if dossier_modal: dossier_modal.visible = false
	if customisation_modal: customisation_modal.visible = false
	if purchase_confirm_modal: purchase_confirm_modal.visible = false
	if cabinet_appointment_modal: cabinet_appointment_modal.visible = false
	if capital_project_card: capital_project_card.visible = false
	if chat_popup_modal: chat_popup_modal.visible = false
	if command_centre_modal: command_centre_modal.visible = false
	if development_modal: development_modal.visible = false
	if policy_modal: policy_modal.visible = false
	if economy_modal: economy_modal.visible = false
	if messages_modal: messages_modal.visible = false
	if buffs_modal: buffs_modal.visible = false
	if reset_nav:
		active_nav_section = Section.OVERVIEW
		_update_nav_button_highlights()

func is_any_modal_open() -> bool:
	return (briefing_modal and briefing_modal.visible) or \
		(media_desk_modal and media_desk_modal.visible) or \
		(hotline_modal and hotline_modal.visible) or \
		(dossier_modal and dossier_modal.visible) or \
		(customisation_modal and customisation_modal.visible) or \
		(purchase_confirm_modal and purchase_confirm_modal.visible) or \
		(cabinet_appointment_modal and cabinet_appointment_modal.visible) or \
		(capital_project_card and capital_project_card.visible) or \
		(chat_popup_modal and chat_popup_modal.visible) or \
		(command_centre_modal and command_centre_modal.visible) or \
		(development_modal and development_modal.visible) or \
		(policy_modal and policy_modal.visible) or \
		(economy_modal and economy_modal.visible) or \
		(messages_modal and messages_modal.visible) or \
		(buffs_modal and buffs_modal.visible)

func open_chat_popup_modal() -> void:
	close_all_modals()
	if modal_backdrop: modal_backdrop.visible = true
	if chat_popup_modal: chat_popup_modal.visible = true
	mark_all_emails_as_read()
	if status_ticker_label:
		status_ticker_label.text = "Alliance Chat: Secure messaging console opened."

func open_command_centre_modal() -> void:
	close_all_modals()
	active_nav_section = Section.COMMAND_CENTRE
	_update_nav_button_highlights()
	if modal_backdrop: modal_backdrop.visible = true
	if command_centre_modal: command_centre_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Warfare Command: Supreme military operations console opened."

func open_development_modal() -> void:
	close_all_modals()
	active_nav_section = Section.DEVELOPMENT
	_update_nav_button_highlights()
	if modal_backdrop: modal_backdrop.visible = true
	if development_modal: development_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Development Desk: National infrastructure and major capital works."

func open_policy_modal() -> void:
	close_all_modals()
	active_nav_section = Section.POLICY
	_update_nav_button_highlights()
	if modal_backdrop: modal_backdrop.visible = true
	if policy_modal: policy_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Legislative Chamber: Reviewing national policies and 50:50 systemic bills."

func open_economy_modal() -> void:
	close_all_modals()
	active_nav_section = Section.ECONOMY
	_update_nav_button_highlights()
	if modal_backdrop: modal_backdrop.visible = true
	if economy_modal: economy_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Economy & Treasury: Central Bank and national fiscal telemetry."

func open_security_modal() -> void:
	open_dossier_modal()
	active_nav_section = Section.SECURITY
	_update_nav_button_highlights()
	if status_ticker_label:
		status_ticker_label.text = "National Security: Reviewing intelligence dossiers and defense posture."

func open_messages_modal(filter: String = "") -> void:
	close_all_modals()
	active_nav_section = Section.MESSAGES
	_update_nav_button_highlights()
	if modal_backdrop: modal_backdrop.visible = true
	if messages_modal: messages_modal.visible = true
	if not filter.is_empty():
		active_message_filter = filter
	_update_messages_modal(latest_state)
	if status_ticker_label:
		status_ticker_label.text = "Executive Messages: Reviewing diplomatic cables and floor intelligence."

func open_buffs_modal() -> void:
	close_all_modals()
	active_nav_section = Section.BUFFS
	_update_nav_button_highlights()
	if modal_backdrop: modal_backdrop.visible = true
	if buffs_modal: buffs_modal.visible = true
	if status_ticker_label:
		status_ticker_label.text = "Presidential Decrees: Reviewing national buffs and executive orders."

# Handlers for Primary Navigation
func _on_chat_shortcut_pressed() -> void:
	if chat_popup_modal and chat_popup_modal.visible:
		close_all_modals()
	else:
		open_chat_popup_modal()

func _on_send_chat_button_pressed() -> void:
	if chat_line_edit == null or chat_messages_vbox == null: return
	var msg := chat_line_edit.text.strip_edges()
	if msg.is_empty(): return
	var p := Label.new()
	p.text = "President Okafor: %s" % msg
	p.add_theme_font_size_override("font_size", 9)
	p.add_theme_color_override("font_color", Color(0.92, 0.85, 0.4, 1))
	chat_messages_vbox.add_child(p)
	chat_line_edit.text = ""

func _on_btn_nav_overview_pressed() -> void:
	navigate_to_section(Section.OVERVIEW)

func _on_btn_nav_government_pressed() -> void:
	navigate_to_section(Section.GOVERNMENT)

func _on_btn_nav_economy_pressed() -> void:
	navigate_to_section(Section.ECONOMY)

func _on_btn_nav_policy_pressed() -> void:
	navigate_to_section(Section.POLICY)

func _on_btn_nav_development_pressed() -> void:
	navigate_to_section(Section.DEVELOPMENT)

func _on_btn_nav_diplomacy_pressed() -> void:
	navigate_to_section(Section.DIPLOMACY)

func _on_btn_nav_security_pressed() -> void:
	navigate_to_section(Section.SECURITY)

func _on_btn_nav_messages_pressed() -> void:
	navigate_to_section(Section.MESSAGES)

func _on_btn_nav_buffs_pressed() -> void:
	navigate_to_section(Section.BUFFS)

func _on_btn_nav_command_pressed() -> void:
	navigate_to_section(Section.COMMAND_CENTRE)

# Handlers for Simulation Speed Controls
func set_simulation_speed(speed: int) -> void:
	simulation_speed = clampi(speed, 0, 2)
	_update_speed_controls_ui()
	if simulation_speed == 0:
		if poll_timer:
			poll_timer.paused = true
		if media_auto_publish_timer:
			media_auto_publish_timer.paused = true
		if status_ticker_label:
			status_ticker_label.text = "⏸ Simulation PAUSED. Executive decisions on standby."
	elif simulation_speed == 1:
		if poll_timer:
			poll_timer.paused = false
			poll_timer.wait_time = 0.5
		if media_auto_publish_timer:
			media_auto_publish_timer.paused = false
			media_auto_publish_timer.wait_time = 30.0
		if status_ticker_label:
			status_ticker_label.text = "► Simulation running at 1.0x normal speed."
	elif simulation_speed == 2:
		if poll_timer:
			poll_timer.paused = false
			poll_timer.wait_time = 0.2
		if media_auto_publish_timer:
			media_auto_publish_timer.paused = false
			media_auto_publish_timer.wait_time = 10.0
		if status_ticker_label:
			status_ticker_label.text = "►► Simulation speed accelerated to 2.0x (Fast)."

func _update_speed_controls_ui() -> void:
	var active_color := Color(0.95, 0.82, 0.35, 1.0)
	var inactive_color := Color(0.7, 0.75, 0.85, 0.7)
	if speed_pause_btn:
		speed_pause_btn.modulate = active_color if simulation_speed == 0 else inactive_color
	if speed_play_btn:
		speed_play_btn.modulate = active_color if simulation_speed == 1 else inactive_color
	if speed_fast_btn:
		speed_fast_btn.modulate = active_color if simulation_speed == 2 else inactive_color

func _on_speed_pause_pressed() -> void:
	set_simulation_speed(0)

func _on_speed_play_pressed() -> void:
	set_simulation_speed(1)

func _on_speed_fast_pressed() -> void:
	set_simulation_speed(2)

# Handlers for Interactive Dashboard Cards & Links
func _on_card_yield_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_economy_modal()

func _on_card_tax_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_economy_modal()

func _on_card_capacity_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_development_modal()

func _on_card_treasury_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_economy_modal()

func _on_card_approval_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_briefing_modal()

func _on_card_stability_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_briefing_modal()

func _on_card_corruption_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_briefing_modal()

func _on_card_economy_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_command_centre_modal()

func _on_president_card_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_customisation_modal("portraits")

func _on_deck_yield_card_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_economy_modal()

func _on_deck_tax_card_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_economy_modal()

func _on_deck_capacity_card_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_development_modal()

func _on_deck_welfare_card_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_briefing_modal()

func _on_deck_decisions_card_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_policy_modal()

func _on_card_objectives_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		open_development_modal()

func _on_events_view_all_pressed() -> void:
	open_briefing_modal()

# Handlers for New Portfolios
func _on_appoint_defense_pressed() -> void:
	open_appointment_modal("Defense")

func _on_appoint_foreign_affairs_pressed() -> void:
	open_appointment_modal("ForeignAffairs")

func _on_appoint_health_pressed() -> void:
	open_appointment_modal("Health")

func _on_appoint_education_pressed() -> void:
	open_appointment_modal("Education")

func _on_appoint_oil_and_gas_pressed() -> void:
	open_appointment_modal("OilAndGas")

func _on_appoint_resources_pressed() -> void:
	open_appointment_modal("Resources")

# Handlers for Command Centre
func _on_troops_slider_changed(val: float) -> void:
	if troops_label:
		troops_label.text = "Committed Personnel: %s" % _format_number_commas(int(val))

func _on_execute_attack_pressed() -> void:
	var target := "Republic of Azuria"
	if target_country_option and target_country_option.selected >= 0:
		target = target_country_option.get_item_text(target_country_option.selected)
	var op_type := "MilitaryReconnaissance"
	if operation_type_option and operation_type_option.selected >= 0:
		op_type = operation_type_option.get_item_text(operation_type_option.selected)
	var troops := 5000
	if troops_slider:
		troops = int(troops_slider.value)

	var is_espionage: bool = op_type.contains("Recon") or op_type.contains("Sabotage") or op_type.contains("Cyber") or op_type.contains("Intel") or op_type.contains("Infiltration") or op_type.contains("Espionage")

	var req_id := ("req_spy_" if is_espionage else "req_war_") + str(Time.get_unix_time_from_system())
	var req_dict := {
		"request_id": req_id,
		"action": ("launch_espionage_mission" if is_espionage else "military_attack"),
		"operation_type": op_type,
		"target_country_id": target,
		"target_country": target,
		"title": "Operation " + op_type,
		"troops_committed": troops,
		"resolve_immediately": true,
		"confirmed": true,
		"client_timestamp": Time.get_datetime_string_from_system()
	}
	_write_request_file(req_dict)
	if cmd_result_label:
		cmd_result_label.text = "Tactical Status: Military directive dispatched to armed forces command. Awaiting simulation result."
	if status_ticker_label:
		status_ticker_label.text = "Warfare Directive: Authorized %s against %s with %s troops." % [op_type, target, _format_number_commas(troops)]

# Handlers for Development Projects

func _on_start_rail_pressed() -> void:
	if not has_minister("Infrastructure", latest_state):
		if dev_status_label: dev_status_label.text = "❌ Cannot initiate High-Speed Rail: Requires an appointed Minister of Infrastructure!"
		return
	_initiate_project("HighSpeedRail")

func _on_start_port_pressed() -> void:
	if not has_minister("Infrastructure", latest_state):
		if dev_status_label: dev_status_label.text = "❌ Cannot initiate Deepwater Port: Requires an appointed Minister of Infrastructure!"
		return
	_initiate_project("DeepwaterPort")

func _on_start_renewable_pressed() -> void:
	if not has_minister("Resources", latest_state):
		if dev_status_label: dev_status_label.text = "❌ Cannot initiate Renewable Mega-Grid: Requires an appointed Minister of Resources!"
		return
	_initiate_project("RenewableEnergy")

func _on_start_hospital_pressed() -> void:
	if not has_minister("Health", latest_state):
		if dev_status_label: dev_status_label.text = "❌ Cannot initiate Teaching Hospital: Requires an appointed Minister of Health!"
		return
	_initiate_project("Hospital")

func _on_start_sez_pressed() -> void:
	if not has_minister("Finance", latest_state):
		if dev_status_label: dev_status_label.text = "❌ Cannot initiate Special Economic Zone: Requires an appointed Minister of Finance!"
		return
	_initiate_project("EconomicZone")

func _on_start_supercomputer_pressed() -> void:
	if not has_minister("Education", latest_state):
		if dev_status_label: dev_status_label.text = "❌ Cannot initiate Supercomputer Center: Requires an appointed Minister of Education/Science!"
		return
	_initiate_project("Supercomputer")

func _on_start_dam_pressed() -> void:
	if not has_minister("Resources", latest_state):
		if dev_status_label: dev_status_label.text = "❌ Cannot initiate Irrigation Mega-Dam: Requires an appointed Minister of Resources!"
		return
	_initiate_project("IrrigationDam")

func _on_start_roads_pressed() -> void:
	_initiate_project("Roads")

func _on_start_university_pressed() -> void:
	if not has_minister("Education", latest_state):
		if dev_status_label:
			dev_status_label.text = "❌ Cannot initiate National University: Requires an appointed Minister of Education!"
		return
	_initiate_project("University")

func _on_start_refinery_pressed() -> void:
	if not has_minister("OilAndGas", latest_state):
		if dev_status_label:
			dev_status_label.text = "❌ Cannot initiate Sovereign Refinery: Requires an appointed Minister of Oil & Gas!"
		return
	_initiate_project("Refinery")

func _on_start_mine_pressed() -> void:
	if not has_minister("Resources", latest_state):
		if dev_status_label:
			dev_status_label.text = "❌ Cannot initiate Strategic Mine: Requires an appointed Minister of Resources!"
		return
	_initiate_project("Mine")

func _initiate_project(proj_type: String) -> void:
	var req_id := "req_proj_" + str(Time.get_unix_time_from_system())
	var req_dict := {
		"request_id": req_id,
		"action": "start_project",
		"project_type": proj_type,
		"client_timestamp": Time.get_datetime_string_from_system()
	}
	_write_request_file(req_dict)
	if dev_status_label:
		dev_status_label.text = "Authorized capital project: %s. Commissioning teams." % proj_type
	if status_ticker_label:
		status_ticker_label.text = "Development Directive: Commenced %s project." % proj_type

# Handlers for Policy & Legislative Chamber

func _on_court_lawmaker_pressed(lawmaker_id: String, incentive_type: String) -> void:
	var req_id := "req_court_" + str(Time.get_unix_time_from_system())
	var req_dict := {
		"request_id": req_id,
		"action": "court_legislator",
		"legislator_id": lawmaker_id,
		"incentive_type": incentive_type,
		"client_timestamp": Time.get_datetime_string_from_system()
	}
	_write_request_file(req_dict)
	if pol_status_label:
		pol_status_label.text = "Dispatched executive envoy to court lawmaker (%s)..." % incentive_type
	if status_ticker_label:
		status_ticker_label.text = "Parliamentary Directive: Initiated floor-crossing courtship (%s)." % incentive_type

func _on_propose_bill_pressed() -> void:
	var req_id := "req_bill_" + str(Time.get_unix_time_from_system())
	var req_dict := {
		"request_id": req_id,
		"action": "propose_bill",
		"title": "National Infrastructure Modernization Act",
		"client_timestamp": Time.get_datetime_string_from_system()
	}
	_write_request_file(req_dict)
	if pol_status_label:
		pol_status_label.text = "Legislative bill proposed: National Infrastructure Modernization Act."

func _on_vote_bill_pressed() -> void:
	var req_id := "req_vote_" + str(Time.get_unix_time_from_system())
	var req_dict := {
		"request_id": req_id,
		"action": "vote_bill",
		"client_timestamp": Time.get_datetime_string_from_system()
	}
	_write_request_file(req_dict)
	if pol_status_label:
		pol_status_label.text = "Roll-call voting conducted in parliament."

func _on_veto_bill_pressed() -> void:
	var req_id := "req_veto_" + str(Time.get_unix_time_from_system())
	var req_dict := {
		"request_id": req_id,
		"action": "veto_bill",
		"client_timestamp": Time.get_datetime_string_from_system()
	}
	_write_request_file(req_dict)
	if pol_status_label:
		pol_status_label.text = "Executive veto exercised against legislative bill."

func _on_buy_buff1_pressed() -> void:
	var req_id := "req_buff_" + str(Time.get_unix_time_from_system())
	var req_dict := {
		"request_id": req_id,
		"action": "buy_buff",
		"buff_id": "infrastructure_surge",
		"client_timestamp": Time.get_datetime_string_from_system()
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Presidential Decree: Infrastructure Surge enacted."

func _on_econ_desk_link_pressed() -> void:
	var desk_script = load("res://PresidentialDesk.gd")
	if desk_script:
		desk_script.requested_section = 2
	get_tree().change_scene_to_file("res://PresidentialDesk.tscn")

func _on_rate_hike_pressed() -> void:
	var req_id := "req_cb_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "central_bank",
		"operation": "rate_hike",
		"value": 0.5,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Central Bank: Benchmark interest rate hike enacted (+0.5%)."

func _on_rate_cut_pressed() -> void:
	var req_id := "req_cb_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "central_bank",
		"operation": "rate_cut",
		"value": 0.5,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Central Bank: Benchmark interest rate cut enacted (-0.5%)."

func _on_regime_managed_pressed() -> void:
	var req_id := "req_fx_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "forex_decision",
		"currency_regime": "ManagedFloat",
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Forex Policy: Sovereign Managed Float regime adopted."

func _on_regime_pegged_pressed() -> void:
	var req_id := "req_fx_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "forex_decision",
		"currency_regime": "PeggedToUSD",
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Forex Policy: Fixed exchange peg to USD adopted."

func _on_regime_floating_pressed() -> void:
	var req_id := "req_fx_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "forex_decision",
		"currency_regime": "Floating",
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Forex Policy: Free floating currency regime adopted."

func _on_inject_reserves_pressed() -> void:
	_submit_reserve_transfer("inject_reserves")

func _on_sterilize_reserves_pressed() -> void:
	_submit_reserve_transfer("sterilize_reserves")

func _submit_reserve_transfer(operation: String) -> void:
	if not reserve_amount:
		return
	reserve_amount.apply()
	var amount := reserve_amount.value * 1000000.0
	var available := float(latest_state.get("foreign_reserves" if operation == "inject_reserves" else "treasury_balance", 0.0))
	if amount <= 0.0 or amount > available:
		_show_office_directive_feedback("central_bank", "Enter a reserve transfer within the source balance.")
		return
	_submit_office_directive({"action": "central_bank", "operation": operation, "value": amount, "confirmed": true})

func _on_rebalance_budget_pressed() -> void:
	var req_id := "req_bgt_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "adjust_budget",
		"defense": 500000000.0,
		"healthcare": 450000000.0,
		"education": 400000000.0,
		"infrastructure": 600000000.0,
		"science": 300000000.0,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Fiscal Policy: Ministry budget rebalanced."

func _on_take_domestic_loan_pressed() -> void:
	var req_id := "req_loan_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "take_loan",
		"loan_type": "domestic",
		"amount": 25000000.0,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Debt Management: Domestic sovereign bond issued (+R 25M)."

func _on_take_external_loan_pressed() -> void:
	var req_id := "req_loan_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "take_loan",
		"loan_type": "external",
		"amount": 50000000.0,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Debt Management: Multilateral external loan facility contracted (+R 50M)."

func _on_repay_debt_pressed() -> void:
	var req_id := "req_loan_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "repay_loan",
		"loan_type": "domestic",
		"amount": 25000000.0,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Debt Management: Sovereign debt repaid (-R 25M)."

func _on_accept_global_business_pressed(biz_id: String) -> void:
	var req_id := "req_biz_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "global_business_decision",
		"business_id": biz_id,
		"decision": "accept",
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Commercial Policy: Authorizing inbound global enterprise entry..."

func _on_decline_global_business_pressed(biz_id: String) -> void:
	var req_id := "req_biz_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "global_business_decision",
		"business_id": biz_id,
		"decision": "decline",
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Commercial Policy: Inbound global enterprise proposal declined."

func _on_take_recommended_loan_pressed() -> void:
	execute_take_recommended_loan()

func _on_plan_standard_pressed() -> void:
	execute_set_repayment_plan("Standard Amortization")

func _on_plan_accelerated_pressed() -> void:
	execute_set_repayment_plan("Accelerated Debt Paydown")

func _on_plan_surplus_pressed() -> void:
	execute_set_repayment_plan("Surplus-Linked Paydown")

func _on_enact_revenue_activity_pressed(activity_id: String) -> void:
	execute_enact_revenue_activity(activity_id)

func execute_take_recommended_loan() -> Dictionary:
	var req_id := "req_loan_rec_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var ok := _write_request_file({
		"request_id": req_id,
		"action": "take_recommended_loan",
		"confirmed": true
	})
	var msg := "Accepted recommended Finance Minister loan package." if ok else "Failed to submit loan request."
	if status_ticker_label:
		status_ticker_label.text = "Finance Ministry: " + msg
	return { "success": ok, "message": msg, "request_id": req_id }

func execute_set_repayment_plan(plan_name: String) -> Dictionary:
	var req_id := "req_repay_plan_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var ok := _write_request_file({
		"request_id": req_id,
		"action": "set_repayment_plan",
		"plan_name": plan_name,
		"confirmed": true
	})
	var msg := "Debt repayment schedule set to '%s'." % plan_name if ok else "Failed to set repayment plan."
	if status_ticker_label:
		status_ticker_label.text = "Debt Management: " + msg
	return { "success": ok, "message": msg, "plan_name": plan_name, "request_id": req_id }

func execute_enact_revenue_activity(activity_id: String) -> Dictionary:
	var req_id := "req_rev_act_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var ok := _write_request_file({
		"request_id": req_id,
		"action": "enact_revenue_activity",
		"activity_id": activity_id,
		"confirmed": true
	})
	var msg := "Enacted national revenue drive '%s'." % activity_id if ok else "Failed to enact revenue activity."
	if status_ticker_label:
		status_ticker_label.text = "Revenue Mobilization: " + msg
	return { "success": ok, "message": msg, "activity_id": activity_id, "request_id": req_id }

func execute_complete_appointment() -> Dictionary:
	var req_id := "req_comp_app_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var ok := _write_request_file({
		"request_id": req_id,
		"action": "complete_appointment",
		"confirmed": true
	})
	is_appointment_active = false
	active_appointment_time_remaining = 0.0
	if latest_state is Dictionary:
		latest_state["is_appointment_in_progress"] = false
		latest_state["active_appointment_time_remaining_seconds"] = 0.0
	if appointment_timer_card:
		appointment_timer_card.visible = false
	_update_cabinet_portfolios_ui(latest_state if not latest_state.is_empty() else { "is_appointment_in_progress": false, "active_appointment_time_remaining_seconds": 0.0 })
	return { "success": ok, "message": "Completed appointment hearing.", "request_id": req_id }

func _write_request_file(req_dict: Dictionary) -> bool:
	var req_path := _resolve_request_path()
	var file := FileAccess.open(req_path, FileAccess.WRITE)
	if file == null:
		return false
	file.store_string(JSON.stringify(req_dict, "	"))
	file.close()
	_try_run_cli_request_processor()
	return true

func _on_modal_backdrop_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		if purchase_confirm_modal and purchase_confirm_modal.visible:
			_close_purchase_confirm_modal()
		else:
			close_all_modals()

var office_directive_id := ""
var office_directive_action := ""
var commitment_feedback: Label
var office_directive_wait := 0.0
var office_directive_poll := 0.0
var commitment_panel: VBoxContainer
var commitment_details: Label
var commitment_actions: HBoxContainer

func _show_office_directive_feedback(action: String, message: String) -> void:
	if action == "play_clock":
		return
	if action in ["hold_meeting", "crisis_response", "refresh_governance", "opposition_action", "enterprise"]:
		journal.notice.text = message
	if status_ticker_label:
		status_ticker_label.text = message
	if action == "central_bank" and reserve_feedback:
		reserve_feedback.text = message
	if action in ["rural_road_commitment", "refresh_governance"] and commitment_feedback:
		commitment_feedback.text = message

func _submit_office_directive(request: Dictionary) -> void:
	var action := str(request.get("action", ""))
	if not office_directive_id.is_empty() or not study_order.is_empty():
		return
	if not pending_appointment_request_id.is_empty() or FileAccess.file_exists(_resolve_request_path()):
		_show_office_directive_feedback(action, "A directive is already waiting for the simulation.")
		return
	var request_id := "office_" + str(Time.get_ticks_usec())
	var payload := request.duplicate()
	payload["request_id"] = request_id
	if not _write_request_file(payload):
		_show_office_directive_feedback(action, "Could not send the directive to the simulation.")
		return
	office_directive_id = request_id
	office_directive_wait = 12.0
	office_directive_poll = 0.0
	office_directive_action = action
	_show_office_directive_feedback(action, "Directive sent. Awaiting the simulation.")

func _poll_office_directive(delta: float) -> void:
	if office_directive_id.is_empty():
		return
	office_directive_wait -= delta
	office_directive_poll -= delta
	if office_directive_poll > 0.0:
		return
	office_directive_poll = 0.3
	check_for_decision_results()
	if office_directive_id.is_empty():
		return
	if office_directive_wait <= 0.0:
		office_directive_id = ""
		_show_office_directive_feedback(office_directive_action, "No reply yet. Check that the simulation watcher is running.")

func _update_rural_road_briefing(state: Dictionary) -> void:
	var commitment: Variant = state.get("rural_road_commitment")
	if not commitment is Dictionary or not briefing_decisions_label:
		if commitment_panel:
			commitment_panel.hide()
		return
	if not commitment_panel:
		commitment_panel = VBoxContainer.new()
		var parent := briefing_decisions_label.get_parent()
		parent.add_child(commitment_panel)
		parent.move_child(commitment_panel, briefing_decisions_label.get_index() + 1)
		commitment_details = Label.new()
		commitment_details.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		commitment_panel.add_child(commitment_details)
		commitment_feedback = Label.new()
		commitment_feedback.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		commitment_panel.add_child(commitment_feedback)
		commitment_actions = HBoxContainer.new()
		commitment_panel.add_child(commitment_actions)
		for choice in [["Fund now (R 500k)", "fund"], ["Stage delivery (R 350k)", "stage"], ["Renegotiate", "renegotiate"]]:
			var button := Button.new()
			button.text = choice[0]
			var option: String = choice[1]
			button.pressed.connect(_submit_office_directive.bind({"action": "rural_road_commitment", "option": option}))
			commitment_actions.add_child(button)
		var development := Button.new()
		development.text = "Open Development"
		development.pressed.connect(navigate_to_section.bind(Section.DEVELOPMENT))
		commitment_panel.add_child(development)
		var credit := HBoxContainer.new()
		credit.name = "CreditDecision"
		commitment_panel.add_child(credit)
		for choice in [["Share the podium", "share_credit"], ["Claim presidential credit", "claim_credit"]]:
			var button := Button.new()
			button.text = choice[0]
			var option: String = choice[1]
			button.pressed.connect(_submit_office_directive.bind({"action": "rural_road_commitment", "option": option}))
			credit.add_child(button)
	commitment_panel.show()
	var status := str(commitment.get("status", commitment.get("Status", "Pledged")))
	var due := str(commitment.get("dueAt", commitment.get("DueAt", "")))
	var finance := str(state.get("finance_minister_name", "Finance Office"))
	if finance == "Vacant" or finance.is_empty():
		finance = "Finance Office"
	var notes: PackedStringArray = ["Rural roads commitment - " + status, "Stakeholder: Central Federation of Trade Unions"]
	if not due.is_empty() and due != "<null>":
		notes.append("Delivery by " + due.replace("T", " "))
	if status in ["Awaiting funding", "Renegotiated"]:
		notes.append(finance + " recommends comparing the 24-hour full plan with the cheaper 48-hour staged plan.")
	var record: Variant = commitment.get("record", commitment.get("Record", []))
	if record is Array:
		for entry in record:
			notes.append(str(entry))
	commitment_details.text = "\n".join(notes)
	commitment_actions.visible = status in ["Awaiting funding", "Renegotiated"]
	commitment_actions.get_child(2).visible = status == "Awaiting funding"
	var credit: Control = commitment_panel.get_node("CreditDecision") as Control
	credit.visible = bool(commitment.get("CreditDecisionPending", false))

func _update_national_record(state: Dictionary) -> void:
	if not briefing_decisions_label:
		return
	var parent := briefing_decisions_label.get_parent()
	var history := parent.get_node_or_null("NationalRecord") as Label
	if not history:
		history = Label.new()
		history.name = "NationalRecord"
		history.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		parent.add_child(history)
	var entries: Variant = state.get("national_record", [])
	history.visible = entries is Array and not entries.is_empty()
	if history.visible:
		history.text = "National record\n" + "\n".join(PackedStringArray(entries))

func _on_briefing_desk_button_pressed() -> void:
	navigate_to_section(Section.BRIEFINGS)

func _on_hotline_desk_button_pressed() -> void:
	navigate_to_section(Section.DIPLOMACY)

func _on_dossier_desk_button_pressed() -> void:
	navigate_to_section(Section.BRIEFINGS)

func _on_toggle_left_dock_pressed() -> void:
	var now_expanded := not is_left_dock_expanded()
	set_left_dock_expanded(now_expanded)
	left_dock_pinned = now_expanded

func _on_toggle_right_dock_pressed() -> void:
	var now_expanded := not is_right_dock_expanded()
	set_right_dock_expanded(now_expanded)
	right_dock_pinned = now_expanded

func _on_left_dock_mouse_entered() -> void:
	set_left_dock_expanded(true)

func _on_left_dock_mouse_exited() -> void:
	if not left_dock_pinned and left_dock:
		var vp := left_dock.get_viewport()
		if vp != null:
			var mouse_pos := vp.get_mouse_position()
			if left_dock.get_global_rect().grow(16.0).has_point(mouse_pos):
				return
		set_left_dock_expanded(false)

func _on_right_dock_mouse_entered() -> void:
	set_right_dock_expanded(true)

func _on_right_dock_mouse_exited() -> void:
	if not right_dock_pinned and right_dock:
		var vp := right_dock.get_viewport()
		if vp != null:
			var mouse_pos := vp.get_mouse_position()
			if right_dock.get_global_rect().has_point(mouse_pos):
				return
		set_right_dock_expanded(false)

# ==============================================================================
# PROGRESSIVE DISCLOSURE & DOCK MANAGEMENT
# ==============================================================================
func collapse_all_docks() -> void:
	set_left_dock_expanded(false)
	set_right_dock_expanded(false)

func _resize_dock(dock: Control, expanded: bool) -> void:
	var room := $OfficeEnvironment as Control
	dock.set_anchors_and_offsets_preset(Control.PRESET_TOP_LEFT)
	dock.size = Vector2(340 if expanded else 240, room.size.y - 24 if expanded else 42)
	if dock == left_dock:
		dock.visible = expanded or not journal.compact
		var center := room.position + room.size * Vector2(0.5, 0.79)
		dock.position = Vector2(center.x - dock.size.x / 2, room.position.y + 12 if expanded else center.y - 21)
	else:
		dock.visible = expanded
		dock.position = room.position + Vector2(room.size.x - dock.size.x - 12, 12)

func set_left_dock_expanded(expanded: bool) -> void:
	if left_dock:
		var content := left_dock.find_child("LeftDockContent", true, false) as Control
		if content:
			content.visible = expanded
		_resize_dock(left_dock, expanded)
		if toggle_left_dock_button:
			toggle_left_dock_button.text = ("" if journal.compact else "Presidential Desk    ") + ("▲" if expanded else "▼")

func set_right_dock_expanded(expanded: bool) -> void:
	if right_dock:
		var content := right_dock.find_child("RightDockContent", true, false) as Control
		if content:
			content.visible = expanded
		_resize_dock(right_dock, expanded)
		if toggle_right_dock_button:
			toggle_right_dock_button.text = "▲" if expanded else "▼"

func is_left_dock_expanded() -> bool:
	if left_dock:
		var content := left_dock.find_child("LeftDockContent", true, false) as Control
		return content.visible if content else false
	return false

func is_right_dock_expanded() -> bool:
	if right_dock:
		var content := right_dock.find_child("RightDockContent", true, false) as Control
		return content.visible if content else false
	return false

func trigger_dock_alert(dock_id: String) -> void:
	var target: PanelContainer = null
	if dock_id == "left" or dock_id == "domestic":
		set_left_dock_expanded(true)
		target = left_dock
	elif dock_id == "right" or dock_id == "foreign" or dock_id == "crisis":
		set_right_dock_expanded(true)
		target = right_dock
	elif dock_id == "bottom" or dock_id == "project":
		target = bottom_dock

	if target:
		flashing_dock = target
		var s := target.get_theme_stylebox("panel")
		var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
		new_s.border_color = Color(0.95, 0.75, 0.2, 0.95)
		target.add_theme_stylebox_override("panel", new_s)
		if dock_flash_timer:
			dock_flash_timer.start(2.5)

func _on_dock_flash_timeout() -> void:
	if flashing_dock:
		var s := flashing_dock.get_theme_stylebox("panel")
		var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
		new_s.border_color = Color(0.2, 0.28, 0.4, 0.7)
		flashing_dock.add_theme_stylebox_override("panel", new_s)
		flashing_dock = null

# ==============================================================================
# DESK NOTIFICATION BADGES API
# ==============================================================================
func set_hotline_badge(visible_state: bool, badge_text: String = "!") -> void:
	if hotline_badge:
		hotline_badge.visible = visible_state
	if hotline_badge_label and not badge_text.is_empty():
		hotline_badge_label.text = badge_text

func set_dossier_badge(visible_state: bool, badge_text: String = "!") -> void:
	if dossier_badge:
		dossier_badge.visible = visible_state
	if dossier_badge_label and not badge_text.is_empty():
		dossier_badge_label.text = badge_text

func set_inbox_badge(visible_state: bool, badge_text: String = "1") -> void:
	if inbox_badge:
		inbox_badge.visible = visible_state
	if inbox_badge_label and not badge_text.is_empty():
		inbox_badge_label.text = badge_text

func is_hotline_badge_visible() -> bool:
	return hotline_badge != null and hotline_badge.visible

func is_dossier_badge_visible() -> bool:
	return dossier_badge != null and dossier_badge.visible

func is_inbox_badge_visible() -> bool:
	return inbox_badge != null and inbox_badge.visible

# ==============================================================================
# SOFT IDENTITY FEEDBACK (PORTRAIT & FLAG)
# ==============================================================================
func update_portrait_state_feedback(approval: float, stability: float, has_crisis: bool = false) -> void:
	if portrait_frame:
		var s := portrait_frame.get_theme_stylebox("panel")
		var new_s := (s.duplicate() if s else StyleBoxFlat.new()) as StyleBoxFlat
		if not has_crisis and approval >= 65.0 and stability >= 60.0:
			new_s.border_color = Color(0.95, 0.80, 0.25, 0.95) # warm radiant gold
			new_s.shadow_color = Color(0.85, 0.65, 0.15, 0.45)
			new_s.shadow_size = 8
			if portrait_canvas:
				portrait_canvas.modulate = Color(1.05, 1.02, 0.98, 1.0)
		elif not has_crisis and approval >= 45.0 and stability >= 45.0:
			new_s.border_color = Color(0.50, 0.58, 0.70, 0.85) # slate neutral
			new_s.shadow_color = Color(0.1, 0.15, 0.25, 0.3)
			new_s.shadow_size = 4
			if portrait_canvas:
				portrait_canvas.modulate = Color(0.92, 0.92, 0.95, 1.0)
		else:
			new_s.border_color = Color(0.38, 0.32, 0.32, 0.75) # dimmed somber charcoal
			new_s.shadow_color = Color(0.0, 0.0, 0.0, 0.0)
			new_s.shadow_size = 0
			if portrait_canvas:
				portrait_canvas.modulate = Color(0.68, 0.68, 0.72, 1.0) # desaturated/shadowed
		portrait_frame.add_theme_stylebox_override("panel", new_s)

func update_flag_state_feedback(stability: float, has_crisis: bool = false) -> void:
	if flag_banner:
		if not has_crisis and stability >= 70.0:
			flag_banner.modulate = Color(1.05, 1.05, 1.05, 1.0)
			flag_sway_amplitude = 1.2
			flag_sway_frequency = 1.5
		elif not has_crisis and stability >= 45.0:
			flag_banner.modulate = Color(0.88, 0.88, 0.90, 1.0)
			flag_sway_amplitude = 1.8
			flag_sway_frequency = 2.0
		else:
			flag_banner.modulate = Color(0.68, 0.65, 0.70, 1.0)
			flag_sway_amplitude = 2.6
			flag_sway_frequency = 2.8

# ==============================================================================
# SESSION BRIEFING TOAST API
# ==============================================================================
func _extract_numeric_value(val: Variant) -> float:
	if val is float or val is int:
		return float(val)
	var s := str(val).replace("R", "").replace("$", "").replace(",", "").replace("%", "").strip_edges()
	if s.is_valid_float():
		return s.to_float()
	return 0.0

func update_session_briefing(state: Dictionary) -> void:
	if state.is_empty():
		return

	var c_name := str(state.get("country_name", "Republic"))
	var curr_treas_val: float = float(state.get("treasury_balance", _extract_numeric_value(state.get("treasury", 0.0))))
	var curr_app: float = float(state.get("approval_rating", _extract_numeric_value(state.get("approval", 0.0))))
	var curr_stab: float = float(state.get("stability_rating", _extract_numeric_value(state.get("stability", 0.0))))
	var curr_proj := str(state.get("active_project", "None"))
	var curr_crisis := str(state.get("active_crisis", "None"))

	var treas_str := str(state.get("treasury", ""))
	if treas_str.is_empty() and state.has("treasury_balance"):
		treas_str = "R " + _format_number_commas(curr_treas_val)
	var app_str := str(state.get("approval", ""))
	if app_str.is_empty() and state.has("approval_rating"):
		app_str = "%0.1f%%" % curr_app
	var stab_str := str(state.get("stability", ""))
	if stab_str.is_empty() and state.has("stability_rating"):
		stab_str = "%0.1f%%" % curr_stab

	var base_metrics := "%s | Liquid Reserves: %s | Approval: %s | Stability: %s" % [
		c_name,
		(treas_str if not treas_str.is_empty() else "[No State Loaded]"),
		(app_str if not app_str.is_empty() else "[No State Loaded]"),
		(stab_str if not stab_str.is_empty() else "[No State Loaded]")
	]

	if previous_state.is_empty():
		# Initial load: honest baseline summary
		if session_briefing_title:
			session_briefing_title.text = "📋 EXECUTIVE SESSION BRIEFING"
		if session_briefing_metrics_label:
			session_briefing_metrics_label.text = base_metrics
		if session_briefing_status_label:
			var msg := str(state.get("latest_decision_result", ""))
			if msg.is_empty():
				msg = str(state.get("status_message", "Executive office online."))
			session_briefing_status_label.text = "Active Program: %s | Crisis Posture: %s | Status: %s" % [curr_proj, curr_crisis, msg]
		last_session_delta_summary = base_metrics
		previous_state = state.duplicate(true)
	else:
		# Delta calculation between previous_state and new state
		var prev_treas_val: float = float(previous_state.get("treasury_balance", _extract_numeric_value(previous_state.get("treasury", 0.0))))
		var prev_app: float = float(previous_state.get("approval_rating", _extract_numeric_value(previous_state.get("approval", 0.0))))
		var prev_stab: float = float(previous_state.get("stability_rating", _extract_numeric_value(previous_state.get("stability", 0.0))))
		var prev_proj := str(previous_state.get("active_project", "None"))

		var diff_treas: float = curr_treas_val - prev_treas_val
		var diff_app: float = curr_app - prev_app
		var diff_stab: float = curr_stab - prev_stab

		var treas_delta_str := ("+R " if diff_treas >= 0.0 else "-R ") + _format_number_commas(abs(diff_treas))
		var app_delta_str := ("+" if diff_app >= 0.0 else "") + "%0.1f%%" % diff_app
		var stab_delta_str := ("+" if diff_stab >= 0.0 else "") + "%0.1f%%" % diff_stab

		var proj_delta_str := ""
		if curr_proj != prev_proj and prev_proj != "None":
			proj_delta_str = "Project Shift: %s (was %s)" % [curr_proj, prev_proj]
		else:
			proj_delta_str = "Active Program: " + curr_proj

		var cab_delta_str := ""
		var prev_cab = previous_state.get("cabinet", [])
		var curr_cab = state.get("cabinet", [])
		if prev_cab != curr_cab and not str(prev_cab).is_empty():
			cab_delta_str = "Cabinet: Portfolio shifts detected"
		else:
			var cs := float(state.get("civil_service_quality", 0.3)) * 100.0
			var cc := float(state.get("corruption_control", 0.3)) * 100.0
			cab_delta_str = "Capacity: CS %0.0f%% | CC %0.0f%%" % [cs, cc]

		if session_briefing_title:
			session_briefing_title.text = "📋 SESSION DELTA BRIEFING"
		if session_briefing_metrics_label:
			session_briefing_metrics_label.text = "%s | Deltas: Treas %s, App %s, Stab %s" % [base_metrics, treas_delta_str, app_delta_str, stab_delta_str]
		if session_briefing_status_label:
			session_briefing_status_label.text = "%s | %s" % [proj_delta_str, cab_delta_str]
		last_session_delta_summary = "Treasury Delta: %s | Approval: %s | Stability: %s" % [treas_delta_str, app_delta_str, stab_delta_str]
		previous_state = state.duplicate(true)

func show_session_briefing(auto_dismiss: bool = true) -> void:
	if session_briefing_toast:
		session_briefing_toast.visible = true
	if auto_dismiss:
		if session_briefing_timer and session_briefing_timer.is_inside_tree():
			session_briefing_timer.start(5.0)

func dismiss_session_briefing() -> void:
	if session_briefing_toast:
		session_briefing_toast.visible = false
	if session_briefing_timer and session_briefing_timer.is_inside_tree() and not session_briefing_timer.is_stopped():
		session_briefing_timer.stop()

func is_session_briefing_visible() -> bool:
	return session_briefing_toast != null and session_briefing_toast.visible

func _on_session_briefing_toast_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		dismiss_session_briefing()

# ------------------------------------------------------------------------------
# DIPLOMATIC DESK PROP & DOSSIER API
# ------------------------------------------------------------------------------
func set_diplomatic_badge(visible_flag: bool, text: String = "!") -> void:
	if diplomatic_badge:
		diplomatic_badge.visible = visible_flag
	if diplomatic_badge_label and visible_flag:
		diplomatic_badge_label.text = text

func is_diplomatic_badge_visible() -> bool:
	return diplomatic_badge != null and diplomatic_badge.visible

func _on_diplomatic_folder_pressed() -> void:
	diplomatic_badge_dismissed = true
	set_diplomatic_badge(false)
	set_right_dock_expanded(true)
	right_dock_pinned = true
	if status_ticker_label:
		status_ticker_label.text = "Diplomatic Folder: Bilateral proposals and foreign affairs dossier opened."

func _update_diplomatic_dossiers_ui(state: Dictionary) -> void:
	var prop = null
	if state.has("diplomatic_proposals") and state.get("diplomatic_proposals") is Array and not state.get("diplomatic_proposals").is_empty():
		prop = state.get("diplomatic_proposals")[0]
	elif state.has("incoming_diplomatic_proposals") and state.get("incoming_diplomatic_proposals") is Array and not state.get("incoming_diplomatic_proposals").is_empty():
		prop = state.get("incoming_diplomatic_proposals")[0]
	elif state.has("incoming_trade_offers") and state.get("incoming_trade_offers") is Array and not state.get("incoming_trade_offers").is_empty():
		prop = state.get("incoming_trade_offers")[0]
	elif state.has("diplomatic_proposal") and state.get("diplomatic_proposal") is Dictionary:
		prop = state.get("diplomatic_proposal")
	elif state.has("diplomatic_offer") and not str(state.get("diplomatic_offer", "")).is_empty():
		prop = {
			"partner": str(state.get("diplomatic_partner", "Bilateral Partner")),
			"terms": str(state.get("diplomatic_offer", "")),
			"proposal_id": str(state.get("diplomatic_proposal_id", "prop_01"))
		}

	if prop is Dictionary and not prop.is_empty():
		current_diplomatic_proposal = prop
		if diplomatic_dossier_card:
			diplomatic_dossier_card.visible = true
		if diplomatic_dossier_title:
			diplomatic_dossier_title.visible = true
		if dossier_partner_label:
			dossier_partner_label.text = "Partner: " + str(prop.get("partner", prop.get("partner_name", "Foreign Sovereign")))
		if dossier_terms_label:
			dossier_terms_label.text = "Terms: " + str(prop.get("terms", prop.get("offer_summary", "Bilateral trade agreement proposed.")))
		if dossier_status_label:
			dossier_status_label.text = "Status: Pending Sovereign Response"
		if not diplomatic_badge_dismissed:
			set_diplomatic_badge(true, "!")
	else:
		current_diplomatic_proposal = {}
		if diplomatic_dossier_card:
			diplomatic_dossier_card.visible = false
		if diplomatic_dossier_title:
			diplomatic_dossier_title.visible = false
		set_diplomatic_badge(false)

func _on_accept_dossier_proposal_pressed() -> void:
	var prop_id := str(current_diplomatic_proposal.get("id", current_diplomatic_proposal.get("proposal_id", "prop_default")))
	execute_diplomatic_response(prop_id, "accept", true)

func _on_reject_dossier_proposal_pressed() -> void:
	var prop_id := str(current_diplomatic_proposal.get("id", current_diplomatic_proposal.get("proposal_id", "prop_default")))
	execute_diplomatic_response(prop_id, "reject", true)

func _on_resolve_friction_pressed() -> void:
	var cs_val := float(latest_state.get("civil_service_quality", 0.3))
	var cc_val := float(latest_state.get("corruption_control", 0.3))
	var ic_val := float(latest_state.get("infrastructure_condition", 0.3))

	if cs_val < 0.40:
		open_appointment_modal("Finance")
	elif cc_val < 0.40:
		open_appointment_modal("Interior")
	elif ic_val < 0.40:
		open_appointment_modal("Infrastructure")
	else:
		open_appointment_modal("Finance")

# ------------------------------------------------------------------------------
# CAPITAL WINDOW PROJECT MARKERS & STATUS CARD API
# ------------------------------------------------------------------------------
func show_capital_project_card(project_name: String, is_active: bool) -> void:
	if capital_project_card:
		capital_project_card.visible = true
	if capital_project_title:
		if is_active:
			capital_project_title.text = "🏗️ CAPITAL PROJECT: " + project_name.to_upper()
		else:
			capital_project_title.text = "🏛️ CIVIC LANDMARK: " + project_name.to_upper()
	if capital_project_status_label:
		if is_active:
			capital_project_status_label.text = "Status: Active Capital Construction"
		else:
			capital_project_status_label.text = "Status: Commissioned & Fully Operational"
	if capital_project_eta_label:
		if is_active:
			var proj_str := str(latest_state.get("active_project", ""))
			if proj_str.contains("Finishes:"):
				var parts := proj_str.split("Finishes:")
				capital_project_eta_label.text = "Estimated Completion: Finishes" + parts[1].replace(")", "")
			else:
				capital_project_eta_label.text = "Estimated Completion: Construction underway"
		else:
			capital_project_eta_label.text = "Commission Status: Completed and permanently serving the Republic"
	if capital_project_capacity_label:
		var cap := float(latest_state.get("infrastructure_condition", 0.85)) * 100.0
		if is_active:
			capital_project_capacity_label.text = "Capacity Impact: Current Infrastructure Condition at %0.1f%%" % cap
		else:
			capital_project_capacity_label.text = "Capacity Contribution: Infrastructure Condition secured at %0.1f%%" % cap

func dismiss_capital_project_card() -> void:
	if capital_project_card:
		capital_project_card.visible = false

func is_capital_project_card_visible() -> bool:
	return capital_project_card != null and capital_project_card.visible

func _on_city_scenery_project_marker_clicked(project_name: String, is_active: bool, _marker_id: String) -> void:
	show_capital_project_card(project_name, is_active)

func _on_active_project_marker_pressed() -> void:
	var proj := str(latest_state.get("active_project", "National Highway System"))
	show_capital_project_card(proj, true)

func _on_completed_project_marker_pressed() -> void:
	var comp_str := str(latest_state.get("completed_projects_summary", "Civic Spire & Landmark"))
	var first_comp := comp_str.split(",")[0].strip_edges()
	if first_comp.is_empty() or first_comp == "None":
		first_comp = "National Civic Landmark"
	show_capital_project_card(first_comp, false)

func _on_capital_project_desk_button_pressed() -> void:
	dismiss_capital_project_card()
	navigate_to_section(Section.ECONOMY)

# ------------------------------------------------------------------------------
# PROJECT COMPLETION MOMENT & TOAST API
# ------------------------------------------------------------------------------
func trigger_project_completion(project_name: String, app_change: String = "", stab_change: String = "", cap_change: String = "") -> void:
	guide.tip("done" + project_name, "Project complete", "%s is complete. Open Development to review the next available project." % project_name, btn_nav_development)
	if city_scenery and city_scenery.has_method("highlight_project_completion"):
		city_scenery.highlight_project_completion(project_name, 6.0)
	if completed_project_marker_button:
		completed_project_marker_button.visible = true

	var details := "Project '%s' commissioned into sovereign service for the Republic." % project_name
	if not app_change.is_empty() or not stab_change.is_empty() or not cap_change.is_empty():
		details += "\n• Approval Effect: " + (app_change if not app_change.is_empty() else "Positive")
		details += "\n• Stability Effect: " + (stab_change if not stab_change.is_empty() else "Elevated")
		if not cap_change.is_empty():
			details += "\n• Capacity Effect: " + cap_change

	show_project_completion_toast(project_name, details)

func show_project_completion_toast(project_name: String, details: String = "") -> void:
	if project_completion_toast:
		project_completion_toast.visible = true
	if project_completion_title:
		project_completion_title.text = "🏛️ CIVIC PROJECT COMPLETED: " + project_name.to_upper()
	if project_completion_details_label:
		project_completion_details_label.text = details if not details.is_empty() else "Infrastructure project commissioned into sovereign service."
	if project_toast_timer:
		project_toast_timer.start(6.0)

func dismiss_project_completion_toast() -> void:
	if project_completion_toast:
		project_completion_toast.visible = false
	if project_toast_timer and not project_toast_timer.is_stopped():
		project_toast_timer.stop()

func is_project_completion_toast_visible() -> bool:
	return project_completion_toast != null and project_completion_toast.visible

func _on_project_completion_toast_gui_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT:
		dismiss_project_completion_toast()

# ------------------------------------------------------------------------------
# CRISIS DECREE BUTTON HANDLERS
# ------------------------------------------------------------------------------
func _on_civic_relief_pressed() -> void:
	execute_crisis_response("civic_relief", true)

func _on_austerity_decree_pressed() -> void:
	execute_crisis_response("austerity", true)

# ==============================================================================
# 10. CATALOG VIEW POPULATION & USER ACTIONS
# ==============================================================================
func _on_tab_portraits_pressed() -> void:
	_populate_catalog_category("portraits")

func _on_tab_desks_pressed() -> void:
	_populate_catalog_category("desk_and_chair")

func _on_tab_seating_pressed() -> void:
	_populate_catalog_category("visitor_seating")

func _on_tab_walls_pressed() -> void:
	_populate_catalog_category("wall_and_flooring")

func _on_tab_carpets_pressed() -> void:
	_populate_catalog_category("carpets_and_lighting")

func _on_tab_bookshelves_pressed() -> void:
	_populate_catalog_category("bookshelves_and_decor")

func _on_tab_artwork_pressed() -> void:
	_populate_catalog_category("artwork_and_gifts")

func _update_tab_button_highlights(selected_cat: String) -> void:
	var tabs := {
		"portraits": tab_portraits_button,
		"desk_and_chair": tab_desks_button,
		"visitor_seating": tab_seating_button,
		"wall_and_flooring": tab_walls_button,
		"carpets_and_lighting": tab_carpets_button,
		"bookshelves_and_decor": tab_bookshelves_button,
		"artwork_and_gifts": tab_artwork_button
	}
	for cat_key in tabs.keys():
		var b: Button = tabs[cat_key]
		if b:
			if cat_key == selected_cat:
				b.modulate = Color(1.0, 0.85, 0.3, 1.0)
			else:
				b.modulate = Color(0.85, 0.9, 0.95, 1.0)

func _populate_catalog_category(category_id: String) -> void:
	current_customization_category = category_id
	_update_tab_button_highlights(category_id)

	if catalog_grid == null:
		return

	# Clear previous children
	for child in catalog_grid.get_children():
		child.queue_free()

	if category_id == "portraits":
		_populate_portraits_and_flags()
		return

	var items: Array = ExecutiveOfficeCatalog.get_items_by_category(category_id)
	var owned: Array = active_customization.get("owned_items", [])
	var installed: Dictionary = active_customization.get("installed_items", {})
	var currently_installed: String = installed.get(category_id, "")

	for it in items:
		var card := _create_furniture_card(it, currently_installed, owned)
		catalog_grid.add_child(card)

func _populate_portraits_and_flags() -> void:
	var portraits: Array = ExecutiveOfficeCatalog.get_portraits()
	var selected_p_id: String = str(active_customization.get("selected_portrait_id", "portrait_m1"))

	# Section Header: Selectable Presidential Portraits (5 male, 3 female)
	var p_hdr := Label.new()
	p_hdr.text = "👑 SELECTABLE PRESIDENTIAL PORTRAITS (5 MALE, 3 FEMALE)"
	p_hdr.set("theme_override_colors/font_color", Color(0.92, 0.70, 0.03, 1.0))
	p_hdr.set("theme_override_font_sizes/font_size", 12)
	catalog_grid.add_child(p_hdr)

	for p in portraits:
		var p_card := _create_portrait_card(p, selected_p_id)
		catalog_grid.add_child(p_card)

	# Section Header: National Flags
	var f_sep := HSeparator.new()
	catalog_grid.add_child(f_sep)

	var f_hdr := Label.new()
	f_hdr.text = "🚩 NATIONAL FLAGS & HERALDRY"
	f_hdr.set("theme_override_colors/font_color", Color(0.92, 0.70, 0.03, 1.0))
	f_hdr.set("theme_override_font_sizes/font_size", 12)
	catalog_grid.add_child(f_hdr)

	if not founding_flag.is_empty():
		var national := preload("res://FlagRenderer.gd").header(catalog_grid, catalog_grid.get_child_count())
		national.set_flag_data(founding_flag)
		f_hdr.text = "National flag  /  Established at founding"
		return
	var flags: Array = ExecutiveOfficeCatalog.get_flags()
	var selected_f_id: String = str(active_customization.get("selected_flag_id", "flag_navy_gold"))
	for f in flags:
		var f_card := _create_flag_card(f, selected_f_id)
		catalog_grid.add_child(f_card)

func _create_card_style() -> StyleBoxFlat:
	var style := StyleBoxFlat.new()
	style.bg_color = Color(0.06, 0.08, 0.12, 0.92)
	style.border_width_left = 1
	style.border_width_top = 1
	style.border_width_right = 1
	style.border_width_bottom = 1
	style.border_color = Color(0.25, 0.35, 0.5, 0.7)
	style.set_corner_radius_all(Curves.CARD)
	style.content_margin_left = 12.0
	style.content_margin_top = 8.0
	style.content_margin_right = 12.0
	style.content_margin_bottom = 8.0
	return style

func _create_furniture_card(item: Dictionary, installed_id: String, owned: Array) -> PanelContainer:
	var card := PanelContainer.new()
	card.add_theme_stylebox_override("panel", _create_card_style())

	var hbox := HBoxContainer.new()
	hbox.set("theme_override_constants/separation", 14)
	card.add_child(hbox)

	var sample := TextureRect.new()
	sample.texture = Study.thumbnail(item)
	sample.custom_minimum_size = Vector2(112, 80)
	sample.expand_mode = TextureRect.EXPAND_IGNORE_SIZE
	sample.stretch_mode = TextureRect.STRETCH_KEEP_ASPECT_CENTERED
	sample.mouse_filter = Control.MOUSE_FILTER_IGNORE
	hbox.add_child(sample)

	# Info VBox
	var info_vbox := VBoxContainer.new()
	info_vbox.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info_vbox.set("theme_override_constants/separation", 3)
	hbox.add_child(info_vbox)

	var title_lbl := Label.new()
	title_lbl.text = item.name
	title_lbl.set("theme_override_font_sizes/font_size", 12)
	title_lbl.set("theme_override_colors/font_color", Color(0.95, 0.88, 0.75, 1.0))
	info_vbox.add_child(title_lbl)

	var desc_lbl := Label.new()
	desc_lbl.text = item.description
	desc_lbl.set("theme_override_font_sizes/font_size", 10)
	desc_lbl.set("theme_override_colors/font_color", Color(0.7, 0.75, 0.85, 1.0))
	desc_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	info_vbox.add_child(desc_lbl)

	var meta_lbl := Label.new()
	var price_val: int = int(item.get("price_repu", 0))
	var price_str := "Price: FREE (Default)" if price_val == 0 else ("Price: R " + _format_number_commas(price_val) + " REPU")
	var req_appr: String = item.get("approval_required", "None")
	meta_lbl.text = "%s | Approval: %s | Time: %s" % [price_str, req_appr, item.get("install_time_wat", "Immediate")]
	meta_lbl.set("theme_override_font_sizes/font_size", 10)
	meta_lbl.set("theme_override_colors/font_color", Color(0.85, 0.70, 0.35, 1.0))
	info_vbox.add_child(meta_lbl)

	# Actions VBox
	var act_vbox := VBoxContainer.new()
	act_vbox.alignment = BoxContainer.ALIGNMENT_CENTER
	act_vbox.set("theme_override_constants/separation", 4)
	hbox.add_child(act_vbox)

	var is_installed: bool = (str(item.get("id", "")) == installed_id)
	var is_owned: bool = owned.has(str(item.get("id", ""))) or price_val == 0
	var check: Dictionary = ExecutiveOfficeCatalog.check_item_availability(item, latest_state, owned)

	var preview_btn := Button.new()
	preview_btn.text = "👁 Preview"
	preview_btn.set("theme_override_font_sizes/font_size", 10)
	var item_id_copy: String = str(item.get("id", ""))
	preview_btn.pressed.connect(func(): preview_furniture_item(item_id_copy))
	act_vbox.add_child(preview_btn)

	var main_btn := Button.new()
	main_btn.set("theme_override_font_sizes/font_size", 11)

	if is_installed:
		main_btn.text = "✔ Equipped"
		main_btn.disabled = true
		main_btn.modulate = Color(0.6, 0.9, 0.6, 1.0)
	elif is_owned:
		main_btn.text = "Equip / Install"
		main_btn.pressed.connect(func(): select_and_install_item(item_id_copy))
	elif check.can_purchase:
		main_btn.text = "Acquire (R %s)" % _format_number_commas(price_val)
		main_btn.pressed.connect(func(): prompt_purchase_item(item))
	else:
		main_btn.text = "🔒 Locked"
		main_btn.disabled = true
		main_btn.tooltip_text = check.reason

	act_vbox.add_child(main_btn)
	return card

func _create_portrait_card(p: Dictionary, selected_id: String) -> PanelContainer:
	var card := PanelContainer.new()
	card.add_theme_stylebox_override("panel", _create_card_style())

	var hbox := HBoxContainer.new()
	hbox.set("theme_override_constants/separation", 14)
	card.add_child(hbox)

	var icon_lbl := Label.new()
	icon_lbl.text = str(p.get("icon", "👤"))
	icon_lbl.set("theme_override_font_sizes/font_size", 28)
	hbox.add_child(icon_lbl)

	var info_vbox := VBoxContainer.new()
	info_vbox.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info_vbox.set("theme_override_constants/separation", 2)
	hbox.add_child(info_vbox)

	var p_name: String = str(p.get("name", "President"))
	var p_gender: String = str(p.get("gender", "")).capitalize()
	var p_archetype: String = str(p.get("archetype", ""))
	var p_desc: String = str(p.get("description", ""))
	var p_id: String = str(p.get("id", ""))

	var title_lbl := Label.new()
	title_lbl.text = "Pres. %s (%s) — %s" % [p_name, p_gender, p_archetype]
	title_lbl.set("theme_override_font_sizes/font_size", 12)
	title_lbl.set("theme_override_colors/font_color", Color(0.95, 0.88, 0.75, 1.0))
	info_vbox.add_child(title_lbl)

	var desc_lbl := Label.new()
	desc_lbl.text = p_desc
	desc_lbl.set("theme_override_font_sizes/font_size", 10)
	desc_lbl.set("theme_override_colors/font_color", Color(0.7, 0.75, 0.85, 1.0))
	desc_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	info_vbox.add_child(desc_lbl)

	var act_vbox := VBoxContainer.new()
	act_vbox.alignment = BoxContainer.ALIGNMENT_CENTER
	act_vbox.set("theme_override_constants/separation", 4)
	hbox.add_child(act_vbox)

	var preview_btn := Button.new()
	preview_btn.text = "👁 Preview"
	preview_btn.set("theme_override_font_sizes/font_size", 10)
	var p_id_copy: String = p_id
	preview_btn.pressed.connect(func(): preview_portrait(p_id_copy))
	act_vbox.add_child(preview_btn)

	var select_btn := Button.new()
	select_btn.set("theme_override_font_sizes/font_size", 11)
	if p_id == selected_id:
		select_btn.text = "✔ Selected"
		select_btn.disabled = true
		select_btn.modulate = Color(0.6, 0.9, 0.6, 1.0)
	else:
		select_btn.text = "Select Portrait"
		select_btn.pressed.connect(func(): select_and_install_portrait(p_id_copy))
	act_vbox.add_child(select_btn)

	return card

func _create_flag_card(f: Dictionary, selected_id: String) -> PanelContainer:
	var card := PanelContainer.new()
	card.add_theme_stylebox_override("panel", _create_card_style())

	var hbox := HBoxContainer.new()
	hbox.set("theme_override_constants/separation", 14)
	card.add_child(hbox)

	var swatch := ColorRect.new()
	swatch.custom_minimum_size = Vector2(36, 24)
	swatch.color = f.get("banner_color", Color.WHITE)
	Curves.mask(swatch, Curves.DETAIL)
	hbox.add_child(swatch)

	var info_vbox := VBoxContainer.new()
	info_vbox.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	info_vbox.set("theme_override_constants/separation", 2)
	hbox.add_child(info_vbox)

	var f_name: String = str(f.get("name", "Flag"))
	var f_id: String = str(f.get("id", ""))

	var title_lbl := Label.new()
	title_lbl.text = f_name
	title_lbl.set("theme_override_font_sizes/font_size", 12)
	title_lbl.set("theme_override_colors/font_color", Color(0.95, 0.88, 0.75, 1.0))
	info_vbox.add_child(title_lbl)

	var c_name := str(latest_state.get("country_name", "Republic"))
	var desc_lbl := Label.new()
	desc_lbl.text = "Banners emblazoned with sovereign country identity [%s]." % c_name
	desc_lbl.set("theme_override_font_sizes/font_size", 10)
	desc_lbl.set("theme_override_colors/font_color", Color(0.7, 0.75, 0.85, 1.0))
	info_vbox.add_child(desc_lbl)

	var act_vbox := VBoxContainer.new()
	act_vbox.alignment = BoxContainer.ALIGNMENT_CENTER
	act_vbox.set("theme_override_constants/separation", 4)
	hbox.add_child(act_vbox)

	var preview_btn := Button.new()
	preview_btn.text = "👁 Preview"
	preview_btn.set("theme_override_font_sizes/font_size", 10)
	var f_id_copy: String = f_id
	preview_btn.pressed.connect(func(): preview_flag(f_id_copy))
	act_vbox.add_child(preview_btn)

	var select_btn := Button.new()
	select_btn.set("theme_override_font_sizes/font_size", 11)
	if f_id == selected_id:
		select_btn.text = "✔ Selected"
		select_btn.disabled = true
		select_btn.modulate = Color(0.6, 0.9, 0.6, 1.0)
	else:
		select_btn.text = "Select Flag"
		select_btn.pressed.connect(func(): select_and_install_flag(f_id_copy))
	act_vbox.add_child(select_btn)

	return card

# ==============================================================================
# PHASE 4: DOMESTIC CABINET & MINISTRIES DOCK METHODS
# ==============================================================================

func _clear_cabinet_portfolios_ui() -> void:
	# Finance
	if finance_status_label:
		finance_status_label.text = "Vacant (Unassigned)"
	if finance_minister_label:
		finance_minister_label.text = "Minister: [Vacant]"
	if finance_ratings_label:
		finance_ratings_label.text = "Ratings: --"
	if finance_effect_label:
		finance_effect_label.text = "State Capacity Effect: Civil Service Quality reverts to baseline 30.0%"
	if appoint_finance_button:
		appoint_finance_button.disabled = false
		appoint_finance_button.text = "Appoint Minister"

	# Defense
	if defense_status_label:
		defense_status_label.text = "Vacant (Unassigned)"
	if defense_minister_label:
		defense_minister_label.text = "Minister: [Vacant]"
	if defense_ratings_label:
		defense_ratings_label.text = "Ratings: --"
	if defense_effect_label:
		defense_effect_label.text = "State Capacity Effect: Armed Forces coordination inactive"

	# Foreign Affairs
	if foreign_affairs_status_label:
		foreign_affairs_status_label.text = "Vacant (Unassigned)"
	if foreign_affairs_minister_label:
		foreign_affairs_minister_label.text = "Minister: [Vacant]"
	if foreign_affairs_ratings_label:
		foreign_affairs_ratings_label.text = "Ratings: --"
	if foreign_affairs_effect_label:
		foreign_affairs_effect_label.text = "State Capacity Effect: Sovereign diplomatic missions unassigned"

	# Interior
	if interior_status_label:
		interior_status_label.text = "Vacant (Unassigned)"
	if interior_minister_label:
		interior_minister_label.text = "Minister: [Vacant]"
	if interior_ratings_label:
		interior_ratings_label.text = "Ratings: --"
	if interior_effect_label:
		interior_effect_label.text = "State Capacity Effect: Corruption Control reverts to baseline 30.0%"
	if appoint_interior_button:
		appoint_interior_button.disabled = false
		appoint_interior_button.text = "Appoint Minister"

	# Health
	if health_status_label:
		health_status_label.text = "Vacant (Unassigned)"
	if health_minister_label:
		health_minister_label.text = "Minister: [Vacant]"
	if health_ratings_label:
		health_ratings_label.text = "Ratings: --"
	if health_effect_label:
		health_effect_label.text = "State Capacity Effect: Healthcare infrastructure oversight unassigned"

	# Infrastructure
	if infrastructure_status_label:
		infrastructure_status_label.text = "Vacant (Unassigned)"
	if infrastructure_minister_label:
		infrastructure_minister_label.text = "Minister: [Vacant]"
	if infrastructure_ratings_label:
		infrastructure_ratings_label.text = "Ratings: --"
	if infrastructure_effect_label:
		infrastructure_effect_label.text = "State Capacity Effect: Infrastructure Condition reverts to baseline 30.0%"
	if appoint_infrastructure_button:
		appoint_infrastructure_button.disabled = false
		appoint_infrastructure_button.text = "Appoint Minister"

	if finance_bottleneck_badge:
		finance_bottleneck_badge.visible = false
	if interior_bottleneck_badge:
		interior_bottleneck_badge.visible = false
	if infrastructure_bottleneck_badge:
		infrastructure_bottleneck_badge.visible = false
	if cabinet_friction_panel:
		cabinet_friction_panel.visible = false

func _update_cabinet_portfolios_ui(state: Dictionary) -> void:
	if state.is_empty():
		_clear_cabinet_portfolios_ui()
		return

	# 1. Sync Active Ministerial Appointment Hearing & Lock State
	var is_app_backend: bool = bool(state.get("is_appointment_in_progress", false))
	var app_time: float = float(state.get("active_appointment_time_remaining_seconds", 0.0))
	var app_port: String = str(state.get("active_appointment_portfolio", ""))
	var app_name: String = str(state.get("active_appointment_minister_name", ""))
	var app_timer_fmt: String = str(state.get("appointment_timer_formatted", ""))

	if is_app_backend or app_time > 0.0:
		is_appointment_active = true
		active_appointment_time_remaining = app_time
		active_appointment_portfolio = app_port
		active_appointment_minister_name = app_name
		if appointment_timer_card:
			appointment_timer_card.visible = true
		if appointment_timer_badge:
			if not app_timer_fmt.is_empty():
				appointment_timer_badge.text = "⏱️ " + app_timer_fmt
			else:
				var m := int(active_appointment_time_remaining) / 60
				var s := int(active_appointment_time_remaining) % 60
				appointment_timer_badge.text = "⏱️ %02d:%02d" % [m, s]
		if appointment_progress_bar:
			appointment_progress_bar.value = active_appointment_time_remaining
		if appointment_details_label:
			appointment_details_label.text = "Vetting %s for Ministry of %s (10-minute confirmation hearing)." % [app_name, app_port]
	else:
		is_appointment_active = false
		active_appointment_time_remaining = 0.0
		if appointment_timer_card:
			appointment_timer_card.visible = false

	var portfolios := ["Finance", "Defense", "ForeignAffairs", "Interior", "Health", "Infrastructure"]
	for p in portfolios:
		var p_data := _resolve_portfolio_display_data(p, state)
		_apply_portfolio_card_data(p, p_data)

	# Capacity bottlenecks and ministerial friction checks
	var econ_val := float(state.get("economic_capacity", state.get("civil_service_quality", 0.5)))
	var cs_val := float(state.get("civil_service_quality", 0.5))
	var cc_val := float(state.get("corruption_control", state.get("civil_service_quality", 0.5)))
	var ic_val := float(state.get("infrastructure_condition", 0.5))

	var econ_norm := econ_val / 100.0 if econ_val > 1.0 else econ_val
	var cs_norm := cs_val / 100.0 if cs_val > 1.0 else cs_val
	var cc_norm := cc_val / 100.0 if cc_val > 1.0 else cc_val
	var ic_norm := ic_val / 100.0 if ic_val > 1.0 else ic_val

	if finance_bottleneck_badge:
		finance_bottleneck_badge.visible = (econ_norm < 0.40 or cs_norm < 0.40)
	if interior_bottleneck_badge:
		interior_bottleneck_badge.visible = (cc_norm < 0.40)
	if infrastructure_bottleneck_badge:
		infrastructure_bottleneck_badge.visible = (ic_norm < 0.40)

	if cabinet_friction_panel:
		var friction_obj = state.get("cabinet_friction", state.get("minister_request", null))
		var friction_msg := ""
		if friction_obj is Dictionary:
			friction_msg = str(friction_obj.get("description", friction_obj.get("message", "")))
		elif friction_obj != null:
			friction_msg = str(friction_obj)

		if not friction_msg.is_empty():
			cabinet_friction_panel.visible = true
			if cabinet_friction_label:
				cabinet_friction_label.text = "⚠️ Ministerial Friction: " + friction_msg
			if resolve_friction_button:
				resolve_friction_button.text = "Review Cabinet Order"
		elif cs_norm < 0.40 or econ_norm < 0.40:
			cabinet_friction_panel.visible = true
			if cabinet_friction_label:
				cabinet_friction_label.text = "⚠️ Administrative Bottleneck: Civil Service Quality constrained at %0.0f%%. Treasury efficiency degraded." % (cs_norm * 100.0)
			if resolve_friction_button:
				resolve_friction_button.text = "Commission Finance Minister"
		elif cc_norm < 0.40:
			cabinet_friction_panel.visible = true
			if cabinet_friction_label:
				cabinet_friction_label.text = "⚠️ Regulatory Friction: Corruption Control below threshold at %0.0f%%. Institutional compliance compromised." % (cc_norm * 100.0)
			if resolve_friction_button:
				resolve_friction_button.text = "Commission Interior Minister"
		elif ic_norm < 0.40:
			cabinet_friction_panel.visible = true
			if cabinet_friction_label:
				cabinet_friction_label.text = "⚠️ Infrastructure Deficit: Condition at %0.0f%%. Capital projects delayed." % (ic_norm * 100.0)
			if resolve_friction_button:
				resolve_friction_button.text = "Commission Infrastructure Minister"
		else:
			# Check for ministerial advice friction / disloyalty / integrity warnings
			var advice_list = state.get("ministerial_advice", null)
			var has_friction := false
			var friction_headline := ""
			if advice_list is Array:
				for adv in advice_list:
					if adv is Dictionary:
						var warn_str: String = str(adv.get("warning_notes", ""))
						var is_self: bool = bool(adv.get("is_self_serving", false))
						var loy_val: float = float(adv.get("loyalty_rating", 100.0))
						var is_app: bool = bool(adv.get("is_appointed", false))
						if is_app and (is_self or not warn_str.is_empty() or loy_val < 35.0):
							has_friction = true
							var port_name: String = str(adv.get("portfolio", ""))
							friction_headline = port_name + ": " + (warn_str if not warn_str.is_empty() else "Institutional friction detected")
							break
			if has_friction:
				cabinet_friction_panel.visible = true
				if cabinet_friction_label:
					cabinet_friction_label.text = "⚠️ Cabinet Warning: " + friction_headline
				if resolve_friction_button:
					resolve_friction_button.text = "Review Cabinet Portfolio"
			else:
				cabinet_friction_panel.visible = false

	# Enforce single appointment lock on all cabinet portfolio buttons during active hearing
	var buttons := [
		appoint_finance_button, appoint_defense_button, appoint_foreign_affairs_button,
		appoint_interior_button, appoint_health_button, appoint_infrastructure_button,
		appoint_education_button, appoint_oil_and_gas_button, appoint_resources_button
	]
	if is_appointment_active and active_appointment_time_remaining > 0.0:
		var mins_left := int(active_appointment_time_remaining) / 60
		var secs_left := int(active_appointment_time_remaining) % 60
		var lock_text := "Locked (%02d:%02d)" % [mins_left, secs_left]
		for b in buttons:
			if b:
				b.disabled = true
				b.text = lock_text
	else:
		for b in buttons:
			if b:
				b.disabled = false

func _resolve_portfolio_display_data(portfolio: String, state: Dictionary) -> Dictionary:
	# 1. Check for Phase 2 ministerial_advice
	var advice_list = state.get("ministerial_advice", null)
	var matched_advice: Dictionary = {}
	if advice_list is Array:
		for adv in advice_list:
			if adv is Dictionary and str(adv.get("portfolio", "")).to_lower() == portfolio.to_lower():
				matched_advice = adv
				break

	if not matched_advice.is_empty():
		var is_app: bool = bool(matched_advice.get("is_appointed", false))
		var min_name: String = str(matched_advice.get("minister_name", "Vacant"))
		if min_name == "" or min_name.to_lower() == "vacant" or min_name == "[No State Loaded]":
			is_app = false

		if is_app:
			var comp: float = float(matched_advice.get("competence_rating", 0.0))
			var loy: float = float(matched_advice.get("loyalty_rating", 0.0))
			var integ: float = float(matched_advice.get("integrity_rating", 0.0))
			var headline: String = str(matched_advice.get("headline", ""))
			var risk_lvl: String = str(matched_advice.get("risk_level", "Low"))
			var conf_val: float = float(matched_advice.get("confidence_rating", 0.0))
			var warn_str: String = str(matched_advice.get("warning_notes", ""))
			var action_str: String = str(matched_advice.get("recommended_action", ""))

			var ratings_text := "Ratings: Comp %d%% | Loy %d%% | Int %d%%" % [int(round(comp)), int(round(loy)), int(round(integ))]
			if not warn_str.is_empty():
				ratings_text += " | ⚠️ " + warn_str

			var cap_text := _get_appointed_effect_string(portfolio, state)
			var effect_text := "%s | Advice: %s (Risk: %s, Conf: %0.0f%%) — %s" % [cap_text, headline, risk_lvl, conf_val, action_str]

			return {
				"is_appointed": true,
				"status": "Appointed (Active)",
				"minister_name": min_name,
				"ratings": ratings_text,
				"effect": effect_text
			}
		else:
			var head_vac: String = str(matched_advice.get("headline", "Vacant Portfolio"))
			var det_vac: String = str(matched_advice.get("detailed_advice", "Emergency baseline 30.0%."))
			return {
				"is_appointed": false,
				"status": "Vacant (Unassigned)",
				"minister_name": "Minister: [Vacant]",
				"ratings": "Ratings: -- (Baseline 30%)",
				"effect": "Bottleneck: %s — %s" % [head_vac, det_vac]
			}

	# 2. Check traditional cabinet list
	var cabinet_list = state.get("cabinet", null)
	var found_entry: Dictionary = {}
	if cabinet_list is Array:
		for entry in cabinet_list:
			if entry is Dictionary and str(entry.get("portfolio", "")) == portfolio:
				found_entry = entry
				break

	if not found_entry.is_empty():
		var is_appointed: bool = bool(found_entry.get("is_appointed", false))
		var min_name: String = str(found_entry.get("minister_name", "Vacant"))
		if min_name == "" or min_name.to_lower() == "vacant" or min_name == "[No State Loaded]":
			is_appointed = false

		if is_appointed:
			var comp: float = float(found_entry.get("competence", 0.0))
			var loy: float = float(found_entry.get("loyalty", 0.0))
			var integ: float = float(found_entry.get("integrity", 0.0))
			var metric_name: String = str(found_entry.get("state_capacity_metric", ""))
			var cap_val = found_entry.get("state_capacity_value")
			var effect_text := ""
			if metric_name != "" and cap_val != null:
				effect_text = "State Capacity: %s: %0.1f%%" % [metric_name, float(cap_val) * 100.0]
			else:
				effect_text = _get_appointed_effect_string(portfolio, state)

			return {
				"is_appointed": true,
				"status": "Appointed (Active)",
				"minister_name": min_name,
				"ratings": "Ratings: Comp %d%% | Loy %d%% | Int %d%%" % [int(round(comp * 100.0)), int(round(loy * 100.0)), int(round(integ * 100.0))],
				"effect": effect_text
			}
		else:
			return {
				"is_appointed": false,
				"status": "Vacant (Unassigned)",
				"minister_name": "Minister: [Vacant]",
				"ratings": "Ratings: --",
				"effect": _get_vacant_effect_string(portfolio, state)
			}

	# Fallback to top-level fields
	var top_level_name := ""
	match portfolio:
		"Finance":
			top_level_name = str(state.get("finance_minister", "Vacant"))
		"Interior":
			top_level_name = str(state.get("interior_minister", "Vacant"))
		"Infrastructure":
			top_level_name = str(state.get("infrastructure_minister", "Vacant"))
		"Defense":
			top_level_name = str(state.get("defense_minister", "Vacant"))
		"ForeignAffairs":
			top_level_name = str(state.get("foreign_affairs_minister", "Vacant"))
		"Health":
			top_level_name = str(state.get("health_minister", "Vacant"))

	if top_level_name != "" and top_level_name.to_lower() != "vacant" and top_level_name != "[No State Loaded]":
		var effect_text := _get_appointed_effect_string(portfolio, state)
		return {
			"is_appointed": true,
			"status": "Appointed (Active)",
			"minister_name": top_level_name,
			"ratings": "Ratings: Appointed Minister",
			"effect": effect_text
		}

	return {
		"is_appointed": false,
		"status": "Vacant (Unassigned)",
		"minister_name": "Minister: [Vacant]",
		"ratings": "Ratings: --",
		"effect": _get_vacant_effect_string(portfolio, state)
	}

func _get_vacant_effect_string(portfolio: String, state: Dictionary) -> String:
	match portfolio:
		"Finance":
			var val := float(state.get("civil_service_quality", 0.3)) * 100.0
			return "State Capacity Effect: Civil Service Quality at %0.1f%%" % val
		"Interior":
			var val := float(state.get("corruption_control", 0.3)) * 100.0
			return "State Capacity Effect: Corruption Control at %0.1f%%" % val
		"Infrastructure":
			var val := float(state.get("infrastructure_condition", 0.3)) * 100.0
			return "State Capacity Effect: Infrastructure Condition at %0.1f%%" % val
		"Defense":
			return "State Capacity Effect: Armed Forces coordination inactive"
		"ForeignAffairs":
			return "State Capacity Effect: Sovereign diplomatic missions unassigned"
		"Health":
			return "State Capacity Effect: Healthcare infrastructure oversight unassigned"
		_:
			return "State Capacity Effect: Baseline administration"

func _get_appointed_effect_string(portfolio: String, state: Dictionary) -> String:
	match portfolio:
		"Finance":
			var val := float(state.get("civil_service_quality", 0.9)) * 100.0
			return "State Capacity: Civil Service Quality: %0.1f%%" % val
		"Interior":
			var val := float(state.get("corruption_control", 0.9)) * 100.0
			return "State Capacity: Corruption Control: %0.1f%%" % val
		"Infrastructure":
			var val := float(state.get("infrastructure_condition", 0.9)) * 100.0
			return "State Capacity: Infrastructure Condition: %0.1f%%" % val
		"Defense":
			return "Armed Forces: Military readiness coordination active"
		"ForeignAffairs":
			return "Diplomacy: Sovereign diplomatic missions active"
		"Health":
			return "Public Health: Healthcare delivery active"
		_:
			return "Portfolio administration active"

func _apply_portfolio_card_data(portfolio: String, data: Dictionary) -> void:
	var is_app: bool = data.get("is_appointed", false)
	var status_str: String = data.get("status", "Vacant (Unassigned)")
	var min_name: String = data.get("minister_name", "[Vacant]")
	var ratings_str: String = data.get("ratings", "--")
	var effect_str: String = data.get("effect", "")

	match portfolio:
		"Finance":
			if finance_status_label:
				finance_status_label.text = status_str
			if finance_minister_label:
				finance_minister_label.text = "Minister: " + min_name if not min_name.begins_with("Minister:") else min_name
			if finance_ratings_label:
				finance_ratings_label.text = ratings_str
			if finance_effect_label:
				finance_effect_label.text = effect_str
			if appoint_finance_button:
				appoint_finance_button.text = "Manage Appointment" if is_app else "Appoint Minister"
		"Defense":
			if defense_status_label:
				defense_status_label.text = status_str
			if defense_minister_label:
				defense_minister_label.text = "Minister: " + min_name if not min_name.begins_with("Minister:") else min_name
			if defense_ratings_label:
				defense_ratings_label.text = ratings_str
			if defense_effect_label:
				defense_effect_label.text = effect_str
			if appoint_defense_button:
				appoint_defense_button.text = "Manage Appointment" if is_app else "Appoint Minister"
		"ForeignAffairs":
			if foreign_affairs_status_label:
				foreign_affairs_status_label.text = status_str
			if foreign_affairs_minister_label:
				foreign_affairs_minister_label.text = "Minister: " + min_name if not min_name.begins_with("Minister:") else min_name
			if foreign_affairs_ratings_label:
				foreign_affairs_ratings_label.text = ratings_str
			if foreign_affairs_effect_label:
				foreign_affairs_effect_label.text = effect_str
			if appoint_foreign_affairs_button:
				appoint_foreign_affairs_button.text = "Manage Appointment" if is_app else "Appoint Minister"
		"Interior":
			if interior_status_label:
				interior_status_label.text = status_str
			if interior_minister_label:
				interior_minister_label.text = "Minister: " + min_name if not min_name.begins_with("Minister:") else min_name
			if interior_ratings_label:
				interior_ratings_label.text = ratings_str
			if interior_effect_label:
				interior_effect_label.text = effect_str
			if appoint_interior_button:
				appoint_interior_button.text = "Manage Appointment" if is_app else "Appoint Minister"
		"Health":
			if health_status_label:
				health_status_label.text = status_str
			if health_minister_label:
				health_minister_label.text = "Minister: " + min_name if not min_name.begins_with("Minister:") else min_name
			if health_ratings_label:
				health_ratings_label.text = ratings_str
			if health_effect_label:
				health_effect_label.text = effect_str
			if appoint_health_button:
				appoint_health_button.text = "Manage Appointment" if is_app else "Appoint Minister"
		"Infrastructure":
			if infrastructure_status_label:
				infrastructure_status_label.text = status_str
			if infrastructure_minister_label:
				infrastructure_minister_label.text = "Minister: " + min_name if not min_name.begins_with("Minister:") else min_name
			if infrastructure_ratings_label:
				infrastructure_ratings_label.text = ratings_str
			if infrastructure_effect_label:
				infrastructure_effect_label.text = effect_str
			if appoint_infrastructure_button:
				appoint_infrastructure_button.text = "Manage Appointment" if is_app else "Appoint Minister"

# ==============================================================================
# PHASE 4: CABINET APPOINTMENT MODAL & REQUEST FLOW
# ==============================================================================

func open_appointment_modal(portfolio: String) -> void:
	if is_appointment_active and active_appointment_time_remaining > 0.0:
		var mins := int(active_appointment_time_remaining) / 60
		var secs := int(active_appointment_time_remaining) % 60
		var lock_msg := "Appointment Locked: Confirmation hearing for Ministry of %s is active (%02d:%02d remaining). Only one appointment at a time." % [active_appointment_portfolio, mins, secs]
		if status_ticker_label:
			status_ticker_label.text = lock_msg
		if appointment_status_label:
			appointment_status_label.text = lock_msg
		return

	if not CANDIDATE_DEFINITIONS.has(portfolio):
		if appointment_status_label:
			appointment_status_label.text = "Portfolio '%s' does not currently support candidate commissioning." % portfolio
		return

	current_appointment_portfolio = portfolio
	selected_candidate_type = "technocrat"

	close_all_modals()
	if modal_backdrop:
		modal_backdrop.visible = true
	if cabinet_appointment_modal:
		cabinet_appointment_modal.visible = true

	_update_appointment_modal_content()

func _update_appointment_modal_content() -> void:
	if appointment_portfolio_label:
		appointment_portfolio_label.text = "Portfolio: Ministry of %s" % current_appointment_portfolio

	var p_data := _resolve_portfolio_display_data(current_appointment_portfolio, latest_state)
	var current_name: String = p_data.get("minister_name", "[Vacant]")
	var current_status: String = p_data.get("status", "Vacant (Unassigned)")
	if appointment_current_minister_label:
		appointment_current_minister_label.text = "Current Status: %s | %s" % [current_status, current_name]

	# Update candidate buttons styling / selection
	if candidate_technocrat_button:
		candidate_technocrat_button.text = "▶ Technocrat Candidate" if selected_candidate_type == "technocrat" else "Technocrat Candidate"
	if candidate_loyalist_button:
		candidate_loyalist_button.text = "▶ Loyalist Candidate" if selected_candidate_type == "loyalist" else "Loyalist Candidate"
	if candidate_dismiss_button:
		candidate_dismiss_button.text = "▶ Dismiss / Vacate" if selected_candidate_type == "dismiss" else "Dismiss / Vacate"

	var p_defs: Dictionary = CANDIDATE_DEFINITIONS.get(current_appointment_portfolio, {})
	var c_def: Dictionary = p_defs.get(selected_candidate_type, {})
	var c_name: String = str(c_def.get("name", "Unknown Candidate"))
	var comp: float = float(c_def.get("competence", 0.0))
	var loy: float = float(c_def.get("loyalty", 0.0))
	var integ: float = float(c_def.get("integrity", 0.0))
	var exp: float = float(c_def.get("experience", 0.0))
	var conn: float = float(c_def.get("connections", 0.0))
	var salary: int = int(c_def.get("salary", 0))
	var consequences: String = str(c_def.get("consequences", "No consequences detailed."))

	if candidate_preview_name_label:
		candidate_preview_name_label.text = "Candidate: " + c_name
	if candidate_preview_ratings_label:
		if selected_candidate_type == "dismiss":
			candidate_preview_ratings_label.text = "Ratings: Vacant position (portfolio unstaffed)"
		else:
			candidate_preview_ratings_label.text = "Competence: %d%% | Loyalty: %d%% | Integrity: %d%%\nExperience: %d%% | Political Connections: %d%%" % [
				int(round(comp * 100.0)), int(round(loy * 100.0)), int(round(integ * 100.0)), int(round(exp * 100.0)), int(round(conn * 100.0))
			]
	if candidate_preview_salary_label:
		candidate_preview_salary_label.text = "Monthly Ministerial Salary: R %s" % _format_number_commas(salary)
	if candidate_preview_consequences_label:
		candidate_preview_consequences_label.text = consequences

	if appointment_status_label:
		appointment_status_label.text = "Ready to commission %s candidate for Ministry of %s." % [selected_candidate_type.capitalize(), current_appointment_portfolio]

func _on_appoint_finance_pressed() -> void:
	open_appointment_modal("Finance")

func _on_appoint_interior_pressed() -> void:
	open_appointment_modal("Interior")

func _on_appoint_infrastructure_pressed() -> void:
	open_appointment_modal("Infrastructure")

func _on_candidate_technocrat_pressed() -> void:
	selected_candidate_type = "technocrat"
	_update_appointment_modal_content()

func _on_candidate_loyalist_pressed() -> void:
	selected_candidate_type = "loyalist"
	_update_appointment_modal_content()

func _on_candidate_dismiss_pressed() -> void:
	selected_candidate_type = "dismiss"
	_update_appointment_modal_content()

func _on_confirm_appointment_pressed() -> void:
	var result := execute_cabinet_appointment(current_appointment_portfolio, selected_candidate_type, true)
	if result.get("success", false):
		if appointment_status_label:
			appointment_status_label.text = result.get("message", "Appointment order submitted.")
		close_all_modals()
	else:
		if appointment_status_label:
			appointment_status_label.text = "Error: " + result.get("message", "Failed to submit appointment.")

var cli_processor_override: String = ""
var last_cli_pid: int = -1

func _resolve_request_path() -> String:
	if request_file_override != "":
		return request_file_override
	var base_path: String = current_state_path if not current_state_path.is_empty() else DEFAULT_STATE_FILE
	var dir := base_path.get_base_dir()
	return dir.path_join("presidential_desk_request.json")

func _resolve_result_path() -> String:
	var base_path: String = current_state_path if not current_state_path.is_empty() else DEFAULT_STATE_FILE
	var dir := base_path.get_base_dir()
	return dir.path_join("presidential_desk_result.json")

## Attempts execution of the CLI request processor if DLL or project is present
## Returns Dictionary: { "success": bool, "pid": int, "message": String }
func _try_run_cli_request_processor() -> Dictionary:
	if cli_processor_override == "none" or cli_processor_override == "missing":
		return {
			"success": false,
			"pid": -1,
			"message": "Simulation processor executable not found."
		}

	var candidates: Array[String] = [
		ProjectSettings.globalize_path("res://../../src/Republic.Cli/bin/Debug/net8.0/Republic.Cli.dll"),
		ProjectSettings.globalize_path("res://../../src/Republic.Cli/bin/Release/net8.0/Republic.Cli.dll"),
		"src/Republic.Cli/bin/Debug/net8.0/Republic.Cli.dll",
		"src/Republic.Cli/bin/Release/net8.0/Republic.Cli.dll"
	]
	var cli_dll := ""
	if cli_processor_override != "":
		if FileAccess.file_exists(cli_processor_override):
			cli_dll = cli_processor_override
		else:
			return {
				"success": false,
				"pid": -1,
				"message": "Custom simulation processor not found: " + cli_processor_override
			}
	else:
		for c in candidates:
			var simp := c.simplify_path()
			if FileAccess.file_exists(simp):
				cli_dll = simp
				break
			elif FileAccess.file_exists(c):
				cli_dll = c
				break

	var state_path := current_state_path
	var req_path := _resolve_request_path()

	if not cli_dll.is_empty():
		var norm_dll := cli_dll.simplify_path()
		var norm_state := ProjectSettings.globalize_path(state_path).simplify_path()
		var norm_req := ProjectSettings.globalize_path(req_path).simplify_path()
		if OS.get_name() == "Windows":
			norm_dll = norm_dll.replace("/", "\\")
			norm_state = norm_state.replace("/", "\\")
			norm_req = norm_req.replace("/", "\\")

		var args: PackedStringArray = [norm_dll, "--process-request"]
		if not state_path.is_empty():
			args.append("--state-file=" + norm_state)
		if not req_path.is_empty():
			args.append("--request-file=" + norm_req)
		if Profiles.active().is_empty() and not custom_save_path.is_empty() and study_order.is_empty():
			var norm_save := ProjectSettings.globalize_path(custom_save_path).simplify_path()
			if OS.get_name() == "Windows":
				norm_save = norm_save.replace("/", "\\")
			args.append("--save-file=" + norm_save)
		var pid := OS.create_process("dotnet", args)
		if pid < 0:
			last_cli_pid = -1
			return {
				"success": false,
				"pid": pid,
				"message": "Failed to launch simulation processor process."
			}
		last_cli_pid = pid
		return {
			"success": true,
			"pid": pid,
			"message": "Simulation processor launched successfully."
		}
	else:
		var proj_candidates: Array[String] = [
			ProjectSettings.globalize_path("res://../../src/Republic.Cli/Republic.Cli.csproj"),
			"src/Republic.Cli/Republic.Cli.csproj"
		]
		for proj in proj_candidates:
			if FileAccess.file_exists(proj):
				var args: PackedStringArray = ["run", "--project", proj, "--no-build", "--", "--process-request"]
				if not state_path.is_empty():
					args.append("--state-file=" + ProjectSettings.globalize_path(state_path))
				if not req_path.is_empty():
					args.append("--request-file=" + ProjectSettings.globalize_path(req_path))
				if Profiles.active().is_empty() and not custom_save_path.is_empty() and study_order.is_empty():
					args.append("--save-file=" + ProjectSettings.globalize_path(custom_save_path))
				var pid := OS.create_process("dotnet", args)
				if pid < 0:
					last_cli_pid = -1
					return {
						"success": false,
						"pid": pid,
						"message": "Failed to launch simulation processor project."
					}
				last_cli_pid = pid
				return {
					"success": true,
					"pid": pid,
					"message": "Simulation processor launched via dotnet run."
				}
		last_cli_pid = -1
		return {
			"success": false,
			"pid": -1,
			"message": "Simulation processor executable not found."
		}

## Synchronously executes the CLI request processor and reloads state upon completion
func run_cli_request_processor_sync(timeout_msec: int = 8000) -> Dictionary:
	var pid: int = -1
	if last_cli_pid > 0 and OS.is_process_running(last_cli_pid):
		pid = last_cli_pid
	else:
		var proc := _try_run_cli_request_processor()
		if not proc.get("success", false):
			return proc
		pid = proc.get("pid", -1)
		if pid <= 0:
			return proc

	var start_t := Time.get_ticks_msec()
	while OS.is_process_running(pid):
		OS.delay_msec(25)
		if Time.get_ticks_msec() - start_t > timeout_msec:
			last_cli_pid = -1
			pending_appointment_request_id = ""
			var timeout_msg := "CLI processor timed out after %d ms." % timeout_msec
			if appointment_status_label:
				appointment_status_label.text = "Order Warning: " + timeout_msg
			return {
				"success": false,
				"message": timeout_msg,
				"pid": pid
			}
	last_cli_pid = -1

	var handled := check_for_decision_results()
	if not handled:
		var res_path := _resolve_result_path()
		if FileAccess.file_exists(res_path):
			return {
				"success": false,
				"message": "Decision result arrived, but its request ID did not match the pending appointment.",
				"pid": pid
			}
		else:
			var no_res_msg := "No decision result produced by simulation processor."
			if appointment_status_label:
				appointment_status_label.text = "Order Warning: " + no_res_msg
			return {
				"success": false,
				"message": no_res_msg,
				"pid": pid
			}

	return {
		"success": true,
		"message": "CLI processor completed successfully and matching result applied.",
		"pid": pid
	}

## Checks for and applies structured presidential decision results exported by C# core.
## Only accepts results matching the currently pending request ID.
func check_for_decision_results() -> bool:
	var res_path := _resolve_result_path()
	if not FileAccess.file_exists(res_path):
		return false

	var f := FileAccess.open(res_path, FileAccess.READ)
	if f == null:
		return false
	var text := f.get_as_text()
	f.close()

	var parsed: Variant = JSON.parse_string(text)
	if not (parsed is Dictionary) or parsed.is_empty():
		return false

	var res_dict: Dictionary = parsed
	var res_req_id: String = str(res_dict.get("request_id", res_dict.get("RequestId", "")))
	if not study_order.is_empty() and res_req_id != study_order.request_id:
		return false
	if not study_order.is_empty() and res_req_id == study_order.request_id:
		DirAccess.remove_absolute(ProjectSettings.globalize_path(res_path))
		_complete_study_order(res_dict)
		return true
	if not office_directive_id.is_empty() and res_req_id == office_directive_id:
		office_directive_id = ""
		DirAccess.remove_absolute(ProjectSettings.globalize_path(res_path))
		if not current_state_path.is_empty():
			load_state_from_file(current_state_path)
		if office_directive_action != "play_clock" and journal.shade.visible and journal.page != "Review decision":
			journal.refresh()
		_show_office_directive_feedback(office_directive_action, str(res_dict.get("message", "Directive processed.")))
		return true

	# Enforce request/result ID matching: reject mismatched or stale results
	if not pending_appointment_request_id.is_empty() and res_req_id != pending_appointment_request_id:
		var warn_msg := "[Mismatched Result] Ignored unrelated result for ID: " + res_req_id
		if appointment_status_label:
			appointment_status_label.text = warn_msg
		if status_ticker_label:
			status_ticker_label.text = "Cabinet Warning: " + warn_msg
		# Do NOT reload state, do NOT delete unrelated result file, do NOT clear pending_appointment_request_id
		return false

	var success: bool = bool(res_dict.get("success", false))
	var msg: String = str(res_dict.get("message", ""))
	var result_code: String = str(res_dict.get("result", ""))

	if appointment_status_label:
		if success:
			appointment_status_label.text = "Certified: " + msg
		elif result_code == "Cancelled":
			appointment_status_label.text = "[Cancelled] " + msg
		else:
			appointment_status_label.text = "[Rejected] " + msg

	if status_ticker_label:
		status_ticker_label.text = "Cabinet Result: " + msg

	# Reload the state to show the updated minister and capacities
	load_state_from_file(current_state_path)

	# Clean up processed matching result file and reset pending ID
	pending_appointment_request_id = ""
	DirAccess.remove_absolute(ProjectSettings.globalize_path(res_path))
	return true

func execute_cabinet_appointment(portfolio: String, candidate_type: String, confirmed: bool = true) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit cabinet appointment: No Republic simulation state loaded."
		if appointment_status_label:
			appointment_status_label.text = "Appointment Rejected: " + err_msg
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	# Clear any stale result file for this path before writing new request
	var stale_res_path := _resolve_result_path()
	if FileAccess.file_exists(stale_res_path):
		DirAccess.remove_absolute(ProjectSettings.globalize_path(stale_res_path))

	if is_appointment_active and active_appointment_time_remaining > 0.0 and confirmed and candidate_type != "dismiss":
		var mins := int(active_appointment_time_remaining) / 60
		var secs := int(active_appointment_time_remaining) % 60
		var lock_msg := "Appointment Locked: Confirmation hearing for %s is already in progress (%02d:%02d remaining). Only one appointment at a time." % [active_appointment_portfolio, mins, secs]
		if appointment_status_label:
			appointment_status_label.text = lock_msg
		if status_ticker_label:
			status_ticker_label.text = "Cabinet Order Warning: " + lock_msg
		return { "success": false, "message": lock_msg }

	var req_id := "req_cab_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	pending_appointment_request_id = req_id
	pending_appointment_request_time = Time.get_ticks_msec()

	var request_dict := {
		"request_id": req_id,
		"action": "appoint_minister",
		"portfolio": portfolio,
		"candidate_type": candidate_type,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		pending_appointment_request_id = ""
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	var proc_res := { "success": true, "message": "" }
	if confirmed:
		proc_res = _try_run_cli_request_processor()

	if confirmed and not proc_res.get("success", true):
		pending_appointment_request_id = ""
		var fail_msg: String = "Order written, but simulation processor failed: " + str(proc_res.get("message", "Processor unavailable."))
		if appointment_status_label:
			appointment_status_label.text = fail_msg
		if status_ticker_label:
			status_ticker_label.text = "Cabinet Order Warning: " + fail_msg
		return {
			"success": false,
			"processor_launched": false,
			"message": fail_msg,
			"request_id": req_id,
			"request_path": req_path
		}

	if confirmed and candidate_type != "dismiss":
		is_appointment_active = true
		active_appointment_time_remaining = 600.0
		active_appointment_portfolio = portfolio
		active_appointment_minister_name = portfolio + " Minister Candidate"
		if appointment_timer_card:
			appointment_timer_card.visible = true
		if appointment_timer_badge:
			appointment_timer_badge.text = "⏱️ 10:00"
		if appointment_progress_bar:
			appointment_progress_bar.value = 600.0
		_update_cabinet_portfolios_ui(latest_state)
	elif confirmed and candidate_type == "dismiss":
		if active_appointment_portfolio.to_lower() == portfolio.to_lower():
			is_appointment_active = false
			active_appointment_time_remaining = 0.0
			if appointment_timer_card:
				appointment_timer_card.visible = false
			_update_cabinet_portfolios_ui(latest_state)

	var success_msg := "Executive Appointment Submitted: %s for %s." % [candidate_type.capitalize(), portfolio]
	if appointment_status_label:
		appointment_status_label.text = success_msg
	if status_ticker_label:
		status_ticker_label.text = "Cabinet Order: " + success_msg

	return {
		"success": true,
		"processor_launched": proc_res.get("success", false),
		"message": success_msg,
		"request_id": req_id,
		"request_path": req_path
	}

func execute_diplomatic_response(proposal_id: String, decision: String, confirmed: bool = true) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit diplomatic response: No Republic simulation state loaded."
		if dossier_status_label:
			dossier_status_label.text = "Response Failed: " + err_msg
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	var req_id := "req_dip_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	var request_dict := {
		"request_id": req_id,
		"action": "diplomatic_response",
		"proposal_id": proposal_id,
		"decision": decision,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	var msg := "Diplomatic order submitted: %s proposal '%s'." % [decision.capitalize(), proposal_id]
	if dossier_status_label:
		dossier_status_label.text = "Certified: " + msg
	if status_ticker_label:
		status_ticker_label.text = "Diplomatic Dispatch: " + msg

	return {
		"success": true,
		"message": msg,
		"request_id": req_id,
		"request_path": req_path
	}

func execute_diplomatic_counter_proposal(
	proposal_id: String,
	offered_res: String,
	offered_qty: float,
	requested_res: String,
	requested_qty: float,
	currency_pmt: float,
	notes: String = "",
	confirmed: bool = true
) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit diplomatic counter-proposal: No Republic simulation state loaded."
		if dossier_status_label:
			dossier_status_label.text = "Counter Failed: " + err_msg
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	var req_id := "req_cntr_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	var request_dict := {
		"request_id": req_id,
		"action": "diplomatic_response",
		"proposal_id": proposal_id,
		"decision": "counter",
		"offered_resource": offered_res,
		"offered_quantity": offered_qty,
		"requested_resource": requested_res,
		"requested_quantity": requested_qty,
		"currency_payment": currency_pmt,
		"notes": notes,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	var msg := "Diplomatic counter-proposal submitted for '%s'. Prior approvals invalidated." % proposal_id
	if dossier_status_label:
		dossier_status_label.text = "Certified: " + msg
	if status_ticker_label:
		status_ticker_label.text = "Diplomatic Dispatch: " + msg

	return {
		"success": true,
		"message": msg,
		"request_id": req_id,
		"request_path": req_path
	}

func execute_crisis_response(decree_type: String, confirmed: bool = true) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit crisis response: No Republic simulation state loaded."
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	var req_id := "req_cr_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	var request_dict := {
		"request_id": req_id,
		"action": "crisis_response",
		"decree_type": decree_type,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	var msg := "Crisis decree enacted: %s." % decree_type.capitalize()
	if status_ticker_label:
		status_ticker_label.text = "Presidential Decree: " + msg

	return {
		"success": true,
		"message": msg,
		"request_id": req_id,
		"request_path": req_path
	}

# ==============================================================================
# 7. PHASE 2 ACTIVE OFFICIALS & SECURITY LEADERSHIP HANDLERS
# ==============================================================================
func _update_chief_of_staff_briefing_ui(state: Dictionary) -> void:
	if not briefing_modal:
		return
	var briefing_content := _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox") as VBoxContainer
	if not briefing_content:
		return

	var cos_section := briefing_content.get_node_or_null("ChiefOfStaffSection") as VBoxContainer
	if not cos_section:
		cos_section = VBoxContainer.new()
		cos_section.name = "ChiefOfStaffSection"
		cos_section.add_theme_constant_override("separation", 6)
		briefing_content.add_child(cos_section)
		briefing_content.move_child(cos_section, 0)

	for child in cos_section.get_children():
		child.queue_free()

	var cos_briefing := str(state.get("chief_of_staff_briefing", ""))
	if not cos_briefing.is_empty():
		var header_label := Label.new()
		header_label.text = "🎖️ Chief of Staff Memorandum: " + cos_briefing
		header_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		header_label.add_theme_color_override("font_color", Color(0.95, 0.8, 0.2))
		header_label.add_theme_font_size_override("font_size", 12)
		cos_section.add_child(header_label)

	var recs = state.get("chief_of_staff_recommendations", [])
	if recs is Array and not recs.is_empty():
		var recs_title := Label.new()
		recs_title.text = "Priority Government Recommendations:"
		recs_title.add_theme_font_size_override("font_size", 11)
		recs_title.add_theme_color_override("font_color", Color(0.8, 0.85, 0.9))
		cos_section.add_child(recs_title)

		for rec in recs:
			if not (rec is Dictionary):
				continue
			var r_id: String = str(rec.get("id", ""))
			var r_title: String = str(rec.get("title", "Untitled Recommendation"))
			var r_priority: String = str(rec.get("priority", "Medium"))
			var r_urgent: bool = bool(rec.get("is_urgent", false))
			var r_status: String = str(rec.get("status", "Pending"))
			var r_action: String = str(rec.get("recommended_action", ""))
			var r_summary: String = str(rec.get("summary", ""))
			var r_cost: float = float(rec.get("estimated_cost", 0.0))

			var card := PanelContainer.new()
			var card_vbox := VBoxContainer.new()
			card_vbox.add_theme_constant_override("separation", 3)
			card.add_child(card_vbox)

			var header_hbox := HBoxContainer.new()
			var badge := Label.new()
			var pri_prefix := "[%s]" % r_priority.to_upper()
			if r_urgent:
				pri_prefix = "⚠️ [CRITICAL URGENT]"
			badge.text = pri_prefix
			if r_urgent or r_priority.to_lower() == "critical":
				badge.add_theme_color_override("font_color", Color(1.0, 0.3, 0.3))
			elif r_priority.to_lower() == "high":
				badge.add_theme_color_override("font_color", Color(1.0, 0.65, 0.2))
			else:
				badge.add_theme_color_override("font_color", Color(0.4, 0.8, 0.4))
			badge.add_theme_font_size_override("font_size", 10)
			header_hbox.add_child(badge)

			var title_lbl := Label.new()
			title_lbl.text = r_title
			title_lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			title_lbl.add_theme_font_size_override("font_size", 11)
			header_hbox.add_child(title_lbl)

			var status_lbl := Label.new()
			status_lbl.text = "Status: " + r_status
			status_lbl.add_theme_font_size_override("font_size", 10)
			status_lbl.add_theme_color_override("font_color", Color(0.7, 0.7, 0.7))
			header_hbox.add_child(status_lbl)
			card_vbox.add_child(header_hbox)

			var desc_lbl := Label.new()
			var cost_str := " (Cost: R %s)" % _format_number_commas(r_cost) if r_cost > 0 else " (No Direct Cost)"
			desc_lbl.text = "%s Recommended: %s%s" % [r_summary, r_action, cost_str]
			desc_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
			desc_lbl.add_theme_font_size_override("font_size", 10)
			card_vbox.add_child(desc_lbl)

			if r_status == "Pending":
				var btn_hbox := HBoxContainer.new()
				btn_hbox.alignment = BoxContainer.ALIGNMENT_END

				var accept_btn := Button.new()
				accept_btn.text = "Accept"
				accept_btn.add_theme_font_size_override("font_size", 10)
				accept_btn.pressed.connect(func():
					execute_chief_of_staff_decision(r_id, "accept")
					status_lbl.text = "Status: Accepted"
					accept_btn.disabled = true
				)
				Decision.apply(accept_btn, Decision.Action.APPROVE)
				btn_hbox.add_child(accept_btn)

				var reject_btn := Button.new()
				reject_btn.text = "Reject"
				reject_btn.add_theme_font_size_override("font_size", 10)
				reject_btn.pressed.connect(func():
					execute_chief_of_staff_decision(r_id, "reject")
					status_lbl.text = "Status: Rejected"
					reject_btn.disabled = true
				)
				Decision.apply(reject_btn, Decision.Action.REJECT)
				btn_hbox.add_child(reject_btn)

				var defer_btn := Button.new()
				defer_btn.text = "Defer"
				defer_btn.add_theme_font_size_override("font_size", 10)
				defer_btn.pressed.connect(func():
					execute_chief_of_staff_decision(r_id, "defer")
					status_lbl.text = "Status: Deferred"
					defer_btn.disabled = true
				)
				Decision.apply(defer_btn, Decision.Action.DEFER)
				btn_hbox.add_child(defer_btn)

				card_vbox.add_child(btn_hbox)

			cos_section.add_child(card)

func _update_security_leadership_dossier_ui(state: Dictionary) -> void:
	if not dossier_modal:
		return
	var dossier_vbox := _get_node_safe("InterfaceLayer/DossierModal/DossierVBox") as VBoxContainer
	if not dossier_vbox:
		return

	var sec_summary := str(state.get("security_assessment_summary", ""))
	var dom_idx := float(state.get("domestic_threat_index", 20.0))
	var ext_idx := float(state.get("external_threat_index", 15.0))
	if not sec_summary.is_empty() and dossier_defense_label:
		var defcon := str(state.get("defcon_level", "DEFCON 5 (Peacetime Watch)"))
		var readiness := str(state.get("military_readiness", "85.0% Operational"))
		dossier_defense_label.text = "Defense Readiness: %s | %s\nThreat Index: Domestic %0.1f | External %0.1f\nAssessment: %s" % [defcon, readiness, dom_idx, ext_idx, sec_summary]

	var threats_section := dossier_vbox.get_node_or_null("SecurityThreatsSection") as VBoxContainer
	if not threats_section:
		threats_section = VBoxContainer.new()
		threats_section.name = "SecurityThreatsSection"
		threats_section.add_theme_constant_override("separation", 6)
		var actions_idx := dossier_vbox.get_child_count() - 1
		dossier_vbox.add_child(threats_section)
		if actions_idx >= 0:
			dossier_vbox.move_child(threats_section, actions_idx)

	for child in threats_section.get_children():
		child.queue_free()

	var threats = state.get("security_threats", [])
	if threats is Array and not threats.is_empty():
		var threats_title := Label.new()
		threats_title.text = "Active Security Threats & Operational Directives:"
		threats_title.add_theme_font_size_override("font_size", 11)
		threats_title.add_theme_color_override("font_color", Color(0.9, 0.7, 0.2))
		threats_section.add_child(threats_title)

		for threat in threats:
			if not (threat is Dictionary):
				continue
			var t_id: String = str(threat.get("threat_id", ""))
			var t_title: String = str(threat.get("title", "Unknown Threat"))
			var t_cat: String = str(threat.get("category", "General"))
			var t_agency: String = str(threat.get("source_agency", "Security Council"))
			var t_conf: String = str(threat.get("confidence", "UnverifiedRumor"))
			var t_sev: String = str(threat.get("severity", "Moderate"))
			var t_status: String = str(threat.get("status", "Active"))
			var t_details: String = str(threat.get("details", ""))
			var t_rec: String = str(threat.get("recommended_response", ""))

			var card := PanelContainer.new()
			var card_vbox := VBoxContainer.new()
			card_vbox.add_theme_constant_override("separation", 2)
			card.add_child(card_vbox)

			var header_hbox := HBoxContainer.new()

			var conf_badge := Label.new()
			var conf_text := ""
			match t_conf:
				"Confirmed":
					conf_text = "[CONFIRMED]"
					conf_badge.add_theme_color_override("font_color", Color(1.0, 0.2, 0.2))
				"HighProbability":
					conf_text = "[PROBABLE]"
					conf_badge.add_theme_color_override("font_color", Color(1.0, 0.6, 0.2))
				"InterceptedSignal":
					conf_text = "[SIGNAL]"
					conf_badge.add_theme_color_override("font_color", Color(0.3, 0.7, 1.0))
				_:
					conf_text = "[UNVERIFIED]"
					conf_badge.add_theme_color_override("font_color", Color(0.7, 0.7, 0.7))
			conf_badge.text = conf_text
			conf_badge.add_theme_font_size_override("font_size", 10)
			header_hbox.add_child(conf_badge)

			var title_lbl := Label.new()
			title_lbl.text = "%s (%s)" % [t_title, t_agency]
			title_lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			title_lbl.add_theme_font_size_override("font_size", 11)
			header_hbox.add_child(title_lbl)

			var sev_lbl := Label.new()
			sev_lbl.text = "Severity: " + t_sev
			sev_lbl.add_theme_font_size_override("font_size", 10)
			header_hbox.add_child(sev_lbl)
			card_vbox.add_child(header_hbox)

			var det_lbl := Label.new()
			det_lbl.text = "%s Recommended: %s" % [t_details, t_rec]
			det_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
			det_lbl.add_theme_font_size_override("font_size", 10)
			card_vbox.add_child(det_lbl)

			var btn_hbox := HBoxContainer.new()
			btn_hbox.alignment = BoxContainer.ALIGNMENT_END

			var mob_btn := Button.new()
			mob_btn.text = "Mobilize Defense"
			mob_btn.add_theme_font_size_override("font_size", 10)
			mob_btn.pressed.connect(func():
				execute_security_directive(t_id, "mobilize")
				mob_btn.disabled = true
			)
			btn_hbox.add_child(mob_btn)

			var sweep_btn := Button.new()
			sweep_btn.text = "Sweep Operations"
			sweep_btn.add_theme_font_size_override("font_size", 10)
			sweep_btn.pressed.connect(func():
				execute_security_directive(t_id, "sweep")
				sweep_btn.disabled = true
			)
			btn_hbox.add_child(sweep_btn)

			var deesc_btn := Button.new()
			deesc_btn.text = "De-escalate"
			deesc_btn.add_theme_font_size_override("font_size", 10)
			deesc_btn.pressed.connect(func():
				execute_security_directive(t_id, "deescalate")
				deesc_btn.disabled = true
			)
			btn_hbox.add_child(deesc_btn)

			card_vbox.add_child(btn_hbox)
			threats_section.add_child(card)

func execute_chief_of_staff_decision(recommendation_id: String, decision: String, confirmed: bool = true) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit Chief of Staff decision: No Republic simulation state loaded."
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	var req_id := "req_cos_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	var request_dict := {
		"request_id": req_id,
		"action": "cos_recommendation",
		"recommendation_id": recommendation_id,
		"decision": decision,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	var msg := "Chief of Staff order submitted: %s recommendation '%s'." % [decision.capitalize(), recommendation_id]
	if status_ticker_label:
		status_ticker_label.text = "Executive Order: " + msg

	return {
		"success": true,
		"message": msg,
		"request_id": req_id,
		"request_path": req_path
	}

func execute_security_directive(threat_id: String, directive: String, confirmed: bool = true) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit security directive: No Republic simulation state loaded."
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	var req_id := "req_sec_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	var request_dict := {
		"request_id": req_id,
		"action": "security_directive",
		"threat_id": threat_id,
		"directive": directive,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	var msg := "National security directive issued: %s on threat '%s'." % [directive.capitalize(), threat_id]
	if status_ticker_label:
		status_ticker_label.text = "National Command: " + msg

	return {
		"success": true,
		"message": msg,
		"request_id": req_id,
		"request_path": req_path
	}

# ==============================================================================
# 8. PHASE 3 MEDIA INFLUENCE & PRIVATE-SECTOR INVESTMENT HANDLERS
# ==============================================================================
func _update_media_environment_briefing_ui(state: Dictionary) -> void:
	if not briefing_modal:
		return
	var briefing_content := _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox") as VBoxContainer
	if not briefing_content:
		return

	var media_section := briefing_content.get_node_or_null("MediaEnvironmentSection") as VBoxContainer
	if not media_section:
		media_section = VBoxContainer.new()
		media_section.name = "MediaEnvironmentSection"
		media_section.add_theme_constant_override("separation", 6)
		briefing_content.add_child(media_section)

	for child in media_section.get_children():
		child.queue_free()

	var media_summary := str(state.get("media_summary", "Media Environment: Free press operating."))
	var header_label := Label.new()
	header_label.text = "📰 National Press & Media Wire: " + media_summary
	header_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	header_label.add_theme_color_override("font_color", Color(0.3, 0.8, 0.95))
	header_label.add_theme_font_size_override("font_size", 12)
	media_section.add_child(header_label)

	var reports = state.get("media_reports", [])
	if reports is Array and not reports.is_empty():
		var reports_title := Label.new()
		reports_title.text = "Recent Journalistic Dispatches & Public Coverage:"
		reports_title.add_theme_font_size_override("font_size", 11)
		reports_title.add_theme_color_override("font_color", Color(0.8, 0.85, 0.9))
		media_section.add_child(reports_title)

		for rep in reports:
			if not (rep is Dictionary):
				continue
			var rep_id: String = str(rep.get("id", ""))
			var outlet_name: String = str(rep.get("outlet_name", "Press"))
			var leaning: String = str(rep.get("leaning", "StateAligned"))
			var headline: String = str(rep.get("headline", "Untitled Report"))
			var summary: String = str(rep.get("article_summary", rep.get("body", "")))
			var sentiment: String = str(rep.get("sentiment", "Neutral"))
			var event_source: String = str(rep.get("event_source", "General"))
			var credibility: float = float(rep.get("outlet_credibility", rep.get("credibility", 0.7)))
			var reach: float = float(rep.get("outlet_reach", rep.get("reach", 50000.0)))
			var resp_status: String = str(rep.get("response_status", "Unanswered"))
			var is_suppressed: bool = bool(rep.get("is_suppressed", false))
			var is_leak: bool = bool(rep.get("is_underground_leak", rep.get("is_leaked", false)))

			var card := PanelContainer.new()
			var card_vbox := VBoxContainer.new()
			card_vbox.add_theme_constant_override("separation", 3)
			card.add_child(card_vbox)

			var header_hbox := HBoxContainer.new()
			var outlet_badge := Label.new()
			var leak_tag := " [UNDERGROUND SAMIZDAT]" if is_leak else ""
			outlet_badge.text = "[%s | %s | Reach: %0.0f%% | Cred: %0.0f%%%s]" % [outlet_name, leaning, reach, credibility, leak_tag]
			if is_leak:
				outlet_badge.add_theme_color_override("font_color", Color(1.0, 0.25, 0.25))
			elif sentiment.to_lower() == "critical" or sentiment.to_lower() == "sensationalized":
				outlet_badge.add_theme_color_override("font_color", Color(1.0, 0.65, 0.2))
			elif sentiment.to_lower() == "positive":
				outlet_badge.add_theme_color_override("font_color", Color(0.4, 0.9, 0.4))
			else:
				outlet_badge.add_theme_color_override("font_color", Color(0.7, 0.8, 0.9))
			outlet_badge.add_theme_font_size_override("font_size", 10)
			header_hbox.add_child(outlet_badge)
			card_vbox.add_child(header_hbox)

			var headline_lbl := Label.new()
			headline_lbl.text = "Headline: " + headline
			headline_lbl.add_theme_font_size_override("font_size", 11)
			card_vbox.add_child(headline_lbl)

			var body_lbl := Label.new()
			body_lbl.text = "%s (Trigger: %s)" % [summary, event_source]
			body_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
			body_lbl.add_theme_font_size_override("font_size", 10)
			card_vbox.add_child(body_lbl)

			var status_hbox := HBoxContainer.new()
			var status_lbl := Label.new()
			status_lbl.text = "Status: " + resp_status
			status_lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			status_lbl.add_theme_font_size_override("font_size", 10)
			status_lbl.add_theme_color_override("font_color", Color(0.7, 0.7, 0.7))
			status_hbox.add_child(status_lbl)
			card_vbox.add_child(status_hbox)

			if resp_status == "Unanswered" and not is_suppressed:
				var btn_hbox := HBoxContainer.new()
				btn_hbox.alignment = BoxContainer.ALIGNMENT_END

				var statement_btn := Button.new()
				statement_btn.text = "Statement (R 10,000)"
				statement_btn.add_theme_font_size_override("font_size", 10)
				statement_btn.pressed.connect(func():
					execute_media_response(rep_id, "statement")
					status_lbl.text = "Status: StatementIssued"
					statement_btn.disabled = true
				)
				btn_hbox.add_child(statement_btn)

				var bribe_btn := Button.new()
				bribe_btn.text = "Hush Money (R 150,000)"
				bribe_btn.add_theme_font_size_override("font_size", 10)
				bribe_btn.pressed.connect(func():
					execute_media_response(rep_id, "hush_money")
					status_lbl.text = "Status: HushMoneyAttempted"
					bribe_btn.disabled = true
				)
				btn_hbox.add_child(bribe_btn)

				var censor_btn := Button.new()
				censor_btn.text = "Gag Order / Censor"
				censor_btn.add_theme_font_size_override("font_size", 10)
				censor_btn.pressed.connect(func():
					execute_media_response(rep_id, "censorship")
					status_lbl.text = "Status: Censored"
					censor_btn.disabled = true
				)
				btn_hbox.add_child(censor_btn)

				card_vbox.add_child(btn_hbox)

			media_section.add_child(card)

func get_pending_media_decisions() -> Array:
	var list: Array = []
	if latest_state.has("pending_media_decisions") and latest_state["pending_media_decisions"] is Array:
		for item in latest_state["pending_media_decisions"]:
			if item is Dictionary and not bool(item.get("is_suppressed", false)) and str(item.get("response_status", "Unanswered")) == "Unanswered":
				list.append(item)
	elif latest_state.has("media_reports") and latest_state["media_reports"] is Array:
		for item in latest_state["media_reports"]:
			if item is Dictionary and bool(item.get("requires_decision", false)) and not bool(item.get("is_suppressed", false)) and str(item.get("response_status", "Unanswered")) == "Unanswered":
				list.append(item)
	return list

func _on_media_auto_publish_timeout() -> void:
	var pending := get_pending_media_decisions()
	if not pending.is_empty():
		var oldest: Dictionary = pending[0]
		var s_id := str(oldest.get("id", ""))
		if not s_id.is_empty():
			execute_media_response(s_id, "ignore")
			_on_story_action_completed("Pending story auto-published after being ignored.")
			_update_media_desk_modal(latest_state)

func _on_story_action_completed(feedback_msg: String) -> void:
	if media_desk_feedback_label:
		media_desk_feedback_label.visible = true
		media_desk_feedback_label.text = "Executive Action: " + feedback_msg
	if status_ticker_label:
		status_ticker_label.text = "Media Desk: " + feedback_msg
	var cc_val := float(latest_state.get("corruption_control", 0.3)) * 100.0
	if media_desk_corruption_label:
		media_desk_corruption_label.text = "State Integrity: Corruption Control: %0.0f%% (%s)" % [
			cc_val,
			"Low Risk" if cc_val >= 60.0 else ("Moderate Concern" if cc_val >= 30.0 else "Critical Corruption Alert")
		]
	if corruption_control_label:
		corruption_control_label.text = "Corruption Control: %0.0f%%" % cc_val

func _mark_media_report_handled(report_id: String, response_type: String) -> void:
	var norm_type := response_type.to_lower()
	var new_status := "StatementIssued"
	var is_suppressed := false
	if norm_type in ["hush", "buy_and_kill", "hush_money"]:
		new_status = "HushMoneyAccepted"
		is_suppressed = true
	elif norm_type in ["censorship", "censor"]:
		new_status = "Censored"
		is_suppressed = true

	var reports = latest_state.get("media_reports", [])
	if reports is Array:
		for r in reports:
			if r is Dictionary and str(r.get("id", "")) == report_id:
				r["response_status"] = new_status
				r["requires_decision"] = false
				r["is_suppressed"] = is_suppressed

	if latest_state.has("pending_media_decisions") and latest_state["pending_media_decisions"] is Array:
		var filtered: Array = []
		for item in latest_state["pending_media_decisions"]:
			if item is Dictionary and str(item.get("id", "")) != report_id:
				filtered.append(item)
		latest_state["pending_media_decisions"] = filtered

	_update_press_secretary(latest_state)

func _update_media_desk_modal(state: Dictionary) -> void:
	if not media_desk_modal:
		return

	var cc_val := float(state.get("corruption_control", 0.3)) * 100.0
	if media_desk_corruption_label:
		media_desk_corruption_label.text = "State Integrity: Corruption Control: %0.0f%% (%s)" % [
			cc_val,
			"Low Risk" if cc_val >= 60.0 else ("Moderate Concern" if cc_val >= 30.0 else "Critical Corruption Alert")
		]

	if not pending_stories_vbox:
		return

	for child in pending_stories_vbox.get_children():
		if child != empty_pending_stories_label:
			pending_stories_vbox.remove_child(child)
			child.queue_free()

	var pending_stories: Array = []
	if state.has("pending_media_decisions") and state["pending_media_decisions"] is Array:
		pending_stories = state["pending_media_decisions"]
	else:
		var reports = state.get("media_reports", [])
		if reports is Array:
			for r in reports:
				if r is Dictionary and bool(r.get("requires_decision", false)) and not bool(r.get("is_suppressed", false)) and str(r.get("response_status", "Unanswered")) == "Unanswered":
					pending_stories.append(r)

	if empty_pending_stories_label:
		empty_pending_stories_label.visible = pending_stories.is_empty()

	for story in pending_stories:
		if not (story is Dictionary):
			continue
		var story_id := str(story.get("id", ""))
		var headline := str(story.get("headline", "Untitled Sensitive Story"))
		var summary := str(story.get("article_summary", story.get("body", "No summary details provided.")))
		var outlet_name := str(story.get("outlet_name", "National Press"))
		var leaning := str(story.get("leaning", "Independent"))
		var sentiment := str(story.get("sentiment", "Critical"))
		var predicted_effect := str(story.get("predicted_effect", ""))
		if predicted_effect.is_empty():
			var app_imp := float(story.get("public_approval_impact", -3.0))
			var stab_imp := float(story.get("stability_impact", -2.0))
			predicted_effect = "Public Approval: %0.1f%%, Stability: %0.1f%% if published" % [app_imp, stab_imp]

		var card := PanelContainer.new()
		card.name = "MediaDeskCard_" + story_id
		card.add_theme_stylebox_override("panel", get_theme_stylebox("panel", "PanelContainer"))

		var card_vbox := VBoxContainer.new()
		card_vbox.add_theme_constant_override("separation", 4)
		card.add_child(card_vbox)

		# 1. Header with Source, Leaning, Tone
		var header_hbox := HBoxContainer.new()
		var source_lbl := Label.new()
		source_lbl.text = "📰 %s [%s]" % [outlet_name, leaning]
		source_lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		source_lbl.add_theme_font_size_override("font_size", 11)
		source_lbl.add_theme_color_override("font_color", Color(0.92, 0.82, 0.4))
		header_hbox.add_child(source_lbl)

		var tone_lbl := Label.new()
		tone_lbl.text = "[Tone: %s | High Impact]" % sentiment
		tone_lbl.add_theme_font_size_override("font_size", 10)
		tone_lbl.add_theme_color_override("font_color", Color(1.0, 0.5, 0.3) if sentiment.to_lower() == "critical" else Color(0.5, 0.8, 1.0))
		header_hbox.add_child(tone_lbl)
		card_vbox.add_child(header_hbox)

		# 2. Headline
		var hl_lbl := Label.new()
		hl_lbl.text = headline
		hl_lbl.add_theme_font_size_override("font_size", 12)
		hl_lbl.add_theme_color_override("font_color", Color.WHITE)
		card_vbox.add_child(hl_lbl)

		# 3. Summary
		var sum_lbl := Label.new()
		sum_lbl.text = summary
		sum_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		sum_lbl.add_theme_font_size_override("font_size", 10)
		sum_lbl.add_theme_color_override("font_color", Color(0.8, 0.85, 0.9))
		card_vbox.add_child(sum_lbl)

		# 4. Predicted Effect
		var effect_panel := PanelContainer.new()
		var effect_lbl := Label.new()
		effect_lbl.text = "📊 Predicted Impact: " + predicted_effect
		effect_lbl.add_theme_font_size_override("font_size", 10)
		effect_lbl.add_theme_color_override("font_color", Color(0.4, 0.85, 0.95))
		effect_panel.add_child(effect_lbl)
		card_vbox.add_child(effect_panel)

		# 5. Consequence Warning
		var warn_lbl := Label.new()
		warn_lbl.text = "⚠️ Executive Options: Approve allows the story to publish. Hush suppresses it from press, but raises Corruption."
		warn_lbl.add_theme_font_size_override("font_size", 9)
		warn_lbl.add_theme_color_override("font_color", Color(0.9, 0.7, 0.4))
		card_vbox.add_child(warn_lbl)

		# 6. Status and Result Feedback Label
		var card_status_lbl := Label.new()
		card_status_lbl.name = "CardStatusLabel"
		card_status_lbl.visible = false
		card_status_lbl.add_theme_font_size_override("font_size", 10)
		card_vbox.add_child(card_status_lbl)

		# 7. Action Buttons
		var act_hbox := HBoxContainer.new()
		act_hbox.alignment = BoxContainer.ALIGNMENT_END
		act_hbox.add_theme_constant_override("separation", 8)

		var approve_btn := Button.new()
		approve_btn.name = "ApproveStoryButton"
		approve_btn.text = "✅ Approve / Let It Run"
		approve_btn.add_theme_font_size_override("font_size", 10)
		approve_btn.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5))
		Decision.apply(approve_btn, Decision.Action.APPROVE)
		act_hbox.add_child(approve_btn)

		var hush_btn := Button.new()
		hush_btn.name = "HushStoryButton"
		hush_btn.text = "🤫 Hush / Buy & Kill"
		hush_btn.add_theme_font_size_override("font_size", 10)
		hush_btn.add_theme_color_override("font_color", Color(0.95, 0.45, 0.4))
		Decision.apply(hush_btn, Decision.Action.REJECT)
		act_hbox.add_child(hush_btn)

		var ignore_btn := Button.new()
		ignore_btn.name = "IgnoreStoryButton"
		ignore_btn.text = "⏭️ Ignore (Auto-Publish)"
		ignore_btn.add_theme_font_size_override("font_size", 10)
		Decision.apply(ignore_btn, Decision.Action.DEFER)
		act_hbox.add_child(ignore_btn)

		card_vbox.add_child(act_hbox)

		approve_btn.pressed.connect(func():
			approve_btn.disabled = true
			hush_btn.disabled = true
			ignore_btn.disabled = true
			card_status_lbl.visible = true
			card_status_lbl.text = "Status: Approved. Published to national press."
			card_status_lbl.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5))
			execute_media_response(story_id, "approve")
			_on_story_action_completed("Approved and published to national press.")
		)

		hush_btn.pressed.connect(func():
			approve_btn.disabled = true
			hush_btn.disabled = true
			ignore_btn.disabled = true
			card_status_lbl.visible = true
			card_status_lbl.text = "Status: Suppressed. Story killed, Corruption increased."
			card_status_lbl.add_theme_color_override("font_color", Color(0.95, 0.45, 0.4))
			execute_media_response(story_id, "hush")
			_on_story_action_completed("Suppressed. Press silenced, Corruption increased.")
		)

		ignore_btn.pressed.connect(func():
			approve_btn.disabled = true
			hush_btn.disabled = true
			ignore_btn.disabled = true
			card_status_lbl.visible = true
			card_status_lbl.text = "Status: Ignored. Auto-published by press wire."
			card_status_lbl.add_theme_color_override("font_color", Color(0.7, 0.75, 0.85))
			execute_media_response(story_id, "ignore")
			_on_story_action_completed("Ignored. Auto-published by press wire.")
		)

		pending_stories_vbox.add_child(card)

func _update_private_sector_investment_briefing_ui(state: Dictionary) -> void:
	if not briefing_modal:
		return
	var briefing_content := _get_node_safe("InterfaceLayer/BriefingModal/BriefingVBox/BriefingScroll/BriefingContentVBox") as VBoxContainer
	if not briefing_content:
		return

	var invest_section := briefing_content.get_node_or_null("PrivateInvestmentSection") as VBoxContainer
	if not invest_section:
		invest_section = VBoxContainer.new()
		invest_section.name = "PrivateInvestmentSection"
		invest_section.add_theme_constant_override("separation", 6)
		briefing_content.add_child(invest_section)

	for child in invest_section.get_children():
		child.queue_free()

	var invest_summary := str(state.get("investment_summary", "Private Sector: Corporate investment channels open."))
	var header_label := Label.new()
	header_label.text = "💼 Private Sector Inbound Proposals: " + invest_summary
	header_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	header_label.add_theme_color_override("font_color", Color(0.4, 0.9, 0.5))
	header_label.add_theme_font_size_override("font_size", 12)
	invest_section.add_child(header_label)

	var proposals = state.get("investment_proposals", [])
	if proposals is Array and not proposals.is_empty():
		for prop in proposals:
			if not (prop is Dictionary):
				continue
			var prop_id: String = str(prop.get("id", ""))
			var investor_name: String = str(prop.get("investor_name", "Corporate Investor"))
			var title: String = str(prop.get("title", "Industrial Venture"))
			var sector: String = str(prop.get("sector", "Manufacturing"))
			var location: String = str(prop.get("location", "Capital Region"))
			var inv_contribution: float = float(prop.get("investor_contribution", prop.get("proposed_investment", 0.0)))
			var gov_funding: float = float(prop.get("requested_government_funding", prop.get("government_funding_requested", 0.0)))
			var tax_concession: float = float(prop.get("requested_tax_concession", prop.get("tax_concession_requested", 0.0)))
			var construction_days: int = int(prop.get("estimated_construction_days", prop.get("construction_days", 5)))
			var jobs_created: int = int(prop.get("projected_jobs_created", prop.get("projected_jobs", 500)))
			var gdp_boost: float = float(prop.get("projected_gdp_boost", 0.0))
			var annual_tax: float = float(prop.get("projected_annual_tax_revenue", prop.get("projected_annual_tax_yield", 0.0)))
			var risks: String = str(prop.get("risks_and_conditions", prop.get("conditions_and_risks", "")))
			var p_status: String = str(prop.get("status", "Pending"))

			var card := PanelContainer.new()
			var card_vbox := VBoxContainer.new()
			card_vbox.add_theme_constant_override("separation", 3)
			card.add_child(card_vbox)

			var header_hbox := HBoxContainer.new()
			var sector_badge := Label.new()
			sector_badge.text = "[%s | %s | %s]" % [investor_name, sector, location]
			sector_badge.add_theme_color_override("font_color", Color(0.9, 0.8, 0.3))
			sector_badge.add_theme_font_size_override("font_size", 10)
			header_hbox.add_child(sector_badge)

			var title_lbl := Label.new()
			title_lbl.text = title
			title_lbl.size_flags_horizontal = Control.SIZE_EXPAND_FILL
			title_lbl.add_theme_font_size_override("font_size", 11)
			header_hbox.add_child(title_lbl)

			var status_lbl := Label.new()
			status_lbl.text = "Status: " + p_status
			status_lbl.add_theme_font_size_override("font_size", 10)
			status_lbl.add_theme_color_override("font_color", Color(0.7, 0.7, 0.7))
			header_hbox.add_child(status_lbl)
			card_vbox.add_child(header_hbox)

			var finance_lbl := Label.new()
			finance_lbl.text = "Private Capital: R %s | Requested Public Co-Funding: R %s (Tax Relief: %0.1f%%)" % [
				_format_number_commas(inv_contribution), _format_number_commas(gov_funding), tax_concession
			]
			finance_lbl.add_theme_font_size_override("font_size", 10)
			card_vbox.add_child(finance_lbl)

			var impact_lbl := Label.new()
			impact_lbl.text = "Expected Return: +%d Full-Time Jobs | +R %s GDP Output | +R %s/yr Tax Revenue | Construction: %d Days" % [
				jobs_created, _format_number_commas(gdp_boost), _format_number_commas(annual_tax), construction_days
			]
			impact_lbl.add_theme_font_size_override("font_size", 10)
			card_vbox.add_child(impact_lbl)

			if not risks.is_empty():
				var risks_lbl := Label.new()
				risks_lbl.text = "Conditions & Risk: " + risks
				risks_lbl.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
				risks_lbl.add_theme_font_size_override("font_size", 9)
				risks_lbl.add_theme_color_override("font_color", Color(0.85, 0.7, 0.7))
				card_vbox.add_child(risks_lbl)

			if p_status == "Pending" or p_status == "Negotiated":
				var btn_hbox := HBoxContainer.new()
				btn_hbox.alignment = BoxContainer.ALIGNMENT_END

				var accept_btn := Button.new()
				accept_btn.text = "Authorize Co-Funding (R %s)" % _format_number_commas(gov_funding)
				accept_btn.add_theme_font_size_override("font_size", 10)
				accept_btn.pressed.connect(func():
					execute_investment_decision(prop_id, "accept")
					status_lbl.text = "Status: Accepted"
					accept_btn.disabled = true
				)
				Decision.apply(accept_btn, Decision.Action.APPROVE)
				btn_hbox.add_child(accept_btn)

				if p_status == "Pending":
					var negotiate_btn := Button.new()
					negotiate_btn.text = "Renegotiate Terms (-25% State Share)"
					negotiate_btn.add_theme_font_size_override("font_size", 10)
					negotiate_btn.pressed.connect(func():
						execute_investment_decision(prop_id, "negotiate")
						status_lbl.text = "Status: Negotiated"
						negotiate_btn.disabled = true
					)
					Decision.apply(negotiate_btn, Decision.Action.REVIEW)
					btn_hbox.add_child(negotiate_btn)

				var reject_btn := Button.new()
				reject_btn.text = "Decline Proposal"
				reject_btn.add_theme_font_size_override("font_size", 10)
				reject_btn.pressed.connect(func():
					execute_investment_decision(prop_id, "reject")
					status_lbl.text = "Status: Rejected"
					reject_btn.disabled = true
				)
				Decision.apply(reject_btn, Decision.Action.REJECT)
				btn_hbox.add_child(reject_btn)

				card_vbox.add_child(btn_hbox)

			invest_section.add_child(card)

func execute_media_response(report_id: String, response_type: String, confirmed: bool = true) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit media response: No Republic simulation state loaded."
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	var req_id := "req_media_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	var request_dict := {
		"request_id": req_id,
		"action": "media_response",
		"report_id": report_id,
		"response_type": response_type,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	_try_run_cli_request_processor()

	var norm_type := response_type.to_lower()
	if norm_type in ["hush", "buy_and_kill", "hush_money"]:
		var prev_cc: float = float(latest_state.get("corruption_control", 0.3))
		var new_cc: float = clampf(prev_cc - 0.08, 0.05, 1.0)
		latest_state["corruption_control"] = new_cc
		var prev_corr: float = float(latest_state.get("corruption_index", 25.0))
		var new_corr: float = clampf(prev_corr + 8.0, 0.0, 100.0)
		latest_state["corruption_index"] = new_corr
		latest_state["corruption"] = "%0.1f%%" % new_corr
		if corruption_label:
			corruption_label.text = "Corruption: %0.1f%%" % new_corr
			corruption_label.set("theme_override_colors/font_color", Color(0.95, 0.3, 0.3))
		if corruption_control_label:
			corruption_control_label.text = "Corruption Control: %0.0f%%" % (new_cc * 100.0)
		if media_desk_corruption_label:
			media_desk_corruption_label.text = "State Integrity: Corruption Index %0.1f%% | Control: %0.0f%% (Corruption Elevated)" % [new_corr, (new_cc * 100.0)]
	elif norm_type in ["approve", "let_run", "publish", "statement", "ignore", "auto_publish"]:
		if norm_type in ["approve", "let_run", "publish"]:
			var prev_corr: float = float(latest_state.get("corruption_index", 25.0))
			var new_corr: float = clampf(prev_corr - 1.5, 0.0, 100.0)
			latest_state["corruption_index"] = new_corr
			latest_state["corruption"] = "%0.1f%%" % new_corr
			if corruption_label:
				corruption_label.text = "Corruption: %0.1f%%" % new_corr
		var reports = latest_state.get("media_reports", [])
		if reports is Array:
			for r in reports:
				if r is Dictionary and str(r.get("id", "")) == report_id:
					var app_imp: float = float(r.get("public_approval_impact", 0.0))
					var stab_imp: float = float(r.get("stability_impact", 0.0))
					var cur_app: float = float(latest_state.get("approval_rating", 65.0))
					var cur_stab: float = float(latest_state.get("stability_rating", 70.0))
					latest_state["approval_rating"] = clampf(cur_app + app_imp * 0.5, 0.0, 100.0)
					latest_state["stability_rating"] = clampf(cur_stab + stab_imp * 0.5, 0.0, 100.0)
					if approval_label:
						approval_label.text = "Approval: %0.1f%%" % float(latest_state["approval_rating"])
					if stability_label:
						stability_label.text = "Stability: %0.1f%%" % float(latest_state["stability_rating"])
					break

	_mark_media_report_handled(report_id, response_type)

	var msg := "Media directive enacted: %s on report '%s'." % [response_type.capitalize(), report_id]
	if status_ticker_label:
		status_ticker_label.text = "Press Office: " + msg

	return {
		"success": true,
		"message": msg,
		"request_id": req_id,
		"request_path": req_path
	}

func execute_investment_decision(proposal_id: String, decision: String, confirmed: bool = true) -> Dictionary:
	if latest_state.is_empty():
		var err_msg := "Cannot submit investment decision: No Republic simulation state loaded."
		return { "success": false, "message": err_msg }

	var req_path := _resolve_request_path()
	var req_dir := req_path.get_base_dir()
	if not req_dir.is_empty():
		DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(req_dir))

	var req_id := "req_invest_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	var timestamp_str := Time.get_datetime_string_from_system()

	var request_dict := {
		"request_id": req_id,
		"action": "investment_decision",
		"proposal_id": proposal_id,
		"decision": decision,
		"confirmed": confirmed,
		"timestamp": timestamp_str,
		"requested_at": timestamp_str
	}

	var req_file := FileAccess.open(req_path, FileAccess.WRITE)
	if req_file == null:
		var err_msg := "Failed to open request file for writing: " + req_path
		return { "success": false, "message": err_msg }

	req_file.store_string(JSON.stringify(request_dict, "\t"))
	req_file.close()

	var msg := "Commercial investment decision registered: %s on proposal '%s'." % [decision.capitalize(), proposal_id]
	if status_ticker_label:
		status_ticker_label.text = "Commercial Registry: " + msg

	return {
		"success": true,
		"message": msg,
		"request_id": req_id,
		"request_path": req_path
	}







func _on_defend_currency_pressed() -> void:
	var req_id := "req_forex_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "forex_intervention",
		"intervention_type": "defend",
		"amount": 20000000.0,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Central Bank: Currency defended via foreign reserve market operations."

func _on_boost_exports_pressed() -> void:
	var req_id := "req_forex_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "forex_intervention",
		"intervention_type": "boost_exports",
		"amount": 25000000.0,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Central Bank: Export competitiveness bolstered through foreign reserve accumulation."

func _on_tariff_cut_pressed() -> void:
	_on_tariff_adjust_pressed(-2.0)

func _on_tariff_hike_pressed() -> void:
	_on_tariff_adjust_pressed(2.0)

func _on_tariff_adjust_pressed(delta_pct: float) -> void:
	var current_tariff_fmt: String = str(latest_state.get("import_tariff_rate_formatted", "5.0%"))
	var current_tariff: float = float(current_tariff_fmt.replace("%", "").strip_edges())
	var new_tariff: float = clampf(current_tariff + delta_pct, 0.0, 50.0)
	var req_id := "req_tariff_" + str(Time.get_unix_time_from_system()) + "_" + str(randi())
	_write_request_file({
		"request_id": req_id,
		"action": "trade_tariff",
		"tariff_percent": new_tariff,
		"confirmed": true
	})
	if status_ticker_label:
		status_ticker_label.text = "Trade Policy: Sovereign import tariff adjusted to %.1f%%." % new_tariff

# -----------------------------------------------------------------------------
# Military & Security Module Handlers
# -----------------------------------------------------------------------------

func _on_cmd_tab_forces_pressed() -> void:
	_switch_cmd_tab("forces")

func _on_cmd_tab_internal_pressed() -> void:
	_switch_cmd_tab("internal")

func _on_cmd_tab_intel_ai_pressed() -> void:
	_switch_cmd_tab("intel_ai")

func _on_cmd_tab_warfare_pressed() -> void:
	_switch_cmd_tab("warfare")

func _switch_cmd_tab(tab: String) -> void:
	if cmd_forces_view: cmd_forces_view.visible = (tab == "forces")
	if cmd_internal_view: cmd_internal_view.visible = (tab == "internal")
	if cmd_intel_ai_view: cmd_intel_ai_view.visible = (tab == "intel_ai")
	if cmd_warfare_view: cmd_warfare_view.visible = (tab == "warfare")

func _on_army_budget_changed(val: float) -> void:
	if army_budget_slider_label:
		army_budget_slider_label.text = "Army Budget: R %dM" % int(val)

func _on_navy_budget_changed(val: float) -> void:
	if navy_budget_slider_label:
		navy_budget_slider_label.text = "Navy Budget: R %dM" % int(val)

func _on_air_budget_changed(val: float) -> void:
	if air_budget_slider_label:
		air_budget_slider_label.text = "Air Force Budget: R %dM" % int(val)

func _on_recruit_army_pressed() -> void:
	_dispatch_recruit_branch("army", 1000)

func _on_procure_army_pressed() -> void:
	_dispatch_procure_branch("army", 20)

func _on_recruit_navy_pressed() -> void:
	_dispatch_recruit_branch("navy", 500)

func _on_procure_navy_pressed() -> void:
	_dispatch_procure_branch("navy", 5)

func _on_recruit_air_pressed() -> void:
	_dispatch_recruit_branch("air_force", 500)

func _on_procure_air_pressed() -> void:
	_dispatch_procure_branch("air_force", 10)

func _dispatch_recruit_branch(branch: String, count: int) -> void:
	var req_dict := {
		"request_id": "req_rec_" + str(Time.get_unix_time_from_system()),
		"action": "recruit_military_branch",
		"branch": branch,
		"count": count,
		"confirmed": true
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Military Recruitment: Enlisting %s recruits into %s." % [_format_number_commas(count), branch.capitalize()]

func _dispatch_procure_branch(branch: String, units: int) -> void:
	var req_dict := {
		"request_id": "req_proc_" + str(Time.get_unix_time_from_system()),
		"action": "procure_military_branch",
		"branch": branch,
		"units": units,
		"confirmed": true
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Hardware Procurement: Acquiring %s units for %s." % [_format_number_commas(units), branch.capitalize()]

func _on_apply_military_budget_pressed() -> void:
	var army_val: float = (army_budget_slider.value if army_budget_slider else 200.0) * 1000000.0
	var navy_val: float = (navy_budget_slider.value if navy_budget_slider else 150.0) * 1000000.0
	var air_val: float = (air_budget_slider.value if air_budget_slider else 150.0) * 1000000.0

	var req_dict := {
		"request_id": "req_mbudget_" + str(Time.get_unix_time_from_system()),
		"action": "military_budget_allocation",
		"army_funding": army_val,
		"navy_funding": navy_val,
		"air_force_funding": air_val,
		"confirmed": true
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Military Budget: Allocated R %dM Army, R %dM Navy, R %dM Air Force." % [int(army_val / 1000000.0), int(navy_val / 1000000.0), int(air_val / 1000000.0)]

func _on_fund_border_pressed() -> void:
	var current_funding: float = float(latest_state.get("border_security", {}).get("funding_level", 35000000.0))
	var new_funding: float = current_funding + 15000000.0
	var req_dict := {
		"request_id": "req_border_" + str(Time.get_unix_time_from_system()),
		"action": "border_security_funding",
		"funding": new_funding,
		"confirmed": true
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Border Security: Increased frontier surveillance funding to R %s." % _format_number_commas(int(new_funding))

func _on_expand_police_pressed() -> void:
	var req_dict := {
		"request_id": "req_police_" + str(Time.get_unix_time_from_system()),
		"action": "police_force_expansion",
		"officers": 1000,
		"additional_funding": 5000000.0,
		"confirmed": true
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Police Expansion: Recruited 1,000 sworn officers into national police service."

func _on_commission_sib_pressed() -> void:
	var req_dict := {
		"request_id": "req_sib_" + str(Time.get_unix_time_from_system()),
		"action": "commission_investigative_bureau",
		"confirmed": true
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Investigative Bureau: Commissioning State Investigative Bureau project."

func _on_start_sib_project_pressed() -> void:
	_on_commission_sib_pressed()

func _on_upgrade_military_ai_pressed() -> void:
	var current_funding: float = float(latest_state.get("military_ai", {}).get("computing_funding_level", 25000000.0))
	var new_funding: float = current_funding + 25000000.0
	var current_tier: int = int(latest_state.get("military_ai", {}).get("analysis_level", 1))
	var next_tier: int = mini(current_tier + 1, 3)

	var req_dict := {
		"request_id": "req_mai_" + str(Time.get_unix_time_from_system()),
		"action": "military_ai_funding",
		"funding": new_funding,
		"tier": next_tier,
		"confirmed": true
	}
	_write_request_file(req_dict)
	if status_ticker_label:
		status_ticker_label.text = "Military AI: Upgrading neural computing grid to Tier %d." % next_tier
