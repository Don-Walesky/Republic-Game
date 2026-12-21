namespace Republic.Core.Crises.Services;

using Republic.Core.Crises.Events;
using Republic.Core.Crises.Models;
using Republic.Core.Decisions.Models;
using Republic.Core.Decisions.Services;
using Republic.Core.Diagnostics;
using Republic.Core.Events;
using Republic.Core.World;
using Republic.Core.Workspace.Models;
using Republic.Core.Workspace.Services;

/// <summary>
/// Service implementation monitoring simulation indicators and broadcasting emergent crises.
/// </summary>
public sealed class CrisisTriggerEngine : ICrisisTriggerEngine
{
    private readonly IWorldManager _worldManager;
    private readonly IDecisionEngine _decisionEngine;
    private readonly IWorkspaceManager _workspaceManager;
    private readonly IEventBus _eventBus;
    private readonly ILogger? _logger;


    public CrisisTriggerEngine(
        IWorldManager worldManager,
        IDecisionEngine decisionEngine,
        IWorkspaceManager workspaceManager,
        IEventBus eventBus,
        ILogger? logger = null)
    {
        _worldManager = worldManager ?? throw new ArgumentNullException(nameof(worldManager));
        _decisionEngine = decisionEngine ?? throw new ArgumentNullException(nameof(decisionEngine));
        _workspaceManager = workspaceManager ?? throw new ArgumentNullException(nameof(workspaceManager));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _logger = logger;
    }

    public int EvaluateSimulationMetrics(ulong currentTick)
    {
        var world = _worldManager.Current;
        lock (world)
        {
            if (currentTick <= world.LastCrisisTick) return 0;
            world.LastCrisisTick = currentTick;
            return Evaluate(world, currentTick);
        }
    }

