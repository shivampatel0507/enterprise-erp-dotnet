using ERP.Domain.Common;

namespace ERP.Domain.Entities.P2P;

public class GoodsReceiptNote : BaseEntity<int>
{
    public string GRNNumber { get; set; } = string.Empty;
    public int POId { get; set; }
    public int VendorId { get; set; }
    public DateTime ReceivedDate { get; set; } = DateTime.UtcNow;
    public string ReceivedBy { get; set; } = string.Empty;
    public string Status { get; set; } = "Received";

    // Navigation properties
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public Vendor Vendor { get; set; } = null!;
    public ICollection<GoodsReceiptDetail> Details { get; set; } = new List<GoodsReceiptDetail>();
}
