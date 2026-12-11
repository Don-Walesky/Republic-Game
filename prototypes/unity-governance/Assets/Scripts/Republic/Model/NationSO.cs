using UnityEngine;

namespace Republic.Model
{
    [CreateAssetMenu(fileName = "NewNation", menuName = "Republic/Nation")]
    public class NationSO : ScriptableObject
    {
        public string nationName;
        [TextArea(3, 5)]
        public string description;

        [Header("Pillars (0-100)")]
        public float startingApproval = 50f;
        public float startingEconomy = 50f;
        public float startingStability = 50f;
        public float startingDiplomacy = 50f;

        [Header("Country Metrics")]
        public float startingGDP = 100f; // in Billion USD
        public float startingHDI = 0.65f; // 0.0 - 1.0
        public float startingInsecurity = 30f; // 0-100
        public float startingInfrastructure = 40f; // 0-100
        public float startingEmployment = 85f; // 0-100 (employment rate)
        public float startingEducation = 50f; // 0-100

        [Header("Finance")]
        public float startingTreasury = 1000f; // in Million USD

        [Header("Currency (Forex)")]
        public string currencyName = "Credit";
        public string currencyCode = "CRD";
        // Local currency units per 1 Global Reserve Credit (GRC) at neutral strength (50).
        // Higher base = a structurally weaker/cheaper currency.
        public float baseExchangeRate = 1f;

        [Header("Legislative Seats")]
        public int startingSenateSeats = 45; // out of 100
        public int startingHouseSeats = 180; // out of 435
    }
}