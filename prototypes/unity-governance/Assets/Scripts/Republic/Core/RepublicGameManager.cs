using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Republic.Model;

namespace Republic.Core
{
    public enum GamePhase
    {
        MainMenu,      // Nation Selection
        Campaign,      // Influencer Meetings
        ElectionSync,  // Vote Counting & Cloud Sync
        Governance,    // Running the country
        GameOver       // Victory/Defeat screen
    }

    public class RepublicGameManager : MonoBehaviour
    {
        public static RepublicGameManager Instance { get; private set; }

        [Header("Global Settings")]
        public GamePhase currentPhase = GamePhase.MainMenu;
        public int currentTurn = 1; // 1 to 48 months
        public NationSO selectedNation;

        [Header("Databases (Will auto-generate defaults if empty)")]
        public List<NationSO> nations = new List<NationSO>();
        public List<InfluencerSO> influencers = new List<InfluencerSO>();
        public List<LobbyistSO> lobbyists = new List<LobbyistSO>();
        public List<PolicyBillSO> bills = new List<PolicyBillSO>();

        [Header("Cloud Sync Status")]
        public bool isSyncing = false;
        public string syncMessage = "";
        public float syncProgress = 0f;

        // Active proposed bills
        public List<PolicyBillSO> activeBills = new List<PolicyBillSO>();
        public List<PolicyBillSO> passedBills = new List<PolicyBillSO>();

        // Events
        public event Action<GamePhase> OnPhaseChanged;
        public event Action<bool, string, float> OnSyncStatusChanged; // (isSyncing, message, progress)
        public event Action OnTurnTicked;
        public event Action<string> OnGameOverTriggered;
        public event Action<string, string, string, Action<bool>> OnMinisterPitch; // (name, portfolio, desc, callback)
        public event Action<Action<int>> OnInfrastructureProject; // (callback)

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            // Ensure dependencies are attached/resolved
            EnsureManagersExist();
        }

        private void Start()
        {
            SetupDatabases();
            TransitionToPhase(GamePhase.MainMenu);
        }

        private void EnsureManagersExist()
        {
            if (GetComponent<StatsManager>() == null) gameObject.AddComponent<StatsManager>();
            if (GetComponent<LegislativeManager>() == null) gameObject.AddComponent<LegislativeManager>();
            if (GetComponent<CampaignManager>() == null) gameObject.AddComponent<CampaignManager>();
            if (GetComponent<CabinetManager>() == null) gameObject.AddComponent<CabinetManager>();
            if (GetComponent<LobbyManager>() == null) gameObject.AddComponent<LobbyManager>();
        }

