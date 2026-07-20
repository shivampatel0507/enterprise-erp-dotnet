namespace ERP.Domain.Enums;

public enum PurchaseOrderStatus
{
    Draft = 1,
    PendingApproval = 2,
    Approved = 3,
    GRNMatched = 4,
    InvoiceVerified = 5,
    Closed = 6,
    Cancelled = 7
}
