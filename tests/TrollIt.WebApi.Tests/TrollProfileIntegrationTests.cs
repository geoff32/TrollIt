using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class TrollProfileIntegrationTests(ApiFixture fixture) : IAsyncLifetime
{
    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetScriptCallUsageAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Profile_refresh_fetches_the_troll_from_mountyhall()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/trolls/profile/refresh")
        {
            Content = JsonContent.Create(new { trollId = (int?)null })
        };
        request.Headers.Add("Cookie", cookie);
        using var response = await Client.SendAsync(request, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, "retrievedAt", "fliesRetrievedAt", "equipmentRetrievedAt", "flies", "bonusMaluses", "equipment"));
    }

    [Fact]
    public async Task Get_profile_returns_the_callers_profile()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/trolls/profile", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/trolls/profile/bonus-maluses/refresh")]
    [InlineData("/api/trolls/profile/flies/refresh")]
    [InlineData("/api/trolls/profile/equipment/refresh")]
    public async Task Profile_sub_resource_refresh_fetches_data_from_mountyhall(string url)
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, url, cookie, CancellationToken, new { trollId = (int?)null });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Profile_requires_authentication()
    {
        using var response = await Client.GetAsync("/api/trolls/profile", CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