        private void SetupDatabases()
        {
            // Auto-generate starting nations if none linked
            if (nations.Count == 0)
            {
                NationSO oromia = ScriptableObject.CreateInstance<NationSO>();
                oromia.name = "Oromia"; oromia.nationName = "Republic of Oromia";
                oromia.description = "A regional industrial giant suffering from massive structural unemployment, high insecurity, but possessing a strong, resource-driven GDP and good global trade relations.";
                oromia.startingApproval = 40f; oromia.startingEconomy = 55f; oromia.startingStability = 35f; oromia.startingDiplomacy = 65f;
                oromia.startingGDP = 140f; oromia.startingHDI = 0.58f; oromia.startingInsecurity = 55f; oromia.startingInfrastructure = 45f;
                oromia.startingEmployment = 68f; oromia.startingEducation = 48f; oromia.startingTreasury = 1200f;
                oromia.startingSenateSeats = 42; oromia.startingHouseSeats = 175;
                oromia.currencyName = "Oromian Birr"; oromia.currencyCode = "ORB"; oromia.baseExchangeRate = 12f;

                NationSO valoria = ScriptableObject.CreateInstance<NationSO>();
                valoria.name = "Valoria"; valoria.nationName = "United States of Valoria";
                valoria.description = "A mature, highly educated democracy boasting high security and stable institutions, but choked by stagnation, low economic growth, and staggering public deficit.";
                valoria.startingApproval = 50f; valoria.startingEconomy = 40f; valoria.startingStability = 70f; valoria.startingDiplomacy = 60f;
                valoria.startingGDP = 210f; valoria.startingHDI = 0.82f; valoria.startingInsecurity = 20f; valoria.startingInfrastructure = 80f;
                valoria.startingEmployment = 88f; valoria.startingEducation = 85f; valoria.startingTreasury = 350f; // low treasury
                valoria.startingSenateSeats = 48; valoria.startingHouseSeats = 210;
                valoria.currencyName = "Valorian Dollar"; valoria.currencyCode = "VLD"; valoria.baseExchangeRate = 1.2f;

                NationSO kaelen = ScriptableObject.CreateInstance<NationSO>();
                kaelen.name = "Kaelen"; kaelen.nationName = "Sovereign Island of Kaelen";
                kaelen.description = "A resource-rich isolated autocracy transitioning to democracy. Features immense budget surpluses but suffers from low infrastructure, poor public services, and intense international isolation.";
                kaelen.startingApproval = 58f; kaelen.startingEconomy = 75f; kaelen.startingStability = 75f; kaelen.startingDiplomacy = 25f;
                kaelen.startingGDP = 95f; kaelen.startingHDI = 0.45f; kaelen.startingInsecurity = 15f; kaelen.startingInfrastructure = 25f;
                kaelen.startingEmployment = 92f; kaelen.startingEducation = 30f; kaelen.startingTreasury = 2500f; // extremely rich
                kaelen.startingSenateSeats = 52; kaelen.startingHouseSeats = 225;
                kaelen.currencyName = "Kaelen Sovereign"; kaelen.currencyCode = "KLS"; kaelen.baseExchangeRate = 0.8f;

                nations.Add(oromia);
                nations.Add(valoria);
                nations.Add(kaelen);
            }

            // Auto-generate campaign influencers
            if (influencers.Count == 0)
            {
                var inf1 = ScriptableObject.CreateInstance<InfluencerSO>();
                inf1.influencerName = "Cassandra Vance"; inf1.title = "Union Boss";
                inf1.description = "Head of the national workers coalition. Demands a public pledge to hike public sector salaries and expand safety nets.";
                inf1.demandDescription = "Promises to expand public sector salary minimums. (Increases starting Approval +10%, but reduces Economy starting stats -5%)";
                inf1.fundingReward = 150f; inf1.pollingReward = 6f;
                inf1.approvalEffect = 10f; inf1.economyEffect = -5f;
                inf1.counterSuccessChance = 0.5f; inf1.counterFundingReward = 75f; inf1.counterPollingReward = 3f;
                inf1.secretFundingReward = 220f; inf1.scandalChance = 0.35f;

                var inf2 = ScriptableObject.CreateInstance<InfluencerSO>();
                inf2.influencerName = "Richard 'Rich' Sterling"; inf2.title = "Business Tycoon";
                inf2.description = "Spokesperson for major corporate conglomerates. Demands capital tax breaks and privatization support.";
                inf2.demandDescription = "Promises tax cuts for corporations. (Increases starting Economy +12%, but decreases starting Approval -6%)";
                inf2.fundingReward = 250f; inf2.pollingReward = 4f;
                inf2.economyEffect = 12f; inf2.approvalEffect = -6f;
                inf2.counterSuccessChance = 0.4f; inf2.counterFundingReward = 100f; inf2.counterPollingReward = 2f;
                inf2.secretFundingReward = 400f; inf2.scandalChance = 0.45f;

                var inf3 = ScriptableObject.CreateInstance<InfluencerSO>();
                inf3.influencerName = "Father Gabriel"; inf3.title = "Faith Leader";
                inf3.description = "A widely respected conservative moral leader controlling a powerful senior voting bloc.";
                inf3.demandDescription = "Pledge to fund community traditional centers. (Boosts Stability +8%, decreases starting Education -4%)";
                inf3.fundingReward = 80f; inf3.pollingReward = 8f;
                inf3.stabilityEffect = 8f; inf3.educationEffect = -4f;
                inf3.counterSuccessChance = 0.6f; inf3.counterFundingReward = 40f; inf3.counterPollingReward = 4f;
                inf3.secretFundingReward = 150f; inf3.scandalChance = 0.2f;

                var inf4 = ScriptableObject.CreateInstance<InfluencerSO>();
                inf4.influencerName = "Nadia Thorne"; inf4.title = "Climate Activist";
                inf4.description = "A charismatic youth environmental champion with immense grassroots popularity.";
                inf4.demandDescription = "Promises to restrict oil licenses. (Increases starting Approval +8%, but decreases starting Economy -5%)";
                inf4.fundingReward = 60f; inf4.pollingReward = 9f;
                inf4.approvalEffect = 8f; inf4.economyEffect = -5f;
                inf4.counterSuccessChance = 0.55f; inf4.counterFundingReward = 30f; inf4.counterPollingReward = 4.5f;
                inf4.secretFundingReward = 120f; inf4.scandalChance = 0.15f;

                influencers.Add(inf1);
                influencers.Add(inf2);
                influencers.Add(inf3);
                influencers.Add(inf4);
            }

            // Auto-generate campaign lobbyists
            if (lobbyists.Count == 0)
            {
                var lob1 = ScriptableObject.CreateInstance<LobbyistSO>();
                lob1.lobbyistName = "Pharma Alliance";
                lob1.description = "A deep-pocketed organization of pharmaceutical manufacturers.";
                lob1.campaignDemand = "Accept our multi-million funding. In return, we expect drug patent extensions once you rule.";
                lob1.campaignFunding = 300f;
                lob1.obligationDescription = "Demands 10-year drug patent extensions, which drops HDI and healthcare satisfaction.";
                lob1.pressureEventId = "pharma_alliance";

                var lob2 = ScriptableObject.CreateInstance<LobbyistSO>();
                lob2.lobbyistName = "Defense Contractors";
                lob2.description = "Industrial military conglomerate representing weapons and carrier manufacturing.";
                lob2.campaignDemand = "Fund our campaign super-PAC. We expect defense procurement deals during your presidency.";
                lob2.campaignFunding = 350f;
                lob2.obligationDescription = "Demands massive naval carrier procurement contract, heavily penalizing treasury.";
                lob2.pressureEventId = "defense_contractors";

                var lob3 = ScriptableObject.CreateInstance<LobbyistSO>();
                lob3.lobbyistName = "Wall Street Group";
                lob3.description = "A network of investment banks and venture capital associations.";
                lob3.campaignDemand = "Sponsor our campaign event. Expect financial compliance deregulation under your governance.";
                lob3.campaignFunding = 400f;
                lob3.obligationDescription = "Demands financial compliance rollbacks, risking market instability.";
                lob3.pressureEventId = "wall_street";

                var lob4 = ScriptableObject.CreateInstance<LobbyistSO>();
                lob4.lobbyistName = "Energy Producers";
                lob4.description = "Association representing traditional fossil fuel and drilling developers.";
                lob4.campaignDemand = "Subsidize our voter outreach programs. Expect public drilling licenses in ecological reserves.";
                lob4.campaignFunding = 320f;
                lob4.obligationDescription = "Demands oil drilling licenses, triggering public environmental protest.";
                lob4.pressureEventId = "energy_producers";

                lobbyists.Add(lob1);
                lobbyists.Add(lob2);
                lobbyists.Add(lob3);
                lobbyists.Add(lob4);
            }

            // Auto-generate governance bills
            if (bills.Count == 0)
            {
                var b1 = ScriptableObject.CreateInstance<PolicyBillSO>();
                b1.billId = "bill_healthcare"; b1.billName = "Universal Healthcare Expansion Act";
                b1.description = "Dramatically expands national health insurance. Improves public wellness and education, but drains substantial budget.";
                b1.approvalEffect = 15f; b1.hdiEffect = 0.08f; b1.educationEffect = 4f;
                b1.ongoingCost = 150f; b1.difficultySenate = 55f; b1.difficultyHouse = 60f;

                var b2 = ScriptableObject.CreateInstance<PolicyBillSO>();
                b2.billId = "bill_infrastructure"; b2.billName = "Green Energy Grid Initiative";
                b2.description = "Allocates capital to rebuild public transit and build solar/wind grids. Boosts long-term GDP, infrastructure, and approval.";
                b2.infrastructureEffect = 20f; b2.gdpEffect = 15f; b2.approvalEffect = 8f; b2.economyEffect = 5f;
                b2.cost = 300f; b2.ongoingCost = 50f; b2.difficultySenate = 50f; b2.difficultyHouse = 50f;

                var b3 = ScriptableObject.CreateInstance<PolicyBillSO>();
                b3.billId = "bill_police_purge"; b3.billName = "Anti-Gang & Policing Expansion Bill";
                b3.description = "Deploys militarized police forces in high-crime sectors. Drastically lowers insecurity and raises stability, but limits civil liberties.";
                b3.stabilityEffect = 15f; b3.insecurityEffect = -25f; b3.approvalEffect = -5f; b3.diplomacyEffect = -8f;
                b3.ongoingCost = 80f; b3.difficultySenate = 40f; b3.difficultyHouse = 45f;

                var b4 = ScriptableObject.CreateInstance<PolicyBillSO>();
                b4.billId = "bill_tax_reform"; b4.billName = "Corporate Loophole Closing Act";
                b4.description = "Taxes offshore corporate tax havens. Gathers massive treasury revenue, but penalizes short-term economy.";
                b4.economyEffect = -10f; b4.ongoingRevenue = 200f; b4.approvalEffect = 6f;
                b4.difficultySenate = 65f; b4.difficultyHouse = 70f;

                bills.Add(b1);
                bills.Add(b2);
                bills.Add(b3);
                bills.Add(b4);
            }
        }

