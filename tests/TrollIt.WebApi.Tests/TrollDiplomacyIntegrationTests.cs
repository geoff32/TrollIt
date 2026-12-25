using System.Net;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class TrollDiplomacyIntegrationTests(ApiFixture fixture) : IAsyncLifetime
{
    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetScriptCallUsageAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Get_diplomacy_returns_the_callers_relations()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/diplomacy", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Replace_diplomacy_stores_the_submitted_relations()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Put, "/api/trolls/diplomacy", cookie, CancellationToken, new
        {
            relations = new[]
            {
                new { targetType = 0, targetId = 1002, relation = 0 },
                new { targetType = 1, targetId = 42, relation = 1 }
            }
        });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Replace_diplomacy_requires_authentication()
    {
        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Put, "/api/trolls/diplomacy", null, CancellationToken, new { relations = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
