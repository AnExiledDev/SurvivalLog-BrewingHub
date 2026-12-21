using System.Text.Json.Nodes;
using BrewingHub.Core;
using Xunit;
using static BrewingHub.Tests.FakeGame;

namespace BrewingHub.Tests;

/// <summary>The brewing screen as the player sees and uses it, driven through page.js in Jint.</summary>
public class PageScriptTests
{
    private static FakeGame Stocked() => new()
    {
        Stock = { S(1, Berry, 30), S(2, Mushroom, 20, owner: Chest, hours: 10), S(3, Stew, 2) },
    };

    private static string StateOf(FakeGame game, params long[] again) => BrewView.State(game.Cellar(), new BrewExtras(again.ToHashSet(), true));

    /// <summary>The player has the brewing screen open and the plugin has sent the catalog and this state.</summary>
    private static PageScript Opened(FakeGame game, params long[] again)
    {
        var page = new PageScript();

        page.OpenBrewing();
        page.Catalog(BrewView.Catalog(Book));
        page.Brew(StateOf(game, again));
        page.Poll();

        return page;
    }

    [Fact]
    public void The_script_says_it_is_ready_and_draws_nothing_until_a_barrel_is_open()
    {
        var page = new PageScript();

        page.OpenBrewing();
        page.Poll();

        Assert.Equal(1, page.Readies);
        Assert.False(page.Is("brewPage().getElementById('bhCol')"));

        page.Brew(StateOf(new FakeGame { OpenId = null }));
        page.Poll();

        Assert.Equal(0, page.Count("brewPage().querySelectorAll('.bh-ours')"));
    }

    [Fact]
    public void An_open_barrel_gets_the_hub_column_the_quality_line_and_the_drink_lines()
    {
        var game = Stocked();

        game.A.Contents.Add(S(7, Berry, 3, owner: BarrelA));

        var page = Opened(game);

        Assert.True(page.Is("brewPage().querySelector('.brew-system #bhCol')"));
        Assert.Contains("0.60", page.Text("shown('#bhQuality')"));
        Assert.Contains("best drink", page.Text("shown('#bhQuality')"));
        Assert.Contains("0.50+", page.Text("shown('#ql2')"));
        Assert.Contains("below 0.00", page.Text("shown('#ql0')"));
        Assert.Contains("Start now: ready in", page.Text("shown('#bhFerment')"));
        Assert.Contains("Empty to bag", page.Text("shown('#bhButtons')"));
    }

    [Fact]
    public void A_barrel_that_matches_a_brew_recipe_names_that_drink_and_its_bottle_size()
    {
        var game = Stocked();

        game.Rules = game.Rules with { Recipes = new[] { new BrewRecipe(301, new HashSet<int> { Berry }, new HashSet<int>(), false, 40, 9, 24, 0.2, 72) } };
        game.A.Contents.Add(S(7, Berry, 3, owner: BarrelA));

        var page = Opened(game);

        Assert.Contains("makes Punch", page.Text("shown('#bhQuality')"));
        Assert.DoesNotContain("best drink", page.Text("shown('#bhQuality')"));
        Assert.Contains("needs 40 satiety to start", page.Text("shown('#bhQuality')"));
    }

    [Fact]
    public void The_drink_lines_come_back_after_the_game_rewrites_its_labels()
    {
        var page = Opened(Stocked());

        page.Run("brewPage().getElementById('ql2').textContent = 'Strong'");
        page.Poll();

        Assert.Equal(1, page.Count("brewPage().querySelectorAll('#ql2 .bh-band')"));
    }

    [Fact]
    public void Load_asks_for_that_drink_once_until_the_press_is_answered()
    {
        var page = Opened(Stocked());

        page.Click("act('load', 2)");
        page.Click("act('load', 2)");

        Assert.Equal(new PageCommand[] { new PageCommand.Load(2) }, page.Sent);

        page.Status("The barrel is filled for Wine.");
        page.Click("act('load', 1)");

        Assert.Equal(new PageCommand.Load(1), page.Sent[^1]);
    }

    /// <summary>A press result is the plugin's Toolkit toast, so the page draws no notice of its own.</summary>
    [Fact]
    public void A_press_result_draws_nothing_on_the_page()
    {
        var page = Opened(Stocked());

        page.Status("The barrel is filled for Wine.");

        Assert.False(page.Is("document.getElementById('bh-toast')"));
        Assert.False(page.Is("document.body.textContent.indexOf('The barrel is filled for Wine.') >= 0"));
    }