        public void TransitionToPhase(GamePhase targetPhase)
        {
            currentPhase = targetPhase;

            switch (currentPhase)
            {
                case GamePhase.MainMenu:
                    // Stop current game values
                    selectedNation = null;
                    break;

                case GamePhase.Campaign:
                    // Load campaign loop
                    CampaignManager.Instance.LoadCampaignMeetings(
                        new List<InfluencerSO>(influencers),
                        new List<LobbyistSO>(lobbyists)
                    );
                    break;

                case GamePhase.ElectionSync:
                    // Trigger cloud save and counting
                    StartCoroutine(SimulateElectionNightAndCloudSync());
                    break;

                case GamePhase.Governance:
                    // Start 4-year term
                    currentTurn = 1;
                    activeBills = new List<PolicyBillSO>(bills);
                    passedBills.Clear();

                    StatsManager.Instance.InitializeFromNation(selectedNation);
                    LegislativeManager.Instance.InitializeFromNation(selectedNation);
                    CabinetManager.Instance.InitializeCabinet();

                    // Load Deals signed in Campaign
                    LobbyManager.Instance.LoadDeals(
                        CampaignManager.Instance.lobbyistContractsSigned,
                        CampaignManager.Instance.secretAgreementsStruck
                    );

                    // Apply Campaign Public promises immediately to Starting Stats
                    ApplyCampaignPromises();
                    break;

                case GamePhase.GameOver:
                    // Managed by final triggered status
                    break;
            }

            OnPhaseChanged?.Invoke(currentPhase);
        }

