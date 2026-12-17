using System.Collections.Generic;

namespace BrewingHub.Core;

/// <summary>What brew again would make in a barrel: a strength drink, nothing because it made a brew recipe's drink, or nothing known.</summary>
public abstract record Repeat
{
    private Repeat()
    {
    }

    /// <summary>One of the three strength drinks: 0 Poor, 1 Average, 2 Strong.</summary>
    public sealed record Strength(int Tier) : Repeat;

    /// <summary>A brew recipe's drink, like Craft Beer from corn alone. Brew again does not repeat these.</summary>
    public sealed record Recipe : Repeat;

    public sealed record Unknown : Repeat;
}

/// <summary>
/// The strength drink each barrel brews again: the one it is making or made, else the one it was last filled for here.
/// A barrel making a brew recipe's drink forgets the strength drink it made before, so an old one never comes back
/// after a recipe brew. Main thread only.
/// </summary>
public sealed class BrewAgain
{
    private readonly Dictionary<long, int> _tiers = new();

    public void Filled(long furnitureId, int tier) => _tiers[furnitureId] = tier;

    /// <summary>Notes what a barrel is making, from every read of it.</summary>
    public void Saw(Catalog catalog, Barrel barrel)
    {
        switch (Making(catalog, barrel))
        {
            case Repeat.Strength strength:
                _tiers[barrel.FurnitureId] = strength.Tier;
                break;
            case Repeat.Recipe:
                _tiers.Remove(barrel.FurnitureId);
                break;
        }
    }

    public Repeat Of(Catalog catalog, Barrel barrel)
    {
        var making = Making(catalog, barrel);

        if (making is not Repeat.Unknown) return making;

        return _tiers.TryGetValue(barrel.FurnitureId, out var tier) ? new Repeat.Strength(tier) : making;
    }

    /// <summary>Called when a load or a trip gives the barrels new ids.</summary>
    public void Follow(IReadOnlyDictionary<long, long> map) => IdMoves.Follow(_tiers, map, (tier, _) => tier);

    public void Clear() => _tiers.Clear();

    /// <summary>
    /// The drink a brewing or finished barrel is making. Until the catalog knows the strength drinks (a catalog built
    /// before any barrel stood), no drink can be told apart, so nothing is known.
    /// </summary>
    private static Repeat Making(Catalog catalog, Barrel barrel)
    {
        if (barrel.State == BarrelState.Idle || barrel.ResultItemId <= 0 || catalog.Drinks.Count == 0) return new Repeat.Unknown();

        return catalog.TierOf(barrel.ResultItemId) is { } tier ? new Repeat.Strength(tier) : new Repeat.Recipe();
    }
}