    [Fact]
    public void Load_is_greyed_out_and_sends_nothing_while_the_barrel_brews()
    {
        var game = Stocked();

        game.A.State = BarrelState.Brewing;
        game.A.Remain = 30;
        game.A.Total = 72;

        var page = Opened(game);

        page.Click("act('load', 2)");

        Assert.True(page.Is("act('load', 2).disabled"));
        Assert.Empty(page.Sent);
        Assert.Contains("Ready in 1d 6h", page.Text("shown('#bhFerment')"));
    }

    [Fact]
    public void A_nudge_is_a_button_that_adds_or_takes_out_that_food()
    {
        var game = new FakeGame { Stock = { S(1, Stew, 1, owner: Chest) } };

        game.A.Contents.Add(S(7, Potato, 1, owner: BarrelA));
        game.A.Contents.Add(S(8, Berry, 3, owner: BarrelA));

        var page = Opened(game);

        Assert.Contains("Take out 1 Potato: Strong x1", page.Text("shown('#bhFerment')"));

        page.Click("act('remove', 103).querySelector('span')");

        Assert.Equal(new PageCommand.Remove(Potato), page.Sent.Single());
    }

    [Fact]
    public void A_finished_barrel_offers_collect_and_brew_again_and_the_switch()
    {
        var game = Stocked();

        game.A.Done(Wine, 4);

        var page = Opened(game);

        page.Click("act('again')");
        page.Status("");
        page.Click("act('rebrew').querySelector('.k')");

        Assert.Equal(new PageCommand[] { new PageCommand.CollectAgain(), new PageCommand.Rebrew(BarrelA, true) }, page.Sent);
    }

    [Fact]
    public void A_switch_that_is_on_turns_off()
    {
        var game = Stocked();

        game.A.State = BarrelState.Brewing;

        var page = Opened(game, BarrelA);

        page.Click("act('rebrew')");

        Assert.Equal(new PageCommand.Rebrew(BarrelA, false), page.Sent.Single());
    }

    [Fact]
    public void Collect_on_the_barrels_tab_names_the_barrel_by_its_exact_id()
    {
        var game = Stocked();

        game.OpenId = BarrelB;
        game.A.Done(Wine, 4);

        var page = Opened(game);

        page.Click("act('tab', 'barrels')");

        Assert.Contains("4 x Wine", page.Text("shown('#bhView')"));

        page.Click("act('collect')");

        Assert.Equal(new PageCommand.Collect(BarrelA), page.Sent.Single());
    }

    [Fact]
    public void The_ingredient_list_filters_by_search_and_a_row_adds_one()
    {
        var page = Opened(Stocked());

        page.Click("act('tab', 'ings')");

        Assert.Equal(3, page.Count("brewPage().querySelectorAll('#bhView .bh-trow[data-act]')"));

        page.Run("type(brewPage().getElementById('bhSearch'), 'berr')");

        Assert.Equal(new PageCommand.Focus(true), page.Sent.Single());
        Assert.Equal(1, page.Count("brewPage().querySelectorAll('#bhView .bh-trow[data-act]')"));

        page.Click("act('add', 101).querySelector('.nm')");

        Assert.Equal(new PageCommand.Add(Berry), page.Sent[^1]);
    }

    [Fact]
    public void Spaces_around_the_search_do_not_hide_the_food()
    {
        var page = Opened(Stocked());

        page.Click("act('tab', 'ings')");
        page.Run("type(brewPage().getElementById('bhSearch'), ' berr ')");

        Assert.Equal(1, page.Count("brewPage().querySelectorAll('#bhView .bh-trow[data-act]')"));
        Assert.True(page.Is("act('add', 101)"));

        page.Run("type(brewPage().getElementById('bhSearch'), ' ')");

        Assert.Equal(3, page.Count("brewPage().querySelectorAll('#bhView .bh-trow[data-act]')"));
    }

