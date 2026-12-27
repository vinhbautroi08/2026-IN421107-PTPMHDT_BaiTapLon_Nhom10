using DormHub.Application.Features.Contracts;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence.Repositories;

public sealed class ContractRepository(DormHubDbContext db) : IContractRepository
{
    public Task<Student?> GetStudentAsync(Guid studentId, CancellationToken ct) =>
        db.Students.FirstOrDefaultAsync(x => x.Id == studentId, ct);

    public Task<Room?> GetRoomAsync(Guid roomId, CancellationToken ct) =>
        db.Rooms.FirstOrDefaultAsync(x => x.Id == roomId, ct);

    public Task<bool> HasActiveContractAsync(Guid studentId, CancellationToken ct) =>
        db.Contracts.AnyAsync(x => x.StudentId == studentId && x.Status == ContractStatus.Active, ct);

    public Task<Contract?> GetContractAsync(Guid contractId, CancellationToken ct) =>
        db.Contracts.FirstOrDefaultAsync(x => x.Id == contractId, ct);

    public void Add(Contract contract) => db.Contracts.Add(contract);
}
