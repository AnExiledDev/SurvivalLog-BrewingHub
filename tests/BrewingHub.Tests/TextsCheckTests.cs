using System.Linq;
using ExiledToolkit.Kit;
using Xunit;

namespace BrewingHub.Tests;

public class TextsCheckTests
{
    [Fact]
    public void Every_line_has_both_languages_and_matching_slots()
    {
        var texts = typeof(TextsCheckTests).Assembly.GetTypes()
            .Where(type => type.IsAbstract && type.IsSealed && !type.IsNested && type.Name.EndsWith("Texts") && type.Namespace == "BrewingHub.Core")
            .ToArray();

        Assert.NotEmpty(texts);
        Assert.Empty(TextsCheck.Problems(texts));
    }
}
