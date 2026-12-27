using DormHub.Application.Billing;
using FluentValidation;

namespace DormHub.Application.Features.Utilities.Commands;

public sealed class RecordMeterReadingCommandValidator : AbstractValidator<RecordMeterReadingCommand>
{
    public RecordMeterReadingCommandValidator()
    {
        RuleFor(x => x.RoomId).NotEmpty();
        RuleFor(x => x.BillingMonth).NotEmpty();
        RuleFor(x => x.ElectricNewIndex).GreaterThanOrEqualTo(0);
        RuleFor(x => x.WaterNewIndex).GreaterThanOrEqualTo(0);
    }
}

public sealed class GenerateUtilityBillsCommandValidator : AbstractValidator<GenerateBillCommand>
{
    public GenerateUtilityBillsCommandValidator()
    {
        RuleFor(x => x.RoomId).NotEmpty();
        RuleFor(x => x.BillingMonth).NotEmpty();
    }
}

public sealed class RecordPaymentCommandValidator : AbstractValidator<RecordPaymentCommand>
{
    public RecordPaymentCommandValidator()
    {
        RuleFor(x => x.BillId).NotEmpty();
        RuleFor(x => x.StudentId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Method).NotEmpty();
    }
}
