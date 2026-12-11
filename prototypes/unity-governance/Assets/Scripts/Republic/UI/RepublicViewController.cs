using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using Republic.Model;
using Republic.Core;

namespace Republic.UI
{
    public class RepublicViewController : MonoBehaviour
    {
        [Header("UI Documents")]
        public UIDocument uiDocument;

        [Header("UXML Tree Templates")]
        public VisualTreeAsset nationSelectionUxml;
        public VisualTreeAsset campaignOfficeUxml;
        public VisualTreeAsset governanceDashboardUxml;

        private List<string> newsLog = new List<string>();

        private void OnEnable()
        {
            if (uiDocument == null) uiDocument = GetComponent<UIDocument>();

            // Listen for phase changes
            StartCoroutine(WaitForManagerAndSubscribe());
        }

        private IEnumerator WaitForManagerAndSubscribe()
        {
            while (RepublicGameManager.Instance == null)
            {
                yield return null;
            }

            RepublicGameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            RepublicGameManager.Instance.OnSyncStatusChanged += HandleSyncStatusChanged;
            RepublicGameManager.Instance.OnGameOverTriggered += HandleGameOverTriggered;

            // Bind initial state
            HandlePhaseChanged(RepublicGameManager.Instance.currentPhase);
        }

        private void OnDisable()
        {
            if (RepublicGameManager.Instance != null)
            {
                RepublicGameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
                RepublicGameManager.Instance.OnSyncStatusChanged -= HandleSyncStatusChanged;
                RepublicGameManager.Instance.OnGameOverTriggered -= HandleGameOverTriggered;
            }
        }

        private void HandlePhaseChanged(GamePhase phase)
        {
            switch (phase)
            {
                case GamePhase.MainMenu:
                    uiDocument.visualTreeAsset = nationSelectionUxml;
                    BindNationSelection();
                    break;
                case GamePhase.Campaign:
                    uiDocument.visualTreeAsset = campaignOfficeUxml;
                    BindCampaignOffice();
                    break;
                case GamePhase.ElectionSync:
                    // Swapping is handled internally or stays on campaign with sync overlay
                    break;
                case GamePhase.Governance:
                    uiDocument.visualTreeAsset = governanceDashboardUxml;
                    newsLog.Clear();
                    newsLog.Add($"[ADMIN] Your administration begins. Current Objective: Rule democratically for 4 years.");
                    BindGovernanceDashboard();
                    break;
                case GamePhase.GameOver:
                    // Handled by modal popup on dashboard, or we can handle it separately
                    break;
            }
        }

        #region Nation Selection View

        private void BindNationSelection()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var btnOromia = root.Q<Button>("btn-nation-oromia");
            var btnValoria = root.Q<Button>("btn-nation-valoria");
            var btnKaelen = root.Q<Button>("btn-nation-kaelen");

            if (btnOromia != null)
            {
                btnOromia.clicked += () => RepublicGameManager.Instance.SelectNation(RepublicGameManager.Instance.nations[0]);
            }
            if (btnValoria != null)
            {
                btnValoria.clicked += () => RepublicGameManager.Instance.SelectNation(RepublicGameManager.Instance.nations[1]);
            }
            if (btnKaelen != null)
            {
                btnKaelen.clicked += () => RepublicGameManager.Instance.SelectNation(RepublicGameManager.Instance.nations[2]);
            }

            // Offer a "Continue" option if a local save of an in-progress term exists.
            if (RepublicGameManager.Instance.HasSaveFile())
            {
                var continueBtn = new Button();
                continueBtn.name = "btn-continue-save";
                continueBtn.AddToClassList("btn-accent");
                continueBtn.text = "CONTINUE SAVED TERM";
                continueBtn.style.marginTop = 16;
                continueBtn.style.paddingTop = 12;
                continueBtn.style.paddingBottom = 12;
                continueBtn.style.alignSelf = Align.Center;
                continueBtn.clicked += () => RepublicGameManager.Instance.ContinueFromSave();
                root.Add(continueBtn);
            }
            }

        #endregion

        #region Campaign Office View

        private void BindCampaignOffice()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            // Subscribe to campaign updates
            CampaignManager.Instance.OnCampaignUpdated += RefreshCampaignUI;
            CampaignManager.Instance.OnMeetingOutcome += HandleMeetingOutcome;
            CampaignManager.Instance.OnElectionFinished += HandleElectionFinished;

            // Button actions
            // Accept/Decline are shared between influencer and lobbyist meetings, so branch on the active meeting type.
            root.Q<Button>("btn-meeting-accept").clicked += () =>
            {
                if (CampaignManager.Instance.activeLobbyist != null)
                    CampaignManager.Instance.HandleLobbyistAccept();
                else
                    CampaignManager.Instance.HandleInfluencerAccept();
            };
            root.Q<Button>("btn-meeting-counter").clicked += () => CampaignManager.Instance.HandleInfluencerCounter();
            root.Q<Button>("btn-meeting-secret").clicked += () => CampaignManager.Instance.HandleInfluencerSecretDeal();
            root.Q<Button>("btn-meeting-decline").clicked += () =>
            {
                if (CampaignManager.Instance.activeLobbyist != null)
                    CampaignManager.Instance.HandleLobbyistDecline();
                else
                    CampaignManager.Instance.HandleInfluencerDecline();
            };

