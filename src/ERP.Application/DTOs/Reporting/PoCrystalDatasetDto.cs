namespace ERP.Application.DTOs.Reporting;

public class PoCrystalDatasetDto
{
    public int MasterPOId { get; set; }
    public string PONumber { get; set; } = string.Empty;
    public DateTime PODate { get; set; }
    public string POStatus { get; set; } = string.Empty;
    public decimal POTotalAmount { get; set; }
    public string? ApprovedBy { get; set; }
    public DateTime? ApprovalDate { get; set; }

    // Vendor Information
    public string VendorCode { get; set; } = string.Empty;
    public string VendorName { get; set; } = string.Empty;
    public string PaymentTerms { get; set; } = string.Empty;

    // Subreport Datasets
    public List<PoLineSubreportItemDto> LineItems { get; set; } = new();
    public List<GrnReceivingSubreportItemDto> GoodsReceipts { get; set; } = new();
    public List<ApMatchSubreportItemDto> APInvoices { get; set; } = new();
}

public class PoLineSubreportItemDto
{
    public int PODetailId { get; set; }
    public int ItemId { get; set; }
    public string ItemSKU { get; set; } = string.Empty;
    public string ItemDescription { get; set; } = string.Empty;
    public int QuantityOrdered { get; set; }
    public decimal POUnitPrice { get; set; }
    public decimal POLineTotal { get; set; }
    public int QuantityPendingReceipt { get; set; }
}

public class GrnReceivingSubreportItemDto
{
    public string GRNNumber { get; set; } = string.Empty;
    public DateTime ReceivedDate { get; set; }
    public string ReceivedBy { get; set; } = string.Empty;
    public int QuantityReceived { get; set; }
    public int QuantityAccepted { get; set; }
    public int QuantityRejected { get; set; }
}

public class ApMatchSubreportItemDto
{
    public string APInvoiceNumber { get; set; } = string.Empty;
    public DateTime APInvoiceDate { get; set; }
    public decimal APInvoiceTotal { get; set; }
    public string ThreeWayMatchStatus { get; set; } = string.Empty;
    public string APPaymentStatus { get; set; } = string.Empty;
    public decimal UnitPriceVariance { get; set; }
}