        private void ApplyCampaignPromises()
        {
            foreach (var promise in CampaignManager.Instance.acceptedPublicPromises)
            {
                StatsManager.Instance.ApplyDirectModifier("approval", promise.approvalEffect);
                StatsManager.Instance.ApplyDirectModifier("economy", promise.economyEffect);
                StatsManager.Instance.ApplyDirectModifier("stability", promise.stabilityEffect);
                StatsManager.Instance.ApplyDirectModifier("diplomacy", promise.diplomacyEffect);
                StatsManager.Instance.ApplyDirectModifier("education", promise.educationEffect);
            }
        }

        private IEnumerator SimulateElectionNightAndCloudSync()
        {
            isSyncing = true;
            syncProgress = 0f;
            syncMessage = "Securing network handshake with AWS Core...";
            OnSyncStatusChanged?.Invoke(isSyncing, syncMessage, syncProgress);
            yield return new WaitForSeconds(0.6f);

            syncProgress = 0.25f;
            syncMessage = "Uploading Campaign voter data and polling tallies...";
            OnSyncStatusChanged?.Invoke(isSyncing, syncMessage, syncProgress);
            yield return new WaitForSeconds(0.8f);

            syncProgress = 0.55f;
            syncMessage = "Consolidating election night ballots across 50 districts...";
            OnSyncStatusChanged?.Invoke(isSyncing, syncMessage, syncProgress);
            yield return new WaitForSeconds(0.8f);

            // Run actual math
            CampaignManager.Instance.RunElectionNight();

            syncProgress = 0.85f;
            syncMessage = "Finalizing secure cloud save (SaveState.json)...";
            OnSyncStatusChanged?.Invoke(isSyncing, syncMessage, syncProgress);

            // Serialize current mock save state
            SaveState state = CaptureSaveState();
            string json = state.ToJson();
            Debug.Log($"[MOCK CLOUD SYNC] Successfully uploaded save to cloud! Length: {json.Length} bytes.\n{json}");

            yield return new WaitForSeconds(0.6f);

            syncProgress = 1.0f;
            syncMessage = "Cloud synchronized successfully!";
            isSyncing = false;
            OnSyncStatusChanged?.Invoke(isSyncing, syncMessage, syncProgress);
        }

