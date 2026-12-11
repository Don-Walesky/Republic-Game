using System;
using UnityEngine;
using Republic.Model;

namespace Republic.Core
{
    public class StatsManager : MonoBehaviour
    {
        public static StatsManager Instance { get; private set; }

        [Header("Active Nation Info")]
        public NationSO activeNation;

        [Header("Pillars (0-100)")]
        public float approval;
        public float economy;
        public float stability;
        public float diplomacy;

        [Header("Country Metrics")]
        public float gdp;            // Billion USD
        public float hdi;            // 0.0 to 1.0
        public float insecurity;     // 0-100
        public float infrastructure; // 0-100
        public float employment;     // 0-100
        public float education;      // 0-100

        [Header("Advanced Simulation Indices")]
        public int tertiaryInstitutions = 2; // tracked count
        public float corruption = 10f;       // 0-100 (backroom deals increase this, drives Insecurity)
        public float inflation = 4.5f;       // percentage (e.g. 4.5%)
        public float immigrationRate = 1.0f;  // net thousands/turn

        [Header("Budget & Treasury")]
        public float treasury;       // Million USD
        public float taxRate = 20f;  // Percentage
        public float publicSpending = 20f; // Percentage

        [Header("Loan System")]
        public float imfLoans = 0f;       // IMF Loan balance (Million USD)
        public float worldBankLoans = 0f; // World Bank Loan balance (Million USD)
        public float cbnLoans = 0f;       // Central Bank Loan balance (Million USD)

        [Header("Monthly Metrics ongoing offsets")]
        public float ongoingMonthlyCost = 0f;
        public float ongoingMonthlyRevenue = 0f;

        // Salary crisis flag
        public bool inSalaryCrisis = false;

        // Events
        public event Action OnSalaryCrisisTriggered;
        public event Action OnStatsUpdated;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void InitializeFromNation(NationSO nation)
        {
            activeNation = nation;

            // Stats start deliberately low for a challenging climb, but each nation's authored
            // values are SCALED (not flattened) so the three nations remain meaningfully different.
            // Higher-is-better pillars are scaled down; insecurity blends toward a hard baseline.
            approval = Mathf.Clamp(nation.startingApproval * 0.55f, 10f, 34f);
            economy = Mathf.Clamp(nation.startingEconomy * 0.50f, 10f, 34f);
            stability = Mathf.Clamp(nation.startingStability * 0.45f, 10f, 34f);
            diplomacy = Mathf.Clamp(nation.startingDiplomacy * 0.45f, 10f, 34f);

            gdp = nation.startingGDP;
            hdi = Mathf.Clamp(nation.startingHDI * 0.70f, 0.30f, 0.58f); // lower starting welfare, nation-dependent
            insecurity = Mathf.Clamp(Mathf.Lerp(nation.startingInsecurity, 62f, 0.45f), 35f, 85f); // elevated but nation-dependent
            infrastructure = Mathf.Clamp(nation.startingInfrastructure * 0.55f, 12f, 40f);
            employment = Mathf.Clamp(nation.startingEmployment * 0.80f, 40f, 78f);
            education = Mathf.Clamp(nation.startingEducation * 0.55f, 12f, 40f);

            tertiaryInstitutions = 2;
            corruption = 15f; // Baseline corruption
            inflation = 5.0f;
            immigrationRate = 1.0f;

            // Treasury starts strained, but a nation's authored wealth still carries through.
            treasury = Mathf.Clamp(nation.startingTreasury * 0.35f, 200f, 900f);
            taxRate = 22f;
            publicSpending = 18f;

            imfLoans = 0f;
            worldBankLoans = 0f;
            cbnLoans = 0f;

            ongoingMonthlyCost = 0f;
            ongoingMonthlyRevenue = 0f;
            inSalaryCrisis = false;

            OnStatsUpdated?.Invoke();
        }

        public void RestoreFromSave(Republic.Model.SaveState s)
        {
            approval = s.approval;
            economy = s.economy;
            stability = s.stability;
            diplomacy = s.diplomacy;

            gdp = s.gdp;
            hdi = s.hdi;
            insecurity = s.insecurity;
            infrastructure = s.infrastructure;
            employment = s.employment;
            education = s.education;

            tertiaryInstitutions = s.tertiaryInstitutions;
            corruption = s.corruption;
            inflation = s.inflation;
            immigrationRate = s.immigrationRate;

            treasury = s.treasury;
            taxRate = s.taxRate;
            publicSpending = s.publicSpending;
            imfLoans = s.imfLoans;
            worldBankLoans = s.worldBankLoans;
            cbnLoans = s.cbnLoans;
            ongoingMonthlyCost = s.ongoingMonthlyCost;
            ongoingMonthlyRevenue = s.ongoingMonthlyRevenue;
            inSalaryCrisis = s.inSalaryCrisis;

            OnStatsUpdated?.Invoke();
        }

