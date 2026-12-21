namespace Republic.Core.Narrative.Services;

using Republic.Core.Diagnostics;
using Republic.Core.Events;
using Republic.Core.Narrative.Events;
using Republic.Core.Narrative.Models;
using Republic.Core.World;
using Republic.Core.Workspace.Models;
using Republic.Core.Workspace.Services;

/// <summary>
/// Service implementation managing narrative event libraries, branching choices, and storyline triggers.
/// </summary>
public sealed class NarrativeEngine : INarrativeEngine
{
    private readonly List<StoryEvent> _events = StoryCatalogue.Create();
    private readonly IWorldManager _worldManager;
    private readonly IWorkspaceManager? _workspaceManager;
    private readonly IEventBus _eventBus;
    private readonly ILogger? _logger;
    private readonly object _lock = new();

    public NarrativeEngine(
        IWorldManager worldManager,
        IEventBus eventBus,
        IWorkspaceManager? workspaceManager = null,
        ILogger? logger = null)
    {
        _worldManager = worldManager ?? throw new ArgumentNullException(nameof(worldManager));
        _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
        _workspaceManager = workspaceManager;
        _logger = logger;
    }

    public IReadOnlyList<StoryEvent> GetActiveStoryEvents()
    {
        lock (_lock)
        {
            return _events.Where(e => e.IsTriggered && !e.IsResolved).ToList().AsReadOnly();
        }
    }

    public IReadOnlyList<StoryEvent> GetResolvedStoryEvents()
    {
        lock (_lock)
        {
            return _events.Where(e => e.IsResolved).ToList().AsReadOnly();
        }
    }

    public async Task EvaluateNarrativeTriggersAsync(ulong currentTick, CancellationToken cancellationToken = default)
    {
        List<StoryEvent> newlyTriggered = new();
        lock (_lock)
        {
            foreach (var e in _events)
            {
                if (!e.IsTriggered && !e.IsResolved && e.PrerequisiteTick > 0 && currentTick >= e.PrerequisiteTick)
                {
                    e.IsTriggered = true;
                    newlyTriggered.Add(e);
                }
            }
        }

        foreach (var e in newlyTriggered)
        {
            _logger?.LogInfo($"NARRATIVE EVENT TRIGGERED: '{e.Title}'");
            await _eventBus.PublishAsync(new StoryEventTriggeredEvent(e, DateTimeOffset.UtcNow), cancellationToken).ConfigureAwait(false);

            _workspaceManager?.Email.ReceiveEmail(new EmailMessage
            {
                Sender = "Executive Secretariat",
                Subject = $"SPECIAL REPORT: {e.Title}",
                Body = e.NarrativeText,
                Folder = "Inbox",
                ActionRequired = true
            });
        }
    }

    public async Task<bool> MakeStoryChoiceAsync(string storyEventId, string choiceId, CancellationToken cancellationToken = default)
    {
        StoryEvent? storyEvent;
        StoryChoice? chosenOption;
        StoryEvent? followUpEvent = null;

        lock (_lock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            storyEvent = _events.FirstOrDefault(e => e.Id == storyEventId);
            if (storyEvent == null || !storyEvent.IsTriggered || storyEvent.IsResolved)
                return false;

            chosenOption = storyEvent.Choices.FirstOrDefault(c => c.Id == choiceId);
            if (chosenOption == null)
                return false;

            if (!string.IsNullOrEmpty(chosenOption.FollowUpEventId))
            {
                followUpEvent = _events.FirstOrDefault(e => e.Id == chosenOption.FollowUpEventId);
                if (followUpEvent == null || followUpEvent.IsTriggered || followUpEvent.IsResolved)
                    return false;
            }

            var delta = chosenOption.Effects.Where(e => e.TargetMetric == "Treasury").Sum(e => e.DeltaValue);
            if (!double.IsFinite(delta))
                return false;

            // Reserve the decision before EconomicService publishes a synchronous update.
            storyEvent.IsResolved = true;
            storyEvent.SelectedChoiceId = chosenOption.Id;
            if (delta < 0 && !_worldManager.Economic.WithdrawTreasury(-delta))
            {
                storyEvent.IsResolved = false;
                storyEvent.SelectedChoiceId = null;
                return false;
            }
            if (delta > 0)
                _worldManager.Economic.DepositTreasury(delta);

            if (followUpEvent != null)
                followUpEvent.IsTriggered = true;
        }

        _logger?.LogInfo($"NARRATIVE CHOICE MADE: '{chosenOption.Text}' in '{storyEvent.Title}'");
        await _eventBus.PublishAsync(new StoryChoiceMadeEvent(storyEvent, chosenOption, DateTimeOffset.UtcNow), cancellationToken).ConfigureAwait(false);

        if (followUpEvent != null)
        {
            await _eventBus.PublishAsync(new StoryEventTriggeredEvent(followUpEvent, DateTimeOffset.UtcNow), cancellationToken).ConfigureAwait(false);
            _workspaceManager?.Email.ReceiveEmail(new EmailMessage
            {
                Sender = "Executive Secretariat",
                Subject = $"FOLLOW-UP EVENT: {followUpEvent.Title}",
                Body = followUpEvent.NarrativeText,
                Folder = "Inbox",
                ActionRequired = true
            });
        }

        return true;
    }

    public NarrativeSnapshot GetNarrativeState()
    {
        lock (_lock)
        {
            return new NarrativeSnapshot
            {
                Events = _events.Select(e => new StoryEventSnapshot
                {
                    Id = e.Id,
                    IsTriggered = e.IsTriggered,
                    SelectedChoiceId = e.SelectedChoiceId,
                    IsResolved = e.IsResolved
                }).ToList()
            };
        }
    }

    public void RestoreNarrativeState(NarrativeSnapshot snapshot)
    {
        if (snapshot == null || snapshot.Events == null)
        {
            return;
        }

        lock (_lock)
        {
            foreach (var item in snapshot.Events)
            {
                var existing = _events.FirstOrDefault(e => e.Id == item.Id);
                if (existing != null)
                {
                    existing.IsTriggered = item.IsTriggered;
                    existing.IsResolved = item.IsResolved;
                    existing.SelectedChoiceId = item.IsResolved ? item.SelectedChoiceId : null;
                }
            }
        }
    }
}
