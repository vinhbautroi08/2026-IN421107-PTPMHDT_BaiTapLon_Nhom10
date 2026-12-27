using DormHub.Application.Common;
using DormHub.Application.Features.Contracts;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence.Repositories;

public sealed class ContractReader(DormHubDbContext db) : IContractReader
{
    public async Task<PagedResult<ContractDto>> ListAsync(GetContractsQuery query, CancellationToken ct)
    {
        var contracts = db.Contracts.AsNoTracking();
        if (query.Status is { } status) contracts = contracts.Where(x => x.Status == status);
        if (query.RoomId is { } roomId) contracts = contracts.Where(x => x.RoomId == roomId);

        var total = await contracts.CountAsync(ct);
        var page = contracts.OrderByDescending(x => x.StartDate).ThenBy(x => x.Id)
            .Skip((query.Page - 1) * query.PageSize).Take(query.PageSize);
        var items = await ToDto(page).ToListAsync(ct);
        return new PagedResult<ContractDto>(items, total, query.Page, query.PageSize);
    }

    public Task<ContractDto?> GetByIdAsync(Guid contractId, CancellationToken ct) =>
        ToDto(db.Contracts.AsNoTracking().Where(x => x.Id == contractId)).FirstOrDefaultAsync(ct)!;

    public Task<ContractDto?> GetActiveByStudentAsync(Guid studentId, CancellationToken ct) =>
        ToDto(db.Contracts.AsNoTracking()
                .Where(x => x.StudentId == studentId && x.Status == ContractStatus.Active))
            .FirstOrDefaultAsync(ct)!;

    private IQueryable<ContractDto> ToDto(IQueryable<Contract> contracts) =>
        from c in contracts
        join s in db.Students on c.StudentId equals s.Id
        join r in db.Rooms on c.RoomId equals r.Id
        select new ContractDto(c.Id, c.ContractCode, s.Id, s.StudentCode, s.FullName, r.Id, r.RoomNumber,
            c.StartDate, c.EndDate, c.DepositAmount, c.Status);
}
