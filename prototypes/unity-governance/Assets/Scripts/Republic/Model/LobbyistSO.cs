using UnityEngine;

namespace Republic.Model
{
    [CreateAssetMenu(fileName = "NewLobbyist", menuName = "Republic/Lobbyist")]
    public class LobbyistSO : ScriptableObject
    {
        public string lobbyistName; // e.g. "Defense Contractors", "Pharma Alliance"
        [TextArea(3, 5)]
        public string description;
        [TextArea(3, 5)]
        public string campaignDemand;

        [Header("Campaign Sponsorship")]
        public float campaignFunding = 300f; // very high funding

        [Header("Ongoing Obligation (Pressure Event during Governance)")]
        [TextArea(2, 4)]
        public string obligationDescription;
        public string pressureEventId; // linked event id to trigger
    }
}