using System.Security.Claims;
using DormHub.Application.Common;
using DormHub.Application.Features.GatePasses;
using DormHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

public record ScanRequest(string Token, GateDirection Direction);

[ApiController]
[Route("api/v1/gate-passes")]
public class GatePassesController(ISender sender) : ControllerBase
{
    private Guid UserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpGet("my-qr"), Authorize(Roles = "Student")]
    public async Task<ActionResult<MyGatePassDto>> MyQr(CancellationToken ct) =>
        Ok(await sender.Send(new GetMyGatePassQrQuery(UserId), ct));

    [HttpPost("scan"), Authorize(Roles = "Guard")]
    public async Task<ActionResult<ScanResultDto>> Scan(ScanRequest body, CancellationToken ct) =>
        Ok(await sender.Send(new ScanGatePassQrCommand(body.Token ?? "", body.Direction, UserId), ct));

    [HttpPost("regenerate/{contractId:guid}"), Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Regenerate(Guid contractId, CancellationToken ct)
    {
        await sender.Send(new RegenerateGatePassQrCommand(contractId), ct);
        return NoContent();
    }

    [HttpGet("logs"), Authorize(Roles = "Admin,Manager,Student")]
    public async Task<ActionResult<PagedResult<GateLogDto>>> Logs(
        CancellationToken ct, [FromQuery] bool lateOnly = false, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
    {
        Guid? onlyUser = User.IsInRole("Student") ? UserId : null;
        return Ok(await sender.Send(new GetGateAccessLogsQuery(onlyUser, lateOnly, page, pageSize), ct));
    }
}
