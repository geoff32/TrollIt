using System.Net;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class RouteAuthenticationIntegrationTests(ApiFixture fixture)
{
    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public static TheoryData<string, string> ProtectedRoutes => new()
    {
        { "GET", "/api/users/me" },
        { "POST", "/api/users/password" },
        { "POST", "/api/users/restricted-password" },
        { "POST", "/api/auth/logout" },
        { "GET", "/api/trolls/profile" },
        { "POST", "/api/trolls/profile/refresh" },
        { "POST", "/api/trolls/profile/bonus-maluses/refresh" },
        { "POST", "/api/trolls/profile/flies/refresh" },
        { "POST", "/api/trolls/profile/equipment/refresh" },
        { "GET", "/api/trolls/diplomacy" },
        { "PUT", "/api/trolls/diplomacy" },
        { "GET", "/api/trolls/view" },
        { "GET", "/api/trolls/view/guilds" },
        { "POST", "/api/trolls/view/refresh" },
        { "GET", "/api/trolls/view/shared/1001" },
        { "POST", "/api/trolls/view/shared/1001/refresh" },
        { "GET", "/api/trolls/scripts" },
        { "GET", "/api/trolls/scripts/1001" },
        { "PUT", "/api/trolls/scripts" },
        { "GET", "/api/groups" },
        { "POST", "/api/groups" },
        { "POST", "/api/groups/join" },
        { "GET", "/api/groups/shared-trolls" },
        { "GET", "/api/groups/shared-trolls/1001" },
        { "GET", "/api/groups/00000000-0000-0000-0000-000000000001/profiles" },
        { "GET", "/api/groups/00000000-0000-0000-0000-000000000001/members" },
        { "GET", "/api/groups/00000000-0000-0000-0000-000000000001/invitations" },
        { "POST", "/api/groups/00000000-0000-0000-0000-000000000001/invitations" },
        { "DELETE", "/api/groups/00000000-0000-0000-0000-000000000001/invitations/00000000-0000-0000-0000-000000000002" },
        { "DELETE", "/api/groups/00000000-0000-0000-0000-000000000001/members/00000000-0000-0000-0000-000000000002" },
        { "DELETE", "/api/groups/00000000-0000-0000-0000-000000000001/leave" },
        { "PATCH", "/api/groups/00000000-0000-0000-0000-000000000001/members/00000000-0000-0000-0000-000000000002/role" },
        { "PATCH", "/api/groups/00000000-0000-0000-0000-000000000001" },
        { "DELETE", "/api/groups/00000000-0000-0000-0000-000000000001" },
        { "POST", "/api/groups/00000000-0000-0000-0000-000000000001/transfer-ownership" },
        { "GET", "/api/groups/hunting" },
        { "POST", "/api/groups/hunting" },
        { "PUT", "/api/groups/hunting/00000000-0000-0000-0000-000000000001" },
        { "DELETE", "/api/groups/hunting/00000000-0000-0000-0000-000000000001" },
        { "GET", "/api/groups/favorite" },
        { "PUT", "/api/groups/favorite" },
        { "DELETE", "/api/groups/favorite" }
    };

    [Theory]
    [MemberData(nameof(ProtectedRoutes))]
    public async Task Protected_route_rejects_anonymous_requests(string method, string url)
    {
        using var response = await ApiTestHelpers.SendAsync(Client, new HttpMethod(method), url, null, CancellationToken, new { });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
