using GM.Messaging.Persistence.Inbox;
using GM.OTP.Sample.Application.Events.Users;

namespace GM.OTP.Sample.Consumer.Worker.Handlers;

public sealed class UserPasswordUpdateInitiatedHandler(IInboxProcessor inbox, ILogger<UserPasswordUpdateInitiatedHandler> logger)
{
    public Task Handle(UserPasswordUpdateInitiatedIntegrationEvent message, CancellationToken ct)
    {
        logger.LogInformation(
            "[GM.OTP.Sample.Consumer.Worker] Password update initiated — UserId: {UserId}, Channel: {Channel}",
            message.UserId, message.Channel);

        // Ingest only: the inbox worker in GM.OTP.Sample.Worker runs GenerateOtp (purpose UpdatePassword) for this row.
        return inbox.IngestAsync(message, "GM.OTP.Sample.Consumer.Worker", ct);
    }
}
