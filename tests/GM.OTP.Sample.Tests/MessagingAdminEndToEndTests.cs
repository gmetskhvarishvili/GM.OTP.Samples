using System.Net;
using GM.Messaging.Persistence.Protection;
using GM.OTP.Sample.Persistence.Context;
using GM.Testing.AspNetCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace GM.OTP.Sample.Tests;

/// <summary>
/// End-to-end tests for GM.Messaging's admin endpoints (<c>MapGMMessagingAdmin</c>) on the API. The sample has no login,
/// so they're open (<c>AllowAnonymous</c>): a request without credentials reads the backlog and dead letters of OTP's
/// outbox and of the inbox the consumer worker fills. Requires PostgreSQL; no-ops if it isn't reachable.
/// </summary>
public sealed class MessagingAdminEndToEndTests : IAsyncLifetime
{
    private readonly GmWebApplicationFactory<Program> _factory = new();
    private bool _infraReady;

    public async Task InitializeAsync()
    {
        try
        {
            // Starting the host runs the API's migrations; if the database still can't be reached, Postgres isn't up.
            using var scope = _factory.Services.CreateScope();
            _infraReady = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.CanConnectAsync();
        }
        catch
        {
            _infraReady = false; // Postgres unavailable — tests will no-op.
        }
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Theory]
    [InlineData("/admin/messaging/outbox")]
    [InlineData("/admin/messaging/inbox")]
    public async Task Backlog_IsOpenWithoutCredentials(string path)
    {
        if (!_infraReady) return;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("\"pending\"", body, StringComparison.Ordinal);
        Assert.Contains("\"deadLettered\"", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("/admin/messaging/outbox/dead-letters")]
    [InlineData("/admin/messaging/inbox/dead-letters")]
    public async Task DeadLetters_AreOpenWithoutCredentials(string path)
    {
        if (!_infraReady) return;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri(path, UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public void SubjectKeys_AreSetUpFromConfiguration()
    {
        if (!_infraReady) return;

        // ConnectionStrings:SubjectKeys points at the subject_keys database shared with GM.Identity, so AddGMOutbox
        // registers the per-person key store (and /admin/messaging/subject-keys).
        Assert.NotNull(_factory.Services.GetService<ISubjectKeyStore>());
    }

    [Fact]
    public async Task Readiness_ChecksTheDatabase()
    {
        if (!_infraReady) return;
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("gm:database", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }
}
