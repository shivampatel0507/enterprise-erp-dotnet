using ERP.Domain.Common;
using ERP.Domain.Entities.O2C;

namespace ERP.Domain.Entities.P2P;

public class PurchaseOrderDetail : BaseEntity<int>
{
    public int POId { get; set; }
    public int ItemId { get; set; }
    public int QuantityOrdered { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }

    // Navigation properties
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public InventoryItem InventoryItem { get; set; } = null!;
}
