using TrollIt.Domain.Diplomacy;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class TrollDiplomacyTests
{
    [Fact]
    public void Replace_KeepsValidRelations()
    {
        var relations = new[]
        {
            new TrollDiplomacyRelation(DiplomacyTargetType.Troll, 1, DiplomacyRelationKind.Ally),
            new TrollDiplomacyRelation(DiplomacyTargetType.Guild, 1, DiplomacyRelationKind.Enemy)
        };

        var diplomacy = TrollDiplomacy.Replace(relations);

        Assert.Equal(relations, diplomacy.Relations);
    }

    [Fact]
    public void Replace_AcceptsEmptyList() =>
        Assert.Empty(TrollDiplomacy.Replace([]).Relations);

    [Fact]
    public void Replace_RejectsNullList() =>
        Assert.Throws<InvalidTrollDiplomacyRelationException>(() => TrollDiplomacy.Replace(null));

    [Fact]
    public void Replace_RejectsNullRelation() =>
        Assert.Throws<InvalidTrollDiplomacyRelationException>(() =>
            TrollDiplomacy.Replace([null!]));

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Replace_RejectsNonPositiveTargetId(int targetId) =>
        Assert.Throws<InvalidTrollDiplomacyRelationException>(() =>
            TrollDiplomacy.Replace([new TrollDiplomacyRelation(DiplomacyTargetType.Troll, targetId, DiplomacyRelationKind.Ally)]));

    [Fact]
    public void Replace_RejectsDuplicateTarget() =>
        Assert.Throws<DuplicateTrollDiplomacyTargetException>(() => TrollDiplomacy.Replace(
        [
            new TrollDiplomacyRelation(DiplomacyTargetType.Troll, 7, DiplomacyRelationKind.Ally),
            new TrollDiplomacyRelation(DiplomacyTargetType.Troll, 7, DiplomacyRelationKind.Enemy)
        ]));

    [Fact]
    public void Replace_AllowsSameIdForDifferentTargetType() =>
        Assert.Equal(2, TrollDiplomacy.Replace(
        [
            new TrollDiplomacyRelation(DiplomacyTargetType.Troll, 7, DiplomacyRelationKind.Ally),
            new TrollDiplomacyRelation(DiplomacyTargetType.Guild, 7, DiplomacyRelationKind.Enemy)
        ]).Relations.Count);
}
