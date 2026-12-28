using System.Text.Json;
using BrewingHub.Core;
using Xunit;
using static BrewingHub.Tests.FakeGame;

namespace BrewingHub.Tests;

/// <summary>The JSON the page draws from.</summary>
public class BrewViewTests
{
    private static JsonElement State(FakeGame game, params long[] again) =>
        JsonDocument.Parse(BrewView.State(game.Cellar(), new BrewExtras(again.ToHashSet(), true))).RootElement;

    [Fact]
    public void Furniture_ids_travel_as_text_so_javascript_keeps_them_exact()
    {
        var state = State(new FakeGame(), BarrelA);

        Assert.Equal("9007199254740993", state.GetProperty("barrel").GetProperty("id").GetString());
        Assert.True(state.GetProperty("barrel").GetProperty("again").GetBoolean());
        Assert.Equal("9007199254740993", state.GetProperty("barrels")[0].GetProperty("id").GetString());
        Assert.True(state.GetProperty("barrels")[0].GetProperty("open").GetBoolean());
    }

    [Fact]
    public void The_satiety_a_brew_needs_is_one_bottle_with_talents()
    {
        var game = new FakeGame();
        game.Rules = game.Rules with { PerBottle = 20 };

        Assert.Equal(20, State(game).GetProperty("rules").GetProperty("min").GetDouble());
    }

    [Fact]
    public void No_open_barrel_shows_nothing()
    {
        Assert.False(State(new FakeGame { OpenId = null }).GetProperty("show").GetBoolean());
        Assert.False(JsonDocument.Parse(BrewView.NoState()).RootElement.GetProperty("show").GetBoolean());
    }

    [Fact]
    public void There_is_a_plan_slot_for_each_drink_with_null_for_one_out_of_reach()
    {
        var plans = State(new FakeGame { Stock = { S(1, Berry, 30) } }).GetProperty("plans");

        Assert.Equal(3, plans.GetArrayLength());
        Assert.Equal(JsonValueKind.Null, plans[0].ValueKind);
        Assert.Equal(9, plans[2].GetProperty("bottles").GetInt32());
        Assert.Equal("Bag", plans[2].GetProperty("takes")[0].GetProperty("where").GetString());
    }

    [Fact]
    public void The_same_food_in_one_storage_shows_as_one_line_however_many_stacks_it_is_in()
    {
        var game = new FakeGame { Stock = { S(1, Berry, 10, owner: Chest, hours: 10), S(2, Berry, 10, owner: Chest, hours: 50), S(3, Berry, 5, owner: Chest, hours: 60) } };
        var takes = State(game).GetProperty("plans")[2].GetProperty("takes");

        Assert.Equal(1, takes.GetArrayLength());
        Assert.Equal(Berry, takes[0].GetProperty("id").GetInt32());
        Assert.Equal(23, takes[0].GetProperty("n").GetInt32());
        Assert.Equal("Chest", takes[0].GetProperty("where").GetString());

        // One of the three stacks spoils within a day, so the line is marked.
        Assert.True(takes[0].GetProperty("urgent").GetBoolean());
    }

    [Fact]
    public void A_brewing_barrel_gets_no_nudges()
    {
        var game = new FakeGame { Stock = { S(1, Stew, 1) } };

        game.A.Contents.Add(S(7, Potato, 2, owner: BarrelA));
        Assert.NotEqual(0, State(game).GetProperty("nudges").GetArrayLength());

        game.A.State = BarrelState.Brewing;
        Assert.Equal(0, State(game).GetProperty("nudges").GetArrayLength());
    }

    [Fact]
    public void Have_counts_only_fresh_food_and_reach_names_the_next_drink()
    {
        var game = new FakeGame { Stock = { S(1, Berry, 4), S(2, Berry, 3, owner: Chest), S(3, Potato, 9, hours: 0) } };

        game.A.Contents.Add(S(7, Mushroom, 5, owner: BarrelA));

        var state = State(game);

        Assert.Equal(7, state.GetProperty("have").GetProperty("101").GetInt32());
        Assert.False(state.GetProperty("have").TryGetProperty("103", out _));
        Assert.Equal(2, state.GetProperty("reachTier").GetInt32());
        Assert.Equal(15, state.GetProperty("reach").GetProperty("101").GetInt32());
    }

    [Fact]
    public void A_recipe_drink_says_what_goes_in_and_the_best_barrel_of_it()
    {
        var game = new FakeGame { Stock = { S(1, Berry, 12), S(2, Mushroom, 30) } };
        game.Rules = game.Rules with { Recipes = new[] { new BrewRecipe(CraftBeer, new HashSet<int> { Berry }, new HashSet<int>(), false, 40, 9, 24, 0.2, 72) } };

        var recipe = State(game).GetProperty("recipes")[0];
        var plan = recipe.GetProperty("plan");

        Assert.Equal(CraftBeer, recipe.GetProperty("id").GetInt32());
        Assert.Equal(40, recipe.GetProperty("per").GetDouble());
        Assert.Equal(Berry, recipe.GetProperty("foods")[0].GetInt32());
        Assert.Equal(3, plan.GetProperty("bottles").GetInt32());
        Assert.Equal((Berry, 12), (plan.GetProperty("takes")[0].GetProperty("id").GetInt32(), plan.GetProperty("takes")[0].GetProperty("n").GetInt32()));
        Assert.Equal(1, plan.GetProperty("takes").GetArrayLength());
    }

    [Fact]
    public void A_recipe_drink_there_is_no_food_for_has_no_barrel()
    {
        var game = new FakeGame { Stock = { S(2, Mushroom, 30) } };
        game.Rules = game.Rules with { Recipes = new[] { new BrewRecipe(CraftBeer, new HashSet<int> { Berry }, new HashSet<int>(), false, 40, 9, 24, 0.2, 72) } };

        Assert.Equal(JsonValueKind.Null, State(game).GetProperty("recipes")[0].GetProperty("plan").ValueKind);
    }

    [Fact]
    public void A_food_says_when_the_soonest_of_it_spoils_only_within_three_days()
    {
        var game = new FakeGame { Stock = { S(1, Berry, 2, hours: 60), S(2, Berry, 2, owner: Chest, hours: 20.5), S(3, Berry, 2, hours: 0), S(4, Mushroom, 2, hours: 73), S(5, Potato, 2) } };
        var left = State(game).GetProperty("left").EnumerateObject().Select(food => (food.Name, food.Value.GetInt32()));

        Assert.Equal(new[] { ("101", 21) }, left);
    }

    [Fact]
    public void The_bottles_the_player_has_are_sent_by_drink()
    {
        var cellar = new FakeGame().Cellar() with { Bottles = new Dictionary<int, int> { [Beer] = 14 } };
        var owned = JsonDocument.Parse(BrewView.State(cellar, BrewExtras.None)).RootElement.GetProperty("owned").EnumerateObject().Select(drink => (drink.Name, drink.Value.GetInt32()));

        Assert.Equal(new[] { ("202", 14) }, owned);
    }

    [Fact]
    public void Recipe_drinks_are_in_the_catalog_apart_from_the_three_strengths()
    {
        var book = Book with { RecipeDrinks = new[] { new Drink(-1, CraftBeer, "Craft Beer", null, "From corn.", Array.Empty<Use>(), 1) } };
        var catalog = JsonDocument.Parse(BrewView.Catalog(book)).RootElement;

        Assert.Equal(3, catalog.GetProperty("drinks").GetArrayLength());
        Assert.Equal("Craft Beer", catalog.GetProperty("recipeDrinks")[0].GetProperty("name").GetString());
    }
}
