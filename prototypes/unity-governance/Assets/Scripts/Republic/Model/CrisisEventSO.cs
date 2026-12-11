using UnityEngine;

namespace Republic.Model
{
    [CreateAssetMenu(fileName = "NewCrisisEvent", menuName = "Republic/CrisisEvent")]
    public class CrisisEventSO : ScriptableObject
    {
        public string eventId;
        public string title;
        [TextArea(4, 6)]
        public string description;

        [Header("Option 1")]
        public string option1Text;
        [TextArea(2, 4)]
        public string option1OutcomeText;
        public float option1ApprovalChange;
        public float option1EconomyChange;
        public float option1StabilityChange;
        public float option1DiplomacyChange;
        public float option1TreasuryChange;
        public float option1LoyaltyChange;

        [Header("Option 2")]
        public string option2Text;
        [TextArea(2, 4)]
        public string option2OutcomeText;
        public float option2ApprovalChange;
        public float option2EconomyChange;
        public float option2StabilityChange;
        public float option2DiplomacyChange;
        public float option2TreasuryChange;
        public float option2LoyaltyChange;
    }
}