    [Fact]
    public void Cooked_dishes_show_only_with_the_raw_food_filter_off()
    {
        var page = Opened(Stocked());

        page.Click("act('tab', 'ings')");
        Assert.False(page.Is("act('add', 104)"));

        page.Click("act('filter', 'rawOnly')");
        Assert.True(page.Is("act('add', 104)"));
    }

    [Fact]
    public void The_recipes_tab_lists_each_drink_with_its_band_and_uses()
    {
        var page = Opened(Stocked());

        page.Click("act('tab', 'recipes')");

        var text = page.Text("shown('#bhView')");

        Assert.Contains("Strong and sweet.", text);
        Assert.Contains("Punch", text);
        Assert.Contains("Asked for in 2 relief requests", text);
    }

    /// <summary>A plan that makes one bottle says "1 bottle", on both tabs that show it.</summary>
    [Fact]
    public void A_one_bottle_plan_says_bottle_not_bottles()
    {
        var state = JsonNode.Parse(StateOf(Stocked()))!;

        state["plans"]![2]!["bottles"] = 1;

        var page = new PageScript();

        page.OpenBrewing();
        page.Catalog(BrewView.Catalog(Book));
        page.Brew(state.ToJsonString());
        page.Poll();

        var now = page.Text("shown('#bhView')");

        Assert.Matches(@"(?<!\d)1 bottle(?!s)", now);
        Assert.DoesNotMatch(@"(?<!\d)1 bottles", now);

        page.Click("act('tab', 'recipes')");

        var recipes = page.Text("shown('#bhView')");

        Assert.Matches(@"can make 1 bottle(?!s)", recipes);
    }

    /// <summary>
    /// Chinese puts 、 between list items and no space between sentences, so the page joins them with the words for
    /// the game's language. A food in the barrel reads "Berry x3", like the Toolkit's toasts.
    /// </summary>
    [Theory]
    [InlineData(false, "Berry x3, Mushroom x2", "Sugar, Berry")]
    [InlineData(true, "Berry x3、Mushroom x2", "Sugar、Berry")]
    public void Lists_and_sentences_join_the_way_the_game_language_does(bool isChinese, string inBarrel, string usedWith)
    {
        var game = Stocked();

        game.A.State = BarrelState.Brewing;
        game.A.Remain = 30;
        game.A.Total = 72;
        game.A.Contents.Add(S(7, Berry, 3, owner: BarrelA));
        game.A.Contents.Add(S(8, Mushroom, 2, owner: BarrelA));

        var catalog = JsonNode.Parse(BrewView.Catalog(Book))!;

        catalog["drinks"]![1]!["used"]![0]!["with"]!.AsArray().Add(Berry);

        var page = new PageScript(isChinese: isChinese);

        page.OpenBrewing();
        page.Catalog(catalog.ToJsonString());
        page.Brew(StateOf(game));
        page.Poll();

        var words = Texts.Page.ToDictionary(w => w.Key, w => w.Phrase.Pick(isChinese));
        var gap = isChinese ? "" : " ";

        Assert.Contains(words["startedWith"].Replace("{0}", inBarrel), page.Text("shown('#bhFerment')"));
        Assert.Contains(words["nowNote"] + gap + words["spoilFirst"], page.Text("shown('#bhView')"));

        page.Click("act('tab', 'recipes')");

        Assert.Contains("+ " + usedWith, page.Text("shown('#bhView')"));
    }

    /// <summary>The note on satiety no bottle takes joins its two parts with the comma of the game's language.</summary>
    [Theory]
    [InlineData(false, "5 satiety is left over, add 20 more for bottle 2")]
    [InlineData(true, "5 \u9971\u8179\u88c5\u4e0d\u6ee1\u4e00\u74f6\uff0c\u518d\u52a0 20 \u53ef\u88c5\u6ee1\u7b2c 2 \u74f6")]
    public void The_left_over_note_joins_its_two_parts_with_the_game_language_comma(bool isChinese, string says)
    {
        var game = Stocked();

        game.A.Contents.Add(S(7, Berry, 3, owner: BarrelA));

        var page = new PageScript(isChinese: isChinese);

        page.OpenBrewing();
        page.Catalog(BrewView.Catalog(Book));
        page.Brew(StateOf(game));
        page.Poll();

        Assert.Equal(says, page.Text("brewPage().querySelector('.bh-waste').textContent"));
    }

