using GM.EntityFramework.Persistence.Repositories;
using GM.OTP.Sample.Domain.BoundedContext.MessagingBoundedContext.OutboxMessageAggregate;
using GM.OTP.Sample.Domain.BoundedContext.MessagingBoundedContext.OutboxMessageAggregate.Interfaces;
using GM.OTP.Sample.Persistence.Context;

namespace GM.OTP.Sample.Persistence.Repositories;

public sealed class OutboxMessageRepository(ApplicationDbContext context)
    : GenericRepository<OutboxMessage, ApplicationDbContext>(context), IOutboxMessageRepository;
