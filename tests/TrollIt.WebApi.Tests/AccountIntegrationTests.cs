using System.Net;
using System.Net.Http.Json;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class AccountIntegrationTests(ApiFixture fixture) : IAsyncLifetime
{
    private const string NewTrollNumber = "1009";
    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetScriptCallUsageAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Register_creates_an_account_and_signs_it_in()
    {
        using var response = await Client.PostAsJsonAsync("/api/users/register", new
        {
            trollNumber = NewTrollNumber,
            restrictedPassword = ApiTestHelpers.RestrictedPassword,
            password = ApiTestHelpers.TrollItPassword,
            passwordConfirmation = ApiTestHelpers.TrollItPassword
        }, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, "id"));
    }

    [Fact]
    public async Task Register_rejects_an_existing_troll_number()
    {
        using var response = await Client.PostAsJsonAsync("/api/users/register", new
        {
            trollNumber = ApiTestHelpers.TrollNumber,
            restrictedPassword = ApiTestHelpers.RestrictedPassword,
            password = ApiTestHelpers.TrollItPassword,
            passwordConfirmation = ApiTestHelpers.TrollItPassword
        }, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Login_returns_the_account()
    {
        await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        using var response = await Client.PostAsJsonAsync("/api/auth/login", new
        {
            trollNumber = ApiTestHelpers.TrollNumber,
            password = ApiTestHelpers.TrollItPassword
        }, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, "id"));
    }

    [Fact]
    public async Task Logout_ends_the_session()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/auth/logout", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Change_password_rejects_a_wrong_current_password()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/users/password", cookie, CancellationToken, new
        {
            currentPassword = "wrong-current-password",
            newPassword = "Brand-New-Password-2026",
            passwordConfirmation = "Brand-New-Password-2026"
        });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Restricted_password_update_is_accepted()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/users/restricted-password", cookie, CancellationToken, new
        {
            restrictedPassword = ApiTestHelpers.RestrictedPassword
        });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Reset_password_rejects_a_wrong_restricted_password()
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            trollNumber = ApiTestHelpers.TrollNumber,
            restrictedPassword = "wrong-restricted-password",
            newPassword = "Brand-New-Password-2026",
            passwordConfirmation = "Brand-New-Password-2026"
        }, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }
}