        public float GetTotalActiveLoans()
        {
            return imfLoans + worldBankLoans + cbnLoans;
        }

        public float GetMaxLoanCapacity()
        {
            return gdp * 0.12f * 1000f; // reduced credit capacity (12% of GDP)
        }

        public float CalculateMonthlyRevenue()
        {
            float baseRev = gdp * (taxRate / 100f) * 12f;
            float employmentFactor = Mathf.Lerp(0.4f, 1.1f, employment / 100f);
            float resourceBonus = ongoingMonthlyRevenue;
            return (baseRev * employmentFactor) + resourceBonus;
        }

        public float CalculateMonthlyCost()
        {
            float baseCost = (publicSpending / 100f) * 1800f;
            // Interest rates differ: IMF (1%), World Bank (1.5% with welfare penalties), CBN (3% causing heavy inflation)
            float loanInterest = (imfLoans * 0.01f) + (worldBankLoans * 0.012f) + (cbnLoans * 0.025f);
            return baseCost + loanInterest + ongoingMonthlyCost;
        }

        public void TickMonthlyStats()
        {
            // 1. Financial Update
            float rev = CalculateMonthlyRevenue();
            float cost = CalculateMonthlyCost();
            float net = rev - cost;
            treasury += net;

            // Handle Deficit / Negative Treasury
            if (treasury < 0)
            {
                float needed = -treasury;
                float capacityRemaining = GetMaxLoanCapacity() - GetTotalActiveLoans();
                if (capacityRemaining > 0)
                {
                    // Default fallback: draw CBN loans
                    float loanDraw = Mathf.Min(Mathf.Ceil(needed / 50f) * 50f, capacityRemaining);
                    cbnLoans += loanDraw;
                    treasury += loanDraw;
                    inflation += loanDraw * 0.02f; // CBN printing raises inflation!
                    ongoingMonthlyCost += loanDraw * 0.01f;
                }

                if (treasury < 0)
                {
                    if (!inSalaryCrisis)
                    {
                        inSalaryCrisis = true;
                        OnSalaryCrisisTriggered?.Invoke();
                    }
                }
                else
                {
                    inSalaryCrisis = false;
                }
            }
            else
            {
                inSalaryCrisis = false;
            }

            // 2. Immigration Dynamics
            float stabilityFactor = (stability - 40f) * 0.05f;
            float hdiFactor = (hdi - 0.5f) * 4f;
            immigrationRate = Mathf.Clamp(stabilityFactor + hdiFactor, -3f, 5f); // negative is emigration

            // Immigration affects GDP size (more labor) but high migration drops short-term employment
            gdp += immigrationRate * 0.05f;
            employment = Mathf.Clamp(employment - immigrationRate * 0.15f, 40f, 98f);

            // 3. Corruption & Bribery Impacts
            float corruptionLeak = corruption * 0.03f;
            gdp = Mathf.Max(5f, gdp - corruptionLeak * 0.1f);
            treasury -= corruptionLeak * 10f; // leak millions to bribery leakages

            // Insecurity is highly driven by Corruption and Insecurity base
            float targetInsecurity = Mathf.Clamp((100f - employment) * 0.5f - (stability * 0.25f) + (corruption * 0.6f), 5f, 95f);
            insecurity = Mathf.MoveTowards(insecurity, targetInsecurity, 3f);

            // 4. Metric Drifts and Formula Interactions
            float taxPenalizer = Mathf.Max(0f, (taxRate - 22f) * 0.15f);
            float inflationPenalizer = Mathf.Max(0f, (inflation - 4f) * 0.12f);
            float gdpGrowth = (economy * 0.015f + infrastructure * 0.01f + tertiaryInstitutions * 0.5f - taxPenalizer - inflationPenalizer) * 0.008f;
            gdp += gdp * Mathf.Clamp(gdpGrowth, -0.06f, 0.06f);

            // Inflation naturally drifts down if economy is weak, or up if cbn printing is high
            inflation = Mathf.Clamp(inflation + (economy - 50f) * 0.02f, 1.5f, 25f);

            float targetEmployment = Mathf.Clamp(economy * 0.7f + infrastructure * 0.15f + (tertiaryInstitutions * 1.5f) - taxPenalizer * 12f, 45f, 98f);
            employment = Mathf.MoveTowards(employment, targetEmployment, 2f);

            float currentHdiTarget = (education * 0.35f + publicSpending * 0.35f + (100f - insecurity) * 0.15f + (tertiaryInstitutions * 3f)) / 100f;
            hdi = Mathf.MoveTowards(hdi, Mathf.Clamp(currentHdiTarget, 0.25f, 0.99f), 0.015f);

            float infraDrift = (publicSpending - 16f) * 0.12f;
            infrastructure = Mathf.Clamp(infrastructure + infraDrift, 10f, 100f);

            float eduDrift = (publicSpending - 18f) * 0.1f + (tertiaryInstitutions * 0.25f);
            education = Mathf.Clamp(education + eduDrift, 10f, 100f);

            // 5. Update the 4 core pillars (Very difficult to build, interdependent)
            float taxDiscontent = Mathf.Max(0f, (taxRate - 18f) * 1.8f);
            float corruptionDiscontent = corruption * 0.5f;
            float targetApproval = Mathf.Clamp(employment * 0.4f + (100f - insecurity) * 0.4f - taxDiscontent - corruptionDiscontent - (inflation * 1.2f), 5f, 100f);
            approval = Mathf.MoveTowards(approval, targetApproval, 2f);

            float targetEconomyValue = Mathf.Clamp(employment * 0.35f + infrastructure * 0.35f - insecurity * 0.25f + (100f - taxRate) * 0.1f - (inflation * 0.8f), 5f, 100f);
            economy = Mathf.MoveTowards(economy, targetEconomyValue, 2f);

            float salaryCrisisPenalty = inSalaryCrisis ? 35f : 0f;
            float corruptionInstability = corruption * 0.3f;
            float targetStabilityValue = Mathf.Clamp((100f - insecurity) * 0.6f + economy * 0.25f - salaryCrisisPenalty - corruptionInstability, 5f, 100f);
            stability = Mathf.MoveTowards(stability, targetStabilityValue, 2f);

            float targetDiplomacyValue = Mathf.Clamp(stability * 0.35f + economy * 0.25f + hdi * 25f - (corruption * 0.15f), 5f, 100f);
            diplomacy = Mathf.MoveTowards(diplomacy, targetDiplomacyValue, 1.5f);

            OnStatsUpdated?.Invoke();
        }

