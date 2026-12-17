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

    private static Barrel BarrelOf(FakeGame game) => game.A.ToBarrel();

    [Fact]
    public void Collect_and_brew_again_on_a_barrel_of_craft_beer_filled_by_hand_collects_it_and_says_why_nothing_started()
    {
        var game = Stocked();
        var memory = new BrewAgain();

        game.A.Done(CraftBeer, 9);

        var pressed = BrewRun.CollectAgain(game, BarrelA, memory, true, false, _ => null);

        Assert.Equal(new Pressed(true, "Collected 9 Craft Beer. " + Texts.NoRepeat.En), pressed);
        Assert.Equal(BarrelState.Idle, game.A.State);
        Assert.Empty(game.Started);
        Assert.Empty(game.A.Contents);
    }

    [Fact]
    public void A_strong_brew_from_before_does_not_come_back_after_the_player_brews_craft_beer_by_hand()
    {
        var game = Stocked();
        var memory = new BrewAgain();

        memory.Filled(BarrelA, 2);
        game.A.Brewing(CraftBeer, 9);
        memory.Saw(Book, BarrelOf(game));
        game.A.Done(CraftBeer, 9);

        Assert.Equal(new Repeat.Recipe(), memory.Of(Book, BarrelOf(game)));

        var pressed = BrewRun.CollectAgain(game, BarrelA, memory, true, false, _ => null);

        Assert.Equal(new Pressed(true, "Collected 9 Craft Beer. " + Texts.NoRepeat.En), pressed);
        Assert.Empty(game.Started);
        Assert.Empty(game.A.Contents);
        Assert.Equal(new Repeat.Unknown(), memory.Of(Book, BarrelOf(game)));
    }

    [Fact]
    public void A_finished_craft_beer_barrel_the_mod_never_saw_brewing_is_still_not_brewed_again()
    {
        var game = Stocked();
        var memory = new BrewAgain();

        memory.Filled(BarrelA, 2);
        game.A.Done(CraftBeer, 9);

        Assert.Equal(new Repeat.Recipe(), memory.Of(Book, BarrelOf(game)));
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

        Assert.Equal(new Repeat.Strength(1), memory.Of(Book, BarrelOf(game)));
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

        Assert.Equal(new Repeat.Strength(2), memory.Of(Book, BarrelOf(game)));
    }
}
