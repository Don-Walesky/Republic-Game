namespace Republic.Core.Narrative.Models;

public sealed record StoryReceipt(string RequestId, string StoryId, string ChoiceId,
    ulong Tick, double Cash, double ApprovalChange, string? FollowUpEventId,
    string? Initiator = null, string? Headline = null);
