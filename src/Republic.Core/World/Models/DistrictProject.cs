namespace Republic.Core.World.Models;

// The petition ID links the public contract to its original cash receipt.
public sealed record DistrictProject(string PetitionId, string Title, bool Temporary,
    ulong Started, ulong Due, ulong? Completed = null);
