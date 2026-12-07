using TrollIt.Domain.Auth;
using Xunit;

namespace TrollIt.Domain.Tests;

public sealed class UserAccountTests
{
    private static UserAccount Account(string? profileName = "Gobelin") =>
        UserAccount.Register(Guid.NewGuid(), TrollNumber.Parse(" 1234 "), profileName, "hash-1", DateTime.UtcNow);

    [Fact]
    public void Register_TrimsTrollNumber_AndUsesProfileName()
    {
        var account = Account();

        Assert.Equal("1234", account.TrollNumber.Value);
        Assert.Equal("Gobelin", account.DisplayName);
        Assert.Equal("hash-1", account.PasswordHash);
    }

    [Fact]
    public void Register_WithoutProfileName_FallsBackToTrollNumberLabel() =>
        Assert.Equal("Troll 1234", Account(profileName: null).DisplayName);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void TrollNumber_RejectsEmptyValues(string trollNumber) =>
        Assert.Throws<InvalidUserAccountException>(() => TrollNumber.Parse(trollNumber));

    [Fact]
    public void ChangePassword_WithCorrectCurrentPassword_ReplacesHash() =>
        Assert.Equal("hash-2", Account().ChangePassword(() => true, "hash-2").PasswordHash);

    [Fact]
    public void ChangePassword_WithWrongCurrentPassword_IsRejected() =>
        Assert.Throws<InvalidCurrentPasswordException>(() => Account().ChangePassword(() => false, "hash-2"));

    [Fact]
    public void ChangePassword_WithWrongCurrentPassword_KeepsExistingHash()
    {
        var account = Account();
        Assert.Throws<InvalidCurrentPasswordException>(() => account.ChangePassword(() => false, "hash-2"));
        Assert.NotEqual("hash-2", account.PasswordHash);
    }

    [Fact]
    public void ResetPassword_AdoptsProfileNameOnlyWhenProvided()
    {
        var account = Account(profileName: null);

        var reset = account.ResetPassword("hash-2", "Gobelin");
        var kept = account.ResetPassword("hash-2", null);

        Assert.Equal("Gobelin", reset.DisplayName);
        Assert.Equal("Troll 1234", kept.DisplayName);
    }
}