        public SaveState CaptureSaveState()
        {
            SaveState s = new SaveState();
            s.currentPhase = currentPhase.ToString();
            s.selectedNationName = selectedNation != null ? selectedNation.nationName : "";
            s.currentTurn = currentTurn;

            // Campaign Data
            s.campaignPolling = CampaignManager.Instance.polling;
            s.campaignFunding = CampaignManager.Instance.funding;
            s.campaignEndorsements = CampaignManager.Instance.endorsementsCount;
            s.blocLabor = CampaignManager.Instance.laborSupport;
            s.blocCapitalist = CampaignManager.Instance.capitalistSupport;
            s.blocSenior = CampaignManager.Instance.seniorSupport;
            s.blocYouth = CampaignManager.Instance.youthSupport;

            foreach (var promise in CampaignManager.Instance.acceptedPublicPromises) s.publicPromiseIds.Add(promise.influencerName);
            foreach (var deal in CampaignManager.Instance.secretAgreementsStruck) s.secretAgreementIds.Add(deal.influencerName);
            foreach (var contract in CampaignManager.Instance.lobbyistContractsSigned) s.lobbyistContractIds.Add(contract.lobbyistName);

            // Governance Stats
            if (currentPhase == GamePhase.Governance)
            {
                s.approval = StatsManager.Instance.approval;
                s.economy = StatsManager.Instance.economy;
                s.stability = StatsManager.Instance.stability;
                s.diplomacy = StatsManager.Instance.diplomacy;

                s.gdp = StatsManager.Instance.gdp;
                s.hdi = StatsManager.Instance.hdi;
                s.insecurity = StatsManager.Instance.insecurity;
                s.infrastructure = StatsManager.Instance.infrastructure;
                s.employment = StatsManager.Instance.employment;
                s.education = StatsManager.Instance.education;

                s.tertiaryInstitutions = StatsManager.Instance.tertiaryInstitutions;
                s.corruption = StatsManager.Instance.corruption;
                s.inflation = StatsManager.Instance.inflation;
                s.immigrationRate = StatsManager.Instance.immigrationRate;

                s.treasury = StatsManager.Instance.treasury;
                s.taxRate = StatsManager.Instance.taxRate;
                s.publicSpending = StatsManager.Instance.publicSpending;
                s.activeLoans = StatsManager.Instance.GetTotalActiveLoans();
                s.imfLoans = StatsManager.Instance.imfLoans;
                s.worldBankLoans = StatsManager.Instance.worldBankLoans;
                s.cbnLoans = StatsManager.Instance.cbnLoans;
                s.ongoingMonthlyCost = StatsManager.Instance.ongoingMonthlyCost;
                s.ongoingMonthlyRevenue = StatsManager.Instance.ongoingMonthlyRevenue;
                s.inSalaryCrisis = StatsManager.Instance.inSalaryCrisis;

                s.senateSeats = LegislativeManager.Instance.mySenateSeats;
                s.houseSeats = LegislativeManager.Instance.myHouseSeats;
                s.legislatorLoyalty = LegislativeManager.Instance.loyalty;
                s.rivalInfluence = LegislativeManager.Instance.rivalInfluence;
                s.filteredRequestsCount = LegislativeManager.Instance.filteredRequestsCount;
                s.isMassDefection = LegislativeManager.Instance.isMassDefectionTriggered;

                foreach (var pb in passedBills) s.passedBillIds.Add(pb.billId);

                foreach (var m in CabinetManager.Instance.activeMinisters)
                {
                    s.ministers.Add(new SavedMinister
                    {
                        name = m.name,
                        portfolio = m.portfolio,
                        efficiency = m.efficiency,
                        loyalty = m.loyalty,
                        politicalLean = m.politicalLean
                    });
                }

                s.pendingPressureEventIds.AddRange(LobbyManager.Instance.pendingPressureEventIds);
            }

            return s;
        }

