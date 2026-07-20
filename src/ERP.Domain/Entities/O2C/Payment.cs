using ERP.Domain.Common;

namespace ERP.Domain.Entities.O2C;

public class Payment : BaseEntity<int>
{
    public string PaymentNumber { get; set; } = string.Empty;
    public int InvoiceId { get; set; }
    public int CustomerId { get; set; }
    public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
    public decimal PaymentAmount { get; set; }
    public string PaymentMethod { get; set; } = "WireTransfer";
    public string? TransactionReference { get; set; }

    // Navigation properties
    public Invoice Invoice { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
}