    [Fact]
    public void Items_take_the_colour_of_the_drink_they_make_alone()
    {
        var page = Opened(Stocked());

        page.Run("addItem('bagGrid', 5001, 101, true); addItem('bagGrid', 5002, 103, true); addItem('vatGrid', 5003, 102, false)");
        page.Poll();

        Assert.True(page.Is("brewPage().getElementById('5001').classList.contains('bh-strong')"));
        Assert.True(page.Is("brewPage().getElementById('5002').classList.contains('bh-poor')"));
        Assert.True(page.Is("brewPage().getElementById('5003').classList.contains('bh-avg')"));
    }

    [Fact]
    public void The_item_tip_adds_morale_quality_and_the_drink_alone()
    {
        var page = Opened(Stocked());

        page.Run("brewFrame().contentWindow.showItemTip({ name: 'Berry', configId: 101 })");

        var tip = page.Text("shown('#itemTooltip')");

        Assert.Contains("Morale 6, quality 0.60", tip);
        Assert.Contains("On its own: Wine, 3 per bottle", tip);
    }

    [Fact]
    public void Closing_the_barrel_takes_everything_off_the_screen()
    {
        var page = Opened(Stocked());

        page.Run("addItem('bagGrid', 5001, 101, true)");
        page.Poll();
        page.Brew(BrewView.NoState());
        page.Poll();

        Assert.Equal(0, page.Count("brewPage().querySelectorAll('.bh-ours')"));
        Assert.False(page.Is("brewPage().getElementById('5001').classList.contains('bh-strong')"));
        Assert.True(page.Is("brewPage().getElementById('brewBtn')"));
    }

    [Fact]
    public void The_same_state_again_leaves_the_drawing_alone()
    {
        var game = Stocked();
        var page = Opened(game);

        page.Run("var before = brewPage().getElementById('bhView').children[0]");
        page.Brew(StateOf(game));
        page.Poll();

        Assert.True(page.Is("brewPage().getElementById('bhView').children[0] === before"));
    }

    [Fact]
    public void A_check_with_nothing_new_does_not_search_the_page()
    {
        var page = Opened(Stocked());

        page.Run("searches = 0; poll(); poll()");

        Assert.Equal("0", page.Text("searches"));
    }

    [Fact]
    public void With_no_barrel_open_the_check_does_not_search_the_page()
    {
        var never = new PageScript();

        never.OpenBrewing();
        never.Run("searches = 0; poll(); poll()");

        Assert.Equal("0", never.Text("searches"));

        var closed = Opened(Stocked());

        closed.Brew(BrewView.NoState());
        closed.Run("searches = 0; poll(); poll()");

        Assert.Equal("0", closed.Text("searches"));
    }

    [Fact]
    public void A_brewing_screen_the_game_builds_anew_gets_the_hub_again()
    {
        var page = Opened(Stocked());

        page.Run("brewFrame().remove(); openBrewing()");
        page.Poll();

        Assert.True(page.Is("brewPage().querySelector('.brew-system #bhCol')"));

        page.Run("var reloaded = openBrewing(), frame = brewFrame(); frame.contentDocument = reloaded.contentDocument; frame.contentWindow = reloaded.contentWindow; reloaded.remove()");
        page.Poll();

        Assert.True(page.Is("brewPage().querySelector('.brew-system #bhCol')"));
    }

    [Fact]
    public void One_food_changing_redraws_only_its_own_row()
    {
        var game = Stocked();
        var page = Opened(game);

        page.Click("act('tab', 'ings')");
        page.Run("function row(id) { return brewPage().getElementById('bhView').children.filter(function (r) { return r.getAttribute('data-arg') === String(id); })[0]; }");
        page.Run("var berry = row(101), mushroom = row(102), header = brewPage().getElementById('bhView').children[0]");

        game.Stock[0] = S(1, Berry, 31);
        page.Brew(StateOf(game));
        page.Poll();

        Assert.Contains("31", page.Text("row(101).textContent"));
        Assert.False(page.Is("row(101) === berry"));
        Assert.True(page.Is("row(102) === mushroom"));
        Assert.True(page.Is("brewPage().getElementById('bhView').children[0] === header"));
    }

