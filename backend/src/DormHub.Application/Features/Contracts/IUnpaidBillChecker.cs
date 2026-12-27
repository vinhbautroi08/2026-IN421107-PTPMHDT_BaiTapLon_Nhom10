namespace DormHub.Application.Features.Contracts;

// BR-06: module điện nước cung cấp phần hiện thực
public interface IUnpaidBillChecker
{
    Task<bool> HasUnpaidBillsAsync(Guid studentId, CancellationToken ct);
}
