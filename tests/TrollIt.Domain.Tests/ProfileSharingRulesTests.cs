using TrollIt.Domain.Groups;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class ProfileSharingRulesTests
{
    private static readonly Guid Owner = Guid.NewGuid();

    [Fact]
    public void IsSharedWith_OwnerInOneOfViewerGroups_ReturnsTrue()
    {
        var groups = new List<IReadOnlyCollection<Guid>>
        {
            new List<Guid> { Guid.NewGuid() },
            new List<Guid> { Guid.NewGuid(), Owner }
        };

        Assert.True(ProfileSharingRules.IsSharedWith(Owner, groups));
    }

    [Fact]
    public void IsSharedWith_OwnerNotInAnyGroup_ReturnsFalse()
    {
        var groups = new List<IReadOnlyCollection<Guid>> { new List<Guid> { Guid.NewGuid() } };

        Assert.False(ProfileSharingRules.IsSharedWith(Owner, groups));
    }

    [Fact]
    public void IsSharedWith_NoGroups_ReturnsFalse()
    {
        Assert.False(ProfileSharingRules.IsSharedWith(Owner, []));
    }
}
