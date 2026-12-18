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

internal static class CampaignDecisionService
{
    public static PresidentialActionResult ApplyTownHallDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        const double TownHallCost = 50_000.0;
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        string? snapshotCountryId = null;

        string targetSavePath;
        if (!string.IsNullOrWhiteSpace(saveFilePath))
        {
            targetSavePath = saveFilePath;
        }
        else if (targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase))
        {
            targetSavePath = targetStatePath;
        }
        else
        {
            if (!File.Exists(targetStatePath))
            {
                var missingResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply town hall decision: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, missingResult);
                return missingResult;
            }

            string rawJson;
            try
            {
                rawJson = File.ReadAllText(targetStatePath);
            }
            catch (Exception ex)
            {
                var ioResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply town hall decision: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
                };
                TryWriteResultFile(targetStatePath, ioResult);
                return ioResult;
            }

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                var emptyResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply town hall decision: Simulation state file '{targetStatePath}' is empty. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, emptyResult);
                return emptyResult;
            }

            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(rawJson);
            }
            catch (JsonException)
            {
                var corruptResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply town hall decision: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, corruptResult);
                return corruptResult;
            }

            using (doc)
            {
                if (doc.RootElement.TryGetProperty("state", out var stateEl) && stateEl.TryGetProperty("world", out _))
                {
                    targetSavePath = targetStatePath;
                }
                else
                {
                    string? snapshotSavePath = null;
                    if (doc.RootElement.TryGetProperty("save_file_path", out var savePathEl))
                    {
                        snapshotSavePath = savePathEl.GetString();
                    }

                    if (doc.RootElement.TryGetProperty("country_id", out var cIdEl))
                    {
                        snapshotCountryId = cIdEl.GetString();
                    }
                    if (string.IsNullOrWhiteSpace(snapshotCountryId) && doc.RootElement.TryGetProperty("country_name", out var cNameEl))
                    {
                        snapshotCountryId = cNameEl.GetString();
                    }

                    if (!string.IsNullOrWhiteSpace(snapshotSavePath) && File.Exists(snapshotSavePath))
                    {
                        targetSavePath = snapshotSavePath;
                    }
                    else
                    {
                        var companion = Path.ChangeExtension(targetStatePath, ".sav");
                        if (File.Exists(companion))
                        {
                            targetSavePath = companion;
                        }
                        else
                        {
                            var noSaveResult = new PresidentialActionResult
                            {
                                RequestId = requestId ?? string.Empty,
                                Success = false,
                                Result = "StateMissingOrCorrupt",
                                Message = $"Cannot apply town hall decision: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
                            };
                            TryWriteResultFile(targetStatePath, noSaveResult);
                            return noSaveResult;
                        }
                    }
                }
            }
        }

        if (!File.Exists(targetSavePath))
        {
            var missingSaveResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply town hall decision: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
            };
            TryWriteResultFile(targetStatePath, missingSaveResult);
            return missingSaveResult;
        }

        SaveEnvelope<FullGameState>? envelope;
        try
        {
            var savePayload = File.ReadAllText(targetSavePath);
            var serializer = new JsonStateSerializer();
            envelope = serializer.Deserialize<FullGameState>(savePayload);
        }
        catch (Exception ex)
        {
            var corruptSaveResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply town hall decision: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
            };
            TryWriteResultFile(targetStatePath, corruptSaveResult);
            return corruptSaveResult;
        }

        if (envelope?.State?.World?.Countries == null || envelope.State.World.Countries.Count == 0)
        {
            var noCountryResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply town hall decision: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
            };
            TryWriteResultFile(targetStatePath, noCountryResult);
            return noCountryResult;
        }

        Country? country = null;
        if (!string.IsNullOrWhiteSpace(snapshotCountryId))
        {
            country = envelope.State.World.Countries.FirstOrDefault(c =>
                string.Equals(c.Id, snapshotCountryId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Name, snapshotCountryId, StringComparison.OrdinalIgnoreCase));
        }

        country ??= envelope.State.World.Countries.FirstOrDefault(c => c.Id == "player-country")
            ?? envelope.State.World.Countries.First();

        var launchEpoch = new DateTimeOffset(2027, 2, 10, 0, 0, 0, TimeSpan.FromHours(1));
        var saveTime = envelope.State.SaveTimestamp != default ? envelope.State.SaveTimestamp : launchEpoch;
        var simTime = new RepublicTime(saveTime, launchEpoch);
        var tick = envelope.State.CurrentTick;

        if (country.RulingParty == null)
        {
            country.FoundParty("Democratic Union", simTime, support: 55.0);
        }
        if (country.OppositionParty == null)
        {
            country.FoundParty("National Civic Front", simTime);
            if (country.OppositionParty != null)
            {
                country.OppositionParty = country.OppositionParty with { Support = 45.0 };
            }
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Town hall assembly cancelled by presidential directive. Zero treasury funds deducted.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
                RulingParty = country.RulingParty?.Name ?? "Democratic Union",
                OppositionParty = country.OppositionParty?.Name ?? "None"
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        if (country.Treasury.Balance < TownHallCost)
        {
            var fundsResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InsufficientFunds",
                Message = $"Cannot conduct citizen town hall: Insufficient sovereign treasury funds. Required: {RepuTreasury.Format(TownHallCost)}, Available: {country.Treasury.FormattedBalance}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, fundsResult);
            return fundsResult;
        }

        country.Treasury.Withdraw(TownHallCost);
        var newRulingSupport = Math.Clamp((country.RulingParty?.Support ?? 55.0) + 1.5, 5.0, 95.0);
        var newOppositionSupport = Math.Clamp((country.OppositionParty?.Support ?? 45.0) - 1.5, 5.0, 95.0);
        if (country.RulingParty != null) country.RulingParty = country.RulingParty with { Support = newRulingSupport };
        if (country.OppositionParty != null) country.OppositionParty = country.OppositionParty with { Support = newOppositionSupport };

        country.HappinessRating = Math.Clamp(country.HappinessRating + 1.0, 0.0, 100.0);
        country.BaselineStability = Math.Clamp(country.BaselineStability + 1.5, 0.0, 100.0);

        envelope.State.CurrentTick = tick + 1;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        try
        {
            var serializer = new JsonStateSerializer();
            var updatedSavePayload = serializer.Serialize(envelope);
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, updatedSavePayload);
        }
        catch (Exception ex)
        {
            country.Treasury.Deposit(TownHallCost);
            var persistFailResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PersistenceFailure",
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Town hall not recorded.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, persistFailResult);
            return persistFailResult;
        }

        var message = $"Citizen Town Hall conducted successfully. Deducted {RepuTreasury.Format(TownHallCost)}. Public approval rose to {country.HappinessRating:0.#}%, stability to {country.BaselineStability:0.#}%, and ruling support to {newRulingSupport:0.#}%.";

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, latestDecisionResult: message);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = message,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            ElectionResult = country.LastElection?.ToString() ?? string.Empty,
            IsReelected = true
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyCampaignRallyDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        string? snapshotCountryId = null;

        string targetSavePath;
        if (!string.IsNullOrWhiteSpace(saveFilePath))
        {
            targetSavePath = saveFilePath;
        }
        else if (targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase))
        {
            targetSavePath = targetStatePath;
        }
        else
        {
            if (!File.Exists(targetStatePath))
            {
                var missingResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply campaign rally decision: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, missingResult);
                return missingResult;
            }

            string rawJson;
            try
            {
                rawJson = File.ReadAllText(targetStatePath);
            }
            catch (Exception ex)
            {
                var ioResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply campaign rally decision: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
                };
                TryWriteResultFile(targetStatePath, ioResult);
                return ioResult;
            }

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                var emptyResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply campaign rally decision: Simulation state file '{targetStatePath}' is empty. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, emptyResult);
                return emptyResult;
            }

            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(rawJson);
            }
            catch (JsonException)
            {
                var corruptResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply campaign rally decision: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, corruptResult);
                return corruptResult;
            }

            using (doc)
            {
                if (doc.RootElement.TryGetProperty("state", out var stateEl) && stateEl.TryGetProperty("world", out _))
                {
                    targetSavePath = targetStatePath;
                }
                else
                {
                    string? snapshotSavePath = null;
                    if (doc.RootElement.TryGetProperty("save_file_path", out var savePathEl))
                    {
                        snapshotSavePath = savePathEl.GetString();
                    }

                    if (doc.RootElement.TryGetProperty("country_id", out var cIdEl))
                    {
                        snapshotCountryId = cIdEl.GetString();
                    }
                    if (string.IsNullOrWhiteSpace(snapshotCountryId) && doc.RootElement.TryGetProperty("country_name", out var cNameEl))
                    {
                        snapshotCountryId = cNameEl.GetString();
                    }

                    if (!string.IsNullOrWhiteSpace(snapshotSavePath) && File.Exists(snapshotSavePath))
                    {
                        targetSavePath = snapshotSavePath;
                    }
                    else
                    {
                        var companion = Path.ChangeExtension(targetStatePath, ".sav");
                        if (File.Exists(companion))
                        {
                            targetSavePath = companion;
                        }
                        else
                        {
                            var noSaveResult = new PresidentialActionResult
                            {
                                RequestId = requestId ?? string.Empty,
                                Success = false,
                                Result = "StateMissingOrCorrupt",
                                Message = $"Cannot apply campaign rally decision: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
                            };
                            TryWriteResultFile(targetStatePath, noSaveResult);
                            return noSaveResult;
                        }
                    }
                }
            }
        }

        if (!File.Exists(targetSavePath))
        {
            var missingSaveResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply campaign rally decision: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
            };
            TryWriteResultFile(targetStatePath, missingSaveResult);
            return missingSaveResult;
        }

        SaveEnvelope<FullGameState>? envelope;
        try
        {
            var savePayload = File.ReadAllText(targetSavePath);
            var serializer = new JsonStateSerializer();
            envelope = serializer.Deserialize<FullGameState>(savePayload);
        }
        catch (Exception ex)
        {
            var corruptSaveResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply campaign rally decision: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
            };
            TryWriteResultFile(targetStatePath, corruptSaveResult);
            return corruptSaveResult;
        }

        if (envelope?.State?.World?.Countries == null || envelope.State.World.Countries.Count == 0)
        {
            var noCountryResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply campaign rally decision: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
            };
            TryWriteResultFile(targetStatePath, noCountryResult);
            return noCountryResult;
        }

        Country? country = null;
        if (!string.IsNullOrWhiteSpace(snapshotCountryId))
        {
            country = envelope.State.World.Countries.FirstOrDefault(c =>
                string.Equals(c.Id, snapshotCountryId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.Name, snapshotCountryId, StringComparison.OrdinalIgnoreCase));
        }

        country ??= envelope.State.World.Countries.FirstOrDefault(c => c.Id == "player-country")
            ?? envelope.State.World.Countries.First();

        var launchEpoch = new DateTimeOffset(2027, 2, 10, 0, 0, 0, TimeSpan.FromHours(1));
        var saveTime = envelope.State.SaveTimestamp != default ? envelope.State.SaveTimestamp : launchEpoch;
        var simTime = new RepublicTime(saveTime, launchEpoch);
        var tick = envelope.State.CurrentTick;

        // Ensure political parties are initialized
        if (country.RulingParty == null)
        {
            country.FoundParty("Democratic Union", simTime, support: 55.0);
        }
        if (country.OppositionParty == null)
        {
            country.FoundParty("National Civic Front", simTime);
            if (country.OppositionParty != null)
            {
                country.OppositionParty = country.OppositionParty with { Support = 45.0 };
            }
        }

        const double RallyCost = 250_000.0;

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Campaign rally cancelled by executive order. Zero funds deducted.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
                RulingParty = country.RulingParty?.Name ?? "Democratic Union",
                OppositionParty = country.OppositionParty?.Name ?? "None",
                ElectionResult = country.LastElection?.ToString() ?? string.Empty
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        if (country.Treasury.Balance < RallyCost)
        {
            var noFundsResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InsufficientFunds",
                Message = $"Insufficient sovereign treasury funds. Required: {RepuTreasury.Format(RallyCost)}, Available: {country.Treasury.FormattedBalance}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
                RulingParty = country.RulingParty?.Name ?? "Democratic Union",
                OppositionParty = country.OppositionParty?.Name ?? "None",
                ElectionResult = country.LastElection?.ToString() ?? string.Empty
            };
            TryWriteResultFile(targetStatePath, noFundsResult);
            return noFundsResult;
        }

        country.Treasury.Withdraw(RallyCost);

        var newRulingSupport = Math.Clamp((country.RulingParty?.Support ?? 55.0) + 4.0, 0.0, 95.0);
        var newOppositionSupport = Math.Clamp((country.OppositionParty?.Support ?? 45.0) - 2.0, 5.0, 95.0);
        if (country.RulingParty != null)
        {
            country.RulingParty = country.RulingParty with { Support = newRulingSupport };
        }
        if (country.OppositionParty != null)
        {
            country.OppositionParty = country.OppositionParty with { Support = newOppositionSupport };
        }
        country.HappinessRating = Math.Clamp(country.HappinessRating + 1.5, 0.0, 100.0);

        envelope.State.CurrentTick = tick + 1;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        try
        {
            var serializer = new JsonStateSerializer();
            var updatedSavePayload = serializer.Serialize(envelope);
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, updatedSavePayload);
        }
        catch (Exception ex)
        {
            country.Treasury.Deposit(RallyCost);
            var persistFailResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PersistenceFailure",
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Campaign rally not recorded.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, persistFailResult);
            return persistFailResult;
        }

        var message = $"Campaign rally successfully conducted across provinces. Deducted {RepuTreasury.Format(RallyCost)}. Ruling party support surged to {newRulingSupport:0.#}% (+4.0%), public approval at {country.HappinessRating:0.#}%.";

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, latestDecisionResult: message);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = message,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            ElectionResult = country.LastElection?.ToString() ?? string.Empty,
            IsReelected = true
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ExecuteCampaignDecisionAction(
        string decisionId,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? Path.ChangeExtension(targetStatePath, ".sav");

        SaveEnvelope<FullGameState>? envelope = null;
        if (File.Exists(targetSavePath))
        {
            try
            {
                envelope = LoadAuthoritativeState(targetSavePath);
            }
            catch (Exception ex)
            {
                var corruptResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "SaveCorrupted",
                    Message = $"Authoritative save file is corrupted: {ex.Message}"
                };
                TryWriteResultFile(targetStatePath, corruptResult);
                return corruptResult;
            }
        }

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.AdvisersIntroduced || envelope.State.OnboardingStep == OnboardingStep.InOffice)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "You must enter Campaign Headquarters before making campaign decisions.",
                OnboardingStep = (envelope?.State?.OnboardingStep ?? OnboardingStep.NotStarted).ToString()
            };
            TryWriteResultFile(targetStatePath, invalidPrecondition);
            return invalidPrecondition;
        }

        if (!string.IsNullOrWhiteSpace(requestingAccountId) &&
            !string.Equals(requestingAccountId, envelope.State.Account.AccountId, StringComparison.OrdinalIgnoreCase))
        {
            var unauthorizedResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Unauthorized",
                Message = "You do not have permission to execute decisions for another player's campaign.",
                OnboardingStep = envelope.State.OnboardingStep.ToString()
            };
            TryWriteResultFile(targetStatePath, unauthorizedResult);
            return unauthorizedResult;
        }

        if (!string.IsNullOrWhiteSpace(targetCountryId) &&
            !string.IsNullOrWhiteSpace(envelope.State.Account.OwnedCountryId) &&
            !string.Equals(targetCountryId, envelope.State.Account.OwnedCountryId, StringComparison.OrdinalIgnoreCase))
        {
            var forbiddenResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Unauthorized",
                Message = "You do not own this sovereign country.",
                OnboardingStep = envelope.State.OnboardingStep.ToString()
            };
            TryWriteResultFile(targetStatePath, forbiddenResult);
            return forbiddenResult;
        }

        var country = envelope.State.World?.Countries?.FirstOrDefault(c => c.Id == "player-country" || c.IsFounded);
        if (country == null)
        {
            var noCountryResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CountryNotFound",
                Message = "Sovereign nation state not found in authoritative save.",
                OnboardingStep = envelope.State.OnboardingStep.ToString()
            };
            TryWriteResultFile(targetStatePath, noCountryResult);
            return noCountryResult;
        }

        var (execSuccess, execMsg, executedDec) = CampaignService.ExecuteDecision(country, decisionId);
        if (!execSuccess)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CampaignDecisionFailed",
                Message = execMsg,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                CampaignPurse = country.CampaignOffice?.Purse ?? 0m,
                CampaignPurseFormatted = $"R {country.CampaignOffice?.Purse ?? 0m:N0} REPU",
                CampaignPolling = country.CampaignOffice?.Polling ?? 0m,
                AccountantGeneral = country.CampaignOffice?.AccountantGeneral
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        envelope.State.OnboardingStep = OnboardingStep.CampaignHeadquarters;
        envelope.State.Account.CurrentStep = OnboardingStep.CampaignHeadquarters;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
        ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: execMsg);

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = execMsg,
            OnboardingStep = OnboardingStep.CampaignHeadquarters.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country.Name,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            CampaignTimeRemainingSeconds = country.CampaignOffice.CampaignTimeRemainingSeconds,
            CampaignPurse = country.CampaignOffice.Purse,
            CampaignPurseFormatted = $"R {country.CampaignOffice.Purse:N0} REPU",
            CampaignPolling = country.CampaignOffice.Polling,
            AccountantGeneral = country.CampaignOffice.AccountantGeneral,
            AvailableCampaignDecisions = country.CampaignOffice.AvailableDecisions.ToList().AsReadOnly(),
            CompletedCampaignDecisions = country.CampaignOffice.CompletedDecisions.ToList().AsReadOnly(),
            GeneralAdviser = country.GeneralAdviser,
            PressSecretary = country.PressSecretary,
            AiOpponents = country.CampaignOffice.AiOpponents != null ? country.CampaignOffice.AiOpponents.ToList().AsReadOnly() : Array.Empty<AiCampaignOpponent>(),
            InterestGroups = country.CampaignOffice.InterestGroups != null ? country.CampaignOffice.InterestGroups.ToList().AsReadOnly() : Array.Empty<CampaignInterestGroup>(),
            CampaignNews = country.CampaignOffice.CampaignNews != null ? country.CampaignOffice.CampaignNews.ToList().AsReadOnly() : Array.Empty<CampaignNewsItem>(),
            CampaignUndecidedPolling = country.CampaignOffice.UndecidedPolling,
            ElectionBreakdown = country.CampaignOffice.ElectionBreakdown != null ? country.CampaignOffice.ElectionBreakdown : new Dictionary<string, decimal>()
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult CourtInterestGroupDecisionAction(
        string groupId,
        decimal expenditureRepu = 250_000m,
        string pledge = "National Partnership Charter",
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null,
        string? move = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? Path.ChangeExtension(targetStatePath, ".sav");

        SaveEnvelope<FullGameState>? envelope = null;
        if (File.Exists(targetSavePath))
        {
            try
            {
                envelope = LoadAuthoritativeState(targetSavePath);
            }
            catch (Exception ex)
            {
                var corruptResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "SaveCorrupted",
                    Message = $"Authoritative save file is corrupted: {ex.Message}"
                };
                TryWriteResultFile(targetStatePath, corruptResult);
                return corruptResult;
            }
        }

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.AdvisersIntroduced || envelope.State.OnboardingStep == OnboardingStep.InOffice)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "You must enter Campaign Headquarters before courting interest groups.",
                OnboardingStep = (envelope?.State?.OnboardingStep ?? OnboardingStep.NotStarted).ToString()
            };
            TryWriteResultFile(targetStatePath, invalidPrecondition);
            return invalidPrecondition;
        }

        var country = envelope.State.World?.Countries?.FirstOrDefault(c => c.Id == "player-country" || c.IsFounded);
        if (country == null)
        {
            var noCountryResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CountryNotFound",
                Message = "Sovereign nation state not found in authoritative save.",
                OnboardingStep = envelope.State.OnboardingStep.ToString()
            };
            TryWriteResultFile(targetStatePath, noCountryResult);
            return noCountryResult;
        }

        var (courtSuccess, courtMsg, courtGroup) = move == null
            ? CampaignService.CourtInterestGroup(country, groupId, expenditureRepu, pledge)
            : CampaignService.CampaignMove(country, groupId, move);
        if (!courtSuccess)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CampaignDecisionFailed",
                Message = courtMsg,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                CampaignPurse = country.CampaignOffice?.Purse ?? 0m,
                CampaignPurseFormatted = $"R {country.CampaignOffice?.Purse ?? 0m:N0} REPU",
                CampaignPolling = country.CampaignOffice?.Polling ?? 0m,
                AccountantGeneral = country.CampaignOffice?.AccountantGeneral
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        envelope.State.OnboardingStep = OnboardingStep.CampaignHeadquarters;
        envelope.State.Account.CurrentStep = OnboardingStep.CampaignHeadquarters;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
        ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: courtMsg);

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = courtMsg,
            OnboardingStep = OnboardingStep.CampaignHeadquarters.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country.Name,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            CampaignTimeRemainingSeconds = country.CampaignOffice.CampaignTimeRemainingSeconds,
            CampaignPurse = country.CampaignOffice.Purse,
            CampaignPurseFormatted = $"R {country.CampaignOffice.Purse:N0} REPU",
            CampaignPolling = country.CampaignOffice.Polling,
            AccountantGeneral = country.CampaignOffice.AccountantGeneral,
            AvailableCampaignDecisions = country.CampaignOffice.AvailableDecisions.ToList().AsReadOnly(),
            CompletedCampaignDecisions = country.CampaignOffice.CompletedDecisions.ToList().AsReadOnly(),
            GeneralAdviser = country.GeneralAdviser,
            PressSecretary = country.PressSecretary,
            AiOpponents = country.CampaignOffice.AiOpponents != null ? country.CampaignOffice.AiOpponents.ToList().AsReadOnly() : Array.Empty<AiCampaignOpponent>(),
            InterestGroups = country.CampaignOffice.InterestGroups != null ? country.CampaignOffice.InterestGroups.ToList().AsReadOnly() : Array.Empty<CampaignInterestGroup>(),
            CampaignNews = country.CampaignOffice.CampaignNews != null ? country.CampaignOffice.CampaignNews.ToList().AsReadOnly() : Array.Empty<CampaignNewsItem>(),
            CampaignUndecidedPolling = country.CampaignOffice.UndecidedPolling,
            ElectionBreakdown = country.CampaignOffice.ElectionBreakdown != null ? country.CampaignOffice.ElectionBreakdown : new Dictionary<string, decimal>()
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult EnterCampaignHeadquartersDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? Path.ChangeExtension(targetStatePath, ".sav");

        SaveEnvelope<FullGameState>? envelope = null;
        if (File.Exists(targetSavePath))
        {
            try
            {
                envelope = LoadAuthoritativeState(targetSavePath);
            }
            catch (Exception ex)
            {
                var corruptResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "SaveCorrupted",
                    Message = $"Authoritative save file is corrupted: {ex.Message}"
                };
                TryWriteResultFile(targetStatePath, corruptResult);
                return corruptResult;
            }
        }

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.AdvisersIntroduced || envelope.State.OnboardingStep == OnboardingStep.InOffice)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "You must induct your presidential advisers before entering Campaign Headquarters.",
                OnboardingStep = (envelope?.State?.OnboardingStep ?? OnboardingStep.NotStarted).ToString()
            };
            TryWriteResultFile(targetStatePath, invalidPrecondition);
            return invalidPrecondition;
        }

        if (!string.IsNullOrWhiteSpace(requestingAccountId) &&
            !string.Equals(requestingAccountId, envelope.State.Account.AccountId, StringComparison.OrdinalIgnoreCase))
        {
            var unauthorizedResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Unauthorized",
                Message = "You do not have permission to modify another player's campaign headquarters.",
                OnboardingStep = envelope.State.OnboardingStep.ToString()
            };
            TryWriteResultFile(targetStatePath, unauthorizedResult);
            return unauthorizedResult;
        }

        if (!string.IsNullOrWhiteSpace(targetCountryId) &&
            !string.IsNullOrWhiteSpace(envelope.State.Account.OwnedCountryId) &&
            !string.Equals(targetCountryId, envelope.State.Account.OwnedCountryId, StringComparison.OrdinalIgnoreCase))
        {
            var forbiddenResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Unauthorized",
                Message = "You do not own this sovereign country.",
                OnboardingStep = envelope.State.OnboardingStep.ToString()
            };
            TryWriteResultFile(targetStatePath, forbiddenResult);
            return forbiddenResult;
        }

        var country = envelope.State.World?.Countries?.FirstOrDefault(c => c.Id == "player-country" || c.IsFounded);
        if (country != null)
        {
            CampaignService.InitializeCampaign(country);
        }

        envelope.State.OnboardingStep = OnboardingStep.CampaignHeadquarters;
        envelope.State.Account.CurrentStep = OnboardingStep.CampaignHeadquarters;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        if (country != null)
        {
            var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
            ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: "Campaign Headquarters established with R 5,000,000 REPU purse.");
        }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = "Campaign Headquarters established with R 5,000,000 REPU purse.",
            OnboardingStep = OnboardingStep.CampaignHeadquarters.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country?.Name ?? string.Empty,
            CampaignTimeRemainingSeconds = country?.CampaignOffice?.CampaignTimeRemainingSeconds ?? 1800m,
            CampaignPurse = country?.CampaignOffice?.Purse ?? 5_000_000m,
            CampaignPurseFormatted = $"R {country?.CampaignOffice?.Purse ?? 5_000_000m:N0} REPU",
            CampaignPolling = country?.CampaignOffice?.Polling ?? 35.0m,
            AccountantGeneral = country?.CampaignOffice?.AccountantGeneral,
            AvailableCampaignDecisions = country?.CampaignOffice?.AvailableDecisions != null ? country.CampaignOffice.AvailableDecisions.ToList().AsReadOnly() : Array.Empty<CampaignDecision>(),
            CompletedCampaignDecisions = country?.CampaignOffice?.CompletedDecisions != null ? country.CampaignOffice.CompletedDecisions.ToList().AsReadOnly() : Array.Empty<CampaignDecision>(),
            GeneralAdviser = country?.GeneralAdviser,
            PressSecretary = country?.PressSecretary,
            AiOpponents = country?.CampaignOffice?.AiOpponents != null ? country.CampaignOffice.AiOpponents.ToList().AsReadOnly() : Array.Empty<AiCampaignOpponent>(),
            InterestGroups = country?.CampaignOffice?.InterestGroups != null ? country.CampaignOffice.InterestGroups.ToList().AsReadOnly() : Array.Empty<CampaignInterestGroup>(),
            CampaignNews = country?.CampaignOffice?.CampaignNews != null ? country.CampaignOffice.CampaignNews.ToList().AsReadOnly() : Array.Empty<CampaignNewsItem>(),
            CampaignUndecidedPolling = country?.CampaignOffice?.UndecidedPolling ?? 10.0m,
            ElectionBreakdown = country?.CampaignOffice?.ElectionBreakdown != null ? country.CampaignOffice.ElectionBreakdown : new Dictionary<string, decimal>()
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

}
