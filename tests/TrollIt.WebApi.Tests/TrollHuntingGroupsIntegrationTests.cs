using System.Net;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class TrollHuntingGroupsIntegrationTests(ApiFixture fixture) : IAsyncLifetime
{
    private const string MemberTrollNumber = "1002";
    private static readonly string[] VolatileMembers = ["id", "userId", "createdAt"];

    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetScriptCallUsageAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Get_hunting_groups_returns_the_callers_hunting_groups()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/groups/hunting", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Create_hunting_group_returns_the_new_hunting_group()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        var memberId = await ApiTestHelpers.GetUserIdAsync(Client, memberCookie, CancellationToken);
        var sharingGroupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Chasse", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, cookie, sharingGroupId, CancellationToken);
        await ApiTestHelpers.JoinGroupAsync(Client, memberCookie, invitation.InviteCode, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/groups/hunting", cookie, CancellationToken, new
        {
            name = "Chasse Création",
            sharingGroupId = (Guid?)sharingGroupId,
            trollUserIds = new[] { memberId }
        });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Update_hunting_group_replaces_its_content()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var created = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/groups/hunting", cookie, CancellationToken, new
        {
            name = "Chasse Avant Mise à jour",
            sharingGroupId = (Guid?)null,
            trollUserIds = Array.Empty<Guid>()
        });
        created.EnsureSuccessStatusCode();
        var huntingGroupId = (await created.Content.ReadFromJsonAsync<ApiTestHelpers.CreatedGroup>(CancellationToken))!.Id;

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Put, $"/api/groups/hunting/{huntingGroupId}", cookie, CancellationToken, new
        {
            name = "Chasse Mise à jour",
            sharingGroupId = (Guid?)null,
            trollUserIds = Array.Empty<Guid>()
        });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Delete_hunting_group_deletes_it()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var created = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/groups/hunting", cookie, CancellationToken, new
        {
            name = "Chasse Supprimée",
            sharingGroupId = (Guid?)null,
            trollUserIds = Array.Empty<Guid>()
        });
        created.EnsureSuccessStatusCode();
        var huntingGroupId = (await created.Content.ReadFromJsonAsync<ApiTestHelpers.CreatedGroup>(CancellationToken))!.Id;

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Delete, $"/api/groups/hunting/{huntingGroupId}", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Set_favorite_stores_the_favorite_group()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Favori", CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Put, "/api/groups/favorite", cookie, CancellationToken, new { type = "group", id = groupId });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Get_favorite_returns_the_stored_favorite()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Consulté", CancellationToken);
        using var favorite = await ApiTestHelpers.SendAsync(Client, HttpMethod.Put, "/api/groups/favorite", cookie, CancellationToken, new { type = "group", id = groupId });
        favorite.EnsureSuccessStatusCode();

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/groups/favorite", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, "id"));
    }

    [Fact]
    public async Task Clear_favorite_removes_the_stored_favorite()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Oublié", CancellationToken);
        using var favorite = await ApiTestHelpers.SendAsync(Client, HttpMethod.Put, "/api/groups/favorite", cookie, CancellationToken, new { type = "group", id = groupId });
        favorite.EnsureSuccessStatusCode();

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Delete, "/api/groups/favorite", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }
}
