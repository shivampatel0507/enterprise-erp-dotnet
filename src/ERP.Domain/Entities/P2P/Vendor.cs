using ERP.Domain.Common;

namespace ERP.Domain.Entities.P2P;

public class Vendor : BaseEntity<int>
{
    public string VendorCode { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public string PaymentTerms { get; set; } = "Net30";
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
    public ICollection<GoodsReceiptNote> GoodsReceiptNotes { get; set; } = new List<GoodsReceiptNote>();
    public ICollection<AccountsPayableInvoice> APInvoices { get; set; } = new List<AccountsPayableInvoice>();
}
