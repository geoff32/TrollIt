using System.Net;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class ScriptCallsIntegrationTests(ApiFixture fixture) : IAsyncLifetime
{
    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetScriptCallUsageAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Get_script_calls_returns_the_callers_usage()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/scripts", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Update_script_call_limits_returns_the_updated_limits()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Put, "/api/trolls/scripts", cookie, CancellationToken, new
        {
            dynamicLimit = 12,
            staticLimit = 5,
            counterLimit = 2
        });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Get_shared_script_calls_returns_the_shared_usage_of_a_troll()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/scripts/1001", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Script_calls_require_authentication()
    {
        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/scripts", null, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