    private int Evaluate(WorldState world, ulong currentTick)
    {
        var scope = world.WorldId.ToString("N");
        var triggeredCrises = 0;

        var econ = _worldManager.Economic.GetIndicators();
        var demo = _worldManager.Demographics.GetDemographics();

        // 1. Fiscal Crisis Check
        if (Observe(world, CrisisCategory.Economic, scope, "Fiscal crisis",
            "Depleted treasury or inflation at least 15%", econ.TreasuryBalance <= 0 || econ.InflationRate >= 0.15) is { } fiscal)
        {
            triggeredCrises++;
            _logger?.LogWarning($"CRISIS TRIGGERED: Fiscal Crisis detected at tick {currentTick} (Treasury: R{econ.TreasuryBalance:N0})");
            _eventBus.PublishAsync(new FiscalCrisisEvent(econ.TreasuryBalance, econ.InflationRate, DateTimeOffset.UtcNow));

            _workspaceManager.Email.ReceiveEmail(new EmailMessage
            {
                Sender = "Finance Ministry",
                Subject = "URGENT: Impending Sovereign Default",
                Body = "Treasury depleted or inflation at 15% or above. Review the fiscal response options.",
                Folder = "Inbox",
                ActionRequired = true,
            });

            _decisionEngine.RegisterDecision(new DecisionContext
            {
                Id = fiscal.Id,
                Title = "Emergency Fiscal Stabilization",
                Description = "Select an immediate strategy to restore national solvency.",
                Category = "Economy",
                IsUrgent = true,
                Options = new List<DecisionOption>
                {
                    new DecisionOption
                    {
                        Label = "Emergency Reserve Drawdown",
                        Description = "Transfer R100M from previously funded emergency reserves. Requires R100M in reserve.",
                        ReserveDraw = 100_000_000,
                        Effects = new List<PolicyEffect>
                        {
                            new PolicyEffect { TargetMetric = "Happiness", DeltaValue = -2.0 }
                        }
                    },
                    new DecisionOption
                    {
                        Label = "Austerity Spending Cuts",
                        Description = "Reduce national expenditures drastically.",
                        Effects = new List<PolicyEffect>
                        {
                            new PolicyEffect { TargetMetric = "Happiness", DeltaValue = -8.0 },
                            new PolicyEffect { TargetMetric = "Approval", DeltaValue = -12.0 }
                        }
                    }
                }
            });
        }

        // 2. Civil Unrest Check
        if (Observe(world, CrisisCategory.Political, scope, "Civil unrest",
            "Public happiness below 35%", demo.HappinessRating < 35.0) is { } unrest)
        {
            triggeredCrises++;
            _logger?.LogWarning($"CRISIS TRIGGERED: Civil Unrest detected at tick {currentTick} (Happiness: {demo.HappinessRating:0.0}%)");
            _eventBus.PublishAsync(new CivilUnrestEvent("Nationwide", 0, demo.HappinessRating, DateTimeOffset.UtcNow));

            _workspaceManager.News.PublishArticle(new NewsArticle
            {
                Source = "National Gazette",
                Headline = "MASS PROTESTS ERUPT ACROSS CAPITAL CITIES",
                Summary = "Demonstrators demand immediate executive action amidst surging public dissatisfaction.",
                Category = "Politics",
                ImpactRating = 5
            });

            _decisionEngine.RegisterDecision(new DecisionContext
            {
                Id = unrest.Id,
                Title = "Nationwide Civil Unrest",
                Description = "Widespread demonstrations threaten public order.",
                Category = "Domestic Security",
                IsUrgent = true,
                Options = new List<DecisionOption>
                {
                    new DecisionOption
                    {
                        Label = "Enact Civil Reform Package",
                        Description = "Grant immediate concessions and public aid.",
                        TreasuryCost = 50_000_000,
                        Effects = new List<PolicyEffect>
                        {
                            new PolicyEffect { TargetMetric = "Happiness", DeltaValue = 15.0 }
                        }
                    }
                }
            });
        }

        // 3. Coup Threat Check (Military faction approval < 25%)
        var militaryFaction = _worldManager.PoliticalCulture.GetFactions().FirstOrDefault(f => f.Name.Contains("Military", StringComparison.OrdinalIgnoreCase) || f.Name.Contains("Armed", StringComparison.OrdinalIgnoreCase));
        if (Observe(world, CrisisCategory.Security, scope, "Coup threat",
            "Military approval below 25%", militaryFaction?.ApprovalRating < 25.0) is { } coup && militaryFaction != null)
        {
            triggeredCrises++;
            _logger?.LogWarning($"CRISIS TRIGGERED: Coup Threat detected at tick {currentTick} (Military Approval: {militaryFaction.ApprovalRating:0.0}%)");
            _eventBus.PublishAsync(new CoupThreatTriggeredEvent("Nationwide", militaryFaction.ApprovalRating, DateTimeOffset.UtcNow));

            _workspaceManager.Email.ReceiveEmail(new EmailMessage
            {
                Sender = "Defense High Command",
                Subject = "ULTIMATUM: Military Council Demand",
                Body = "Mr. President, general staff officers demand an immediate expansion of the defense budget.",
                Folder = "Inbox",
                ActionRequired = true,
            });

            _decisionEngine.RegisterDecision(new DecisionContext
            {
                Id = coup.Id,
                Title = "Military Coup Ultimatum",
                Description = "High command officers threaten to seize control of government facilities.",
                Category = "National Defense",
                IsUrgent = true,
                Options = new List<DecisionOption>
                {
                    new DecisionOption
                    {
                        Label = "Increase Defense Appropriations",
                        Description = "Approve R200M defense allocation.",
                        TreasuryCost = 200_000_000,
                        Effects = new List<PolicyEffect>
                        {
                            new PolicyEffect { TargetMetric = "Approval", TargetId = militaryFaction.Id, DeltaValue = 25.0 }
                        }
                    }
                }
            });
        }

        // 4. Armed Insurgency Check (Country baseline stability < 25%)
        foreach (var lowStabilityCountry in _worldManager.Countries.GetAllCountries())
        {
            if (Observe(world, CrisisCategory.GeopoliticalAggression, lowStabilityCountry.Id,
                "Armed insurgency", "Stability below 25%", lowStabilityCountry.BaselineStability < 25.0) == null)
                continue;
            triggeredCrises++;
            _logger?.LogWarning($"CRISIS TRIGGERED: Armed Insurgency in '{lowStabilityCountry.Name}' (Stability: {lowStabilityCountry.BaselineStability:0.0})");
            _eventBus.PublishAsync(new InsurgencyBeganEvent(lowStabilityCountry.Id, CrisisSeverity.Catastrophic, DateTimeOffset.UtcNow));

            _workspaceManager.News.PublishArticle(new NewsArticle
            {
                Source = "Defense Network",
                Headline = "ARMED REBEL MILITIA SEIZES REGIONAL CAPITALS",
                Summary = "Insurgent forces have established control over provincial government buildings.",
                Category = "Security",
                ImpactRating = 5
            });
        }

        // 5. Environmental & Natural Disaster Check (Every 1000 ticks)
        if (Observe(world, CrisisCategory.NaturalDisaster, scope, "Earthquake",
            "Seismic event in Region-1", currentTick % 1000 == 0) is { } disaster)
        {
            triggeredCrises++;
            _logger?.LogWarning($"CRISIS TRIGGERED: Natural Disaster at tick {currentTick}");
            _eventBus.PublishAsync(new NaturalDisasterOccurredEvent("Severe Earthquake", "Region-1", CrisisSeverity.Severe, DateTimeOffset.UtcNow));

            _workspaceManager.News.PublishArticle(new NewsArticle
            {
                Source = "Global Disaster Network",
                Headline = "MAJOR EARTHQUAKE STRIKES PROVINCIAL SECTOR",
                Summary = "Emergency response teams deployed amidst infrastructure damage and power outages.",
                Category = "Environment",
                ImpactRating = 4
            });

            _decisionEngine.RegisterDecision(new DecisionContext
            {
                Id = disaster.Id,
                Title = "Disaster Relief Allocation",
                Description = "A major natural disaster requires urgent emergency funding.",
                Category = "Disaster Relief",
                IsUrgent = true,
                Options = new List<DecisionOption>
                {
                    new DecisionOption
                    {
                        Label = "Deploy Federal Disaster Aid",
                        Description = "Allocate R75M in emergency reconstruction aid.",
                        TreasuryCost = 75_000_000,
                        Effects = new List<PolicyEffect>
                        {
                            new PolicyEffect { TargetMetric = "Happiness", DeltaValue = 8.0 }
                        }
                    }
                }
            });
        }

        return triggeredCrises;
    }