        public void SelectNation(NationSO nation)
        {
            selectedNation = nation;
            TransitionToPhase(GamePhase.Campaign);
        }

        #region Local Save / Load

        public bool HasSaveFile()
        {
            return SaveService.HasSave();
        }

        public void SaveGameToDisk()
        {
            SaveState s = CaptureSaveState();
            SaveService.Save(s);
        }

        /// <summary>
        /// Loads the local save file and, if it represents an in-progress Governance term,
        /// restores all subsystems and jumps straight into the Governance dashboard.
        /// </summary>
        public void ContinueFromSave()
        {
            SaveState s = SaveService.Load();
            if (s == null)
            {
                Debug.LogWarning("[SAVE] No save available to continue from. Returning to menu.");
                TransitionToPhase(GamePhase.MainMenu);
                return;
            }

            if (s.currentPhase != GamePhase.Governance.ToString())
            {
                Debug.LogWarning("[SAVE] Saved game is not an in-progress term; starting from the main menu.");
                TransitionToPhase(GamePhase.MainMenu);
                return;
            }

            RestoreGovernanceFromSave(s);
        }

        private void RestoreGovernanceFromSave(SaveState s)
        {
            // Resolve the saved nation by name.
            selectedNation = nations.Find(n => n.nationName == s.selectedNationName);
            if (selectedNation == null && nations.Count > 0) selectedNation = nations[0];

            currentTurn = s.currentTurn;

            // Rebuild bill queues: active = all bills minus the ones already passed.
            passedBills.Clear();
            activeBills = new List<PolicyBillSO>();
            foreach (var b in bills)
            {
                if (s.passedBillIds != null && s.passedBillIds.Contains(b.billId)) passedBills.Add(b);
                else activeBills.Add(b);
            }

            // Restore each subsystem from the serialized state.
            StatsManager.Instance.activeNation = selectedNation;
            StatsManager.Instance.RestoreFromSave(s);
            LegislativeManager.Instance.RestoreFromSave(s);
            CabinetManager.Instance.RestoreFromSave(s);
            LobbyManager.Instance.RestoreFromSave(s, influencers, lobbyists);

            currentPhase = GamePhase.Governance;
            OnPhaseChanged?.Invoke(currentPhase);
        }

        #endregion

        public void EndGovernanceTurn()
        {
            if (currentPhase != GamePhase.Governance) return;

            // Trigger monthly updates on active subsystems
            StatsManager.Instance.TickMonthlyStats();
            CabinetManager.Instance.TickCabinetMonthlyModifiers();
            LegislativeManager.Instance.TickMonthlyLegislature(StatsManager.Instance.approval);
            LobbyManager.Instance.TickMonthlyLobbyChecks();

            // Check Removal Condition: Lost all seats
            if (LegislativeManager.Instance.HasLostAllSeats())
            {
                TriggerRemovalFromOffice();
                return;
            }

            // MIDTERM ELECTIONS - YEAR 2, MONTH 12 (Turn 24)
            if (currentTurn == 24)
            {
                LegislativeManager.Instance.TriggerMidtermElections(StatsManager.Instance.approval);
            }

            // MINISTER INITIATIVE PITCHES (Turns 6, 15, 30, 42)
            if (currentTurn == 6 || currentTurn == 15 || currentTurn == 30 || currentTurn == 42)
            {
                TriggerRandomMinisterPitch();
            }

            // INFRASTRUCTURE & NATURAL RESOURCE DISCOVERY (Turns 10, 32)
            if (currentTurn == 10 || currentTurn == 32)
            {
                TriggerInfrastructureSelection();
            }

            // Increment Month
            currentTurn++;

            // Check Term End Condition (4 years = 48 months)
            if (currentTurn > 48)
            {
                TriggerTermSuccessVictory();
            }
            else
            {
                // Simulate and save cloud progress
                StartCoroutine(SimulateTurnCloudAutoSave());
            }

            OnTurnTicked?.Invoke();
        }

