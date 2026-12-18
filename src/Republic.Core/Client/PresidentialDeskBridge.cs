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

/// <summary>
/// Bridge service coordinating the live Republic simulation state connection to the Godot presidential desk client.
/// Provides serialization, file export, path resolution, authoritative state saving, and persistent decision execution.
/// </summary>
public static class PresidentialDeskBridge
{
    /// <summary>
    /// Default filename used for the presidential desk simulation state JSON file.
    /// </summary>
    public const string DefaultFileName = "presidential_desk_state.json";

    /// <summary>
    /// Default filename used for the authoritative persistent simulation state save file.
    /// </summary>
    public const string DefaultSaveFileName = "presidential_desk_state.sav";

    /// <summary>
    /// Default filename used for presidential desk decision request JSON files from the Godot client.
    /// </summary>
    public const string DefaultRequestFileName = "presidential_desk_request.json";

    /// <summary>
    /// Default filename used for structured presidential action result JSON files.
    /// </summary>
    public const string DefaultResultFileName = "presidential_desk_result.json";

    /// <summary>
    /// Environment variable allowing custom override of the exported state file path.
    /// </summary>
    public const string StateFileEnvironmentVariable = "REPUBLIC_STATE_FILE";

    /// <summary>
    /// Environment variable allowing custom override of the persistent save file path.
    /// </summary>
    public const string SaveFileEnvironmentVariable = "REPUBLIC_SAVE_FILE";

    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Serializes a <see cref="PresidentialDeskSnapshot"/> to an indented JSON string.
    /// </summary>
    public static string Serialize(PresidentialDeskSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return JsonSerializer.Serialize(snapshot, SerializerOptions);
    }

    /// <summary>
    /// Deserializes a JSON string into a <see cref="PresidentialDeskSnapshot"/>, returning null if invalid.
    /// </summary>
    public static PresidentialDeskSnapshot? Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<PresidentialDeskSnapshot>(json, SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Resolves the default destination path for the Godot client state file.
    /// Searches upward from the working directory to locate the client/godot folder.
    /// </summary>
    public static string ResolveDefaultStateFilePath()
    {
        var envPath = Environment.GetEnvironmentVariable(StateFileEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(envPath))
        {
            return Path.GetFullPath(envPath);
        }

        // Search upward from current working directory
        var currentDir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (currentDir != null)
        {
            var candidate = Path.Combine(currentDir.FullName, "client", "godot");
            if (Directory.Exists(candidate))
            {
                return Path.Combine(candidate, DefaultFileName);
            }

            currentDir = currentDir.Parent;
        }

        // Fallback to AppContext base directory search
        var baseDir = new DirectoryInfo(AppContext.BaseDirectory);
        while (baseDir != null)
        {
            var candidate = Path.Combine(baseDir.FullName, "client", "godot");
            if (Directory.Exists(candidate))
            {
                return Path.Combine(candidate, DefaultFileName);
            }

            baseDir = baseDir.Parent;
        }

        // Default relative fallback
        return Path.GetFullPath(Path.Combine("client", "godot", DefaultFileName));
    }

    /// <summary>
    /// Resolves the default destination path for the authoritative persistent simulation save file.
    /// </summary>
    public static string ResolveDefaultSaveFilePath()
    {
        var envPath = Environment.GetEnvironmentVariable(SaveFileEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(envPath))
        {
            return Path.GetFullPath(envPath);
        }

        var defaultStatePath = ResolveDefaultStateFilePath();
        var companion = Path.ChangeExtension(defaultStatePath, ".sav");
        if (File.Exists(companion))
        {
            return companion;
        }

        // Search upward from current working directory for saves/session.sav or saves/quicksave.sav
        var currentDir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (currentDir != null)
        {
            var session = Path.Combine(currentDir.FullName, "saves", "session.sav");
            if (File.Exists(session))
            {
                return session;
            }
            var quick = Path.Combine(currentDir.FullName, "saves", "quicksave.sav");
            if (File.Exists(quick))
            {
                return quick;
            }
            currentDir = currentDir.Parent;
        }

        return companion;
    }

    /// <summary>
    /// Resolves the default destination path for the presidential desk decision request JSON file.
    /// Places it adjacent to the resolved state file.
    /// </summary>
    public static string ResolveDefaultRequestFilePath(string? stateFilePath = null)
    {
        var targetState = stateFilePath ?? ResolveDefaultStateFilePath();
        var fullTargetState = Path.GetFullPath(targetState);
        var dir = Path.GetDirectoryName(fullTargetState);
        if (!string.IsNullOrEmpty(dir))
        {
            return Path.Combine(dir, DefaultRequestFileName);
        }

        return Path.GetFullPath(Path.Combine("client", "godot", DefaultRequestFileName));
    }

    /// <summary>
    /// Resolves the default destination path for the structured presidential action result JSON file.
    /// Places it adjacent to the resolved state file.
    /// </summary>
    public static string ResolveDefaultResultFilePath(string? stateFilePath = null)
    {
        var targetState = stateFilePath ?? ResolveDefaultStateFilePath();
        var fullTargetState = Path.GetFullPath(targetState);
        var dir = Path.GetDirectoryName(fullTargetState);
        if (!string.IsNullOrEmpty(dir))
        {
            return Path.Combine(dir, DefaultResultFileName);
        }

        return Path.GetFullPath(Path.Combine("client", "godot", DefaultResultFileName));
    }

    /// <summary>
    /// Saves the authoritative state of a sovereign country to disk using the repository's established SaveEnvelope persistence format.
    /// Preserves full country identity, founding moment, treasury, tax policy, approval, stability, inventory, and projects.
    /// If the target save file already exists, preserves all unrelated countries, world identity, entities, workspace, narrative, and tasks.
    /// Rejects corrupted or invalid existing save files with <see cref="InvalidDataException"/> without overwriting.
    /// </summary>
    public static string SaveAuthoritativeState(
        Country country,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null,
        string saveName = "session")
    {
        ArgumentNullException.ThrowIfNull(country);
        ArgumentNullException.ThrowIfNull(simulationTime);

        var path = targetPath ?? ResolveDefaultSaveFilePath();
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        SaveEnvelope<FullGameState>? existingEnvelope = null;
        if (File.Exists(path))
        {
            var rawText = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(rawText))
            {
                throw new InvalidDataException(
                    $"Cannot update authoritative save at '{path}': Existing save file is empty. Overwriting with incomplete state is prohibited.");
            }

            var serializer = new JsonStateSerializer();
            try
            {
                existingEnvelope = serializer.Deserialize<FullGameState>(rawText);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    $"Cannot update authoritative save at '{path}': Existing save file is corrupted or contains invalid data ({ex.Message}). Overwriting with incomplete state is prohibited.", ex);
            }

            if (existingEnvelope?.State?.World == null)
            {
                throw new InvalidDataException(
                    $"Cannot update authoritative save at '{path}': Existing save file does not contain a valid world state. Overwriting with incomplete state is prohibited.");
            }
        }

        SaveEnvelope<FullGameState> envelope;
        if (existingEnvelope?.State != null)
        {
            envelope = existingEnvelope;
            var fullState = envelope.State;
            var world = fullState.World;

            world.CurrentTick = simulationTick;
            world.Countries ??= new List<Country>();

            var existingIndex = world.Countries.FindIndex(c =>
                (!string.IsNullOrWhiteSpace(country.Id) && string.Equals(c.Id, country.Id, StringComparison.OrdinalIgnoreCase)) ||
                (!string.IsNullOrWhiteSpace(country.Name) && string.Equals(c.Name, country.Name, StringComparison.OrdinalIgnoreCase)));

            if (existingIndex >= 0)
            {
                world.Countries[existingIndex] = country;
            }
            else
            {
                world.Countries.Add(country);
            }

            if (country.IsFounded && fullState.OnboardingStep < OnboardingStep.CountryCreated)
            {
                fullState.OnboardingStep = OnboardingStep.CountryCreated;
                if (fullState.Account != null)
                {
                    fullState.Account.CurrentStep = OnboardingStep.CountryCreated;
                }
            }

            if (fullState.Account != null && string.IsNullOrEmpty(fullState.Account.OwnedCountryId))
            {
                fullState.Account.OwnedCountryId = country.Id;
            }

            fullState.CurrentTick = simulationTick;
            fullState.SaveTimestamp = simulationTime.UtcTimestamp;
            if (!string.IsNullOrWhiteSpace(saveName) && saveName != "session")
            {
                fullState.SaveName = saveName;
            }
            envelope.SavedAt = simulationTime.UtcTimestamp;
        }
        else
        {
            var world = new WorldState
            {
                WorldId = Guid.NewGuid(),
                Name = "Republic Sandbox",
                CreatedAt = simulationTime.UtcTimestamp,
                CurrentTick = simulationTick,
                Countries = new List<Country> { country }
            };

            var fullState = new FullGameState
            {
                SaveName = saveName,
                CurrentTick = simulationTick,
                SaveTimestamp = simulationTime.UtcTimestamp,
                World = world,
                OnboardingStep = country.IsFounded ? OnboardingStep.CountryCreated : OnboardingStep.NotStarted
            };

            envelope = new SaveEnvelope<FullGameState>
            {
                FormatVersion = 1,
                SavedAt = simulationTime.UtcTimestamp,
                State = fullState
            };
        }

        var saveSerializer = new JsonStateSerializer();
        var payload = saveSerializer.Serialize(envelope);
        AtomicFileWriter.WriteAllTextSafely(path, payload);

