using BrewingHub.Core;
using Xunit;

namespace BrewingHub.Tests;

public class BottleCountTests
{
    private const int Beer = 2158;
    private const int Corn = 2536;

    private static BottleCount Counter()
    {
        var bottles = new BottleCount();

        bottles.Learn(new[] { Beer });

        return bottles;
    }

    [Fact]
    public void Bottles_in_the_bag_and_the_storages_add_up()
    {
        var bottles = Counter();

        bottles.Add(Beer, 2, isSetApart: false);
        bottles.Add(Beer, 3, isSetApart: false);
        bottles.Add(Corn, 9, isSetApart: false);

        Assert.Equal(5, bottles.Counts[Beer]);
        Assert.False(bottles.Counts.ContainsKey(Corn));
    }

    [Fact]
    public void Bottles_in_a_mixing_station_or_the_neighbors_basket_are_not_counted()
    {
        var bottles = Counter();

        bottles.Add(Beer, 2, isSetApart: false);
        bottles.Add(Beer, 6, isSetApart: true);

        Assert.Equal(2, bottles.Counts[Beer]);
    }

    [Fact]
    public void A_new_read_starts_over_and_leaves_the_last_ones_counts_alone()
    {
        var bottles = Counter();

        bottles.Add(Beer, 2, isSetApart: false);

        var last = bottles.Counts;

        bottles.Reset();

        Assert.Empty(bottles.Counts);
        Assert.Equal(2, last[Beer]);
    }
}
