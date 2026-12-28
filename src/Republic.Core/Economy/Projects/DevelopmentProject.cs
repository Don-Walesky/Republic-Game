namespace Republic.Core.Economy.Projects;

using System.Text.Json.Serialization;
using Republic.Core.Time;
using Republic.Core.World.Models;

/// <summary>
/// Abstract foundation for sovereign capital development projects.
/// Encapsulates project identity, sovereign ownership, economic cost, timing boundaries,
/// state lifecycle (active / completed), deterministic completion, and isolated effect application.
/// </summary>
[JsonDerivedType(typeof(InfrastructureProject), typeDiscriminator: nameof(InfrastructureProject))]
[JsonPolymorphic(TypeDiscriminatorPropertyName = "$type")]
[JsonDerivedType(typeof(NationalInvestigativeBureauProject), typeDiscriminator: nameof(NationalInvestigativeBureauProject))]
[JsonDerivedType(typeof(NationalRoadProject), typeDiscriminator: nameof(NationalRoadProject))]
[JsonDerivedType(typeof(NationalUniversityProject), typeDiscriminator: nameof(NationalUniversityProject))]
[JsonDerivedType(typeof(NationalPowerPlantProject), typeDiscriminator: nameof(NationalPowerPlantProject))]
[JsonDerivedType(typeof(NationalRefineryProject), typeDiscriminator: nameof(NationalRefineryProject))]
[JsonDerivedType(typeof(NationalMineProject), typeDiscriminator: nameof(NationalMineProject))]
[JsonDerivedType(typeof(NationalHighSpeedRailProject), typeDiscriminator: nameof(NationalHighSpeedRailProject))]
[JsonDerivedType(typeof(NationalDeepwaterPortProject), typeDiscriminator: nameof(NationalDeepwaterPortProject))]
[JsonDerivedType(typeof(NationalRenewableEnergyProject), typeDiscriminator: nameof(NationalRenewableEnergyProject))]
[JsonDerivedType(typeof(NationalHospitalProject), typeDiscriminator: nameof(NationalHospitalProject))]
[JsonDerivedType(typeof(NationalEconomicZoneProject), typeDiscriminator: nameof(NationalEconomicZoneProject))]
[JsonDerivedType(typeof(NationalSupercomputerProject), typeDiscriminator: nameof(NationalSupercomputerProject))]
[JsonDerivedType(typeof(NationalIrrigationDamProject), typeDiscriminator: nameof(NationalIrrigationDamProject))]
[JsonDerivedType(typeof(Republic.Core.Economy.PrivateSector.Models.PrivateInvestmentProject), typeDiscriminator: nameof(Republic.Core.Economy.PrivateSector.Models.PrivateInvestmentProject))]
public abstract class DevelopmentProject : IDevelopmentProject
{
    /// <summary>
    /// Gets or sets the unique identifier of the development project.
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    /// <summary>
    /// Gets or sets the unique identifier of the sovereign country that owns and funded this project.
    /// Every development project must belong to exactly one valid sovereign nation.
    /// Enforces strict country isolation.
    /// </summary>
    public string CountryId { get; set; } = string.Empty;

    /// <summary>
    /// Gets the categorical development project type.
    /// </summary>
    public abstract DevelopmentProjectType ProjectType { get; }

    /// <summary>
    /// Gets the human-readable display name of the development project.
    /// </summary>
    public abstract string Name { get; }

    /// <summary>
    /// Gets or sets the liquid REPU cost withdrawn upon initiation.
    /// </summary>
    public double Cost { get; set; }
    public long? StartedPlayingSecond { get; set; }

    /// <summary>
    /// Gets or sets the authoritative Republic simulation timestamp / boundary at which construction started.
    /// </summary>
    public RepublicTime StartedBoundary { get; set; }

    /// <summary>
    /// Gets or sets the authoritative Republic simulation timestamp / boundary at which construction finishes.
    /// </summary>
    public RepublicTime FinishBoundary { get; set; }

    /// <summary>
    /// Alias for <see cref="StartedBoundary"/>.
    /// </summary>
    [JsonIgnore]
    public RepublicTime StartedTime => StartedBoundary;

    /// <summary>
    /// Alias for <see cref="FinishBoundary"/>.
    /// </summary>
    [JsonIgnore]
    public RepublicTime FinishTime => FinishBoundary;

