using System.Net;
using System.Text.Json;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;

namespace TrollIt.WebApi.Tests;

internal static class ApiTestHelpers
{
    public const string TrollNumber = "1001";
    public const string TrollItPassword = "TrollIt-Test-2026";
    public const string RestrictedPassword = "mock";
    private const string AuthCookieName = ".TrollIt.Auth";

    /// <summary>Registers the test account (if needed), signs in and returns the auth cookie header value.</summary>
    public static Task<string> SignInAsync(HttpClient client, CancellationToken cancellationToken) =>
        SignInAsAsync(client, TrollNumber, cancellationToken);

    /// <summary>Registers the given Mountyhall troll (if needed), signs in and returns the auth cookie header value.</summary>
    public static async Task<string> SignInAsAsync(HttpClient client, string trollNumber, CancellationToken cancellationToken)
    {
        using (var register = await client.PostAsJsonAsync("/api/users/register", new
        {
            trollNumber,
            restrictedPassword = RestrictedPassword,
            password = TrollItPassword,
            passwordConfirmation = TrollItPassword
        }, cancellationToken))
        {
            if (register.StatusCode is not (HttpStatusCode.OK or HttpStatusCode.Created or HttpStatusCode.Conflict))
            {
                register.EnsureSuccessStatusCode();
            }
        }

        using var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            trollNumber,
            password = TrollItPassword
        }, cancellationToken);
        response.EnsureSuccessStatusCode();

        // The cookie is Secure, so the HTTP test client does not replay it automatically: forward it by hand.
        return response.Headers.GetValues("Set-Cookie")
            .Single(value => value.StartsWith(AuthCookieName + "=", StringComparison.Ordinal))
            .Split(';')[0];
    }

    /// <summary>Returns the id of the account that owns <paramref name="cookie"/>.</summary>
    public static async Task<Guid> GetUserIdAsync(HttpClient client, string cookie, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(client, HttpMethod.Get, "/api/users/me", cookie, cancellationToken);
        response.EnsureSuccessStatusCode();
        var user = await response.Content.ReadFromJsonAsync<CurrentUser>(cancellationToken);
        return user!.Id;
    }

    /// <summary>Sends a request, optionally authenticated with <paramref name="cookie"/> and with a JSON body.</summary>
    public static Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string url,
        string? cookie,
        CancellationToken cancellationToken,
        object? body = null)
    {
        var request = new HttpRequestMessage(method, url)
        {
            Content = body is null ? null : JsonContent.Create(body)
        };
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        return client.SendAsync(request, cancellationToken);
    }

    /// <summary>Parses the response body as JSON, or returns null when there is none.</summary>
    public static async Task<JsonNode?> ReadBodyAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var text = await response.Content.ReadAsStringAsync(cancellationToken);
        return string.IsNullOrWhiteSpace(text) ? null : JsonNode.Parse(text);
    }

    /// <summary>
    /// Captures status and JSON body for snapshots. <paramref name="volatileMembers"/> are removed at any depth
    /// because their values depend on the persistent database, generated identifiers or the current time.
    /// </summary>
    public static async Task<string> ToSnapshotAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken,
        params string[] volatileMembers)
    {
        var body = await ReadBodyAsync(response, cancellationToken);
        RemoveMembers(body, new HashSet<string>(volatileMembers));

        var snapshot = new JsonObject
        {
            ["status"] = (int)response.StatusCode,
            ["body"] = body
        };
        return snapshot.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    }

    private static void RemoveMembers(JsonNode? node, ISet<string> names)
    {
        switch (node)
        {
            case JsonObject obj:
                foreach (var name in obj.Select(property => property.Key).Where(names.Contains).ToList())
                {
                    obj.Remove(name);
                }

                foreach (var property in obj)
                {
                    RemoveMembers(property.Value, names);
                }

                break;
            case JsonArray array:
                foreach (var item in array)
                {
                    RemoveMembers(item, names);
                }

                break;
        }
    }

    /// <summary>Creates a troll group owned by the caller and returns its id.</summary>
    public static async Task<Guid> CreateGroupAsync(HttpClient client, string cookie, string name, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(client, HttpMethod.Post, "/api/groups", cookie, cancellationToken, new { name });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedGroup>(cancellationToken))!.Id;
    }

    /// <summary>Issues an invitation for a group owned by the caller.</summary>
    public static async Task<CreatedInvitation> CreateInvitationAsync(HttpClient client, string cookie, Guid groupId, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(client, HttpMethod.Post, $"/api/groups/{groupId}/invitations", cookie, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CreatedInvitation>(cancellationToken))!;
    }

    /// <summary>Joins the group identified by an invitation code with the caller's account.</summary>
    public static async Task JoinGroupAsync(HttpClient client, string cookie, string inviteCode, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(client, HttpMethod.Post, "/api/groups/join", cookie, cancellationToken, new { inviteCode });
        response.EnsureSuccessStatusCode();
    }

    /// <summary>Refreshes the caller's troll profile from the Mountyhall mock so that dependent routes have data.</summary>
    public static async Task RefreshProfileAsync(HttpClient client, string cookie, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(client, HttpMethod.Post, "/api/trolls/profile/refresh", cookie, cancellationToken, new { trollId = (int?)null });
        response.EnsureSuccessStatusCode();

        foreach (var subResource in new[] { "bonus-maluses", "flies", "equipment" })
        {
            using var subResponse = await SendAsync(client, HttpMethod.Post, $"/api/trolls/profile/{subResource}/refresh", cookie, cancellationToken, new { trollId = (int?)null });
            subResponse.EnsureSuccessStatusCode();
        }
    }

    private sealed record CurrentUser(Guid Id, [property: JsonPropertyName("trollNumber")] string Number, string DisplayName);

    internal sealed record CreatedGroup(Guid Id, string Name);

    internal sealed record CreatedInvitation(Guid Id, string InviteCode, DateTime ExpiresAt);
}
