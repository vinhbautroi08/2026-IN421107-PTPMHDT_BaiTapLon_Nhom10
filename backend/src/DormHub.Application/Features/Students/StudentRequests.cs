using DormHub.Application.Common;
using DormHub.Application.Features.Catalog;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.Students;

public sealed record StudentDto(Guid Id, string StudentCode, string FullName, GenderType Gender,
    string Faculty, string Phone);

public sealed record CreateStudentCommand(Guid UserId, string StudentCode, string FullName, GenderType Gender,
    string Faculty, string Phone, string Cccd) : IRequest<Guid>;

public sealed record GetStudentsQuery(string? Search = null, int Page = 1, int PageSize = 10)
    : IRequest<PagedResult<StudentDto>>;

public sealed class CreateStudentCommandValidator : AbstractValidator<CreateStudentCommand>
{
    public CreateStudentCommandValidator()
    {
        RuleFor(x => x.StudentCode).NotEmpty().MaximumLength(20);
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Gender).IsInEnum();
        RuleFor(x => x.Faculty).NotEmpty();
        RuleFor(x => x.Phone).NotEmpty().Matches(@"^0\d{9}$");
        RuleFor(x => x.Cccd).NotEmpty().Matches(@"^\d{12}$");
    }
}

public sealed class GetStudentsQueryValidator : AbstractValidator<GetStudentsQuery>
{
    public GetStudentsQueryValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public sealed class CreateStudentCommandHandler(ICatalogRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateStudentCommand, Guid>
{
    public async Task<Guid> Handle(CreateStudentCommand request, CancellationToken ct)
    {
        var code = request.StudentCode.Trim();
        if (await repository.StudentCodeExistsAsync(code, ct))
            throw new DomainException("STUDENT_CODE_EXISTS", "Student code already exists.", ErrorKind.Conflict);

        var student = Student.Create(code, request.FullName.Trim(), request.Gender,
            request.Faculty.Trim(), request.Phone, request.Cccd);
        student.LinkUser(request.UserId);
        repository.Add(student);
        await unitOfWork.SaveChangesAsync(ct);
        return student.Id;
    }
}

public sealed class GetStudentsQueryHandler(ICatalogRepository repository)
    : IRequestHandler<GetStudentsQuery, PagedResult<StudentDto>>
{
    public Task<PagedResult<StudentDto>> Handle(GetStudentsQuery request, CancellationToken ct) =>
        repository.ListStudentsAsync(request, ct);
}
