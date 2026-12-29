using System.Collections.Generic;

namespace BrewingHub.Core;

/// <summary>
/// How many bottles of each drink the player has, in the bag and the home storages. A bottle in a Bartending Station, the
/// neighbor's basket or another machine is already spoken for, so it isn't counted.
/// </summary>
public sealed class BottleCount
{
    private readonly HashSet<int> _drinks = new();
    private Dictionary<int, int> _counts = new();

    /// <summary>By item id. Each read makes a new one, since the last read's may still be on its way to the page.</summary>
    public IReadOnlyDictionary<int, int> Counts => _counts;

    public void Learn(IEnumerable<int> drinkIds)
    {
        _drinks.Clear();
        _drinks.UnionWith(drinkIds);
    }

    public void Reset() => _counts = new Dictionary<int, int>();

    public void Add(int itemId, int count, bool isSetApart)
    {
        if (isSetApart || !_drinks.Contains(itemId)) return;

        _counts[itemId] = _counts.GetValueOrDefault(itemId) + count;
    }
}
