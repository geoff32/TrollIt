using System.Net;
using System.Net.Http.Json;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class AuthIntegrationTests(ApiFixture fixture)
{
    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Login_with_wrong_password_is_rejected()
    {
        using var response = await Client.PostAsJsonAsync("/api/auth/login", new
        {
            trollNumber = ApiTestHelpers.TrollNumber,
            password = "wrong-password-value"
        }, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Current_user_requires_authentication()
    {
        using var response = await Client.GetAsync("/api/users/me", CancellationToken);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Current_user_returns_the_signed_in_account()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/users/me");
        request.Headers.Add("Cookie", cookie);
        using var response = await Client.SendAsync(request, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }
}
