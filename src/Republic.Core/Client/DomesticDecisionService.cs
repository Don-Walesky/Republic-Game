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

internal static class DomesticDecisionService
{
    public static PresidentialActionResult ApplyCompleteAppointmentDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "complete ministerial appointment");

        if (error != null)
        {
            return error;
        }

        if (country!.ActiveAppointment != null)
        {
            country.ActiveAppointment.TimeRemainingSeconds = 0.0;
            country.ActiveAppointment.IsCompleted = true;
            country.ActiveAppointment.Status = "Confirmed & Commissioned";
        }

        string outcomeMessage = country.ActiveAppointment != null
            ? $"Confirmation Completed: {country.ActiveAppointment.MinisterName} fully confirmed and commissioned into the Cabinet for {country.ActiveAppointment.Portfolio}."
            : "No ministerial appointment confirmation hearing currently underway.";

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
            CountryName = country.Name
        };
        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyCabinetAppointmentDecision(
        string portfolioName,
        string candidateType,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string mode = "standard",
        int? revision = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? ResolveDefaultSaveFilePath();
        string? snapshotCountryId = null;

        if (!File.Exists(targetStatePath))
        {
            var missingResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply cabinet appointment decision: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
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
                Message = $"Cannot apply cabinet appointment decision: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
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
                Message = $"Cannot apply cabinet appointment decision: Simulation state file '{targetStatePath}' is empty. No changes enacted."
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
                Message = $"Cannot apply cabinet appointment decision: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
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
                            Message = $"Cannot apply cabinet appointment decision: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
                        };
                        TryWriteResultFile(targetStatePath, noSaveResult);
                        return noSaveResult;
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
                Message = $"Cannot apply cabinet appointment decision: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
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
                Message = $"Cannot apply cabinet appointment decision: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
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
                Message = $"Cannot apply cabinet appointment decision: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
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

        var portfolio = CabinetPortfolio.Finance;
        if (portfolioName != null)
        {
            if (portfolioName.Contains("Defense", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.Defense;
            }
            else if (portfolioName.Contains("Foreign", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.ForeignAffairs;
            }
            else if (portfolioName.Contains("Health", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.Health;
            }
            else if (portfolioName.Contains("Interior", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.Interior;
            }
            else if (portfolioName.Contains("Infrastructure", StringComparison.OrdinalIgnoreCase) || portfolioName.Contains("Infra", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.Infrastructure;
            }
            else if (portfolioName.Contains("Education", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.Education;
            }
            else if (portfolioName.Contains("Oil", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.OilAndGas;
            }
            else if (portfolioName.Contains("Resource", StringComparison.OrdinalIgnoreCase))
            {
                portfolio = CabinetPortfolio.Resources;
            }
        }

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = $"Cabinet appointment order for {portfolio} cancelled by executive order. Existing ministerial portfolio and political standing preserved.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
                RulingParty = country.RulingParty?.Name ?? "Democratic Union",
                OppositionParty = country.OppositionParty?.Name ?? "None",
                Portfolio = portfolio.ToString(),
                CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
                CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        string outcomeMessage;
        Minister? appointed = null;
        var normalizedType = candidateType?.Trim().ToLowerInvariant() ?? "technocrat";
        var formation = CabinetFormation.For(country);
        if (formation != null || mode != "standard" || country.History.Career.Opposition)
        {
            var verdict = (Success: false, Message: "A winning presidential mandate is required.");
            if (formation != null && Enum.TryParse<CabinetPortfolio>(portfolioName, true, out var requested)
                && Enum.IsDefined(requested) && requested == portfolio)
                verdict = formation.Decide(country, portfolio, normalizedType, mode, revision, DateTimeOffset.UtcNow);
            if (!verdict.Success)
            {
                var rejected = new PresidentialActionResult
                {
                    RequestId = requestId ?? "", Success = false, Result = "AppointmentRejected",
                    Message = verdict.Message, CountryName = country.Name
                };
                TryWriteResultFile(targetStatePath, rejected);
                return rejected;
            }
            outcomeMessage = verdict.Message;
            appointed = country.GetMinister(portfolio);
            country.History.Publish(country, simTime, "Cabinet", $"{portfolio} • Cabinet order", outcomeMessage);
        }
        else
        {
            if (normalizedType is not ("dismiss" or "vacate"))
            {
                country.ActiveAppointment?.UpdateTimeRemaining();
                if (country.ActiveAppointment != null && !country.ActiveAppointment.IsCompleted && country.ActiveAppointment.TimeRemainingSeconds > 0)
                {
                    int remM = (int)(country.ActiveAppointment.TimeRemainingSeconds / 60);
                    int remS = (int)(country.ActiveAppointment.TimeRemainingSeconds % 60);
                    var inProgResult = new PresidentialActionResult
                    {
                        RequestId = requestId ?? string.Empty,
                        Success = false,
                        Result = "AppointmentInProgress",
                        Message = $"Cannot appoint minister: Ministerial confirmation for {country.ActiveAppointment.Portfolio} ({country.ActiveAppointment.MinisterName}) is currently underway ({remM:D2}:{remS:D2} remaining). The Republic Constitution permits only one ministerial appointment at a time.",
                        CountryName = country.Name
                    };
                    TryWriteResultFile(targetStatePath, inProgResult);
                    return inProgResult;
                }
            }


            if (normalizedType is "technocrat" or "expert")
            {
                appointed = CabinetFormation.Candidate(portfolio, normalizedType);
                country.AppointMinister(appointed, portfolio);

                var effRuling = Math.Clamp((country.RulingParty?.Support ?? 55.0) - 3.0, 5.0, 95.0);
                var effOpp = Math.Clamp((country.OppositionParty?.Support ?? 45.0) + 3.0, 5.0, 95.0);
                if (country.RulingParty != null) country.RulingParty = country.RulingParty with { Support = effRuling };
                if (country.OppositionParty != null) country.OppositionParty = country.OppositionParty with { Support = effOpp };

                country.HappinessRating = Math.Clamp(country.HappinessRating + 1.5, 0.0, 100.0);
                country.AdjustCorruption(-6.0, "Appointed merit-based technocrat minister");
                outcomeMessage = $"Technocrat Appointed: {appointed.Name} commissioned as Minister of {portfolio}. Administrative competence elevated to 90%, Corruption reduced to {country.CorruptionIndex:0.0}%, but party loyalists are discontented (-3.0% polling support).";
            }
            else if (normalizedType is "loyalist" or "party_loyalist")
            {
                appointed = CabinetFormation.Candidate(portfolio, normalizedType);
                country.AppointMinister(appointed, portfolio);

                var effRuling = Math.Clamp((country.RulingParty?.Support ?? 55.0) + 3.0, 5.0, 95.0);
                var effOpp = Math.Clamp((country.OppositionParty?.Support ?? 45.0) - 3.0, 5.0, 95.0);
                if (country.RulingParty != null) country.RulingParty = country.RulingParty with { Support = effRuling };
                if (country.OppositionParty != null) country.OppositionParty = country.OppositionParty with { Support = effOpp };

                country.HappinessRating = Math.Clamp(country.HappinessRating - 1.5, 0.0, 100.0);
                country.AdjustCorruption(8.0, "Appointed political loyalist minister");
                outcomeMessage = $"Party Loyalist Appointed: {appointed.Name} commissioned as Minister of {portfolio}. Party base rallied (+3.0% polling support), but administrative competence is compromised (45%) and Corruption increased to {country.CorruptionIndex:0.0}%.";
            }
            else if (normalizedType is "dismiss" or "vacate")
            {
                country.VacatePortfolio(portfolio);
                outcomeMessage = $"Portfolio Vacated: Minister of {portfolio} dismissed. Administrative capacity reverted to emergency baseline (30%).";
            }
            else
            {
                var invalidTypeResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "InvalidInput",
                    Message = $"Cabinet appointment rejected: Unknown candidate type '{candidateType}'. Must be 'technocrat', 'loyalist', or 'dismiss'.",
                    CountryName = country.Name
                };
                TryWriteResultFile(targetStatePath, invalidTypeResult);
                return invalidTypeResult;
            }

            country.History.Publish(country, simTime, "Cabinet",
                appointed == null ? $"{portfolio} portfolio vacated" : $"{appointed.Name} nominated for {portfolio}",
                outcomeMessage);
            if (appointed != null)
            {
                country.ActiveAppointment = new ActiveMinisterialAppointment
                {
                    Portfolio = portfolio.ToString(),
                    MinisterName = appointed.Name,
                    CandidateType = normalizedType,
                    StartedAtUtc = DateTimeOffset.UtcNow,
                    DurationSeconds = 600.0,
                    TimeRemainingSeconds = 600.0,
                    IsCompleted = false,
                    Status = "Senate Confirmation & Transition in Progress"
                };
            }
            else if (normalizedType is "dismiss" or "vacate")
            {
                if (country.ActiveAppointment != null && string.Equals(country.ActiveAppointment.Portfolio, portfolio.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    country.ActiveAppointment = null;
                }
            }

        }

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
            var persistFailResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PersistenceFailure",
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Cabinet appointment not certified.",
                CountryName = country.Name
            };
            TryWriteResultFile(targetStatePath, persistFailResult);
            return persistFailResult;
        }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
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
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "None",
            Portfolio = portfolio.ToString(),
            AppointedMinister = appointed?.Name ?? "Vacant",
            CabinetSummary = snapshot?.CabinetSummary ?? string.Empty,
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3,
            CorruptionIndex = country.CorruptionIndex
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyCrisisResponseDecision(
        string decreeType,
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
                    Message = $"Cannot apply crisis decree: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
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
                    Message = $"Cannot apply crisis decree: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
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
                    Message = $"Cannot apply crisis decree: Simulation state file '{targetStatePath}' is empty. No changes enacted."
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
                    Message = $"Cannot apply crisis decree: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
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
                                Message = $"Cannot apply crisis decree: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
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
                Message = $"Cannot apply crisis decree: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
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
                Message = $"Cannot apply crisis decree: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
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
                Message = $"Cannot apply crisis decree: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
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

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Emergency decree cancelled by presidential directive. No fiscal changes enacted.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None"
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        string outcomeMessage;
        var normalizedDecree = decreeType?.Trim().ToLowerInvariant() ?? "austerity";

        if (normalizedDecree is "civic_relief" or "relief")
        {
            const double ReliefCost = 100_000.0;
            if (country.Treasury.Balance < ReliefCost)
            {
                var fundsResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "InsufficientFunds",
                    Message = $"Cannot enact Civic Relief Package: Insufficient treasury reserves. Required: {RepuTreasury.Format(ReliefCost)}, Available: {country.Treasury.FormattedBalance}.",
                    CountryName = country.Name,
                    IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                    ApprovalRating = country.HappinessRating,
                    StabilityRating = country.BaselineStability,
                    TreasuryBalance = country.Treasury.Balance
                };
                TryWriteResultFile(targetStatePath, fundsResult);
                return fundsResult;
            }

            country.Treasury.Withdraw(ReliefCost);
            country.HappinessRating = Math.Clamp(country.HappinessRating + 4.0, 0.0, 100.0);
            country.BaselineStability = Math.Clamp(country.BaselineStability + 3.0, 0.0, 100.0);
            outcomeMessage = $"Civic Relief Package enacted: Allocated {RepuTreasury.Format(ReliefCost)} to citizen emergency services. Approval lifted to {country.HappinessRating:0.#}%, stability restored to {country.BaselineStability:0.#}%.";
        }
        else
        {
            // Default: Emergency Austerity
            const double Influx = 500_000.0;
            country.Treasury.Deposit(Influx);
            country.HappinessRating = Math.Clamp(country.HappinessRating - 4.0, 0.0, 100.0);
            country.BaselineStability = Math.Clamp(country.BaselineStability - 2.0, 0.0, 100.0);
            outcomeMessage = $"Emergency Austerity Decree enacted: Reallocated {RepuTreasury.Format(Influx)} to liquid operating reserves from ministerial reductions. Public approval adjusted to {country.HappinessRating:0.#}%, stability at {country.BaselineStability:0.#}%.";
        }

        country.History.Publish(country, simTime, "Decree",
            normalizedDecree is "civic_relief" or "relief" ? "President approves civic relief" : "President orders ministerial cuts",
            outcomeMessage);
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
            var persistFailResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PersistenceFailure",
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Crisis decree not recorded.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, persistFailResult);
            return persistFailResult;
        }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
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

    public static PresidentialActionResult ApplyPurchaseFurnitureDecision(
        string itemId,
        string? category = null,
        double? price = null,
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
                    Message = $"Cannot apply furniture procurement decision: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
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
                    Message = $"Cannot apply furniture procurement decision: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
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
                    Message = $"Cannot apply furniture procurement decision: Simulation state file '{targetStatePath}' is empty. No changes enacted."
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
                    Message = $"Cannot apply furniture procurement decision: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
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
                                Message = $"Cannot apply furniture procurement decision: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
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
                Message = $"Cannot apply furniture procurement decision: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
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
                Message = $"Cannot apply furniture procurement decision: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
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
                Message = $"Cannot apply furniture procurement decision: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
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

        // 1. Validate item against OfficeFurnitureCatalog
        if (string.IsNullOrWhiteSpace(itemId) || !OfficeFurnitureCatalog.TryGetItem(itemId, out var catalogItem))
        {
            var invalidResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidItem",
                Message = $"Furniture purchase rejected: Item '{(string.IsNullOrWhiteSpace(itemId) ? "unknown" : itemId)}' is not recognized in the presidential office catalog. Zero funds deducted.",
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
            TryWriteResultFile(targetStatePath, invalidResult);
            return invalidResult;
        }

        // 2. Validate price if specified
        if (price.HasValue && price.Value >= 0 && Math.Abs(price.Value - catalogItem.PriceRepu) > 0.01)
        {
            var invalidPriceResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidPrice",
                Message = $"Furniture purchase rejected: Specified price R {price.Value:N0} does not match authoritative catalog price {RepuTreasury.Format(catalogItem.PriceRepu)}. Zero funds deducted.",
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
            TryWriteResultFile(targetStatePath, invalidPriceResult);
            return invalidPriceResult;
        }

        // 3. Check executive order confirmation
        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = $"Procurement of '{catalogItem.Name}' cancelled by executive order. Zero funds deducted.",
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

        // 4. Ensure workspace and room state are initialized
        envelope.State.Workspace ??= new();
        envelope.State.Workspace.RoomState ??= new();
        envelope.State.Workspace.RoomState.OwnedFurniture ??= new();

        // 5. Check if item is already owned (deduct cost exactly once)
        if (envelope.State.Workspace.RoomState.OwnedFurniture.Contains(catalogItem.Id, StringComparer.OrdinalIgnoreCase))
        {
            var alreadyOwnedResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = true,
                Result = "AlreadyOwned",
                Message = $"Item '{catalogItem.Name}' is already owned by the presidential executive office. Zero additional funds deducted.",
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
            TryWriteResultFile(targetStatePath, alreadyOwnedResult);
            return alreadyOwnedResult;
        }

        // 6. Check that authoritative treasury has sufficient funds
        var itemCost = catalogItem.PriceRepu;
        if (itemCost > 0 && country.Treasury.Balance < itemCost)
        {
            var noFundsResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InsufficientFunds",
                Message = $"Insufficient sovereign treasury funds. Required: {RepuTreasury.Format(itemCost)}, Available: {country.Treasury.FormattedBalance}.",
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

        // 7. Deduct cost exactly once and register ownership in persistent room state
        if (itemCost > 0)
        {
            country.Treasury.Withdraw(itemCost);
        }

        if (!envelope.State.Workspace.RoomState.OwnedFurniture.Contains(catalogItem.Id, StringComparer.OrdinalIgnoreCase))
        {
            envelope.State.Workspace.RoomState.OwnedFurniture.Add(catalogItem.Id);
        }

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
            if (itemCost > 0)
            {
                country.Treasury.Deposit(itemCost);
            }
            envelope.State.Workspace.RoomState.OwnedFurniture.Remove(catalogItem.Id);

            var persistFailResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PersistenceFailure",
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Furniture procurement not recorded.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, persistFailResult);
            return persistFailResult;
        }

        var message = itemCost > 0
            ? $"Procurement order confirmed: Acquired '{catalogItem.Name}' for {RepuTreasury.Format(itemCost)} from sovereign treasury."
            : $"Procurement order confirmed: Acquired '{catalogItem.Name}' at zero cost.";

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
            ElectionResult = country.LastElection?.ToString() ?? string.Empty
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ApplyProjectDecision(
        string projectType = "Road",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string procurementType = "open_competitive")
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        string? snapshotCountryId = null;

        // Resolve save file path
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
                    Message = $"Cannot apply project decision: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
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
                    Message = $"Cannot apply project decision: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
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
                    Message = $"Cannot apply project decision: Simulation state file '{targetStatePath}' is empty. No changes enacted."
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
                    Message = $"Cannot apply project decision: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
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
                                Message = $"Cannot apply project decision: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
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
                Message = $"Cannot apply project decision: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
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
                Message = $"Cannot apply project decision: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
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
                Message = $"Cannot apply project decision: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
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

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Project initiation cancelled by executive order. Zero funds deducted.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None"
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        ExecutiveActionOutcome outcome;
        var openingCash = country.Treasury.Balance;
        var extra = NationalAccounts.Catalogue.FirstOrDefault(w => w.Key == projectType &&
            w.Model is Republic.Core.Economy.Projects.InfrastructureProject);
        if (projectType?.StartsWith("build/", StringComparison.Ordinal) == true)
        {
            var fields = projectType.Split('/');
            var message = fields.Length == 4 && fields[3] == country.Projects.Count.ToString() &&
                int.TryParse(fields[2], out var count) ? NationalAccounts.OrderWorks(country, fields[1], count, simTime) : null;
            if (message != null) country.AdjustCorruption(-3, "Open competitive procurement bidding process");
            outcome = message == null
                ? new ExecutiveActionOutcome(ExecutiveActionResult.PrerequisitesNotMet, "Refresh public works and verify the full cost and required minister.")
                : new ExecutiveActionOutcome(ExecutiveActionResult.Success, message);
        }
        else if (projectType?.StartsWith("manage/", StringComparison.Ordinal) == true)
        {
            var message = projectType.StartsWith("manage/bank/", StringComparison.Ordinal)
                ? country.Accounts.Economy.Banking.Decide(country, projectType[7..], simTime)
                : NationalAccounts.Manage(country, projectType[7..]);
            outcome = message == null
                ? new ExecutiveActionOutcome(ExecutiveActionResult.PrerequisitesNotMet, "Check the asset status and treasury balance.")
                : new ExecutiveActionOutcome(ExecutiveActionResult.Success, message);
        }
        else if (extra != null)
        {
            var build = NationalAccounts.StartInfrastructure(country, extra, simTime);
            outcome = build == null
                ? new ExecutiveActionOutcome(ExecutiveActionResult.PrerequisitesNotMet, "Check prerequisites, active contracts and funds.")
                : new ExecutiveActionOutcome(ExecutiveActionResult.Success, $"{build.Name} started for {extra.Duration.TotalHours} hours of play.", build);
        }
        else if (string.Equals(projectType, "PowerPlant", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(projectType, "National Power Plant", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiatePowerPlantProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "University", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "National University", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateUniversityProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "Refinery", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "National Refinery", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateRefineryProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "Mine", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "National Mine", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateMineProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "HighSpeedRail", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "High Speed Rail", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Rail", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "High-Speed Rail", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateHighSpeedRailProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "DeepwaterPort", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Deepwater Port", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Port", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Seaport", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateDeepwaterPortProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "RenewableEnergy", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Renewable Energy", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Solar", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Wind", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateRenewableEnergyProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "Hospital", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Teaching Hospital", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "TeachingHospital", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Healthcare", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateHospitalProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "EconomicZone", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Special Economic Zone", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "SpecialEconomicZone", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "SEZ", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateEconomicZoneProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "Supercomputer", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Supercomputing Center", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "SupercomputingCenter", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "AI Center", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateSupercomputerProject(country, simTime, confirmed: true);
        }
        else if (string.Equals(projectType, "IrrigationDam", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Irrigation Dam", StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(projectType, "Dam", StringComparison.OrdinalIgnoreCase))
        {
            outcome = PresidentialWorkspaceHandler.InitiateIrrigationDamProject(country, simTime, confirmed: true);
        }
        else if (projectType?.Trim().ToLowerInvariant() is "road" or "roads" or "national road program" or "national road" or "road program")
        {
            outcome = PresidentialWorkspaceHandler.InitiateRoadProject(country, simTime, confirmed: true);
        }
        else
        {
            var invalid = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "UnknownProject",
                Message = "Unrecognized project. No funds were spent. Review the public works catalogue.",
                CountryName = country.Name,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, invalid);
            return invalid;
        }

        if (!outcome.IsSuccess)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = outcome.Result.ToString(),
                Message = outcome.Message,
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
                CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3,
                CorruptionIndex = country.CorruptionIndex
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        var receipt = outcome.Message;
        if (outcome.Project is { } works)
        {
            country.Accounts.Book(country, works.Name + " funded", -works.Cost, 0);
            var normProc = procurementType?.Trim().ToLowerInvariant() ?? "open_competitive";
            var connected = normProc is "crony" or "sole_source" or "non_competitive" or "inflated" or "connected";
            var delay = NationalAccounts.CheckContract(country, works, connected);
            string procNote;
            if (connected)
            {
                country.AdjustCorruption(10.0, "Awarded project contract via non-competitive tender to connected firm");
                country.HappinessRating = Math.Clamp(country.HappinessRating - 2.5, 0.0, 100.0);
                procNote = $" Non-competitive procurement: Corruption Index increased by +10.0% to {country.CorruptionIndex:0.0}%, public approval -2.5%.";
            }
            else
            {
                country.AdjustCorruption(-3.0, "Open competitive procurement bidding process");
                procNote = $" Transparent competitive tender: Corruption Index decreased by -3.0% to {country.CorruptionIndex:0.0}%.";
            }
            receipt = $"{works.Name} funded. Paid R {works.Cost:N0}. Treasury R {country.Treasury.Balance:N0}." + procNote + delay;
        }
        else if (country.Treasury.Balance != openingCash)
            country.Accounts.Book(country, receipt, country.Treasury.Balance - openingCash, 0);

        // Persist authoritative save file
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
            var persistFailResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PersistenceFailure",
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Project not recorded.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, persistFailResult);
            return persistFailResult;
        }

        // Export updated dashboard snapshot for Godot
        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, latestDecisionResult: outcome.Message);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = receipt,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = outcome.Project?.Name ?? country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            CivilServiceQuality = country.StateCapacity?.CivilServiceQuality ?? 0.3,
            CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3,
            CorruptionIndex = country.CorruptionIndex
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

}
