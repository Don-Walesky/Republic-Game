using System;
using UnityEngine;
using Republic.Model;

namespace Republic.Core
{
    public class LegislativeManager : MonoBehaviour
    {
        public static LegislativeManager Instance { get; private set; }

        [Header("Chamber Seats")]
        public int mySenateSeats; // out of 100
        public int myHouseSeats;  // out of 435

        [Header("Party Loyalty (0-100)")]
        public float loyalty = 55f;
        public const float BestCaseLoyaltyCap = 68f; // Capped at 68% maximum per request

        [Header("Opposition AI Rival")]
        public string rivalLeaderName = "Senator Evelyn Cross";
        public float rivalInfluence = 40f; // 0-100 scale

        [Header("Chief of Staff")]
        public string chiefOfStaffName = "Thomas Finch";
        public int filteredRequestsCount = 0;

        // Mass defection state
        public bool isMassDefectionTriggered = false;

        // Events
        public event Action OnLegislatureUpdated;
        public event Action OnMassDefectionTriggered;
        public event Action<string> OnLegislativeLog;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void InitializeFromNation(NationSO nation)
        {
            mySenateSeats = nation.startingSenateSeats;
            myHouseSeats = nation.startingHouseSeats;
            loyalty = 50f; // starts lower
            rivalInfluence = 35f;
            filteredRequestsCount = 0;
            isMassDefectionTriggered = false;
            OnLegislatureUpdated?.Invoke();
        }

        public void RestoreFromSave(Republic.Model.SaveState s)
        {
            mySenateSeats = s.senateSeats;
            myHouseSeats = s.houseSeats;
            loyalty = Mathf.Clamp(s.legislatorLoyalty, 0f, BestCaseLoyaltyCap);
            rivalInfluence = s.rivalInfluence;
            filteredRequestsCount = s.filteredRequestsCount;
            isMassDefectionTriggered = s.isMassDefection;
            OnLegislatureUpdated?.Invoke();
        }

        public void TickMonthlyLegislature(float currentApproval)
        {
            // Loyalty drifts based on country's public Approval rating
            float drift = 0f;
            if (currentApproval > 55f)
            {
                drift = (currentApproval - 55f) * 0.04f; // slow boost
            }
            else if (currentApproval < 45f)
            {
                drift = (currentApproval - 45f) * 0.12f;  // faster drain
            }

            // Opposition AI rival capitalizes on low approval
            if (currentApproval < 40f)
            {
                rivalInfluence = Mathf.Clamp(rivalInfluence + 1.5f, 0f, 100f);
                drift -= rivalInfluence * 0.05f; // extra loyalty drain from rival's critiques
                if (UnityEngine.Random.value < 0.15f)
                {
                    OnLegislativeLog?.Invoke($"[OPPOSITION] Rival Leader {rivalLeaderName} launches attack ads criticizing your administration's failure! Rival influence grew.");
                }
            }
            else
            {
                rivalInfluence = Mathf.Clamp(rivalInfluence - 0.5f, 10f, 100f);
            }

            // Randomly pester the president for decisions/favors (filtered through Chief of Staff)
            if (UnityEngine.Random.value < 0.25f)
            {
                filteredRequestsCount++;
                TriggerLegislatorPesterDemand();
            }

            loyalty = Mathf.Clamp(loyalty + drift, 0f, BestCaseLoyaltyCap); // CAP AT 68% BEST CASE

            // Check for Mass Defection threshold (< 25% loyalty)
            if (loyalty < 25f && !isMassDefectionTriggered)
            {
                isMassDefectionTriggered = true;
                OnMassDefectionTriggered?.Invoke();
            }

            OnLegislatureUpdated?.Invoke();
        }

        private void TriggerLegislatorPesterDemand()
        {
            string[] demands = {
                "demanded corporate kickbacks for local district constructors.",
                "pestered for an immediate infrastructure earmark.",
                "demanded you appointment of a partisan judge to local circuit.",
                "pressured for special agribusiness tax cuts in the heartland."
            };

            string choice = demands[UnityEngine.Random.Range(0, demands.Length)];
            OnLegislativeLog?.Invoke($"[CHIEF OF STAFF] CoS {chiefOfStaffName} filtered a legislator request: A party whip {choice}");

            // legislators pestering can cause a tiny drop in loyalty if ignored (modeled in tick)
            loyalty = Mathf.Clamp(loyalty - 1f, 0f, BestCaseLoyaltyCap);
        }

        public void TriggerMidtermElections(float currentApproval)
        {
            OnLegislativeLog?.Invoke($"[MIDTERM ELECTION] Midterm election day has arrived! Evaluating your {currentApproval:F0}% approval rating against the opposition.");

            // Seats shift based on approval. Standard is 50% approval.
            float performanceFactor = (currentApproval - 45f) / 10f; // positive if approval > 45%

            int senateShift = Mathf.RoundToInt(performanceFactor * 3f + UnityEngine.Random.Range(-2, 3));
            int houseShift = Mathf.RoundToInt(performanceFactor * 15f + UnityEngine.Random.Range(-8, 9));

            int oldSenate = mySenateSeats;
            int oldHouse = myHouseSeats;

            ModifySeats(senateShift, houseShift);

            string outcome = $"MIDTERMS RESULTS: Senate: {oldSenate} -> {mySenateSeats} seats, House: {oldHouse} -> {myHouseSeats} seats.";
            if (senateShift >= 0 && houseShift >= 0)
            {
                OnLegislativeLog?.Invoke($"[ELECTION SUCCESS] Gained legislative backing due to popular mandate! {outcome}");
            }
            else
            {
                OnLegislativeLog?.Invoke($"[ELECTION FAILURE] Opposition rival Evelyn Cross captured critical swing seats! {outcome}");
            }
        }

