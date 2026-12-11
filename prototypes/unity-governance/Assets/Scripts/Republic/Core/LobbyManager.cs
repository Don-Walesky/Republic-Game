using System;
using System.Collections.Generic;
using UnityEngine;
using Republic.Model;

namespace Republic.Core
{
    public class LobbyManager : MonoBehaviour
    {
        public static LobbyManager Instance { get; private set; }

        [Header("Active Campaign Deals")]
        public List<LobbyistSO> activeSponsorships = new List<LobbyistSO>();
        public List<InfluencerSO> secretAgreements = new List<InfluencerSO>();

        [Header("Ongoing Obligations")]
        public List<string> pendingPressureEventIds = new List<string>();

        // Events
        public event Action<string, Action<bool>> OnPressureEventTriggered; // (title, callback)
        public event Action<string> OnScandalTriggered;
        public event Action OnLobbyUpdated;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void LoadDeals(List<LobbyistSO> sponsorships, List<InfluencerSO> secrets)
        {
            activeSponsorships.Clear();
            secretAgreements.Clear();
            pendingPressureEventIds.Clear();

            activeSponsorships.AddRange(sponsorships);
            secretAgreements.AddRange(secrets);

            foreach (var s in activeSponsorships)
            {
                pendingPressureEventIds.Add(s.pressureEventId);
            }

            OnLobbyUpdated?.Invoke();
        }

        public void RestoreFromSave(Republic.Model.SaveState s, List<InfluencerSO> allInfluencers, List<LobbyistSO> allLobbyists)
        {
            activeSponsorships.Clear();
            secretAgreements.Clear();
            pendingPressureEventIds.Clear();

            if (s.lobbyistContractIds != null)
            {
                foreach (var name in s.lobbyistContractIds)
                {
                    var lob = allLobbyists.Find(l => l.lobbyistName == name);
                    if (lob != null) activeSponsorships.Add(lob);
                }
            }

            if (s.secretAgreementIds != null)
            {
                foreach (var name in s.secretAgreementIds)
                {
                    var inf = allInfluencers.Find(i => i.influencerName == name);
                    if (inf != null) secretAgreements.Add(inf);
                }
            }

            if (s.pendingPressureEventIds != null)
            {
                pendingPressureEventIds.AddRange(s.pendingPressureEventIds);
            }

            OnLobbyUpdated?.Invoke();
        }

        public void TickMonthlyLobbyChecks()
        {
            // 1. Scandal Check (Gentlemen's Agreements)
            if (secretAgreements.Count > 0)
            {
                // 10% chance per secret deal that a scandal triggers
                float scandalChance = secretAgreements.Count * 0.10f;
                if (UnityEngine.Random.value < scandalChance)
                {
                    // Trigger a scandal
                    int index = UnityEngine.Random.Range(0, secretAgreements.Count);
                    InfluencerSO deal = secretAgreements[index];
                    secretAgreements.RemoveAt(index); // Once exposed, it's resolved

                    TriggerScandal(deal);
                    return; // Prevent triggering multiple events in a single turn
                }
            }

            // 2. Lobbyist Pressure Event Check
            if (pendingPressureEventIds.Count > 0 && UnityEngine.Random.value < 0.20f)
            {
                string eventId = pendingPressureEventIds[UnityEngine.Random.Range(0, pendingPressureEventIds.Count)];
                TriggerPressureEvent(eventId);
            }
        }

        private void TriggerScandal(InfluencerSO deal)
        {
            string message = $"SCANDAL EXPOSED!\n\nDetails of your backroom Gentlemen's Agreement with {deal.influencerName} ({deal.title}) have been leaked to the press.\n\n" +
                             $"The public is outraged by the collusion, and party members are reeling. " +
                             $"Public Approval has plummeted and Party Loyalty has fractured!";

            // Heavy penalties
            StatsManager.Instance.ApplyDirectModifier("approval", -20f);
            StatsManager.Instance.ApplyDirectModifier("stability", -15f);
            LegislativeManager.Instance.ModifyLoyalty(-25f);

            OnScandalTriggered?.Invoke(message);
            OnLobbyUpdated?.Invoke();
        }

