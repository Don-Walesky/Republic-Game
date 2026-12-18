namespace Republic.Core.Client;

using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Republic.Core.Identity.Models;

using Republic.Core.Identity.Services;

using Republic.Core.Cabinet.Models;
using Republic.Core.Economy.CentralBank.Models;
using Republic.Core.Economy.Debt.Models;
using Republic.Core.Economy.StockMarket.Models;
using Republic.Core.Economy.Businesses.Models;
using Republic.Core.Economy.Businesses.Services;
using Republic.Core.Communication.Services;
using Republic.Core.Economy.Budget.Models;
using Republic.Core.Economy.PrivateSector.Services;
using Republic.Core.Economy.Projects;
using Republic.Core.Economy.Treasury;
using Republic.Core.Government.Officials.Models;
using Republic.Core.Government.Officials.Services;
using Republic.Core.Government.Advisers.Models;
using Republic.Core.Government.Advisers.Services;
using Republic.Core.Government;
using Republic.Core.Government.Campaign.Services;
using Republic.Core.Intelligence.Models;
using Republic.Core.Intelligence.Services;
using Republic.Core.Media.Services;
using Republic.Core.NationalStrategy.Models;
using Republic.Core.NationalStrategy.Services;
using Republic.Core.Persistence;
using Republic.Core.Persistence.Models;
using Republic.Core.Persistence.Services;
using Republic.Core.Politics;
using Republic.Core.Time;
using Republic.Core.World;
using Republic.Core.World.Factories;
using Republic.Core.World.Models;
using Republic.Core.World.Rules;
using Republic.Core.World.Services;
using Republic.Core.Workspace.Models;

using static Republic.Core.Client.PresidentialDeskBridge;

internal static class MonetaryPolicyService
{
    public static PresidentialActionResult ApplyForexInterventionDecision(
        string interventionType,
        double amount = 10_000_000.0,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "execute forex intervention");

        if (error != null)
        {
            return error;
        }

        if (country!.CentralBank == null)
        {
            country.CentralBank = new CountryCentralBank();
        }

        if (!country.CurrencyCreationDay.HasValue && country.CentralBank.ForeignReserves < CountryCentralBank.ForexUnlockThreshold)
        {
            var lockedResult = CreateInvalidInputResult(
                targetStatePath,
                $"Forex interventions locked. Requires Foreign Reserves of at least {RepuTreasury.Format(CountryCentralBank.ForexUnlockThreshold)}.",
                requestId);
            TryWriteResultFile(targetStatePath, lockedResult);
            return lockedResult;
        }

        double interventionAmount = amount > 0.0 ? amount : 10_000_000.0;
        string normType = interventionType.Trim().ToLowerInvariant();
        bool isDefend = normType is "defend" or "defend_currency" or "sell_reserves" or "strengthen";

