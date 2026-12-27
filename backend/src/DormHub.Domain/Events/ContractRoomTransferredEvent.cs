using DormHub.Domain.Common;

namespace DormHub.Domain.Events;

public sealed record ContractRoomTransferredEvent(Guid ContractId, Guid NewRoomId, DateOnly EndDate)
    : IDomainEvent;