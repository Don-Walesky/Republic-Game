namespace Republic.Core.AI.Services;

using Republic.Core.AI.Models;
using Republic.Core.Crises.Services;
using Republic.Core.Diagnostics;
using Republic.Core.Diplomacy.Models;
using Republic.Core.Diplomacy.Services;
using Republic.Core.Events;
using Republic.Core.Time;
using Republic.Core.Intelligence.Services;
using Republic.Core.World;

/// <summary>
/// Service implementation evaluating rival AI sovereign decisions per frame tick.
/// </summary>
public sealed class RivalAIService : IRivalAIService
{
    private readonly List<RivalAIBot> _bots = new();
    private readonly IWorldManager _worldManager;
    private readonly IDiplomacyService _diplomacyService;
    private readonly IInterPlayerWarfareService _warfareService;
    private readonly IIntelligenceService _intelligenceService;
    private readonly IRepublicClock? _clock;
    private readonly ILogger? _logger;
    private readonly object _lock = new();

    public RivalAIService(
        IWorldManager worldManager,
        IDiplomacyService diplomacyService,
        IInterPlayerWarfareService warfareService,
        IIntelligenceService intelligenceService,
        IEventBus eventBus,
        ILogger? logger = null, IRepublicClock? clock = null)
    {
        _worldManager = worldManager ?? throw new ArgumentNullException(nameof(worldManager));
        _diplomacyService = diplomacyService ?? throw new ArgumentNullException(nameof(diplomacyService));
        _warfareService = warfareService ?? throw new ArgumentNullException(nameof(warfareService));
        _intelligenceService = intelligenceService ?? throw new ArgumentNullException(nameof(intelligenceService));
        ArgumentNullException.ThrowIfNull(eventBus);
        _clock = clock;
        _logger = logger;
    }

    public void RegisterRivalBot(RivalAIBot bot)
    {
        ArgumentNullException.ThrowIfNull(bot);
        lock (_lock)
        {
            if (!_bots.Any(b => b.CountryId == bot.CountryId))
            {
                _bots.Add(bot);
            }
        }
    }

    public IReadOnlyList<RivalAIBot> GetRivalBots()
    {
        lock (_lock)
        {
            return _bots.ToList().AsReadOnly();
        }
    }

    public async Task<int> ProcessAITickAsync(ulong currentTick, CancellationToken cancellationToken = default)
    {
        // Run AI evaluation cycle every 100 ticks
        if (currentTick == 0 || currentTick % 100 != 0)
        {
            return 0;
        }

        List<RivalAIBot> bots;
        lock (_lock)
        {
            bots = _bots.ToList();
        }

        var world = _worldManager.Current;
        var countries = _worldManager.Countries.GetAllCountries();
        var actions = 0;
        foreach (var bot in bots.OrderBy(b => b.CountryId, StringComparer.Ordinal))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var id = bot.CountryId;
            if (string.IsNullOrWhiteSpace(id)) continue;
            var home = _worldManager.Countries.GetCountry(id);
            var aggressive = bot.Behavior == RivalAIBehavior.Aggressive || bot.AggressionIndex >= .7;
            var diplomatic = !aggressive && (bot.Behavior == RivalAIBehavior.Diplomatic || bot.CooperationIndex >= .6);
            string? target;
            lock (world)
            {
                if (world.LastRivalTurn.GetValueOrDefault(id) >= currentTick) continue;
                world.LastRivalTurn[id] = currentTick;

                if (!aggressive && !diplomatic && bot.Behavior == RivalAIBehavior.Economic)
                {
                    if (home == null || _clock == null) continue;
                    if (home.ActiveRoadProject != null)
                    {
                        if (home.CompleteRoadProject(_clock.CurrentTime)) actions++;
                    }
                    else if (home.RoadProject == null && home.StartRoadProject(_clock) is { } project)
                    {
                        home.Accounts.Book(home, "National road programme", -project.Cost, 0);
                        actions++;
                    }
                    continue;
                }

                if (!aggressive && !diplomatic && bot.Behavior == RivalAIBehavior.Defensive)
                {
                    if (_intelligenceService.SweepCountry(id)) actions++;
                    continue;
                }

                if (!aggressive && !diplomatic && bot.Behavior != RivalAIBehavior.Opportunistic) continue;
                if ((aggressive || diplomatic) && home == null) continue;
                if (aggressive && home!.Treasury.Balance < 25_000_000) continue;
                if (!aggressive && !diplomatic && world.RivalNetworks
                    .Where(n => n.SourceCountryId == id).Sum(n => n.AssignedAgentsCount) >= 3) continue;

                var candidate = countries.Where(c => c.Id != id)
                    .Where(c => !world.LastRivalTarget.TryGetValue(c.Id, out var last)
                        || (currentTick > last && currentTick - last >= 300))
                    .Select(c => (Nation: c, Relation: _diplomacyService.GetRelation(id, c.Id)))
                    .Where(x => diplomatic
                        ? x.Relation.Status == DiplomaticStatus.Neutral && x.Relation.ActiveTreaties.Count == 0
                        : x.Relation.Status is not (DiplomaticStatus.Allied or DiplomaticStatus.Friendly)
                            && (!aggressive || x.Nation.BaselineStability < 50))
                    .OrderBy(x => world.LastRivalTarget.GetValueOrDefault(x.Nation.Id))
                    .ThenBy(x => aggressive ? x.Nation.BaselineStability : -x.Relation.ReputationScore)
                    .ThenBy(x => x.Nation.Id, StringComparer.Ordinal)
                    .FirstOrDefault();
                target = candidate.Nation?.Id;
                if (target == null) continue;
                if (aggressive)
                {
                    if (!home!.Treasury.TryWithdraw(25_000_000)) continue;
                    home.Accounts.Book(home, "Intelligence operations", -25_000_000, 0);
                }
                world.LastRivalTarget[target] = currentTick;
            }

            if (aggressive)
                await _warfareService.LaunchCyberAttackAsync(id, target, "PowerGrid", cancellationToken).ConfigureAwait(false);
            else if (diplomatic)
                await _diplomacyService.ProposeTreatyAsync(id, target, TreatyType.TradeAgreement,
                    $"Pact of Amity ({bot.Name})", cancellationToken).ConfigureAwait(false);
            else if (!await _intelligenceService.AssignAgentAsync(id, target, cancellationToken).ConfigureAwait(false))
                continue;
            _logger?.LogInfo($"Rival action by {id} toward {target} at tick {currentTick}");
            actions++;
        }
        return actions;
    }
}
