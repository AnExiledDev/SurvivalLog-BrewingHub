using System.Collections.Generic;
using BrewingHub.Core;
using Xunit;

namespace BrewingHub.Tests;

/// <summary>The barrel's own sums: what a mix brews, how long it takes, and how many more of a food change the drink.</summary>
public class BrewMathTests
{
    private static readonly Rules Shipped = Rules.Shipped;

    [Theory]
    [InlineData(-0.01, 0)]
    [InlineData(0.0, 1)]
    [InlineData(0.49, 1)]
    [InlineData(0.5, 2)]
    public void The_quality_lines_start_the_better_drink_exactly_at_the_line(double quality, int tier)
    {
        Assert.Equal(tier, BrewMath.TierOf(Shipped, quality));
    }

    [Fact]
    public void A_mix_under_one_bottle_still_counts_one_bottle_and_the_cap_holds()
    {
        Assert.Equal(1, BrewMath.Of(Shipped, new Mix(10, 6, 1)).Bottles);
        Assert.Equal(9, BrewMath.Of(Shipped, new Mix(400, 100, 40)).Bottles);
        Assert.Equal(0, BrewMath.Of(Shipped, Mix.None).Bottles);
    }

    [Fact]
    public void A_brew_needs_one_bottle_of_satiety_to_start()
    {
        Assert.False(BrewMath.Of(Shipped, new Mix(24, 10, 3)).CanStart);
        Assert.True(BrewMath.Of(Shipped, new Mix(25, 10, 3)).CanStart);
    }

    [Fact]
    public void A_bottle_yield_talent_lowers_the_satiety_a_brew_needs_to_start()
    {
        // Since game 1.1.20719 the barrel starts at one bottle's worth, talents included, not at a fixed 25.
        var talented = Shipped with { PerBottle = 20 };

        Assert.True(BrewMath.Of(talented, new Mix(20, 10, 2)).CanStart);
        Assert.False(BrewMath.Of(talented, new Mix(19.9, 10, 2)).CanStart);
    }

    [Fact]
    public void Satiety_past_the_last_whole_bottle_is_wasted_and_the_next_bottle_says_how_far()
    {
        var brew = BrewMath.Of(Shipped, new Mix(60, 30, 6));

        Assert.Equal(2, brew.Bottles);
        Assert.Equal(10, brew.Wasted, 6);
        Assert.Equal(15, brew.NextBottle, 6);
    }

    [Fact]
    public void A_full_barrel_has_no_next_bottle()
    {
        Assert.Equal(0, BrewMath.Of(Shipped, new Mix(230, 100, 23)).NextBottle);
    }

    [Fact]
    public void Hours_grow_with_satiety_up_to_the_cap_and_the_speed_talent_cuts_them()
    {
        Assert.Equal(72, BrewMath.Hours(Shipped, 100));
        Assert.Equal(168, BrewMath.Hours(Shipped, 400));
        Assert.Equal(36, BrewMath.Hours(Shipped with { SpeedCut = 0.5 }, 100));
    }

    [Fact]
    public void Hours_round_halves_to_even_as_the_game_does_and_never_drop_under_one()
    {
        var rules = Shipped with { HourBase = 0, HourPerSatiety = 0.5, HourMax = 100 };

        Assert.Equal(2, BrewMath.Hours(rules, 5));
        Assert.Equal(4, BrewMath.Hours(rules, 7));
        Assert.Equal(1, BrewMath.Hours(rules, 0));
    }

    [Fact]
    public void Per_bottle_rounds_up_to_whole_items()
    {
        Assert.Equal(3, BrewMath.PerBottle(Shipped, 10));
        Assert.Equal(1, BrewMath.PerBottle(Shipped, 25));
        Assert.Equal(0, BrewMath.PerBottle(Shipped, 0));
    }

    [Fact]
    public void To_reach_counts_the_items_that_lift_the_mix_or_gives_up()
    {
        var mix = new Mix(50, 0, 5);

        Assert.Equal(5, BrewMath.ToReach(Shipped, mix, 10, 10, 2));
        Assert.Null(BrewMath.ToReach(Shipped, mix, 10, 0, 2));
    }

    [Fact]
    public void Keeps_top_counts_how_many_go_in_before_the_mix_drops_out_of_strong()
    {
        Assert.Equal(5, BrewMath.KeepsTop(Shipped, new Mix(50, 50, 5), 10, 0));
        Assert.Equal(9, BrewMath.KeepsTop(Shipped, new Mix(50, 50, 5), 10, 10));
    }
    // Game 1.2 brew recipes. Corn wine is the first row of Config_BrewRecipe: corn only, 40 satiety a bottle, 9 at most,
    // 24 hours plus 0.2 a satiety up to 72.
    private const int Corn = 2536;
    private const int Berry = 101;
    private const int CornWine = 2158;
    private static readonly BrewRecipe CornRecipe = new(CornWine, new HashSet<int> { Corn }, new HashSet<int>(), false, 40, 9, 24, 0.2, 72);
    private static readonly Rules WithRecipes = Shipped with { Recipes = new[] { CornRecipe } };

