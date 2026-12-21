namespace Republic.Core.World;

/// <summary>
/// Serializable snapshot of the current world shell.
/// </summary>
public sealed class WorldState
{
    public Models.EconomicIndicator? Economy { get; set; }
    public Models.Demographics? Population { get; set; }
    public List<Models.Faction>? Factions { get; set; }
    public List<Decisions.Models.DecisionContext> PendingDecisions { get; set; } = [];
    public List<Crises.Models.CrisisRecord> Crises { get; set; } = [];
    public List<Intelligence.Models.SpyNetwork> RivalNetworks { get; set; } = [];
    public Dictionary<string, ulong> LastRivalTurn { get; set; } = [];
    public Dictionary<string, ulong> LastRivalTarget { get; set; } = [];
    public ulong LastCrisisTick { get; set; }

    /// <summary>
    /// Gets or sets the world identifier.
    /// </summary>
    public Guid WorldId { get; set; }

    /// <summary>
    /// Gets or sets the world name.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the UTC creation time.
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Gets or sets the current tick recorded by the world shell.
    /// </summary>
    public ulong CurrentTick { get; set; }

    /// <summary>
    /// Gets or sets the registered entity list.
    /// </summary>
    public List<WorldEntity> Entities { get; set; } = new();

    /// <summary>Public international dispatches in host sequence order.</summary>
    public List<Republic.Core.Networking.WorldBulletin> Bulletins { get; set; } = new();

    /// <summary>
    /// Gets or sets the sovereign countries registered in the world.
    /// </summary>
    public List<Republic.Core.World.Models.Country> Countries { get; set; } = new();

    /// <summary>
    /// Gets or sets the registered diplomatic messages exchanged between countries.
    /// </summary>
    public List<DiplomaticMessage> Messages { get; set; } = new();

    /// <summary>
    /// Gets or sets the registered trade proposals in the world.
    /// </summary>
    public List<TradeProposal> TradeProposals { get; set; } = new();
}