        private void TriggerRandomMinisterPitch()
        {
            var activeMinisters = CabinetManager.Instance.activeMinisters;
            if (activeMinisters.Count == 0) return;

            var minister = activeMinisters[UnityEngine.Random.Range(0, activeMinisters.Count)];
            string desc = "";
            Action<bool> callback = null;

            switch (minister.portfolio.ToLower())
            {
                case "finance":
                    desc = $"Finance Minister {minister.name} pitches a 'Special Economic Zone' in the coast. " +
                           $"Requires $100M treasury allocation. Offers: +15% starting Economy and +$15M ongoing tax yields, but causes local labor protests (-5% party loyalty).";
                    callback = (approved) =>
                    {
                        if (approved)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", -100f);
                            StatsManager.Instance.ApplyDirectModifier("economy", 15f);
                            StatsManager.Instance.ongoingMonthlyRevenue += 15f;
                            LegislativeManager.Instance.ModifyLoyalty(-5f);
                        }
                    };
                    break;

                case "interior":
                    desc = $"Interior Minister {minister.name} requests approval for a 'Federal Surveillance System' to stop riots. " +
                           $"Costs $80M. Offers: -20% insecurity, but outrages civil rights advocates (-12% public approval).";
                    callback = (approved) =>
                    {
                        if (approved)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", -80f);
                            StatsManager.Instance.ApplyDirectModifier("insecurity", -20f);
                            StatsManager.Instance.ApplyDirectModifier("approval", -12f);
                        }
                    };
                    break;