        public void RepayLoanBits(string loanType, float amount)
        {
            if (treasury < amount) return;

            if (loanType.Equals("imf", StringComparison.OrdinalIgnoreCase))
            {
                amount = Mathf.Min(amount, imfLoans);
                imfLoans -= amount;
                treasury -= amount;
            }
            else if (loanType.Equals("worldbank", StringComparison.OrdinalIgnoreCase))
            {
                amount = Mathf.Min(amount, worldBankLoans);
                worldBankLoans -= amount;
                treasury -= amount;
            }
            else if (loanType.Equals("cbn", StringComparison.OrdinalIgnoreCase))
            {
                amount = Mathf.Min(amount, cbnLoans);
                cbnLoans -= amount;
                treasury -= amount;
            }

            OnStatsUpdated?.Invoke();
        }

        public void ApplyDirectModifier(string pillarOrMetric, float amount)
        {
            switch (pillarOrMetric.ToLower())
            {
                case "approval": approval = Mathf.Clamp(approval + amount, 0f, 100f); break;
                case "economy": economy = Mathf.Clamp(economy + amount, 0f, 100f); break;
                case "stability": stability = Mathf.Clamp(stability + amount, 0f, 100f); break;
                case "diplomacy": diplomacy = Mathf.Clamp(diplomacy + amount, 0f, 100f); break;
                case "gdp": gdp = Mathf.Max(5f, gdp + amount); break;
                case "hdi": hdi = Mathf.Clamp(hdi + amount, 0.1f, 0.99f); break;
                case "insecurity": insecurity = Mathf.Clamp(insecurity + amount, 0f, 100f); break;
                case "infrastructure": infrastructure = Mathf.Clamp(infrastructure + amount, 0f, 100f); break;
                case "employment": employment = Mathf.Clamp(employment + amount, 10f, 100f); break;
                case "education": education = Mathf.Clamp(education + amount, 0f, 100f); break;
                case "treasury": treasury = Mathf.Max(-1000f, treasury + amount); break;
                case "corruption": corruption = Mathf.Clamp(corruption + amount, 0f, 100f); break;
                case "inflation": inflation = Mathf.Clamp(inflation + amount, 0f, 40f); break;
            }
            OnStatsUpdated?.Invoke();
        }
    }
}