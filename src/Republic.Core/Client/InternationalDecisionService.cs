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

internal static class InternationalDecisionService
{
    public static PresidentialActionResult HoldMeeting(string topic, bool delegated, string path, string? save, string? requestId)
    {
        var (envelope, country, time, tick, savePath, error) = ResolveAuthoritativeCountry(
            path, save, requestId, "hold meeting");
        if (error != null) return error;
        var world = envelope?.State?.World;
        var outcome = country!.History.Convene(country, time, topic, delegated);
        var success = false;
        var message = outcome ?? "Meeting unavailable. Check today's agenda, minister and funds.";
        if (outcome != null)
        {
            try
            {
                if (world != null) SaveAuthoritativeState(world, time, tick + 1, savePath);
                else SaveAuthoritativeState(country, time, tick + 1, savePath);
                success = true;
                var export = path.EndsWith(".sav", StringComparison.OrdinalIgnoreCase) ? Path.ChangeExtension(path, ".json") : path;
                var snapshot = world != null
                    ? PresidentialDeskSnapshot.Create(world, country, time, tick + 1, savePath)
                    : PresidentialDeskSnapshot.Create(country, time, tick + 1, savePath, latestDecisionResult: outcome);
                AtomicFileWriter.WriteAllTextSafely(export, Serialize(snapshot));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                message = success ? "Meeting saved. Refresh the desk to see the report." : "Could not save the meeting.";
            }
        }
        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty, Success = success, Message = message,
            Result = success ? "Success" : "Rejected", CountryName = country.Name
        };
        TryWriteResultFile(path, result);
        return result;
    }

    public static PresidentialActionResult EnterpriseAction(string choice, string id, string market,
        string path, string? save, string? requestId)
    {
        var (envelope, country, time, tick, savePath, error) = ResolveAuthoritativeCountry(
            path,save,requestId,"review commercial agreement");
        if (error != null) return error;
        var nation = country!;
        if (envelope?.State?.World == null)
        {
            var missing = CreateInvalidInputResult(path,"World unavailable.",requestId);
            TryWriteResultFile(path,missing);
            return missing;
        }
        var world = envelope.State.World;
        var economy = nation.History.Enterprise;
        var today = CivicEconomy.Today;
        var collect = choice == "collect";
        string? message = null;
        if (envelope.State.Account == null || envelope.State.OnboardingStep == OnboardingStep.InOffice)
        {
            economy.Settle(nation,time,today);
            message = collect ? economy.Receipt : economy.Act(nation,time,world.Countries,choice,id,market,today);
        }
        var saved = false;
        if (message != null)
        {
            try
            {
                SaveAuthoritativeState(world,time,tick + 1,savePath);
                saved = true;
                var export = path.EndsWith(".sav",StringComparison.OrdinalIgnoreCase) ? Path.ChangeExtension(path,".json") : path;
                AtomicFileWriter.WriteAllTextSafely(export, Serialize(PresidentialDeskSnapshot.Create(world,nation,time,tick+1,savePath)));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                message = saved ? "Transaction saved. Refresh for the new report." : "Unable to save the transaction.";
            }
        }
        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? "", Success = saved, Result = saved ? "Success" : "Rejected",
            Message = message ?? "Unavailable. Check the current offer, treasury, election result and market.",
            CountryName = nation.Name
        };
        TryWriteResultFile(path,result);
        return result;
    }

    public static PresidentialActionResult PublishProject(string? id, string path, string? save, string? requestId)
    {
        var (envelope, country, time, tick, savePath, error) = ResolveAuthoritativeCountry(
            path, save, requestId, "publish project");
        if (error != null) return error;
        var world = envelope?.State?.World;
        var project = country!.Projects.FirstOrDefault(p => p.IsCompleted && p.Id == id);
        var success = false;
        var message = "Choose a completed, unpublished project.";
        if (world == null)
            message = "Open a shared world to publish a project.";
        else if (project != null && country.PublishedProjectIds.Add(project.Id))
        {
            try
            {
                SaveAuthoritativeState(world, time, tick, savePath);
                success = true;
                message = $"Shared {project.Name} with RGNN.";
                var export = path.EndsWith(".sav", StringComparison.OrdinalIgnoreCase) ? Path.ChangeExtension(path, ".json") : path;
                AtomicFileWriter.WriteAllTextSafely(export, Serialize(PresidentialDeskSnapshot.Create(world, country, time, tick, savePath)));
            }
            catch (IOException)
            {
                message = success ? "Published. Refresh the desk to update the feed." : "Could not save the publication.";
            }
        }
        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty, Success = success, Message = message,
            Result = success ? "Success" : "Rejected", CountryName = country.Name
        };
        TryWriteResultFile(path, result);
        return result;
    }

    public static PresidentialActionResult ApplyRecognizeDiplomaticRelation(
        string targetCountryId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "recognize diplomatic relation");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Sovereign diplomatic recognition cancelled by executive order.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var rel = country!.RecognizeRelation(targetCountryId, simTime);
        var outcomeMessage = $"Sovereign diplomatic recognition granted to {targetCountryId}. Bilateral ties elevated to Recognized.";

        var world = envelope?.State?.World;
        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
            }
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyOpenDiplomaticRelation(
        string targetCountryId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "open diplomatic relation");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Diplomatic mission dispatch cancelled by executive order.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var rel = country!.OpenRelation(targetCountryId, simTime, DiplomaticRelationStatus.Unrecognized);
        var outcomeMessage = $"Diplomatic mission established with {targetCountryId}. Initial relation status: Unrecognized.";

        var world = envelope?.State?.World;
        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
            }
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyDiplomaticAppointmentDecision(
        string postName = "Ambassador to United Nations",
        string candidateType = "career_diplomat",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply diplomatic appointment decision");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = $"Diplomatic appointment for {postName} cancelled by executive order.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                CorruptionIndex = country.CorruptionIndex,
                CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        double prevCorr = country!.CorruptionIndex;
        string outcomeMessage;
        var normType = candidateType?.Trim().ToLowerInvariant() ?? "career_diplomat";

        if (normType is "loyalist" or "political_loyalist" or "party_crony" or "donor")
        {
            country.AdjustCorruption(7.0, $"Appointed political loyalist as {postName}");
            country.HappinessRating = Math.Clamp(country.HappinessRating - 1.5, 0.0, 100.0);

            outcomeMessage = $"Diplomatic Post Commissioned: Political loyalist appointed as {postName}. Party patron rewarded, but diplomatic credibility strained: Corruption Index increased (+7.0% to {country.CorruptionIndex:0.1}%).";
        }
        else
        {
            country.AdjustCorruption(-2.5, $"Appointed seasoned career envoy as {postName}");
            country.HappinessRating = Math.Clamp(country.HappinessRating + 1.0, 0.0, 100.0);

            outcomeMessage = $"Diplomatic Post Commissioned: Seasoned career diplomat appointed as {postName}. Diplomatic prestige elevated, Corruption Index decreased (-2.5% to {country.CorruptionIndex:0.1}%).";
        }

        try
        {
            SaveAuthoritativeState(country, simTime, tick + 1, targetSavePath);
        }
        catch { }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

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
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3,
            CorruptionIndex = country.CorruptionIndex,
            PreviousCorruptionIndex = prevCorr
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyAidOrLoanDecision(
        string actionType = "divert",
        double amount = 2_000_000.0,
        string aidSource = "IMF Development Facility",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply foreign aid / loan decision");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Foreign aid/loan disbursement order deferred by executive action.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                CorruptionIndex = country.CorruptionIndex,
                CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        double prevCorr = country!.CorruptionIndex;
        string outcomeMessage;
        var normAction = actionType?.Trim().ToLowerInvariant() ?? "divert";

        if (normAction is "divert" or "slush_fund" or "siphon" or "covert")
        {
            country.Treasury.Deposit(amount);
            country.AdjustCorruption(20.0, $"Diverted {aidSource} into executive slush fund");
            country.HappinessRating = Math.Clamp(country.HappinessRating - 4.0, 0.0, 100.0);
            country.BaselineStability = Math.Clamp(country.BaselineStability - 4.0, 0.0, 100.0);

            outcomeMessage = $"International Aid Funds Diverted: R {amount:N0} from {aidSource} redirected to presidential discretionary accounts. Severe Corruption spike (+20.0% to {country.CorruptionIndex:0.1}%), international donors alarmed, Stability -4.0%.";
        }
        else
        {
            country.Treasury.Deposit(amount);
            country.AdjustCorruption(-4.0, $"Transparently deployed and audited {aidSource} for public infrastructure");
            country.HappinessRating = Math.Clamp(country.HappinessRating + 3.0, 0.0, 100.0);

            outcomeMessage = $"International Aid Deployed Transparently: R {amount:N0} from {aidSource} committed to audited public development. Integrity affirmed: Corruption Index reduced to {country.CorruptionIndex:0.1}%, Public Approval +3.0%.";
        }

        try
        {
            SaveAuthoritativeState(country, simTime, tick + 1, targetSavePath);
        }
        catch { }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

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
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3,
            CorruptionIndex = country.CorruptionIndex,
            PreviousCorruptionIndex = prevCorr
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyResourceConcessionDecision(
        string concessionType = "Mining",
        string beneficiary = "connected_firm",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply resource concession decision");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Resource concession award cancelled by executive decree. Existing rights remain unchanged.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                CorruptionIndex = country.CorruptionIndex,
                CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        double prevCorr = country!.CorruptionIndex;
        string outcomeMessage;
        var normBeneficiary = beneficiary?.Trim().ToLowerInvariant() ?? "connected_firm";

        if (normBeneficiary is "connected_firm" or "crony" or "opaque" or "closed" or "exclusive")
        {
            const double fee = 3_000_000.0;
            country.Treasury.Deposit(fee);
            country.AdjustCorruption(18.0, $"Awarded {concessionType} rights without open competition");
            country.HappinessRating = Math.Clamp(country.HappinessRating - 5.0, 0.0, 100.0);
            country.BaselineStability = Math.Clamp(country.BaselineStability - 3.0, 0.0, 100.0);

            outcomeMessage = $"Exclusive {concessionType} Concession Awarded: R {fee:N0} upfront concession fee credited to Treasury without public tender. High Corruption penalty (+18.0% to {country.CorruptionIndex:0.1}%), Public Approval -5.0%, Stability -3.0%.";
        }
        else
        {
            const double auctionRev = 1_500_000.0;
            country.Treasury.Deposit(auctionRev);
            country.AdjustCorruption(-2.5, $"Open competitive auction of {concessionType} rights");
            country.HappinessRating = Math.Clamp(country.HappinessRating + 2.0, 0.0, 100.0);

            outcomeMessage = $"Open Competitive {concessionType} Concession Auction Ratified: R {auctionRev:N0} legitimate revenue deposited. Transparent auction decreased Corruption Index to {country.CorruptionIndex:0.1}%, Public Approval +2.0%.";
        }

        try
        {
            SaveAuthoritativeState(country, simTime, tick + 1, targetSavePath);
        }
        catch { }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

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
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3,
            CorruptionIndex = country.CorruptionIndex,
            PreviousCorruptionIndex = prevCorr
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyRejectBilateralTrade(
        string proposalId,
        string? reason = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "reject bilateral trade proposal");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Trade proposal rejection cancelled. Proposal remains in current state.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var proposal = country!.GetFlexibleTradeProposal(proposalId);
        if (proposal == null)
        {
            var notFoundResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = $"Cannot reject trade proposal: Proposal '{proposalId}' not found in active diplomatic archives.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, notFoundResult);
            return notFoundResult;
        }

        var tradeService = new BilateralTradeService();
        var (success, outcomeMessage, rejected) = tradeService.RejectProposal(
            country!,
            proposalId,
            simTime);

        if (!success || rejected == null)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = outcomeMessage,
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        if (envelope?.State != null && rejected != null)
        {
            var partnerId = rejected.ProposerCountryId != country!.Id ? rejected.ProposerCountryId : rejected.TargetCountryId;
            var partner = envelope.State.World?.Countries?.FirstOrDefault(c => c.Id == partnerId);
            if (partner == null)
            {
                var factory = new CountryProfileFactory();
                int seed = Math.Abs(partnerId.GetHashCode()) % 1000 + 100;
                partner = factory.CreateCountry(seed, simTime);
            }
            Republic.Core.Communication.Services.InGameCommunicationService.DispatchBilateralResolutionCable(
                country!,
                partner,
                rejected,
                "rejected",
                envelope.State);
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
                SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
            }
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyAcceptBilateralTrade(
        string proposalId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string dealType = "transparent")
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "accept bilateral trade proposal");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Trade proposal acceptance cancelled by executive order. Agreement remains unexecuted.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var proposal = country!.GetFlexibleTradeProposal(proposalId);
        if (proposal == null)
        {
            var notFoundResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = $"Cannot accept trade agreement: Proposal '{proposalId}' not found in active diplomatic archives.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, notFoundResult);
            return notFoundResult;
        }

        var partnerId = string.Equals(proposal.ProposerCountryId, country.Id, StringComparison.OrdinalIgnoreCase)
            ? proposal.TargetCountryId
            : proposal.ProposerCountryId;

        var world = envelope?.State?.World;
        Country? partnerCountry = null;
        if (world?.Countries != null)
        {
            partnerCountry = world.Countries.FirstOrDefault(c =>
                string.Equals(c.Id, partnerId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Name, partnerId, StringComparison.OrdinalIgnoreCase));
        }

        if (partnerCountry == null)
        {
            var factory = new CountryProfileFactory();
            int seed = Math.Abs(partnerId.GetHashCode()) % 1000 + 100;
            partnerCountry = factory.CreateCountry(seed, simTime);
            if (world?.Countries != null && !world.Countries.Any(c => c.Id == partnerCountry.Id))
            {
                world.Countries.Add(partnerCountry);
            }
        }

        var allCountries = world?.Countries ?? new List<Country> { country! };
        var tradeService = new BilateralTradeService();
        var (success, outcomeMessage, executed) = tradeService.AcceptProposal(
            country!,
            proposalId,
            simTime,
            allCountries);

        if (success && executed != null)
        {
            var normDeal = dealType?.Trim().ToLowerInvariant() ?? "transparent";
            var opaque = normDeal is "exclusive" or "opaque" or "side_incentive" or "closed";
            country!.History.Publish(country, simTime, "Trade", $"{country.Name} signs a bilateral agreement",
                opaque ? "The government withheld the terms." : executed.FormatSummary(), opaque ? -0.03 : 0.02);
            if (opaque)
            {
                country!.AdjustCorruption(6.0, "Exclusive bilateral trade agreement with undisclosed terms");
                outcomeMessage += $" [Opaque deal terms: Corruption Index increased to {country.CorruptionIndex:0.1}%].";
            }
            else
            {
                country!.AdjustCorruption(-2.0, "Transparent published bilateral trade treaty");
                outcomeMessage += $" [Transparent published treaty: Corruption Index reduced to {country.CorruptionIndex:0.1}%].";
            }

            if (envelope?.State != null)
            {
                var partner = partnerCountry ?? country!;
                Republic.Core.Communication.Services.InGameCommunicationService.DispatchBilateralResolutionCable(
                    country!,
                    partner,
                    executed,
                    "accepted",
                    envelope.State);
            }
        }

        if (!success || executed == null)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = outcomeMessage,
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
            }
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3,
            CorruptionIndex = country.CorruptionIndex
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyTradeCounterProposal(
        string proposalId,
        string? newOfferedResourceType,
        double? newOfferedQuantity,
        string? newRequestedResourceType,
        double? newRequestedQuantity,
        double? newCurrencyPayment,
        string? notes = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "counter trade proposal");

        if (error != null)
        {
            return error;
        }

        var world = envelope?.State?.World;

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Counter-proposal review cancelled. Existing proposal terms remain unchanged.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var proposal = country!.GetFlexibleTradeProposal(proposalId);
        if (proposal == null)
        {
            var notFoundResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = $"Cannot counter trade proposal: Proposal '{proposalId}' was not found in diplomatic archives.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, notFoundResult);
            return notFoundResult;
        }

        var counterTerms = proposal.CreateCounterOffer(
            country!.Id,
            newOfferedResourceType,
            newOfferedQuantity,
            newRequestedResourceType,
            newRequestedQuantity,
            newCurrencyPayment,
            simTime,
            notes);

        var tradeService = new BilateralTradeService();
        var (success, outcomeMessage, counter) = tradeService.CounterProposal(
            country!,
            proposalId,
            counterTerms,
            simTime);

        if (!success || counter == null)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = outcomeMessage,
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
            }
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyBilateralTradeProposal(
        string targetCountryId,
        string? offeredResourceType,
        double offeredQuantity,
        string? requestedResourceType,
        double requestedQuantity,
        double currencyPayment = 0.0,
        bool isRecurring = false,
        int totalDeliveryCycles = 1,
        string? notes = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "propose bilateral trade");

        if (error != null)
        {
            return error;
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Bilateral trade proposal cancelled by executive order. No proposal submitted.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        if (string.IsNullOrWhiteSpace(targetCountryId))
        {
            var invalidPartnerResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = "Bilateral trade rejected: Target partner country must be specified.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, invalidPartnerResult);
            return invalidPartnerResult;
        }

        var world = envelope?.State?.World;
        Country? targetCountry = null;
        if (world?.Countries != null)
        {
            targetCountry = world.Countries.FirstOrDefault(c =>
                string.Equals(c.Id, targetCountryId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Name, targetCountryId, StringComparison.OrdinalIgnoreCase));
        }

        if (targetCountry == null)
        {
            // Seed peer country into world if not already present
            var factory = new CountryProfileFactory();
            int seed = Math.Abs(targetCountryId.GetHashCode()) % 1000 + 100;
            targetCountry = factory.CreateCountry(seed, simTime);
            if (world?.Countries != null && !world.Countries.Any(c => c.Id == targetCountry.Id))
            {
                world.Countries.Add(targetCountry);
            }
        }

        var terms = new FlexibleTradeTerms
        {
            Id = $"trade_{Guid.NewGuid():N}"[..16],
            ProposerCountryId = country!.Id,
            TargetCountryId = targetCountry.Id,
            OfferedResourceType = offeredResourceType,
            OfferedQuantity = offeredQuantity,
            RequestedResourceType = requestedResourceType,
            RequestedQuantity = requestedQuantity,
            CurrencyPayment = currencyPayment,
            IsRecurring = isRecurring,
            TotalDeliveryCycles = isRecurring ? Math.Max(1, totalDeliveryCycles) : 1,
            RemainingDeliveryCycles = isRecurring ? Math.Max(1, totalDeliveryCycles) : 1,
            RevisionNumber = 1,
            LastModifiedByCountryId = country.Id,
            ProposerApproved = true,
            TargetApproved = false,
            Status = FlexibleTradeStatus.Pending,
            CreatedAt = simTime,
            LastModifiedAt = simTime,
            TermsNotes = notes ?? string.Empty,
            StatusMessage = $"Outbound trade proposal sent to {targetCountry.Name}."
        };

        var tradeService = new BilateralTradeService();
        var (success, outcomeMessage, proposal) = tradeService.CreateProposal(
            country!,
            targetCountry,
            terms,
            simTime);

        if (!success || proposal == null)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = outcomeMessage,
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        // Dispatch official bilateral diplomatic cable to recipient country
        Republic.Core.Communication.Services.InGameCommunicationService.DispatchBilateralProposalCable(
            targetCountry, country!, proposal, envelope?.State);

        try
        {
            if (world != null)
            {
                SaveAuthoritativeState(world, simTime, tick, targetSavePath);
            }
            else
            {
                SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
            }
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

}
