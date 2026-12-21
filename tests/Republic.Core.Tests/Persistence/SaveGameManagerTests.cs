namespace Republic.Core.Tests.Persistence;

using Republic.Core.Configuration;
using Republic.Core.Events;
using Republic.Core.Persistence;
using Republic.Core.Persistence.Services;
using Republic.Core.Tasks.Services;
using Republic.Core.Time;
using Republic.Core.World;
using Republic.Core.Workspace.Services;

public sealed class SaveGameManagerTests : IDisposable
{
    private readonly string _testSaveDir;
    private readonly EventBus _eventBus;
    private readonly TestLogger _logger;
    private readonly WorldManager _world;
    private readonly WorkspaceManager _workspace;
    private readonly TaskQueueManager _taskQueue;
    private readonly TimeSystem _time;
    private readonly SaveGameManager _saveManager;

    public SaveGameManagerTests()
    {
        _testSaveDir = Path.Combine(Path.GetTempPath(), "RepublicSaveTest_" + Guid.NewGuid().ToString("N"));
        var config = new PersistenceConfiguration { SaveDirectory = _testSaveDir };
        var serializer = new JsonStateSerializer();
        var store = new FileSaveStore(config, serializer);

        _logger = new TestLogger();
        _eventBus = new EventBus(new EventBusOptions(), _logger);
        _time = new TimeSystem(new TimeSystemConfiguration(), _eventBus, _logger);
        _world = new WorldManager(_eventBus, _logger);
        _world.CreateAsync("Save Test World").GetAwaiter().GetResult();

        _workspace = new WorkspaceManager(
            new VisitorService(_eventBus, _logger),
            new PhoneService(_eventBus, _logger),
            new EmailService(_eventBus, _logger),
            new NewsService(_eventBus, _logger),
            new CalendarService(_eventBus, _logger),
            _eventBus,
            _logger);

        _taskQueue = new TaskQueueManager(_eventBus, _logger);

        _saveManager = new SaveGameManager(store, config, _world, _workspace, _taskQueue, _time, narrativeEngine: null, logger: _logger);
    }

    [Fact]
    public async Task FiscalEpisodeAndFundedResponseSurviveSlotReload()
    {
        var decisions = new Republic.Core.Decisions.Services.DecisionEngine(_world, _eventBus);
        var crises = new Republic.Core.Crises.Services.CrisisTriggerEngine(_world, decisions, _workspace, _eventBus);
        var economy = _world.Economic.GetIndicators();
        economy.InflationRate = .18;
        var before = economy.TreasuryBalance;
        crises.EvaluateSimulationMetrics(1);
        var prompt = Assert.Single(decisions.GetPendingDecisions());
        var draw = prompt.Options.Single(o => o.ReserveDraw > 0);
        Assert.False(await decisions.ExecuteDecisionAsync(prompt.Id, draw.Id));
        Assert.True(economy.SetAsideReserve(draw.ReserveDraw));
        _time.Deserialize(new TimeSystemState { CurrentTick = 1, CurrentDate = _time.CurrentDate });
        await _saveManager.SaveGameAsync("crisis");
        Assert.True(await decisions.ExecuteDecisionAsync(prompt.Id, draw.Id));
        _time.Deserialize(new TimeSystemState { CurrentTick = 90, CurrentDate = _time.CurrentDate });
        await _saveManager.LoadGameAsync("crisis");
        Assert.Equal(1UL, _time.CurrentTick);
        Assert.Equal(before - draw.ReserveDraw, economy.TreasuryBalance);
        Assert.Equal(draw.ReserveDraw, economy.EmergencyReserve);
        Assert.Equal(0, crises.EvaluateSimulationMetrics(2));
        Assert.Equal(prompt.Id, Assert.Single(decisions.GetPendingDecisions()).Id);
        Assert.True(await decisions.ExecuteDecisionAsync(prompt.Id, draw.Id));
        Assert.Equal(before, economy.TreasuryBalance);
        Assert.Equal(0, economy.EmergencyReserve);
        await _saveManager.SaveGameAsync("crisis");
        await _saveManager.LoadGameAsync("crisis");
        Assert.Empty(decisions.GetPendingDecisions());
        Assert.Equal(0, crises.EvaluateSimulationMetrics(3));
        Assert.False(await decisions.ExecuteDecisionAsync(prompt.Id, draw.Id));
    }

    [Fact]
    public async Task SaveAndLoadGame_RoundTripsState()
    {
        await _world.RegisterEntityAsync("Region", "North Province");

        var path = await _saveManager.SaveGameAsync("Slot_1");
        Assert.True(File.Exists(path));

        var loadedState = await _saveManager.LoadGameAsync("Slot_1");

        Assert.NotNull(loadedState);
        Assert.Equal("Save Test World", loadedState.World.Name);
        Assert.Single(loadedState.World.Entities);
        Assert.Contains(_saveManager.ListSaveSlots(), slot => slot.Equals("slot_1", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task QuickSaveAndQuickLoad_RoundTripsState()
    {
        await _world.RegisterEntityAsync("Region", "West Province");

        var path = await _saveManager.QuickSaveAsync();
        Assert.True(File.Exists(path));

        var loadedState = await _saveManager.QuickLoadAsync();
        Assert.NotNull(loadedState);
        Assert.Equal("quicksave", loadedState.SaveName);
    }

    [Fact]
    public async Task AutoSave_CreatesAutoSaveSlotFile()
    {
        var path = await _saveManager.AutoSaveAsync();
        Assert.True(File.Exists(path));
        Assert.Contains("autosave", _saveManager.ListSaveSlots(), StringComparer.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeleteSaveSlot_RemovesFile()
    {
        await _saveManager.SaveGameAsync("TempSlot");

        var deleted = _saveManager.DeleteSaveSlot("TempSlot");

        Assert.True(deleted);
        Assert.DoesNotContain(_saveManager.ListSaveSlots(), slot => slot.Equals("tempslot", StringComparison.OrdinalIgnoreCase));
    }

    public void Dispose()
    {
        if (Directory.Exists(_testSaveDir))
        {
            try { Directory.Delete(_testSaveDir, true); } catch { }
        }
    }
}
