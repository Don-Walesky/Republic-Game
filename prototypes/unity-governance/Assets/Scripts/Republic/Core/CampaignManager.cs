using System;
using System.Collections.Generic;
using UnityEngine;
using Republic.Model;

namespace Republic.Core
{
    public class CampaignManager : MonoBehaviour
    {
        public static CampaignManager Instance { get; private set; }

        [Header("Campaign Stats")]
        public float polling = 20f;       // Starting polling %
        public float funding = 100f;      // Starting funding in thousands
        public int endorsementsCount = 0;

        [Header("Voting Bloc Support (0-100)")]
        public float laborSupport = 30f;
        public float capitalistSupport = 30f;
        public float seniorSupport = 30f;
        public float youthSupport = 30f;

        [Header("Campaign Promises & Secret Deals")]
        public List<InfluencerSO> acceptedPublicPromises = new List<InfluencerSO>();
        public List<InfluencerSO> secretAgreementsStruck = new List<InfluencerSO>();
        public List<LobbyistSO> lobbyistContractsSigned = new List<LobbyistSO>();

        [Header("Influencer Queue")]
        public List<InfluencerSO> influencerQueue = new List<InfluencerSO>();
        public List<LobbyistSO> lobbyistQueue = new List<LobbyistSO>();

        // Active meeting
        public InfluencerSO activeInfluencer;
        public LobbyistSO activeLobbyist; // If meeting a lobbyist instead

        // Events
        public event Action OnCampaignUpdated;
        public event Action<string, bool> OnElectionFinished; // (message, won)
        public event Action<string> OnMeetingOutcome;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void ResetCampaign()
        {
            polling = 20f;
            funding = 100f;
            endorsementsCount = 0;

            laborSupport = 30f;
            capitalistSupport = 30f;
            seniorSupport = 30f;
            youthSupport = 30f;

            acceptedPublicPromises.Clear();
            secretAgreementsStruck.Clear();
            lobbyistContractsSigned.Clear();

            influencerQueue.Clear();
            lobbyistQueue.Clear();
            activeInfluencer = null;
            activeLobbyist = null;

            OnCampaignUpdated?.Invoke();
        }

        public void LoadCampaignMeetings(List<InfluencerSO> influencers, List<LobbyistSO> lobbyists)
        {
            ResetCampaign();
            influencerQueue.AddRange(influencers);
            lobbyistQueue.AddRange(lobbyists);

            SelectNextMeeting();
        }

        public void SelectNextMeeting()
        {
            activeInfluencer = null;
            activeLobbyist = null;

            if (influencerQueue.Count > 0 && (UnityEngine.Random.value > 0.3f || lobbyistQueue.Count == 0))
            {
                activeInfluencer = influencerQueue[0];
                influencerQueue.RemoveAt(0);
            }
            else if (lobbyistQueue.Count > 0)
            {
                activeLobbyist = lobbyistQueue[0];
                lobbyistQueue.RemoveAt(0);
            }

            OnCampaignUpdated?.Invoke();
        }

        // Influencer Meeting Actions
        public void HandleInfluencerAccept()
        {
            if (activeInfluencer == null) return;

            // Make public promise
            acceptedPublicPromises.Add(activeInfluencer);
            funding += activeInfluencer.fundingReward;
            polling += activeInfluencer.pollingReward;
            endorsementsCount++;

            // Adjust voting bloc support based on their title / category
            AdjustBlocSupport(activeInfluencer, 15f);

            OnMeetingOutcome?.Invoke($"You publicly accepted {activeInfluencer.influencerName}'s demands. This pledge is recorded and will affect your starting policies! (+${activeInfluencer.fundingReward}k Funding, +{activeInfluencer.pollingReward}% Polling)");
            SelectNextMeeting();
        }

        public void HandleInfluencerCounter()
        {
            if (activeInfluencer == null) return;

            float roll = UnityEngine.Random.value;
            bool success = roll <= activeInfluencer.counterSuccessChance;

            if (success)
            {
                funding += activeInfluencer.counterFundingReward;
                polling += activeInfluencer.counterPollingReward;
                AdjustBlocSupport(activeInfluencer, 8f);
                OnMeetingOutcome?.Invoke($"Counter-offer successful! {activeInfluencer.influencerName} accepted your compromise. (+${activeInfluencer.counterFundingReward}k Funding, +{activeInfluencer.counterPollingReward}% Polling, no policy binding)");
            }
            else
            {
                polling = Mathf.Max(0f, polling - 3f);
                AdjustBlocSupport(activeInfluencer, -8f);
                OnMeetingOutcome?.Invoke($"Counter-offer failed! {activeInfluencer.influencerName} walked away insulted. (-3% Polling)");
            }

            SelectNextMeeting();
        }

