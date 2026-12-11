using UnityEngine;

namespace Republic.Model
{
    [CreateAssetMenu(fileName = "NewPolicyBill", menuName = "Republic/PolicyBill")]
    public class PolicyBillSO : ScriptableObject
    {
        public string billId;
        public string billName;
        [TextArea(3, 5)]
        public string description;

        [Header("Pillar Modifiers (On Pass)")]
        public float approvalEffect = 0f;
        public float economyEffect = 0f;
        public float stabilityEffect = 0f;
        public float diplomacyEffect = 0f;

        [Header("Metric Modifiers (On Pass)")]
        public float gdpEffect = 0f;
        public float hdiEffect = 0f;
        public float insecurityEffect = 0f;
        public float infrastructureEffect = 0f;
        public float employmentEffect = 0f;
        public float educationEffect = 0f;

        [Header("Treasury / Turn Impact")]
        public float cost = 0f;      // immediate cost (Million USD)
        public float revenue = 0f;   // immediate revenue (Million USD)
        public float ongoingCost = 0f; // per-month cost
        public float ongoingRevenue = 0f; // per-month revenue

        [Header("Legislative Pass Difficulty (Base support needed)")]
        [Range(0f, 100f)]
        public float difficultySenate = 50f; // base percentage of senators needed
        [Range(0f, 100f)]
        public float difficultyHouse = 50f;  // base percentage of representatives needed
    }
}