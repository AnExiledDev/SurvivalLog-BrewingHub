using BrewingHub.Core;
using Xunit;
using static BrewingHub.Tests.FakeGame;

namespace BrewingHub.Tests;

/// <summary>
/// Brew again repeats only the three strength drinks. A barrel that made a brew recipe's drink, like Craft Beer from
/// corn alone, is collected as usual but not filled again, and the strength drink it made before is forgotten, so the
/// player's food never goes into a drink they did not ask for.
/// </summary>
public class BrewAgainTests
{
    private static FakeGame Stocked() => new()
    {
        Stock = { S(1, Berry, 20, hours: 30), S(2, Berry, 10, owner: Chest, hours: 5), S(3, Potato, 5) },
    };

    /// <summary>Craft Beer from potatoes alone.</summary>
    private static readonly Rules WithCraftBeer = Rules.Shipped with
    {
        Recipes = new[] { new BrewRecipe(CraftBeer, new HashSet<int> { Potato }, new HashSet<int>(), false, 40, 9, 24, 0.2, 72) },
    };

    private static Barrel BarrelOf(FakeGame game) => game.A.ToBarrel();

    [Fact]
    public void A_finished_barrel_of_craft_beer_is_collected_and_filled_with_its_recipe_food_again()
    {
        var game = Stocked();

        game.Rules = WithCraftBeer;
        game.A.Done(CraftBeer, 9);

        var pressed = BrewRun.CollectAgain(game, BarrelA, new BrewAgain(), true, false, _ => null);

        Assert.Equal(new Pressed(true, "Collected 9 Craft Beer. Started a barrel of Craft Beer."), pressed);
        Assert.Equal(new[] { BarrelA }, game.Started);
        Assert.Equal(new[] { Potato }, game.A.Contents.Select(stack => stack.ItemId).Distinct());
    }

    [Fact]
    public void Craft_beer_with_none_of_its_food_left_is_collected_and_nothing_else_is_brewed()
    {
        var game = new FakeGame { Rules = WithCraftBeer, Stock = { S(1, Berry, 20, hours: 30) } };
        var memory = new BrewAgain();

        memory.Filled(BarrelA, 2);
        game.A.Brewing(CraftBeer, 9);
        memory.Saw(Book, BarrelOf(game));
        game.A.Done(CraftBeer, 9);

        Assert.Equal(new Goal(CraftBeer), memory.Of(Book, BarrelOf(game)));

        BrewRun.CollectAgain(game, BarrelA, memory, true, false, _ => null);

        Assert.Empty(game.Started);
        Assert.Empty(game.A.Contents);
        Assert.Equal(new Goal(CraftBeer), memory.Of(Book, BarrelOf(game)));
    }

    [Fact]
    public void A_finished_strength_drink_is_collected_and_brewed_again()
    {
        var game = Stocked();
        var memory = new BrewAgain();

        game.A.Done(Wine, 4);

        var pressed = BrewRun.CollectAgain(game, BarrelA, memory, true, false, _ => "Put 4 Wine away in Chest.");

        Assert.Equal(new Pressed(true, "Collected 4 Wine. Put 4 Wine away in Chest. Started a barrel of Wine."), pressed);
        Assert.Equal(new[] { BarrelA }, game.Started);
    }

    [Fact]
    public void An_idle_barrel_brews_again_the_strength_drink_it_was_last_filled_for()
    {
        var game = Stocked();
        var memory = new BrewAgain();

        memory.Filled(BarrelA, 1);

        Assert.Equal(new Goal(1), memory.Of(Book, BarrelOf(game)));
        Assert.Equal(new Pressed(false, Texts.NotDone.En), BrewRun.CollectAgain(game, BarrelA, new BrewAgain(), true, false, _ => null));
    }

    [Fact]
    public void A_read_before_the_strength_drinks_are_known_forgets_nothing()
    {
        var game = Stocked();
        var memory = new BrewAgain();
        var noDrinks = Book with { Drinks = Array.Empty<Drink>() };

        memory.Filled(BarrelA, 2);
        game.A.Brewing(Wine, 4);
        memory.Saw(noDrinks, BarrelOf(game));
        game.A.State = BarrelState.Idle;

        Assert.Equal(new Goal(2), memory.Of(Book, BarrelOf(game)));
    }
}
