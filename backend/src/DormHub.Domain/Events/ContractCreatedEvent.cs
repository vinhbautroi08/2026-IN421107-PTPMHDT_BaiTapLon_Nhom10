using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Common;

namespace DormHub.Domain.Events;

public sealed record ContractCreatedEvent(Guid ContractId, Guid StudentId, Guid RoomId, DateOnly EndDate)
    : IDomainEvent;
