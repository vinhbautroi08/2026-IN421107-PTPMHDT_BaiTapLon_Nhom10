// HỢP ĐỒNG TÍCH HỢP với module của Diệp: sau khi lưu thay đổi hợp đồng, gọi IPublisher.Publish(...)
// bên trong cùng transaction. Nếu Diệp đã có các event này thì xóa file và dùng bản của Diệp.
using MediatR;

namespace DormHub.Application.Features.Contracts;

public record ContractCreatedEvent(Guid ContractId, DateOnly EndDate) : INotification;
public record ContractRenewedEvent(Guid ContractId, DateOnly NewEndDate) : INotification;
public record ContractTerminatedEvent(Guid ContractId) : INotification; // dùng cho cả Expired
public record ContractRoomTransferredEvent(Guid ContractId, DateOnly EndDate) : INotification;