        if (!confirmed)
        {
            string label = isDefend ? "Defend Currency (Sell Reserves)" : "Boost Exports (Accumulate Reserves)";
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose Central Bank intervention to {label} with {RepuTreasury.Format(interventionAmount)}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        bool success;
        string outcomeMessage;

        if (isDefend)
        {
            success = country.CentralBank.InterveneDefendCurrency(interventionAmount);
            if (!success)
            {
                var failResult = CreateInvalidInputResult(targetStatePath, $"Insufficient Foreign Reserves to defend currency with {RepuTreasury.Format(interventionAmount)}.", requestId);
                TryWriteResultFile(targetStatePath, failResult);
                return failResult;
            }
            country.UpdateEconomicCycle(simTime);
            outcomeMessage = $"Central Bank intervened in foreign exchange market: Sold {RepuTreasury.Format(interventionAmount)} in foreign reserves. Sovereign currency appreciated to 1 USD = {country.CentralBank.ExchangeRateToUSD:0.00} REPU. Import inflation dampened.";
        }
        else
        {
            success = country.CentralBank.InterveneBoostExports(interventionAmount, country.Treasury);
            country.UpdateEconomicCycle(simTime);
            outcomeMessage = $"Central Bank intervened in foreign exchange market: Accumulated {RepuTreasury.Format(interventionAmount)} foreign reserves. Currency positioned at 1 USD = {country.CentralBank.ExchangeRateToUSD:0.00} REPU, boosting export price competitiveness to {country.CentralBank.ExportCompetitivenessMultiplier:0.00}x.";
        }

        var world = envelope?.State?.World;
        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country, simTime, tick, targetSavePath);
            }
        }
        catch (Exception ex)
        {
            var saveErr = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "SaveFailed",
                Message = $"Failed to persist authoritative simulation state ({ex.Message})."
            };
            TryWriteResultFile(targetStatePath, saveErr);
            return saveErr;
        }

        var snapshot = world != null
            ? PresidentialDeskSnapshot.Create(world, country, simTime, tick, targetSavePath, latestDecisionResult: outcomeMessage)
            : PresidentialDeskSnapshot.Create(country, simTime, tick, targetSavePath, latestDecisionResult: outcomeMessage);

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        AtomicFileWriter.WriteAllTextSafely(exportPath, Serialize(snapshot));

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };
        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyForexDecision(
        string currencyRegime,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "set currency regime");

        if (error != null)
        {
            return error;
        }

        if (country!.CentralBank == null)
        {
            country.CentralBank = new CountryCentralBank();
        }

        if (!country.CurrencyCreationDay.HasValue && country.CentralBank.ForeignReserves < CountryCentralBank.ForexUnlockThreshold)
        {
            var lockedResult = CreateInvalidInputResult(
                targetStatePath,
                $"National currency management and Forex participation are locked. Sovereign foreign reserves must reach {RepuTreasury.Format(CountryCentralBank.ForexUnlockThreshold)} (current: {RepuTreasury.Format(country.CentralBank.ForeignReserves)}).",
                requestId);
            TryWriteResultFile(targetStatePath, lockedResult);
            return lockedResult;
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose adopting '{currencyRegime}' foreign exchange regime. Current reserves: {RepuTreasury.Format(country.CentralBank.ForeignReserves)}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        country.CentralBank.ForexUnlocked = true;
        country.CurrencyCreationDay ??= simTime.DayNumber;
        string normalizedRegime = currencyRegime?.Trim() ?? "ManagedFloat";
        if (normalizedRegime.Equals("PeggedToUSD", StringComparison.OrdinalIgnoreCase) ||
            normalizedRegime.Equals("Pegged", StringComparison.OrdinalIgnoreCase))
        {
            country.CentralBank.CurrencyRegime = "PeggedToUSD";
            country.CentralBank.ExchangeRateToUSD = 1.0;
        }
        else if (normalizedRegime.Equals("Floating", StringComparison.OrdinalIgnoreCase) ||
                 normalizedRegime.Equals("FreeFloat", StringComparison.OrdinalIgnoreCase))
        {
            country.CentralBank.CurrencyRegime = "Floating";
            country.CentralBank.ExchangeRateToUSD = Math.Round(1.0 + (country.InflationRate / 20.0), 2);
        }
        else
        {
            country.CentralBank.CurrencyRegime = "ManagedFloat";
            country.CentralBank.ExchangeRateToUSD = Math.Round(1.0 + (country.InflationRate / 40.0), 2);
        }

        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"National currency regime set to {country.CentralBank.CurrencyRegime}. Exchange rate: 1 USD = {country.CentralBank.ExchangeRateToUSD:0.00} REPU. Foreign reserves: {RepuTreasury.Format(country.CentralBank.ForeignReserves)}.";

        var world = envelope?.State?.World;
        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country, simTime, tick, targetSavePath);
            }
        }
        catch (Exception ex)
        {
            var saveErr = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "SaveFailed",
                Message = $"Failed to persist authoritative simulation state ({ex.Message})."
            };
            TryWriteResultFile(targetStatePath, saveErr);
            return saveErr;
        }

        var snapshot = world != null
            ? PresidentialDeskSnapshot.Create(world, country, simTime, tick, targetSavePath, latestDecisionResult: outcomeMessage)
            : PresidentialDeskSnapshot.Create(country, simTime, tick, targetSavePath, latestDecisionResult: outcomeMessage);

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        AtomicFileWriter.WriteAllTextSafely(exportPath, Serialize(snapshot));

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };
        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyCentralBankDecision(
        string operation,
        double value = 0.50,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "execute Central Bank policy");

        if (error != null)
        {
            return error;
        }

        if (country!.CentralBank == null)
        {
            country.CentralBank = new CountryCentralBank();
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose Central Bank operation '{operation}' with value {value:0.##}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        string normalizedOp = operation?.Trim().ToLowerInvariant() ?? "rate_hike";
        bool reserveTransfer = normalizedOp is "inject_reserves" or "reserve_injection" or "sterilize_reserves" or "reserve_sterilization";
        if (!double.IsFinite(value) || (reserveTransfer && value <= 0.0))
        {
            var invalidAmount = CreateInvalidInputResult(targetStatePath, "Enter a finite, positive reserve transfer amount.", requestId);
            TryWriteResultFile(targetStatePath, invalidAmount);
            return invalidAmount;
        }

        var bank = country.CentralBank;
        if (reserveTransfer && !string.IsNullOrEmpty(requestId) && bank.RecentReserveTransferIds.Contains(requestId))
        {
            var duplicate = new PresidentialActionResult
            {
                RequestId = requestId,
                Success = true,
                Result = "Success",
                Message = "This reserve transfer was already recorded.",
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, duplicate);
            return duplicate;
        }

        simTime = AdvancePresidentialClock(envelope!, simTime);
        bank.AdvanceReservePressure(simTime.UtcTimestamp);
        bool qualifiedBefore = bank.ForeignReserves >= CountryCentralBank.ForexUnlockThreshold;
        string opMessage;

        var previousRate = bank.BenchmarkInterestRate;
        switch (normalizedOp)
        {
            case "rate_hike" or "hike":
                double hikeDelta = value > 0 ? value : 0.50;
                country.CentralBank.AdjustInterestRate(hikeDelta);
                opMessage = $"Central Bank raised benchmark interest rate by +{hikeDelta:0.1}% to {country.CentralBank.BenchmarkInterestRate:0.1}%. Monetary policy tightened to curb inflation.";
                break;

            case "rate_cut" or "cut":
                double cutDelta = value > 0 ? value : 0.50;
                country.CentralBank.AdjustInterestRate(-cutDelta);
                opMessage = $"Central Bank lowered benchmark interest rate by -{cutDelta:0.1}% to {country.CentralBank.BenchmarkInterestRate:0.1}%. Credit conditions eased to support business growth.";
                break;

            case "set_rate" or "set_interest_rate":
                country.CentralBank.SetInterestRate(value);
                opMessage = $"Central Bank benchmark interest rate set to {country.CentralBank.BenchmarkInterestRate:0.1}%.";
                break;

            case "inject_reserves" or "reserve_injection":
                double injectAmount = value;
                if (!country.CentralBank.InjectReservesToTreasury(country.Treasury, injectAmount))
                {
                    var failResult = CreateInvalidInputResult(
                        targetStatePath,
                        $"Insufficient foreign reserves ({RepuTreasury.Format(country.CentralBank.ForeignReserves)}) to inject {RepuTreasury.Format(injectAmount)}.",
                        requestId);
                    TryWriteResultFile(targetStatePath, failResult);
                    return failResult;
                }
                opMessage = $"Central Bank injected {RepuTreasury.Format(injectAmount)} from foreign reserves into national treasury.";
                break;

            case "sterilize_reserves" or "reserve_sterilization":
                double sterilizeAmount = value;
                if (!country.CentralBank.SterilizeTreasuryToReserves(country.Treasury, sterilizeAmount))
                {
                    var failResult = CreateInvalidInputResult(
                        targetStatePath,
                        $"Insufficient treasury funds ({RepuTreasury.Format(country.Treasury.Balance)}) to sterilize {RepuTreasury.Format(sterilizeAmount)} into reserves.",
                        requestId);
                    TryWriteResultFile(targetStatePath, failResult);
                    return failResult;
                }
                opMessage = $"Central Bank sterilized {RepuTreasury.Format(sterilizeAmount)} from treasury liquidity into sovereign foreign reserves.";
                break;

            default:
                var invalidOp = CreateInvalidInputResult(
                    targetStatePath,
                    $"Unknown Central Bank operation '{operation}'. Valid: rate_hike, rate_cut, set_rate, inject_reserves, sterilize_reserves.",
                    requestId);
                TryWriteResultFile(targetStatePath, invalidOp);
                return invalidOp;
        }

        country.Accounts.AdjustPolicy(country, "Benchmark rate revised",
            (country.Accounts.OpeningGdp ?? country.GDP) * .0005 * (previousRate - bank.BenchmarkInterestRate));

        if (reserveTransfer && !string.IsNullOrEmpty(requestId))
        {
            bank.RecentReserveTransferIds.Add(requestId);
            if (bank.RecentReserveTransferIds.Count > 128)
            {
                bank.RecentReserveTransferIds.RemoveAt(0);
            }
        }

        country.UpdateEconomicCycle(simTime);

        country.History.Publish(country, simTime, "Economy", $"{country.Name} announces central bank policy",
            opMessage, !reserveTransfer ? 0 : normalizedOp is "inject_reserves" or "reserve_injection" ? -0.02 : 0.02);

        if (country.CentralBank.ForexUnlocked && envelope?.State != null &&
            (country.ForexMilestonePendingNotification || (!qualifiedBefore && bank.ForeignReserves >= CountryCentralBank.ForexUnlockThreshold && !country.CurrencyCreationDay.HasValue)))
        {
            InGameCommunicationService.DispatchForexUnlockCable(envelope.State, country);
            country.ForexMilestonePendingNotification = false;
        }

        string outcomeMessage = $"{opMessage} Inflation: {country.InflationRate:0.1}%, RCI: {country.StockMarket.CurrentPoints:0.0} ({country.StockMarket.Direction}). Foreign Reserves: {RepuTreasury.Format(country.CentralBank.ForeignReserves)}.";

        var world = envelope?.State?.World;
        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country, simTime, tick, targetSavePath);
            }
        }
        catch (Exception ex)
        {
            var saveErr = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "SaveFailed",
                Message = $"Failed to persist authoritative simulation state ({ex.Message})."
            };
            TryWriteResultFile(targetStatePath, saveErr);
            return saveErr;
        }

        var snapshot = world != null
            ? PresidentialDeskSnapshot.Create(world, country, simTime, tick, targetSavePath, latestDecisionResult: outcomeMessage)
            : PresidentialDeskSnapshot.Create(country, simTime, tick, targetSavePath, latestDecisionResult: outcomeMessage);

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        AtomicFileWriter.WriteAllTextSafely(exportPath, Serialize(snapshot));

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };
        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

}
