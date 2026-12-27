using DormHub.Application.Shared;
using DormHub.Domain.Common;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Contracts;

public sealed record TransferRoomCommand(Guid ContractId, Guid TargetRoomId) : IRequest;

public sealed class TransferRoomCommandValidator : AbstractValidator<TransferRoomCommand>
{
    public TransferRoomCommandValidator()
    {
        RuleFor(x => x.ContractId).NotEmpty();
        RuleFor(x => x.TargetRoomId).NotEmpty();
    }
}

public sealed class TransferRoomCommandHandler(IContractRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<TransferRoomCommand>
{
    public async Task Handle(TransferRoomCommand request, CancellationToken ct)
    {
        var contract = await repository.GetActiveContractAsync(request.ContractId, ct);

        if (contract.RoomId == request.TargetRoomId)
            throw new DomainException("SAME_ROOM", "Student is already in this room.", ErrorKind.Conflict);

        var student = await repository.GetStudentAsync(contract.StudentId, ct)
            ?? throw new NotFoundException("STUDENT_NOT_FOUND", "Student was not found.");
        var currentRoom = await repository.GetExistingRoomAsync(contract.RoomId, ct);
        var targetRoom = await repository.GetExistingRoomAsync(request.TargetRoomId, ct);

        // BR-01, BR-04: kiểm tra phòng đích trước khi thay đổi gì khác
        targetRoom.IncrementOccupancy(student.Gender);
        currentRoom.DecrementOccupancy();
        contract.MoveToRoom(targetRoom.Id);

        // Một SaveChanges = một transaction cho cả 2 phòng và hợp đồng
        await unitOfWork.SaveChangesAsync(ct);
    }
}
