using TrollIt.Application.Groups;
using TrollIt.Application.Groups.UseCases;
using Xunit;

namespace TrollIt.Application.Tests;

public sealed class SetTrollGroupMemberRoleUseCaseTests
{
    [Theory]
    [InlineData("owner")]
    [InlineData("")]
    [InlineData("MEMBER")]
    public async Task Rejects_roles_other_than_member_or_administrator(string role)
    {
        // The repository is not reached: validation happens first.
        var useCase = new SetTrollGroupMemberRoleUseCase(null!);

        await Assert.ThrowsAsync<InvalidGroupRoleException>(() =>
            useCase.SetRoleAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), role, CancellationToken.None));
    }
}