            root.Q<Button>("btn-launch-election").clicked += () =>
            {
                // Go to election phase
                RepublicGameManager.Instance.TransitionToPhase(GamePhase.ElectionSync);
            };

            RefreshCampaignUI();
        }

        private void RefreshCampaignUI()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null || RepublicGameManager.Instance.currentPhase != GamePhase.Campaign) return;

            // Stats
            root.Q<Label>("lbl-campaign-polling").text = $"{CampaignManager.Instance.polling:F1}%";
            root.Q<Label>("lbl-campaign-funds").text = $"${CampaignManager.Instance.funding:F0}k";
            root.Q<Label>("lbl-campaign-endorsements").text = CampaignManager.Instance.endorsementsCount.ToString();

            // Blocs
            SetProgress(root.Q<VisualElement>("bar-labor"), root.Q<Label>("lbl-labor-val"), CampaignManager.Instance.laborSupport);
            SetProgress(root.Q<VisualElement>("bar-capitalist"), root.Q<Label>("lbl-capitalist-val"), CampaignManager.Instance.capitalistSupport);
            SetProgress(root.Q<VisualElement>("bar-seniors"), root.Q<Label>("lbl-seniors-val"), CampaignManager.Instance.seniorSupport);
            SetProgress(root.Q<VisualElement>("bar-youth"), root.Q<Label>("lbl-youth-val"), CampaignManager.Instance.youthSupport);

            // Active meeting card
            var btnAccept = root.Q<Button>("btn-meeting-accept");
            var btnCounter = root.Q<Button>("btn-meeting-counter");
            var btnSecret = root.Q<Button>("btn-meeting-secret");
            var btnDecline = root.Q<Button>("btn-meeting-decline");

            if (CampaignManager.Instance.activeInfluencer != null)
            {
                var inf = CampaignManager.Instance.activeInfluencer;
                root.Q<Label>("lbl-meeting-avatar").text = inf.title.Substring(0, 1).ToUpper();
                root.Q<Label>("lbl-meeting-name").text = inf.influencerName;
                root.Q<Label>("lbl-meeting-title").text = inf.title;
                root.Q<Label>("lbl-meeting-desc").text = inf.description;
                root.Q<Label>("lbl-meeting-demand").text = $"Demand: {inf.demandDescription}\n(Offer: +${inf.fundingReward}k, +{inf.pollingReward}% Polling)";

                // Enable influencer buttons
                btnAccept.style.display = DisplayStyle.Flex;
                btnCounter.style.display = DisplayStyle.Flex;
                btnSecret.style.display = DisplayStyle.Flex;
                btnDecline.style.display = DisplayStyle.Flex;

                btnAccept.text = "Accept Demand (Promise)";
                btnCounter.text = $"Counter-Offer [{inf.counterSuccessChance*100:F0}% Chance]";
                btnSecret.text = "Gentlemen's Agreement (Secret)";
            }
            else if (CampaignManager.Instance.activeLobbyist != null)
            {
                var lob = CampaignManager.Instance.activeLobbyist;
                root.Q<Label>("lbl-meeting-avatar").text = "L";
                root.Q<Label>("lbl-meeting-name").text = lob.lobbyistName;
                root.Q<Label>("lbl-meeting-title").text = "Corporate Lobbying Representative";
                root.Q<Label>("lbl-meeting-desc").text = lob.description;
                root.Q<Label>("lbl-meeting-demand").text = $"Sponsorship: {lob.campaignDemand}\n(Offer: +${lob.campaignFunding}k campaign super-PAC)";

                // Lobbyists have different buttons (no counter or secret agreements)
                btnAccept.style.display = DisplayStyle.Flex;
                btnAccept.text = "Sign Campaign Sponsorship";
                btnCounter.style.display = DisplayStyle.None;
                btnSecret.style.display = DisplayStyle.None;
                btnDecline.style.display = DisplayStyle.Flex;
            }
            else
            {
                // No active meetings left
                root.Q<Label>("lbl-meeting-avatar").text = "✓";
                root.Q<Label>("lbl-meeting-name").text = "Campaign Office";
                root.Q<Label>("lbl-meeting-title").text = "Queue Completed";
                root.Q<Label>("lbl-meeting-desc").text = "All political influencers and lobbyists have been met! Look over your support, then click the 'TRIGGER ELECTION NIGHT' button below to conclude the campaign phase.";
                root.Q<Label>("lbl-meeting-demand").text = "";

                btnAccept.style.display = DisplayStyle.None;
                btnCounter.style.display = DisplayStyle.None;
                btnSecret.style.display = DisplayStyle.None;
                btnDecline.style.display = DisplayStyle.None;
            }
        }

        private void HandleMeetingOutcome(string message)
        {
            // Simple visual dialogue alert or log
            Debug.Log($"[MEETING] {message}");
        }

        private void HandleElectionFinished(string message, bool won)
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var syncOverlay = root.Q<VisualElement>("sync-overlay");
            var lblStatus = root.Q<Label>("lbl-sync-status");
            var btnClose = root.Q<Button>("btn-election-close");

            if (syncOverlay != null)
            {
                syncOverlay.style.display = DisplayStyle.Flex;
                lblStatus.text = message;

                btnClose.style.display = DisplayStyle.Flex;
                btnClose.text = won ? "ENTER GOVERNANCE OFFICE" : "RELAUNCH CAMPAIGN";
                btnClose.clickable = null; // Clear previous
                btnClose.clicked += () =>
                {
                    syncOverlay.style.display = DisplayStyle.None;

                    // Unsubscribe
                    CampaignManager.Instance.OnCampaignUpdated -= RefreshCampaignUI;
                    CampaignManager.Instance.OnMeetingOutcome -= HandleMeetingOutcome;
                    CampaignManager.Instance.OnElectionFinished -= HandleElectionFinished;

                    if (won)
                    {
                        RepublicGameManager.Instance.TransitionToPhase(GamePhase.Governance);
                    }
                    else
                    {
                        RepublicGameManager.Instance.TransitionToPhase(GamePhase.MainMenu);
                    }
                };
            }
        }

        private void HandleSyncStatusChanged(bool isSyncing, string message, float progress)
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            // In campaign election screen
            var syncOverlay = root.Q<VisualElement>("sync-overlay");
            var barSync = root.Q<VisualElement>("bar-sync");
            var lblStatus = root.Q<Label>("lbl-sync-status");

            if (syncOverlay != null)
            {
                if (isSyncing)
                {
                    syncOverlay.style.display = DisplayStyle.Flex;
                    lblStatus.text = message;
                    if (barSync != null) barSync.style.width = Length.Percent(progress * 100f);
                }
            }

            // In governance dashboard small header sync
            var iconCloud = root.Q<VisualElement>("icon-cloud");
            var lblCloudSync = root.Q<Label>("lbl-cloud-sync");
            if (iconCloud != null && lblCloudSync != null)
            {
                if (isSyncing)
                {
                    iconCloud.style.backgroundColor = new Color(0.96f, 0.62f, 0.04f); // Golden
                    lblCloudSync.text = "Syncing Cloud Save...";
                }
                else
                {
                    iconCloud.style.backgroundColor = new Color(0.06f, 0.73f, 0.51f); // Green
                    lblCloudSync.text = "Cloud Saved";
                }
            }
        }

        #endregion

        #region Governance Dashboard View

        private string activeTabName = "tab-dashboard";

        private void BindGovernanceDashboard()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            // Subscribe to event updates
            StatsManager.Instance.OnStatsUpdated += RefreshGovernanceUI;
            LegislativeManager.Instance.OnLegislatureUpdated += RefreshGovernanceUI;
            LegislativeManager.Instance.OnMassDefectionTriggered += HandleMassDefectionTriggered;
            StatsManager.Instance.OnSalaryCrisisTriggered += HandleSalaryCrisisTriggered;
            LobbyManager.Instance.OnPressureEventTriggered += HandleLobbyPressureTriggered;
            LobbyManager.Instance.OnScandalTriggered += HandleScandalTriggered;
            RepublicGameManager.Instance.OnTurnTicked += RefreshGovernanceUI;

            // Bind Sidebar Navigation Tabs
            string[] tabs = { "tab-dashboard", "tab-legislature", "tab-cabinet", "tab-budget", "tab-metrics" };
            foreach (var t in tabs)
            {
                var tabBtn = root.Q<Button>(t);
                if (tabBtn != null)
                {
                    tabBtn.clicked += () => SwitchTab(t);
                }
            }

            // Bind Actions
            root.Q<Button>("btn-end-turn").clicked += () => RepublicGameManager.Instance.EndGovernanceTurn();
            root.Q<Button>("btn-cloud-save").clicked += () => StartCoroutine(ForceManualCloudSync());
            root.Q<Button>("btn-copy-json").clicked += () =>
            {
                string json = RepublicGameManager.Instance.CaptureSaveState().ToJson();
                newsLog.Add($"[SYSTEM] Printed State JSON to Console!\n{json}");
                RefreshFeed();
            };

            // Budget Tab Actions
            var sliderTax = root.Q<Slider>("slider-tax");
            var sliderSpending = root.Q<Slider>("slider-spending");

            sliderTax.RegisterValueChangedCallback(evt =>
            {
                StatsManager.Instance.taxRate = evt.newValue;
                root.Q<Label>("lbl-tax-rate").text = $"{evt.newValue:F0}%";
                RefreshBudgetEstimates();
            });

            sliderSpending.RegisterValueChangedCallback(evt =>
            {
                StatsManager.Instance.publicSpending = evt.newValue;
                root.Q<Label>("lbl-spending-rate").text = $"{evt.newValue:F0}%";
                RefreshBudgetEstimates();
            });

            root.Q<Button>("btn-draw-loan").clicked += () =>
            {
                float capRemaining = StatsManager.Instance.GetMaxLoanCapacity() - StatsManager.Instance.GetTotalActiveLoans();
                if (capRemaining >= 100f)
                {
                    // Open choice overlay for Loan Source
                    TriggerLoanSelectionOverlay();
                }
                else
                {
                    newsLog.Add($"[DEBT] Denied! You are at maximum loan capacity.");
                    RefreshFeed();
                }
            };

            LegislativeManager.Instance.OnLegislativeLog += (log) =>
            {
                newsLog.Add($"[LEGISLATURE] {log}");
                RefreshFeed();
            };

            CabinetManager.Instance.OnCabinetLog += (log) =>
            {
                newsLog.Add($"[CABINET] {log}");
                RefreshFeed();
            };

            // Initial view sets
            SwitchTab("tab-dashboard");
            RefreshGovernanceUI();
        }

        private IEnumerator ForceManualCloudSync()
        {
            HandleSyncStatusChanged(true, "Synchronizing manual state save...", 0f);
            yield return new WaitForSeconds(0.8f);
            // Persist a real local save file alongside the cosmetic "cloud" sync.
            RepublicGameManager.Instance.SaveGameToDisk();
            HandleSyncStatusChanged(false, "Sync complete", 1f);
            newsLog.Add("[SYSTEM] Manual Cloud Sync completed successfully.");
            RefreshFeed();
        }

        private void SwitchTab(string activeTab)
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            activeTabName = activeTab;

            // Highlight tab button
            string[] tabs = { "tab-dashboard", "tab-legislature", "tab-cabinet", "tab-budget", "tab-metrics" };
            foreach (var t in tabs)
            {
                var tabBtn = root.Q<Button>(t);
                if (tabBtn != null)
                {
                    if (t == activeTab) tabBtn.AddToClassList("sidebar-tab-active");
                    else tabBtn.RemoveFromClassList("sidebar-tab-active");
                }
            }

            // Toggle panels
            root.Q<VisualElement>("panel-dashboard").style.display = activeTab == "tab-dashboard" ? DisplayStyle.Flex : DisplayStyle.None;
            root.Q<VisualElement>("panel-legislature").style.display = activeTab == "tab-legislature" ? DisplayStyle.Flex : DisplayStyle.None;
            root.Q<VisualElement>("panel-cabinet").style.display = activeTab == "tab-cabinet" ? DisplayStyle.Flex : DisplayStyle.None;
            root.Q<VisualElement>("panel-budget").style.display = activeTab == "tab-budget" ? DisplayStyle.Flex : DisplayStyle.None;
            root.Q<VisualElement>("panel-metrics").style.display = activeTab == "tab-metrics" ? DisplayStyle.Flex : DisplayStyle.None;

            if (activeTab == "tab-legislature") PopulateBillsList();
            if (activeTab == "tab-cabinet") PopulateCabinetScreen();
            if (activeTab == "tab-budget") RefreshBudgetEstimates();
        }

        private void RefreshGovernanceUI()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null || RepublicGameManager.Instance.currentPhase != GamePhase.Governance) return;

            // Pillar Meters (Top Bar)
            SetProgress(root.Q<VisualElement>("bar-gov-approval"), root.Q<Label>("lbl-gov-approval"), StatsManager.Instance.approval);
            SetProgress(root.Q<VisualElement>("bar-gov-economy"), root.Q<Label>("lbl-gov-economy"), StatsManager.Instance.economy);
            SetProgress(root.Q<VisualElement>("bar-gov-stability"), root.Q<Label>("lbl-gov-stability"), StatsManager.Instance.stability);
            SetProgress(root.Q<VisualElement>("bar-gov-diplomacy"), root.Q<Label>("lbl-gov-diplomacy"), StatsManager.Instance.diplomacy);

            // Time/Date Status
            int turn = RepublicGameManager.Instance.currentTurn;
            int year = Mathf.CeilToInt(turn / 12f);
            int month = turn % 12 == 0 ? 12 : turn % 12;
            root.Q<Label>("lbl-gov-term").text = $"Year {year}, Month {month} (Turn {turn}/48)";
            root.Q<Label>("lbl-gov-treasury").text = $"Treasury: ${StatsManager.Instance.treasury:F0}M";

            // Status alerts
            if (StatsManager.Instance.inSalaryCrisis)
            {
                var warning = root.Q<Label>("lbl-salary-warning");
                if (warning != null)
                {
                    warning.text = "SALARY CRISIS: Treasury is depleted! Unpaid public services are striking.";
                    warning.style.backgroundColor = new Color(0.94f, 0.27f, 0.27f, 0.15f); // Red tint
                    warning.style.color = new Color(0.94f, 0.27f, 0.27f);
                }
            }
            else
            {
                var warning = root.Q<Label>("lbl-salary-warning");
                if (warning != null)
                {
                    warning.text = "SALARY STATUS: Public services fully funded.";
                    warning.style.backgroundColor = new Color(0.06f, 0.73f, 0.51f, 0.15f); // Green tint
                    warning.style.color = new Color(0.10f, 0.73f, 0.51f);
                }
            }

            // Profile info
            root.Q<Label>("lbl-profile-country").text = $"Country: {RepublicGameManager.Instance.selectedNation.nationName}";
            root.Q<Label>("lbl-profile-scandals").text = $"Secret Agreements: {LobbyManager.Instance.secretAgreements.Count} active";
            root.Q<Label>("lbl-profile-obligations").text = $"Lobby Contracts: {LobbyManager.Instance.activeSponsorships.Count} active";

            // Sub-views if active
            if (activeTabName == "tab-legislature")
            {
                root.Q<Label>("lbl-senate-seats").text = $"{LegislativeManager.Instance.mySenateSeats} / 100";
                root.Q<Label>("lbl-house-seats").text = $"{LegislativeManager.Instance.myHouseSeats} / 435";
                SetProgress(root.Q<VisualElement>("bar-legislator-loyalty"), root.Q<Label>("lbl-legislator-loyalty"), LegislativeManager.Instance.loyalty);
            }
            else if (activeTabName == "tab-metrics")
            {
                root.Q<Label>("val-metric-gdp").text = $"${StatsManager.Instance.gdp:F1} Billion";
                root.Q<Label>("val-metric-hdi").text = $"{StatsManager.Instance.hdi:F2}";
                root.Q<Label>("val-metric-employment").text = $"{StatsManager.Instance.employment:F0}%";
                root.Q<Label>("val-metric-insecurity").text = $"{StatsManager.Instance.insecurity:F0}%";
                root.Q<Label>("val-metric-infrastructure").text = $"{StatsManager.Instance.infrastructure:F0}%";
                root.Q<Label>("val-metric-education").text = $"{StatsManager.Instance.education:F0}%";
            }

            RefreshFeed();
        }

        private void RefreshFeed()
        {
            var scroll = uiDocument.rootVisualElement.Q<ScrollView>("scroll-dashboard-feed");
            if (scroll == null) return;

            scroll.Clear();
            for (int i = newsLog.Count - 1; i >= 0; i--) // show newest first
            {
                var label = new Label(newsLog[i]);
                label.style.whiteSpace = WhiteSpace.Normal;
                label.style.marginBottom = 6;
                label.style.fontSize = 12;
                label.style.color = newsLog[i].StartsWith("[SYSTEM]") ? new Color(0.96f, 0.62f, 0.04f) : new Color(0.98f, 0.98f, 0.98f);
                scroll.Add(label);
            }
        }

        #endregion

        #region Bill Proposing (TAB 1)

        private void PopulateBillsList()
        {
            var root = uiDocument.rootVisualElement;
            var scroll = root.Q<ScrollView>("scroll-bills-list");
            if (scroll == null) return;

            scroll.Clear();

            foreach (var bill in RepublicGameManager.Instance.activeBills)
            {
                // Create card container
                var card = new VisualElement();
                card.AddToClassList("card-item");
                card.style.flexDirection = FlexDirection.Row;
                card.style.justifyContent = Justify.SpaceBetween;
                card.style.alignItems = Align.Center;

                var leftSec = new VisualElement();
                leftSec.style.width = Length.Percent(65f);
                var title = new Label(bill.billName);
                title.style.fontSize = 14;
                title.style.color = new Color(0.96f, 0.62f, 0.04f);
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                var desc = new Label(bill.description);
                desc.style.whiteSpace = WhiteSpace.Normal;
                desc.style.fontSize = 11;
                desc.style.color = new Color(0.7f, 0.7f, 0.7f);

                leftSec.Add(title);
                leftSec.Add(desc);

                var rightSec = new VisualElement();
                rightSec.style.width = Length.Percent(32f);
                rightSec.style.flexDirection = FlexDirection.Row;
                rightSec.style.justifyContent = Justify.SpaceBetween;

                float senCh = LegislativeManager.Instance.GetBillPassChanceSenate(bill);
                float houCh = LegislativeManager.Instance.GetBillPassChanceHouse(bill);

                var voteBtn = new Button();
                voteBtn.AddToClassList("btn-primary");
                voteBtn.text = $"Standard Vote\n(S: {senCh:F0}%, H: {houCh:F0}%)";
                voteBtn.style.fontSize = 10;
                voteBtn.style.width = Length.Percent(48f);
                voteBtn.clicked += () =>
                {
                    bool senPassed, houPassed;
                    bool passed = LegislativeManager.Instance.ProposeBillStandard(bill, out senPassed, out houPassed);
                    if (passed)
                    {
                        RepublicGameManager.Instance.PassProposedBill(bill, false);
                        PopulateBillsList();
                        RefreshGovernanceUI();
                    }
                    else
                    {
                        // Failed. Just report and dismiss
                        newsLog.Add($"[VOTE] Senate: {(senPassed ? "Passed" : "Rejected")}, House: {(houPassed ? "Passed" : "Rejected")}.");
                        RefreshFeed();
                    }
                };

                var eoBtn = new Button();
                eoBtn.AddToClassList("btn-accent");
                eoBtn.text = "Executive Order\n(Loyalty -20)";
                eoBtn.style.fontSize = 10;
                eoBtn.style.width = Length.Percent(48f);
                eoBtn.clicked += () =>
                {
                    RepublicGameManager.Instance.PassProposedBill(bill, true);
                    PopulateBillsList();
                    RefreshGovernanceUI();
                };

                rightSec.Add(voteBtn);
                rightSec.Add(eoBtn);

                card.Add(leftSec);
                card.Add(rightSec);
                scroll.Add(card);
            }
        }

        #endregion

        #region Cabinet Screen (TAB 2)

        private void PopulateCabinetScreen()
        {
            var root = uiDocument.rootVisualElement;
            var scrollPortfolios = root.Q<ScrollView>("scroll-cabinet-portfolios");
            var scrollCandidates = root.Q<ScrollView>("scroll-cabinet-candidates");

            if (scrollPortfolios == null || scrollCandidates == null) return;

            scrollPortfolios.Clear();
            scrollCandidates.Clear();

            // Portfolios
            string[] portfolios = { "Finance", "Interior", "Foreign", "Social" };
            foreach (var port in portfolios)
            {
                var minister = CabinetManager.Instance.GetMinisterOfPortfolio(port);

                var card = new VisualElement();
                card.AddToClassList("card-item");
                card.style.flexDirection = FlexDirection.Row;
                card.style.justifyContent = Justify.SpaceBetween;

                var left = new VisualElement();
                var portLabel = new Label($"Ministry of {port}");
                portLabel.style.unityFontStyleAndWeight = FontStyle.Bold;
                portLabel.style.fontSize = 13;
                portLabel.style.color = new Color(0.96f, 0.62f, 0.04f);

                left.Add(portLabel);

                if (minister != null)
                {
                    var name = new Label($"{minister.name} ({minister.politicalLean})");
                    name.style.fontSize = 12;
                    var stats = new Label($"Efficiency: {minister.efficiency:F0}%  |  Loyalty: {minister.loyalty:F0}%");
                    stats.style.fontSize = 11;
                    stats.style.color = new Color(0.7f, 0.7f, 0.7f);

                    left.Add(name);
                    left.Add(stats);

                    var sackBtn = new Button();
                    sackBtn.AddToClassList("btn-danger");
                    sackBtn.text = "Sack";
                    sackBtn.style.fontSize = 11;
                    sackBtn.clicked += () =>
                    {
                        CabinetManager.Instance.SackMinister(port);
                        PopulateCabinetScreen();
                    };

                    card.Add(left);
                    card.Add(sackBtn);
                }
                else
                {
                    var vacant = new Label("PORTFOLIO VACANT");
                    vacant.style.fontSize = 12;
                    vacant.style.color = new Color(0.94f, 0.27f, 0.27f);
                    left.Add(vacant);

                    card.Add(left);
                }

                scrollPortfolios.Add(card);
            }

            // Candidates
            foreach (var cand in CabinetManager.Instance.candidates)
            {
                var card = new VisualElement();
                card.AddToClassList("card-item");
                card.style.flexDirection = FlexDirection.Row;
                card.style.justifyContent = Justify.SpaceBetween;

                var left = new VisualElement();
                var name = new Label(cand.name);
                name.style.unityFontStyleAndWeight = FontStyle.Bold;
                name.style.fontSize = 12;
                var info = new Label($"Target: {cand.portfolio}  |  Lean: {cand.politicalLean}");
                info.style.fontSize = 11;
                var stats = new Label($"Eff: {cand.efficiency:F0}%  |  Loy: {cand.loyalty:F0}%");
                stats.style.fontSize = 10;
                stats.style.color = new Color(0.7f, 0.7f, 0.7f);

                left.Add(name);
                left.Add(info);
                left.Add(stats);

                var appointBtn = new Button();
                appointBtn.AddToClassList("btn-primary");
                appointBtn.text = "Appoint";
                appointBtn.style.fontSize = 11;
                appointBtn.clicked += () =>
                {
                    CabinetManager.Instance.AppointMinister(cand);
                    PopulateCabinetScreen();
                };

                card.Add(left);
                card.Add(appointBtn);
                scrollCandidates.Add(card);
            }
        }

        #endregion

        #region Budget Estimators (TAB 3)

        private void RefreshBudgetEstimates()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            float rev = StatsManager.Instance.CalculateMonthlyRevenue();
            float cost = StatsManager.Instance.CalculateMonthlyCost();
            float net = rev - cost;

            root.Q<Label>("lbl-monthly-revenue").text = $"• Est. Monthly Revenue: ${rev:F0}M";
            root.Q<Label>("lbl-monthly-cost").text = $"• Est. Monthly Spending: ${cost:F0}M";

            var netLabel = root.Q<Label>("lbl-monthly-net");
            if (net >= 0)
            {
                netLabel.text = $"• Surplus: +${net:F0}M";
                netLabel.style.color = new Color(0.06f, 0.73f, 0.51f);
            }
            else
            {
                netLabel.text = $"• Deficit: -${-net:F0}M";
                netLabel.style.color = new Color(0.94f, 0.27f, 0.27f);
            }

            root.Q<Label>("lbl-loan-balance").text = $"• Outstanding Loans: ${StatsManager.Instance.GetTotalActiveLoans():F0}M";
            root.Q<Label>("lbl-loan-capacity").text = $"• Max Credit Limit: ${StatsManager.Instance.GetMaxLoanCapacity():F0}M";
        }

        #endregion

        #region Modal Overlays & Triggers

        private void HandleMassDefectionTriggered()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var overlay = root.Q<VisualElement>("crisis-overlay");
            var title = root.Q<Label>("lbl-crisis-title");
            var desc = root.Q<Label>("lbl-crisis-desc");

            var c1 = root.Q<Button>("btn-crisis-choice1");
            var c2 = root.Q<Button>("btn-crisis-choice2");
            var c3 = root.Q<Button>("btn-crisis-choice3");

            overlay.style.display = DisplayStyle.Flex;
            title.text = "MASS DEFECTION THRESHOLD REACHED";
            desc.text = "Your party's legislators are furious with your policy choices and approval ratings. " +
                       "They are threatening to cross the aisle and join the opposition, stripping your majority!\n\n" +
                       "Choose how to respond immediately:";

            c1.style.display = DisplayStyle.Flex;
            c1.text = "Option 1: Concede with Patronage (Costs $150M Treasury, Gains Loyalty)";
            c1.clickable = null;
            c1.clicked += () =>
            {
                if (StatsManager.Instance.treasury >= 150f)
                {
                    LegislativeManager.Instance.ResolveDefectionPatronage();
                    overlay.style.display = DisplayStyle.None;
                    RefreshGovernanceUI();
                }
                else
                {
                    desc.text = "ERROR: You do not have $150M in the treasury to buy back their votes!";
                }
            };

            c2.style.display = DisplayStyle.Flex;
            c2.text = "Option 2: Launch Party Purge (Lose 5% seats, gain +30 Loyalty, but drops public Approval & Stability)";
            c2.clickable = null;
            c2.clicked += () =>
            {
                LegislativeManager.Instance.ResolveDefectionPurge();
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c3.style.display = DisplayStyle.Flex;
            c3.text = "Option 3: Let them defect (Lose 15% of your seats in both chambers, resets loyalty)";
            c3.clickable = null;
            c3.clicked += () =>
            {
                LegislativeManager.Instance.ResolveDefectionLetGo();
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };
        }

        private void HandleSalaryCrisisTriggered()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var overlay = root.Q<VisualElement>("crisis-overlay");
            var title = root.Q<Label>("lbl-crisis-title");
            var desc = root.Q<Label>("lbl-crisis-desc");

            var c1 = root.Q<Button>("btn-crisis-choice1");
            var c2 = root.Q<Button>("btn-crisis-choice2");
            var c3 = root.Q<Button>("btn-crisis-choice3");

            overlay.style.display = DisplayStyle.Flex;
            title.text = "SALARY CRISIS ENCOUNTERED";
            desc.text = "Your National Treasury has run completely dry, and your credit rating prevents more loans! " +
                       "Public sector workers (police, doctors, teachers, bureaucrats) haven't been paid.\n\n" +
                       "Strikes have locked down major trade lines. How will you respond?";

            c1.style.display = DisplayStyle.Flex;
            c1.text = "Issue IOUs (Approval -15%, Stability -10%, Legislator Loyalty -10%)";
            c1.clickable = null;
            c1.clicked += () =>
            {
                StatsManager.Instance.ApplyDirectModifier("approval", -15f);
                StatsManager.Instance.ApplyDirectModifier("stability", -10f);
                LegislativeManager.Instance.ModifyLoyalty(-10f);
                StatsManager.Instance.inSalaryCrisis = false; // Resolved temporary choice
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c2.style.display = DisplayStyle.Flex;
            c2.text = "Enforce emergency fiscal cuts (Public Spending -5%, Economy -10%, Approval -8%)";
            c2.clickable = null;
            c2.clicked += () =>
            {
                StatsManager.Instance.publicSpending = Mathf.Max(5f, StatsManager.Instance.publicSpending - 5f);
                StatsManager.Instance.ApplyDirectModifier("economy", -10f);
                StatsManager.Instance.ApplyDirectModifier("approval", -8f);
                StatsManager.Instance.inSalaryCrisis = false;
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c3.style.display = DisplayStyle.None;
        }

        private void HandleLobbyPressureTriggered(string description, Action<bool> callback)
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var overlay = root.Q<VisualElement>("crisis-overlay");
            var title = root.Q<Label>("lbl-crisis-title");
            var desc = root.Q<Label>("lbl-crisis-desc");

            var c1 = root.Q<Button>("btn-crisis-choice1");
            var c2 = root.Q<Button>("btn-crisis-choice2");
            var c3 = root.Q<Button>("btn-crisis-choice3");

            overlay.style.display = DisplayStyle.Flex;
            title.text = "SPECIAL INTEREST PRESSURE EVENT";
            desc.text = description;

            c1.style.display = DisplayStyle.Flex;
            c1.text = "Accept Demand (Comply)";
            c1.clickable = null;
            c1.clicked += () =>
            {
                callback?.Invoke(true);
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c2.style.display = DisplayStyle.Flex;
            c2.text = "Refuse Demand (Reject)";
            c2.clickable = null;
            c2.clicked += () =>
            {
                callback?.Invoke(false);
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c3.style.display = DisplayStyle.None;
        }

        private void HandleScandalTriggered(string scandalMessage)
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var overlay = root.Q<VisualElement>("crisis-overlay");
            var title = root.Q<Label>("lbl-crisis-title");
            var desc = root.Q<Label>("lbl-crisis-desc");

            var c1 = root.Q<Button>("btn-crisis-choice1");
            var c2 = root.Q<Button>("btn-crisis-choice2");
            var c3 = root.Q<Button>("btn-crisis-choice3");

            overlay.style.display = DisplayStyle.Flex;
            title.text = "SCANDAL PUBLICLY EXPOSED";
            desc.text = scandalMessage;

            c1.style.display = DisplayStyle.Flex;
            c1.text = "Acknowledge and Apologize";
            c1.clickable = null;
            c1.clicked += () =>
            {
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c2.style.display = DisplayStyle.None;
            c3.style.display = DisplayStyle.None;
        }

        private void TriggerLoanSelectionOverlay()
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var overlay = root.Q<VisualElement>("crisis-overlay");
            var title = root.Q<Label>("lbl-crisis-title");
            var desc = root.Q<Label>("lbl-crisis-desc");

            var c1 = root.Q<Button>("btn-crisis-choice1");
            var c2 = root.Q<Button>("btn-crisis-choice2");
            var c3 = root.Q<Button>("btn-crisis-choice3");

            overlay.style.display = DisplayStyle.Flex;
            title.text = "SELECT SOVEREIGN LOAN SOURCE";
            desc.text = "Select a financial body to draw a $100M sovereign loan. Each body imposes unique conditions:\n\n" +
                       "• IMF: 1% monthly interest. Severe structural cuts required (-15% party stability immediately).\n" +
                       "• World Bank: 1.2% interest. Welfare/education targets required (+5% monthly spending, -10% public approval).\n" +
                       "• CBN (Central Bank): 2.5% interest. Triggers immediate local currency inflation (+4% inflation, -5% starting economy).";

            c1.style.display = DisplayStyle.Flex;
            c1.text = "Draw from IMF ($100M, -15% Stability)";
            c1.clickable = null;
            c1.clicked += () =>
            {
                StatsManager.Instance.imfLoans += 100f;
                StatsManager.Instance.treasury += 100f;
                StatsManager.Instance.ApplyDirectModifier("stability", -15f);
                newsLog.Add($"[LOAN] Drew $100M from International IMF (Welfare reforms locked).");
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c2.style.display = DisplayStyle.Flex;
            c2.text = "Draw from World Bank ($100M, -10% Approval)";
            c2.clickable = null;
            c2.clicked += () =>
            {
                StatsManager.Instance.worldBankLoans += 100f;
                StatsManager.Instance.treasury += 100f;
                StatsManager.Instance.ApplyDirectModifier("approval", -10f);
                newsLog.Add($"[LOAN] Drew $100M from World Bank under public infrastructure stipulations.");
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };

            c3.style.display = DisplayStyle.Flex;
            c3.text = "Draw from CBN Central Bank ($100M, +4% Inflation)";
            c3.clickable = null;
            c3.clicked += () =>
            {
                StatsManager.Instance.cbnLoans += 100f;
                StatsManager.Instance.treasury += 100f;
                StatsManager.Instance.ApplyDirectModifier("inflation", 4.0f);
                StatsManager.Instance.ApplyDirectModifier("economy", -5f);
                newsLog.Add($"[LOAN] Drew $100M from national CBN. Sovereign printing increased inflation.");
                overlay.style.display = DisplayStyle.None;
                RefreshGovernanceUI();
            };
        }

        private void HandleGameOverTriggered(string msg)
        {
            var root = uiDocument.rootVisualElement;
            if (root == null) return;

            var overlay = root.Q<VisualElement>("gameover-overlay");
            var label = root.Q<Label>("lbl-gameover-msg");
            var restartBtn = root.Q<Button>("btn-gameover-restart");

            if (overlay != null)
            {
                overlay.style.display = DisplayStyle.Flex;
                label.text = msg;

                // Unsubscribe from governance events
                StatsManager.Instance.OnStatsUpdated -= RefreshGovernanceUI;
                LegislativeManager.Instance.OnLegislatureUpdated -= RefreshGovernanceUI;
                LegislativeManager.Instance.OnMassDefectionTriggered -= HandleMassDefectionTriggered;
                StatsManager.Instance.OnSalaryCrisisTriggered -= HandleSalaryCrisisTriggered;
                LobbyManager.Instance.OnPressureEventTriggered -= HandleLobbyPressureTriggered;
                LobbyManager.Instance.OnScandalTriggered -= HandleScandalTriggered;
                RepublicGameManager.Instance.OnTurnTicked -= RefreshGovernanceUI;

                restartBtn.clickable = null;
                restartBtn.clicked += () =>
                {
                    overlay.style.display = DisplayStyle.None;
                    RepublicGameManager.Instance.TransitionToPhase(GamePhase.MainMenu);
                };
            }
        }

        #endregion

        #region Helper Methods

        private void SetProgress(VisualElement fillElement, Label textLabel, float value)
        {
            if (fillElement != null) fillElement.style.width = Length.Percent(value);
            if (textLabel != null) textLabel.text = $"{value:F0}%";
        }

        #endregion
    }
}