    /// <summary>
    /// Gets or sets a value indicating whether construction of the project has completed.
    /// </summary>
    public bool Completed { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether construction of the project has completed.
    /// Synchronized with <see cref="Completed"/>.
    /// </summary>
    [JsonIgnore]
    public bool IsCompleted
    {
        get => Completed;
        set => Completed = value;
    }

    /// <summary>
    /// Gets a value indicating whether the project is currently in progress and active.
    /// </summary>
    [JsonIgnore]
    public bool IsActive => !Completed && !Abandoned;
    public bool Abandoned { get; set; }
    public long ContractorDelay { get; set; }
    public long? ServiceDue { get; set; }
    public bool MaintenancePlan { get; set; }
    public int Condition { get; set; } = 100;
    public int? District { get; set; }
    // Public catalogue prototypes contain value fields and immutable strings only.
    internal DevelopmentProject NewContract(Country country, RepublicTime start, TimeSpan duration)
    {
        var copy = (DevelopmentProject)MemberwiseClone();
        copy.Id = Guid.NewGuid().ToString("N");
        copy.CountryId = country.Id;
        copy.StartedPlayingSecond = country.History.Career.PlayedSeconds;
        copy.StartedBoundary = start;
        copy.FinishBoundary = start.Add(duration);
        return copy;
    }

    public bool SiteConfirmed { get; set; }
    public long EscrowYear { get; set; } = -1;
    public double CurrentCommitment { get; set; }
    public double? ContractPrice { get; set; }
    public double Released { get; set; }
    public double Claim { get; set; }
    public long? DisputedAt { get; set; }
    public bool DirectAward { get; set; }
    public bool FraudRisk { get; set; }
    public bool FraudFound { get; set; }
    public bool Reviewed { get; set; }
    public bool Audited { get; set; }
    public bool Prosecuted { get; set; }
    public bool ReadyForDelivery => !ContractPrice.HasValue || Released >= ContractPrice.Value;
    public string? Contractor { get; set; }
    public bool ContractorReplaced { get; set; }
    public bool SiteCleared { get; set; }
    public bool ServiceComplaint { get; set; }

    /// <summary>
    /// Calculates the deterministic construction progress as a ratio from 0.0 (not started) to 1.0 (completed)
    /// based on the supplied simulation time.
    /// Does not mutate the project and does not trigger completion.
    /// </summary>
    public virtual double GetProgress(RepublicTime currentTime)
    {
        if (Completed)
        {
            return 1.0;
        }

        if (currentTime <= StartedBoundary)
        {
            return 0.0;
        }

        if (currentTime >= FinishBoundary)
        {
            return 1.0;
        }

        var totalDuration = (FinishBoundary - StartedBoundary).TotalSeconds;
        if (totalDuration <= 0.0)
        {
            return 1.0;
        }

        var elapsedDuration = (currentTime - StartedBoundary).TotalSeconds;
        return Math.Clamp(elapsedDuration / totalDuration, 0.0, 1.0);
    }

    /// <summary>
    /// Calculates the deterministic construction progress as a ratio from 0.0 to 1.0 relative to the authoritative clock.
    /// </summary>
    public double GetProgress(IRepublicClock clock)
    {
        ArgumentNullException.ThrowIfNull(clock);
        return GetProgress(clock.CurrentTime);
    }

    /// <summary>
    /// Determines whether the project can be completed at the specified simulation time.
    /// Requires a valid non-empty CountryId and that the finish boundary has been reached.
    /// </summary>
    public virtual bool CanComplete(RepublicTime currentTime) =>
        IsActive && ReadyForDelivery && !string.IsNullOrWhiteSpace(CountryId) && currentTime >= FinishBoundary;

    /// <summary>
    /// Completes the development project for the owning sovereign country.
    /// Idempotent: applies the completion effect exactly once; subsequent invocations return false.
    /// Enforces strict country isolation: refuses completion if passed a country other than the owner,
    /// or if CountryId is missing or invalid.
    /// </summary>
    public bool Complete(Country country, RepublicTime? currentTime = null)
    {
        ArgumentNullException.ThrowIfNull(country);

        // Project must have a valid non-empty CountryId belonging strictly to this country
        if (string.IsNullOrWhiteSpace(CountryId) ||
            string.IsNullOrWhiteSpace(country.Id) ||
            !string.Equals(CountryId, country.Id, StringComparison.Ordinal))
        {
            return false;
        }

        // Idempotency: cannot apply completion twice
        if (!IsActive || !ReadyForDelivery)
        {
            return false;
        }

        // Simulation clock check: must have reached finish boundary if a time is specified
        if (currentTime.HasValue && currentTime.Value < FinishBoundary)
        {
            return false;
        }

        Completed = true;
        ApplyCompletionEffect(country);
        country.Accounts.Deliver(country, this);
        country.RecalculateStateCapacity();
        return true;
    }

    /// <summary>
    /// Applies the project's unique national effect upon completion.
    /// </summary>
    protected abstract void ApplyCompletionEffect(Country country);
}
