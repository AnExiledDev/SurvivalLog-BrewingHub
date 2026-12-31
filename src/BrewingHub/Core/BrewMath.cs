using System;

namespace BrewingHub.Core;

/// <summary>
/// A barrel's contents reduced to what the game adds up: satiety, morale, the number of items, and how many of each
/// item, which picks a brew recipe. A mix built without item ids never matches a recipe.
/// </summary>
public readonly record struct Mix(double Sat, double Mood, int Count, ItemCounts? Items = null)
{
    public static readonly Mix None = new(0, 0, 0);

    /// <summary>n more units that each give this satiety and morale (n may be negative to take some out).</summary>
    public Mix Add(double sat, double mood, int n) => this with { Sat = Sat + sat * n, Mood = Mood + mood * n, Count = Count + n };

    /// <summary>n more units of this item.</summary>
    public Mix Add(int itemId, double sat, double mood, int n) => Add(sat, mood, n) with { Items = (Items ?? ItemCounts.Empty).Add(itemId, n) };

    public Mix Add(Stack stack, int n) => Add(stack.ItemId, stack.Sat, stack.Mood, n);
}

/// <summary>
/// What a mix brews: quality (morale over satiety), the drink tier, bottles, hours, and the satiety that fills no bottle.
/// Recipe is the drink of the brew recipe it matches, 0 for none; then the tier is not what it makes. PerBottle and
/// MaxBottles are the ones this brew goes by.
/// </summary>
public sealed record Brew(
    double Sat,
    double Mood,
    double Quality,
    int Tier,
    int Bottles,
    bool CanStart,
    int Hours,
    double Wasted,
    double NextBottle,
    int Count,
    int Recipe,
    double PerBottle,
    int MaxBottles);

/// <summary>
/// The barrel's arithmetic as Furniture.CalcBrewPreview and OnBrewStart do it (game 1.2.24311): quality is total morale
/// over total satiety; below the first line is Poor, below the second Average, else Strong; bottles are whole
/// satiety-per-bottle lots, at least 1 and at most the cap; hours are a base plus more per satiety, capped, cut by the
/// speed talent, and rounded the way Unity's Mathf.RoundToInt does (halves to even). A brew starts once the barrel
/// holds one bottle's worth of satiety. A barrel that matches a brew recipe makes the recipe's drink with the recipe's
/// numbers. One that matches none, with the aged brew card, comes out one drink better and takes longer.
/// </summary>
public static class BrewMath
{
    private const double SlowestSpeedFactor = 0.1;
    private const int TopTier = 2;

    /// <summary>The drink a quality makes, before any recipe or the aged brew card.</summary>
    public static int TierOf(Rules rules, double quality)
    {
        if (quality < rules.Low) return 0;

        return quality < rules.High ? 1 : rules.TopTier;
    }

    /// <summary>The tier a mix brews, the same as Of(rules, mix).Tier without building the whole brew.</summary>
    public static int TierOf(Rules rules, Mix mix)
    {
        var tier = TierOf(rules, QualityOf(mix));

        return IsAged(rules, tier) && RecipeOf(rules, mix) == null ? Math.Min(rules.TopTier, tier + 1) : tier;
    }

    /// <summary>The first recipe, in the game's order, that the mix matches; null for none.</summary>
    public static BrewRecipe? RecipeOf(Rules rules, Mix mix)
    {
        if (rules.Recipes == null || mix.Items == null || mix.Items.IsEmpty) return null;

        foreach (var recipe in rules.Recipes)
        {
            if (recipe.Matches(mix.Items)) return recipe;
        }

        return null;
    }

    public static Brew Of(Rules rules, Mix mix)
    {
        var recipe = RecipeOf(rules, mix);
        var perBottle = recipe?.PerBottle ?? rules.PerBottle;
        var maxBottles = recipe?.MaxBottles ?? rules.MaxBottles;
        var quality = QualityOf(mix);
        var tier = TierOf(rules, quality);
        var isAged = recipe == null && IsAged(rules, tier);
        var bottles = Math.Min(maxBottles, Math.Max(1, (int)(mix.Sat / perBottle)));
        var canStart = mix.Count > 0 && mix.Sat >= perBottle;
        var used = bottles * perBottle;
        var nextBottle = bottles < maxBottles ? used + perBottle - mix.Sat : 0;
        var hours = recipe is { HourMax: > 0 }
            ? Hours(recipe.HourBase, recipe.HourPerSatiety, recipe.HourMax, 0, rules.SpeedCut, mix.Sat)
            : Hours(rules.HourBase, rules.HourPerSatiety, rules.HourMax, isAged ? rules.AgedRatio : 0, rules.SpeedCut, mix.Sat);

        if (rules.TimePercent != 100) hours = Math.Max(1, (int)Math.Round(hours * rules.TimePercent / 100.0, MidpointRounding.AwayFromZero));

        // A stand that keeps its leftovers still uses up a rest too small for another bottle.
        var left = Math.Max(0, mix.Sat - used);
        var wasted = rules.KeepsLeftovers && left >= perBottle ? 0 : left;

        return new Brew(
            mix.Sat,
            mix.Mood,
            quality,
            isAged ? Math.Min(rules.TopTier, tier + 1) : tier,
            mix.Count > 0 ? bottles : 0,
            canStart,
            hours,
            canStart ? wasted : 0,
            nextBottle,
            mix.Count,
            recipe?.ProductId ?? 0,
            perBottle,
            maxBottles);
    }

    /// <summary>The hours a brew of this satiety takes with the barrel settings, no recipe and no Aged Brew bonus.</summary>
    public static int Hours(Rules rules, double sat) => Hours(rules.HourBase, rules.HourPerSatiety, rules.HourMax, 0, rules.SpeedCut, sat);

    /// <summary>The aged brew card's longer wait comes after the cap and before the speed talent's cut.</summary>
    private static int Hours(double hourBase, double hourPerSatiety, double hourMax, double agedRatio, double speedCut, double sat)
    {
        var hours = Math.Min(Math.Max(hourBase + hourPerSatiety * sat, hourBase), hourMax) * (1 + agedRatio);

        if (speedCut > 0) hours *= Math.Max(SlowestSpeedFactor, 1 - speedCut);

        return (int)Math.Round(Math.Max(1, hours), MidpointRounding.ToEven);
    }

    /// <summary>How many items of this kind it takes to fill one bottle on their own.</summary>
    public static int PerBottle(Rules rules, double sat) => sat > 0 ? Math.Max(1, (int)Math.Ceiling(rules.PerBottle / sat - 1e-9)) : 0;

    /// <summary>How many more of an item lift the mix to the tier, up to 20; null when 20 do not.</summary>
    public static int? ToReach(Rules rules, Mix mix, double sat, double mood, int tier)
    {
        for (var n = 1; n <= 20; n++)
        {
            if (TierOf(rules, mix.Add(sat, mood, n)) >= tier) return n;
        }

        return null;
    }

    /// <summary>For a mix that makes the best drink: how many of an item can go in and keep it that way, up to the cap of 9.</summary>
    public static int KeepsTop(Rules rules, Mix mix, double sat, double mood)
    {
        var n = 0;

        while (n < 9 && TierOf(rules, mix.Add(sat, mood, n + 1)) == rules.TopTier) n++;

        return n;
    }

    private static double QualityOf(Mix mix) => mix.Sat > 0 ? mix.Mood / mix.Sat : 0;

    /// <summary>The aged brew card lifts a drink by one, unless it is already the best.</summary>
    private static bool IsAged(Rules rules, int tier) => rules.AgedRatio > 0 && tier < TopTier;
}
