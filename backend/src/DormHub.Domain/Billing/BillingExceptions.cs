using DormHub.Domain.Common;

namespace DormHub.Domain.Billing;

// BR-05 (400 Bad Request)
public sealed class InvalidMeterReadingException(string message)
    : DomainException("INVALID_METER_READING", message, ErrorKind.BadRequest);

// BR-05 (400 Bad Request)
public sealed class DuplicateBillPeriodException(string message)
    : DomainException("DUPLICATE_BILL_PERIOD", message, ErrorKind.BadRequest);

public sealed class InvalidBillingMonthException(string message)
    : DomainException("INVALID_BILLING_MONTH", message, ErrorKind.BadRequest);      // 400

public sealed class InvalidTariffException(string message)
    : DomainException("INVALID_TARIFF", message, ErrorKind.BadRequest);             // 400

public sealed class DuplicateTariffException(string message)
    : DomainException("DUPLICATE_TARIFF", message, ErrorKind.Conflict);             // 409

public sealed class TariffNotConfiguredException(string message)
    : DomainException("TARIFF_NOT_CONFIGURED", message, ErrorKind.Unprocessable);   // 422

public sealed class NoActiveResidentsException(string message)
    : DomainException("NO_ACTIVE_RESIDENTS", message, ErrorKind.Unprocessable);     // 422

public sealed class InvalidPaymentException(string message)
    : DomainException("INVALID_PAYMENT", message, ErrorKind.BadRequest);            // 400

public sealed class PaymentExceedsBalanceException(string message)
    : DomainException("PAYMENT_EXCEEDS_BALANCE", message, ErrorKind.BadRequest);    // 400

public sealed class BillAlreadyPaidException(string message)
    : DomainException("BILL_ALREADY_PAID", message, ErrorKind.Conflict);            // 409

public sealed class StudentNotInBillException(string message)
    : DomainException("STUDENT_NOT_IN_BILL", message, ErrorKind.Unprocessable);     // 422