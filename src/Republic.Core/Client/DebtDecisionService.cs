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

internal static class DebtDecisionService
{
    public static PresidentialActionResult ApplyRecommendedLoanDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "take recommended sovereign loan");

        if (error != null)
        {
            return error;
        }

        double debtRatio = country!.Debt?.DebtToGdpRatio ?? 2.5;
        double forRes = country.CentralBank?.ForeignReserves ?? 45_000_000.0;

        if (debtRatio > 45.0)
        {
            var noRec = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "LoanNotRecommended",
                Message = $"Finance Minister advises against new borrowing: Sovereign debt ratio ({debtRatio:0.0}% of GDP) is too high. Prioritize debt repayment.",
                CountryName = country.Name
            };
            TryWriteResultFile(targetStatePath, noRec);
            return noRec;
        }

        string loanType = forRes < 100_000_000.0 ? "external" : "domestic";
        double amount = forRes < 100_000_000.0 ? 75_000_000.0 : (country.Treasury.Balance < 250_000_000.0 ? 50_000_000.0 : 30_000_000.0);

        return ApplyLoanDecision(loanType, amount, isRepayment: false, confirmed: confirmed, targetStatePath, saveFilePath, requestId);
    }

    public static PresidentialActionResult ApplyRepaymentPlanDecision(
        string planName,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "set debt repayment plan");

        if (error != null)
        {
            return error;
        }

        string normalized = planName?.Trim().ToLowerInvariant() ?? string.Empty;
        string resolvedPlan = normalized switch
        {
            "accelerated" or "accelerated debt paydown" or "accelerated paydown" => "Accelerated Debt Paydown",
            "surplus" or "surplus-linked" or "surplus-linked paydown" or "surplus_linked" => "Surplus-Linked Paydown",
            _ => "Standard Amortization"
        };

        if (country!.Debt == null)
        {
            country.Debt = new NationalDebtRecord();
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose adopting sovereign debt repayment plan: '{resolvedPlan}'.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        country.Debt.RepaymentPlan = resolvedPlan;
        string outcomeMessage = $"Debt Repayment Strategy Updated: '{resolvedPlan}' activated across sovereign borrowing obligations.";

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

    public static PresidentialActionResult ApplyRevenueActivityDecision(
        string activityId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "enact strategic revenue drive");

        if (error != null)
        {
            return error;
        }

        string normalizedId = activityId?.Trim().ToLowerInvariant() ?? string.Empty;

        var (activityName, setupCost, qtrYield) = normalizedId switch
        {
            "rev_digital_tax_audit" => ("E-Invoicing & Digital Tax Compliance Drive", 35_000_000.0, 120_000_000.0),
            "rev_commercial_concessions" => ("Strategic Ports & Customs Logistics Concession", 20_000_000.0, 95_000_000.0),
            "rev_export_corridor" => ("Mineral & Agro-Commodity Export Corridor", 50_000_000.0, 150_000_000.0),
            "rev_procurement_reform" => ("Sovereign Procurement Anti-Waste & Asset Recovery", 15_000_000.0, 80_000_000.0),
            _ => (string.Empty, 0.0, 0.0)
        };

        if (string.IsNullOrEmpty(activityName))
        {
            var invalidResult = CreateInvalidInputResult(targetStatePath, $"Unknown revenue program '{activityId}'. Valid programs: rev_digital_tax_audit, rev_commercial_concessions, rev_export_corridor, rev_procurement_reform.", requestId);
            TryWriteResultFile(targetStatePath, invalidResult);
            return invalidResult;
        }

        if (country!.EnactedRevenueActivities.Contains(normalizedId))
        {
            var duplicateResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AlreadyEnacted",
                Message = $"The program '{activityName}' is already enacted and actively contributing to sovereign revenues.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, duplicateResult);
            return duplicateResult;
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose enacting '{activityName}': requires {RepuTreasury.Format(setupCost)} upfront setup, yielding +{RepuTreasury.Format(qtrYield)} in recurring quarterly revenue.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        if (country.Treasury.Balance < setupCost)
        {
            var insufficientFunds = CreateInvalidInputResult(
                targetStatePath,
                $"Cannot enact revenue program: Sovereign treasury balance ({RepuTreasury.Format(country.Treasury.Balance)}) is insufficient for the setup requirement of {RepuTreasury.Format(setupCost)}.",
                requestId);
            TryWriteResultFile(targetStatePath, insufficientFunds);
            return insufficientFunds;
        }

        country.Treasury.Withdraw(setupCost);
        country.EnactedRevenueActivities.Add(normalizedId);

        double totalBoost = 0.0;
        foreach (var act in country.EnactedRevenueActivities)
        {
            totalBoost += act switch
            {
                "rev_digital_tax_audit" => 120_000_000.0,
                "rev_commercial_concessions" => 95_000_000.0,
                "rev_export_corridor" => 150_000_000.0,
                "rev_procurement_reform" => 80_000_000.0,
                _ => 0.0
            };
        }
        country.AdditionalQuarterlyRevenue = totalBoost;
        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"Revenue Program Enacted: '{activityName}' operationalized with {RepuTreasury.Format(setupCost)} investment. Recurring quarterly revenues bolstered by +{RepuTreasury.Format(qtrYield)} (Total non-debt mobilization: +{RepuTreasury.Format(country.AdditionalQuarterlyRevenue)} / Qtr).";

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

    public static PresidentialActionResult ApplyLoanDecision(
        string loanType,
        double amount,
        bool isRepayment = false,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, isRepayment ? "repay sovereign loan" : "contract sovereign loan");

        if (error != null)
        {
            return error;
        }

        if (amount <= 0.0)
        {
            var invalidAmount = CreateInvalidInputResult(targetStatePath, "Loan amount must be greater than zero.", requestId);
            TryWriteResultFile(targetStatePath, invalidAmount);
            return invalidAmount;
        }

        if (country!.Debt == null)
        {
            country.Debt = new NationalDebtRecord();
        }
        if (country.CentralBank == null)
        {
            country.CentralBank = new CountryCentralBank();
        }

        bool isExternal = loanType.Trim().Equals("external", StringComparison.OrdinalIgnoreCase);
        var credit = country.Accounts.Economy.CreditOffice;
        if (!double.IsFinite(amount) || (!isExternal && !loanType.Trim().Equals("domestic", StringComparison.OrdinalIgnoreCase)) ||
            (isRepayment ? amount > (isExternal ? country.Debt.ExternalDebt : country.Debt.DomesticDebt) :
                !credit.Eligible(country, amount)))
        {
            var invalid = CreateInvalidInputResult(targetStatePath, "Check loan type, outstanding balance, rating, borrowing cooldown and debt ceiling.", requestId);
            TryWriteResultFile(targetStatePath, invalid);
            return invalid;
        }

        if (!confirmed)
        {
            double rate = !isRepayment ? credit.Rate(country, isExternal) : isExternal ? country.Debt.ExternalInterestRate : country.Debt.DomesticInterestRate;
            string op = isRepayment ? "repayment" : "contracting";
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose sovereign {loanType} loan {op} of {RepuTreasury.Format(amount)} at {rate:P2} interest.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        if (!isRepayment) credit.BlendRate(country, isExternal, amount);
        var settled = isRepayment
            ? country.Debt.RepayLoan(loanType.Trim(), amount, country.Treasury, country.CentralBank)
            : country.Debt.TakeLoan(loanType.Trim(), amount, country.Treasury, country.CentralBank);
        if (!settled)
        {
            var invalid = CreateInvalidInputResult(targetStatePath, "Cannot settle this loan with available funds.", requestId);
            TryWriteResultFile(targetStatePath, invalid);
            return invalid;
        }
        if (!isRepayment) credit.NextIssue = SovereignCredit.Hour(country) + 6;

        country.UpdateEconomicCycle(simTime);

        if (country.CentralBank.ForexUnlocked && country.ForexMilestonePendingNotification && envelope?.State != null)
        {
            InGameCommunicationService.DispatchForexUnlockCable(envelope.State, country);
            country.ForexMilestonePendingNotification = false;
        }

        string actionStr = isRepayment ? "repaid" : "contracted";
        string typeStr = isExternal ? "External" : "Domestic";
        string outcomeMessage = $"Sovereign {typeStr} loan {actionStr}: {RepuTreasury.Format(amount)}. Total debt: {RepuTreasury.Format(country.Debt.TotalDebt)} (Quarterly service: {RepuTreasury.Format(country.Debt.QuarterlyDebtService)}). Foreign reserves: {RepuTreasury.Format(country.CentralBank.ForeignReserves)}.";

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
