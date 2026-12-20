using GM.Messaging.Domain.Events;
using Wolverine.Attributes;

namespace GM.OTP.Sample.Application.Events.Users;

// MessageIdentity must match the alias on the publisher (GM.Identity's UserPasswordUpdateInitiatedIntegrationEvent).
// Raised when a user starts a password change: generate a code under Subject (the user id, what GM.Identity
// verifies the code against) and deliver it to Destination over Channel (0 = Email, 1 = SMS, 2 = WhatsApp).
[MessageIdentity("user.password.update.initiated")]
public sealed record UserPasswordUpdateInitiatedIntegrationEvent(
    [property: SensitiveData] string Subject,
    [property: SensitiveData] string Destination,
    int Channel) : IntegrationEvent;
