using ERP.Domain.Common;

namespace ERP.Domain.Entities.O2C;

public class SalesOrderDetail : BaseEntity<int>
{
    public int OrderId { get; set; }
    public int ItemId { get; set; }
    public int QuantityOrdered { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }

    // Navigation properties
    public SalesOrder SalesOrder { get; set; } = null!;
    public InventoryItem InventoryItem { get; set; } = null!;
}
