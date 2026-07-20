namespace ERP.Application.DTOs.O2C;

public class ProcessPaymentDto
{
    public int InvoiceId { get; set; }
    public decimal PaymentAmount { get; set; }
    public string PaymentMethod { get; set; } = "WireTransfer";
    public string? TransactionReference { get; set; }
}
