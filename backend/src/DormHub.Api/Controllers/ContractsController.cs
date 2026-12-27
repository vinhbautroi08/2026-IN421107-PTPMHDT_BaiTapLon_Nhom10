using DormHub.Application.Features.Contracts;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

public sealed record TransferBody(Guid TargetRoomId);
public sealed record RenewBody(DateOnly NewEndDate);
public sealed record TerminateBody(bool Force, string? Reason);

[ApiController, Route("api/v1/contracts"), Authorize]
public sealed class ContractsController(ISender sender) : ControllerBase
{
    private const string Staff = "Admin,Manager";

    [HttpGet, Authorize(Roles = Staff)]
    public async Task<IActionResult> Get([FromQuery] GetContractsQuery query, CancellationToken ct) =>
        Ok(await sender.Send(query, ct));

    [HttpGet("me"), Authorize(Roles = "Student")]
    public async Task<IActionResult> GetMine(CancellationToken ct) =>
        Ok(await sender.Send(new GetMyActiveContractQuery(), ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        Ok(await sender.Send(new GetContractByIdQuery(id), ct));

    [HttpPost, Authorize(Roles = Staff)]
    public async Task<IActionResult> Create(CreateContractCommand command, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPost("{id:guid}/transfer"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Transfer(Guid id, TransferBody body, CancellationToken ct)
    {
        await sender.Send(new TransferRoomCommand(id, body.TargetRoomId), ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/renew"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Renew(Guid id, RenewBody body, CancellationToken ct)
    {
        await sender.Send(new RenewContractCommand(id, body.NewEndDate), ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/terminate"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Terminate(Guid id, TerminateBody body, CancellationToken ct)
    {
        await sender.Send(new TerminateContractCommand(id, body.Force, body.Reason), ct);
        return NoContent();
    }
}