    [Fact]
    public void New_words_alone_redraw_the_screen()
    {
        var page = Opened(Stocked());

        page.Run("window.__slbrewinghubWords = Object.assign({}, window.__slbrewinghubWords, { loadNote: 'Words in another language' })");
        page.Poll();

        Assert.Contains("Words in another language", page.Text("shown('#bhView')"));
    }

    // ===== UI size (Exiled's Toolkit) =====

    /// <summary>The Toolkit's ExiledUi as far as a mod sees it: the panels handed to it and their options.</summary>
    private const string FakeUi = "var handed = []; window.ExiledUi = { size: function (el, options) { handed.push({ el: el, options: options }); } }";

    [Fact]
    public void The_hub_column_is_drawn_at_the_ui_size_as_big_as_the_whole_brewing_screen_still_fits()
    {
        var page = new PageScript();

        page.Run(FakeUi);
        page.OpenBrewing();
        page.Catalog(BrewView.Catalog(Book));
        page.Brew(StateOf(Stocked()));
        page.Poll();
        page.Poll();

        Assert.Equal(1, page.Count("handed"));
        Assert.Equal(1, page.Count("handed.filter(function (h) { return h.options.mod === 'BrewingHub'; })"));
        Assert.True(page.Is("handed[0].el === brewPage().getElementById('bhCol')"));
        Assert.True(page.Is("handed[0].options.fit === brewPage().querySelector('.brew-system')"));
    }

    [Fact]
    public void A_new_ui_size_tells_the_game_to_find_its_buttons_again()
    {
        var page = new PageScript();

        page.Run(FakeUi);
        page.OpenBrewing();
        page.Catalog(BrewView.Catalog(Book));
        page.Brew(StateOf(Stocked()));
        page.Poll();
        page.Run("handed[0].options.onZoom(1.5)");

        Assert.Equal("1", page.Text("brewFrame().contentWindow.scrolls"));
    }

    [Fact]
    public void A_brewing_screen_the_game_builds_anew_hands_its_new_hub_column_over_too()
    {
        var page = new PageScript();

        page.Run(FakeUi);
        page.OpenBrewing();
        page.Catalog(BrewView.Catalog(Book));
        page.Brew(StateOf(Stocked()));
        page.Poll();
        page.Run("brewFrame().remove(); openBrewing()");
        page.Poll();

        Assert.Equal(2, page.Count("handed"));
        Assert.True(page.Is("handed[1].el === brewPage().getElementById('bhCol')"));
    }

    [Fact]
    public void The_hub_column_waits_for_the_toolkits_ui_size_script_when_it_has_not_loaded_yet()
    {
        var page = Opened(Stocked());

        Assert.True(page.Is("window.__exiledUiWait[0][0] === brewPage().getElementById('bhCol')"));
    }

    [Fact]
    public void Scrolling_the_hub_list_tells_the_game_to_find_its_buttons_again()
    {
        var page = Opened(Stocked());

        page.Run("fire(brewPage().getElementById('bhView'), 'scroll')");

        Assert.Equal("1", page.Text("brewFrame().contentWindow.scrolls"));
    }

    // ===== Load order: the game can run Brewing Hub's script before the Toolkit's =====

    /// <summary>
    /// The plugin sends everything again when the page says it is ready, so the page says so only once the Toolkit's
    /// bridge can carry it, and then once.
    /// </summary>
    [Fact]
    public void Before_the_toolkit_loads_the_page_waits_and_says_ready_once_it_does()
    {
        var page = new PageScript(isToolkitFirst: false);

        Assert.Equal(0, page.Readies);

        page.LoadToolkit();

        Assert.Equal(1, page.Readies);
    }

    /// <summary>A barrel the plugin sent before the Toolkit's script ran is drawn on the open brewing screen as soon as it runs.</summary>
    [Fact]
    public void A_barrel_sent_before_the_toolkit_loads_is_drawn_once_it_does()
    {
        var page = new PageScript(isToolkitFirst: false);

        page.OpenBrewing();
        page.Catalog(BrewView.Catalog(Book));
        page.Brew(StateOf(Stocked()));
        page.Poll();

        Assert.False(page.Is("brewPage().getElementById('bhCol')"));

        page.LoadToolkit();

        Assert.True(page.Is("brewPage().querySelector('.brew-system #bhCol')"));
        Assert.True(page.Is("brewPage().querySelector('.vat-body #bhQuality')"));
    }
}
