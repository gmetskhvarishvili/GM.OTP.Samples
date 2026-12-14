using GM.EntityFramework.Domain.Repositories;

namespace GM.OTP.Sample.Domain.BoundedContext.MessagingBoundedContext.OutboxMessageAggregate.Interfaces;

public interface IOutboxMessageRepository : IGenericRepository<OutboxMessage>;
