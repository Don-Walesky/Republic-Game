namespace Republic.Core.Tests.AI;

using Republic.Core.AI.Models;
using Republic.Core.AI.Services;
using Republic.Core.Crises.Services;
using Republic.Core.Decisions.Services;
using Republic.Core.Diplomacy.Services;
using Republic.Core.Events;
using Republic.Core.Intelligence.Services;
using Republic.Core.World;
using Republic.Core.World.Models;
using Republic.Core.Workspace.Services;

public sealed class RivalAIServiceTests
{
    private readonly EventBus _eventBus;
    private readonly TestLogger _logger;
    private readonly WorldManager _world;
    private readonly WorkspaceManager _workspace;
    private readonly DecisionEngine _decisionEngine;
    private readonly InterPlayerWarfareService _warfareService;
    private readonly DiplomacyService _diplomacyService;
    private readonly IntelligenceService _intelligenceService;

    public RivalAIServiceTests()
    {
        _logger = new TestLogger();
        _eventBus = new EventBus(new EventBusOptions(), _logger);
        _world = new WorldManager(_eventBus, _logger);
        _world.CreateAsync("AI Test World").GetAwaiter().GetResult();

        _workspace = new WorkspaceManager(
            new VisitorService(_eventBus, _logger),
            new PhoneService(_eventBus, _logger),
            new EmailService(_eventBus, _logger),
            new NewsService(_eventBus, _logger),
            new CalendarService(_eventBus, _logger),
            _eventBus,
            _logger);

        _decisionEngine = new DecisionEngine(_world, _eventBus, _logger);
        _warfareService = new InterPlayerWarfareService(_world, _decisionEngine, _workspace, _eventBus, _logger);
        _diplomacyService = new DiplomacyService(_eventBus, _workspace, _logger);
        _intelligenceService = new IntelligenceService(_world, _eventBus, _workspace, _logger);
    }

    [Fact]
    public async Task DiplomaticAI_ProposesTradeAgreement_OnAITick()
    {
        var service = new RivalAIService(_world, _diplomacyService, _warfareService, _intelligenceService, _eventBus, _logger);
        _world.Countries.RegisterCountry(new Country { Id = "player-country", Name = "Player Nation", BaselineStability = 80.0 });
        _world.Countries.RegisterCountry(new Country { Id = "ai-country", Name = "AI Ally", BaselineStability = 85.0 });

        service.RegisterRivalBot(new RivalAIBot { CountryId = "ai-country", Name = "AI Ally", Behavior = RivalAIBehavior.Diplomatic });

        var actions = await service.ProcessAITickAsync(100);

        Assert.Equal(1, actions);
        Assert.NotEmpty(_workspace.Email.GetInbox());
    }

    [Fact]
    public async Task EconomicRivalBuildsOnceFromOwnFundsOnRepublicClock()
    {
        var clock = Republic.Core.Time.RepublicClock.CreateControlled();
        var service = new RivalAIService(_world, _diplomacyService, _warfareService,
            _intelligenceService, _eventBus, _logger, clock);
        var home = _world.Countries.RegisterCountry(new Country { Id = "home", Name = "Home" });
        service.RegisterRivalBot(new RivalAIBot { CountryId = home.Id, Behavior = RivalAIBehavior.Economic });
        var global = _world.Economic.GetIndicators().TreasuryBalance;
        Assert.Equal(0, await service.ProcessAITickAsync(100));
        home.Treasury.Deposit(600_000);
        Assert.Equal(1, await service.ProcessAITickAsync(200));
        Assert.Equal(100_000, home.Treasury.Balance);
        Assert.Equal(0, await service.ProcessAITickAsync(200));
        Assert.Equal(0, await service.ProcessAITickAsync(300));
        clock.Advance(TimeSpan.FromHours(24));
        Assert.Equal(1, await service.ProcessAITickAsync(400));
        Assert.True(Assert.Single(home.Projects).Completed);
        Assert.Equal(0, await service.ProcessAITickAsync(500));
        Assert.Equal(global, _world.Economic.GetIndicators().TreasuryBalance);
    }

    [Fact]
    public async Task RivalNetworksRotateAvoidAlliesAndSurviveRestore()
    {
        var service = new RivalAIService(_world, _diplomacyService, _warfareService,
            _intelligenceService, _eventBus);
        foreach (var id in new[] { "ally", "rival", "bot", "player-country" })
            _world.Countries.RegisterCountry(new Country { Id = id, Name = id });
        _diplomacyService.GetRelation("rival", "ally").Status = Republic.Core.Diplomacy.Models.DiplomaticStatus.Allied;
        service.RegisterRivalBot(new RivalAIBot { CountryId = "rival" });
        Assert.Equal(1, await service.ProcessAITickAsync(100));
        Assert.Equal("bot", Assert.Single(_world.Current.RivalNetworks).TargetCountryId);
        _world.Restore(_world.Snapshot());
        Assert.Equal(0, await service.ProcessAITickAsync(100));
        Assert.Equal(1, await service.ProcessAITickAsync(200));
        Assert.Equal("player-country", _world.Current.RivalNetworks.Last().TargetCountryId);
        Assert.Equal(0, await service.ProcessAITickAsync(300));
        Assert.Equal(1, await service.ProcessAITickAsync(400));
        Assert.Equal(0, await service.ProcessAITickAsync(500));
        Assert.Equal(3, _world.Current.RivalNetworks.Sum(n => n.AssignedAgentsCount));
        var bot = _world.Countries.GetCountry("bot")!;
        Assert.False(_intelligenceService.SweepCountry("bot"));
        bot.Treasury.Deposit(15_000_000);
        Assert.True(_intelligenceService.SweepCountry("bot"));
        Assert.Equal(0, bot.Treasury.Balance);
        Assert.Equal("player-country", Assert.Single(_world.Current.RivalNetworks).TargetCountryId);
    }

    [Fact]
    public async Task AggressiveRivalPaysAndOnlyEligibleTargetBearsRepairCost()
    {
        var service = new RivalAIService(_world, _diplomacyService, _warfareService,
            _intelligenceService, _eventBus);
        var source = _world.Countries.RegisterCountry(new Country { Id = "source", Name = "Source" });
        var target = _world.Countries.RegisterCountry(new Country { Id = "target", Name = "Target", BaselineStability = 30 });
        var global = _world.Economic.GetIndicators().TreasuryBalance;
        service.RegisterRivalBot(new RivalAIBot { CountryId = source.Id, Behavior = RivalAIBehavior.Aggressive });
        target.Treasury.Deposit(100_000_000);
        Assert.Equal(0, await service.ProcessAITickAsync(100));
        source.Treasury.Deposit(25_000_000);
        Assert.Equal(1, await service.ProcessAITickAsync(200));
        Assert.Equal(0, source.Treasury.Balance);
        Assert.Equal(0, target.Treasury.Balance);
        Assert.Equal(global, _world.Economic.GetIndicators().TreasuryBalance);
        Assert.Equal(target.Id, Assert.Single(_world.Current.Crises).TargetEntityId);
    }
}
