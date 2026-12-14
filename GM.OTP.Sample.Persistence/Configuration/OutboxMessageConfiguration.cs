using GM.Messaging.Persistence.Configuration;
using GM.OTP.Sample.Domain.BoundedContext.MessagingBoundedContext.OutboxMessageAggregate;

namespace GM.OTP.Sample.Persistence.Configuration;

public sealed class OutboxMessageConfiguration() : GMOutboxMessageConfiguration<OutboxMessage>("messaging");
