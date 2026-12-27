using DormHub.Application.Billing;
using MediatR;

namespace DormHub.Application.Features.Utilities.Commands;

public sealed class RecordMeterReadingCommandHandler(MeterReadingService service)
    : IRequestHandler<RecordMeterReadingCommand, MeterReadingResult>
{
    public Task<MeterReadingResult> Handle(RecordMeterReadingCommand request, CancellationToken ct) =>
        service.RecordAsync(request, ct);
}

public sealed class GenerateUtilityBillsCommandHandler(UtilityBillingService service)
    : IRequestHandler<GenerateBillCommand, UtilityBillDto>
{
    public Task<UtilityBillDto> Handle(GenerateBillCommand request, CancellationToken ct) =>
        service.GenerateAsync(request, ct);
}

public sealed class RecordPaymentCommandHandler(UtilityBillingService service)
    : IRequestHandler<RecordPaymentCommand, PaymentResult>
{
    public Task<PaymentResult> Handle(RecordPaymentCommand request, CancellationToken ct) =>
        service.RecordPaymentAsync(request.BillId, request, ct);
}

public sealed class UpsertTariffRateCommandHandler(TariffService service)
    : IRequestHandler<CreateTariffCommand, TariffDto>
{
    public Task<TariffDto> Handle(CreateTariffCommand request, CancellationToken ct) =>
        service.CreateAsync(request, ct);
}
