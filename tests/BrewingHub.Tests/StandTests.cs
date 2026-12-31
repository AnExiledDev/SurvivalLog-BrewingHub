using System.Collections.Generic;
using System.Linq;
using BrewingHub.Core;
using Xunit;
using static BrewingHub.Tests.FakeGame;

namespace BrewingHub.Tests;

/// <summary>Brewing Expanded's stands: fewer or more bottles than a barrel, other hours, and drinks a stand may not make.</summary>
public class StandTests
{
    private static readonly StandLimits Small = new(4, 125, HighProof: false, NamedDrinks: false, KeepsLeftovers: false);
    private static readonly StandLimits Large = new(24, 75, HighProof: true, NamedDrinks: true, KeepsLeftovers: true);

    private static FakeGame With(StandLimits stand, int berries)
    {
        var game = new FakeGame { Stock = { S(1, Berry, berries) } };

        game.A.Stand = stand;

        return game;
    }

    private static int Loaded(FakeGame game) => game.A.Contents.Sum(stack => stack.Count);

    [Fact]
    public void A_small_stand_is_filled_for_its_four_bottles_only()
    {
        var game = With(Small, 60);

        Assert.True(BrewRun.Load(game, BarrelA, 1, true, false).IsDone);

        var brew = BrewMath.Of(game.Cellar().OpenRules, game.Cellar().OpenMix);

        Assert.Equal(4, brew.Bottles);
        Assert.True(brew.Wasted < brew.PerBottle);
    }

    [Fact]
    public void A_large_stand_is_filled_past_a_barrels_nine_bottles()
    {
        var game = With(Large, 60);

        Assert.True(BrewRun.Load(game, BarrelA, 2, true, false).IsDone);
        Assert.Equal(24, BrewMath.Of(game.Cellar().OpenRules, game.Cellar().OpenMix).Bottles);
    }

    [Fact]
    public void The_stand_filled_from_the_row_goes_by_its_own_limit_while_a_barrel_is_open()
    {
        var game = With(Small, 60);

        game.OpenId = BarrelB;

        Assert.True(BrewRun.Load(game, BarrelA, 1, true, false).IsDone);
        Assert.InRange(Loaded(game), 1, 11);
    }

    [Fact]
    public void A_stand_without_high_proof_makes_common_from_good_food_and_refuses_the_better_drink()
    {
        var game = With(Small, 60);

        Assert.False(BrewRun.Load(game, BarrelA, 2, true, false).IsDone);
        Assert.Equal(1, BrewMath.TierOf(Rules.Shipped.For(Small), 5));
        Assert.Equal(1, BrewMath.Of(Rules.Shipped.For(Small) with { AgedRatio = 0.5 }, new Mix(100, 10, 4)).Tier);
    }

    [Fact]
    public void Hours_follow_the_stands_time()
    {
        var mix = new Mix(100, 100, 4);

        Assert.Equal(72, BrewMath.Of(Rules.Shipped, mix).Hours);
        Assert.Equal(90, BrewMath.Of(Rules.Shipped.For(Small), mix).Hours);
        Assert.Equal(54, BrewMath.Of(Rules.Shipped.For(Large), mix).Hours);
    }

    [Fact]
    public void Named_drinks_scale_with_the_stand_or_are_gone()
    {
        var recipe = new BrewRecipe(2158, new HashSet<int> { 7 }, new HashSet<int>(), false, 25, 9, 24, 0.48, 168);
        var rules = Rules.Shipped with { Recipes = new[] { recipe } };

        Assert.Equal(24, rules.For(Large).Recipes![0].MaxBottles);
        Assert.Null(rules.For(Small).Recipes);
    }

    [Fact]
    public void A_stand_that_keeps_its_leftovers_wastes_none_but_a_rest_too_small_for_a_bottle()
    {
        var rules = Rules.Shipped.For(Large with { Bottles = 9 });

        Assert.Equal(0, BrewMath.Of(rules, new Mix(400, 0, 9)).Wasted);
        Assert.Equal(10, BrewMath.Of(rules, new Mix(235, 0, 9)).Wasted);
    }

    [Fact]
    public void A_plain_barrel_keeps_the_games_rules() => Assert.Same(Rules.Shipped, Rules.Shipped.For(null));
}
