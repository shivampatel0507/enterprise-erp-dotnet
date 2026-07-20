using ERP.Domain.Common;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.P2P;

public class AccountsPayableInvoice : BaseEntity<int>
{
    public string APInvoiceNumber { get; set; } = string.Empty;
    public int POId { get; set; }
    public int GRNId { get; set; }
    public int VendorId { get; set; }
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal TotalAmount { get; set; }
    public ThreeWayMatchStatus MatchStatus { get; private set; } = ThreeWayMatchStatus.PendingMatch;
    public string PaymentStatus { get; set; } = "Unpaid";

    // Navigation properties
    public PurchaseOrder PurchaseOrder { get; set; } = null!;
    public GoodsReceiptNote GoodsReceiptNote { get; set; } = null!;
    public Vendor Vendor { get; set; } = null!;

    public void PerformThreeWayMatch(decimal poTotalAmount, decimal acceptedGoodsValue)
    {
        // 3-Way Matching Engine Logic: Compare AP Invoice Amount vs PO Amount and GRN Received Value
        var isPoAmountMatched = Math.Abs(TotalAmount - poTotalAmount) <= 0.05m;
        var isGrnMatched = Math.Abs(TotalAmount - acceptedGoodsValue) <= 0.05m;

        if (isPoAmountMatched && isGrnMatched)
        {
            MatchStatus = ThreeWayMatchStatus.MatchedSuccess;
        }
        else
        {
            MatchStatus = ThreeWayMatchStatus.VarianceHold;
        }
    }
}
