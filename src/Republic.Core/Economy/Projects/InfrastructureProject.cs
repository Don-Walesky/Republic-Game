namespace Republic.Core.Economy.Projects;

using Republic.Core.World.Models;

public sealed class InfrastructureProject : DevelopmentProject
{
    public DevelopmentProjectType Kind { get; init; }
    public string Title { get; init; } = "";
    public override DevelopmentProjectType ProjectType => Kind;
    public override string Name => Title;

    protected override void ApplyCompletionEffect(Country country)
    {
        var capacity = country.StateCapacity;
        var improvement = Kind switch
        {
            DevelopmentProjectType.RoadRepair => .005,
            DevelopmentProjectType.Maintenance => .01,
            DevelopmentProjectType.LegacyCorridor => .06,
            _ => .02
        };
        capacity.InfrastructureCondition = Math.Min(1, (capacity.InfrastructureCondition ?? .3) + improvement);
    }
}
