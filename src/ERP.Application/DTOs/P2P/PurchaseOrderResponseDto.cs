namespace ERP.Application.DTOs.P2P;

public class PurchaseOrderResponseDto
{
    public int POId { get; set; }
    public string PONumber { get; set; } = string.Empty;
    public int VendorId { get; set; }
    public string VendorName { get; set; } = string.Empty;
    public int? RequisitionId { get; set; }
    public DateTime PODate { get; set; }
    public string Status { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovalDate { get; set; }
    public List<PurchaseOrderDetailResponseDto> LineItems { get; set; } = new();
}

public class PurchaseOrderDetailResponseDto
{
    public int PODetailId { get; set; }
    public int ItemId { get; set; }
    public string ItemSKU { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int QuantityOrdered { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal { get; set; }
}
