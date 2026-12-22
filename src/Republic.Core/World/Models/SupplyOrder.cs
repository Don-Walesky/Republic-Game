namespace Republic.Core.World.Models;

// Stored only on the seller. An accepted order reserves the remaining stock across terms.
public sealed record SupplyOrder(string Buyer, string Revision, int Millions, bool Countered,
    int Delivered = 0, ulong Due = 0)
{
    public int Payment => Millions * 250_000;
}