        private void TriggerPressureEvent(string eventId)
        {
            pendingPressureEventIds.Remove(eventId); // Dequeue this event

            // Determine which pressure event to construct dynamically
            string title = "";
            string desc = "";
            Action<bool> resolutionCallback = null;

            switch (eventId.ToLower())
            {
                case "pharma_alliance":
                    title = "Pharma Patent Extension Lobby";
                    desc = "The Pharma Alliance demands you extend drug patents by 10 years, restricting cheaper generic competition. " +
                           "This was an unwritten condition of your campaign sponsorship.\n\n" +
                           "Accepting will enrich your campaign backers (+ Treasury) but severely harm public healthcare (Approval & HDI).\n" +
                           "Refusing will anger the Alliance (they will fund opposition ads, dropping Party Loyalty).";
                    resolutionCallback = (accepted) =>
                    {
                        if (accepted)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", 80f);
                            StatsManager.Instance.ApplyDirectModifier("approval", -15f);
                            StatsManager.Instance.ApplyDirectModifier("hdi", -0.05f);
                            LegislativeManager.Instance.ModifyLoyalty(5f);
                        }
                        else
                        {
                            LegislativeManager.Instance.ModifyLoyalty(-18f);
                            StatsManager.Instance.ApplyDirectModifier("approval", -5f);
                        }
                    };
                    break;

                case "defense_contractors":
                    title = "Defense Contractor Procurement";
                    desc = "Defense Contractors demand you sign a massive new aircraft carrier defense procurement contract.\n\n" +
                           "Accepting will drain the Treasury (- Cost) but heavily boost stability and local factory jobs (+ Stability & Employment).\n" +
                           "Refusing will cause contractors to leak a story that you are weak on national security (- Stability & Party Loyalty).";
                    resolutionCallback = (accepted) =>
                    {
                        if (accepted)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", -120f);
                            StatsManager.Instance.ApplyDirectModifier("stability", 15f);
                            StatsManager.Instance.ApplyDirectModifier("employment", 5f);
                            LegislativeManager.Instance.ModifyLoyalty(5f);
                        }
                        else
                        {
                            StatsManager.Instance.ApplyDirectModifier("stability", -15f);
                            LegislativeManager.Instance.ModifyLoyalty(-15f);
                        }
                    };
                    break;

                case "wall_street":
                    title = "Wall Street Deregulation Demand";
                    desc = "Wall Street Group demands you roll back financial compliance laws, easing capital restrictions.\n\n" +
                           "Accepting will boost the short-term market (+ Economy) but heavily risk security if a market crash happens (- Stability & Approval).\n" +
                           "Refusing will cause a market correction as they withdraw short-term capital (- Economy).";
                    resolutionCallback = (accepted) =>
                    {
                        if (accepted)
                        {
                            StatsManager.Instance.ApplyDirectModifier("economy", 15f);
                            StatsManager.Instance.ApplyDirectModifier("stability", -12f);
                            StatsManager.Instance.ApplyDirectModifier("approval", -8f);
                        }
                        else
                        {
                            StatsManager.Instance.ApplyDirectModifier("economy", -12f);
                            LegislativeManager.Instance.ModifyLoyalty(-5f);
                        }
                    };
                    break;

                case "energy_producers":
                    title = "Oil Drilling Licensing Request";
                    desc = "The Energy Producers lobbying firm demands you open national wildlife reserves to oil drilling licensing.\n\n" +
                           "Accepting generates immediate licensing fees (+ Treasury) and boosts local fuel supply (+ Economy), but outrages environmental groups (- Approval).\n" +
                           "Refusing blocks fuel expansion, causing energy prices to tick upwards (- Economy & - Approval).";
                    resolutionCallback = (accepted) =>
                    {
                        if (accepted)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", 90f);
                            StatsManager.Instance.ApplyDirectModifier("economy", 8f);
                            StatsManager.Instance.ApplyDirectModifier("approval", -12f);
                        }
                        else
                        {
                            StatsManager.Instance.ApplyDirectModifier("economy", -8f);
                            StatsManager.Instance.ApplyDirectModifier("approval", -4f);
                        }
                    };
                    break;

                default:
                    // Fallback generic pressure
                    title = "Special Interest Demand";
                    desc = "Lobbyists are putting pressure on your administration to grant tax exemptions for industrial agribusiness.\n\n" +
                           "Accepting increases corporate investment but hurts family farms and public budget.\n" +
                           "Refusing hurts corporate donations.";
                    resolutionCallback = (accepted) =>
                    {
                        if (accepted)
                        {
                            StatsManager.Instance.ApplyDirectModifier("treasury", 40f);
                            StatsManager.Instance.ApplyDirectModifier("economy", 5f);
                            StatsManager.Instance.ApplyDirectModifier("approval", -5f);
                        }
                        else
                        {
                            LegislativeManager.Instance.ModifyLoyalty(-10f);
                        }
                    };
                    break;
            }

            OnPressureEventTriggered?.Invoke(desc, resolutionCallback);
            OnLobbyUpdated?.Invoke();
        }

        public void TriggerCheatScandal()
        {
            if (secretAgreements.Count > 0)
            {
                int index = UnityEngine.Random.Range(0, secretAgreements.Count);
                InfluencerSO deal = secretAgreements[index];
                secretAgreements.RemoveAt(index);
                TriggerScandal(deal);
            }
            else
            {
                // Create a mock secret deal to expose
                InfluencerSO mockDeal = ScriptableObject.CreateInstance<InfluencerSO>();
                mockDeal.influencerName = "Tycoon Rupert";
                mockDeal.title = "Media Baron";
                TriggerScandal(mockDeal);
            }
        }
    }
}