    // Only a new episode emits an initial bulletin and a response prompt.
    private static CrisisRecord? Observe(WorldState world, CrisisCategory category,
        string target, string title, string cause, bool unsafeCondition)
    {
        return ObserveEpisode(world.Crises, world.LastCrisisTick, category, target, title, cause,
            unsafeCondition, world.PendingDecisions);
    }

    internal static CrisisRecord? ObserveEpisode(List<CrisisRecord> history, ulong tick, CrisisCategory category,
        string target, string title, string cause, bool unsafeCondition, List<DecisionContext>? pending = null)
    {
        const ulong recoveryTicks = 3, cooldownTicks = 10;
        var episode = history.LastOrDefault(c => c.Category == category && c.TargetEntityId == target);
        if (episode == null || episode.IsResolved)
        {
            if (!unsafeCondition || (episode != null && tick - episode.StageTick < cooldownTicks)) return null;
            var created = new CrisisRecord
            {
                Title = title, Description = cause, Category = category, TargetEntityId = target,
                TriggeredAtTick = tick, StageTick = tick
            };
            history.Add(created);
            return created;
        }

        var stage = episode.Stage;
        if (!unsafeCondition)
        {
            if (stage != CrisisStage.Recovery) stage = CrisisStage.Recovery;
            else if (tick - episode.StageTick >= recoveryTicks)
            {
                stage = CrisisStage.Resolved;
                episode.IsResolved = true;
                pending?.RemoveAll(d => d.Id == episode.Id);
            }
        }
        else if (episode.Responded && stage == CrisisStage.Intervention && tick - episode.StageTick < 3)
        {
            return null;
        }
        else
        {
            stage = tick - episode.TriggeredAtTick >= 5 ? CrisisStage.Critical : CrisisStage.Developing;
            episode.Severity = stage == CrisisStage.Critical ? CrisisSeverity.Catastrophic : CrisisSeverity.Severe;
        }

        if (episode.Stage != stage)
        {
            episode.Stage = stage;
            episode.StageTick = tick;
        }
        return null;
    }
}
