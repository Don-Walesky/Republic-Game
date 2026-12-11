using System;
using System.Collections.Generic;
using UnityEngine;

namespace Republic.Core
{
    [System.Serializable]
    public class Minister
    {
        public string name;
        public string portfolio; // "Finance", "Interior", "Foreign", "Social"
        public float efficiency; // 0-100
        public float loyalty;    // 0-100
        public string politicalLean; // "Capitalist", "Labor", "Technocrat"

        public Minister(string name, string portfolio, float efficiency, float loyalty, string politicalLean)
        {
            this.name = name;
            this.portfolio = portfolio;
            this.efficiency = efficiency;
            this.loyalty = loyalty;
            this.politicalLean = politicalLean;
        }
    }

    public class CabinetManager : MonoBehaviour
    {
        public static CabinetManager Instance { get; private set; }

        [Header("Active Ministers")]
        public List<Minister> activeMinisters = new List<Minister>();

        [Header("Available Candidates")]
        public List<Minister> candidates = new List<Minister>();

        // Events
        public event Action OnCabinetUpdated;
        public event Action<string> OnCabinetLog;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void InitializeCabinet()
        {
            activeMinisters.Clear();
            candidates.Clear();

            // Setup default ministers
            activeMinisters.Add(new Minister("Alexander Vance", "Finance", 55f, 75f, "Capitalist"));
            activeMinisters.Add(new Minister("Elena Rostova", "Interior", 60f, 80f, "Technocrat"));
            activeMinisters.Add(new Minister("Marcus Sterling", "Foreign", 50f, 65f, "Capitalist"));
            activeMinisters.Add(new Minister("Sarah Jenkins", "Social", 65f, 70f, "Labor"));

            GenerateCandidates(5);

            OnCabinetUpdated?.Invoke();
        }

        public void RestoreFromSave(Republic.Model.SaveState s)
        {
            activeMinisters.Clear();
            candidates.Clear();

            if (s.ministers != null)
            {
                foreach (var sm in s.ministers)
                {
                    activeMinisters.Add(new Minister(sm.name, sm.portfolio, sm.efficiency, sm.loyalty, sm.politicalLean));
                }
            }

            GenerateCandidates(5); // Repopulate a fresh candidate pool (candidates are not persisted)
            OnCabinetUpdated?.Invoke();
        }

        public void GenerateCandidates(int count)
        {
            string[] firstNames = { "James", "Diana", "Robert", "Clara", "David", "Sophia", "Thomas", "Mia", "Arthur", "Chloe" };
            string[] lastNames = { "Hale", "Dupont", "Chen", "Kovacs", "O'Connor", "Miller", "Sato", "Lombardi", "Addison", "Brooks" };
            string[] portfolios = { "Finance", "Interior", "Foreign", "Social" };
            string[] leans = { "Capitalist", "Labor", "Technocrat" };

            for (int i = 0; i < count; i++)
            {
                string name = firstNames[UnityEngine.Random.Range(0, firstNames.Length)] + " " + lastNames[UnityEngine.Random.Range(0, lastNames.Length)];
                string portfolio = portfolios[UnityEngine.Random.Range(0, portfolios.Length)];
                float efficiency = UnityEngine.Random.Range(40f, 85f);
                float loyalty = UnityEngine.Random.Range(50f, 90f);
                string lean = leans[UnityEngine.Random.Range(0, leans.Length)];

                candidates.Add(new Minister(name, portfolio, efficiency, loyalty, lean));
            }
        }

        public Minister GetMinisterOfPortfolio(string portfolio)
        {
            return activeMinisters.Find(m => m.portfolio.Equals(portfolio, StringComparison.OrdinalIgnoreCase));
        }

        public void AppointMinister(Minister candidate)
        {
            // Sack current minister in this portfolio if exists
            Minister current = GetMinisterOfPortfolio(candidate.portfolio);
            if (current != null)
            {
                activeMinisters.Remove(current);
                OnCabinetLog?.Invoke($"Sacked {current.name} from the Ministry of {candidate.portfolio}.");
                // Penalty to party loyalty
                LegislativeManager.Instance.ModifyLoyalty(-4f);
            }

            // Appoint new
            activeMinisters.Add(candidate);
            candidates.Remove(candidate);
            GenerateCandidates(1); // Keep candidate list populated

            OnCabinetLog?.Invoke($"Appointed {candidate.name} as the new Minister of {candidate.portfolio}.");
            OnCabinetUpdated?.Invoke();
        }

        public void SackMinister(string portfolio)
        {
            Minister current = GetMinisterOfPortfolio(portfolio);
            if (current != null)
            {
                activeMinisters.Remove(current);
                OnCabinetLog?.Invoke($"Sacked {current.name} from the Ministry of {portfolio}. Portfolio is now vacant!");
                LegislativeManager.Instance.ModifyLoyalty(-4f);
                OnCabinetUpdated?.Invoke();
            }
        }

        public void TickCabinetMonthlyModifiers()
        {
            // Apply bonuses or penalties to country stats based on minister efficiency
            foreach (var m in activeMinisters)
            {
                float factor = (m.efficiency - 50f) * 0.05f; // e.g., efficiency 70 gives (70-50)*0.05 = +1.0 units per month. efficiency 30 gives -1.0.

                switch (m.portfolio.ToLower())
                {
                    case "finance":
                        StatsManager.Instance.ApplyDirectModifier("economy", factor);
                        break;
                    case "interior":
                        // High efficiency decreases insecurity
                        StatsManager.Instance.ApplyDirectModifier("insecurity", -factor * 0.5f);
                        StatsManager.Instance.ApplyDirectModifier("stability", factor * 0.5f);
                        break;
                    case "foreign":
                        StatsManager.Instance.ApplyDirectModifier("diplomacy", factor);
                        break;
                    case "social":
                        StatsManager.Instance.ApplyDirectModifier("hdi", factor * 0.002f);
                        StatsManager.Instance.ApplyDirectModifier("approval", factor * 0.5f);
                        break;
                }

                // Loyalty drift: disloyal ministers slowly become more disloyal if approval is low
                float approval = StatsManager.Instance.approval;
                if (approval < 40f)
                {
                    m.loyalty = Mathf.Max(0f, m.loyalty - 1f);
                }
                else if (approval > 65f)
                {
                    m.loyalty = Mathf.Min(100f, m.loyalty + 0.5f);
                }
            }

            OnCabinetUpdated?.Invoke();
        }
    }
}