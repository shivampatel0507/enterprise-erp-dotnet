using ERP.Domain.Common;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.O2C;

public class Invoice : BaseEntity<int>
{
    public string InvoiceNumber { get; set; } = string.Empty;
    public int OrderId { get; set; }
    public int CustomerId { get; set; }
    public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
    public DateTime DueDate { get; set; }
    public InvoiceStatus InvoiceStatus { get; private set; } = InvoiceStatus.Unpaid;
    public decimal TotalAmount { get; set; }
    public decimal BalanceDue { get; private set; }

    // Navigation properties
    public SalesOrder SalesOrder { get; set; } = null!;
    public Customer Customer { get; set; } = null!;
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public void InitializeBalance()
    {
        BalanceDue = TotalAmount;
    }

    public void ApplyPayment(decimal paymentAmount)
    {
        if (paymentAmount <= 0)
            throw new DomainException("Payment amount must be greater than zero.", "INVALID_PAYMENT");

        if (paymentAmount > BalanceDue)
            throw new DomainException($"Payment amount ({paymentAmount:C}) exceeds outstanding balance ({BalanceDue:C}).", "OVERPAYMENT_NOT_ALLOWED");

        BalanceDue -= paymentAmount;

        if (BalanceDue == 0)
            InvoiceStatus = InvoiceStatus.Paid;
        else
            InvoiceStatus = InvoiceStatus.PartiallyPaid;
    }
}
