using GM.Messaging.Persistence.Configuration;
using GM.OTP.Sample.Domain.BoundedContext.MessagingBoundedContext.InboxMessageAggregate;

namespace GM.OTP.Sample.Persistence.Configuration;

public sealed class InboxMessageConfiguration() : InboxMessageConfiguration<InboxMessage>("messaging");
