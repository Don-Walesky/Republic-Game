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

internal static class OnboardingDecisionService
{
    public static PresidentialActionResult SelectDevelopmentPlansDecision(
        IReadOnlyList<string>? plans,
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

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.LeadershipSelected)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "You must select your leadership identity before establishing national development priorities.",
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
                Message = "You do not have permission to modify another player's sovereign development agenda.",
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

        var identityService = new PlayerIdentityService();
        var (isValid, validationMessage, parsedPriorities) = identityService.ValidateDevelopmentPlansSelection(plans);
        if (!isValid)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "ValidationFailed",
                Message = validationMessage,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                IsRegistered = true,
                IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
                PlayerDisplayName = envelope.State.Account.GetPublicIdentity()
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        identityService.ApplyDevelopmentPlansSelection(envelope.State.Account, parsedPriorities);
        envelope.State.OnboardingStep = OnboardingStep.DevelopmentPlansSelected;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        var planNames = parsedPriorities.Select(p => NationalDevelopmentPlanRegistry.Get(p).DisplayName).ToList();
        var planSectors = parsedPriorities.Select(p => NationalDevelopmentPlanRegistry.Get(p).Sector).Distinct().ToList();

        var country = envelope.State.World?.Countries?.FirstOrDefault(c => c.Id == "player-country" || c.IsFounded);
        if (country != null)
        {
            country.DevelopmentPlans = parsedPriorities.ToList();
            country.StrategyProfile ??= new NationalStrategyProfile();
            country.StrategyProfile.PrioritySectors = planSectors;
            country.StrategyProfile.FocusStatement = $"Inaugural development focus: {string.Join(", ", planNames)}";

            country.StartingObjectives.Clear();
            foreach (var priority in parsedPriorities)
            {
                var def = NationalDevelopmentPlanRegistry.Get(priority);
                country.StartingObjectives.Add(new NationalObjective
                {
                    Id = $"obj_{def.Key}",
                    Title = $"Implement {def.DisplayName}",
                    Description = $"{def.Focus} Expected benefit: {def.Benefit} Challenge: {def.Challenge}",
                    Category = def.Sector,
                    TargetValue = 100.0,
                    CurrentValue = 15.0,
                    ProgressPercentage = 15.0,
                    IsCompleted = false,
                    RewardSummary = string.Join("; ", def.KeyBenefits)
                });
            }

            if (country.Profile != null)
            {
                country.Profile = country.Profile with
                {
                    LeadershipTypes = country.LeadershipTypes.Select(t => t.ToString()).ToList(),
                    LeadershipDoctrine = country.LeadershipDoctrine,
                    DevelopmentPlans = country.DevelopmentPlans.Select(p => p.ToString()).ToList()
                };
            }
        }

        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        if (country != null)
        {
            var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
            ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: $"National development agenda ratified: {string.Join(", ", planNames)}.");
        }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Inaugural national development agenda ratified with 4 priorities: {string.Join(", ", planNames)}.",
            OnboardingStep = OnboardingStep.DevelopmentPlansSelected.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country?.Name ?? string.Empty,
            SelectedLeadershipArchetypes = envelope.State.Account.SelectedLeadershipArchetypes.Select(a => a.ToString()).ToList(),
            LeadershipDoctrineTitle = envelope.State.Account.LeadershipDoctrineTitle,
            SelectedDevelopmentPlans = parsedPriorities.Select(p => p.ToString()).ToList(),
            SelectedDevelopmentPlanNames = planNames,
            StartingObjectives = country?.StartingObjectives != null ? country.StartingObjectives.ToList().AsReadOnly() : Array.Empty<NationalObjective>(),
            StrategicOpportunities = country?.Opportunities != null ? country.Opportunities.ToList().AsReadOnly() : Array.Empty<StrategicOpportunity>()
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult SelectLeadershipDecision(
        IReadOnlyList<string>? archetypes,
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

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.CountryCreated)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "You must register, verify your email, and found your sovereign country before selecting leadership archetypes.",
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
                Message = "You do not have permission to modify another player's sovereign leadership identity.",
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

        var identityService = new PlayerIdentityService();
        var (isValid, validationMessage, parsedArchetypes, doctrineTitle) = identityService.ValidateLeadershipSelection(archetypes);
        if (!isValid)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "ValidationFailed",
                Message = validationMessage,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                IsRegistered = true,
                IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
                PlayerDisplayName = envelope.State.Account.GetPublicIdentity()
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        identityService.ApplyLeadershipSelection(envelope.State.Account, parsedArchetypes, doctrineTitle);
        envelope.State.OnboardingStep = OnboardingStep.LeadershipSelected;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        var country = envelope.State.World?.Countries?.FirstOrDefault(c => c.Id == "player-country" || c.IsFounded);
        if (country != null)
        {
            country.LeadershipTypes = parsedArchetypes.ToList();
            country.LeadershipDoctrine = doctrineTitle;

            country.Opportunities.Clear();
            foreach (var arch in parsedArchetypes)
            {
                var def = LeadershipArchetypeRegistry.Get(arch);
                country.Opportunities.Add(new StrategicOpportunity
                {
                    Id = $"opp_{def.Key}",
                    Title = $"{def.DisplayName} Opportunity: {def.Advantage.Split('(')[0].Trim()}",
                    Description = $"Strategic presidential opportunity emerging from {def.DisplayName} leadership: {def.Advantage} Challenge: {def.Challenge}",
                    Source = def.DisplayName,
                    AdvantageSummary = def.Advantage,
                    IsActive = true
                });
            }

            if (country.Profile != null)
            {
                country.Profile = country.Profile with
                {
                    LeadershipTypes = country.LeadershipTypes.Select(t => t.ToString()).ToList(),
                    LeadershipDoctrine = country.LeadershipDoctrine
                };
            }

            // Apply executive doctrine stat bonuses to live country
            foreach (var arch in parsedArchetypes)
            {
                switch (arch)
                {
                    case LeadershipArchetype.Technocrat:
                        if (country.StateCapacity != null)
                        {
                            var csq = country.StateCapacity.CivilServiceQuality ?? 0.6;
                            var ge = country.StateCapacity.GovernmentEffectiveness ?? 0.6;
                            var ac = country.StateCapacity.AdministrativeCompetence ?? 0.6;
                            country.StateCapacity.CivilServiceQuality = Math.Min(1.0, csq * 1.15);
                            country.StateCapacity.GovernmentEffectiveness = Math.Min(1.0, ge * 1.15);
                            country.StateCapacity.AdministrativeCompetence = Math.Min(1.0, ac * 1.10);
                        }
                        break;
                    case LeadershipArchetype.PeoplesChampion:
                        country.HappinessRating = Math.Min(100.0, country.HappinessRating + 10.0);
                        break;
                    case LeadershipArchetype.Visionary:
                        var treasuryBonus = country.Treasury.Balance * 0.10;
                        if (treasuryBonus > 0)
                        {
                            country.Treasury.Deposit(treasuryBonus);
                        }
                        break;
                    case LeadershipArchetype.Strategist:
                        country.BaselineStability = Math.Min(100.0, country.BaselineStability + 10.0);
                        break;
                    case LeadershipArchetype.Diplomat:
                        break;
                }
            }
        }

        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        if (country != null)
        {
            var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
            ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: $"Executive doctrine ratified: '{doctrineTitle}'.");
        }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Executive doctrine ratified: '{doctrineTitle}'. Leadership archetypes established.",
            OnboardingStep = OnboardingStep.LeadershipSelected.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country?.Name ?? string.Empty,
            SelectedLeadershipArchetypes = parsedArchetypes.Select(a => a.ToString()).ToList(),
            LeadershipDoctrineTitle = doctrineTitle,
            StrategicOpportunities = country?.Opportunities != null ? country.Opportunities.ToList().AsReadOnly() : Array.Empty<StrategicOpportunity>(),
            GeneralAdviser = country?.GeneralAdviser,
            PressSecretary = country?.PressSecretary,
            SpecialAdvisers = country?.SpecialAdvisers != null ? country.SpecialAdvisers.ToList().AsReadOnly() : SpecialAdviserSlot.CreateDefaultRoster().AsReadOnly(),
            SovereignGems = country?.SovereignGems ?? 500
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult AssumeOfficeDecisionAction(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null,
        string? preferredTitle = null)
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

        if (envelope?.State?.Account == null)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "Authoritative state or player account missing.",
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

        if (!country.CampaignOffice.ElectionResolved || !country.CampaignOffice.ElectionWon || country.History.Career.Opposition)
        {
            var blocked = CreateInvalidInputResult(targetStatePath, "Win the founding election before taking office.", requestId);
            TryWriteResultFile(targetStatePath, blocked);
            return blocked;
        }

        if (!string.IsNullOrWhiteSpace(preferredTitle))
        {
            envelope.State.Account.DisplayName = preferredTitle.Trim();
            envelope.State.Account.PersonalIdentity.HonorificTitle = preferredTitle.Trim();
        }
        envelope.State.OnboardingStep = OnboardingStep.InOffice;
        envelope.State.Account.CurrentStep = OnboardingStep.InOffice;
        envelope.SavedAt = DateTimeOffset.UtcNow;
        var inauguralTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
        if (country.RulingParty == null) country.FoundParty("Democratic Union", inauguralTime, 55);
        if (country.OppositionParty == null)
        {
            country.FoundParty("National Civic Front", inauguralTime);
            country.OppositionParty = country.OppositionParty! with { Support = 45 };
        }
        country.History.Career.Identify(country, envelope.State.Account.GetPublicIdentity());
        if (country.History.Terms.Count == 0)
            country.History.Inaugurate(country, inauguralTime, country.History.Career.PlayerName,
                country.RulingParty!.Name, country.RulingParty.Support);
        country.RuralRoadCommitment?.BeginTerm(new RepublicTime(envelope.SavedAt, envelope.SavedAt));

        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
        ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: "Inaugural Presidential Oath of Office administered. Executive Desk operational.");

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = "Inaugural Presidential Oath of Office administered. Executive Desk operational.",
            OnboardingStep = OnboardingStep.InOffice.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country.Name,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult UnlockSpecialAdviserDecision(
        int slotNumber,
        string? unlockMethod = null,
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

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.CountryCreated)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "A sovereign country must be established before unlocking Special Adviser positions.",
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
                Message = "You do not have permission to modify another player's sovereign advisers.",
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

        var (unlockSuccess, unlockMsg) = AdviserService.UnlockSpecialAdviser(country, slotNumber, unlockMethod ?? "gems");
        if (!unlockSuccess)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "UnlockFailed",
                Message = unlockMsg,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                GeneralAdviser = country.GeneralAdviser,
                PressSecretary = country.PressSecretary,
                SpecialAdvisers = country.SpecialAdvisers.ToList().AsReadOnly(),
                SovereignGems = country.SovereignGems
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        envelope.SavedAt = DateTimeOffset.UtcNow;
        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
        ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: unlockMsg);

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = unlockMsg,
            OnboardingStep = envelope.State.OnboardingStep.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country.Name,
            GeneralAdviser = country.GeneralAdviser,
            PressSecretary = country.PressSecretary,
            SpecialAdvisers = country.SpecialAdvisers.ToList().AsReadOnly(),
            SovereignGems = country.SovereignGems
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult IntroduceAdvisersDecision(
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

        if (envelope?.State?.Account == null || envelope.State.OnboardingStep < OnboardingStep.DevelopmentPlansSelected)
        {
            var invalidPrecondition = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidOnboardingStep",
                Message = "You must select your national development plans before inducting your advisory council.",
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
                Message = "You do not have permission to modify another player's sovereign advisory council.",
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
            AdviserService.SynchronizeAdvisers(country);
        }

        envelope.State.OnboardingStep = OnboardingStep.AdvisersIntroduced;
        envelope.State.Account.CurrentStep = OnboardingStep.AdvisersIntroduced;
        envelope.SavedAt = DateTimeOffset.UtcNow;

        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        if (country != null)
        {
            AdviserService.SynchronizeAdvisers(country);
            var simTime = new RepublicTime(envelope.SavedAt, envelope.SavedAt);
            ExportState(country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: "Inaugural presidential advisory council inducted.");
        }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = "Inaugural presidential advisory council inducted. Principal Strategic Guide and Press Secretary active.",
            OnboardingStep = OnboardingStep.AdvisersIntroduced.ToString(),
            IsRegistered = true,
            IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
            CountryName = country?.Name ?? string.Empty,
            GeneralAdviser = country?.GeneralAdviser,
            PressSecretary = country?.PressSecretary,
            SpecialAdvisers = country?.SpecialAdvisers != null ? country.SpecialAdvisers.ToList().AsReadOnly() : SpecialAdviserSlot.CreateDefaultRoster().AsReadOnly(),
            SovereignGems = country?.SovereignGems ?? 500
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult GetOnboardingStatusDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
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
            catch
            {
                // envelope remains null
            }
        }

        var account = envelope?.State?.Account;
        var step = envelope?.State?.OnboardingStep ?? OnboardingStep.NotStarted;
        var country = envelope?.State?.World?.Countries?.FirstOrDefault(c => c.Id == "player-country" || c.IsFounded);

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Current onboarding stage: {step}",
            OnboardingStep = step.ToString(),
            IsRegistered = account != null,
            IsEmailVerified = account?.PersonalIdentity?.IsEmailVerified ?? false,
            PlayerDisplayName = account?.GetPublicIdentity() ?? string.Empty,
            CountryName = country?.Name ?? string.Empty,
            SelectedLeadershipArchetypes = account?.SelectedLeadershipArchetypes?.Select(a => a.ToString()).ToList() ?? (IReadOnlyList<string>)Array.Empty<string>(),
            LeadershipDoctrineTitle = account?.LeadershipDoctrineTitle ?? string.Empty,
            SelectedDevelopmentPlans = account?.SelectedDevelopmentPlans?.Select(p => p.ToString()).ToList() ?? (IReadOnlyList<string>)Array.Empty<string>(),
            SelectedDevelopmentPlanNames = account?.SelectedDevelopmentPlans?.Select(p => NationalDevelopmentPlanRegistry.Get(p).DisplayName).ToList() ?? (IReadOnlyList<string>)Array.Empty<string>()
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    public static PresidentialActionResult ResendVerificationEmailDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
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
            catch { }
        }

        if (envelope?.State?.Account == null)
        {
            var noAcc = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AccountNotFound",
                Message = "Cannot resend verification email: No registered account found in current session."
            };
            TryWriteResultFile(targetStatePath, noAcc);
            return noAcc;
        }

        var identityService = new PlayerIdentityService();
        var (success, msg, email) = identityService.ResendVerificationEmail(envelope.State.Account);
        if (!success)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "ResendCooldown",
                Message = msg,
                IsRegistered = true,
                IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                PlayerDisplayName = envelope.State.Account.GetPublicIdentity()
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        envelope.SavedAt = DateTimeOffset.UtcNow;
        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        var okResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = msg,
            VerificationToken = envelope.State.Account.PersonalIdentity.VerificationToken ?? string.Empty,
            VerificationEmailSubject = email?.Subject ?? string.Empty,
            VerificationEmailBody = email?.Body ?? string.Empty,
            VerificationEmailSender = email?.Sender ?? string.Empty,
            VerificationEmailRecipient = email?.RecipientEmail ?? string.Empty,
            VerificationButtonText = email?.ButtonText ?? "Verify Email",
            OnboardingStep = envelope.State.OnboardingStep.ToString(),
            IsRegistered = true,
            IsEmailVerified = false,
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity()
        };
        TryWriteResultFile(targetStatePath, okResult);
        return okResult;
    }

    public static PresidentialActionResult VerifyEmailDecision(
        string token,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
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
            catch
            {
                // handle below
            }
        }

        if (envelope?.State?.Account == null)
        {
            var noAccountResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AccountNotFound",
                Message = "Cannot verify email: No registered player account exists in current save session."
            };
            TryWriteResultFile(targetStatePath, noAccountResult);
            return noAccountResult;
        }

        var identityService = new PlayerIdentityService();
        var (success, message) = identityService.VerifyEmail(envelope.State.Account, token);
        if (!success)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidVerificationToken",
                Message = message,
                IsRegistered = true,
                IsEmailVerified = false,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                PlayerDisplayName = envelope.State.Account.GetPublicIdentity()
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        envelope.State.OnboardingStep = OnboardingStep.EmailVerified;
        envelope.SavedAt = DateTimeOffset.UtcNow;
        var serializer = new JsonStateSerializer();
        AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = message,
            IsRegistered = true,
            IsEmailVerified = true,
            OnboardingStep = OnboardingStep.EmailVerified.ToString(),
            PlayerDisplayName = envelope.State.Account.GetPublicIdentity()
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    public static PresidentialActionResult RegisterAccountDecision(
        string firstName,
        string lastName,
        string email,
        string dateOfBirthString,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        DateOnly? referenceDate = null,
        string gender = "Female",
        string? username = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? Path.ChangeExtension(targetStatePath, ".sav");

        if (!DateOnly.TryParse(dateOfBirthString, out var dob))
        {
            var invalidDobResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidDateOfBirth",
                Message = "Please provide a valid date of birth in YYYY-MM-DD format."
            };
            TryWriteResultFile(targetStatePath, invalidDobResult);
            return invalidDobResult;
        }

        var identityService = new PlayerIdentityService();
        var (isValid, validationMessage) = identityService.ValidateRegistration(firstName, lastName, email, dob, referenceDate);
        if (!isValid)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "ValidationFailed",
                Message = validationMessage
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        SaveEnvelope<FullGameState>? envelope = null;
        if (File.Exists(targetSavePath))
        {
            try
            {
                envelope = LoadAuthoritativeState(targetSavePath);
            }
            catch
            {
                // envelope will be created fresh if corrupted or empty
            }
        }

        var cleanEmail = email.Trim().ToLowerInvariant();
        if (envelope?.State?.Account != null &&
            string.Equals(envelope.State.Account.PersonalIdentity.EmailAddress, cleanEmail, StringComparison.OrdinalIgnoreCase))
        {
            var dupResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "DuplicateAccount",
                Message = $"An account associated with '{cleanEmail}' already exists. Please verify your email or continue onboarding.",
                IsRegistered = true,
                IsEmailVerified = envelope.State.Account.PersonalIdentity.IsEmailVerified,
                OnboardingStep = envelope.State.OnboardingStep.ToString(),
                PlayerDisplayName = envelope.State.Account.GetPublicIdentity(),
                VerificationToken = envelope.State.Account.PersonalIdentity.VerificationToken ?? string.Empty,
                VerificationEmailSubject = envelope.State.Account.PersonalIdentity.PendingVerificationEmail?.Subject ?? string.Empty,
                VerificationEmailBody = envelope.State.Account.PersonalIdentity.PendingVerificationEmail?.Body ?? string.Empty,
                VerificationEmailSender = envelope.State.Account.PersonalIdentity.PendingVerificationEmail?.Sender ?? string.Empty,
                VerificationEmailRecipient = envelope.State.Account.PersonalIdentity.PendingVerificationEmail?.RecipientEmail ?? cleanEmail,
                VerificationButtonText = envelope.State.Account.PersonalIdentity.PendingVerificationEmail?.ButtonText ?? "Verify Email"
            };
            TryWriteResultFile(targetStatePath, dupResult);
            return dupResult;
        }

        var account = identityService.RegisterAccount(firstName, lastName, email, dob, referenceDate, gender: gender);
        if (!string.IsNullOrWhiteSpace(username))
        {
            account.PersonalIdentity.Username = username.Trim();
            if (string.IsNullOrWhiteSpace(account.DisplayName))
            {
                account.DisplayName = username.Trim();
            }
        }
        var pendingEmail = account.PersonalIdentity.PendingVerificationEmail;

        if (envelope?.State != null)
        {
            envelope.State.Account = account;
            envelope.State.OnboardingStep = OnboardingStep.AccountRegistered;
            envelope.SavedAt = DateTimeOffset.UtcNow;
            var serializer = new JsonStateSerializer();
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));
        }
        else
        {
            var launchEpoch = new DateTimeOffset(2027, 2, 10, 0, 0, 0, TimeSpan.FromHours(1));
            var fullState = new FullGameState
            {
                SaveName = "session",
                SaveTimestamp = launchEpoch,
                Account = account,
                OnboardingStep = OnboardingStep.AccountRegistered
            };
            envelope = new SaveEnvelope<FullGameState>
            {
                FormatVersion = 1,
                SavedAt = launchEpoch,
                State = fullState
            };
            var serializer = new JsonStateSerializer();
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));
        }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Account for {account.DisplayName} registered successfully. A verification code has been dispatched to {account.PersonalIdentity.EmailAddress}.",
            VerificationToken = account.PersonalIdentity.VerificationToken ?? string.Empty,
            VerificationEmailSubject = pendingEmail?.Subject ?? string.Empty,
            VerificationEmailBody = pendingEmail?.Body ?? string.Empty,
            VerificationEmailSender = pendingEmail?.Sender ?? string.Empty,
            VerificationEmailRecipient = pendingEmail?.RecipientEmail ?? account.PersonalIdentity.EmailAddress,
            VerificationButtonText = pendingEmail?.ButtonText ?? "Verify Email",
            OnboardingStep = OnboardingStep.AccountRegistered.ToString(),
            IsRegistered = true,
            IsEmailVerified = false,
            PlayerDisplayName = account.GetPublicIdentity(),
            PlayerGender = account.PersonalIdentity.Gender,
            PlayerTitle = account.PersonalIdentity.HonorificTitle,
            PlayerAvatar = account.PersonalIdentity.AvatarSymbol
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

}
