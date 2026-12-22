namespace Republic.Core.Narrative.Services;

using Republic.Core.Decisions.Models;
using Republic.Core.Narrative.Models;

internal static class StoryCatalogue
{
    internal static List<StoryEvent> Create()
    {
        var events = new List<StoryEvent>();
        events.Add(new StoryEvent
        {
            Id = "story-oil-discovery",
            Title = "Offshore Energy Reserve Uncovered",
            NarrativeText = "Geological survey teams have confirmed a massive offshore natural gas field in sovereign waters.",
            Category = "Economy",
            PrerequisiteTick = 10,
            Choices = new List<StoryChoice>
            {
                new StoryChoice
                {
                    Id = "nationalize",
                    Text = "Nationalize gas extraction under state energy corporation.",
                    OutcomeDescription = "State revenues surge; private energy sector objects.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Treasury", DeltaValue = 30_000_000 },
                        new PolicyEffect { TargetMetric = "Approval", DeltaValue = 10.0 }
                    },
                    FollowUpEventId = "story-assembly-debate"
                },
                new StoryChoice
                {
                    Id = "auction",
                    Text = "Auction extraction rights to international conglomerates.",
                    OutcomeDescription = "Immediate capital influx; public uproar over foreign control.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Treasury", DeltaValue = 95_000_000 },
                        new PolicyEffect { TargetMetric = "Approval", DeltaValue = -5.0 }
                    }
                }
            }
        });

        events.Add(new StoryEvent
        {
            Id = "story-assembly-debate",
            Title = "National Assembly Emergency Debate",
            NarrativeText = "Lawmakers convene to pass environmental regulatory frameworks for offshore drilling.",
            Category = "Legislature",
            PrerequisiteTick = 0, // Triggered as follow-up
            Choices = new List<StoryChoice>
            {
                new StoryChoice
                {
                    Id = "regulate",
                    Text = "Fast-track strict environmental protection standards.",
                    OutcomeDescription = "Protect maritime ecosystems; development delays expected.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Approval", DeltaValue = 5.0 }
                    }
                },
                new StoryChoice
                {
                    Id = "expedite",
                    Text = "Grant expedited drilling permits with tax incentives.",
                    OutcomeDescription = "Accelerated production schedule.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Treasury", DeltaValue = 25_000_000 }
                    }
                }
            }
        });

        events.Add(new StoryEvent
        {
            Id = "story-whistleblower-leak",
            Title = "Intelligence Whistleblower Dossier Leaked",
            NarrativeText = "A high-ranking intelligence officer has leaked classified cables regarding unauthorized wiretapping.",
            Category = "Intelligence",
            PrerequisiteTick = 15,
            Choices = new List<StoryChoice>
            {
                new StoryChoice
                {
                    Id = "disclose",
                    Text = "Order full public disclosure and independent commission inquiry.",
                    OutcomeDescription = "Independent investigators cost public funds and restore trust.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Approval", DeltaValue = 7.0 },
                        new PolicyEffect { TargetMetric = "Treasury", DeltaValue = -8_000_000 }
                    }
                },
                new StoryChoice
                {
                    Id = "seal",
                    Text = "Invoke executive privilege and seal national security records.",
                    OutcomeDescription = "Avoids inquiry costs at the expense of public trust.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Approval", DeltaValue = -3.0 }
                    }
                }
            }
        });

        events.Add(new StoryEvent
        {
            Id = "story-border-skirmish",
            Title = "Northern Border Skirmish Escalation",
            NarrativeText = "Unmarked foreign patrols exchanged fire with border guards near Sector 4.",
            Category = "Military",
            PrerequisiteTick = 25,
            Choices = new List<StoryChoice>
            {
                new StoryChoice
                {
                    Id = "deploy",
                    Text = "Deploy a task force to reassure border communities.",
                    OutcomeDescription = "The deployment is costly but reassures residents.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Treasury", DeltaValue = -50_000_000 },
                        new PolicyEffect { TargetMetric = "Approval", DeltaValue = 8.0 }
                    }
                },
                new StoryChoice
                {
                    Id = "mediate",
                    Text = "Request immediate neutral diplomatic mediation via international summit.",
                    OutcomeDescription = "Mediation avoids deployment costs but residents want a faster response.",
                    Effects = new List<PolicyEffect>
                    {
                        new PolicyEffect { TargetMetric = "Approval", DeltaValue = -1.0 }
                    }
                }
            }
        });
        return events;
    }
}
