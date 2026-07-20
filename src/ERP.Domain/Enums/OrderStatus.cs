namespace ERP.Domain.Enums;

public enum OrderStatus
{
    Draft = 1,
    Submitted = 2,
    InventoryAllocated = 3,
    Invoiced = 4,
    Paid = 5,
    Completed = 6,
    Cancelled = 7
}
