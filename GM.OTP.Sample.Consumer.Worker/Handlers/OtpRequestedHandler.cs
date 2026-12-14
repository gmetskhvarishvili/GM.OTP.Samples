using GM.Messaging.Persistence.Inbox;
using GM.OTP.Sample.Application.Events.Otp;

namespace GM.OTP.Sample.Consumer.Worker.Handlers;

public sealed class OtpRequestedHandler(IInboxProcessor inbox, ILogger<OtpRequestedHandler> logger)
{
    public Task Handle(OtpRequestedIntegrationEvent message, CancellationToken ct)
    {
        logger.LogInformation(
            "[GM.OTP.Sample.Consumer.Worker] OTP requested — Subject: {Subject}, Destination: {Destination}, Purpose: {Purpose}, Channel: {Channel}",
            message.Subject, message.Destination, message.Purpose, message.Channel);

        // Ingest only: the inbox worker in GM.OTP.Sample.Worker runs GenerateOtp for this row.
        return inbox.IngestAsync(message, "GM.OTP.Sample.Consumer.Worker", ct);
    }
}
