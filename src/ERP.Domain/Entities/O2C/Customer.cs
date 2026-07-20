using ERP.Domain.Common;

namespace ERP.Domain.Entities.O2C;

public class Customer : BaseEntity<int>
{
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public decimal CreditLimit { get; set; }
    public decimal CurrentBalance { get; set; }
    public bool IsActive { get; set; } = true;

    // Navigation properties
    public ICollection<SalesOrder> SalesOrders { get; set; } = new List<SalesOrder>();
    public ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();
    public ICollection<Payment> Payments { get; set; } = new List<Payment>();

    public void AddBalance(decimal amount)
    {
        CurrentBalance += amount;
    }

    public void ReduceBalance(decimal amount)
    {
        CurrentBalance -= amount;
        if (CurrentBalance < 0) CurrentBalance = 0;
    }

    public bool HasSufficientCredit(decimal orderAmount)
    {
        return (CurrentBalance + orderAmount) <= CreditLimit;
    }
}
