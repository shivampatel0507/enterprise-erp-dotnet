namespace ERP.Application.DTOs.P2P;

public class GoodsReceiptDto
{
    public int POId { get; set; }
    public int VendorId { get; set; }
    public string ReceivedBy { get; set; } = string.Empty;
    public List<GoodsReceiptLineDto> Lines { get; set; } = new();
}

public class GoodsReceiptLineDto
{
    public int PODetailId { get; set; }
    public int ItemId { get; set; }
    public int QuantityReceived { get; set; }
    public int QuantityAccepted { get; set; }
    public int QuantityRejected { get; set; }
}
