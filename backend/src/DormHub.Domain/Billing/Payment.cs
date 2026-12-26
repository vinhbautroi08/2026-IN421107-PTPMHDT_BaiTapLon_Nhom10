namespace DormHub.Domain.Billing;

/// <summary>One confirmed payment of a student towards their share of a bill.</summary>
public class Payment
{
    public Guid Id { get; private set; }
    public Guid UtilityBillId { get; private set; }
    public Guid StudentBillShareId { get; private set; }
    public Guid StudentId { get; private set; }
    public decimal Amount { get; private set; }
    public PaymentMethod Method { get; private set; }
    public string? TransactionCode { get; private set; }
    public DateTime PaidAt { get; private set; }
    public string ReceiptNo { get; private set; } = string.Empty;
    public Guid ReceivedByUserId { get; private set; }

    private Payment() { }   // required by the ORM

    internal static Payment Create(
        Guid billId, Guid shareId, Guid studentId, decimal amount, PaymentMethod method,
        string? transactionCode, Guid receivedByUserId, DateTime paidAtUtc)
    {
        if (amount <= 0)
            throw new InvalidPaymentException("Payment amount must be greater than zero.");
        if (decimal.Truncate(amount) != amount)
            throw new InvalidPaymentException("Payment amount must be a whole number of VND.");
        if (method == PaymentMethod.BankTransfer && string.IsNullOrWhiteSpace(transactionCode))
            throw new InvalidPaymentException("A transaction code is required for bank transfers.");

        var id = Guid.NewGuid();
        return new Payment
        {
            Id = id,
            UtilityBillId = billId,
            StudentBillShareId = shareId,
            StudentId = studentId,
            Amount = amount,
            Method = method,
            TransactionCode = string.IsNullOrWhiteSpace(transactionCode) ? null : transactionCode.Trim(),
            PaidAt = paidAtUtc,
            ReceiptNo = $"RCP-{paidAtUtc:yyyyMMdd}-{id.ToString("N")[..6].ToUpperInvariant()}",
            ReceivedByUserId = receivedByUserId
        };
    }
}