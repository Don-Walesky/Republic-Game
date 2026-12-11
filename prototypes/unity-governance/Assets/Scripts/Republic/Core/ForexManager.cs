using System;
using System.Collections.Generic;
using UnityEngine;
using Republic.Model;

namespace Republic.Core
{
    /// <summary>
    /// Owns the player nation's currency and its floating exchange rate against a shared
    /// "Global Reserve Credit" (GRC) benchmark. Currency strength is derived from the nation's
    /// economic performance (economy, stability, employment, inflation, treasury, debt).
    ///
    /// In single-player this floats against a neutral benchmark. In multiplayer (a later phase),
    /// an authoritative backend will aggregate every player's indices to set the shared market;
    /// the strength/prosperity outputs here are designed to be that common denominator.
    /// </summary>
    public class ForexManager : MonoBehaviour
    {
        public static ForexManager Instance { get; private set; }

        public const string ReserveCurrencyName = "Global Reserve Credit";
        public const string ReserveCurrencyCode = "GRC";

        [Header("Active Currency")]
        public string currencyName = "Credit";
        public string currencyCode = "CRD";
        public float baseExchangeRate = 1f; // local units per 1 GRC at neutral strength (50)

        [Header("Live Forex State")]
        public float strengthIndex = 50f;     // 0-100 composite of economic performance
        public float exchangeRate = 1f;       // local currency units per 1 GRC (higher = weaker)
        public float previousExchangeRate = 1f;

        [Header("History")]
        public List<float> rateHistory = new List<float>();

        public event Action OnForexUpdated;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        public void InitializeFromNation(NationSO nation)
        {
            currencyName = string.IsNullOrEmpty(nation.currencyName) ? "Credit" : nation.currencyName;
            currencyCode = string.IsNullOrEmpty(nation.currencyCode) ? "CRD" : nation.currencyCode;
            baseExchangeRate = nation.baseExchangeRate <= 0f ? 1f : nation.baseExchangeRate;

            strengthIndex = ComputeStrengthIndex();
            exchangeRate = RateFromStrength(strengthIndex);
            previousExchangeRate = exchangeRate;

            rateHistory.Clear();
            rateHistory.Add(exchangeRate);

            OnForexUpdated?.Invoke();
        }

        /// <summary>Composite 0-100 economic strength index that drives the exchange rate.</summary>
        public float ComputeStrengthIndex()
        {
            var s = StatsManager.Instance;
            if (s == null) return 50f;

            float inflationScore = Mathf.Clamp(100f - (s.inflation - 2f) * 8f, 0f, 100f);
            float treasuryScore = Mathf.Clamp(s.treasury / 20f, 0f, 100f);            // ~2000M -> 100
            float debtScore = Mathf.Clamp(100f - (s.GetTotalActiveLoans() / 30f), 0f, 100f);

            float strength =
                s.economy * 0.28f +
                s.stability * 0.18f +
                s.employment * 0.16f +
                inflationScore * 0.16f +
                treasuryScore * 0.12f +
                debtScore * 0.10f;

            return Mathf.Clamp(strength, 3f, 100f);
        }

        private float RateFromStrength(float strength)
        {
            // At strength 50 the rate equals the nation's base. A stronger economy means fewer
            // local units are needed to buy 1 GRC (an appreciating currency).
            return baseExchangeRate * (50f / Mathf.Clamp(strength, 3f, 100f));
        }

        public void TickMonthlyForex()
        {
            previousExchangeRate = exchangeRate;

            float targetStrength = ComputeStrengthIndex();
            // Smooth toward the target so the currency drifts believably instead of snapping.
            strengthIndex = Mathf.MoveTowards(strengthIndex, targetStrength, 6f);
            exchangeRate = RateFromStrength(strengthIndex);

            rateHistory.Add(exchangeRate);
            if (rateHistory.Count > 60) rateHistory.RemoveAt(0);

            OnForexUpdated?.Invoke();
        }

        /// <summary>Weak currency (rate above base) makes foreign-denominated debt costlier to service.</summary>
        public float GetForeignDebtMultiplier()
        {
            return Mathf.Clamp(exchangeRate / baseExchangeRate, 0.5f, 3f);
        }

        /// <summary>GDP expressed in the shared reserve currency — the common denominator for ranking.</summary>
        public float GetReserveGDP()
        {
            var s = StatsManager.Instance;
            if (s == null) return 0f;
            return s.gdp * (baseExchangeRate / Mathf.Max(exchangeRate, 0.0001f));
        }

        /// <summary>Headline prosperity/rank value: reserve-denominated GDP weighted by human development.</summary>
        public float GetProsperityScore()
        {
            var s = StatsManager.Instance;
            if (s == null) return 0f;
            return GetReserveGDP() * (0.5f + s.hdi);
        }

        /// <summary>Month-over-month currency move as a percentage (positive = appreciation).</summary>
        public float GetChangePercent()
        {
            if (previousExchangeRate <= 0f) return 0f;
            // Currency strengthens when local-per-GRC falls, so invert the sign for an intuitive readout.
            return -((exchangeRate - previousExchangeRate) / previousExchangeRate) * 100f;
        }

        public void RestoreFromSave(SaveState s)
        {
            currencyName = string.IsNullOrEmpty(s.currencyName) ? currencyName : s.currencyName;
            currencyCode = string.IsNullOrEmpty(s.currencyCode) ? currencyCode : s.currencyCode;
            baseExchangeRate = s.baseExchangeRate <= 0f ? 1f : s.baseExchangeRate;
            strengthIndex = s.currencyStrength <= 0f ? 50f : s.currencyStrength;
            exchangeRate = s.exchangeRate <= 0f ? RateFromStrength(strengthIndex) : s.exchangeRate;
            previousExchangeRate = exchangeRate;

            rateHistory.Clear();
            rateHistory.Add(exchangeRate);

            OnForexUpdated?.Invoke();
        }
    }
}
