using System.Collections.Generic;

namespace BrewingHub.Core;

/// <summary>
/// The drink each barrel brews again: the one it is making or made, else the one it was last filled for here. Main thread
/// only.
/// </summary>
public sealed class BrewAgain
{
    private readonly Dictionary<long, Goal> _goals = new();

    public void Filled(long furnitureId, Goal goal) => _goals[furnitureId] = goal;

    /// <summary>Notes what a barrel is making, from every read of it.</summary>
    public void Saw(Catalog catalog, Barrel barrel)
    {
        if (Making(catalog, barrel) is { } goal) _goals[barrel.FurnitureId] = goal;
    }

    /// <summary>The drink to brew again, or null when nothing is known.</summary>
    public Goal? Of(Catalog catalog, Barrel barrel)
    {
        if (Making(catalog, barrel) is { } making) return making;

        return _goals.TryGetValue(barrel.FurnitureId, out var goal) ? goal : null;
    }

    /// <summary>Called when a load or a trip gives the barrels new ids.</summary>
    public void Follow(IReadOnlyDictionary<long, long> map) => IdMoves.Follow(_goals, map, (goal, _) => goal);

    public void Clear() => _goals.Clear();

    /// <summary>
    /// The drink a brewing or finished barrel is making. Until the catalog knows the three drinks by quality (a catalog built
    /// before any barrel stood), no drink can be told apart, so nothing is known.
    /// </summary>
    private static Goal? Making(Catalog catalog, Barrel barrel)
    {
        if (barrel.State == BarrelState.Idle || barrel.ResultItemId <= 0 || catalog.Drinks.Count == 0) return null;

        return catalog.TierOf(barrel.ResultItemId) ?? barrel.ResultItemId;
    }
}
