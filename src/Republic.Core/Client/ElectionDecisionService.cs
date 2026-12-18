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

internal static class ElectionDecisionService
{
    public static PresidentialActionResult ApplyElectionDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null, long? playedSeconds = null, string? oppositionAction = null)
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
                    Message = $"Cannot apply election decision: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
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
                    Message = $"Cannot apply election decision: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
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
                    Message = $"Cannot apply election decision: Simulation state file '{targetStatePath}' is empty. No changes enacted."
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
                    Message = $"Cannot apply election decision: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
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
                                Message = $"Cannot apply election decision: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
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
                Message = $"Cannot apply election decision: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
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
                Message = $"Cannot apply election decision: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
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
                Message = $"Cannot apply election decision: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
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
                Message = "National election call cancelled by executive order. Current administration mandate remains intact.",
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

        if (envelope.State.Account != null && envelope.State.OnboardingStep != OnboardingStep.InOffice)
        {
            var blocked = CreateInvalidInputResult(targetStatePath, "Contest the founding ballot first.", requestId);
            TryWriteResultFile(targetStatePath, blocked);
            return blocked;
        }
        var career = country.History.Career;
        career.Identify(country, envelope.State.Account?.GetPublicIdentity());
        PresidentialActionResult Reject(string reason)
        {
            var blocked = new PresidentialActionResult { RequestId = requestId ?? "", Success = false,
                Result = "Unavailable", Message = reason };
            TryWriteResultFile(targetStatePath, blocked);
            return blocked;
        }
        if (playedSeconds is long checkpoint)
        {
            if (checkpoint < career.PlayedSeconds || checkpoint > career.PlayedSeconds + career.Remaining)
                return Reject("Invalid playtime checkpoint. Refresh the current profile.");
            NationalAccounts.Advance(country, checkpoint);
            country.History.Enterprise.Settle(country,simTime,CivicEconomy.Today);
        }
        if (career.Remaining > 0)
        {
            if (playedSeconds == null && oppositionAction == null)
                return Reject($"Election locked. {career.Remaining / 3600.0:N2} playing hours remain.");
            var message = oppositionAction == null ? "Playtime saved." : career.Organize(country, simTime, oppositionAction);
            if (message == null) return Reject("Outreach is unavailable. Check your role and organizing schedule.");
            envelope.SavedAt = DateTimeOffset.UtcNow;
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, new JsonStateSerializer().Serialize(envelope));
            var output = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
                ? Path.ChangeExtension(targetStatePath, ".json") : targetStatePath;
            AtomicFileWriter.WriteAllTextSafely(output, Serialize(PresidentialDeskSnapshot.Create(
                envelope.State.World, country, simTime, tick, targetSavePath)));
            var receipt = new PresidentialActionResult { RequestId = requestId ?? "", Success = true,
                Result = "Success", Message = message };
            TryWriteResultFile(output, receipt);
            return receipt;
        }

        // Dynamically link public approval to voter sentiment
        var approvalDelta = (country.HappinessRating - 50.0) * 0.2;
        var effectiveRulingSupport = Math.Clamp((country.RulingParty?.Support ?? 55.0) + approvalDelta, 5.0, 95.0);
        var effectiveOppSupport = Math.Clamp((country.OppositionParty?.Support ?? 45.0) - approvalDelta, 5.0, 95.0);
        if (country.RulingParty != null)
        {
            country.RulingParty = country.RulingParty with { Support = effectiveRulingSupport };
        }
        if (country.OppositionParty != null)
        {
            country.OppositionParty = country.OppositionParty with { Support = effectiveOppSupport };
        }

        var electionBoundary = country.LastElection is { } last && last.Boundary.UtcTimestamp >= simTime.UtcTimestamp
            ? last.Boundary.Add(TimeSpan.FromSeconds(1))
            : simTime;
        if (country.History.Terms.Count == 0 && envelope.State.Account is { } account)
            country.History.Terms.Add(new(account.GetPublicIdentity(), country.RulingParty!.Name, null, null));

        var previousRulingName = country.RulingParty?.Name ?? string.Empty;
        var election = country.HoldElection(electionBoundary);
        if (election == null)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PrerequisitesNotMet",
                Message = "Unable to hold national election. Both ruling and opposition parties must be established.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        bool isReelected = string.Equals(election.WinnerPartyName, previousRulingName, StringComparison.OrdinalIgnoreCase);
        string outcomeMessage;

        if (isReelected)
        {
            country.HappinessRating = Math.Clamp(country.HappinessRating + 2.5, 0.0, 100.0);
            country.BaselineStability = Math.Clamp(country.BaselineStability + 2.0, 0.0, 100.0);
            outcomeMessage = $"Electoral Victory: {election.WinnerPartyName} re-elected with {election.WinnerSupport:0.#}% of the national vote! Executive mandate renewed.";
        }
        else
        {
            country.BaselineStability = Math.Clamp(country.BaselineStability - 2.0, 0.0, 100.0);
            country.VacatePortfolio(CabinetPortfolio.Finance);
            country.VacatePortfolio(CabinetPortfolio.Interior);
            country.VacatePortfolio(CabinetPortfolio.Infrastructure);
            country.RecalculateCabinetStateCapacity();
            outcomeMessage = $"Democratic Transition: {election.WinnerPartyName} won the national election with {election.WinnerSupport:0.#}% of the vote ({election.LoserPartyName}: {election.LoserSupport:0.#}%). Opposition assumes the ruling executive mandate. Ministerial portfolios vacated for incoming administration.";
        }

        career.Elections++;
        career.Opposition = election.WinnerPartyName != career.PlayerParty;
        career.NextOutreach = career.PlayedSeconds;
        career.LastAction = "";
        career.LastResult = career.Opposition
            ? $"{career.PlayerParty} is in opposition. Organize to regain office in the next election."
            : $"{career.PlayerParty} holds the presidency for another 5,000 playing hours.";
        outcomeMessage += " " + career.LastResult;
        // Each new contest starts competitively. The certified totals remain in LastReturn.
        country.RulingParty = country.RulingParty! with { Support = 55 };
        country.OppositionParty = country.OppositionParty! with { Support = 45 };
        envelope.State.SaveTimestamp = electionBoundary.UtcTimestamp;
        simTime = electionBoundary;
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
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Election not certified.",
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
            var snapshot = PresidentialDeskSnapshot.Create(country, electionBoundary, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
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
            ElectionResult = election.ToString(),
            IsReelected = !career.Opposition, ElectionWon = !career.Opposition
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    public static PresidentialActionResult ResolveElectionDecisionAction(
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

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.AdvisersIntroduced)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "You must complete campaign activities before contesting national election night.",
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
                Message = "You do not have permission to contest election night for another player's sovereign nation.",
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

        if (country.CampaignOffice.ElectionResolved || envelope.State.OnboardingStep != OnboardingStep.CampaignHeadquarters)
        {
            var denied = CreateInvalidInputResult(targetStatePath, "The founding ballot requires an open campaign and can only run once.", requestId);
            TryWriteResultFile(targetStatePath, denied);
            return denied;
        }
        var electionTime = new RepublicTime(envelope.State.SaveTimestamp, envelope.State.SaveTimestamp);
        country.History.Enterprise.Settle(country,electionTime,CivicEconomy.Today);
        if (country.RulingParty == null) country.FoundParty("Democratic Union", electionTime,55);
        if (country.OppositionParty == null) country.FoundParty("National Civic Front",electionTime);
        var player = envelope.State.Account.GetPublicIdentity();
        country.History.Career.Identify(country, player);
        var (won, electionSummary, tally) = CampaignService.ResolveElectionNight(country);
        var rival = country.CampaignOffice.ElectionBreakdown.Where(pair => pair.Key != "Player")
            .MaxBy(pair => pair.Value);
        var governing = country.RulingParty!;
        var challenger = country.OppositionParty!;
        if (!won)
        {
            country.RulingParty = challenger with { Role = PoliticalPartyRole.Ruling, Support = 55 };
            country.OppositionParty = governing with { Role = PoliticalPartyRole.Opposition, Support = 45 };
            country.History.Career.Opposition = true;
        }
        else
        {
            country.RulingParty = governing with { Support = 55 };
            country.OppositionParty = challenger with { Support = 45 };
            country.Formation ??= new CabinetFormation();
            country.RuralRoadCommitment?.BeginTerm(electionTime);
        }
        country.Accounts.OpeningGdp ??= country.GDP;
        country.History.Career.LastResult = electionSummary;
        country.History.Publish(country,electionTime,"Election","Founding ballot certified",electionSummary);
        country.History.Inaugurate(country,electionTime,won ? player : rival.Key,
            country.RulingParty.Name,won ? (double)tally : (double)rival.Value);
        envelope.State.OnboardingStep = OnboardingStep.InOffice;
        envelope.State.Account.CurrentStep = OnboardingStep.InOffice;

        envelope.SavedAt = DateTimeOffset.UtcNow;
        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
        ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: electionSummary);

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = won ? "Victory" : "Defeat",
            Message = electionSummary,
            OnboardingStep = envelope.State.OnboardingStep.ToString(),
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
            ElectionResolved = true,
            ElectionWon = won,
            ElectionTally = tally,
            ElectionSummary = electionSummary,
            AccountantGeneral = country.CampaignOffice.AccountantGeneral,
            AvailableCampaignDecisions = country.CampaignOffice.AvailableDecisions.ToList().AsReadOnly(),
            CompletedCampaignDecisions = country.CampaignOffice.CompletedDecisions.ToList().AsReadOnly(),
            AiOpponents = country.CampaignOffice.AiOpponents != null ? country.CampaignOffice.AiOpponents.ToList().AsReadOnly() : Array.Empty<AiCampaignOpponent>(),
            InterestGroups = country.CampaignOffice.InterestGroups != null ? country.CampaignOffice.InterestGroups.ToList().AsReadOnly() : Array.Empty<CampaignInterestGroup>(),
            CampaignNews = country.CampaignOffice.CampaignNews != null ? country.CampaignOffice.CampaignNews.ToList().AsReadOnly() : Array.Empty<CampaignNewsItem>(),
            CampaignUndecidedPolling = country.CampaignOffice.UndecidedPolling,
            ElectionBreakdown = country.CampaignOffice.ElectionBreakdown != null ? country.CampaignOffice.ElectionBreakdown : new Dictionary<string, decimal>()
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

}
