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

internal static class PresidentialRequestRouter
{
    private static readonly object RequestProcessingLock = new();

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch { /* best-effort deletion */ }
    }

    public static PresidentialActionResult? ProcessPendingDecisionRequest(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestFilePath = null)
    {
        lock (RequestProcessingLock)
        {
            var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
            var targetRequestPath = requestFilePath ?? ResolveDefaultRequestFilePath(targetStatePath);

            if (!File.Exists(targetRequestPath))
            {
                return null;
            }

            string rawJson;
            try
            {
                rawJson = File.ReadAllText(targetRequestPath);
            }
            catch (IOException)
            {
                // Transient file lock while client finishes writing; wait briefly and retry
                System.Threading.Thread.Sleep(50);
                try
                {
                    rawJson = File.ReadAllText(targetRequestPath);
                }
                catch
                {
                    return null;
                }
            }
            catch
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                // Brief pause in case client just created the file handle but hasn't flushed bytes yet
                System.Threading.Thread.Sleep(50);
                try
                {
                    rawJson = File.ReadAllText(targetRequestPath);
                }
                catch { }

                if (string.IsNullOrWhiteSpace(rawJson))
                {
                    var emptyResult = CreateInvalidInputResult(
                        targetStatePath,
                        "Decision request file was empty or contained no readable JSON content.");
                    TryWriteResultFile(targetStatePath, emptyResult);
                    TryDeleteFile(targetRequestPath);
                    return emptyResult;
                }
            }

            string? requestId = null;
            double proposedRate;
            bool confirmed;

            try
            {
                using var doc = JsonDocument.Parse(rawJson);
                var root = doc.RootElement;

                if (root.ValueKind != JsonValueKind.Object)
                {
                    var invalidObjectResult = CreateInvalidInputResult(
                        targetStatePath,
                        "Decision request must be a JSON object.",
                        requestId);
                    TryWriteResultFile(targetStatePath, invalidObjectResult);
                    TryDeleteFile(targetRequestPath);
                    return invalidObjectResult;
                }

                if (root.TryGetProperty("request_id", out var reqIdEl) && reqIdEl.ValueKind == JsonValueKind.String)
                {
                    requestId = reqIdEl.GetString();
                }

                // Check for explicit action / request_type
                string? action = null;
                if (root.TryGetProperty("action", out var actionEl) && actionEl.ValueKind == JsonValueKind.String)
                {
                    action = actionEl.GetString();
                }
                else if (root.TryGetProperty("request_type", out var reqTypeEl) && reqTypeEl.ValueKind == JsonValueKind.String)
                {
                    action = reqTypeEl.GetString();
                }

                var command = action?.Trim().ToLowerInvariant() ?? "";
                if (command == "enterprise")
                {
                    string Field(string key) => root.TryGetProperty(key,out var item) && item.ValueKind == JsonValueKind.String
                        ? item.GetString() ?? "" : "";
                    try
                    {
                        return InternationalDecisionService.EnterpriseAction(Field("choice"),Field("id"),Field("market"),
                            targetStatePath,saveFilePath,requestId);
                    }
                    finally { TryDeleteFile(targetRequestPath); }
                }
                if (command is "play_clock" or "opposition_action")
                {
                    try
                    {
                        long? seconds = command == "play_clock" && root.TryGetProperty("played_seconds", out var elapsed)
                            && elapsed.ValueKind == JsonValueKind.Number && elapsed.TryGetInt64(out var value) ? value : null;
                        var activity = command == "opposition_action" && root.TryGetProperty("activity", out var choice)
                            && choice.ValueKind == JsonValueKind.String ? choice.GetString() : null;
                        return ElectionDecisionService.ApplyElectionDecision(true, targetStatePath, saveFilePath,
                            requestId, seconds, activity);
                    }
                    finally { TryDeleteFile(targetRequestPath); }
                }

                // Verify roles from the authoritative save, including legacy requests without an action.
                if (command is not ("register_account" or "register_candidate" or "register" or "onboarding_status"
                    or "get_onboarding_status" or "refresh_governance" or "login" or "login_account")
                    && (File.Exists(saveFilePath) || File.Exists(Path.ChangeExtension(targetStatePath, ".sav"))))
                {
                    var (_, nation, _, _, _, _) = ResolveAuthoritativeCountry(targetStatePath, saveFilePath, requestId, "check mandate");
                    if (nation?.History.Career.Opposition == true)
                    {
                        var denied = CreateInvalidInputResult(targetStatePath, "Only the governing party can issue executive orders. Open Opposition to organize.", requestId);
                        TryWriteResultFile(targetStatePath, denied);
                        TryDeleteFile(targetRequestPath);
                        return denied;
                    }
                }
                if (!string.IsNullOrWhiteSpace(action))
                {
                    var normalizedAction = action.Trim().ToLowerInvariant();
                    if (normalizedAction is "register_account" or "register_candidate" or "register")
                    {
                        string firstName = string.Empty;
                        if (root.TryGetProperty("first_name", out var fnEl) && fnEl.ValueKind == JsonValueKind.String)
                        {
                            firstName = fnEl.GetString() ?? string.Empty;
                        }

                        string lastName = string.Empty;
                        if (root.TryGetProperty("last_name", out var lnEl) && lnEl.ValueKind == JsonValueKind.String)
                        {
                            lastName = lnEl.GetString() ?? string.Empty;
                        }

                        string username = string.Empty;
                        if (root.TryGetProperty("username", out var uEl) && uEl.ValueKind == JsonValueKind.String)
                        {
                            username = uEl.GetString() ?? string.Empty;
                        }

                        string email = string.Empty;
                        if (root.TryGetProperty("email", out var emEl) && emEl.ValueKind == JsonValueKind.String)
                        {
                            email = emEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("email_address", out var emaEl) && emaEl.ValueKind == JsonValueKind.String)
                        {
                            email = emaEl.GetString() ?? string.Empty;
                        }

                        if (string.IsNullOrWhiteSpace(email))
                        {
                            if (!string.IsNullOrWhiteSpace(username))
                                email = $"{username.Trim().ToLowerInvariant()}@republic.net";
                            else if (!string.IsNullOrWhiteSpace(firstName) && !string.IsNullOrWhiteSpace(lastName))
                                email = $"{firstName.Trim().ToLowerInvariant()}.{lastName.Trim().ToLowerInvariant()}@republic.net";
                            else
                                email = "candidate@republic.net";
                        }

                        string dob = string.Empty;
                        if (root.TryGetProperty("date_of_birth", out var dobEl) && dobEl.ValueKind == JsonValueKind.String)
                        {
                            dob = dobEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("dob", out var dEl) && dEl.ValueKind == JsonValueKind.String)
                        {
                            dob = dEl.GetString() ?? string.Empty;
                        }

                        if (string.IsNullOrWhiteSpace(dob))
                        {
                            dob = "1990-01-01";
                        }

                        string gender = "Female";
                        if (root.TryGetProperty("gender", out var gEl) && gEl.ValueKind == JsonValueKind.String)
                        {
                            gender = gEl.GetString() ?? "Female";
                        }

                        try
                        {
                            return RegisterAccountDecision(firstName, lastName, email, dob, targetStatePath, saveFilePath, requestId, gender: gender, username: username);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "verify_email" or "verify_token" or "email_verification")

                    {

                        string token = string.Empty;

                        if (root.TryGetProperty("token", out var tokEl) && tokEl.ValueKind == JsonValueKind.String)

                        {

                            token = tokEl.GetString() ?? string.Empty;

                        }

                        else if (root.TryGetProperty("code", out var codeEl) && codeEl.ValueKind == JsonValueKind.String)

                        {

                            token = codeEl.GetString() ?? string.Empty;

                        }

                        else if (root.TryGetProperty("verification_code", out var vcEl) && vcEl.ValueKind == JsonValueKind.String)

                        {

                            token = vcEl.GetString() ?? string.Empty;

                        }

                        try

                        {

                            return VerifyEmailDecision(token, targetStatePath, saveFilePath, requestId);

                        }

                        finally

                        {

                            TryDeleteFile(targetRequestPath);

                        }

                    }

                                        if (normalizedAction is "resend_verification_email" or "resend_email" or "resend_token")
                    {
                        try
                        {
                            return ResendVerificationEmailDecision(targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "onboarding_status" or "get_onboarding_status")

                    {

                        try

                        {

                            return GetOnboardingStatusDecision(targetStatePath, saveFilePath, requestId);

                        }

                        finally

                        {

                            TryDeleteFile(targetRequestPath);

                        }

                    }

                    if (normalizedAction is "create_country" or "found_country")
                    {
                        string countryName = string.Empty;
                        if (root.TryGetProperty("country_name", out var cNameEl) && cNameEl.ValueKind == JsonValueKind.String)
                        {
                            countryName = cNameEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("name", out var nameEl) && nameEl.ValueKind == JsonValueKind.String)
                        {
                            countryName = nameEl.GetString() ?? string.Empty;
                        }

                        try
                        {
                            NationalFlag? flag = null;
                            if (root.TryGetProperty("flag_data", out var design) && design.ValueKind != JsonValueKind.Null)
                            {
                                try
                                {
                                    flag = design.Deserialize<NationalFlag>();
                                }
                                catch (JsonException)
                                {
                                    var error = CreateInvalidInputResult(targetStatePath, "Malformed flag data.", requestId);
                                    TryWriteResultFile(targetStatePath, error);
                                    return error;
                                }
                            }
                            return CreateOrLoadCountry(countryName, targetStatePath, saveFilePath, requestId, flag);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "select_leadership" or "select_leadership_identity" or "leadership_selection")
                    {
                        var archetypesList = new List<string>();

                        if (root.TryGetProperty("archetypes", out var archEl) && archEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in archEl.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                                {
                                    archetypesList.Add(item.GetString()!.Trim());
                                }
                            }
                        }
                        else if (root.TryGetProperty("selected_archetypes", out var saEl) && saEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in saEl.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                                {
                                    archetypesList.Add(item.GetString()!.Trim());
                                }
                            }
                        }

                        if (root.TryGetProperty("archetype1", out var a1El) && a1El.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(a1El.GetString()))
                        {
                            archetypesList.Add(a1El.GetString()!.Trim());
                        }

                        if (root.TryGetProperty("archetype2", out var a2El) && a2El.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(a2El.GetString()))
                        {
                            archetypesList.Add(a2El.GetString()!.Trim());
                        }

                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        try
                        {
                            return SelectLeadershipDecision(archetypesList, targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "enter_campaign_hq" or "enter_campaign" or "campaign_hq")
                    {
                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        try
                        {
                            return EnterCampaignHeadquartersDecision(targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "court_interest_group" or "court_group" or "court_stakeholder" or "campaign_move")
                    {
                        string groupId = "ig_industrialists";
                        if (root.TryGetProperty("group_id", out var gidEl) && gidEl.ValueKind == JsonValueKind.String)
                        {
                            groupId = gidEl.GetString() ?? "ig_industrialists";
                        }

                        decimal cost = 200_000m;
                        if (root.TryGetProperty("cost", out var cEl) && cEl.TryGetDecimal(out var decVal))
                        {
                            cost = decVal;
                        }
                        else if (root.TryGetProperty("expenditure_repu", out var expEl) && expEl.TryGetDecimal(out var decVal2))
                        {
                            cost = decVal2;
                        }

                        string pledge = "National Partnership Charter";
                        if (root.TryGetProperty("pledge", out var plEl) && plEl.ValueKind == JsonValueKind.String)
                        {
                            pledge = plEl.GetString() ?? "National Partnership Charter";
                        }

                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        try
                        {
                            if (normalizedAction == "campaign_move")
                            {
                                var move = root.TryGetProperty("move", out var field) ? field.GetString() : "";
                                return CampaignDecisionService.CourtInterestGroupDecisionAction(groupId, cost, pledge,
                                    targetStatePath, saveFilePath, requestId, reqAccId, reqCid, move ?? "");
                            }
                            return CourtInterestGroupDecisionAction(groupId, cost, pledge, targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "execute_campaign_decision" or "campaign_decision")
                    {
                        string decId = "";
                        if (root.TryGetProperty("decision_id", out var dEl) && dEl.ValueKind == JsonValueKind.String)
                        {
                            decId = dEl.GetString()!;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            decId = idEl.GetString()!;
                        }

                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        try
                        {
                            return ExecuteCampaignDecisionAction(decId, targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "resolve_campaign_election" or "resolve_election" or "election_night" or "start_election")
                    {
                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        try
                        {
                            return ResolveElectionDecisionAction(targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "assume_office" or "in_office")
                    {
                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        string? prefTitle = null;
                        if (root.TryGetProperty("preferred_title", out var ptEl) && ptEl.ValueKind == JsonValueKind.String)
                            prefTitle = ptEl.GetString();
                        else if (root.TryGetProperty("player_display_name", out var pdnEl) && pdnEl.ValueKind == JsonValueKind.String)
                            prefTitle = pdnEl.GetString();
                        else if (root.TryGetProperty("official_title", out var otEl) && otEl.ValueKind == JsonValueKind.String)
                            prefTitle = otEl.GetString();

                        try
                        {
                            return AssumeOfficeDecisionAction(targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid, preferredTitle: prefTitle);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "introduce_advisers" or "confirm_advisers" or "advisers_introduced")
                    {
                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        try
                        {
                            return IntroduceAdvisersDecision(targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "unlock_special_adviser" or "unlock_adviser")
                    {
                        int slotNum = 2;
                        if (root.TryGetProperty("slot_number", out var snEl) && snEl.TryGetInt32(out var parsedSlot))
                        {
                            slotNum = parsedSlot;
                        }
                        else if (root.TryGetProperty("slot", out var sEl) && sEl.TryGetInt32(out var parsedSlot2))
                        {
                            slotNum = parsedSlot2;
                        }

                        string method = "gems";
                        if (root.TryGetProperty("unlock_method", out var mEl) && mEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(mEl.GetString()))
                        {
                            method = mEl.GetString()!.Trim();
                        }
                        else if (root.TryGetProperty("method", out var mEl2) && mEl2.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(mEl2.GetString()))
                        {
                            method = mEl2.GetString()!.Trim();
                        }

                        string? reqAccId = root.TryGetProperty("account_id", out var accEl) ? accEl.GetString() : null;
                        string? reqCid = root.TryGetProperty("country_id", out var cidEl) ? cidEl.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid) && root.TryGetProperty("target_country_id", out var tcidEl))
                        {
                            reqCid = tcidEl.GetString();
                        }

                        try
                        {
                            return UnlockSpecialAdviserDecision(slotNum, method, targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId, targetCountryId: reqCid);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "select_development_plans" or "select_development_plan" or "development_plans_selection" or "development_agenda")
                    {
                        var plansList = new List<string>();

                        if (root.TryGetProperty("plans", out var plansEl) && plansEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in plansEl.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                                {
                                    plansList.Add(item.GetString()!.Trim());
                                }
                            }
                        }
                        else if (root.TryGetProperty("development_plans", out var dpEl) && dpEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in dpEl.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                                {
                                    plansList.Add(item.GetString()!.Trim());
                                }
                            }
                        }
                        else if (root.TryGetProperty("selected_plans", out var spEl) && spEl.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var item in spEl.EnumerateArray())
                            {
                                if (item.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(item.GetString()))
                                {
                                    plansList.Add(item.GetString()!.Trim());
                                }
                            }
                        }

                        for (int i = 1; i <= 4; i++)
                        {
                            if (root.TryGetProperty($"plan{i}", out var pEl) && pEl.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(pEl.GetString()))
                            {
                                plansList.Add(pEl.GetString()!.Trim());
                            }
                        }

                        string? reqAccId2 = root.TryGetProperty("account_id", out var accEl2) ? accEl2.GetString() : null;
                        string? reqCid2 = root.TryGetProperty("country_id", out var cidEl2) ? cidEl2.GetString() : null;
                        if (string.IsNullOrWhiteSpace(reqCid2) && root.TryGetProperty("target_country_id", out var tcidEl2))
                        {
                            reqCid2 = tcidEl2.GetString();
                        }

                        try
                        {
                            return SelectDevelopmentPlansDecision(plansList, targetStatePath, saveFilePath, requestId, requestingAccountId: reqAccId2, targetCountryId: reqCid2);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "load_save" or "resume_save")
                    {
                        string? specifiedSave = null;
                        if (root.TryGetProperty("save_file", out var sFileEl) && sFileEl.ValueKind == JsonValueKind.String)
                        {
                            specifiedSave = sFileEl.GetString();
                        }
                        else if (root.TryGetProperty("path", out var pEl) && pEl.ValueKind == JsonValueKind.String)
                        {
                            specifiedSave = pEl.GetString();
                        }

                        try
                        {
                            return ResumeFromSave(specifiedSave ?? saveFilePath, targetStatePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "project" or "start_project")
                    {
                        string projectType = "Road";
                        if (root.TryGetProperty("project_type", out var pTypeEl) && pTypeEl.ValueKind == JsonValueKind.String)
                        {
                            projectType = pTypeEl.GetString() ?? "Road";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            projectType = tEl.GetString() ?? "Road";
                        }

                        bool projectConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var projConfEl) && (projConfEl.ValueKind == JsonValueKind.True || projConfEl.ValueKind == JsonValueKind.False))
                        {
                            projectConfirmed = projConfEl.GetBoolean();
                        }

                        string procurementType = "open_competitive";
                        if (root.TryGetProperty("procurement_type", out var ptEl) && ptEl.ValueKind == JsonValueKind.String)
                        {
                            procurementType = ptEl.GetString() ?? "open_competitive";
                        }
                        else if (root.TryGetProperty("procurement", out var pcmEl) && pcmEl.ValueKind == JsonValueKind.String)
                        {
                            procurementType = pcmEl.GetString() ?? "open_competitive";
                        }

                        try
                        {
                            return ApplyProjectDecision(projectType, projectConfirmed, targetStatePath, saveFilePath, requestId, procurementType);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction == "refresh_governance")
                    {
                        try
                        {
                            return RefreshGovernance(targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction == "rural_road_commitment")
                    {
                        string option = root.TryGetProperty("option", out var optionElement)
                            && optionElement.ValueKind == JsonValueKind.String ? optionElement.GetString() ?? "" : "";
                        try
                        {
                            return ApplyRuralRoadCommitment(option, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "campaign_rally" or "rally" or "campaign")
                    {
                        bool rallyConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var rConfEl) && (rConfEl.ValueKind == JsonValueKind.True || rConfEl.ValueKind == JsonValueKind.False))
                        {
                            rallyConfirmed = rConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyCampaignRallyDecision(rallyConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "contest_election" or "hold_election" or "election")
                    {
                        bool electConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var eConfEl) && (eConfEl.ValueKind == JsonValueKind.True || eConfEl.ValueKind == JsonValueKind.False))
                        {
                            electConfirmed = eConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyElectionDecision(electConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "appoint_minister" or "cabinet" or "cabinet_appointment")
                    {
                        string portfolio = "Finance";
                        if (root.TryGetProperty("portfolio", out var pEl) && pEl.ValueKind == JsonValueKind.String)
                        {
                            portfolio = pEl.GetString() ?? "Finance";
                        }

                        string candidateType = "technocrat";
                        if (root.TryGetProperty("candidate_type", out var cTypeEl) && cTypeEl.ValueKind == JsonValueKind.String)
                        {
                            candidateType = cTypeEl.GetString() ?? "technocrat";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            candidateType = tEl.GetString() ?? "technocrat";
                        }

                        bool cabinetConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cabConfEl) && (cabConfEl.ValueKind == JsonValueKind.True || cabConfEl.ValueKind == JsonValueKind.False))
                        {
                            cabinetConfirmed = cabConfEl.GetBoolean();
                        }

                        try
                        {
                            string mode = root.TryGetProperty("appointment_mode", out var method) ? method.GetString() ?? "" : "standard";
                            int? revision = root.TryGetProperty("cabinet_revision", out var version) && version.TryGetInt32(out var number) ? number : null;
                            return DomesticDecisionService.ApplyCabinetAppointmentDecision(portfolio, candidateType, cabinetConfirmed,
                                targetStatePath, saveFilePath, requestId, mode, revision);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "town_hall" or "public_address" or "townhall")
                    {
                        bool townHallConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var thConfEl) && (thConfEl.ValueKind == JsonValueKind.True || thConfEl.ValueKind == JsonValueKind.False))
                        {
                            townHallConfirmed = thConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyTownHallDecision(townHallConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "crisis_response" or "emergency_decree" or "crisis")
                    {
                        string decreeType = "austerity";
                        if (root.TryGetProperty("decree_type", out var dTypeEl) && dTypeEl.ValueKind == JsonValueKind.String)
                        {
                            decreeType = dTypeEl.GetString() ?? "austerity";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            decreeType = tEl.GetString() ?? "austerity";
                        }

                        bool crisisConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cConfEl) && (cConfEl.ValueKind == JsonValueKind.True || cConfEl.ValueKind == JsonValueKind.False))
                        {
                            crisisConfirmed = cConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyCrisisResponseDecision(decreeType, crisisConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "cos_recommendation" or "chief_of_staff_decision" or "recommendation_decision")
                    {
                        string recId = string.Empty;
                        if (root.TryGetProperty("recommendation_id", out var rIdEl) && rIdEl.ValueKind == JsonValueKind.String)
                        {
                            recId = rIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            recId = idEl.GetString() ?? string.Empty;
                        }

                        string decision = "accept";
                        if (root.TryGetProperty("decision", out var decEl) && decEl.ValueKind == JsonValueKind.String)
                        {
                            decision = decEl.GetString() ?? "accept";
                        }
                        else if (root.TryGetProperty("action_type", out var atEl) && atEl.ValueKind == JsonValueKind.String)
                        {
                            decision = atEl.GetString() ?? "accept";
                        }

                        bool cosConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cosConfEl) && (cosConfEl.ValueKind == JsonValueKind.True || cosConfEl.ValueKind == JsonValueKind.False))
                        {
                            cosConfirmed = cosConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyChiefOfStaffDecision(recId, decision, cosConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "security_directive" or "security_response" or "threat_response")
                    {
                        string threatId = string.Empty;
                        if (root.TryGetProperty("threat_id", out var tIdEl) && tIdEl.ValueKind == JsonValueKind.String)
                        {
                            threatId = tIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var tidEl) && tidEl.ValueKind == JsonValueKind.String)
                        {
                            threatId = tidEl.GetString() ?? string.Empty;
                        }

                        string directive = "mobilize";
                        if (root.TryGetProperty("directive", out var dirEl) && dirEl.ValueKind == JsonValueKind.String)
                        {
                            directive = dirEl.GetString() ?? "mobilize";
                        }
                        else if (root.TryGetProperty("response", out var respEl) && respEl.ValueKind == JsonValueKind.String)
                        {
                            directive = respEl.GetString() ?? "mobilize";
                        }

                        bool secConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var secConfEl) && (secConfEl.ValueKind == JsonValueKind.True || secConfEl.ValueKind == JsonValueKind.False))
                        {
                            secConfirmed = secConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplySecurityDirective(threatId, directive, secConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "media_response" or "media_action" or "respond_media")
                    {
                        string reportId = string.Empty;
                        if (root.TryGetProperty("report_id", out var repIdEl) && repIdEl.ValueKind == JsonValueKind.String)
                        {
                            reportId = repIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var ridEl) && ridEl.ValueKind == JsonValueKind.String)
                        {
                            reportId = ridEl.GetString() ?? string.Empty;
                        }

                        string responseType = "statement";
                        if (root.TryGetProperty("response_type", out var rTypeEl) && rTypeEl.ValueKind == JsonValueKind.String)
                        {
                            responseType = rTypeEl.GetString() ?? "statement";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            responseType = tEl.GetString() ?? "statement";
                        }
                        else if (root.TryGetProperty("decision", out var decEl) && decEl.ValueKind == JsonValueKind.String)
                        {
                            responseType = decEl.GetString() ?? "statement";
                        }

                        bool mediaConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var mConfEl) && (mConfEl.ValueKind == JsonValueKind.True || mConfEl.ValueKind == JsonValueKind.False))
                        {
                            mediaConfirmed = mConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyMediaResponse(reportId, responseType, mediaConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "investment_decision" or "investment_action" or "invest_decision")
                    {
                        string proposalId = string.Empty;
                        if (root.TryGetProperty("proposal_id", out var propIdEl) && propIdEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = propIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var pidEl) && pidEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = pidEl.GetString() ?? string.Empty;
                        }

                        string decision = "accept";
                        if (root.TryGetProperty("decision", out var decEl) && decEl.ValueKind == JsonValueKind.String)
                        {
                            decision = decEl.GetString() ?? "accept";
                        }
                        else if (root.TryGetProperty("action_type", out var atEl) && atEl.ValueKind == JsonValueKind.String)
                        {
                            decision = atEl.GetString() ?? "accept";
                        }

                        bool investConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var iConfEl) && (iConfEl.ValueKind == JsonValueKind.True || iConfEl.ValueKind == JsonValueKind.False))
                        {
                            investConfirmed = iConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyInvestmentDecision(proposalId, decision, investConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "diplomatic_response" or "diplomacy_response")
                    {
                        string proposalId = string.Empty;
                        if (root.TryGetProperty("proposal_id", out var propIdEl) && propIdEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = propIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var pidEl) && pidEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = pidEl.GetString() ?? string.Empty;
                        }

                        string decision = "accept";
                        if (root.TryGetProperty("decision", out var decEl) && decEl.ValueKind == JsonValueKind.String)
                        {
                            decision = decEl.GetString() ?? "accept";
                        }

                        bool dipConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var dipConfEl) && (dipConfEl.ValueKind == JsonValueKind.True || dipConfEl.ValueKind == JsonValueKind.False))
                        {
                            dipConfirmed = dipConfEl.GetBoolean();
                        }

                        string? reason = null;
                        if (root.TryGetProperty("reason", out var reasonEl) && reasonEl.ValueKind == JsonValueKind.String)
                        {
                            reason = reasonEl.GetString();
                        }

                        try
                        {
                            if (string.Equals(decision, "reject", StringComparison.OrdinalIgnoreCase))
                            {
                                return ApplyRejectBilateralTrade(proposalId, reason, dipConfirmed, targetStatePath, saveFilePath, requestId);
                            }
                            else if (string.Equals(decision, "counter", StringComparison.OrdinalIgnoreCase))
                            {
                                string? newOffered = root.TryGetProperty("offered_resource", out var oEl) ? oEl.GetString() : null;
                                double? newOfferedQty = root.TryGetProperty("offered_quantity", out var oqEl) && oqEl.TryGetDouble(out var oq) ? oq : null;
                                string? newRequested = root.TryGetProperty("requested_resource", out var rEl) ? rEl.GetString() : null;
                                double? newRequestedQty = root.TryGetProperty("requested_quantity", out var rqEl) && rqEl.TryGetDouble(out var rq) ? rq : null;
                                double? newCurr = root.TryGetProperty("currency_payment", out var cpEl) && cpEl.TryGetDouble(out var cp) ? cp : null;
                                string? notes = root.TryGetProperty("notes", out var nEl) ? nEl.GetString() : null;

                                return ApplyTradeCounterProposal(proposalId, newOffered, newOfferedQty, newRequested, newRequestedQty, newCurr, notes, dipConfirmed, targetStatePath, saveFilePath, requestId);
                            }
                            else
                            {
                                return ApplyAcceptBilateralTrade(proposalId, dipConfirmed, targetStatePath, saveFilePath, requestId);
                            }
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "propose_bilateral_trade" or "propose_trade" or "create_trade_proposal")
                    {
                        string targetCountryId = string.Empty;
                        if (root.TryGetProperty("target_country_id", out var tcIdEl) && tcIdEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = tcIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("partner_id", out var pIdEl) && pIdEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = pIdEl.GetString() ?? string.Empty;
                        }

                        string? offeredResource = root.TryGetProperty("offered_resource", out var oEl) ? oEl.GetString() :
                            (root.TryGetProperty("offered_resource_type", out var ortEl) ? ortEl.GetString() : null);

                        double offeredQty = 0.0;
                        if (root.TryGetProperty("offered_quantity", out var oqEl) && oqEl.TryGetDouble(out var oqVal))
                        {
                            offeredQty = oqVal;
                        }

                        string? requestedResource = root.TryGetProperty("requested_resource", out var rEl) ? rEl.GetString() :
                            (root.TryGetProperty("requested_resource_type", out var rrtEl) ? rrtEl.GetString() : null);

                        double requestedQty = 0.0;
                        if (root.TryGetProperty("requested_quantity", out var rqEl) && rqEl.TryGetDouble(out var rqVal))
                        {
                            requestedQty = rqVal;
                        }

                        double currencyPayment = 0.0;
                        if (root.TryGetProperty("currency_payment", out var cpEl) && cpEl.TryGetDouble(out var cpVal))
                        {
                            currencyPayment = cpVal;
                        }
                        else if (root.TryGetProperty("cash_payment", out var cashEl) && cashEl.TryGetDouble(out var cashVal))
                        {
                            currencyPayment = cashVal;
                        }

                        bool isRecurring = false;
                        if (root.TryGetProperty("is_recurring", out var irEl) && (irEl.ValueKind == JsonValueKind.True || irEl.ValueKind == JsonValueKind.False))
                        {
                            isRecurring = irEl.GetBoolean();
                        }

                        int totalCycles = 1;
                        if (root.TryGetProperty("total_cycles", out var tcEl) && tcEl.TryGetInt32(out var tcVal))
                        {
                            totalCycles = tcVal;
                        }
                        else if (root.TryGetProperty("cycles", out var cEl) && cEl.TryGetInt32(out var cVal))
                        {
                            totalCycles = cVal;
                        }

                        string? notes = root.TryGetProperty("notes", out var nEl) ? nEl.GetString() : null;

                        bool tradeConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var tConfEl) && (tConfEl.ValueKind == JsonValueKind.True || tConfEl.ValueKind == JsonValueKind.False))
                        {
                            tradeConfirmed = tConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyBilateralTradeProposal(
                                targetCountryId,
                                offeredResource,
                                offeredQty,
                                requestedResource,
                                requestedQty,
                                currencyPayment,
                                isRecurring,
                                totalCycles,
                                notes,
                                tradeConfirmed,
                                targetStatePath,
                                saveFilePath,
                                requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "counter_trade_proposal" or "counter_trade" or "trade_counter")
                    {
                        string proposalId = string.Empty;
                        if (root.TryGetProperty("proposal_id", out var pIdEl) && pIdEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = pIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = idEl.GetString() ?? string.Empty;
                        }

                        string? newOffered = root.TryGetProperty("offered_resource", out var oEl) ? oEl.GetString() : null;
                        double? newOfferedQty = root.TryGetProperty("offered_quantity", out var oqEl) && oqEl.TryGetDouble(out var oq) ? oq : null;
                        string? newRequested = root.TryGetProperty("requested_resource", out var rEl) ? rEl.GetString() : null;
                        double? newRequestedQty = root.TryGetProperty("requested_quantity", out var rqEl) && rqEl.TryGetDouble(out var rq) ? rq : null;
                        double? newCurr = root.TryGetProperty("currency_payment", out var cpEl) && cpEl.TryGetDouble(out var cp) ? cp : null;
                        string? notes = root.TryGetProperty("notes", out var nEl) ? nEl.GetString() : null;

                        bool counterConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cConfEl) && (cConfEl.ValueKind == JsonValueKind.True || cConfEl.ValueKind == JsonValueKind.False))
                        {
                            counterConfirmed = cConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyTradeCounterProposal(
                                proposalId,
                                newOffered,
                                newOfferedQty,
                                newRequested,
                                newRequestedQty,
                                newCurr,
                                notes,
                                counterConfirmed,
                                targetStatePath,
                                saveFilePath,
                                requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "accept_bilateral_trade" or "accept_trade")
                    {
                        string proposalId = string.Empty;
                        if (root.TryGetProperty("proposal_id", out var pIdEl) && pIdEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = pIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = idEl.GetString() ?? string.Empty;
                        }

                        bool acceptConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var aConfEl) && (aConfEl.ValueKind == JsonValueKind.True || aConfEl.ValueKind == JsonValueKind.False))
                        {
                            acceptConfirmed = aConfEl.GetBoolean();
                        }

                        string dealType = "transparent";
                        if (root.TryGetProperty("deal_type", out var dtEl) && dtEl.ValueKind == JsonValueKind.String)
                        {
                            dealType = dtEl.GetString() ?? "transparent";
                        }
                        else if (root.TryGetProperty("is_exclusive", out var exEl) && exEl.ValueKind == JsonValueKind.True)
                        {
                            dealType = "exclusive";
                        }

                        try
                        {
                            return ApplyAcceptBilateralTrade(proposalId, acceptConfirmed, targetStatePath, saveFilePath, requestId, dealType);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "resource_concession" or "grant_resource_concession" or "concession_decision" or "concession")
                    {
                        string concessionType = "Mining";
                        if (root.TryGetProperty("concession_type", out var ctEl) && ctEl.ValueKind == JsonValueKind.String)
                        {
                            concessionType = ctEl.GetString() ?? "Mining";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            concessionType = tEl.GetString() ?? "Mining";
                        }

                        string beneficiary = "connected_firm";
                        if (root.TryGetProperty("beneficiary", out var bEl) && bEl.ValueKind == JsonValueKind.String)
                        {
                            beneficiary = bEl.GetString() ?? "connected_firm";
                        }
                        else if (root.TryGetProperty("procurement_type", out var ptEl) && ptEl.ValueKind == JsonValueKind.String)
                        {
                            beneficiary = ptEl.GetString() ?? "connected_firm";
                        }

                        bool conf = true;
                        if (root.TryGetProperty("confirmed", out var rcConfEl) && (rcConfEl.ValueKind == JsonValueKind.True || rcConfEl.ValueKind == JsonValueKind.False))
                        {
                            conf = rcConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyResourceConcessionDecision(concessionType, beneficiary, conf, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "divert_aid" or "divert_loan" or "aid_decision" or "foreign_aid" or "loan_decision")
                    {
                        string actType = "divert";
                        if (root.TryGetProperty("action_type", out var atEl) && atEl.ValueKind == JsonValueKind.String)
                        {
                            actType = atEl.GetString() ?? "divert";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            actType = tEl.GetString() ?? "divert";
                        }

                        double amt = 2_000_000.0;
                        if (root.TryGetProperty("amount", out var amtEl) && amtEl.ValueKind == JsonValueKind.Number)
                        {
                            amt = amtEl.GetDouble();
                        }

                        string src = "IMF Development Facility";
                        if (root.TryGetProperty("aid_source", out var asEl) && asEl.ValueKind == JsonValueKind.String)
                        {
                            src = asEl.GetString() ?? "IMF Development Facility";
                        }
                        else if (root.TryGetProperty("source", out var sEl) && sEl.ValueKind == JsonValueKind.String)
                        {
                            src = sEl.GetString() ?? "IMF Development Facility";
                        }

                        bool conf = true;
                        if (root.TryGetProperty("confirmed", out var aidConfEl) && (aidConfEl.ValueKind == JsonValueKind.True || aidConfEl.ValueKind == JsonValueKind.False))
                        {
                            conf = aidConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyAidOrLoanDecision(actType, amt, src, conf, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "diplomatic_appointment" or "appoint_diplomat" or "appoint_envoy")
                    {
                        string postName = "Ambassador to United Nations";
                        if (root.TryGetProperty("post_name", out var pnEl) && pnEl.ValueKind == JsonValueKind.String)
                        {
                            postName = pnEl.GetString() ?? "Ambassador to United Nations";
                        }
                        else if (root.TryGetProperty("post", out var pEl) && pEl.ValueKind == JsonValueKind.String)
                        {
                            postName = pEl.GetString() ?? "Ambassador to United Nations";
                        }

                        string cType = "career_diplomat";
                        if (root.TryGetProperty("candidate_type", out var ctEl) && ctEl.ValueKind == JsonValueKind.String)
                        {
                            cType = ctEl.GetString() ?? "career_diplomat";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            cType = tEl.GetString() ?? "career_diplomat";
                        }

                        bool conf = true;
                        if (root.TryGetProperty("confirmed", out var dipConfEl) && (dipConfEl.ValueKind == JsonValueKind.True || dipConfEl.ValueKind == JsonValueKind.False))
                        {
                            conf = dipConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyDiplomaticAppointmentDecision(postName, cType, conf, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "reject_bilateral_trade" or "reject_trade")
                    {
                        string proposalId = string.Empty;
                        if (root.TryGetProperty("proposal_id", out var pIdEl) && pIdEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = pIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            proposalId = idEl.GetString() ?? string.Empty;
                        }

                        string? reason = root.TryGetProperty("reason", out var rEl) ? rEl.GetString() : null;
                        bool rejectConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var rConfEl) && (rConfEl.ValueKind == JsonValueKind.True || rConfEl.ValueKind == JsonValueKind.False))
                        {
                            rejectConfirmed = rConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyRejectBilateralTrade(proposalId, reason, rejectConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction == "hold_meeting")
                    {
                        try
                        {
                            var topic = root.TryGetProperty("topic", out var agendaTopic) && agendaTopic.ValueKind == JsonValueKind.String
                                ? agendaTopic.GetString() : null;
                            var delegated = root.TryGetProperty("delegate", out var chair) && chair.ValueKind == JsonValueKind.True;
                            return InternationalDecisionService.HoldMeeting(topic ?? "", delegated, targetStatePath, saveFilePath, requestId);
                        }
                        finally { TryDeleteFile(targetRequestPath); }
                    }

                    if (normalizedAction == "publish_project")
                    {
                        try
                        {
                            var id = root.TryGetProperty("project_id", out var value) && value.ValueKind == JsonValueKind.String
                                ? value.GetString() : null;
                            return InternationalDecisionService.PublishProject(id, targetStatePath, saveFilePath, requestId);
                        }
                        finally { TryDeleteFile(targetRequestPath); }
                    }

                    if (normalizedAction is "open_diplomatic_relation" or "open_relation")
                    {
                        string targetCountryId = string.Empty;
                        if (root.TryGetProperty("target_country_id", out var tcIdEl) && tcIdEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = tcIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("country_id", out var cIdEl) && cIdEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = cIdEl.GetString() ?? string.Empty;
                        }

                        bool openConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var oConfEl) && (oConfEl.ValueKind == JsonValueKind.True || oConfEl.ValueKind == JsonValueKind.False))
                        {
                            openConfirmed = oConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyOpenDiplomaticRelation(targetCountryId, openConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "recognize_diplomatic_relation" or "recognize_relation")
                    {
                        string targetCountryId = string.Empty;
                        if (root.TryGetProperty("target_country_id", out var tcIdEl) && tcIdEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = tcIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("country_id", out var cIdEl) && cIdEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = cIdEl.GetString() ?? string.Empty;
                        }

                        bool recConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var rConfEl) && (rConfEl.ValueKind == JsonValueKind.True || rConfEl.ValueKind == JsonValueKind.False))
                        {
                            recConfirmed = rConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyRecognizeDiplomaticRelation(targetCountryId, recConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "set_strategic_direction" or "change_strategic_direction" or "set_strategy" or "change_strategy")
                    {
                        string direction = string.Empty;
                        if (root.TryGetProperty("direction", out var dirEl) && dirEl.ValueKind == JsonValueKind.String)
                        {
                            direction = dirEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("strategic_direction", out var sDirEl) && sDirEl.ValueKind == JsonValueKind.String)
                        {
                            direction = sDirEl.GetString() ?? string.Empty;
                        }

                        bool dirConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var dConfEl) && (dConfEl.ValueKind == JsonValueKind.True || dConfEl.ValueKind == JsonValueKind.False))
                        {
                            dirConfirmed = dConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyStrategicDirectionDecision(direction, dirConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "launch_intelligence_operation" or "launch_intelligence_op" or "spy_operation" or "launch_spy_op" or "launch_espionage_mission" or "espionage_mission")
                    {
                        string opType = string.Empty;
                        if (root.TryGetProperty("operation_type", out var otEl) && otEl.ValueKind == JsonValueKind.String)
                        {
                            opType = otEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            opType = tEl.GetString() ?? string.Empty;
                        }

                        string targetCountryId = string.Empty;
                        if (root.TryGetProperty("target_country_id", out var tcIdEl) && tcIdEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = tcIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("target", out var tgEl) && tgEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryId = tgEl.GetString() ?? string.Empty;
                        }

                        string? title = root.TryGetProperty("title", out var titleEl) ? titleEl.GetString() : null;

                        bool intelConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var iConfEl) && (iConfEl.ValueKind == JsonValueKind.True || iConfEl.ValueKind == JsonValueKind.False))
                        {
                            intelConfirmed = iConfEl.GetBoolean();
                        }

                        bool resolveImmediately = false;
                        if (root.TryGetProperty("resolve_immediately", out var resImmEl) && (resImmEl.ValueKind == JsonValueKind.True || resImmEl.ValueKind == JsonValueKind.False))
                        {
                            resolveImmediately = resImmEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyLaunchIntelligenceOperation(opType, targetCountryId, title, intelConfirmed, resolveImmediately, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "counterintelligence_sweep" or "conduct_counterintelligence_sweep" or "security_sweep")
                    {
                        bool sweepConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var sConfEl) && (sConfEl.ValueKind == JsonValueKind.True || sConfEl.ValueKind == JsonValueKind.False))
                        {
                            sweepConfirmed = sConfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyCounterintelligenceSweep(sweepConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "military_attack" or "military_directive" or "military_operation" or "attack")
                    {
                        string targetCountryName = string.Empty;
                        if (root.TryGetProperty("target_country", out var tcEl) && tcEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryName = tcEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("target", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            targetCountryName = tEl.GetString() ?? string.Empty;
                        }

                        string opType = "Airstrike";
                        if (root.TryGetProperty("operation_type", out var otEl) && otEl.ValueKind == JsonValueKind.String)
                        {
                            opType = otEl.GetString() ?? "Airstrike";
                        }
                        else if (root.TryGetProperty("op_type", out var opEl) && opEl.ValueKind == JsonValueKind.String)
                        {
                            opType = opEl.GetString() ?? "Airstrike";
                        }

                        int troops = 1000;
                        if (root.TryGetProperty("troops_committed", out var trEl) && trEl.ValueKind == JsonValueKind.Number)
                        {
                            troops = trEl.GetInt32();
                        }
                        else if (root.TryGetProperty("troops", out var tNumEl) && tNumEl.ValueKind == JsonValueKind.Number)
                        {
                            troops = tNumEl.GetInt32();
                        }

                        bool milConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var mcEl) && (mcEl.ValueKind == JsonValueKind.True || mcEl.ValueKind == JsonValueKind.False))
                        {
                            milConfirmed = mcEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyMilitaryOperation(targetCountryName, opType, troops, milConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "mark_message_read" or "mark_email_read" or "read_email")
                    {
                        string emailId = string.Empty;
                        if (root.TryGetProperty("email_id", out var eidEl) && eidEl.ValueKind == JsonValueKind.String)
                            emailId = eidEl.GetString() ?? string.Empty;
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                            emailId = idEl.GetString() ?? string.Empty;

                        try
                        {
                            return ApplyMarkEmailRead(emailId, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "court_legislator" or "court_lawmaker" or "sway_lawmaker" or "defect_legislator")
                    {
                        string legislatorId = string.Empty;
                        if (root.TryGetProperty("legislator_id", out var legEl) && legEl.ValueKind == JsonValueKind.String)
                            legislatorId = legEl.GetString() ?? string.Empty;
                        else if (root.TryGetProperty("lawmaker_id", out var lmkEl) && lmkEl.ValueKind == JsonValueKind.String)
                            legislatorId = lmkEl.GetString() ?? string.Empty;

                        string incentiveType = "district_grant";
                        if (root.TryGetProperty("incentive_type", out var incEl) && incEl.ValueKind == JsonValueKind.String)
                            incentiveType = incEl.GetString() ?? "district_grant";
                        else if (root.TryGetProperty("courtship_type", out var cshEl) && cshEl.ValueKind == JsonValueKind.String)
                            incentiveType = cshEl.GetString() ?? "district_grant";

                        try
                        {
                            return ApplyCourtLegislatorDecision(legislatorId, incentiveType, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "propose_bill" or "legislature_propose" or "bill_propose")
                    {
                        string title = string.Empty;
                        if (root.TryGetProperty("title", out var titleEl) && titleEl.ValueKind == JsonValueKind.String)
                        {
                            title = titleEl.GetString() ?? string.Empty;
                        }

                        bool bConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var bcEl) && (bcEl.ValueKind == JsonValueKind.True || bcEl.ValueKind == JsonValueKind.False))
                        {
                            bConfirmed = bcEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyProposeBillDecision(title, bConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "vote_bill" or "legislature_vote" or "bill_vote")
                    {
                        string? title = null;
                        if (root.TryGetProperty("title", out var titleEl) && titleEl.ValueKind == JsonValueKind.String)
                        {
                            title = titleEl.GetString();
                        }

                        bool bConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var bcEl) && (bcEl.ValueKind == JsonValueKind.True || bcEl.ValueKind == JsonValueKind.False))
                        {
                            bConfirmed = bcEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyVoteBillDecision(title, bConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "veto_bill" or "legislature_veto" or "bill_veto")
                    {
                        string title = string.Empty;
                        if (root.TryGetProperty("title", out var titleEl) && titleEl.ValueKind == JsonValueKind.String)
                        {
                            title = titleEl.GetString() ?? string.Empty;
                        }

                        bool bConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var bcEl) && (bcEl.ValueKind == JsonValueKind.True || bcEl.ValueKind == JsonValueKind.False))
                        {
                            bConfirmed = bcEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyVetoBillDecision(title, bConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "purchase_furniture" or "buy_furniture" or "procure_furniture")
                    {
                        string itemId = string.Empty;
                        if (root.TryGetProperty("item_id", out var itIdEl) && itIdEl.ValueKind == JsonValueKind.String)
                        {
                            itemId = itIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            itemId = idEl.GetString() ?? string.Empty;
                        }

                        string? category = null;
                        if (root.TryGetProperty("category", out var catEl) && catEl.ValueKind == JsonValueKind.String)
                        {
                            category = catEl.GetString();
                        }

                        double? price = null;
                        if (root.TryGetProperty("price_repu", out var prEl) && prEl.ValueKind == JsonValueKind.Number)
                        {
                            price = prEl.GetDouble();
                        }
                        else if (root.TryGetProperty("price", out var pEl) && pEl.ValueKind == JsonValueKind.Number)
                        {
                            price = pEl.GetDouble();
                        }

                        bool fConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cfEl) && (cfEl.ValueKind == JsonValueKind.True || cfEl.ValueKind == JsonValueKind.False))
                        {
                            fConfirmed = cfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyPurchaseFurnitureDecision(itemId, category, price, fConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "adjust_budget" or "budget_decision" or "budget" or "rebalance_budget")
                    {
                        double? defense = null;
                        double? healthcare = null;
                        double? education = null;
                        double? infrastructure = null;
                        double? science = null;

                        if (root.TryGetProperty("defense", out var defEl) && defEl.ValueKind == JsonValueKind.Number) defense = defEl.GetDouble();
                        else if (root.TryGetProperty("defense_allocation", out var defAEl) && defAEl.ValueKind == JsonValueKind.Number) defense = defAEl.GetDouble();

                        if (root.TryGetProperty("healthcare", out var hcEl) && hcEl.ValueKind == JsonValueKind.Number) healthcare = hcEl.GetDouble();
                        else if (root.TryGetProperty("healthcare_allocation", out var hcAEl) && hcAEl.ValueKind == JsonValueKind.Number) healthcare = hcAEl.GetDouble();

                        if (root.TryGetProperty("education", out var edEl) && edEl.ValueKind == JsonValueKind.Number) education = edEl.GetDouble();
                        else if (root.TryGetProperty("education_allocation", out var edAEl) && edAEl.ValueKind == JsonValueKind.Number) education = edAEl.GetDouble();

                        if (root.TryGetProperty("infrastructure", out var infEl) && infEl.ValueKind == JsonValueKind.Number) infrastructure = infEl.GetDouble();
                        else if (root.TryGetProperty("infrastructure_allocation", out var infAEl) && infAEl.ValueKind == JsonValueKind.Number) infrastructure = infAEl.GetDouble();

                        if (root.TryGetProperty("science", out var sciEl) && sciEl.ValueKind == JsonValueKind.Number) science = sciEl.GetDouble();
                        else if (root.TryGetProperty("science_allocation", out var sciAEl) && sciAEl.ValueKind == JsonValueKind.Number) science = sciAEl.GetDouble();

                        bool bConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cfEl) && (cfEl.ValueKind == JsonValueKind.True || cfEl.ValueKind == JsonValueKind.False))
                        {
                            bConfirmed = cfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyAdjustBudgetDecision(defense, healthcare, education, infrastructure, science, bConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "take_loan" or "borrow_loan" or "loan" or "repay_loan" or "repay_debt" or "debt_repayment")
                    {
                        string loanType = "domestic";
                        if (root.TryGetProperty("loan_type", out var ltEl) && ltEl.ValueKind == JsonValueKind.String)
                        {
                            loanType = ltEl.GetString() ?? "domestic";
                        }
                        else if (root.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String)
                        {
                            loanType = tEl.GetString() ?? "domestic";
                        }

                        double loanAmount = 25_000_000.0;
                        if (root.TryGetProperty("amount", out var amEl) && amEl.ValueKind == JsonValueKind.Number)
                        {
                            loanAmount = amEl.GetDouble();
                        }
                        else if (root.TryGetProperty("amount_repu", out var amREl) && amREl.ValueKind == JsonValueKind.Number)
                        {
                            loanAmount = amREl.GetDouble();
                        }

                        bool isRepayment = normalizedAction is "repay_loan" or "repay_debt" or "debt_repayment";
                        if (root.TryGetProperty("is_repayment", out var repEl) && (repEl.ValueKind == JsonValueKind.True || repEl.ValueKind == JsonValueKind.False))
                        {
                            isRepayment = repEl.GetBoolean();
                        }

                        bool lConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var lcfEl) && (lcfEl.ValueKind == JsonValueKind.True || lcfEl.ValueKind == JsonValueKind.False))
                        {
                            lConfirmed = lcfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyLoanDecision(loanType, loanAmount, isRepayment, lConfirmed, targetStatePath, saveFilePath, requestId);
                        }

                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }
                    if (normalizedAction is "take_recommended_loan" or "recommended_loan")
                    {
                        bool recConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var rcfEl) && (rcfEl.ValueKind == JsonValueKind.True || rcfEl.ValueKind == JsonValueKind.False))
                        {
                            recConfirmed = rcfEl.GetBoolean();
                        }
                        try
                        {
                            return ApplyRecommendedLoanDecision(recConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "set_repayment_plan" or "repayment_plan" or "debt_repayment_plan")
                    {
                        string planName = "Standard Amortization";
                        if (root.TryGetProperty("plan_name", out var pnEl) && pnEl.ValueKind == JsonValueKind.String)
                        {
                            planName = pnEl.GetString() ?? planName;
                        }
                        else if (root.TryGetProperty("plan", out var pEl) && pEl.ValueKind == JsonValueKind.String)
                        {
                            planName = pEl.GetString() ?? planName;
                        }
                        bool planConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var pcfEl) && (pcfEl.ValueKind == JsonValueKind.True || pcfEl.ValueKind == JsonValueKind.False))
                        {
                            planConfirmed = pcfEl.GetBoolean();
                        }
                        try
                        {
                            return ApplyRepaymentPlanDecision(planName, planConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "enact_revenue_activity" or "revenue_activity" or "enact_revenue")
                    {
                        string activityId = string.Empty;
                        if (root.TryGetProperty("activity_id", out var actEl) && actEl.ValueKind == JsonValueKind.String)
                        {
                            activityId = actEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            activityId = idEl.GetString() ?? string.Empty;
                        }
                        bool actConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var acfEl) && (acfEl.ValueKind == JsonValueKind.True || acfEl.ValueKind == JsonValueKind.False))
                        {
                            actConfirmed = acfEl.GetBoolean();
                        }
                        try
                        {
                            return ApplyRevenueActivityDecision(activityId, actConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                                        if (normalizedAction is "complete_appointment" or "complete_ministerial_appointment")
                    {
                        try
                        {
                            return ApplyCompleteAppointmentDecision(targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "central_bank" or "central_bank_decision" or "adjust_interest_rate" or "set_interest_rate" or "rate_hike" or "rate_cut" or "inject_reserves" or "sterilize_reserves")
                    {
                        string operation = normalizedAction;
                        if (root.TryGetProperty("operation", out var opEl) && opEl.ValueKind == JsonValueKind.String)
                        {
                            operation = opEl.GetString() ?? normalizedAction;
                        }

                        double val = operation.Trim().ToLowerInvariant() is "inject_reserves" or "reserve_injection" or "sterilize_reserves" or "reserve_sterilization"
                            ? 0.0
                            : 0.50;
                        if (root.TryGetProperty("value", out var vEl) && vEl.ValueKind == JsonValueKind.Number)
                        {
                            val = vEl.GetDouble();
                        }
                        else if (root.TryGetProperty("rate_change", out var rcEl) && rcEl.ValueKind == JsonValueKind.Number)
                        {
                            val = rcEl.GetDouble();
                        }
                        else if (root.TryGetProperty("target_rate", out var trEl) && trEl.ValueKind == JsonValueKind.Number)
                        {
                            val = trEl.GetDouble();
                        }
                        else if (root.TryGetProperty("amount", out var amtEl) && amtEl.ValueKind == JsonValueKind.Number)
                        {
                            val = amtEl.GetDouble();
                        }

                        bool cbConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cbcfEl) && (cbcfEl.ValueKind == JsonValueKind.True || cbcfEl.ValueKind == JsonValueKind.False))
                        {
                            cbConfirmed = cbcfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyCentralBankDecision(operation, val, cbConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "trade_tariff" or "set_tariff" or "tariff_decision" or "adjust_tariff")
                    {
                        double tariffRate = 0.05;
                        if (root.TryGetProperty("tariff_rate", out var trEl) && trEl.ValueKind == JsonValueKind.Number)
                        {
                            tariffRate = trEl.GetDouble();
                        }
                        else if (root.TryGetProperty("rate", out var rEl) && rEl.ValueKind == JsonValueKind.Number)
                        {
                            tariffRate = rEl.GetDouble();
                        }
                        else if (root.TryGetProperty("tariff_percent", out var tpEl) && tpEl.ValueKind == JsonValueKind.Number)
                        {
                            tariffRate = tpEl.GetDouble() / 100.0;
                        }

                        bool tConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var tcfEl) && (tcfEl.ValueKind == JsonValueKind.True || tcfEl.ValueKind == JsonValueKind.False))
                        {
                            tConfirmed = tcfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyTradeTariffDecision(tariffRate, tConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "forex_intervention" or "intervene_currency" or "defend_currency" or "boost_exports")
                    {
                        string interventionType = normalizedAction is "defend_currency" ? "defend" : (normalizedAction is "boost_exports" ? "boost_exports" : "defend");
                        if (root.TryGetProperty("intervention_type", out var itEl) && itEl.ValueKind == JsonValueKind.String)
                        {
                            interventionType = itEl.GetString() ?? interventionType;
                        }
                        else if (root.TryGetProperty("operation", out var opEl) && opEl.ValueKind == JsonValueKind.String)
                        {
                            interventionType = opEl.GetString() ?? interventionType;
                        }

                        double amount = 10_000_000.0;
                        if (root.TryGetProperty("amount", out var amtEl) && amtEl.ValueKind == JsonValueKind.Number)
                        {
                            amount = amtEl.GetDouble();
                        }
                        else if (root.TryGetProperty("value", out var vEl) && vEl.ValueKind == JsonValueKind.Number)
                        {
                            amount = vEl.GetDouble();
                        }

                        bool fiConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var ficfEl) && (ficfEl.ValueKind == JsonValueKind.True || ficfEl.ValueKind == JsonValueKind.False))
                        {
                            fiConfirmed = ficfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyForexInterventionDecision(interventionType, amount, fiConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "global_business_decision" or "business_decision" or "accept_business" or "decline_business")
                    {
                        string businessId = string.Empty;
                        if (root.TryGetProperty("business_id", out var bIdEl) && bIdEl.ValueKind == JsonValueKind.String)
                        {
                            businessId = bIdEl.GetString() ?? string.Empty;
                        }
                        else if (root.TryGetProperty("id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                        {
                            businessId = idEl.GetString() ?? string.Empty;
                        }

                        string decision = normalizedAction is "decline_business" ? "decline" : "accept";
                        if (root.TryGetProperty("decision", out var decEl) && decEl.ValueKind == JsonValueKind.String)
                        {
                            decision = decEl.GetString() ?? decision;
                        }

                        bool bConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var cfEl) && (cfEl.ValueKind == JsonValueKind.True || cfEl.ValueKind == JsonValueKind.False))
                        {
                            bConfirmed = cfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyGlobalBusinessDecision(businessId, decision, bConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "forex_decision" or "forex" or "set_currency_regime" or "currency_regime")
                    {
                        string regime = "ManagedFloat";
                        if (root.TryGetProperty("currency_regime", out var crEl) && crEl.ValueKind == JsonValueKind.String)
                        {
                            regime = crEl.GetString() ?? "ManagedFloat";
                        }
                        else if (root.TryGetProperty("regime", out var rEl) && rEl.ValueKind == JsonValueKind.String)
                        {
                            regime = rEl.GetString() ?? "ManagedFloat";
                        }

                        bool fxConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var fxcfEl) && (fxcfEl.ValueKind == JsonValueKind.True || fxcfEl.ValueKind == JsonValueKind.False))
                        {
                            fxConfirmed = fxcfEl.GetBoolean();
                        }

                        try
                        {
                            return ApplyForexDecision(regime, fxConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "military_budget_allocation" or "allocate_military_budget" or "military_budget")
                    {
                        double armyFunding = 200_000_000.0;
                        if (root.TryGetProperty("army_funding", out var afEl) && afEl.ValueKind == JsonValueKind.Number)
                            armyFunding = afEl.GetDouble();
                        else if (root.TryGetProperty("army", out var aEl) && aEl.ValueKind == JsonValueKind.Number)
                            armyFunding = aEl.GetDouble();

                        double navyFunding = 150_000_000.0;
                        if (root.TryGetProperty("navy_funding", out var nfEl) && nfEl.ValueKind == JsonValueKind.Number)
                            navyFunding = nfEl.GetDouble();
                        else if (root.TryGetProperty("navy", out var nEl) && nEl.ValueKind == JsonValueKind.Number)
                            navyFunding = nEl.GetDouble();

                        double airFunding = 150_000_000.0;
                        if (root.TryGetProperty("air_force_funding", out var airfEl) && airfEl.ValueKind == JsonValueKind.Number)
                            airFunding = airfEl.GetDouble();
                        else if (root.TryGetProperty("air_funding", out var af2El) && af2El.ValueKind == JsonValueKind.Number)
                            airFunding = af2El.GetDouble();
                        else if (root.TryGetProperty("air", out var airEl) && airEl.ValueKind == JsonValueKind.Number)
                            airFunding = airEl.GetDouble();

                        bool mbConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var mbcEl) && (mbcEl.ValueKind == JsonValueKind.True || mbcEl.ValueKind == JsonValueKind.False))
                            mbConfirmed = mbcEl.GetBoolean();

                        try
                        {
                            return ApplyMilitaryBudgetAllocation(armyFunding, navyFunding, airFunding, mbConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "recruit_military_branch" or "recruit_military" or "recruit_troops")
                    {
                        string branch = "army";
                        if (root.TryGetProperty("branch", out var bEl) && bEl.ValueKind == JsonValueKind.String)
                            branch = bEl.GetString() ?? "army";

                        int count = 1000;
                        if (root.TryGetProperty("count", out var cEl) && cEl.ValueKind == JsonValueKind.Number)
                            count = cEl.GetInt32();
                        else if (root.TryGetProperty("recruits", out var rEl) && rEl.ValueKind == JsonValueKind.Number)
                            count = rEl.GetInt32();

                        bool recConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var rcEl) && (rcEl.ValueKind == JsonValueKind.True || rcEl.ValueKind == JsonValueKind.False))
                            recConfirmed = rcEl.GetBoolean();

                        try
                        {
                            return ApplyRecruitMilitaryBranch(branch, count, recConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "procure_military_branch" or "procure_military" or "procure_hardware")
                    {
                        string branch = "army";
                        if (root.TryGetProperty("branch", out var bEl) && bEl.ValueKind == JsonValueKind.String)
                            branch = bEl.GetString() ?? "army";

                        int units = 20;
                        if (root.TryGetProperty("units", out var uEl) && uEl.ValueKind == JsonValueKind.Number)
                            units = uEl.GetInt32();
                        else if (root.TryGetProperty("count", out var cEl) && cEl.ValueKind == JsonValueKind.Number)
                            units = cEl.GetInt32();

                        bool procConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var pcEl) && (pcEl.ValueKind == JsonValueKind.True || pcEl.ValueKind == JsonValueKind.False))
                            procConfirmed = pcEl.GetBoolean();

                        try
                        {
                            return ApplyProcureMilitaryBranch(branch, units, procConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "border_security_funding" or "fund_border_security" or "border_security")
                    {
                        double funding = 35_000_000.0;
                        if (root.TryGetProperty("funding", out var fEl) && fEl.ValueKind == JsonValueKind.Number)
                            funding = fEl.GetDouble();
                        else if (root.TryGetProperty("quarterly_funding", out var qfEl) && qfEl.ValueKind == JsonValueKind.Number)
                            funding = qfEl.GetDouble();

                        bool bsConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var bscEl) && (bscEl.ValueKind == JsonValueKind.True || bscEl.ValueKind == JsonValueKind.False))
                            bsConfirmed = bscEl.GetBoolean();

                        try
                        {
                            return ApplyBorderSecurityFunding(funding, bsConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "police_force_expansion" or "expand_police_force" or "fund_police" or "police_expansion")
                    {
                        int officers = 1000;
                        if (root.TryGetProperty("officers", out var offEl) && offEl.ValueKind == JsonValueKind.Number)
                            officers = offEl.GetInt32();
                        else if (root.TryGetProperty("count", out var cEl) && cEl.ValueKind == JsonValueKind.Number)
                            officers = cEl.GetInt32();

                        double addFunding = 0.0;
                        if (root.TryGetProperty("additional_funding", out var afEl) && afEl.ValueKind == JsonValueKind.Number)
                            addFunding = afEl.GetDouble();
                        else if (root.TryGetProperty("funding", out var fEl) && fEl.ValueKind == JsonValueKind.Number)
                            addFunding = fEl.GetDouble();

                        bool pfConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var pfcEl) && (pfcEl.ValueKind == JsonValueKind.True || pfcEl.ValueKind == JsonValueKind.False))
                            pfConfirmed = pfcEl.GetBoolean();

                        try
                        {
                            return ApplyPoliceForceExpansion(officers, addFunding, pfConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "commission_investigative_bureau" or "commission_sib" or "start_investigative_bureau" or "investigative_bureau")
                    {
                        bool sibConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var scEl) && (scEl.ValueKind == JsonValueKind.True || scEl.ValueKind == JsonValueKind.False))
                            sibConfirmed = scEl.GetBoolean();

                        try
                        {
                            return ApplyCommissionInvestigativeBureau(sibConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                    if (normalizedAction is "military_ai_funding" or "fund_military_ai" or "upgrade_military_ai" or "military_ai")
                    {
                        double funding = 25_000_000.0;
                        if (root.TryGetProperty("funding", out var fEl) && fEl.ValueKind == JsonValueKind.Number)
                            funding = fEl.GetDouble();
                        else if (root.TryGetProperty("computing_funding_level", out var cfEl) && cfEl.ValueKind == JsonValueKind.Number)
                            funding = cfEl.GetDouble();

                        int? tier = null;
                        if (root.TryGetProperty("tier", out var tEl) && tEl.ValueKind == JsonValueKind.Number)
                            tier = tEl.GetInt32();
                        else if (root.TryGetProperty("analysis_level", out var alEl) && alEl.ValueKind == JsonValueKind.Number)
                            tier = alEl.GetInt32();

                        bool maiConfirmed = true;
                        if (root.TryGetProperty("confirmed", out var maicEl) && (maicEl.ValueKind == JsonValueKind.True || maicEl.ValueKind == JsonValueKind.False))
                            maiConfirmed = maicEl.GetBoolean();

                        try
                        {
                            return ApplyMilitaryAiFunding(funding, tier, maiConfirmed, targetStatePath, saveFilePath, requestId);
                        }
                        finally
                        {
                            TryDeleteFile(targetRequestPath);
                        }
                    }

                }

                // 1. Validate rate field presence and format for taxation decisions
                bool isPercentField = root.TryGetProperty("proposed_rate_percent", out var propRateEl);
                bool hasRateField = isPercentField ||
                    root.TryGetProperty("proposed_income_tax_rate", out propRateEl) ||
                    root.TryGetProperty("proposed_rate", out propRateEl) ||
                    root.TryGetProperty("rate", out propRateEl) ||
                    root.TryGetProperty("income_tax_rate", out propRateEl);

                if (!hasRateField)
                {
                    var missingRateResult = CreateInvalidInputResult(
                        targetStatePath,
                        "Decision request is missing the required proposed tax rate field (e.g. 'proposed_income_tax_rate').",
                        requestId);
                    TryWriteResultFile(targetStatePath, missingRateResult);
                    TryDeleteFile(targetRequestPath);
                    return missingRateResult;
                }

                if (propRateEl.ValueKind == JsonValueKind.Number)
                {
                    if (!propRateEl.TryGetDouble(out var rateVal) || !double.IsFinite(rateVal))
                    {
                        var nonFiniteResult = CreateInvalidInputResult(
                            targetStatePath,
                            "Taxation policy rejected: rates must be finite, valid numbers.",
                            requestId);
                        TryWriteResultFile(targetStatePath, nonFiniteResult);
                        TryDeleteFile(targetRequestPath);
                        return nonFiniteResult;
                    }

                    if (isPercentField)
                    {
                        proposedRate = rateVal / 100.0;
                    }
                    else if (rateVal >= 2.0)
                    {
                        proposedRate = rateVal / 100.0;
                    }
                    else
                    {
                        proposedRate = rateVal;
                    }
                }
                else if (propRateEl.ValueKind == JsonValueKind.String)
                {
                    var strVal = propRateEl.GetString()?.Trim();
                    if (string.IsNullOrWhiteSpace(strVal))
                    {
                        var emptyStrResult = CreateInvalidInputResult(
                            targetStatePath,
                            "Taxation policy rejected: proposed tax rate string is empty.",
                            requestId);
                        TryWriteResultFile(targetStatePath, emptyStrResult);
                        TryDeleteFile(targetRequestPath);
                        return emptyStrResult;
                    }

                    // Check for strings representing NaN or Infinity explicitly
                    if (string.Equals(strVal, "NaN", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(strVal, "Infinity", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(strVal, "+Infinity", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(strVal, "-Infinity", StringComparison.OrdinalIgnoreCase))
                    {
                        var nonFiniteStrResult = CreateInvalidInputResult(
                            targetStatePath,
                            "Taxation policy rejected: rates must be finite, valid numbers.",
                            requestId);
                        TryWriteResultFile(targetStatePath, nonFiniteStrResult);
                        TryDeleteFile(targetRequestPath);
                        return nonFiniteStrResult;
                    }

                    bool hasPercentSign = strVal.EndsWith('%');
                    var numPart = hasPercentSign ? strVal[..^1].Trim() : strVal;

                    if (!double.TryParse(numPart, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var parsedRate) ||
                        !double.IsFinite(parsedRate))
                    {
                        var parseFailResult = CreateInvalidInputResult(
                            targetStatePath,
                            $"Taxation policy rejected: '{strVal}' is not a valid numeric tax rate.",
                            requestId);
                        TryWriteResultFile(targetStatePath, parseFailResult);
                        TryDeleteFile(targetRequestPath);
                        return parseFailResult;
                    }

                    if (hasPercentSign || isPercentField)
                    {
                        proposedRate = parsedRate / 100.0;
                    }
                    else if (parsedRate >= 2.0)
                    {
                        proposedRate = parsedRate / 100.0;
                    }
                    else
                    {
                        proposedRate = parsedRate;
                    }
                }
                else
                {
                    // Invalid type (e.g. boolean, array, object, null)
                    var invalidTypeResult = CreateInvalidInputResult(
                        targetStatePath,
                        $"Taxation policy rejected: tax rate field has invalid JSON type '{propRateEl.ValueKind}'.",
                        requestId);
                    TryWriteResultFile(targetStatePath, invalidTypeResult);
                    TryDeleteFile(targetRequestPath);
                    return invalidTypeResult;
                }

                // Range validation (0.0 to 0.70)
                if (proposedRate < 0.0 || proposedRate > 0.70)
                {
                    var rangeResult = CreateInvalidInputResult(
                        targetStatePath,
                        "Taxation policy rejected: rates exceed constitutional bounds (Income: 0-70%).",
                        requestId);
                    TryWriteResultFile(targetStatePath, rangeResult);
                    TryDeleteFile(targetRequestPath);
                    return rangeResult;
                }

                // 2. Validate confirmation field presence and format
                bool hasConfField =
                    root.TryGetProperty("confirmed", out var confEl) ||
                    root.TryGetProperty("is_confirmed", out confEl);

                if (!hasConfField)
                {
                    var missingConfResult = CreateInvalidInputResult(
                        targetStatePath,
                        "Decision request is missing the required confirmation field ('confirmed' or 'is_confirmed').",
                        requestId);
                    TryWriteResultFile(targetStatePath, missingConfResult);
                    TryDeleteFile(targetRequestPath);
                    return missingConfResult;
                }

                if (confEl.ValueKind != JsonValueKind.True && confEl.ValueKind != JsonValueKind.False)
                {
                    var nonBoolConfResult = CreateInvalidInputResult(
                        targetStatePath,
                        $"Decision request confirmation field must be a valid Boolean (true/false), but found '{confEl.ValueKind}'.",
                        requestId);
                    TryWriteResultFile(targetStatePath, nonBoolConfResult);
                    TryDeleteFile(targetRequestPath);
                    return nonBoolConfResult;
                }

                confirmed = confEl.GetBoolean();
            }
            catch (JsonException)
            {
                // Corrupt request JSON
                var corruptResult = CreateInvalidInputResult(
                    targetStatePath,
                    "Decision request file contained corrupt or invalid JSON.",
                    requestId);
                TryWriteResultFile(targetStatePath, corruptResult);
                TryDeleteFile(targetRequestPath);
                return corruptResult;
            }

            try
            {
                // Apply decision using existing ApplyTaxDecision logic
                return ApplyTaxDecision(proposedRate, confirmed: confirmed, stateFilePath: targetStatePath, saveFilePath: saveFilePath, requestId: requestId);
            }
            finally
            {
                // Ensure request file is always deleted once processed so it cannot be executed twice
                TryDeleteFile(targetRequestPath);
            }
        }
    }

}
