using DormHub.Application.Features.Utilities.Queries;
using MediatR;
using DormHub.Api.Contracts;
using DormHub.Application.Billing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

/// <summary>FR-02.4: configure the progressive electricity and water tariffs.</summary>
[ApiController]
[Route("api/v1/tariff-rates")]
[Produces("application/json")]
public class TariffRatesController(ISender sender) : ControllerBase
{
    [HttpGet]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(IReadOnlyList<TariffDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TariffDto>>> List([FromQuery] string? utilityType, CancellationToken ct) =>
        Ok(await sender.Send(new GetTariffRatesQuery(utilityType), ct));

    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ProducesResponseType(typeof(TariffDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]    // INVALID_TARIFF
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]      // DUPLICATE_TARIFF
    public async Task<ActionResult<TariffDto>> Create(CreateTariffRequest request, CancellationToken ct)
    {
        var created = await sender.Send(request.ToCommand(), ct);
        return Created("/api/v1/tariff-rates", created);
    }
}
