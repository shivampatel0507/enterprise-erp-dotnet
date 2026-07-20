namespace ERP.Application.DTOs.P2P;

public class ApInvoiceMatchDto
{
    public string APInvoiceNumber { get; set; } = string.Empty;
    public int POId { get; set; }
    public int GRNId { get; set; }
    public int VendorId { get; set; }
    public DateTime InvoiceDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal InvoiceTotalAmount { get; set; }
}
