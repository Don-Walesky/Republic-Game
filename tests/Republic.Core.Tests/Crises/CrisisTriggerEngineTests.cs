namespace Republic.Core.Tests.Crises;

using Republic.Core.Crises.Services;
using Republic.Core.Decisions.Services;
using Republic.Core.Events;
using Republic.Core.World;
using Republic.Core.Workspace.Services;

public sealed class CrisisTriggerEngineTests
{
    private readonly EventBus _eventBus;
    private readonly TestLogger _logger;
    private readonly WorldManager _world;
    private readonly WorkspaceManager _workspace;
    private readonly DecisionEngine _decisionEngine;

    public CrisisTriggerEngineTests()
    {
        _logger = new TestLogger();
        _eventBus = new EventBus(new EventBusOptions(), _logger);
        _world = new WorldManager(_eventBus, _logger);
        _world.CreateAsync("Crisis World").GetAwaiter().GetResult();

        _workspace = new WorkspaceManager(
            new VisitorService(_eventBus, _logger),
            new PhoneService(_eventBus, _logger),
            new EmailService(_eventBus, _logger),
            new NewsService(_eventBus, _logger),
            new CalendarService(_eventBus, _logger),
            _eventBus,
            _logger);

        _decisionEngine = new DecisionEngine(_world, _eventBus, _logger);
    }

    [Fact]
    public void PersistentDangerEscalatesOnceThenRecoversAndCoolsDown()
    {
        var engine = new CrisisTriggerEngine(_world, _decisionEngine, _workspace, _eventBus);
        var economy = _world.Economic.GetIndicators();
        economy.InflationRate = .15;
        Assert.Equal(1, engine.EvaluateSimulationMetrics(1));
        var episode = Assert.Single(_world.Current.Crises);
        Assert.Equal(Republic.Core.Crises.Models.CrisisStage.Emerging, episode.Stage);
        Assert.Equal(0, engine.EvaluateSimulationMetrics(2));
        Assert.Equal(Republic.Core.Crises.Models.CrisisStage.Developing, episode.Stage);
        Assert.Equal(0, engine.EvaluateSimulationMetrics(6));
        Assert.Equal(Republic.Core.Crises.Models.CrisisStage.Critical, episode.Stage);
        Assert.Single(_workspace.Email.GetInbox());
        Assert.Single(_decisionEngine.GetPendingDecisions());
        economy.InflationRate = .04;
        engine.EvaluateSimulationMetrics(7);
        Assert.Equal(Republic.Core.Crises.Models.CrisisStage.Recovery, episode.Stage);
        engine.EvaluateSimulationMetrics(10);
        Assert.True(episode.IsResolved);
        Assert.Empty(_decisionEngine.GetPendingDecisions());
        economy.InflationRate = .16;
        Assert.Equal(0, engine.EvaluateSimulationMetrics(11));
        Assert.Equal(1, engine.EvaluateSimulationMetrics(20));
        Assert.NotEqual(episode.Id, _world.Current.Crises.Last().Id);
    }

    [Fact]
    public async Task UnfundedAndUnknownResponsesLeaveDecisionOpenWithoutBenefits()
    {
        var engine = new CrisisTriggerEngine(_world, _decisionEngine, _workspace, _eventBus);
        _world.Economic.GetIndicators().TreasuryBalance = 1;
        _world.Demographics.UpdateHappiness(20);
        engine.EvaluateSimulationMetrics(1);
        var decision = Assert.Single(_decisionEngine.GetPendingDecisions());
        var option = Assert.Single(decision.Options);
        Assert.False(await _decisionEngine.ExecuteDecisionAsync(decision.Id, "missing"));
        Assert.False(await _decisionEngine.ExecuteDecisionAsync(decision.Id, option.Id));
        Assert.Equal(20, _world.Demographics.GetDemographics().HappinessRating);
        Assert.Single(_decisionEngine.GetPendingDecisions());
        _world.Economic.DepositTreasury(option.TreasuryCost);
        Assert.True(await _decisionEngine.ExecuteDecisionAsync(decision.Id, option.Id));
        Assert.False(await _decisionEngine.ExecuteDecisionAsync(decision.Id, option.Id));
        Assert.Equal(1, _world.Economic.GetIndicators().TreasuryBalance);
        Assert.Equal(35, _world.Demographics.GetDemographics().HappinessRating);
        Assert.Equal(Republic.Core.Crises.Models.CrisisStage.Intervention, Assert.Single(_world.Current.Crises).Stage);
    }

    [Fact]
    public void InsurgenciesAreTrackedSeparatelyPerCountry()
    {
        var engine = new CrisisTriggerEngine(_world, _decisionEngine, _workspace, _eventBus);
        foreach (var id in new[] { "a", "b" })
            _world.Countries.RegisterCountry(new Republic.Core.World.Models.Country { Id = id, Name = id, BaselineStability = 10 });
        Assert.Equal(2, engine.EvaluateSimulationMetrics(1));
        Assert.Equal(0, engine.EvaluateSimulationMetrics(2));
        Assert.Equal(new[] { "a", "b" }, _world.Current.Crises.Select(c => c.TargetEntityId).Order());
    }

    [Fact]
    public void EvaluateSimulationMetrics_TriggersFiscalCrisis_WhenTreasuryNegative()
    {
        var engine = new CrisisTriggerEngine(_world, _decisionEngine, _workspace, _eventBus, _logger);
        var currentBalance = _world.Economic.GetIndicators().TreasuryBalance;
        _world.Economic.WithdrawTreasury(currentBalance); // Drain treasury to 0

        var count = engine.EvaluateSimulationMetrics(1);

        Assert.True(count > 0);
        Assert.NotEmpty(_decisionEngine.GetPendingDecisions());
        Assert.NotEmpty(_workspace.Email.GetInbox());
    }

    [Fact]
    public void EvaluateSimulationMetrics_TriggersCivilUnrest_WhenHappinessLow()
    {
        var engine = new CrisisTriggerEngine(_world, _decisionEngine, _workspace, _eventBus, _logger);
        _world.Demographics.UpdateHappiness(20.0);

        var count = engine.EvaluateSimulationMetrics(2);

        Assert.True(count > 0);
        Assert.NotEmpty(_workspace.News.GetNewsFeed());
    }
}
