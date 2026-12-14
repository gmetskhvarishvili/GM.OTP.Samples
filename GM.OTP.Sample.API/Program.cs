using GM.API.Startup;
using GM.Messaging.AspNetCore;
using GM.Messaging.Persistence;
using GM.OTP;
using GM.OTP.Sample.Domain.BoundedContext.MessagingBoundedContext.InboxMessageAggregate;
using GM.OTP.Sample.Infrastructure;
using GM.OTP.Sample.Persistence;
using GM.OTP.Sample.Persistence.Context;
using Microsoft.EntityFrameworkCore;

var builder = ProgramExtension.CreateGMBuilder(args);

builder.Services.ConfigureGMServices(
    builder.Configuration,
    "policyName",
    "SwaggerDocOptions");

builder.Services.AddGMOtp();

builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddInfrastructure(builder.Configuration);

// The inbox the consumer worker fills and the background worker drains is in this database too. Registering it here
// adds /admin/messaging/inbox (backlog, dead letters, requeue, purge) next to the outbox endpoints.
builder.Services.AddGMInbox<InboxMessage, ApplicationDbContext>();

var app = builder.Build();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// UseGMServices also maps the health endpoints (GM.HealthChecks): /health/live runs only the self-check, so liveness
// doesn't depend on downstream services; /health/ready and /health/startup run the dependency checks, here the
// database check that AddInfrastructure registers.
app.UseGMServices();
// GM.Messaging's admin endpoints under /admin/messaging: the outbox and inbox (backlog, dead letters, requeue, purge)
// and subject keys (re-wrap, forget a person). The sample has no login, so they're open; a real service passes its own
// policy: admin.AuthorizationPolicy = "your-policy".
app.MapGMMessagingAdmin(admin => admin.AllowAnonymous = true);

using (var scope = app.Services.CreateScope())
{
    try
    {
        var context = scope.ServiceProvider.GetService<ApplicationDbContext>();
        if (context != null)
        {
            if ((await context.Database.GetPendingMigrationsAsync()).Any())
            {
                await context.Database.MigrateAsync();
            }

            var logger = scope.ServiceProvider.GetService<ILogger<ApplicationDbContextSeed>>();
            if (logger != null)
                await ApplicationDbContextSeed.SeedAsync(context, logger);
        }
    }
    catch (Exception ex)
    {
        var logger = app.Services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "An error occurred while migrating or initializing the database.");
    }
}

await app.RunAsync();

// Exposes the implicit top-level Program class to the test project (GmWebApplicationFactory<Program>).
public partial class Program;