                case "foreign":
                    desc = $"Foreign Affairs Minister {minister.name} requests approval to dispatch diplomatic summits. " +
                           $"Costs $40M. Boosts diplomacy +15% and HDI +0.03, but drains Treasury.";
                    callback = (approved) =>
                    {
                        if (approved)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", -40f);
                            StatsManager.Instance.ApplyDirectModifier("diplomacy", 15f);
                            StatsManager.Instance.ApplyDirectModifier("hdi", 0.03f);
                        }
                    };
                    break;

                case "social":
                    desc = $"Social Minister {minister.name} pitches 'Literacy and Book Subsidies' in public institutions. " +
                           $"Costs $50M. Boosts education +15% and HDI +0.05, but reduces starting Economy by -4% due to paper subsidies.";
                    callback = (approved) =>
                    {
                        if (approved)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", -50f);
                            StatsManager.Instance.ApplyDirectModifier("education", 15f);
                            StatsManager.Instance.ApplyDirectModifier("hdi", 0.05f);
                            StatsManager.Instance.ApplyDirectModifier("economy", -4f);
                        }
                    };
                    break;
            }

            OnMinisterPitch?.Invoke(minister.name, minister.portfolio, desc, callback);
        }

        private void TriggerInfrastructureSelection()
        {
            OnInfrastructureProject?.Invoke((choiceIndex) =>
            {
                // Choice callback
                switch (choiceIndex)
                {
                    case 0: // Road Network
                        StatsManager.Instance.ApplyDirectModifier("treasury", -120f);
                        StatsManager.Instance.ApplyDirectModifier("economy", 12f);
                        StatsManager.Instance.ApplyDirectModifier("infrastructure", 15f);

                        // Discover iron ore
                        StatsManager.Instance.ongoingMonthlyRevenue += 25f; // Resource discovered!
                        Debug.Log("[RESOURCE] Discovered iron ore during road excavating! +$25M ongoing monthly revenue.");
                        break;

                    case 1: // Airport
                        StatsManager.Instance.ApplyDirectModifier("treasury", -180f);
                        StatsManager.Instance.ApplyDirectModifier("economy", 15f);
                        StatsManager.Instance.ApplyDirectModifier("diplomacy", 15f);
                        break;

                    case 2: // University
                        StatsManager.Instance.ApplyDirectModifier("treasury", -100f);
                        StatsManager.Instance.ApplyDirectModifier("education", 15f);
                        StatsManager.Instance.ApplyDirectModifier("employment", 8f);
                        StatsManager.Instance.tertiaryInstitutions += 1; // Increment tertiary institutions count over time
                        StatsManager.Instance.immigrationRate += 1.5f; // Triggers immigration
                        break;

                    case 3: // Power Grid
                        StatsManager.Instance.ApplyDirectModifier("treasury", -140f);
                        StatsManager.Instance.ApplyDirectModifier("infrastructure", 15f);
                        StatsManager.Instance.ApplyDirectModifier("stability", 10f);
                        break;
                }
            });
        }

        private IEnumerator SimulateTurnCloudAutoSave()
        {
            isSyncing = true;
            syncProgress = 0f;
            syncMessage = "Saving turn progress to server...";
            OnSyncStatusChanged?.Invoke(isSyncing, syncMessage, syncProgress);

            yield return new WaitForSeconds(0.4f);

            SaveState s = CaptureSaveState();
            // Persist to a real local save file (the "cloud" messaging above is cosmetic).
            SaveService.Save(s);
            string json = s.ToJson();
            Debug.Log($"[MOCK CLOUD AUTO-SAVE] Saved turn {currentTurn} to server. Size: {json.Length} bytes.");

            syncProgress = 1f;
            syncMessage = "Auto-save Synced";
            isSyncing = false;
            OnSyncStatusChanged?.Invoke(isSyncing, syncMessage, syncProgress);
        }

        private void TriggerRemovalFromOffice()
        {
            string message = "DEPOSED!\n\nYour party has lost all representation in the legislature. " +
                             "Without a single seat, you can no longer form a government, and have been " +
                             "removed from office. You must launch a new campaign to regain your political power.";

            TransitionToPhase(GamePhase.GameOver);
            OnGameOverTriggered?.Invoke(message);
        }

        private void TriggerTermSuccessVictory()
        {
            string message = "TERM COMPLETED!\n\nCongratulations, you successfully finished your 4-year democratic presidency!\n\n" +
                             $"Final National Scores:\n" +
                             $"- Public Approval: {StatsManager.Instance.approval:F0}%\n" +
                             $"- National GDP: ${StatsManager.Instance.gdp:F1} Billion\n" +
                             $"- Human Development Index (HDI): {StatsManager.Instance.hdi:F2}\n" +
                             $"- Treasury: ${StatsManager.Instance.treasury:F0}M\n\n" +
                             $"It is time for your re-election campaign to seek another term.";

            TransitionToPhase(GamePhase.GameOver);
            OnGameOverTriggered?.Invoke(message);
        }

        public void PassProposedBill(PolicyBillSO bill, bool usedExecutiveOrder)
        {
            activeBills.Remove(bill);
            passedBills.Add(bill);

            // Apply immediate effects
            StatsManager.Instance.ApplyDirectModifier("approval", bill.approvalEffect);
            StatsManager.Instance.ApplyDirectModifier("economy", bill.economyEffect);
            StatsManager.Instance.ApplyDirectModifier("stability", bill.stabilityEffect);
            StatsManager.Instance.ApplyDirectModifier("diplomacy", bill.diplomacyEffect);

            StatsManager.Instance.ApplyDirectModifier("gdp", bill.gdpEffect);
            StatsManager.Instance.ApplyDirectModifier("hdi", bill.hdiEffect);
            StatsManager.Instance.ApplyDirectModifier("insecurity", bill.insecurityEffect);
            StatsManager.Instance.ApplyDirectModifier("infrastructure", bill.infrastructureEffect);
            StatsManager.Instance.ApplyDirectModifier("employment", bill.employmentEffect);
            StatsManager.Instance.ApplyDirectModifier("education", bill.educationEffect);

            StatsManager.Instance.ApplyDirectModifier("treasury", -bill.cost);
            StatsManager.Instance.ApplyDirectModifier("treasury", bill.revenue);

            // Apply ongoing monthly modifiers
            StatsManager.Instance.ongoingMonthlyCost += bill.ongoingCost;
            StatsManager.Instance.ongoingMonthlyRevenue += bill.ongoingRevenue;

            if (usedExecutiveOrder)
            {
                LegislativeManager.Instance.BypassViaExecutiveOrder(bill);
            }

            OnTurnTicked?.Invoke();
        }
    }
}