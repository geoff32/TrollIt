using TrollIt.Domain.Monsters;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class MonsterLevelCalculatorTests
{
    [Fact]
    public void GetLevel_LoadsEmbeddedCatalogue_ForKnownMonster() =>
        Assert.Equal(19, MonsterLevelCalculator.GetLevel("Abishaii Bleu"));

    [Fact]
    public void GetFamily_LoadsEmbeddedCatalogue_ForKnownMonster() =>
        Assert.Equal("Démon", MonsterLevelCalculator.GetFamily("Abishaii Bleu"));

    [Fact]
    public void GetLevel_ReturnsNull_ForUnknownMonster() =>
        Assert.Null(MonsterLevelCalculator.GetLevel("Monstre inexistant"));
}
