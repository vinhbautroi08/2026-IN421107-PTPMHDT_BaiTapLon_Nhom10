namespace DormHub.Domain.Billing;

public enum UtilityType
{
    Electric = 1,
    Water = 2
}

public enum BillStatus
{
    Unpaid = 1,
    PartiallyPaid = 2,
    Overdue = 3,
    Paid = 4
}

public enum PaymentMethod
{
    Cash = 1,
    BankTransfer = 2
}