using TrollIt.Domain.Diplomacy;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class DiplomacyRulesTests
{
    [Theory]
    [InlineData(1)]
    [InlineData(42)]
    public void IsValidTargetId_AcceptsPositiveIds(int targetId) =>
        Assert.True(DiplomacyRules.IsValidTargetId(targetId));

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void IsValidTargetId_RejectsNonPositiveIds(int targetId) =>
        Assert.False(DiplomacyRules.IsValidTargetId(targetId));

    [Fact]
    public void HasDuplicateTarget_DetectsSameTypeAndId() =>
        Assert.True(DiplomacyRules.HasDuplicateTarget(
            new[]
            {
                (DiplomacyTargetType.Troll, 1),
                (DiplomacyTargetType.Guild, 1),
                (DiplomacyTargetType.Troll, 1)
            }, relation => relation));

    [Fact]
    public void HasDuplicateTarget_IgnoresSameIdWithDifferentType() =>
        Assert.False(DiplomacyRules.HasDuplicateTarget(
            new[] { (DiplomacyTargetType.Troll, 1), (DiplomacyTargetType.Guild, 1) }, relation => relation));
}
