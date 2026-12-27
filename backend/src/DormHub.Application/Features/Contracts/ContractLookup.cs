using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;

namespace DormHub.Application.Features.Contracts;

internal static class ContractLookup
{
    public static async Task<Contract> GetActiveContractAsync(
        this IContractRepository repository, Guid contractId, CancellationToken ct)
    {
        var contract = await repository.GetContractAsync(contractId, ct)
            ?? throw new NotFoundException("CONTRACT_NOT_FOUND", "Contract was not found.");

        if (contract.Status != ContractStatus.Active)
            throw new DomainException("CONTRACT_NOT_ACTIVE", "Contract is not active.", ErrorKind.Conflict);

        return contract;
    }

    public static async Task<Room> GetExistingRoomAsync(
        this IContractRepository repository, Guid roomId, CancellationToken ct) =>
        await repository.GetRoomAsync(roomId, ct)
            ?? throw new NotFoundException("ROOM_NOT_FOUND", "Room was not found.");
}
