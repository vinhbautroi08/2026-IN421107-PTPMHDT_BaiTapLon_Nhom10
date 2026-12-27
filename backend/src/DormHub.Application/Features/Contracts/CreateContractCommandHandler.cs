using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using MediatR;

namespace DormHub.Application.Features.Contracts;

public sealed class CreateContractCommandHandler(IContractRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateContractCommand, Guid>
{
    public async Task<Guid> Handle(CreateContractCommand request, CancellationToken ct)
    {
        var student = await repository.GetStudentAsync(request.StudentId, ct)
            ?? throw new NotFoundException("STUDENT_NOT_FOUND", "Student was not found.");

        var room = await repository.GetRoomAsync(request.RoomId, ct)
            ?? throw new NotFoundException("ROOM_NOT_FOUND", "Room was not found.");

        // BR-02
        if (await repository.HasActiveContractAsync(student.Id, ct))
            throw new StudentAlreadyHasActiveContractException();

        // Tạo hợp đồng trước để kiểm tra thời hạn, rồi mới đổi sĩ số phòng
        var contract = Contract.Create(student.Id, room.Id,
            request.StartDate, request.EndDate, request.DepositAmount);

        // BR-01, BR-04
        room.IncrementOccupancy(student.Gender);

        repository.Add(contract);

        // Một lần lưu: hợp đồng và sĩ số phòng cùng thành công hoặc cùng thất bại
        await unitOfWork.SaveChangesAsync(ct);
        return contract.Id;
    }
}
