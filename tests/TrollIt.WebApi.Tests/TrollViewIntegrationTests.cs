using System.Net;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class TrollViewIntegrationTests(ApiFixture fixture) : IAsyncLifetime
{
    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetScriptCallUsageAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Get_view_returns_the_callers_view()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        using var refresh = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/trolls/view/refresh", cookie, CancellationToken);
        refresh.EnsureSuccessStatusCode();

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/view", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_guilds_returns_the_callers_guilds()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/view/guilds", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_view_fetches_the_view_from_mountyhall()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/trolls/view/refresh", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_shared_view_returns_the_view_shared_by_a_troll()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/view/shared/1001", cookie, CancellationToken);

        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound or HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Refresh_shared_view_refreshes_the_view_shared_by_a_troll()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/trolls/view/shared/1001/refresh", cookie, CancellationToken);

        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.NotFound or HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task View_requires_authentication()
    {
        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/view", null, CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
