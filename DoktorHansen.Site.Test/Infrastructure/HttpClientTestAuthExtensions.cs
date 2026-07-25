namespace DoktorHansen.Site.Test.Infrastructure;

public static class HttpClientTestAuthExtensions
{
    public static HttpClient AsAnonymous(this HttpClient client)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Auth");
        client.DefaultRequestHeaders.Remove("X-Test-User");
        client.DefaultRequestHeaders.Remove("X-Test-Roles");
        client.DefaultRequestHeaders.Add("X-Test-Auth", "off");
        return client;
    }

    public static HttpClient AsUser(this HttpClient client, string? name = "TestUser", params string[] roles)
    {
        client.DefaultRequestHeaders.Remove("X-Test-Auth");
        client.DefaultRequestHeaders.Remove("X-Test-User");
        client.DefaultRequestHeaders.Remove("X-Test-Roles");

        if (!string.IsNullOrWhiteSpace(name))
        {
            client.DefaultRequestHeaders.Add("X-Test-User", name);
        }

        if (roles is { Length: > 0 })
        {
            client.DefaultRequestHeaders.Add("X-Test-Roles", string.Join(",", roles));
        }

        return client;
    }
}