        public void HandleInfluencerSecretDeal()
        {
            if (activeInfluencer == null) return;

            // Struck gentlemen's agreement (Secret)
            secretAgreementsStruck.Add(activeInfluencer);
            funding += activeInfluencer.secretFundingReward;
            polling += activeInfluencer.pollingReward * 1.5f; // higher immediate polling because of silent backing

            AdjustBlocSupport(activeInfluencer, 10f);

            OnMeetingOutcome?.Invoke($"Struck a backroom gentlemen's agreement with {activeInfluencer.influencerName}. Gained deep private support (+${activeInfluencer.secretFundingReward}k Funding, +{activeInfluencer.pollingReward * 1.5f}% Polling), but scandal risk increases!");
            SelectNextMeeting();
        }

        public void HandleInfluencerDecline()
        {
            if (activeInfluencer == null) return;

            polling = Mathf.Max(0f, polling - 1f);
            AdjustBlocSupport(activeInfluencer, -5f);

            OnMeetingOutcome?.Invoke($"Declined {activeInfluencer.influencerName}'s proposal. Hand remains clean, but lost potential support.");
            SelectNextMeeting();
        }

        // Lobbyist Meeting Actions
        public void HandleLobbyistAccept()
        {
            if (activeLobbyist == null) return;

            lobbyistContractsSigned.Add(activeLobbyist);
            funding += activeLobbyist.campaignFunding;
            polling += 4f; // Lobbyist money helps buy ad slots

            // Capitalist support increases, Labor decreases
            capitalistSupport = Mathf.Clamp(capitalistSupport + 15f, 0f, 100f);
            laborSupport = Mathf.Clamp(laborSupport - 5f, 0f, 100f);

            OnMeetingOutcome?.Invoke($"Signed campaign sponsorship contract with {activeLobbyist.lobbyistName}! Gained massive campaign funding (+${activeLobbyist.campaignFunding}k Funding, +4% Polling). They will expect favors once you are in office.");
            SelectNextMeeting();
        }

        public void HandleLobbyistDecline()
        {
            if (activeLobbyist == null) return;

            capitalistSupport = Mathf.Clamp(capitalistSupport - 5f, 0f, 100f);
            OnMeetingOutcome?.Invoke($"Declined sponsorship from {activeLobbyist.lobbyistName}. Resulted in zero obligations.");
            SelectNextMeeting();
        }

        private void AdjustBlocSupport(InfluencerSO influencer, float amount)
        {
            string t = influencer.title.ToLower();
            if (t.Contains("union") || t.Contains("farmer") || t.Contains("labor"))
            {
                laborSupport = Mathf.Clamp(laborSupport + amount, 0f, 100f);
                capitalistSupport = Mathf.Clamp(capitalistSupport - (amount * 0.5f), 0f, 100f);
            }
            else if (t.Contains("tycoon") || t.Contains("ceo") || t.Contains("business"))
            {
                capitalistSupport = Mathf.Clamp(capitalistSupport + amount, 0f, 100f);
                laborSupport = Mathf.Clamp(laborSupport - (amount * 0.5f), 0f, 100f);
            }
            else if (t.Contains("senior") || t.Contains("faith"))
            {
                seniorSupport = Mathf.Clamp(seniorSupport + amount, 0f, 100f);
                youthSupport = Mathf.Clamp(youthSupport - (amount * 0.3f), 0f, 100f);
            }
            else if (t.Contains("climate") || t.Contains("celebrity") || t.Contains("civil"))
            {
                youthSupport = Mathf.Clamp(youthSupport + amount, 0f, 100f);
                seniorSupport = Mathf.Clamp(seniorSupport - (amount * 0.3f), 0f, 100f);
            }
            OnCampaignUpdated?.Invoke();
        }

        public float CalculateFinalPolling()
        {
            // Convert Funding to Polling Bonus: $50k funding = +1% polling, up to max +15%
            float fundingBonus = Mathf.Min(funding / 50f, 15f);

            // Average voting bloc support also feeds into polling
            float blocAverage = (laborSupport + capitalistSupport + seniorSupport + youthSupport) / 4f;
            float blocBonus = (blocAverage - 30f) * 0.3f; // bonus if avg support is above 30%

            return Mathf.Clamp(polling + fundingBonus + blocBonus, 0f, 100f);
        }

        public void RunElectionNight()
        {
            float finalVote = CalculateFinalPolling();
            bool won = finalVote >= 50f;

            string msg = $"ELECTION RESULTS:\n\nYour campaign achieved {finalVote:F1}% of the national vote (Goal: 50%+).\n\n";
            if (won)
            {
                msg += "CONGRATULATIONS! You have been elected President! Your term begins now. Your campaign promises have been integrated into your administration's starting directives.";
            }
            else
            {
                msg += "DEFEAT! Your campaign failed to reach the 50% voting threshold. The opposition party has formed a government. You must try again in the next cycle.";
            }

            OnElectionFinished?.Invoke(msg, won);
        }
    }
}