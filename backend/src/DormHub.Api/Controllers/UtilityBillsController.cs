using DormHub.Application.Features.Utilities.Queries;
using MediatR;
using DormHub.Api.Contracts;
using DormHub.Application.Billing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DormHub.Api.Controllers;

/// <summary>FR-04: meter readings, bills, payments and PDF receipts. Business errors become RFC 7807 responses via TV1's middleware.</summary>
[ApiController]
[Route("api/v1")]
[Produces("application/json")]
public class UtilityBillsController(ISender sender) : ControllerBase
{
    /// <summary>FR-04.1 Record the monthly electricity and water meter reading of a room.</summary>
    [HttpPost("utility-readings")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(MeterReadingResult), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]    // INVALID_METER_READING, DUPLICATE_BILL_PERIOD
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MeterReadingResult>> RecordReading(RecordMeterReadingRequest request, CancellationToken ct)
    {
        var result = await sender.Send(request.ToCommand(), ct);
        return Created($"/api/v1/utility-readings/{result.Id}", result);
    }

    /// <summary>FR-04.2 Generate the bill of a room for a month: tiered pricing and a split between students by days stayed.</summary>
    [HttpPost("utility-bills/generate")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(UtilityBillDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]    // DUPLICATE_BILL_PERIOD
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]      // METER_READING_NOT_FOUND
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]   // NO_ACTIVE_RESIDENTS, TARIFF_NOT_CONFIGURED
    public async Task<ActionResult<UtilityBillDto>> Generate(GenerateBillRequest request, CancellationToken ct)
    {
        var bill = await sender.Send(request.ToCommand(), ct);
        return Created($"/api/v1/utility-bills/{bill.Id}", bill);
    }

    /// <summary>View a bill. A student only sees bills in which they have a share (anti-IDOR).</summary>
    [HttpGet("utility-bills/{id:guid}")]
    [Authorize(Roles = "Admin,Manager,Student")]
    [ProducesResponseType(typeof(UtilityBillDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UtilityBillDto>> Get(Guid id, CancellationToken ct) =>
        Ok(await sender.Send(new GetUtilityBillByIdQuery(id), ct));

    /// <summary>FR-04.3 Confirm a payment (cash or bank transfer, partial or full) of one student.</summary>
    [HttpPost("utility-bills/{id:guid}/payments")]
    [Authorize(Roles = "Admin,Manager")]
    [ProducesResponseType(typeof(PaymentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]    // INVALID_PAYMENT, PAYMENT_EXCEEDS_BALANCE
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]      // BILL_ALREADY_PAID
    public async Task<ActionResult<PaymentResult>> RecordPayment(Guid id, RecordPaymentRequest request, CancellationToken ct) =>
        Ok(await sender.Send(request.ToCommand() with { BillId = id }, ct));

    /// <summary>FR-04.3 Download the PDF receipt (available when the bill is fully paid).</summary>
    [HttpGet("utility-bills/{id:guid}/receipt-pdf")]
    [Authorize(Roles = "Admin,Manager,Student")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DownloadReceipt(Guid id, CancellationToken ct)
    {
        var pdf = await sender.Send(new GetBillReceiptPdfQuery(id), ct);
        return File(pdf, "application/pdf", $"receipt-{id}.pdf");
    }

    [HttpGet("utility-readings")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> ListReadings([FromQuery] Guid? roomId, [FromQuery] string? billingMonth, CancellationToken ct) =>
        Ok(await sender.Send(new GetMeterReadingsQuery(roomId, billingMonth), ct));

    [HttpGet("utility-bills")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> ListBills([FromQuery] Guid? roomId, [FromQuery] string? billingMonth, CancellationToken ct) =>
        Ok(await sender.Send(new GetUtilityBillsQuery(roomId, billingMonth), ct));

    [HttpGet("utility-bills/my")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> MyBills(CancellationToken ct) =>
        Ok(await sender.Send(new GetMyUtilityBillsQuery(), ct));
}
