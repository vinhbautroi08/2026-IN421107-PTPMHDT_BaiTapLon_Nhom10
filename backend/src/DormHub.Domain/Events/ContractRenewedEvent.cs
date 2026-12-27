using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Common;

namespace DormHub.Domain.Events;

public sealed record ContractRenewedEvent(Guid ContractId, DateOnly NewEndDate) : IDomainEvent;
