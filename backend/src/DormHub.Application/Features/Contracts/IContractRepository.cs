using DormHub.Domain.Entities;

namespace DormHub.Application.Features.Contracts;

public interface IContractRepository
{
    Task<Student?> GetStudentAsync(Guid studentId, CancellationToken ct);
    Task<Room?> GetRoomAsync(Guid roomId, CancellationToken ct);
    Task<bool> HasActiveContractAsync(Guid studentId, CancellationToken ct);
    Task<Contract?> GetContractAsync(Guid contractId, CancellationToken ct);
    void Add(Contract contract);
}
