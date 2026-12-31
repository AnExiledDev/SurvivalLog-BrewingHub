using System;
using System.Collections.Generic;
using System.Linq;

namespace BrewingHub.Core;

/// <summary>
/// The barrel's rules as the game reads them, talents included: the two quality lines, satiety per bottle, the bottle
/// cap, and the hours a brew takes (a base, more per satiety, a cap, and the brewing speed talent's cut). A brew
/// starts once the barrel holds one bottle's worth of satiety. AgedRatio is the aged brew plan card's bonus, 0 when
/// the player has none or used it: the next brew that matches no recipe comes out one drink better and takes that
/// much longer. Recipes are the brew recipe table in the order the game checks it. TopTier is the best drink by
/// quality, TimePercent the brewing time against the barrel's, and KeepsLeftovers means the food no bottle needs stays
/// inside: all three only differ from the barrel's for a Brewing Expanded stand.
/// </summary>
public sealed record Rules(
    double Low,
    double High,
    double PerBottle,
    int MaxBottles,
    double HourBase,
    double HourPerSatiety,
    double HourMax,
    double SpeedCut,
    double AgedRatio = 0,
    IReadOnlyList<BrewRecipe>? Recipes = null,
    int TopTier = 2,
    int TimePercent = 100,
    bool KeepsLeftovers = false)
{
    /// <summary>The values the game ships with and falls back to (Brew_* global settings, no talents).</summary>
    public static readonly Rules Shipped = new(0, 0.5, 25, 9, 24, 0.48, 168, 0);

    public double Capacity => MaxBottles * PerBottle;

    /// <summary>These rules for one barrel: a Brewing Expanded stand has limits of its own, a Brewing Barrel has none.</summary>
    public Rules For(StandLimits? stand)
    {
        if (stand == null) return this;

        return this with
        {
            MaxBottles = stand.Most(MaxBottles),
            Recipes = stand.NamedDrinks ? Recipes?.Select(recipe => recipe with { MaxBottles = stand.Most(recipe.MaxBottles) }).ToList() : null,
            TopTier = stand.HighProof ? 2 : 1,
            TimePercent = stand.TimePercent,
            KeepsLeftovers = stand.KeepsLeftovers,
        };
    }
}

/// <summary>What a Brewing Expanded stand does differently from the Brewing Barrel. Bottles is what it makes where the barrel makes 9.</summary>
public sealed record StandLimits(int Bottles, int TimePercent, bool HighProof, bool NamedDrinks, bool KeepsLeftovers)
{
    private const int BarrelBottles = 9;

    /// <summary>The stand's bottle cap when the barrel's is this, rounded the way Brewing Expanded rounds it.</summary>
    public int Most(int barrel) => Math.Max(1, (int)Math.Round(barrel * (double)Bottles / BarrelBottles, MidpointRounding.AwayFromZero));
}

/// <summary>
/// A row of the brew recipe table (game 1.2): a barrel that holds only foods from its groups makes the recipe's drink
/// instead of a drink by quality, with its own satiety per bottle (talent included), bottle cap and hours. With
/// RequireBoth it needs at least one food from each group. Hours stay the barrel's when HourMax is 0.
/// </summary>
public sealed record BrewRecipe(
    int ProductId,
    IReadOnlySet<int> GroupA,
    IReadOnlySet<int> GroupB,
    bool RequireBoth,
    double PerBottle,
    int MaxBottles,
    double HourBase,
    double HourPerSatiety,
    double HourMax)
{
    /// <summary>Furniture.IsBrewRecipeSatisfied: every food in the barrel is in a group, and both groups when it asks for both.</summary>
    public bool Matches(ItemCounts items)
    {
        if (ProductId <= 0 || items.IsEmpty) return false;

        var hasA = false;
        var hasB = false;

        foreach (var id in items.Ids)
        {
            var inA = GroupA.Contains(id);
            var inB = GroupB.Contains(id);

            if (!inA && !inB) return false;

            hasA |= inA;
            hasB |= inB;
        }

        return !RequireBoth || (hasA && hasB);
    }
}

/// <summary>
/// A drink to brew: 0 Poor, 1 Average or 2 Strong, or the item id of a brew recipe's drink. Item ids are far above 2, so
/// one number says which.
/// </summary>
public readonly record struct Goal(int Number)
{
    public bool IsRecipe => Number > 2;

    public static implicit operator Goal(int number) => new(number);
}

/// <summary>How many of each item a mix holds; items with none left drop out.</summary>
public sealed class ItemCounts
{
    public static readonly ItemCounts Empty = new(Array.Empty<(int, int)>());

    private readonly (int Id, int Count)[] _counts;

    private ItemCounts((int Id, int Count)[] counts) => _counts = counts;

    public bool IsEmpty => _counts.Length == 0;

    public static ItemCounts Of(IEnumerable<Stack> stacks)
    {
        var items = Empty;

        foreach (var stack in stacks) items = items.Add(stack.ItemId, stack.Count);

        return items;
    }

    public IEnumerable<int> Ids
    {
        get
        {
            foreach (var (id, _) in _counts) yield return id;
        }
    }

    public ItemCounts Add(int id, int n)
    {
        if (n == 0) return this;

        var list = new List<(int Id, int Count)>(_counts.Length + 1);
        var found = false;

        foreach (var (itemId, count) in _counts)
        {
            if (itemId != id)
            {
                list.Add((itemId, count));

                continue;
            }

            found = true;

            if (count + n > 0) list.Add((itemId, count + n));
        }

        if (!found && n > 0) list.Add((id, n));

        return new ItemCounts(list.ToArray());
    }
}