        public float GetBillPassChanceSenate(PolicyBillSO bill)
        {
            float seatRatio = mySenateSeats / 100f;
            float baseChance = seatRatio * 100f;
            float loyaltyBonus = (loyalty - 40f) * 0.35f;
            // Opposition penalizes pass chance based on their influence
            float passChance = baseChance + loyaltyBonus + (50f - bill.difficultySenate) - (rivalInfluence * 0.15f);
            return Mathf.Clamp(passChance, 5f, 95f);
        }

        public float GetBillPassChanceHouse(PolicyBillSO bill)
        {
            float seatRatio = myHouseSeats / 435f;
            float baseChance = seatRatio * 100f;
            float loyaltyBonus = (loyalty - 40f) * 0.35f;
            float passChance = baseChance + loyaltyBonus + (50f - bill.difficultyHouse) - (rivalInfluence * 0.15f);
            return Mathf.Clamp(passChance, 5f, 95f);
        }

        public bool ProposeBillStandard(PolicyBillSO bill, out bool senatePassed, out bool housePassed)
        {
            float senateChance = GetBillPassChanceSenate(bill);
            float houseChance = GetBillPassChanceHouse(bill);

            float senateRoll = UnityEngine.Random.Range(0f, 100f);
            float houseRoll = UnityEngine.Random.Range(0f, 100f);

            senatePassed = senateRoll <= senateChance;
            housePassed = houseRoll <= houseChance;

            bool passed = senatePassed && housePassed;

            if (passed)
            {
                OnLegislativeLog?.Invoke($"Bill '{bill.billName}' successfully passed both chambers! (Senate: {senateChance:F0}%, House: {houseChance:F0}%)");
                ModifyLoyalty(3f);
            }
            else
            {
                string failedChambers = "";
                if (!senatePassed && !housePassed) failedChambers = "both the Senate and the House";
                else if (!senatePassed) failedChambers = "the Senate";
                else failedChambers = "the House of Representatives";

                OnLegislativeLog?.Invoke($"Bill '{bill.billName}' was defeated in {failedChambers}.");
                ModifyLoyalty(-2f);
            }

            OnLegislatureUpdated?.Invoke();
            return passed;
        }

        public void BypassViaExecutiveOrder(PolicyBillSO bill)
        {
            OnLegislativeLog?.Invoke($"Signed Executive Order to force '{bill.billName}' into law, bypassing both chambers.");
            ModifyLoyalty(-18f); // Heavy penalty
            OnLegislatureUpdated?.Invoke();
        }

        public void ModifyLoyalty(float amount)
        {
            loyalty = Mathf.Clamp(loyalty + amount, 0f, BestCaseLoyaltyCap); // Capped at 68% Best Case

            if (loyalty < 25f && !isMassDefectionTriggered)
            {
                isMassDefectionTriggered = true;
                OnMassDefectionTriggered?.Invoke();
            }

            OnLegislatureUpdated?.Invoke();
        }

        public void ModifySeats(int senateDelta, int houseDelta)
        {
            mySenateSeats = Mathf.Clamp(mySenateSeats + senateDelta, 0, 100);
            myHouseSeats = Mathf.Clamp(myHouseSeats + houseDelta, 0, 435);
            OnLegislatureUpdated?.Invoke();
        }

        public void ResolveDefectionPatronage()
        {
            StatsManager.Instance.ApplyDirectModifier("treasury", -150f);
            ModifyLoyalty(35f); // will cap at 68%
            isMassDefectionTriggered = false;
            OnLegislativeLog?.Invoke("Resolved Mass Defection crisis with deep patronage. Gained party loyalty but cost treasury.");
        }

        public void ResolveDefectionLetGo()
        {
            int senateLoss = Mathf.Max(1, Mathf.RoundToInt(mySenateSeats * 0.15f));
            int houseLoss = Mathf.Max(1, Mathf.RoundToInt(myHouseSeats * 0.15f));

            ModifySeats(-senateLoss, -houseLoss);
            loyalty = 45f;
            isMassDefectionTriggered = false;
            OnLegislativeLog?.Invoke($"Allowed legislators to defect. Lost {senateLoss} Senate seats and {houseLoss} House seats. Party loyalty reset.");
        }

        public void ResolveDefectionPurge()
        {
            int senateLoss = Mathf.Max(1, Mathf.RoundToInt(mySenateSeats * 0.05f));
            int houseLoss = Mathf.Max(1, Mathf.RoundToInt(myHouseSeats * 0.05f));

            ModifySeats(-senateLoss, -houseLoss);
            ModifyLoyalty(25f);

            StatsManager.Instance.ApplyDirectModifier("approval", -20f);
            StatsManager.Instance.ApplyDirectModifier("stability", -25f);

            isMassDefectionTriggered = false;
            OnLegislativeLog?.Invoke("Launched party purge. Removed disloyal members, regaining some loyalty but causing severe public disapproval and instability.");
        }

        public bool HasLostAllSeats()
        {
            return mySenateSeats <= 0 || myHouseSeats <= 0;
        }
    }
}