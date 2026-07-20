using ERP.Domain.Common;
using ERP.Domain.Entities.O2C;

namespace ERP.Domain.Entities.P2P;

public class GoodsReceiptDetail : BaseEntity<int>
{
    public int GRNId { get; set; }
    public int PODetailId { get; set; }
    public int ItemId { get; set; }
    public int QuantityReceived { get; set; }
    public int QuantityAccepted { get; set; }
    public int QuantityRejected { get; set; }

    // Navigation properties
    public GoodsReceiptNote GoodsReceiptNote { get; set; } = null!;
    public PurchaseOrderDetail PurchaseOrderDetail { get; set; } = null!;
    public InventoryItem InventoryItem { get; set; } = null!;
}
