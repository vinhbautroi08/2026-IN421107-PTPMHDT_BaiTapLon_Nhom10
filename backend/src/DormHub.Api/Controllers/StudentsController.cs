using DormHub.Application.Features.Students;
using DormHub.Application.Features.Catalog;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/students"), Authorize(Roles = "Admin,Manager")]
public sealed class StudentsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] GetStudentsQuery query, CancellationToken ct) =>
        Ok(await sender.Send(query, ct));

    [HttpPost]
    public async Task<IActionResult> Create(CreateStudentCommand command, CancellationToken ct) =>
        Ok(await sender.Send(command, ct));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateStudentCommand command, CancellationToken ct)
    {
        await sender.Send(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteStudentCommand(id), ct);
        return NoContent();
    }
}