    [Fact]
    public void A_barrel_of_only_corn_makes_corn_wine_by_the_recipe_numbers()
    {
        var brew = BrewMath.Of(WithRecipes, Mix.None.Add(Corn, 10, 5, 8));

        Assert.Equal(CornWine, brew.Recipe);
        Assert.Equal(2, brew.Bottles);
        Assert.Equal(40, brew.PerBottle);
        Assert.Equal(40, brew.Hours);
        Assert.True(brew.CanStart);
    }

    [Fact]
    public void A_recipe_barrel_needs_one_recipe_bottle_to_start()
    {
        Assert.False(BrewMath.Of(WithRecipes, Mix.None.Add(Corn, 10, 5, 3)).CanStart);
        Assert.True(BrewMath.Of(WithRecipes, Mix.None.Add(Corn, 10, 5, 4)).CanStart);
    }

    [Fact]
    public void Corn_with_any_other_food_matches_no_recipe_and_brews_by_the_barrel()
    {
        var brew = BrewMath.Of(WithRecipes, Mix.None.Add(Corn, 10, 5, 7).Add(Berry, 10, 6, 1));

        Assert.Equal(0, brew.Recipe);
        Assert.Equal(3, brew.Bottles);
        Assert.Equal(25, brew.PerBottle);
        Assert.Equal(2, brew.Tier);
    }

    [Fact]
    public void A_mix_without_item_ids_never_matches_a_recipe()
    {
        Assert.Equal(0, BrewMath.Of(WithRecipes, new Mix(80, 40, 8)).Recipe);
    }

    [Fact]
    public void A_recipe_that_needs_both_groups_wants_a_food_from_each()
    {
        var both = new BrewRecipe(900, new HashSet<int> { Corn }, new HashSet<int> { Berry }, true, 40, 9, 24, 0.2, 72);
        var either = both with { RequireBoth = false };

        Assert.Null(BrewMath.RecipeOf(Shipped with { Recipes = new[] { both } }, Mix.None.Add(Corn, 10, 5, 8)));
        Assert.Same(both, BrewMath.RecipeOf(Shipped with { Recipes = new[] { both } }, Mix.None.Add(Corn, 10, 5, 4).Add(Berry, 10, 6, 4)));
        Assert.Same(either, BrewMath.RecipeOf(Shipped with { Recipes = new[] { either } }, Mix.None.Add(Berry, 10, 6, 4)));
    }

    [Fact]
    public void The_first_recipe_that_fits_wins()
    {
        var later = CornRecipe with { ProductId = 901 };
        var rules = Shipped with { Recipes = new[] { CornRecipe, later } };

        Assert.Equal(CornWine, BrewMath.Of(rules, Mix.None.Add(Corn, 10, 5, 8)).Recipe);
    }

    [Fact]
    public void A_recipe_with_no_hour_cap_keeps_the_barrel_hours()
    {
        var rules = Shipped with { Recipes = new[] { CornRecipe with { HourMax = 0 } } };

        Assert.Equal(BrewMath.Hours(Shipped, 80), BrewMath.Of(rules, Mix.None.Add(Corn, 10, 5, 8)).Hours);
    }

    [Fact]
    public void Taking_the_other_food_back_out_matches_the_recipe_again()
    {
        var mix = Mix.None.Add(Corn, 10, 5, 8).Add(Berry, 10, 6, 1).Add(Berry, 10, 6, -1);

        Assert.Equal(CornWine, BrewMath.Of(WithRecipes, mix).Recipe);
    }

    [Fact]
    public void The_aged_brew_card_makes_the_next_drink_and_waits_longer()
    {
        var aged = Shipped with { AgedRatio = 0.5 };
        var brew = BrewMath.Of(aged, new Mix(50, 10, 5));

        Assert.Equal(1, BrewMath.Of(Shipped, new Mix(50, 10, 5)).Tier);
        Assert.Equal(2, brew.Tier);
        Assert.Equal(72, brew.Hours);
        Assert.Equal(2, BrewMath.TierOf(aged, new Mix(50, 10, 5)));
    }

    [Fact]
    public void The_aged_brew_card_lengthens_the_capped_hours()
    {
        Assert.Equal(252, BrewMath.Of(Shipped with { AgedRatio = 0.5 }, new Mix(400, 0, 40)).Hours);
    }

    [Fact]
    public void The_aged_brew_card_leaves_the_best_drink_and_recipe_drinks_alone()
    {
        var aged = WithRecipes with { AgedRatio = 0.5 };
        var strong = BrewMath.Of(aged, new Mix(50, 30, 5));
        var corn = BrewMath.Of(aged, Mix.None.Add(Corn, 10, 0, 8));

        Assert.Equal(2, strong.Tier);
        Assert.Equal(BrewMath.Hours(Shipped, 50), strong.Hours);
        Assert.Equal(1, corn.Tier);
        Assert.Equal(40, corn.Hours);
    }

    [Fact]
    public void The_speed_talent_cuts_the_aged_hours_after_the_card()
    {
        Assert.Equal(126, BrewMath.Of(Shipped with { AgedRatio = 0.5, SpeedCut = 0.5 }, new Mix(400, 0, 40)).Hours);
    }
}
