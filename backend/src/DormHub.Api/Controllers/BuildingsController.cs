using DormHub.Application.Features.Buildings;
using DormHub.Application.Features.Catalog;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

[ApiController, Route("api/v1/buildings"), Authorize(Roles = "Admin,Manager,Student")]
public sealed class BuildingsController(ISender sender) : ControllerBase
{
    private const string Staff = "Admin,Manager";

    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct) => Ok(await sender.Send(new GetBuildingsQuery(), ct));

    [HttpPost, Authorize(Roles = Staff)]
    public async Task<IActionResult> Create(CreateBuildingCommand command, CancellationToken ct) =>
        Ok(await sender.Send(command, ct));

    [HttpPut("{id:guid}"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Update(Guid id, UpdateBuildingCommand command, CancellationToken ct)
    {
        await sender.Send(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}"), Authorize(Roles = Staff)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteBuildingCommand(id), ct);
        return NoContent();
    }
}
