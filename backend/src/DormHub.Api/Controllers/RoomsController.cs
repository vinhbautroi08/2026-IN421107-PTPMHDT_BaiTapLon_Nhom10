using DormHub.Application.Features.Rooms;
using DormHub.Domain.Enums;
using DormHub.Application.Features.Catalog;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

public sealed record RoomStatusBody(RoomStatus Status);

[ApiController, Route("api/v1/rooms"), Authorize(Roles = "Admin,Manager,Student")]
public sealed class RoomsController(ISender sender) : ControllerBase
{
    private const string Staff = "Admin,Manager";

    [HttpGet("available")]
    public async Task<IActionResult> GetAvailable([FromQuery] GetAvailableRoomsQuery query, CancellationToken ct) =>
        Ok(await sender.Send(query, ct));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct) =>
        Ok(await sender.Send(new GetRoomDetailQuery(id), ct));

    [HttpPost, Authorize(Roles = Staff)]
    public async Task<IActionResult> Create(CreateRoomCommand command, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPut("{id:guid}"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Update(Guid id, UpdateRoomCommand command, CancellationToken ct)
    {
        await sender.Send(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/status"), Authorize(Roles = Staff)]
    public async Task<IActionResult> UpdateStatus(Guid id, RoomStatusBody body, CancellationToken ct)
    {
        await sender.Send(new UpdateRoomStatusCommand(id, body.Status), ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteRoomCommand(id), ct);
        return NoContent();
    }
}
