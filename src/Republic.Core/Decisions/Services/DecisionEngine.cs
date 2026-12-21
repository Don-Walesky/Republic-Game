namespace Republic.Core.Decisions.Services;

using Republic.Core.Decisions.Events;
using Republic.Core.Decisions.Models;
using Republic.Core.Diagnostics;
using Republic.Core.Events;
using Republic.Core.World;

/// <summary>
/// Service implementation managing decision space, choice evaluation, and simulation metric updates.
/// </summary>
public sealed class DecisionEngine : IDecisionEngine
{
    private List<DecisionContext> Pending => _worldManager.Current.PendingDecisions;
    private readonly IWorldManager _worldManager;
    private readonly IEventBus _eventBus;
    private readonly ILogger? _logger;


    public DecisionEngine(IWorldManager worldManager, IEventBus eventBus, ILogger? logger = null)
    {
        _worldManager = worldManager ?? throw new ArgumentNullException(nameof(worldManager));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _logger = logger;
    }

    public void RegisterDecision(DecisionContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        lock (_worldManager.Current)
        {
            Pending.Add(context);
        }

        _logger?.LogInfo($"Decision prompted [{context.Category}]: '{context.Title}' ({context.Options.Count} options)");
        _eventBus.PublishAsync(new DecisionPromptedEvent(context, DateTimeOffset.UtcNow));
    }

    public DecisionContext? GetDecision(string decisionId)
    {
        lock (_worldManager.Current)
        {
            return Pending.FirstOrDefault(d => d.Id == decisionId);
        }
    }

    public IReadOnlyList<DecisionContext> GetPendingDecisions()
    {
        lock (_worldManager.Current)
        {
            return Pending.ToList().AsReadOnly();
        }
    }

    public async Task<bool> ExecuteDecisionAsync(string decisionId, string optionId, CancellationToken cancellationToken = default)
    {
        DecisionContext? context;
        DecisionOption? option;
        var world = _worldManager.Current;
        lock (world)
        {
            cancellationToken.ThrowIfCancellationRequested();
            context = Pending.FirstOrDefault(d => d.Id == decisionId);
            option = context?.Options.FirstOrDefault(o => o.Id == optionId);
            if (context == null || option == null) return false;
            var economy = _worldManager.Economic.GetIndicators();
            if (!double.IsFinite(option.TreasuryCost) || option.TreasuryCost < 0
                || !double.IsFinite(option.ReserveDraw) || option.ReserveDraw < 0
                || option.ReserveDraw > economy.EmergencyReserve
                || option.TreasuryCost > economy.TreasuryBalance) return false;

            Pending.Remove(context);
            if (option.TreasuryCost > 0 && !_worldManager.Economic.WithdrawTreasury(option.TreasuryCost))
            {
                Pending.Add(context);
                return false;
            }
            if (option.ReserveDraw > 0) economy.ReleaseReserve(option.ReserveDraw);
            ApplyPolicyEffects(option.Effects);
            var crisis = world.Crises.FirstOrDefault(c => c.Id == decisionId && !c.IsResolved);
            if (crisis != null)
            {
                crisis.Responded = true;
                crisis.Stage = Crises.Models.CrisisStage.Intervention;
                crisis.StageTick = world.LastCrisisTick;
            }
        }

        _logger?.LogInfo($"Executed decision '{context.Title}' - Chosen option: '{option.Label}'");
        await _eventBus.PublishAsync(new DecisionExecutedEvent(context.Id, option, DateTimeOffset.UtcNow), cancellationToken).ConfigureAwait(false);
        return true;
    }

    public async Task DirectEnactPolicyAsync(string title, List<PolicyEffect> effects, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentNullException.ThrowIfNull(effects);

        ApplyPolicyEffects(effects);
        _logger?.LogInfo($"Direct policy decree enacted: '{title}' ({effects.Count} effects applied)");
        await _eventBus.PublishAsync(new DecreeEnactedEvent(Guid.NewGuid().ToString("N"), title, DateTimeOffset.UtcNow), cancellationToken).ConfigureAwait(false);
    }

    private void ApplyPolicyEffects(List<PolicyEffect> effects)
    {
        foreach (var effect in effects)
        {
            switch (effect.TargetMetric.ToLowerInvariant())
            {
                case "stability":
                    if (!string.IsNullOrWhiteSpace(effect.TargetId))
                    {
                        _worldManager.Countries.UpdateStability(effect.TargetId, effect.DeltaValue);
                    }
                    break;

                case "treasury":
                    if (effect.DeltaValue > 0)
                    {
                        _worldManager.Economic.DepositTreasury(effect.DeltaValue);
                    }
                    else
                    {
                        _worldManager.Economic.WithdrawTreasury(Math.Abs(effect.DeltaValue));
                    }
                    break;

                case "happiness":
                    var currentHappiness = _worldManager.Demographics.GetDemographics().HappinessRating;
                    _worldManager.Demographics.UpdateHappiness(currentHappiness + effect.DeltaValue);
                    break;

                case "population":
                    var currentPop = _worldManager.Demographics.GetDemographics().TotalPopulation;
                    _worldManager.Demographics.UpdatePopulation((long)(currentPop + effect.DeltaValue));
                    break;

                case "approval":
                    if (!string.IsNullOrWhiteSpace(effect.TargetId))
                    {
                        var faction = _worldManager.PoliticalCulture.GetFaction(effect.TargetId);
                        if (faction != null)
                        {
                            _worldManager.PoliticalCulture.UpdateApproval(effect.TargetId, faction.ApprovalRating + effect.DeltaValue);
                        }
                    }
                    else
                    {
                        foreach (var faction in _worldManager.PoliticalCulture.GetFactions())
                        {
                            _worldManager.PoliticalCulture.UpdateApproval(faction.Id, faction.ApprovalRating + effect.DeltaValue);
                        }
                    }
                    break;
            }
        }
    }
}
