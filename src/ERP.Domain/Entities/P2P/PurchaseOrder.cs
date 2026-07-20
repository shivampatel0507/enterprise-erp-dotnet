using ERP.Domain.Common;
using ERP.Domain.Entities.O2C;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.P2P;

public class PurchaseOrder : BaseEntity<int>
{
    public string PONumber { get; set; } = string.Empty;
    public int VendorId { get; set; }
    public int? RequisitionId { get; set; }
    public DateTime PODate { get; set; } = DateTime.UtcNow;
    public PurchaseOrderStatus Status { get; private set; } = PurchaseOrderStatus.Draft;
    public decimal TotalAmount { get; private set; }
    public string? ApprovedBy { get; private set; }
    public DateTime? ApprovalDate { get; private set; }

    // Navigation properties
    public Vendor Vendor { get; set; } = null!;
    public PurchaseRequisition? PurchaseRequisition { get; set; }
    public ICollection<PurchaseOrderDetail> Details { get; set; } = new List<PurchaseOrderDetail>();
    public ICollection<GoodsReceiptNote> GoodsReceiptNotes { get; set; } = new List<GoodsReceiptNote>();
    public ICollection<AccountsPayableInvoice> APInvoices { get; set; } = new List<AccountsPayableInvoice>();

    public void AddDetail(int itemId, int quantity, decimal unitPrice)
    {
        if (Status != PurchaseOrderStatus.Draft)
            throw new DomainException("Cannot modify PO details once PO is no longer in Draft status.", "PO_NOT_DRAFT");

        var lineTotal = quantity * unitPrice;
        Details.Add(new PurchaseOrderDetail
        {
            ItemId = itemId,
            QuantityOrdered = quantity,
            UnitPrice = unitPrice,
            LineTotal = lineTotal
        });

        TotalAmount = Details.Sum(d => d.LineTotal);
    }

    // WORKFLOW STATE MACHINE TRANSITIONS (P2P Cycle: Requisition -> PO Approval -> GRN Matching -> Invoice Verification)

    public void SubmitForApproval()
    {
        if (Status != PurchaseOrderStatus.Draft)
            throw new DomainException($"Cannot submit PO for approval in '{Status}' status.", "INVALID_STATE_TRANSITION");

        if (!Details.Any())
            throw new DomainException("Cannot submit a Purchase Order without line details.", "EMPTY_PO");

        Status = PurchaseOrderStatus.PendingApproval;
    }

    public void Approve(string approverUsername)
    {
        if (Status != PurchaseOrderStatus.PendingApproval)
            throw new DomainException($"Cannot approve PO in '{Status}' status.", "INVALID_STATE_TRANSITION");

        ApprovedBy = approverUsername;
        ApprovalDate = DateTime.UtcNow;
        Status = PurchaseOrderStatus.Approved;
    }

    public void MatchGRN()
    {
        if (Status != PurchaseOrderStatus.Approved)
            throw new DomainException($"Cannot record Goods Receipt Note matching for PO in '{Status}' status. PO must be Approved first.", "INVALID_STATE_TRANSITION");

        Status = PurchaseOrderStatus.GRNMatched;
    }

    public void VerifyInvoice()
    {
        if (Status != PurchaseOrderStatus.GRNMatched)
            throw new DomainException($"Cannot verify AP invoice for PO in '{Status}' status. GRN matching is required first.", "INVALID_STATE_TRANSITION");

        Status = PurchaseOrderStatus.InvoiceVerified;
    }

    public void ClosePO()
    {
        if (Status != PurchaseOrderStatus.InvoiceVerified)
            throw new DomainException($"Cannot close PO in '{Status}' status.", "INVALID_STATE_TRANSITION");

        Status = PurchaseOrderStatus.Closed;
    }
}
