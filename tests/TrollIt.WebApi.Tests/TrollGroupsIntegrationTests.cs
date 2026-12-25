using System.Net;
using System.Net.Http.Json;

namespace TrollIt.WebApi.Tests;

[Collection(ApiCollection.Name)]
public sealed class TrollGroupsIntegrationTests(ApiFixture fixture) : IAsyncLifetime
{
    private const string MemberTrollNumber = "1002";
    private static readonly string[] VolatileMembers = ["id", "userId", "inviteCode", "createdAt", "expiresAt", "retrievedAt", "fliesRetrievedAt", "equipmentRetrievedAt"];

    private HttpClient Client => fixture.ApiClient;
    private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await fixture.ResetScriptCallUsageAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Create_group_returns_the_new_group()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/groups", cookie, CancellationToken, new { name = "Clan Création" });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Get_my_groups_lists_the_created_group()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Liste", CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/groups", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var groups = await response.Content.ReadFromJsonAsync<List<ApiTestHelpers.CreatedGroup>>(CancellationToken);
        Assert.Contains(groups!, group => group.Id == groupId);
    }

    [Fact]
    public async Task Create_invitation_returns_an_invite_code()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Invitation", CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, $"/api/groups/{groupId}/invitations", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Get_invitations_lists_the_pending_invitations()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Invitations", CancellationToken);
        await ApiTestHelpers.CreateInvitationAsync(Client, cookie, groupId, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, $"/api/groups/{groupId}/invitations", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Delete_invitation_revokes_it()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Révocation", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, cookie, groupId, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Delete, $"/api/groups/{groupId}/invitations/{invitation.Id}", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Join_group_with_an_invite_code_adds_the_member()
    {
        var ownerCookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, ownerCookie, "Clan Adhésion", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, ownerCookie, groupId, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, "/api/groups/join", memberCookie, CancellationToken, new { inviteCode = invitation.InviteCode });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Get_members_lists_the_group_members()
    {
        var ownerCookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, ownerCookie, "Clan Membres", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, ownerCookie, groupId, CancellationToken);
        await ApiTestHelpers.JoinGroupAsync(Client, memberCookie, invitation.InviteCode, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, $"/api/groups/{groupId}/members", ownerCookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Remove_member_removes_them_from_the_group()
    {
        var ownerCookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, ownerCookie, "Clan Exclusion", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, ownerCookie, groupId, CancellationToken);
        await ApiTestHelpers.JoinGroupAsync(Client, memberCookie, invitation.InviteCode, CancellationToken);
        var memberId = await ApiTestHelpers.GetUserIdAsync(Client, memberCookie, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Delete, $"/api/groups/{groupId}/members/{memberId}", ownerCookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Leave_group_removes_the_caller_from_the_group()
    {
        var ownerCookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, ownerCookie, "Clan Départ", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, ownerCookie, groupId, CancellationToken);
        await ApiTestHelpers.JoinGroupAsync(Client, memberCookie, invitation.InviteCode, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Delete, $"/api/groups/{groupId}/leave", memberCookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Set_member_role_promotes_the_member_to_administrator()
    {
        var ownerCookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, ownerCookie, "Clan Rôles", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, ownerCookie, groupId, CancellationToken);
        await ApiTestHelpers.JoinGroupAsync(Client, memberCookie, invitation.InviteCode, CancellationToken);
        var memberId = await ApiTestHelpers.GetUserIdAsync(Client, memberCookie, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Patch, $"/api/groups/{groupId}/members/{memberId}/role", ownerCookie, CancellationToken, new { role = "administrator" });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Rename_group_updates_its_name()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Avant Renommage", CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Patch, $"/api/groups/{groupId}", cookie, CancellationToken, new { name = "Clan Renommé" });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Delete_group_deletes_it()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Dissous", CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Delete, $"/api/groups/{groupId}", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Transfer_ownership_gives_the_group_to_a_member()
    {
        var ownerCookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, ownerCookie, "Clan Transmission", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, ownerCookie, groupId, CancellationToken);
        await ApiTestHelpers.JoinGroupAsync(Client, memberCookie, invitation.InviteCode, CancellationToken);
        var memberId = await ApiTestHelpers.GetUserIdAsync(Client, memberCookie, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Post, $"/api/groups/{groupId}/transfer-ownership", ownerCookie, CancellationToken, new { newOwnerUserId = memberId });

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken));
    }

    [Fact]
    public async Task Get_group_profiles_returns_the_members_profiles()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        await ApiTestHelpers.RefreshProfileAsync(Client, cookie, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, cookie, "Clan Profils", CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, $"/api/groups/{groupId}/profiles", cookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }

    [Fact]
    public async Task Get_shared_trolls_is_available_to_the_caller()
    {
        var cookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/groups/shared-trolls", cookie, CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Get_shared_troll_returns_a_troll_shared_with_the_caller()
    {
        var ownerCookie = await ApiTestHelpers.SignInAsync(Client, CancellationToken);
        var memberCookie = await ApiTestHelpers.SignInAsAsync(Client, MemberTrollNumber, CancellationToken);
        await ApiTestHelpers.RefreshProfileAsync(Client, ownerCookie, CancellationToken);
        var groupId = await ApiTestHelpers.CreateGroupAsync(Client, ownerCookie, "Clan Partage", CancellationToken);
        var invitation = await ApiTestHelpers.CreateInvitationAsync(Client, ownerCookie, groupId, CancellationToken);
        await ApiTestHelpers.JoinGroupAsync(Client, memberCookie, invitation.InviteCode, CancellationToken);

        using var response = await ApiTestHelpers.SendAsync(Client, HttpMethod.Get, "/api/groups/shared-trolls/1001", memberCookie, CancellationToken);

        await VerifyJson(await ApiTestHelpers.ToSnapshotAsync(response, CancellationToken, VolatileMembers));
    }
}