        return path;
    }

    /// <summary>
    /// Saves the authoritative state of a complete game world to disk using the repository's established SaveEnvelope persistence format.
    /// Preserves all sovereign countries, world identity, entities, and systemic states.
    /// </summary>
    public static string SaveAuthoritativeState(
        WorldState world,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null,
        string saveName = "session")
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(simulationTime);

        var path = targetPath ?? ResolveDefaultSaveFilePath();
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        SaveEnvelope<FullGameState>? existingEnvelope = null;
        if (File.Exists(path))
        {
            var rawText = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(rawText))
            {
                throw new InvalidDataException(
                    $"Cannot update authoritative save at '{path}': Existing save file is empty. Overwriting with incomplete state is prohibited.");
            }

            var serializer = new JsonStateSerializer();
            try
            {
                existingEnvelope = serializer.Deserialize<FullGameState>(rawText);
            }
            catch (Exception ex)
            {
                throw new InvalidDataException(
                    $"Cannot update authoritative save at '{path}': Existing save file is corrupted or contains invalid data ({ex.Message}). Overwriting with incomplete state is prohibited.", ex);
            }
        }

        SaveEnvelope<FullGameState> envelope;
        if (existingEnvelope?.State != null)
        {
            envelope = existingEnvelope;
            envelope.State.World = world;
            envelope.State.CurrentTick = simulationTick;
            envelope.State.SaveTimestamp = simulationTime.UtcTimestamp;
            if (!string.IsNullOrWhiteSpace(saveName) && saveName != "session")
            {
                envelope.State.SaveName = saveName;
            }
            envelope.SavedAt = simulationTime.UtcTimestamp;
        }
        else
        {
            var fullState = new FullGameState
            {
                SaveName = saveName,
                CurrentTick = simulationTick,
                SaveTimestamp = simulationTime.UtcTimestamp,
                World = world
            };

            envelope = new SaveEnvelope<FullGameState>
            {
                FormatVersion = 1,
                SavedAt = simulationTime.UtcTimestamp,
                State = fullState
            };
        }

        var saveSerializer = new JsonStateSerializer();
        var payload = saveSerializer.Serialize(envelope);
        AtomicFileWriter.WriteAllTextSafely(path, payload);

        return path;
    }

    /// <summary>
    /// Loads an authoritative SaveEnvelope from disk, returning null if missing or invalid.
    /// </summary>
    public static SaveEnvelope<FullGameState>? LoadAuthoritativeState(string? filePath = null)
    {
        var path = filePath ?? ResolveDefaultSaveFilePath();
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var payload = File.ReadAllText(path);
            if (string.IsNullOrWhiteSpace(payload))
            {
                return null;
            }

            var serializer = new JsonStateSerializer();
            return serializer.Deserialize<FullGameState>(payload);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Exports the live simulation state for a sovereign country to a JSON state file (display snapshot),
    /// while preserving any existing complete game save at the companion save path.
    /// Never overwrites a complete save with a reduced single-country representation.
    /// </summary>
    public static string ExportState(
        Country country,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null,
        string? saveFilePath = null,
        string? latestDecisionResult = null)
    {
        ArgumentNullException.ThrowIfNull(country);

        var path = targetPath ?? ResolveDefaultStateFilePath();
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var companionSavePath = saveFilePath ?? Path.ChangeExtension(path, ".sav");

        // Authoritative save must succeed before writing the dashboard snapshot.
        // If saving fails (e.g. disk error, permissions, corruption), propagate the failure
        // and do not write a misleading snapshot that suggests authoritative state was saved.
        SaveAuthoritativeState(country, simulationTime, simulationTick, companionSavePath);

        var snapshot = PresidentialDeskSnapshot.Create(country, simulationTime, simulationTick, companionSavePath, latestDecisionResult: latestDecisionResult);
        var json = Serialize(snapshot);
        AtomicFileWriter.WriteAllTextSafely(path, json);

        return path;
    }

    /// <summary>
    /// Exports the live simulation state for a sovereign country within a complete game world to a JSON state file,
    /// also persisting the complete world state to the companion save file.
    /// Preserves all sovereign nations, world identity, entities, and systemic state.
    /// Throws an exception if saving the authoritative state fails, never reporting false success.
    /// </summary>
    public static string ExportState(
        WorldState world,
        Country country,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null,
        string? saveFilePath = null,
        string? latestDecisionResult = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(country);

        var path = targetPath ?? ResolveDefaultStateFilePath();
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var companionSavePath = saveFilePath ?? Path.ChangeExtension(path, ".sav");

        // Authoritative world save must succeed before writing the display snapshot.
        SaveAuthoritativeState(world, simulationTime, simulationTick, companionSavePath);

        var snapshot = PresidentialDeskSnapshot.Create(world, country, simulationTime, simulationTick, companionSavePath, latestDecisionResult: latestDecisionResult);
        var json = Serialize(snapshot);
        AtomicFileWriter.WriteAllTextSafely(path, json);

        return path;
    }

    /// <summary>
    /// Exports a read-only display snapshot for the Godot presidential desk without saving or updating
    /// the authoritative game save file. Explicitly indicates read-only status in the snapshot metadata.
    /// </summary>
    public static string ExportReadOnlyDashboard(
        Country country,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null)
    {
        ArgumentNullException.ThrowIfNull(country);

        var path = targetPath ?? ResolveDefaultStateFilePath();
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var snapshot = PresidentialDeskSnapshot.Create(
            country,
            simulationTime,
            simulationTick,
            saveFilePath: null,
            latestDecisionResult: null,
            statusMessage: "Read-only presidential dashboard (authoritative state not synchronized)");

        var json = Serialize(snapshot);
        AtomicFileWriter.WriteAllTextSafely(path, json);

        return path;
    }

    /// <summary>
    /// Attempts to export a read-only display snapshot, catching any IO errors safely.
    /// </summary>
    public static bool TryExportReadOnlyDashboard(
        Country country,
        RepublicTime simulationTime,
        out string? exportedPath,
        ulong simulationTick = 0,
        string? targetPath = null)
    {
        exportedPath = null;
        if (country == null)
        {
            return false;
        }

        try
        {
            exportedPath = ExportReadOnlyDashboard(country, simulationTime, simulationTick, targetPath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Exports a read-only display snapshot for the Godot presidential desk for a country in a world
    /// without saving or updating the authoritative game save file. Explicitly indicates read-only status in the snapshot metadata.
    /// </summary>
    public static string ExportReadOnlyDashboard(
        WorldState world,
        Country country,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(country);

        var path = targetPath ?? ResolveDefaultStateFilePath();
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var snapshot = PresidentialDeskSnapshot.Create(
            country,
            simulationTime,
            simulationTick,
            saveFilePath: null,
            latestDecisionResult: null,
            statusMessage: "Read-only presidential dashboard (authoritative state not synchronized)");

        var json = Serialize(snapshot);
        AtomicFileWriter.WriteAllTextSafely(path, json);

        return path;
    }

    /// <summary>
    /// Attempts to export a read-only display snapshot for a country in a world, catching any IO errors safely.
    /// </summary>
    public static bool TryExportReadOnlyDashboard(
        WorldState world,
        Country country,
        RepublicTime simulationTime,
        out string? exportedPath,
        ulong simulationTick = 0,
        string? targetPath = null)
    {
        exportedPath = null;
        if (world == null || country == null)
        {
            return false;
        }

        try
        {
            exportedPath = ExportReadOnlyDashboard(world, country, simulationTime, simulationTick, targetPath);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Attempts to export the live simulation state to disk, catching any IO errors safely.
    /// </summary>
    public static bool TryExportState(
        Country country,
        RepublicTime simulationTime,
        out string? exportedPath,
        ulong simulationTick = 0,
        string? targetPath = null,
        string? saveFilePath = null)
    {
        exportedPath = null;
        if (country == null)
        {
            return false;
        }

        try
        {
            exportedPath = ExportState(country, simulationTime, simulationTick, targetPath, saveFilePath);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Attempts to export the live simulation state to disk, ignoring the output path.
    /// </summary>
    public static bool TryExportState(
        Country country,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null,
        string? saveFilePath = null)
    {
        return TryExportState(country, simulationTime, out _, simulationTick, targetPath, saveFilePath);
    }

    /// <summary>
    /// Attempts to export the live simulation state for a country within a complete world, catching any IO errors safely.
    /// </summary>
    public static bool TryExportState(
        WorldState world,
        Country country,
        RepublicTime simulationTime,
        out string? exportedPath,
        ulong simulationTick = 0,
        string? targetPath = null,
        string? saveFilePath = null)
    {
        exportedPath = null;
        if (world == null || country == null)
        {
            return false;
        }

        try
        {
            exportedPath = ExportState(world, country, simulationTime, simulationTick, targetPath, saveFilePath);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Attempts to export the live simulation state for a country within a complete world, ignoring the output path.
    /// </summary>
    public static bool TryExportState(
        WorldState world,
        Country country,
        RepublicTime simulationTime,
        ulong simulationTick = 0,
        string? targetPath = null,
        string? saveFilePath = null)
    {
        return TryExportState(world, country, simulationTime, out _, simulationTick, targetPath, saveFilePath);
    }

    /// <summary>
    /// Loads and deserializes a <see cref="PresidentialDeskSnapshot"/> from the specified or resolved file path.
    /// Returns null if the file does not exist or contains invalid data.
    /// </summary>
    public static PresidentialDeskSnapshot? LoadState(string? filePath = null)
    {
        var path = filePath ?? ResolveDefaultStateFilePath();
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            var json = File.ReadAllText(path);
            return Deserialize(json);
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>
    /// Applies an interactive presidential taxation decision using the authoritative Republic simulation rules,
    /// operating on the persistent authoritative simulation state, and exporting a structured action result.
    /// Missing or corrupted state files are rejected cleanly without creating default sample countries.
    /// </summary>
    public static PresidentialActionResult ApplyTaxDecision(
        double proposedIncomeTaxRate,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        string? snapshotCountryId = null;

        // 2. Resolve the authoritative save file path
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
            // targetStatePath is a JSON file (could be a SaveEnvelope or a PresidentialDeskSnapshot)
            if (!File.Exists(targetStatePath))
            {
                var missingResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply presidential taxation decision: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, missingResult);
                return missingResult;
            }

            // File exists. Check if it's corrupt JSON or what kind of JSON it is.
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
                    Message = $"Cannot apply presidential taxation decision: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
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
                    Message = $"Cannot apply presidential taxation decision: Simulation state file '{targetStatePath}' is empty. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, emptyResult);
                return emptyResult;
            }

            // Test if rawJson is valid JSON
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
                    Message = $"Cannot apply presidential taxation decision: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, corruptResult);
                return corruptResult;
            }

            using (doc)
            {
                // Check if the JSON is directly a SaveEnvelope (has "formatVersion" and "state" with "world")
                if (doc.RootElement.TryGetProperty("state", out var stateEl) && stateEl.TryGetProperty("world", out _))
                {
                    targetSavePath = targetStatePath;
                }
                else
                {
                    // It is a dashboard snapshot (PresidentialDeskSnapshot)
                    // Check if it has save_file_path property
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

                    if (!string.IsNullOrWhiteSpace(snapshotSavePath))
                    {
                        if (File.Exists(snapshotSavePath))
                        {
                            targetSavePath = snapshotSavePath;
                        }
                        else
                        {
                            // Authoritative save file referenced by dashboard snapshot does not exist
                            var missingReferencedSave = new PresidentialActionResult
                            {
                                RequestId = requestId ?? string.Empty,
                                Success = false,
                                Result = "StateMissingOrCorrupt",
                                Message = $"Cannot apply presidential taxation decision: Authoritative persistent simulation save file '{snapshotSavePath}' referenced by dashboard snapshot '{targetStatePath}' does not exist. Dashboard snapshots cannot substitute for complete saved games. No changes enacted."
                            };
                            TryWriteResultFile(targetStatePath, missingReferencedSave);
                            return missingReferencedSave;
                        }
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
                            // Dashboard snapshot exists, but the authoritative saved game does NOT exist!
                            var noSaveResult = new PresidentialActionResult
                            {
                                RequestId = requestId ?? string.Empty,
                                Success = false,
                                Result = "StateMissingOrCorrupt",
                                Message = $"Cannot apply presidential taxation decision: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. Dashboard snapshots cannot substitute for complete saved games. No changes enacted."
                            };
                            TryWriteResultFile(targetStatePath, noSaveResult);
                            return noSaveResult;
                        }
                    }
                }
            }
        }

        // 3. Load the authoritative SaveEnvelope<FullGameState>
        if (!File.Exists(targetSavePath))
        {
            var missingSaveResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot apply presidential taxation decision: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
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
                Message = $"Cannot apply presidential taxation decision: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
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
                Message = $"Cannot apply presidential taxation decision: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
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

            if (country == null)
            {
                var notFoundResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot apply presidential taxation decision: Sovereign country '{snapshotCountryId}' referenced by snapshot does not exist in authoritative save '{targetSavePath}'. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, notFoundResult);
                return notFoundResult;
            }
        }
        else
        {
            country = envelope.State.World.Countries.FirstOrDefault(c => string.Equals(c.Id, "player-country", StringComparison.OrdinalIgnoreCase))
                      ?? envelope.State.World.Countries.FirstOrDefault()!;
        }

        // 4. Derive Republic simulation time
        var launchEpoch = new DateTimeOffset(2027, 2, 10, 0, 0, 0, TimeSpan.FromHours(1));
        var saveTime = envelope.State.SaveTimestamp != default ? envelope.State.SaveTimestamp : launchEpoch;
        var simTime = new RepublicTime(saveTime, launchEpoch);
        var tick = envelope.State.CurrentTick;

        var prevRate = country.TaxPolicy.IncomeTaxRate;
        var prevApproval = country.HappinessRating;
        var prevStability = country.BaselineStability;

        // 4. Validate inputs (non-finite rates and constitutional bounds)
        if (!double.IsFinite(proposedIncomeTaxRate))
        {
            var invalidResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidInput",
                Message = "Taxation policy rejected: rates must be finite, valid numbers.",
                IncomeTaxRate = prevRate,
                PreviousIncomeTaxRate = prevRate,
                ApprovalRating = prevApproval,
                PreviousApprovalRating = prevApproval,
                StabilityRating = prevStability,
                PreviousStabilityRating = prevStability
            };
            TryWriteResultFile(targetStatePath, invalidResult);
            return invalidResult;
        }

        if (proposedIncomeTaxRate < 0.0 || proposedIncomeTaxRate > 0.70)
        {
            var boundsResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidInput",
                Message = "Taxation policy rejected: rates exceed constitutional bounds (Income: 0-70%).",
                IncomeTaxRate = prevRate,
                PreviousIncomeTaxRate = prevRate,
                ApprovalRating = prevApproval,
                PreviousApprovalRating = prevApproval,
                StabilityRating = prevStability,
                PreviousStabilityRating = prevStability
            };
            TryWriteResultFile(targetStatePath, boundsResult);
            return boundsResult;
        }

        // 5. Handle cancellation
        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Taxation policy adjustment cancelled by executive order. Existing tax rates and citizen approval preserved unchanged.",
                IncomeTaxRate = prevRate,
                PreviousIncomeTaxRate = prevRate,
                ApprovalRating = prevApproval,
                PreviousApprovalRating = prevApproval,
                StabilityRating = prevStability,
                PreviousStabilityRating = prevStability
            };
            TryWriteResultFile(targetStatePath, cancelResult);

            var exportCancelPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
                ? Path.ChangeExtension(targetStatePath, ".json")
                : targetStatePath;

            try
            {
                var snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick, targetSavePath, cancelResult.Message);
                var snapshotJson = Serialize(snapshot);
                AtomicFileWriter.WriteAllTextSafely(exportCancelPath, snapshotJson);
            }
            catch { /* best-effort export */ }

            return cancelResult;
        }

        // 6. Enact decision via PresidentialWorkspaceHandler
        var proposedPolicy = new TaxPolicy
        {
            IncomeTaxRate = proposedIncomeTaxRate,
            CorporateTaxRate = country.TaxPolicy.CorporateTaxRate,
            ImportTariffRate = country.TaxPolicy.ImportTariffRate
        };

        var outcome = PresidentialWorkspaceHandler.AdjustTaxPolicy(country, proposedPolicy, simTime, confirmed: true);
        if (!outcome.IsSuccess)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = outcome.Result.ToString(),
                Message = outcome.Message,
                IncomeTaxRate = prevRate,
                PreviousIncomeTaxRate = prevRate,
                ApprovalRating = prevApproval,
                PreviousApprovalRating = prevApproval,
                StabilityRating = prevStability,
                PreviousStabilityRating = prevStability
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        // 7. Persist authoritative save file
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
            // Revert in-memory mutations
            country.TaxPolicy.IncomeTaxRate = prevRate;
            country.HappinessRating = prevApproval;
            country.BaselineStability = prevStability;

            var persistFailResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PersistenceFailure",
                Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Changes not enacted.",
                IncomeTaxRate = prevRate,
                PreviousIncomeTaxRate = prevRate,
                ApprovalRating = prevApproval,
                PreviousApprovalRating = prevApproval,
                StabilityRating = prevStability,
                PreviousStabilityRating = prevStability
            };
            TryWriteResultFile(targetStatePath, persistFailResult);
            return persistFailResult;
        }

        // 8. Export updated dashboard snapshot for Godot
        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var snapshot = PresidentialDeskSnapshot.Create(country, simTime, tick + 1, targetSavePath, outcome.Message);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { /* best-effort export */ }

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = outcome.Message,
            CountryName = country.Name,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            PreviousIncomeTaxRate = prevRate,
            ApprovalRating = country.HappinessRating,
            PreviousApprovalRating = prevApproval,
            StabilityRating = country.BaselineStability,
            PreviousStabilityRating = prevStability
        };

        TryWriteResultFile(exportPath, successResult);
        return successResult;
    }

    /// <summary>
    /// Applies a presidential taxation policy decision directly to the provided country instance,
    /// evaluating constitutional bounds, input validity, and Phase 11 citizen approval rules.
    /// Can also persist through an ISaveGameManager or direct save file path.
    /// </summary>
    public static PresidentialActionResult ApplyTaxDecision(
        Country country,
        RepublicTime simulationTime,
        double proposedIncomeTaxRate,
        bool confirmed = true,
        ulong simulationTick = 0,
        string? stateFilePath = null,
        string? saveFilePath = null,
        ISaveGameManager? saveGameManager = null,
        string? saveSlot = null,
        string? requestId = null)
    {
        ArgumentNullException.ThrowIfNull(country);
        ArgumentNullException.ThrowIfNull(simulationTime);

        var targetPath = stateFilePath ?? ResolveDefaultStateFilePath();

        // 1. Validate inputs (non-finite rates and constitutional bounds)
        if (!double.IsFinite(proposedIncomeTaxRate))
        {
            var invalidResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidInput",
                Message = "Taxation policy rejected: rates must be finite, valid numbers."
            };
            TryWriteResultFile(targetPath, invalidResult);
            return invalidResult;
        }

        if (proposedIncomeTaxRate < 0.0 || proposedIncomeTaxRate > 0.70)
        {
            var boundsResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidInput",
                Message = "Taxation policy rejected: rates exceed constitutional bounds (Income: 0-70%)."
            };
            TryWriteResultFile(targetPath, boundsResult);
            return boundsResult;
        }

        var prevRate = country.TaxPolicy.IncomeTaxRate;
        var prevApproval = country.HappinessRating;
        var prevStability = country.BaselineStability;

        if (!confirmed)
        {
            var cancelResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Cancelled",
                Message = "Taxation policy adjustment cancelled by executive order. Existing tax rates and citizen approval preserved unchanged.",
                IncomeTaxRate = prevRate,
                PreviousIncomeTaxRate = prevRate,
                ApprovalRating = prevApproval,
                PreviousApprovalRating = prevApproval,
                StabilityRating = prevStability,
                PreviousStabilityRating = prevStability
            };
            TryWriteResultFile(targetPath, cancelResult);

            try
            {
                var snapshot = PresidentialDeskSnapshot.Create(country, simulationTime, simulationTick, saveFilePath, cancelResult.Message);
                var snapshotJson = Serialize(snapshot);
                AtomicFileWriter.WriteAllTextSafely(targetPath, snapshotJson);
            }
            catch { /* best-effort export */ }

            return cancelResult;
        }

        var proposedPolicy = new TaxPolicy
        {
            IncomeTaxRate = proposedIncomeTaxRate,
            CorporateTaxRate = country.TaxPolicy.CorporateTaxRate,
            ImportTariffRate = country.TaxPolicy.ImportTariffRate
        };

        var outcome = PresidentialWorkspaceHandler.AdjustTaxPolicy(country, proposedPolicy, simulationTime, confirmed: true);
        if (!outcome.IsSuccess)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = outcome.Result.ToString(),
                Message = outcome.Message,
                IncomeTaxRate = prevRate,
                PreviousIncomeTaxRate = prevRate,
                ApprovalRating = prevApproval,
                PreviousApprovalRating = prevApproval,
                StabilityRating = prevStability,
                PreviousStabilityRating = prevStability
            };
            TryWriteResultFile(targetPath, failResult);
            return failResult;
        }

        // Handle persistence
        if (saveGameManager != null)
        {
            try
            {
                saveGameManager.SaveGameAsync(saveSlot ?? "session").GetAwaiter().GetResult();
            }
            catch (Exception ex)
            {
                country.TaxPolicy.IncomeTaxRate = prevRate;
                country.HappinessRating = prevApproval;
                country.BaselineStability = prevStability;

                var persistFail = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "PersistenceFailure",
                    Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Changes not enacted.",
                    IncomeTaxRate = prevRate,
                    PreviousIncomeTaxRate = prevRate,
                    ApprovalRating = prevApproval,
                    PreviousApprovalRating = prevApproval,
                    StabilityRating = prevStability,
                    PreviousStabilityRating = prevStability
                };
                TryWriteResultFile(targetPath, persistFail);
                return persistFail;
            }
        }
        else
        {
            var effectiveSavePath = !string.IsNullOrWhiteSpace(saveFilePath)
                ? saveFilePath
                : Path.ChangeExtension(targetPath, ".sav");

            try
            {
                SaveAuthoritativeState(country, simulationTime, simulationTick + 1, effectiveSavePath);
            }
            catch (Exception ex)
            {
                country.TaxPolicy.IncomeTaxRate = prevRate;
                country.HappinessRating = prevApproval;
                country.BaselineStability = prevStability;

                var persistFail = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "PersistenceFailure",
                    Message = $"Persistence error: Failed to save authoritative simulation state ({ex.Message}). Changes not enacted.",
                    IncomeTaxRate = prevRate,
                    PreviousIncomeTaxRate = prevRate,
                    ApprovalRating = prevApproval,
                    PreviousApprovalRating = prevApproval,
                    StabilityRating = prevStability,
                    PreviousStabilityRating = prevStability
                };
                TryWriteResultFile(targetPath, persistFail);
                return persistFail;
            }
        }

        var nextTick = simulationTick + 1;
        ExportState(country, simulationTime, nextTick, targetPath, saveFilePath);

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = outcome.Result.ToString(),
            Message = outcome.Message,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            PreviousIncomeTaxRate = prevRate,
            ApprovalRating = country.HappinessRating,
            PreviousApprovalRating = prevApproval,
            StabilityRating = country.BaselineStability,
            PreviousStabilityRating = prevStability
        };

        TryWriteResultFile(targetPath, successResult);
        return successResult;
    }

    /// <summary>
    /// Calculates the expected citizen approval consequence according to Phase 11 rules
    /// (-0.5% approval per +1% tax increase, +0.5% approval per -1% tax decrease, and stability warnings).
    /// </summary>
    public static string EstimateTaxImpact(double currentRate, double proposedRate)
    {
        var deltaRate = proposedRate - currentRate;
        var approvalDelta = -deltaRate * 50.0;
        var stabilityWarning = string.Empty;

        if (currentRate <= 0.50 && proposedRate > 0.50)
        {
            stabilityWarning = " Warning: Stability penalty -2.0% (Rate exceeds 50% limit).";
        }
        else if (currentRate > 0.50 && proposedRate <= 0.50)
        {
            stabilityWarning = " Benefit: +2.0% stability restored (Rate eased to 50% or below).";
        }

        if (Math.Abs(deltaRate) < 0.0001)
        {
            return "No change in income tax rate. Public approval and stability will remain unchanged.";
        }

        var sign = approvalDelta > 0 ? "+" : string.Empty;
        var dir = deltaRate > 0 ? "hike" : "cut";
        return $"Tax {dir} of {(deltaRate >= 0 ? "+" : "")}{deltaRate * 100:0.#}%: Expected approval effect is {sign}{approvalDelta:0.#}%.{stabilityWarning}";
    }

    /// <summary>
    /// Creates and founds a sovereign country, initializes its treasury, stability, and tax policy,
    /// saves authoritative state, and exports the state file for the Godot presidential desk.
    /// Uses the authoritative CountryProfileFactory to generate rich procedural geography, resources, and institutions.
    /// Rejects duplicate founding if a sovereign nation has already been founded for this session.
    /// Enforces email verification if a registered account is present.
    /// Rejects names that do not contain the whole word 'Republic'.
    /// </summary>
    public static PresidentialActionResult CreateOrLoadCountry(
        string countryName,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        NationalFlag? flag = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? Path.ChangeExtension(targetStatePath, ".sav");

        if (flag is not null && !flag.IsValid())
        {
            var error = CreateInvalidInputResult(targetStatePath, "Invalid national flag design.", requestId);
            TryWriteResultFile(targetStatePath, error);
            return error;
        }

        var nameIdentityService = new PlayerIdentityService();
        var (isNameValid, nameValidationMsg) = nameIdentityService.ValidateCountryName(countryName);
        if (!isNameValid)
        {
            var invalidNameResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InvalidName",
                Message = nameValidationMsg,
                CountryName = countryName ?? string.Empty
            };
            TryWriteResultFile(targetStatePath, invalidNameResult);
            return invalidNameResult;
        }

        SaveEnvelope<FullGameState>? existingEnvelope = null;
        if (File.Exists(targetSavePath))
        {
            try
            {
                existingEnvelope = LoadAuthoritativeState(targetSavePath);
            }
            catch
            {
                // corrupted or unreadable save will be handled or recreated
            }
        }

        // Email Verification Precondition: If an account exists, email must be verified before country founding
        if (existingEnvelope?.State?.Account != null && !existingEnvelope.State.Account.PersonalIdentity.IsEmailVerified)
        {
            var unverifiedResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "EmailNotVerified",
                Message = "Email verification must be completed before a player can proceed to country creation.",
                CountryName = countryName.Trim(),
                OnboardingStep = OnboardingStep.AccountRegistered.ToString(),
                IsRegistered = true,
                IsEmailVerified = false,
                PlayerDisplayName = existingEnvelope.State.Account.GetPublicIdentity()
            };
            TryWriteResultFile(targetStatePath, unverifiedResult);
            return unverifiedResult;
        }

        // Duplicate Country Creation Protection: Prevent multiple sovereign nations from being created in one session
        var existingCountry = existingEnvelope?.State?.World?.Countries?.FirstOrDefault(c =>
            c.Id == "player-country" || c.IsFounded || string.Equals(c.Name, countryName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (existingCountry != null && (existingEnvelope?.State?.OnboardingStep >= OnboardingStep.CountryCreated || existingCountry.IsFounded))
        {
            var duplicateResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "DuplicateCountryCreation",
                Message = $"A sovereign nation ('{existingCountry.Name}') has already been founded for this session. Duplicate country creation is prohibited.",
                CountryName = existingCountry.Name,
                OnboardingStep = (existingEnvelope?.State?.OnboardingStep ?? OnboardingStep.CountryCreated).ToString(),
                IsRegistered = existingEnvelope?.State?.Account != null,
                IsEmailVerified = existingEnvelope?.State?.Account?.PersonalIdentity.IsEmailVerified ?? true,
                PlayerDisplayName = existingEnvelope?.State?.Account?.GetPublicIdentity() ?? string.Empty
            };
            TryWriteResultFile(targetStatePath, duplicateResult);
            return duplicateResult;
        }

        var launchEpoch = new DateTimeOffset(2027, 2, 10, 0, 0, 0, TimeSpan.FromHours(1));
        var simTime = new RepublicTime(launchEpoch, launchEpoch);
        var seed = Math.Abs(HashCode.Combine(countryName.Trim().ToUpperInvariant(), 1337));

        // Procedural generation using authoritative CountryProfileFactory with standardized initial metrics
        var factory = new CountryProfileFactory();
        var country = factory.CreateCountry(
            officialName: countryName.Trim(),
            seed: seed,
            foundingTime: simTime,
            id: "player-country",
            startingTreasury: CountryProfileFactory.StandardStartingTreasury,
            startingPopulation: CountryProfileFactory.StandardStartingPopulation);

        country.History.Enterprise.Founded = CivicEconomy.Today;
        if (existingEnvelope?.State?.Account != null)
            country.History.Enterprise.Settle(country,simTime,CivicEconomy.Today);
        country.FlagData = flag;
        country.HappinessRating = CountryProfileFactory.StandardStartingApproval;
        country.BaselineStability = CountryProfileFactory.StandardStartingStability;
        if (country.StateCapacity != null)
        {
            country.StateCapacity.GovernmentEffectiveness = CountryProfileFactory.StandardStartingStateCapacity;
            country.StateCapacity.AdministrativeCompetence = CountryProfileFactory.StandardStartingStateCapacity;
            country.StateCapacity.CivilServiceQuality = CountryProfileFactory.StandardStartingStateCapacity;
            country.StateCapacity.CorruptionControl = CountryProfileFactory.StandardStartingStateCapacity;
        }
        country.TaxPolicy.IncomeTaxRate = CountryProfileFactory.StandardStartingIncomeTaxRate;
        country.TaxPolicy.CorporateTaxRate = CountryProfileFactory.StandardStartingCorporateTaxRate;
        country.TaxPolicy.ImportTariffRate = CountryProfileFactory.StandardStartingImportTariffRate;

        // Establish inaugural democratic mandate: Ruling party and Opposition party
        country.FoundParty("Democratic Union", simTime, support: 55.0);
        country.FoundParty("National Civic Front", simTime);
        if (country.OppositionParty != null)
        {
            country.OppositionParty = country.OppositionParty with { Support = 45.0 };
        }
        // Founding establishes government without consuming an electoral cycle.

        if (existingEnvelope?.State != null)
        {
            if (existingEnvelope.State.Account != null)
            {
                existingEnvelope.State.Account.CurrentStep = OnboardingStep.CountryCreated;
                existingEnvelope.State.Account.OwnedCountryId = country.Id;
            }
            existingEnvelope.State.OnboardingStep = OnboardingStep.CountryCreated;
        }

        SaveAuthoritativeState(country, simTime, 0, targetSavePath);
        ExportState(country, simTime, 0, targetStatePath, targetSavePath, latestDecisionResult: $"Successfully founded {country.Name}. Executive desk ready.");

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Successfully founded {country.Name}. Executive desk ready.",
            FlagData = country.FlagData,
            CountryName = country.Name,
            CapitalCity = country.CapitalCity,
            Population = country.Profile?.Population ?? CountryProfileFactory.StandardStartingPopulation,
            PrimaryResource = country.Profile?.PrimaryResource ?? string.Empty,
            ConstitutionName = country.Profile?.ConstitutionName ?? string.Empty,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            PreviousIncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            PreviousApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            PreviousStabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "National Civic Front",
            ElectionResult = country.LastElection?.ToString() ?? string.Empty,
            IsReelected = true,
            OnboardingStep = OnboardingStep.CountryCreated.ToString(),
            IsRegistered = existingEnvelope?.State?.Account != null,
            IsEmailVerified = existingEnvelope?.State?.Account?.PersonalIdentity.IsEmailVerified ?? true,
            PlayerDisplayName = existingEnvelope?.State?.Account?.GetPublicIdentity() ?? string.Empty
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Registers a new player account with private personal identity, age verification, and verification token.
    /// </summary>

    /// <summary>
    /// Courts a target parliamentarian to defect to the President's ruling coalition in the National Assembly.
    /// Balances technocratic development grants against institutional committee chairs and raw political patronage.
    /// </summary>
    public static PresidentialActionResult ApplyCourtLegislatorDecision(
        string legislatorId,
        string incentiveType,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? Path.ChangeExtension(targetStatePath, ".sav");

        if (!File.Exists(targetSavePath))
        {
            var missingResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissing",
                Message = $"Cannot court lawmaker: Save state file '{targetSavePath}' not found."
            };
            TryWriteResultFile(targetStatePath, missingResult);
            return missingResult;
        }

        SaveEnvelope<FullGameState>? envelope;
        try
        {
            envelope = LoadAuthoritativeState(targetSavePath);
        }
        catch (Exception ex)
        {
            var errResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CorruptState",
                Message = $"Failed to load simulation state ({ex.Message})."
            };
            TryWriteResultFile(targetStatePath, errResult);
            return errResult;
        }

        var country = envelope?.State?.World?.Countries?.FirstOrDefault();
        if (country == null)
        {
            var errResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CountryNotFound",
                Message = "No active sovereign country found in simulation state."
            };
            TryWriteResultFile(targetStatePath, errResult);
            return errResult;
        }

        country.Legislature ??= new Republic.Core.Legislature.Models.ParliamentaryChamber();
        country.Legislature.InitializeDefaultLawmakers();

        var courtResult = country.Legislature.CourtLawmaker(legislatorId, incentiveType, country);
        if (!courtResult.Success)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CourtshipFailed",
                Message = courtResult.Message,
                CountryName = country.Name,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                CorruptionIndex = country.CorruptionIndex,
                LegislatureSeatsRuling = country.Legislature?.RulingPartySeats ?? 48,
                LegislatureSeatsOpposition = country.Legislature?.OppositionSeats ?? 42,
                LegislatureSeatsIndependent = country.Legislature?.IndependentSeats ?? 10,
                LegislatureChamberStatus = country.Legislature?.ChamberStatus ?? "Hung Parliament",
                LegislatureHasMajority = country.Legislature?.HasWorkingMajority ?? false
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        // Dispatch insider legislative intelligence from defected lawmaker
        var courtedLawmaker = country.Legislature?.Lawmakers?.FirstOrDefault(l =>
            string.Equals(l.Id, legislatorId, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(l.Name, legislatorId, StringComparison.OrdinalIgnoreCase));

        if (courtedLawmaker != null)
        {
            Republic.Core.Communication.Services.InGameCommunicationService.DispatchLegislatorDefectionIntel(
                country, courtedLawmaker, incentiveType, envelope?.State);
        }

        if (country.Legislature != null && country.Legislature.HasWorkingMajority)
        {
            Republic.Core.Communication.Services.InGameCommunicationService.DispatchChamberStatusAlert(
                country, country.Legislature, envelope?.State);
        }

        // Persist updated state
        ulong nextTick = 1;
        if (envelope?.State != null)
        {
            envelope.State.CurrentTick += 1;
            nextTick = envelope.State.CurrentTick;
            envelope.SavedAt = DateTimeOffset.UtcNow;
            var serializer = new JsonStateSerializer();
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));
        }

        // Export updated snapshot
        var clock = RepublicClock.CreateControlled();
        var snapshot = PresidentialDeskSnapshot.Create(country, clock.CurrentTime, nextTick, targetSavePath, latestDecisionResult: courtResult.Message);
        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase) ? Path.ChangeExtension(targetStatePath, ".json") : targetStatePath;
        AtomicFileWriter.WriteAllTextSafely(exportPath, Serialize(snapshot));

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = courtResult.Message,
            CountryName = country.Name,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            CorruptionIndex = country.CorruptionIndex,
            LegislatureSeatsRuling = country.Legislature?.RulingPartySeats ?? 48,
            LegislatureSeatsOpposition = country.Legislature?.OppositionSeats ?? 42,
            LegislatureSeatsIndependent = country.Legislature?.IndependentSeats ?? 10,
            LegislatureChamberStatus = country.Legislature?.ChamberStatus ?? "Hung Parliament",
            LegislatureHasMajority = country.Legislature?.HasWorkingMajority ?? false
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
        string? username = null) =>
        OnboardingDecisionService.RegisterAccountDecision(firstName, lastName, email, dateOfBirthString, stateFilePath, saveFilePath, requestId, referenceDate, gender, username);

    /// <summary>
    /// Verifies the player's registered email using the supplied token.
    /// </summary>
    public static PresidentialActionResult VerifyEmailDecision(
        string token,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        OnboardingDecisionService.VerifyEmailDecision(token, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Dispatches a fresh verification email token to the registered account with rate-limit protection.
    /// </summary>
    public static PresidentialActionResult ResendVerificationEmailDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        OnboardingDecisionService.ResendVerificationEmailDecision(stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Reads and returns the current onboarding state of the session without mutating state.
    /// </summary>
    public static PresidentialActionResult GetOnboardingStatusDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        OnboardingDecisionService.GetOnboardingStatusDecision(stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Confirms the player's inaugural presidential advisory council,
    /// advancing the onboarding journey to AdvisersIntroduced.
    /// </summary>
    public static PresidentialActionResult IntroduceAdvisersDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        OnboardingDecisionService.IntroduceAdvisersDecision(stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Unlocks a locked Special Adviser position using Sovereign Gems or designated buffs.
    /// </summary>
    public static PresidentialActionResult UnlockSpecialAdviserDecision(
        int slotNumber,
        string? unlockMethod = null,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        OnboardingDecisionService.UnlockSpecialAdviserDecision(slotNumber, unlockMethod, stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Transitions player to Campaign Headquarters, initializing the R 5,000,000 purse and campaign decisions.
    /// </summary>
    public static PresidentialActionResult EnterCampaignHeadquartersDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        CampaignDecisionService.EnterCampaignHeadquartersDecision(stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Courts a key civic or commercial interest group through bilateral negotiations, pledges, and campaign expenditures.
    /// </summary>
    public static PresidentialActionResult CourtInterestGroupDecisionAction(
        string groupId,
        decimal expenditureRepu = 250_000m,
        string pledge = "National Partnership Charter",
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        CampaignDecisionService.CourtInterestGroupDecisionAction(groupId, expenditureRepu, pledge, stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Executes a campaign decision with balanced 70:30 consequences, deducting from the campaign purse.
    /// </summary>
    public static PresidentialActionResult ExecuteCampaignDecisionAction(
        string decisionId,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        CampaignDecisionService.ExecuteCampaignDecisionAction(decisionId, stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Resolves national election night. If tally >= 50%, the player wins the presidential election!
    /// </summary>
    public static PresidentialActionResult ResolveElectionDecisionAction(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        ElectionDecisionService.ResolveElectionDecisionAction(stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Assumes office in the Presidential Executive Office after winning election night.
    /// </summary>
    public static PresidentialActionResult AssumeOfficeDecisionAction(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null,
        string? preferredTitle = null) =>
        OnboardingDecisionService.AssumeOfficeDecisionAction(stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId, preferredTitle);

    /// <summary>
    /// Resumes a game session from an authoritative save file, projecting the sovereign state
    /// <summary>
    /// Validates and records the player's choice of exactly two leadership archetypes,
    /// ratifying their presidential executive doctrine and advancing onboarding to LeadershipSelected.
    /// </summary>
    public static PresidentialActionResult SelectLeadershipDecision(
        IReadOnlyList<string>? archetypes,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        OnboardingDecisionService.SelectLeadershipDecision(archetypes, stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Validates and records the player's choice of exactly four national development priorities,
    /// establishing their inaugural legislative focus and advancing onboarding to DevelopmentPlansSelected.
    /// </summary>
    public static PresidentialActionResult SelectDevelopmentPlansDecision(
        IReadOnlyList<string>? plans,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string? requestingAccountId = null,
        string? targetCountryId = null) =>
        OnboardingDecisionService.SelectDevelopmentPlansDecision(plans, stateFilePath, saveFilePath, requestId, requestingAccountId, targetCountryId);

    /// <summary>
    /// Resumes a game session from an authoritative save file, projecting the sovereign state
    /// into the presidential desk state file for live gameplay.
    /// </summary>
    public static PresidentialActionResult ResumeFromSave(
        string? saveFilePath = null,
        string? stateFilePath = null,
        string? requestId = null)
    {
        var targetSavePath = saveFilePath ?? ResolveDefaultSaveFilePath();
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();

        if (!File.Exists(targetSavePath))
        {
            var missingResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot resume from save: Save file '{targetSavePath}' does not exist."
            };
            TryWriteResultFile(targetStatePath, missingResult);
            return missingResult;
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
            var corruptResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot resume from save: Save file '{targetSavePath}' is corrupted ({ex.Message})."
            };
            TryWriteResultFile(targetStatePath, corruptResult);
            return corruptResult;
        }

        if (envelope?.State?.World?.Countries == null || envelope.State.World.Countries.Count == 0)
        {
            var emptyResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot resume from save: Save file '{targetSavePath}' contains no valid countries."
            };
            TryWriteResultFile(targetStatePath, emptyResult);
            return emptyResult;
        }

        var country = envelope.State.World.Countries.FirstOrDefault(c => c.Id == "player-country")
            ?? envelope.State.World.Countries.First();

        var launchEpoch = new DateTimeOffset(2027, 2, 10, 0, 0, 0, TimeSpan.FromHours(1));
        var saveTime = envelope.State.SaveTimestamp != default ? envelope.State.SaveTimestamp : launchEpoch;
        var simTime = new RepublicTime(saveTime, launchEpoch);

        simTime = AdvancePresidentialClock(envelope, simTime);
        country.CheckProjectsCompletion(simTime);
        ExportState(envelope.State.World, country, simTime, envelope.State.CurrentTick, targetStatePath, targetSavePath, latestDecisionResult: $"Resumed game session from {Path.GetFileName(targetSavePath)}.");

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Successfully resumed game for {country.Name}.",
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance,
            ActiveProject = country.Projects.FirstOrDefault(p => p.IsActive)?.Name ?? "None",
            RulingParty = country.RulingParty?.Name ?? "Democratic Union",
            OppositionParty = country.OppositionParty?.Name ?? "National Civic Front",
            ElectionResult = country.LastElection?.ToString() ?? string.Empty,
            IsReelected = true
        };

        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    internal static RepublicTime AdvancePresidentialClock(SaveEnvelope<FullGameState> envelope, RepublicTime savedTime)
    {
        var elapsed = DateTimeOffset.UtcNow - envelope.SavedAt;
        return envelope.SavedAt != default && elapsed > TimeSpan.Zero
            ? savedTime.Add(elapsed)
            : savedTime;
    }

    internal static PresidentialActionResult RefreshGovernance(string targetStatePath, string? saveFilePath, string? requestId)
    {
        var (envelope, country, savedTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "refresh the presidential briefing");
        if (error != null) return error;

        var now = AdvancePresidentialClock(envelope!, savedTime);
        country!.CheckProjectsCompletion(now);
        var message = country.RuralRoadCommitment?.Record.LastOrDefault() ?? "Presidential briefing is current.";
        ExportState(envelope!.State!.World!, country, now, tick, targetStatePath, targetSavePath, latestDecisionResult: message);
        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = message,
            CountryName = country.Name
        };
        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    internal static PresidentialActionResult ApplyRuralRoadCommitment(
        string option, string targetStatePath, string? saveFilePath, string? requestId)
    {
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "act on the rural road commitment");
        if (error != null) return error;

        var commitment = country?.RuralRoadCommitment;
        if (envelope?.State?.World == null || country == null || commitment?.DueAt == null ||
            envelope.State.OnboardingStep != OnboardingStep.InOffice)
        {
            var invalid = CreateInvalidInputResult(targetStatePath, "No inaugural rural road commitment is active.", requestId);
            TryWriteResultFile(targetStatePath, invalid);
            return invalid;
        }

        simTime = AdvancePresidentialClock(envelope, simTime);
        country.CheckProjectsCompletion(simTime);
        var (success, message) = commitment.Decide(country, simTime, option);
        if (success)
        {
            ExportState(envelope.State.World, country, simTime, tick, targetStatePath, targetSavePath, latestDecisionResult: message);
        }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = success,
            Result = success ? "Success" : "InvalidInput",
            Message = message,
            TreasuryBalance = country.Treasury.Balance
        };
        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>Applies a capital development decision to the sovereign nation.</summary>
    public static PresidentialActionResult ApplyProjectDecision(
        string projectType = "Road",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string procurementType = "open_competitive") =>
        DomesticDecisionService.ApplyProjectDecision(projectType, confirmed, stateFilePath, saveFilePath, requestId, procurementType);

    /// <summary>
    /// Enacts an executive campaign rally directive, allocating funds from the national treasury
    /// to mobilize voters, increase ruling party support, and boost citizen approval.
    /// </summary>
    public static PresidentialActionResult ApplyCampaignRallyDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        CampaignDecisionService.ApplyCampaignRallyDecision(confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Enacts an authoritative executive office furniture procurement directive.
    /// Validates item ID against OfficeFurnitureCatalog, checks that the authoritative treasury has sufficient funds,
    /// deducts the cost exactly once upon successful purchase, updates persistent room state in the save file,
    /// and exports an updated desk snapshot and structured action result.
    /// </summary>
    public static PresidentialActionResult ApplyPurchaseFurnitureDecision(
        string itemId,
        string? category = null,
        double? price = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DomesticDecisionService.ApplyPurchaseFurnitureDecision(itemId, category, price, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Enacts an executive town hall or public citizen address directive.
    /// Costs R50,000 from the national treasury, boosting citizen approval (+1.0%),
    /// baseline stability (+1.5%), and ruling party polling support (+1.5%).
    /// </summary>
    public static PresidentialActionResult ApplyTownHallDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        CampaignDecisionService.ApplyTownHallDecision(confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Enacts an emergency executive crisis decree to resolve sovereign fiscal insolvency or civil unrest.
    /// Decree options:
    /// - "civic_relief": Allocates R100,000 to public services, lifting approval (+4.0%) and stability (+3.0%).
    /// - "austerity": Injects R500,000 from spending cuts, but reduces approval (-4.0%) and stability (-2.0%).
    /// </summary>
    public static PresidentialActionResult ApplyCrisisResponseDecision(
        string decreeType,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DomesticDecisionService.ApplyCrisisResponseDecision(decreeType, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Enacts a democratic national election decision, holding an election between the ruling party
    /// and opposition party, factoring in citizen approval and stability, certifying the result,
    /// and either renewing the executive mandate or enacting a peaceful transition of power.
    /// </summary>
    public static PresidentialActionResult ApplyElectionDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        ElectionDecisionService.ApplyElectionDecision(confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes an authoritative executive cabinet appointment decision (Technocrat vs Party Loyalist),
    /// recalculating ministerial state capacities and applying political polling consequences.
    /// Persists changes to the authoritative .sav file and updates the presidential desk state file.
    /// </summary>
    public static PresidentialActionResult ApplyCabinetAppointmentDecision(
        string portfolioName,
        string candidateType,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DomesticDecisionService.ApplyCabinetAppointmentDecision(portfolioName, candidateType, confirmed, stateFilePath, saveFilePath, requestId);

    internal static (SaveEnvelope<FullGameState>? Envelope, Country? Country, RepublicTime SimTime, ulong Tick, string TargetSavePath, PresidentialActionResult? Error) ResolveAuthoritativeCountry(
        string targetStatePath,
        string? saveFilePath,
        string? requestId,
        string operationName)
    {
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
                    Message = $"Cannot {operationName}: Authoritative simulation state file '{targetStatePath}' does not exist. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, missingResult);
                return (null, null, default, 0, string.Empty, missingResult);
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
                    Message = $"Cannot {operationName}: Unable to read simulation state file '{targetStatePath}' ({ex.Message}). No changes enacted."
                };
                TryWriteResultFile(targetStatePath, ioResult);
                return (null, null, default, 0, string.Empty, ioResult);
            }

            if (string.IsNullOrWhiteSpace(rawJson))
            {
                var emptyResult = new PresidentialActionResult
                {
                    RequestId = requestId ?? string.Empty,
                    Success = false,
                    Result = "StateMissingOrCorrupt",
                    Message = $"Cannot {operationName}: Simulation state file '{targetStatePath}' is empty. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, emptyResult);
                return (null, null, default, 0, string.Empty, emptyResult);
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
                    Message = $"Cannot {operationName}: Simulation state file '{targetStatePath}' contains corrupted or invalid JSON. No changes enacted."
                };
                TryWriteResultFile(targetStatePath, corruptResult);
                return (null, null, default, 0, string.Empty, corruptResult);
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
                                Message = $"Cannot {operationName}: Authoritative persistent simulation save file could not be found for dashboard snapshot '{targetStatePath}'. No changes enacted."
                            };
                            TryWriteResultFile(targetStatePath, noSaveResult);
                            return (null, null, default, 0, string.Empty, noSaveResult);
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
                Message = $"Cannot {operationName}: Authoritative simulation save file '{targetSavePath}' does not exist. No changes enacted."
            };
            TryWriteResultFile(targetStatePath, missingSaveResult);
            return (null, null, default, 0, string.Empty, missingSaveResult);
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
                Message = $"Cannot {operationName}: Authoritative simulation save file '{targetSavePath}' is corrupted or contains invalid data ({ex.Message}). No changes enacted."
            };
            TryWriteResultFile(targetStatePath, corruptSaveResult);
            return (null, null, default, 0, string.Empty, corruptSaveResult);
        }

        if (envelope?.State?.World?.Countries == null || envelope.State.World.Countries.Count == 0)
        {
            var noCountryResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissingOrCorrupt",
                Message = $"Cannot {operationName}: Authoritative save file '{targetSavePath}' does not contain a valid sovereign country. No changes enacted."
            };
            TryWriteResultFile(targetStatePath, noCountryResult);
            return (null, null, default, 0, string.Empty, noCountryResult);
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

        return (envelope, country, simTime, tick, targetSavePath, null);
    }

    /// <summary>
    /// Evaluates and applies a presidential decision regarding a proactive Chief of Staff recommendation.
    /// Decisions: "accept", "reject", "defer".
    /// </summary>
    public static PresidentialActionResult ApplyChiefOfStaffDecision(
        string recommendationId,
        string decision,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply Chief of Staff decision");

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
                Message = "Chief of Staff recommendation review cancelled. No executive action taken.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var officialsService = new ActiveOfficialsService();
        bool success = officialsService.ApplyRecommendationDecision(country!, recommendationId, decision, out var outcomeMessage);

        if (!success)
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
            SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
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

    /// <summary>
    /// Executes a presidential security directive in response to a national security threat report.
    /// Directives: "mobilize", "sweep", "deescalate", "set_defcon".
    /// </summary>
    public static PresidentialActionResult ApplySecurityDirective(
        string threatId,
        string directive,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply security directive");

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
                Message = "Security directive order cancelled. National security posture unchanged.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var officialsService = new ActiveOfficialsService();
        bool success = officialsService.ApplySecurityDirective(country!, threatId, directive, out var outcomeMessage);

        if (!success)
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
            SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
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

    /// <summary>
    /// Executes an authoritative presidential media-management action (statement, hush_money, or censorship)
    /// in response to a published or leaked media report, updating authoritative state and exporting an updated snapshot.
    /// </summary>
    public static PresidentialActionResult ApplyMediaResponse(
        string reportId,
        string responseType,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply media management response");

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
                Message = "Media response action cancelled. No executive action taken.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance,
                CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var mediaService = new MediaSimulationService();
        bool success = mediaService.ApplyMediaResponse(country!, reportId, responseType, out var outcomeMessage);

        if (!success)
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
                TreasuryBalance = country.Treasury.Balance,
                CorruptionControl = country.StateCapacity?.CorruptionControl ?? 0.3
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        try
        {
            SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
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

    /// <summary>
    /// Executes an authoritative presidential investment decision (accept, reject, or negotiate)
    /// on a private-sector investment proposal, updating authoritative state and exporting an updated snapshot.
    /// </summary>
    public static PresidentialActionResult ApplyInvestmentDecision(
        string proposalId,
        string decision,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply private sector investment decision");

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
                Message = "Investment proposal review cancelled. No executive action taken.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var privateSectorService = new PrivateSectorService();
        bool success = privateSectorService.ApplyInvestmentDecision(country!, proposalId, decision, out var outcomeMessage);

        if (!success)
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
            SaveAuthoritativeState(country!, simTime, tick, targetSavePath);
        }
        catch { /* best-effort save */ }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        PresidentialDeskSnapshot? snapshot = null;
        try
        {
            snapshot = PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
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

    /// <summary>
    /// Executes an authoritative presidential trade proposal, offering commodities or currency to a target nation.
    /// Performs atomic pre-execution validation of country solvency and commodity availability.
    /// </summary>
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
        string? requestId = null) =>
        InternationalDecisionService.ApplyBilateralTradeProposal(targetCountryId, offeredResourceType, offeredQuantity, requestedResourceType, requestedQuantity, currencyPayment, isRecurring, totalDeliveryCycles, notes, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Submits a bilateral counter-offer to an existing trade proposal, revising terms and invalidating prior approvals.
    /// </summary>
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
        string? requestId = null) =>
        InternationalDecisionService.ApplyTradeCounterProposal(proposalId, newOfferedResourceType, newOfferedQuantity, newRequestedResourceType, newRequestedQuantity, newCurrencyPayment, notes, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Authoritatively accepts and executes an agreed bilateral trade proposal as a single atomic transaction.
    /// Debits and credits both countries simultaneously with complete rollback on any shortfall.
    /// </summary>
    public static PresidentialActionResult ApplyAcceptBilateralTrade(
        string proposalId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null,
        string dealType = "transparent") =>
        InternationalDecisionService.ApplyAcceptBilateralTrade(proposalId, confirmed, stateFilePath, saveFilePath, requestId, dealType);

    /// <summary>
    /// Rejects or cancels an active or pending bilateral trade proposal.
    /// </summary>
    public static PresidentialActionResult ApplyRejectBilateralTrade(
        string proposalId,
        string? reason = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        InternationalDecisionService.ApplyRejectBilateralTrade(proposalId, reason, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes a presidential resource concession decision (Mining, Energy, or Port rights)
    /// to foreign or domestic entities. Closed/crony awards grant immediate cash but spike Corruption;
    /// open competitive tenders enhance transparency.
    /// </summary>
    public static PresidentialActionResult ApplyResourceConcessionDecision(
        string concessionType = "Mining",
        string beneficiary = "connected_firm",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        InternationalDecisionService.ApplyResourceConcessionDecision(concessionType, beneficiary, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes an authoritative presidential decision on foreign aid or multilateral loans.
    /// Diverting funds into executive accounts causes severe Corruption increases and international sanctions risk.
    /// Transparent deployment strengthens governance and public trust.
    /// </summary>
    public static PresidentialActionResult ApplyAidOrLoanDecision(
        string actionType = "divert",
        double amount = 2_000_000.0,
        string aidSource = "IMF Development Facility",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        InternationalDecisionService.ApplyAidOrLoanDecision(actionType, amount, aidSource, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes an authoritative presidential diplomatic envoy appointment.
    /// Appointing unqualified political loyalists causes moderate Corruption increases and strains foreign relations.
    /// Appointing seasoned career diplomats lowers Corruption and improves bilateral standing.
    /// </summary>
    public static PresidentialActionResult ApplyDiplomaticAppointmentDecision(
        string postName = "Ambassador to United Nations",
        string candidateType = "career_diplomat",
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        InternationalDecisionService.ApplyDiplomaticAppointmentDecision(postName, candidateType, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Opens an initial diplomatic mission or relation with a target country.
    /// </summary>
    public static PresidentialActionResult ApplyOpenDiplomaticRelation(
        string targetCountryId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        InternationalDecisionService.ApplyOpenDiplomaticRelation(targetCountryId, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Formally grants sovereign diplomatic recognition to another sovereign nation.
    /// </summary>
    public static PresidentialActionResult ApplyRecognizeDiplomaticRelation(
        string targetCountryId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        InternationalDecisionService.ApplyRecognizeDiplomaticRelation(targetCountryId, confirmed, stateFilePath, saveFilePath, requestId);

    internal static void TryWriteResultFile(string stateOrSavePath, PresidentialActionResult result)
    {
        try
        {
            var resultPath = ResolveDefaultResultFilePath(stateOrSavePath);
            var resultJson = JsonSerializer.Serialize(result, SerializerOptions);
            AtomicFileWriter.WriteAllTextSafely(resultPath, resultJson);
        }
        catch { /* best-effort write */ }
    }

    /// <summary>
    /// Applies an executive decision to adopt or transition to a new national strategic direction.
    /// Incurs R 25M retooling expense, political transition friction (-5% stability, -4% approval), and enforces cooldown.
    /// </summary>
    public static PresidentialActionResult ApplyStrategicDirectionDecision(
        string strategicDirectionName,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "set national strategic direction");

        if (error != null)
        {
            return error;
        }

        if (!Enum.TryParse<NationalStrategicDirection>(strategicDirectionName, true, out var direction))
        {
            var invalidDirResult = CreateInvalidInputResult(
                targetStatePath,
                $"Invalid national strategic direction '{strategicDirectionName}'. Valid options: Industrialisation, ScienceAndTechnology, EnergyIndependence, HumanDevelopment, InfrastructureDevelopment, RegionalInfluence, BalancedGrowth.",
                requestId);
            TryWriteResultFile(targetStatePath, invalidDirResult);
            return invalidDirResult;
        }

        var strategyService = new NationalStrategyService();

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose adopting {direction.GetDisplayName()}: R 25,000,000 administrative retooling expense, 14-day transition friction (-5% stability, -4% approval), and 30-day change cooldown.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        var (success, outcomeMessage, profile) = strategyService.SetStrategicDirection(country!, direction, simTime);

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

        try
        {
            var snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = success,
            Result = success ? "Success" : "Failed",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Applies an executive directive to launch or execute a covert foreign espionage or domestic reconnaissance operation.
    /// Validates military level unlocking thresholds (L15 for basic, L20 for advanced) and prerequisites.
    /// </summary>
    public static PresidentialActionResult ApplyLaunchIntelligenceOperation(
        string operationTypeName,
        string targetCountryId,
        string? title = null,
        bool confirmed = true,
        bool resolveImmediately = false,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "launch intelligence operation");

        if (error != null)
        {
            return error;
        }

        string normalizedOpType = (operationTypeName ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "economicespionage" or "economic_espionage" or "economic espionage" or "industrial_espionage" => "IndustrialSabotage",
            "infrastructurescouting" or "infrastructure_scouting" or "infrastructure scouting" or "cyber" => "CyberIntrusion",
            "militaryreconnaissance" or "military_reconnaissance" or "military_recon" or "recon" or "reconnaissance" => "MilitaryReconnaissance",
            _ => operationTypeName ?? string.Empty
        };

        if (!Enum.TryParse<IntelligenceOperationType>(normalizedOpType, true, out var opType))
        {
            var invalidTypeResult = CreateInvalidInputResult(
                targetStatePath,
                $"Invalid intelligence operation type '{operationTypeName}'.",
                requestId);
            TryWriteResultFile(targetStatePath, invalidTypeResult);
            return invalidTypeResult;
        }

        var world = envelope?.State?.World;
        var targetCountry = world?.Countries?.FirstOrDefault(c => string.Equals(c.Id, targetCountryId, StringComparison.OrdinalIgnoreCase));

        if (targetCountry == null && opType >= IntelligenceOperationType.StrategicIntelligence)
        {
            var invalidTargetResult = CreateInvalidInputResult(
                targetStatePath,
                $"Foreign espionage target nation '{targetCountryId}' was not found in world state.",
                requestId);
            TryWriteResultFile(targetStatePath, invalidTargetResult);
            return invalidTargetResult;
        }

        var intelService = new IntelligenceProgressionService();
        var (isUnlocked, unlockReason, reqLevel) = intelService.CheckOperationPrerequisites(country!, opType);

        if (!isUnlocked)
        {
            var lockedResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PrerequisitesNotMet",
                Message = $"Intelligence operation locked: {unlockReason}",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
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
                Message = $"Ready to launch {opType} targeting {targetCountry?.Name ?? targetCountryId}. Prerequisites verified at Military Level {country!.MilitaryLevel}.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        var effectiveTarget = targetCountry ?? country!;
        var opTitle = !string.IsNullOrWhiteSpace(title) ? title : $"{opType} against {effectiveTarget.Name}";
        var (launchSuccess, outcomeMessage, op) = intelService.LaunchOperation(country!, effectiveTarget, opType, opTitle, simTime);

        if (op != null && resolveImmediately)
        {
            var (_, resMsg, _) = intelService.ResolveOperation(op, country!, effectiveTarget, simTime);
            outcomeMessage = resMsg;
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

        try
        {
            var snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMessage);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = launchSuccess,
            Result = launchSuccess ? "Success" : "Failed",
            Message = outcomeMessage,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Applies an executive directive to execute a domestic counterintelligence sweep.
    /// Uncovers foreign espionage threats and heightens security posture.
    /// </summary>
    public static PresidentialActionResult ApplyCounterintelligenceSweep(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "conduct counterintelligence sweep");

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
                Message = "Domestic counterintelligence sweep stood down by presidential instruction.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, cancelResult);
            return cancelResult;
        }

        var intelService = new IntelligenceProgressionService();
        var outcome = intelService.ConductCounterintelligenceSweep(country!, simTime);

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

        try
        {
            var snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcome.Message)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcome.Message);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = outcome.Success,
            Result = outcome.Success ? "Success" : "Failed",
            Message = outcome.Message,
            CountryName = country!.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Checks for and processes any pending presidential decision request written to disk by the Godot client.
    /// If presidential_desk_request.json exists, reads the proposed rate and confirmed flag,
    /// applies the decision via <see cref="ApplyTaxDecision(double, bool, string?, string?)"/>,
    /// ensures the updated state file is exported, deletes the request file, and returns the action result.
    /// Returns null if no request file exists.
    /// </summary>
    /// <summary>
    /// Executes a hostile military directive or attack against a foreign target nation.
    /// Deducts deployment costs, calculates combat outcome, casualties, and systemic repercussions.
    /// </summary>
    public static PresidentialActionResult ApplyMilitaryOperation(
        string targetCountryName,
        string operationType = "Airstrike",
        int troopsCommitted = 1000,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "execute military operation");

        if (error != null)
        {
            return error;
        }

        if (string.IsNullOrWhiteSpace(targetCountryName))
        {
            var noTarget = CreateInvalidInputResult(targetStatePath, "Military operation requires a valid foreign target country.", requestId);
            TryWriteResultFile(targetStatePath, noTarget);
            return noTarget;
        }

        if (string.Equals(targetCountryName, country!.Name, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(targetCountryName, country.Id, StringComparison.OrdinalIgnoreCase))
        {
            var selfAttack = CreateInvalidInputResult(targetStatePath, "Cannot launch hostile military operations against your own sovereign territory.", requestId);
            TryWriteResultFile(targetStatePath, selfAttack);
            return selfAttack;
        }

        if (troopsCommitted <= 0)
        {
            var invalidTroops = CreateInvalidInputResult(targetStatePath, "Troop commitment must be greater than zero.", requestId);
            TryWriteResultFile(targetStatePath, invalidTroops);
            return invalidTroops;
        }

        int availablePersonnel = country.MilitaryLevel * 2500;
        if (troopsCommitted > availablePersonnel)
        {
            var exceedResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "PrerequisitesNotMet",
                Message = $"Troop commitment ({troopsCommitted:N0}) exceeds available standing armed forces personnel ({availablePersonnel:N0} at Military Level {country.MilitaryLevel}).",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, exceedResult);
            return exceedResult;
        }

        decimal operationCost = troopsCommitted * 100m;
        if (country.Treasury.Balance < (double)operationCost)
        {
            var brokeResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InsufficientFunds",
                Message = $"Insufficient treasury reserves for military deployment. Required: {RepuTreasury.Format((double)operationCost)}, Available: {country.Treasury.FormattedBalance}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, brokeResult);
            return brokeResult;
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Ready to launch {operationType} targeting {targetCountryName}. Deployment Cost: {RepuTreasury.Format((double)operationCost)}. Confirmation required.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        // Deduct treasury deployment cost
        country.Treasury.TryWithdraw((double)operationCost);

        // Calculate simulation combat outcome
        var defMinister = country.GetMinister(CabinetPortfolio.Defense);
        double ministerBonus = (defMinister != null && defMinister.IsAppointed) ? (defMinister.Competence * 0.15) : 0.0;
        double baseOdds = Math.Min(0.85, 0.40 + (country.MilitaryLevel * 0.015) + ministerBonus);

        int seed = Math.Abs(HashCode.Combine(country.Id, targetCountryName, operationType, (int)tick));
        bool success = (seed % 100) < (int)(baseOdds * 100);

        int casualties = success ? (int)(troopsCommitted * 0.04) : (int)(troopsCommitted * 0.15);
        int enemyCasualties = success ? (int)(troopsCommitted * 0.20) : (int)(troopsCommitted * 0.06);

        string outcomeMsg;
        if (success)
        {
            country.HappinessRating = Math.Clamp(country.HappinessRating + 3.0, 0.0, 100.0);
            country.GrossDomesticProduct += 1_500_000.0;
            outcomeMsg = $"Operation {operationType} against {targetCountryName} succeeded! Strategic objectives secured. Target casualties: {enemyCasualties:N0}. Friendly losses: {casualties:N0}. Cost: {RepuTreasury.Format((double)operationCost)}.";
        }
        else
        {
            country.HappinessRating = Math.Clamp(country.HappinessRating - 5.0, 0.0, 100.0);
            country.BaselineStability = Math.Clamp(country.BaselineStability - 3.0, 0.0, 100.0);
            outcomeMsg = $"Operation {operationType} against {targetCountryName} encountered fierce defensive resistance. Tactical retreat ordered. Friendly losses: {casualties:N0}. Target casualties: {enemyCasualties:N0}. Cost: {RepuTreasury.Format((double)operationCost)}.";
        }

        // Persist authoritative save file
        if (envelope?.State != null && !string.IsNullOrWhiteSpace(targetSavePath))
        {
            envelope.State.CurrentTick = tick + 1;
            envelope.SavedAt = DateTimeOffset.UtcNow;
            var serializer = new JsonStateSerializer();
            var updatedSavePayload = serializer.Serialize(envelope);
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, updatedSavePayload);
        }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var world = envelope?.State?.World;
            var snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMsg)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath, latestDecisionResult: outcomeMsg);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = success,
            Result = success ? "Success" : "TacticalDefeat",
            Message = outcomeMsg,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Proposes a new legislative bill with 50:50 consequence balance to Parliament.
    /// </summary>
    public static PresidentialActionResult ApplyProposeBillDecision(
        string title,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "propose legislative bill");

        if (error != null)
        {
            return error;
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            var noTitle = CreateInvalidInputResult(targetStatePath, "Cannot propose bill: Bill title cannot be empty.", requestId);
            TryWriteResultFile(targetStatePath, noTitle);
            return noTitle;
        }

        if (country!.PendingBill != null)
        {
            var alreadyPending = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AlreadyActive",
                Message = $"A legislative bill ('{country.PendingBill.Title}') is already pending a parliamentary vote.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, alreadyPending);
            return alreadyPending;
        }

        var bill = country.ProposeBill(title);
        if (bill == null)
        {
            var fail = CreateInvalidInputResult(targetStatePath, "Failed to submit bill to parliament.", requestId);
            TryWriteResultFile(targetStatePath, fail);
            return fail;
        }

        // Dispatch legislative committee reading dispatch
        Republic.Core.Communication.Services.InGameCommunicationService.DispatchLegislatorBillReview(
            country, bill, "proposed", envelope?.State);

        if (envelope?.State != null && !string.IsNullOrWhiteSpace(targetSavePath))
        {
            envelope.State.CurrentTick = tick + 1;
            envelope.SavedAt = DateTimeOffset.UtcNow;
            var serializer = new JsonStateSerializer();
            var updatedSavePayload = serializer.Serialize(envelope);
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, updatedSavePayload);
        }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var world = envelope?.State?.World;
            var snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Bill '{bill.Title}' submitted to Parliament. Category: {bill.Category}. Trade-off: {bill.PositiveConsequence} vs {bill.NegativeConsequence}.",
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Conducts a roll-call vote on a pending bill using the deterministic anti-save-scumming difficulty engine.
    /// </summary>
    public static PresidentialActionResult ApplyVoteBillDecision(
        string? title = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "vote legislative bill");

        if (error != null)
        {
            return error;
        }

        var targetBill = string.IsNullOrWhiteSpace(title) ? country!.PendingBill : country!.Bills.FirstOrDefault(b => b.Title.Equals(title.Trim(), StringComparison.OrdinalIgnoreCase));
        if (targetBill == null)
        {
            var noBill = CreateInvalidInputResult(targetStatePath, "No pending legislative bill found to vote upon.", requestId);
            TryWriteResultFile(targetStatePath, noBill);
            return noBill;
        }

        var policy = NationalAccounts.Policies.GetValueOrDefault(targetBill.Category, NationalAccounts.Policies["Governance"]);
        if (!targetBill.IsPending || country!.Treasury.Balance < -policy.Cash)
        {
            var blocked = CreateInvalidInputResult(targetStatePath, !targetBill.IsPending
                ? "This bill has already been voted on." : $"Appropriation requires R {-policy.Cash:N0}. The bill remains pending.", requestId);
            TryWriteResultFile(targetStatePath, blocked);
            return blocked;
        }
        var voted = country!.VoteBill(targetBill, simTime);
        if (voted == null || voted.Status == CountryBillStatus.Pending)
        {
            var voteFail = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "Failed",
                Message = "Parliamentary vote failed to conduct. Ensure an active ruling party is established.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, voteFail);
            return voteFail;
        }

        // Dispatch legislative roll call result
        Republic.Core.Communication.Services.InGameCommunicationService.DispatchLegislatorBillReview(
            country, voted, voted.IsPassed ? "passed" : "defeated", envelope?.State);

        if (envelope?.State != null && !string.IsNullOrWhiteSpace(targetSavePath))
        {
            envelope.State.CurrentTick = tick + 1;
            envelope.SavedAt = DateTimeOffset.UtcNow;
            var serializer = new JsonStateSerializer();
            var updatedSavePayload = serializer.Serialize(envelope);
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, updatedSavePayload);
        }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var world = envelope?.State?.World;
            var snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = voted.IsPassed,
            Result = voted.IsPassed ? "Passed" : "Defeated",
            Message = voted.IsPassed
                ? $"Bill '{voted.Title}' PASSED Parliament ({voted.AyesCount}/{voted.TotalVotes} Ayes). Enacted consequences applied: {voted.PositiveConsequence} | {voted.NegativeConsequence}."
                : $"Bill '{voted.Title}' DEFEATED in Parliament ({voted.AyesCount}/{voted.TotalVotes} Ayes, required {voted.RequiredMajorityPercentage}%).",
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Exercises executive presidential veto on an enacted bill.
    /// </summary>
    public static PresidentialActionResult ApplyVetoBillDecision(
        string title,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "veto legislative bill");

        if (error != null)
        {
            return error;
        }

        if (string.IsNullOrWhiteSpace(title))
        {
            var noTitle = CreateInvalidInputResult(targetStatePath, "Veto requires a specific enacted bill title.", requestId);
            TryWriteResultFile(targetStatePath, noTitle);
            return noTitle;
        }

        bool vetoSucceeded = country!.VetoBill(title, out var msg);

        var vetoedBill = country.Bills.FirstOrDefault(b => string.Equals(b.Title, title, StringComparison.OrdinalIgnoreCase))
            ?? new CountryBill(title, country.Id, CountryBillStatus.Vetoed);
        Republic.Core.Communication.Services.InGameCommunicationService.DispatchLegislatorBillReview(
            country, vetoedBill, "vetoed", envelope?.State);

        if (envelope?.State != null && !string.IsNullOrWhiteSpace(targetSavePath))
        {
            envelope.State.CurrentTick = tick + 1;
            envelope.SavedAt = DateTimeOffset.UtcNow;
            var serializer = new JsonStateSerializer();
            var updatedSavePayload = serializer.Serialize(envelope);
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, updatedSavePayload);
        }

        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase)
            ? Path.ChangeExtension(targetStatePath, ".json")
            : targetStatePath;

        try
        {
            var world = envelope?.State?.World;
            var snapshot = world != null
                ? PresidentialDeskSnapshot.Create(world, country!, simTime, tick + 1, targetSavePath)
                : PresidentialDeskSnapshot.Create(country!, simTime, tick + 1, targetSavePath);
            var snapshotJson = Serialize(snapshot);
            AtomicFileWriter.WriteAllTextSafely(exportPath, snapshotJson);
        }
        catch { }

        var result = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = vetoSucceeded,
            Result = vetoSucceeded ? "VetoSustained" : "VetoOverridden",
            Message = msg,
            CountryName = country.Name,
            IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };

        TryWriteResultFile(targetStatePath, result);
        return result;
    }

    /// <summary>
    /// Authoritatively marks an in-game communication, floor dispatch, or diplomatic cable as read.
    /// </summary>
    public static PresidentialActionResult ApplyMarkEmailRead(
        string emailId,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var targetSavePath = saveFilePath ?? Path.ChangeExtension(targetStatePath, ".sav");

        if (!File.Exists(targetSavePath))
        {
            var missingResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "StateMissing",
                Message = $"Cannot mark email read: Save state file '{targetSavePath}' not found."
            };
            TryWriteResultFile(targetStatePath, missingResult);
            return missingResult;
        }

        SaveEnvelope<FullGameState>? envelope;
        try
        {
            envelope = LoadAuthoritativeState(targetSavePath);
        }
        catch (Exception ex)
        {
            var errResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CorruptState",
                Message = $"Failed to load simulation state ({ex.Message})."
            };
            TryWriteResultFile(targetStatePath, errResult);
            return errResult;
        }

        var country = envelope?.State?.World?.Countries?.FirstOrDefault();
        if (country == null)
        {
            var errResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "CountryNotFound",
                Message = "No active sovereign country found in simulation state."
            };
            TryWriteResultFile(targetStatePath, errResult);
            return errResult;
        }

        if (envelope?.State?.Workspace?.Emails != null)
        {
            if (string.IsNullOrEmpty(emailId) || string.Equals(emailId, "all", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var em in envelope.State.Workspace.Emails)
                {
                    em.IsRead = true;
                }
            }
            else
            {
                var email = envelope.State.Workspace.Emails.FirstOrDefault(e =>
                    string.Equals(e.Id, emailId, StringComparison.OrdinalIgnoreCase));
                if (email != null)
                {
                    email.IsRead = true;
                }
            }
        }

        if (envelope?.State != null)
        {
            envelope.SavedAt = DateTimeOffset.UtcNow;
            var serializer = new JsonStateSerializer();
            AtomicFileWriter.WriteAllTextSafely(targetSavePath, serializer.Serialize(envelope));
        }

        var clock = RepublicClock.CreateControlled();
        var snapshot = PresidentialDeskSnapshot.Create(country, clock.CurrentTime, envelope?.State?.CurrentTick ?? 0, targetSavePath);
        var exportPath = targetStatePath.EndsWith(".sav", StringComparison.OrdinalIgnoreCase) ? Path.ChangeExtension(targetStatePath, ".json") : targetStatePath;
        AtomicFileWriter.WriteAllTextSafely(exportPath, Serialize(snapshot));

        var successResult = new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = true,
            Result = "Success",
            Message = $"Communication '{emailId}' marked as read.",
            CountryName = country.Name,
            ApprovalRating = country.HappinessRating,
            StabilityRating = country.BaselineStability,
            TreasuryBalance = country.Treasury.Balance
        };
        TryWriteResultFile(targetStatePath, successResult);
        return successResult;
    }

    /// <summary>
    /// Adjusts national ministry budget allocations across Defense, Healthcare, Education, Infrastructure, and Science.
    /// Rebalances fiscal expenditures, updates macroeconomic cycle, and calculates projected inflation and budget balance.
    /// </summary>
    public static PresidentialActionResult ApplyAdjustBudgetDecision(
        double? defenseAllocation = null,
        double? healthcareAllocation = null,
        double? educationAllocation = null,
        double? infrastructureAllocation = null,
        double? scienceAllocation = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "adjust national ministry budget");

        if (error != null)
        {
            return error;
        }

        if (country!.MinistryBudget == null)
        {
            country.MinistryBudget = new MinistryBudget();
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose adjusting ministry budget allocations. Current expenditure: {RepuTreasury.Format(country.MinistryBudget.TotalQuarterlyExpenditures)} / Qtr.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        var budget = country.MinistryBudget;
        var previousTotal = budget.TotalQuarterlyExpenditures;
        var previousHealth = budget.HealthcareAllocation;
        var previousEducation = budget.EducationAllocation;
        if (defenseAllocation.HasValue && defenseAllocation.Value >= 0)
        {
            country.MinistryBudget.DefenseAllocation = Math.Max(50_000_000.0, defenseAllocation.Value);
        }
        if (healthcareAllocation.HasValue && healthcareAllocation.Value >= 0)
        {
            country.MinistryBudget.HealthcareAllocation = Math.Max(50_000_000.0, healthcareAllocation.Value);
        }
        if (educationAllocation.HasValue && educationAllocation.Value >= 0)
        {
            country.MinistryBudget.EducationAllocation = Math.Max(50_000_000.0, educationAllocation.Value);
        }
        if (infrastructureAllocation.HasValue && infrastructureAllocation.Value >= 0)
        {
            country.MinistryBudget.InfrastructureAllocation = Math.Max(50_000_000.0, infrastructureAllocation.Value);
        }
        if (scienceAllocation.HasValue && scienceAllocation.Value >= 0)
        {
            country.MinistryBudget.ScienceAllocation = Math.Max(50_000_000.0, scienceAllocation.Value);
        }

        country.Accounts.AdjustPolicy(country, "Quarterly ministry allocations",
            .08 * (budget.TotalQuarterlyExpenditures - previousTotal),
            (budget.HealthcareAllocation - previousHealth) / 100_000_000_000d,
            (budget.EducationAllocation - previousEducation) / 100_000_000_000d);
        country.UpdateEconomicCycle(simTime);

        double estTaxRev = (country.GrossDomesticProduct * 0.15 * country.TaxPolicy.IncomeTaxRate) +
                           (country.GrossDomesticProduct * 0.10 * country.TaxPolicy.CorporateTaxRate) +
                           (Math.Max(0.0, country.TradeBalance) * country.TaxPolicy.ImportTariffRate);
        double estExp = country.MinistryBudget.TotalQuarterlyExpenditures + (country.Debt?.QuarterlyDebtService ?? 0.0);
        double netBal = estTaxRev - estExp;
        string balTag = netBal >= 0 ? $"+{RepuTreasury.Format(netBal)} Surplus" : $"-{RepuTreasury.Format(Math.Abs(netBal))} Deficit";

        string outcomeMessage = $"National ministry budget rebalanced. Quarterly expenditure: {RepuTreasury.Format(country.MinistryBudget.TotalQuarterlyExpenditures)}. Fiscal balance: {balTag}. Projected inflation: {country.InflationRate:0.1}%.";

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

    internal static PresidentialActionResult SaveAndExportSnapshot(
        SaveEnvelope<FullGameState>? envelope,
        Country country,
        RepublicTime simTime,
        ulong tick,
        string targetSavePath,
        string targetStatePath,
        string? requestId,
        string outcomeMessage)
    {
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

    public static PresidentialActionResult ApplyMilitaryBudgetAllocation(
        double armyFunding,
        double navyFunding,
        double airForceFunding,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "allocate military budget");

        if (error != null)
        {
            return error;
        }

        if (armyFunding < 10_000_000.0 || navyFunding < 10_000_000.0 || airForceFunding < 10_000_000.0)
        {
            var invalidBudget = CreateInvalidInputResult(
                targetStatePath,
                "Each military branch requires a minimum operational allocation of R 10,000,000.",
                requestId);
            TryWriteResultFile(targetStatePath, invalidBudget);
            return invalidBudget;
        }

        double totalProposed = armyFunding + navyFunding + airForceFunding;

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose allocating defense budget: Army {RepuTreasury.Format(armyFunding)}, Navy {RepuTreasury.Format(navyFunding)}, Air Force {RepuTreasury.Format(airForceFunding)} (Total: {RepuTreasury.Format(totalProposed)}).",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        country!.ArmedForces.AllocateBudget(armyFunding, navyFunding, airForceFunding);
        if (country.MinistryBudget != null)
        {
            country.MinistryBudget.DefenseAllocation = country.ArmedForces.TotalBudget;
        }
        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"Military budget reallocated across branches: Army {RepuTreasury.Format(armyFunding)}, Navy {RepuTreasury.Format(navyFunding)}, Air Force {RepuTreasury.Format(airForceFunding)}. Total Defense: {RepuTreasury.Format(country.ArmedForces.TotalBudget)} (Composite Readiness: {country.ArmedForces.CompositeReadiness:0.0}%).";

        return SaveAndExportSnapshot(envelope, country, simTime, tick, targetSavePath, targetStatePath, requestId, outcomeMessage);
    }

    public static PresidentialActionResult ApplyRecruitMilitaryBranch(
        string branchName,
        int recruitCount,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "recruit military personnel");

        if (error != null)
        {
            return error;
        }

        if (recruitCount <= 0)
        {
            var invalidInput = CreateInvalidInputResult(targetStatePath, "Recruit count must be greater than zero.", requestId);
            TryWriteResultFile(targetStatePath, invalidInput);
            return invalidInput;
        }

        const double costPerRecruit = 1500.0;
        double totalCost = recruitCount * costPerRecruit;

        if (country!.Treasury.Balance < totalCost)
        {
            var brokeResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InsufficientFunds",
                Message = $"Insufficient treasury reserves for military recruitment. Required: {RepuTreasury.Format(totalCost)}, Available: {country.Treasury.FormattedBalance}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, brokeResult);
            return brokeResult;
        }

        string branchNormalized = branchName?.Trim().ToLowerInvariant() ?? "army";
        string branchDisplay = "National Army";

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose recruiting {recruitCount:N0} personnel into {branchDisplay}. Enlistment & Training Cost: {RepuTreasury.Format(totalCost)}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        country.Treasury.TryWithdraw(totalCost);

        if (branchNormalized.Contains("navy"))
        {
            branchDisplay = country.ArmedForces.Navy.Name;
            country.ArmedForces.Navy.Recruit(recruitCount);
        }
        else if (branchNormalized.Contains("air"))
        {
            branchDisplay = country.ArmedForces.AirForce.Name;
            country.ArmedForces.AirForce.Recruit(recruitCount);
        }
        else
        {
            branchDisplay = country.ArmedForces.Army.Name;
            country.ArmedForces.Army.Recruit(recruitCount);
        }

        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"Recruited {recruitCount:N0} personnel into {branchDisplay}. Deducted {RepuTreasury.Format(totalCost)} from sovereign treasury. Standing Armed Forces: {country.ArmedForces.TotalPersonnel:N0} troops.";

        return SaveAndExportSnapshot(envelope, country, simTime, tick, targetSavePath, targetStatePath, requestId, outcomeMessage);
    }

    public static PresidentialActionResult ApplyProcureMilitaryBranch(
        string branchName,
        int unitCount,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "procure military hardware");

        if (error != null)
        {
            return error;
        }

        if (unitCount <= 0)
        {
            var invalidInput = CreateInvalidInputResult(targetStatePath, "Procurement unit count must be greater than zero.", requestId);
            TryWriteResultFile(targetStatePath, invalidInput);
            return invalidInput;
        }

        string branchNormalized = branchName?.Trim().ToLowerInvariant() ?? "army";
        double unitCost = branchNormalized.Contains("navy")
            ? 1_500_000.0
            : (branchNormalized.Contains("air") ? 2_000_000.0 : 250_000.0);

        double totalCost = unitCount * unitCost;

        if (country!.Treasury.Balance < totalCost)
        {
            var brokeResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InsufficientFunds",
                Message = $"Insufficient treasury reserves for hardware procurement. Required: {RepuTreasury.Format(totalCost)}, Available: {country.Treasury.FormattedBalance}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, brokeResult);
            return brokeResult;
        }

        string branchDisplay = branchNormalized.Contains("navy")
            ? country.ArmedForces.Navy.Name
            : (branchNormalized.Contains("air") ? country.ArmedForces.AirForce.Name : country.ArmedForces.Army.Name);

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose procuring {unitCount:N0} hardware units for {branchDisplay}. Cost: {RepuTreasury.Format(totalCost)}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        country.Treasury.TryWithdraw(totalCost);

        if (branchNormalized.Contains("navy"))
        {
            country.ArmedForces.Navy.Procure(unitCount);
        }
        else if (branchNormalized.Contains("air"))
        {
            country.ArmedForces.AirForce.Procure(unitCount);
        }
        else
        {
            country.ArmedForces.Army.Procure(unitCount);
        }

        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"Procured {unitCount:N0} military hardware units for {branchDisplay}. Deducted {RepuTreasury.Format(totalCost)} from sovereign treasury. Total Equipment: {country.ArmedForces.TotalEquipment:N0} units.";

        return SaveAndExportSnapshot(envelope, country, simTime, tick, targetSavePath, targetStatePath, requestId, outcomeMessage);
    }

    public static PresidentialActionResult ApplyBorderSecurityFunding(
        double quarterlyFunding,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "fund border security");

        if (error != null)
        {
            return error;
        }

        if (quarterlyFunding < 10_000_000.0)
        {
            var invalidBudget = CreateInvalidInputResult(
                targetStatePath,
                "Border security requires a minimum quarterly allocation of R 10,000,000.",
                requestId);
            TryWriteResultFile(targetStatePath, invalidBudget);
            return invalidBudget;
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose funding border security at {RepuTreasury.Format(quarterlyFunding)} / quarter.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        country!.BorderSecurity.FundBorderSecurity(quarterlyFunding);
        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"Border security funding set to {RepuTreasury.Format(quarterlyFunding)} / quarter. Interception rate: {country.BorderSecurity.ContrabandInterceptionRate:0.0}%, Infiltration detection chance: {country.BorderSecurity.InfiltrationDetectionChance:0.0}%.";

        return SaveAndExportSnapshot(envelope, country, simTime, tick, targetSavePath, targetStatePath, requestId, outcomeMessage);
    }

    public static PresidentialActionResult ApplyPoliceForceExpansion(
        int additionalOfficers,
        double additionalFunding = 0.0,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "expand police force");

        if (error != null)
        {
            return error;
        }

        if (additionalOfficers <= 0 && additionalFunding <= 0.0)
        {
            var invalidInput = CreateInvalidInputResult(targetStatePath, "Police expansion requires adding officers or increasing funding.", requestId);
            TryWriteResultFile(targetStatePath, invalidInput);
            return invalidInput;
        }

        const double costPerOfficer = 2000.0;
        double initialCost = (additionalOfficers * costPerOfficer);

        if (country!.Treasury.Balance < initialCost)
        {
            var brokeResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "InsufficientFunds",
                Message = $"Insufficient treasury reserves for police academy training. Required: {RepuTreasury.Format(initialCost)}, Available: {country.Treasury.FormattedBalance}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, brokeResult);
            return brokeResult;
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose deploying {additionalOfficers:N0} new police officers. Academy & equipment cost: {RepuTreasury.Format(initialCost)}. Additional quarterly funding: {RepuTreasury.Format(additionalFunding)}.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        if (initialCost > 0.0)
        {
            country.Treasury.TryWithdraw(initialCost);
        }

        country.PoliceForce.ExpandForce(additionalOfficers, additionalFunding);
        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"Police force expanded by {additionalOfficers:N0} sworn officers. Total force: {country.PoliceForce.OfficerCount:N0} officers (Crime Rate Index: {country.PoliceForce.CrimeRateIndex:0.0}, Public Order: {country.PoliceForce.PublicOrderScore:0.0}%).";

        return SaveAndExportSnapshot(envelope, country, simTime, tick, targetSavePath, targetStatePath, requestId, outcomeMessage);
    }

    public static PresidentialActionResult ApplyCommissionInvestigativeBureau(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "commission state investigative bureau");

        if (error != null)
        {
            return error;
        }

        var outcome = PresidentialWorkspaceHandler.InitiateInvestigativeBureauProject(country!, simTime, confirmed);
        if (outcome.Result != ExecutiveActionResult.Success)
        {
            var failResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = outcome.Result.ToString(),
                Message = outcome.Message,
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
        }

        country!.Accounts.Book(country, outcome.Project!.Name + " funded", -outcome.Project.Cost, 0);
        country.UpdateEconomicCycle(simTime);

        return SaveAndExportSnapshot(envelope, country, simTime, tick, targetSavePath, targetStatePath, requestId,
            $"Bureau funded. Paid R {outcome.Project.Cost:N0}. Treasury R {country.Treasury.Balance:N0}.");
    }

    public static PresidentialActionResult ApplyMilitaryAiFunding(
        double funding,
        int? targetTier = null,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "fund military AI");

        if (error != null)
        {
            return error;
        }

        if (funding < 5_000_000.0)
        {
            var invalidBudget = CreateInvalidInputResult(
                targetStatePath,
                "Military AI computing cluster requires a minimum quarterly allocation of R 5,000,000.",
                requestId);
            TryWriteResultFile(targetStatePath, invalidBudget);
            return invalidBudget;
        }

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose allocating {RepuTreasury.Format(funding)} / quarter to {country!.MilitaryAi.AiSystemName}.",
                CountryName = country!.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        country!.MilitaryAi.SetFunding(funding);
        if (targetTier.HasValue)
        {
            country.MilitaryAi.UpgradeAnalysisTier(targetTier.Value);
        }
        country.UpdateEconomicCycle(simTime);

        string outcomeMessage = $"Military AI computing funded at {RepuTreasury.Format(funding)} / quarter. System: {country.MilitaryAi.AiSystemName} (Tier {country.MilitaryAi.AnalysisLevel}), Tactical Threat Bonus: +{country.MilitaryAi.ThreatDetectionBonus:0.0}%.";

        return SaveAndExportSnapshot(envelope, country, simTime, tick, targetSavePath, targetStatePath, requestId, outcomeMessage);
    }

    /// <summary>
    /// Processes sovereign borrowing or debt repayment for domestic or external loans.
    /// External loans boost foreign reserves and available funds, adding external debt service.
    /// Domestic loans inject funds into the national treasury, adding domestic debt service.
    /// When foreign reserves reach 50 billion REPU, unlocks national currency management and Forex participation.
    /// </summary>
    public static PresidentialActionResult ApplyLoanDecision(
        string loanType,
        double amount,
        bool isRepayment = false,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DebtDecisionService.ApplyLoanDecision(loanType, amount, isRepayment, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes an authoritative executive decision to enact a strategic revenue-driving program,
    /// committing upfront capital to expand recurring non-debt sovereign receipts.
    /// </summary>
    public static PresidentialActionResult ApplyRevenueActivityDecision(
        string activityId,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DebtDecisionService.ApplyRevenueActivityDecision(activityId, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes an authoritative executive decision to set the sovereign debt repayment strategy
    /// (Standard Amortization, Accelerated Debt Paydown, Surplus-Linked Paydown).
    /// </summary>
    public static PresidentialActionResult ApplyRepaymentPlanDecision(
        string planName,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DebtDecisionService.ApplyRepaymentPlanDecision(planName, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes the loan package recommended by the Minister of Finance.
    /// </summary>
    public static PresidentialActionResult ApplyRecommendedLoanDecision(
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DebtDecisionService.ApplyRecommendedLoanDecision(confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Completes the active ministerial appointment hearing and confirmation process.
    /// </summary>
    public static PresidentialActionResult ApplyCompleteAppointmentDecision(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        DomesticDecisionService.ApplyCompleteAppointmentDecision(stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes a Central Bank policy action: interest rate hike/cut or foreign reserve injection/sterilization.
    /// Modulates macroeconomic inflation pressure, investor confidence, and stock market sentiment.
    /// </summary>
    public static PresidentialActionResult ApplyCentralBankDecision(
        string operation,
        double value = 0.50,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        MonetaryPolicyService.ApplyCentralBankDecision(operation, value, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Executes national currency management and Forex participation policies once foreign reserves reach 50 billion REPU.
    /// </summary>
    public static PresidentialActionResult ApplyForexDecision(
        string currencyRegime,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        MonetaryPolicyService.ApplyForexDecision(currencyRegime, confirmed, stateFilePath, saveFilePath, requestId);

    /// <summary>
    /// Evaluates a presidential decision to Accept or Decline an inbound commercial proposal from an influential global business or industrialist.
    /// Accepting authorizes commercial entry, depositing capital investment, creating skilled jobs, boosting quarterly tax revenue,
    /// lifting equity markets, and increasing export volumes.
    /// </summary>
    public static PresidentialActionResult ApplyGlobalBusinessDecision(
        string businessId,
        string decision,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply global business decision");

        if (error != null)
        {
            return error;
        }

        if (string.IsNullOrWhiteSpace(businessId))
        {
            var noIdResult = CreateInvalidInputResult(targetStatePath, "Global business decision requires a valid business proposal ID.", requestId);
            TryWriteResultFile(targetStatePath, noIdResult);
            return noIdResult;
        }

        var globalBizService = new GlobalBusinessService();
        globalBizService.UpdateBusinessApproaches(country!, simTime);

        var proposal = country!.GlobalBusinesses.FirstOrDefault(b => string.Equals(b.Id, businessId.Trim(), StringComparison.OrdinalIgnoreCase));
        if (proposal == null)
        {
            var missingResult = CreateInvalidInputResult(targetStatePath, $"Global business proposal '{businessId}' not found.", requestId);
            TryWriteResultFile(targetStatePath, missingResult);
            return missingResult;
        }

        if (!confirmed)
        {
            string op = decision.Trim().ToLowerInvariant() == "accept" ? "Authorize" : "Decline";
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose to {op} global business proposal from {proposal.BusinessName} ({proposal.Industry}).",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        bool isAccept = decision.Trim().ToLowerInvariant() == "accept";
        bool success;
        string outcomeMessage;

        if (isAccept)
        {
            success = globalBizService.AcceptProposal(country, proposal.Id, simTime, out outcomeMessage);
        }
        else
        {
            success = globalBizService.DeclineProposal(country, proposal.Id, simTime, out outcomeMessage);
        }

        if (!success)
        {
            var failResult = CreateInvalidInputResult(targetStatePath, outcomeMessage, requestId);
            TryWriteResultFile(targetStatePath, failResult);
            return failResult;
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

    /// <summary>
    /// Applies a presidential decree adjusting sovereign import tariffs, influencing trade balances,
    /// domestic inflation, tariff revenues, and business confidence.
    /// </summary>
    public static PresidentialActionResult ApplyTradeTariffDecision(
        double tariffRate,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null)
    {
        var targetStatePath = stateFilePath ?? ResolveDefaultStateFilePath();
        var (envelope, country, simTime, tick, targetSavePath, error) = ResolveAuthoritativeCountry(
            targetStatePath, saveFilePath, requestId, "apply trade tariff decision");

        if (error != null)
        {
            return error;
        }

        if (country!.TaxPolicy == null)
        {
            country.TaxPolicy = new TaxPolicy();
        }

        double normalizedRate = tariffRate > 1.0 ? tariffRate / 100.0 : tariffRate;
        double clampedRate = Math.Clamp(Math.Round(normalizedRate, 3), 0.01, 0.40);

        if (!confirmed)
        {
            var quoteResult = new PresidentialActionResult
            {
                RequestId = requestId ?? string.Empty,
                Success = false,
                Result = "AwaitingConfirmation",
                Message = $"Propose adjusting import tariff rate to {clampedRate * 100.0:0.1}%.",
                CountryName = country.Name,
                IncomeTaxRate = country.TaxPolicy.IncomeTaxRate,
                ApprovalRating = country.HappinessRating,
                StabilityRating = country.BaselineStability,
                TreasuryBalance = country.Treasury.Balance
            };
            TryWriteResultFile(targetStatePath, quoteResult);
            return quoteResult;
        }

        double oldTariff = country.TaxPolicy.ImportTariffRate;
        country.ApplyTradeTariff(clampedRate, simTime);

        string outcomeMessage = $"Decreed import tariff adjustment from {oldTariff * 100.0:0.1}% to {clampedRate * 100.0:0.1}%. Net trade balance recalculated to {RepuTreasury.Format(country.NetTradeBalance)}/Qtr. Inflation adjusted to {country.InflationRate:0.1}%.";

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

    /// <summary>
    /// Executes a Central Bank foreign exchange market intervention to defend or competitively position
    /// the sovereign national currency against foreign reserves.
    /// </summary>
    public static PresidentialActionResult ApplyForexInterventionDecision(
        string interventionType,
        double amount = 10_000_000.0,
        bool confirmed = true,
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestId = null) =>
        MonetaryPolicyService.ApplyForexInterventionDecision(interventionType, amount, confirmed, stateFilePath, saveFilePath, requestId);

    public static PresidentialActionResult? ProcessPendingDecisionRequest(
        string? stateFilePath = null,
        string? saveFilePath = null,
        string? requestFilePath = null) =>
        PresidentialRequestRouter.ProcessPendingDecisionRequest(stateFilePath, saveFilePath, requestFilePath);

    internal static PresidentialActionResult CreateInvalidInputResult(string targetStatePath, string message, string? requestId = null)
    {
        double currentRate = 0.0;
        double currentApproval = 0.0;
        double currentStability = 0.0;

        try
        {
            var snapshot = LoadState(targetStatePath);
            if (snapshot != null)
            {
                currentRate = snapshot.IncomeTaxRate;
                currentApproval = snapshot.ApprovalRating;
                currentStability = snapshot.StabilityRating;
            }
        }
        catch { /* best effort */ }

        return new PresidentialActionResult
        {
            RequestId = requestId ?? string.Empty,
            Success = false,
            Result = "InvalidInput",
            Message = message,
            IncomeTaxRate = currentRate,
            PreviousIncomeTaxRate = currentRate,
            ApprovalRating = currentApproval,
            PreviousApprovalRating = currentApproval,
            StabilityRating = currentStability,
            PreviousStabilityRating = currentStability
        };
    }

    /// <summary>
    /// Creates a file system watcher on the directory of the state file to automatically detect
    /// and process incoming presidential decision requests from the Godot client in real time.
    /// </summary>
    public static IDisposable CreateRequestWatcher(
        string? stateFilePath = null,
        string? saveFilePath = null,
        Action<PresidentialActionResult>? onDecisionProcessed = null)
    {
        var targetState = stateFilePath ?? ResolveDefaultStateFilePath();
        var dir = Path.GetDirectoryName(targetState);
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
        {
            dir = Path.GetDirectoryName(ResolveDefaultStateFilePath());
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
            {
                return new EmptyDisposable();
            }
        }

        var watcher = new FileSystemWatcher(dir)
        {
            Filter = DefaultRequestFileName,
            NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.CreationTime,
            EnableRaisingEvents = true
        };

        var syncLock = new object();

        void HandleRequest()
        {
            lock (syncLock)
            {
                System.Threading.Thread.Sleep(80);
                var result = ProcessPendingDecisionRequest(targetState, saveFilePath);
                if (result != null)
                {
                    onDecisionProcessed?.Invoke(result);
                }
            }
        }

        watcher.Created += (_, _) => HandleRequest();
        watcher.Changed += (_, _) => HandleRequest();

        // Periodic polling fallback (1s) to ensure requests are never dropped across platforms/filesystems
        var timer = new System.Threading.Timer(_ =>
        {
            var reqPath = ResolveDefaultRequestFilePath(targetState);
            if (File.Exists(reqPath))
            {
                HandleRequest();
            }
        }, null, 1000, 1000);

        // Process any request file already pending on startup
        HandleRequest();

        return new CompositeWatcher(watcher, timer);
    }

    private sealed class EmptyDisposable : IDisposable
    {
        public void Dispose() { }
    }

    private sealed class CompositeWatcher : IDisposable
    {
        private readonly FileSystemWatcher _watcher;
        private readonly System.Threading.Timer _timer;
        private bool _disposed;

        public CompositeWatcher(FileSystemWatcher watcher, System.Threading.Timer timer)
        {
            _watcher = watcher;
            _timer = timer;
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                _disposed = true;
                _watcher.EnableRaisingEvents = false;
                _watcher.Dispose();
                _timer.Dispose();
            }
        }
    }
}

/// <summary>
/// Result contract representing the outcome of an interactive presidential decision submitted from Godot or CLI.
/// </summary>
public sealed record PresidentialActionResult
{
    [JsonPropertyName("request_id")]
    public string RequestId { get; init; } = string.Empty;

    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("result")]
    public string Result { get; init; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("income_tax_rate")]
    public double IncomeTaxRate { get; init; }

    [JsonPropertyName("previous_income_tax_rate")]
    public double PreviousIncomeTaxRate { get; init; }

    [JsonPropertyName("approval_rating")]
    public double ApprovalRating { get; init; }

    [JsonPropertyName("previous_approval_rating")]
    public double PreviousApprovalRating { get; init; }

    [JsonPropertyName("stability_rating")]
    public double StabilityRating { get; init; }

    [JsonPropertyName("previous_stability_rating")]
    public double PreviousStabilityRating { get; init; }

    [JsonPropertyName("country_name")]
    public string CountryName { get; init; } = string.Empty;

    [JsonPropertyName("flag_data")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public NationalFlag? FlagData { get; init; }

    [JsonPropertyName("active_project")]
    public string ActiveProject { get; init; } = string.Empty;

    [JsonPropertyName("treasury_balance")]
    public double TreasuryBalance { get; init; }

    [JsonPropertyName("ruling_party")]
    public string RulingParty { get; init; } = string.Empty;

    [JsonPropertyName("opposition_party")]
    public string OppositionParty { get; init; } = string.Empty;

    [JsonPropertyName("election_result")]
    public string ElectionResult { get; init; } = string.Empty;

    [JsonPropertyName("is_reelected")]
    public bool IsReelected { get; init; }

    [JsonPropertyName("cabinet_summary")]
    public string CabinetSummary { get; init; } = string.Empty;

    [JsonPropertyName("appointed_minister")]
    public string AppointedMinister { get; init; } = string.Empty;

    [JsonPropertyName("portfolio")]
    public string Portfolio { get; init; } = string.Empty;

    [JsonPropertyName("civil_service_quality")]
    public double CivilServiceQuality { get; init; }

    [JsonPropertyName("player_gender")]
    public string PlayerGender { get; init; } = string.Empty;

    [JsonPropertyName("player_title")]
    public string PlayerTitle { get; init; } = string.Empty;

    [JsonPropertyName("player_avatar")]
    public string PlayerAvatar { get; init; } = string.Empty;

    [JsonPropertyName("legislature_seats_ruling")]
    public int LegislatureSeatsRuling { get; init; }

    [JsonPropertyName("legislature_seats_opposition")]
    public int LegislatureSeatsOpposition { get; init; }

    [JsonPropertyName("legislature_seats_independent")]
    public int LegislatureSeatsIndependent { get; init; }

    [JsonPropertyName("legislature_chamber_status")]
    public string LegislatureChamberStatus { get; init; } = string.Empty;

    [JsonPropertyName("legislature_has_majority")]
    public bool LegislatureHasMajority { get; init; }

    [JsonPropertyName("corruption_control")]
    public double CorruptionControl { get; init; }

    [JsonPropertyName("corruption_index")]
    public double CorruptionIndex { get; init; }

    [JsonPropertyName("previous_corruption_index")]
    public double PreviousCorruptionIndex { get; init; }

    [JsonPropertyName("onboarding_step")]
    public string OnboardingStep { get; init; } = string.Empty;

    [JsonPropertyName("verification_token")]
    public string VerificationToken { get; init; } = string.Empty;

    [JsonPropertyName("is_registered")]
    public bool IsRegistered { get; init; }

    [JsonPropertyName("is_email_verified")]
    public bool IsEmailVerified { get; init; }

    [JsonPropertyName("player_display_name")]
    public string PlayerDisplayName { get; init; } = string.Empty;

    [JsonPropertyName("verification_email_subject")]
    public string VerificationEmailSubject { get; init; } = string.Empty;

    [JsonPropertyName("verification_email_body")]
    public string VerificationEmailBody { get; init; } = string.Empty;

    [JsonPropertyName("verification_email_sender")]
    public string VerificationEmailSender { get; init; } = string.Empty;

    [JsonPropertyName("verification_email_recipient")]
    public string VerificationEmailRecipient { get; init; } = string.Empty;

    [JsonPropertyName("verification_button_text")]
    public string VerificationButtonText { get; init; } = "Verify Email";

    [JsonPropertyName("capital_city")]
    public string CapitalCity { get; init; } = string.Empty;

    [JsonPropertyName("population")]
    public long Population { get; init; }

    [JsonPropertyName("primary_resource")]
    public string PrimaryResource { get; init; } = string.Empty;

    [JsonPropertyName("constitution_name")]
    public string ConstitutionName { get; init; } = string.Empty;

    [JsonPropertyName("selected_leadership_archetypes")]
    public IReadOnlyList<string> SelectedLeadershipArchetypes { get; init; } = Array.Empty<string>();

    [JsonPropertyName("leadership_doctrine_title")]
    public string LeadershipDoctrineTitle { get; init; } = string.Empty;

    [JsonPropertyName("selected_development_plans")]
    public IReadOnlyList<string> SelectedDevelopmentPlans { get; init; } = Array.Empty<string>();

    [JsonPropertyName("selected_development_plan_names")]
    public IReadOnlyList<string> SelectedDevelopmentPlanNames { get; init; } = Array.Empty<string>();

    [JsonPropertyName("starting_objectives")]
    public IReadOnlyList<NationalObjective> StartingObjectives { get; init; } = Array.Empty<NationalObjective>();

    [JsonPropertyName("strategic_opportunities")]
    public IReadOnlyList<StrategicOpportunity> StrategicOpportunities { get; init; } = Array.Empty<StrategicOpportunity>();

    [JsonPropertyName("general_adviser")]
    public GeneralAdviser? GeneralAdviser { get; init; }

    [JsonPropertyName("press_secretary")]
    public PresidentialPressSecretary? PressSecretary { get; init; }

    [JsonPropertyName("special_advisers")]
    public IReadOnlyList<SpecialAdviserSlot> SpecialAdvisers { get; init; } = Array.Empty<SpecialAdviserSlot>();

    [JsonPropertyName("sovereign_gems")]
    public int SovereignGems { get; init; }

    [JsonPropertyName("campaign_time_remaining_seconds")]
    public decimal CampaignTimeRemainingSeconds { get; init; } = 1800m;

    [JsonPropertyName("campaign_purse")]
    public decimal CampaignPurse { get; init; } = 5_000_000m;

    [JsonPropertyName("campaign_purse_formatted")]
    public string CampaignPurseFormatted { get; init; } = "R 5,000,000 REPU";

    [JsonPropertyName("campaign_polling")]
    public decimal CampaignPolling { get; init; } = 35.0m;

    [JsonPropertyName("campaign_accountant_general")]
    public CampaignAccountantGeneral? AccountantGeneral { get; init; }

    [JsonPropertyName("available_campaign_decisions")]
    public IReadOnlyList<CampaignDecision> AvailableCampaignDecisions { get; init; } = Array.Empty<CampaignDecision>();

    [JsonPropertyName("completed_campaign_decisions")]
    public IReadOnlyList<CampaignDecision> CompletedCampaignDecisions { get; init; } = Array.Empty<CampaignDecision>();

    [JsonPropertyName("election_resolved")]
    public bool ElectionResolved { get; init; }

    [JsonPropertyName("election_won")]
    public bool ElectionWon { get; init; }

    [JsonPropertyName("election_tally")]
    public decimal ElectionTally { get; init; }

    [JsonPropertyName("election_summary")]
    public string ElectionSummary { get; init; } = string.Empty;

    [JsonPropertyName("campaign_ai_opponents")]
    public IReadOnlyList<AiCampaignOpponent> AiOpponents { get; init; } = Array.Empty<AiCampaignOpponent>();

    [JsonPropertyName("campaign_interest_groups")]
    public IReadOnlyList<CampaignInterestGroup> InterestGroups { get; init; } = Array.Empty<CampaignInterestGroup>();

    [JsonPropertyName("campaign_news")]
    public IReadOnlyList<CampaignNewsItem> CampaignNews { get; init; } = Array.Empty<CampaignNewsItem>();

    [JsonPropertyName("campaign_undecided_polling")]
    public decimal CampaignUndecidedPolling { get; init; } = 10.0m;

    [JsonPropertyName("election_breakdown")]
    public IReadOnlyDictionary<string, decimal> ElectionBreakdown { get; init; } = new Dictionary<string, decimal>();
}
