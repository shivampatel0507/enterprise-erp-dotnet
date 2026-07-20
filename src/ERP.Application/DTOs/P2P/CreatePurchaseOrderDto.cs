namespace ERP.Application.DTOs.P2P;

public class CreatePurchaseOrderDto
{
    public int VendorId { get; set; }
    public int? RequisitionId { get; set; }
    public List<PurchaseOrderLineDto> LineItems { get; set; } = new();
}

public class PurchaseOrderLineDto
{
    public int ItemId { get; set; }
    public int QuantityOrdered { get; set; }
    public decimal UnitPrice { get; set; }
}