/// <summary>
/// One brewable food as the item table gives it: satiety and morale for a whole item (every use of an item used a
/// little at a time), whether it is a cooked dish, and the hours it keeps (null when it never spoils).
/// </summary>
public sealed record Ingredient(int Id, string Name, string? Icon, double Sat, double Mood, bool IsDish, double? LifeHours)
{
    public double Quality => Sat > 0 ? Mood / Sat : 0;
}

/// <summary>
/// One brewable row of the item table as the catalog reads it: name, the icon the table names, satiety and morale for a
/// whole item, and the hours it keeps (null when it never spoils).
/// </summary>
public sealed record FoodRow(int Id, string Name, string? IconName, double Sat, double Mood, double? LifeHours);

/// <summary>A drink the barrel makes: its tier (0 Poor, 1 Average, 2 Strong, -1 for a brew recipe's drink) and its item.</summary>
public sealed record Drink(int Tier, int ItemId, string Name, string? Icon, string Description, IReadOnlyList<Use> UsedIn, int Asks);

/// <summary>A workbench recipe that takes a drink: what it makes, and the other materials it needs.</summary>
public sealed record Use(int MakesId, IReadOnlyList<int> WithIds);

/// <summary>
/// The tables the views draw on, read once per game and language: every brewable food, the drinks, and item names and
/// icons for anything else the views mention. Drinks are the three by quality; RecipeDrinks are the ones the brew recipes make.
/// </summary>
public sealed record Catalog(
    IReadOnlyDictionary<int, Ingredient> Ingredients,
    IReadOnlyList<Drink> Drinks,
    IReadOnlyDictionary<int, (string Name, string? Icon)> Items,
    IReadOnlyList<Drink>? RecipeDrinks = null)
{
    public static readonly Catalog Empty = new(new Dictionary<int, Ingredient>(), Array.Empty<Drink>(), new Dictionary<int, (string, string?)>());

    public Drink? DrinkOf(int tier) => tier >= 0 && tier < Drinks.Count ? Drinks[tier] : null;

    /// <summary>The name of a drink to brew, or null when the tables have no such drink.</summary>
    public string? NameOf(Goal goal)
    {
        if (!goal.IsRecipe) return DrinkOf(goal.Number)?.Name;

        return Items.TryGetValue(goal.Number, out var item) ? item.Name : null;
    }

    /// <summary>The tier of a drink item, or null when the barrel does not make it.</summary>
    public int? TierOf(int itemId)
    {
        for (var i = 0; i < Drinks.Count; i++)
        {
            if (Drinks[i].ItemId == itemId) return i;
        }

        return null;
    }
}

/// <summary>
/// A stack of brewable food somewhere the player can reach, with what each unit of it gives as this stack holds it (a
/// part-used item gives less than the table says). Place is the name of where it is kept.
/// </summary>
public sealed record Stack(long InstanceId, int ItemId, int Count, long OwnerId, string Place, double? HoursLeft, double Sat, double Mood)
{
    public bool IsSpoiled => HoursLeft is <= 0;
}

/// <summary>0 idle, 1 brewing, 2 done: BrewComponent.State.</summary>
public enum BarrelState
{
    Idle = 0,
    Brewing = 1,
    Done = 2,
}

/// <summary>
/// A brewing barrel in the base: its state, the drink and bottles it is making or has made, the hours left and in all,
/// and what is in it now. Stand is set when it is one of Brewing Expanded's.
/// </summary>
public sealed record Barrel(long FurnitureId, string Name, BarrelState State, bool IsLocked, int ResultItemId, int ResultCount, int RemainHours, int TotalHours, IReadOnlyList<Stack> Contents, StandLimits? Stand = null);

/// <summary>
/// Everything one read of the game gives: the player (whose bag takes what comes out of a barrel), the rules, the
/// tables, the food in reach, every barrel, and the barrel whose screen is open with what the game says it holds.
/// CanSplit is true when Stacking can move a single unit off a stack. Bottles is how many of each drink the player has,
/// by item id.
/// </summary>
public sealed record Cellar(
    long RoleId,
    Rules Rules,
    Catalog Catalog,
    IReadOnlyList<Stack> Stock,
    IReadOnlyList<Barrel> Barrels,
    long? OpenId,
    Mix OpenMix,
    bool CanSplit,
    IReadOnlyDictionary<int, int>? Bottles = null)
{
    public Barrel? Open => OpenId is { } id ? BarrelOf(id) : null;

    /// <summary>The rules of the barrel whose screen is open.</summary>
    public Rules OpenRules => Rules.For(Open?.Stand);

    public Barrel? BarrelOf(long furnitureId)
    {
        foreach (var barrel in Barrels)
        {
            if (barrel.FurnitureId == furnitureId) return barrel;
        }

        return null;
    }
}

/// <summary>What a read found: a game in progress, no game, or a game where brewing can't be read right now.</summary>
public abstract record BrewRead
{
    private BrewRead()
    {
    }

    public sealed record NoGame : BrewRead;

    public sealed record NotReady(string Reason) : BrewRead;

    public sealed record Ready(Cellar Cellar) : BrewRead;
}

/// <summary>What a press did, as one line for the player.</summary>
public sealed record Pressed(bool IsDone, string Message);
