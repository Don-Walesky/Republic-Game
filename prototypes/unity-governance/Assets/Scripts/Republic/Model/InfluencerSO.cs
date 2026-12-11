using UnityEngine;

namespace Republic.Model
{
    [CreateAssetMenu(fileName = "NewInfluencer", menuName = "Republic/Influencer")]
    public class InfluencerSO : ScriptableObject
    {
        public string influencerName;
        public string title; // e.g. "Union Boss", "Business Tycoon"
        [TextArea(3, 5)]
        public string description;
        [TextArea(3, 5)]
        public string demandDescription;

        [Header("Campaign Rewards")]
        public float fundingReward = 150f; // in thousands/millions
        public float pollingReward = 5f; // base percentage increase

        [Header("Public Promise Effect (On starting Governance pillars)")]
        public float approvalEffect = 0f;
        public float economyEffect = 0f;
        public float stabilityEffect = 0f;
        public float diplomacyEffect = 0f;
        public float educationEffect = 0f;

        [Header("Counter-Offer Params")]
        [Range(0f, 1f)]
        public float counterSuccessChance = 0.5f;
        public float counterFundingReward = 75f;
        public float counterPollingReward = 2.5f;

        [Header("Gentlemen's Agreement (Secret Deal) Params")]
        public float secretFundingReward = 250f;
        [Range(0f, 1f)]
        public float scandalChance = 0.4f;
    }
}