using System;
using System.Collections.Generic;
using UnityEngine;

namespace Republic.Model
{
    [System.Serializable]
    public class SavedMinister
    {
        public string name;
        public string portfolio;
        public float efficiency;
        public float loyalty;
        public string politicalLean;
    }

    [System.Serializable]
    public class SaveState
    {
        [Header("System Info")]
        public string saveTime;
        public string currentPhase; // "MainMenu", "Campaign", "ElectionSync", "Governance", "GameOver"
        public string selectedNationName;

        [Header("Campaign Data")]
        public float campaignPolling;
        public float campaignFunding;
        public int campaignEndorsements;
        public float blocLabor;
        public float blocCapitalist;
        public float blocSenior;
        public float blocYouth;
        public List<string> publicPromiseIds = new List<string>();
        public List<string> secretAgreementIds = new List<string>();
        public List<string> lobbyistContractIds = new List<string>();

        [Header("Governance Stats")]
        public float approval;
        public float economy;
        public float stability;
        public float diplomacy;

        [Header("Governance Metrics")]
        public float gdp;
        public float hdi;
        public float insecurity;
        public float infrastructure;
        public float employment;
        public float education;

        [Header("Advanced Simulation Indices")]
        public int tertiaryInstitutions;
        public float corruption;
        public float inflation;
        public float immigrationRate;

        [Header("Finance")]
        public float treasury;
        public float taxRate;
        public float publicSpending;
        public float activeLoans; // total, kept for display/back-compat
        public float imfLoans;
        public float worldBankLoans;
        public float cbnLoans;
        public float ongoingMonthlyCost;
        public float ongoingMonthlyRevenue;
        public bool inSalaryCrisis;

        [Header("Legislative & Cabinet")]
        public int senateSeats;
        public int houseSeats;
        public float legislatorLoyalty;
        public float rivalInfluence;
        public int filteredRequestsCount;
        public bool isMassDefection;
        public List<SavedMinister> ministers = new List<SavedMinister>();

        [Header("Lobby Obligations")]
        public List<string> pendingPressureEventIds = new List<string>();

        [Header("Game Progress")]
        public int currentTurn; // 1 to 48 (4 years, 12 months each)
        public List<string> passedBillIds = new List<string>();

        public string ToJson()
        {
            saveTime = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss");
            return JsonUtility.ToJson(this, true);
        }

        public static SaveState FromJson(string json)
        {
            return JsonUtility.FromJson<SaveState>(json);
        }
    }
}