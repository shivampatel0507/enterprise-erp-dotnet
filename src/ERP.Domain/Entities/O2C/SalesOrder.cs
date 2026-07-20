using ERP.Domain.Common;
using ERP.Domain.Enums;

namespace ERP.Domain.Entities.O2C;

public class SalesOrder : BaseEntity<int>
{
    public string OrderNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public OrderStatus Status { get; private set; } = OrderStatus.Draft;
    
    public decimal TotalAmount { get; private set; }
    public decimal TaxAmount { get; private set; }
    public decimal ShippingAmount { get; private set; }
    public decimal GrandTotal { get; private set; }

    // Navigation properties
    public Customer Customer { get; set; } = null!;
    public ICollection<SalesOrderDetail> Details { get; set; } = new List<SalesOrderDetail>();
    public Invoice? Invoice { get; set; }

    public void AddDetail(int itemId, int quantity, decimal unitPrice, decimal discount = 0.00m)
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException("Cannot modify line items after order has been submitted.", "ORDER_NOT_DRAFT");

        var lineTotal = (quantity * unitPrice) - discount;
        Details.Add(new SalesOrderDetail
        {
            ItemId = itemId,
            QuantityOrdered = quantity,
            UnitPrice = unitPrice,
            DiscountAmount = discount,
            LineTotal = lineTotal
        });

        RecalculateTotals();
    }

    public void RecalculateTotals()
    {
        TotalAmount = Details.Sum(d => d.LineTotal);
        TaxAmount = TotalAmount * 0.10m; // 10% standard Tax
        ShippingAmount = TotalAmount > 500m ? 0.00m : 25.00m;
        GrandTotal = TotalAmount + TaxAmount + ShippingAmount;
    }

    // WORKFLOW STATE MACHINE TRANSITIONS

    public void SubmitOrder()
    {
        if (Status != OrderStatus.Draft)
            throw new DomainException($"Cannot submit sales order in '{Status}' status.", "INVALID_STATE_TRANSITION");

        if (!Details.Any())
            throw new DomainException("Cannot submit an empty sales order without line items.", "EMPTY_ORDER");

        Status = OrderStatus.Submitted;
    }

    public void AllocateInventory()
    {
        if (Status != OrderStatus.Submitted)
            throw new DomainException($"Cannot allocate inventory for sales order in '{Status}' status.", "INVALID_STATE_TRANSITION");

        Status = OrderStatus.InventoryAllocated;
    }

    public void MarkInvoiced()
    {
        if (Status != OrderStatus.InventoryAllocated)
            throw new DomainException($"Cannot generate invoice for order in '{Status}' status. Inventory must be allocated first.", "INVALID_STATE_TRANSITION");

        Status = OrderStatus.Invoiced;
    }

    public void MarkPaid()
    {
        if (Status != OrderStatus.Invoiced)
            throw new DomainException($"Cannot mark order as paid in '{Status}' status.", "INVALID_STATE_TRANSITION");

        Status = OrderStatus.Paid;
    }

    public void CompleteOrder()
    {
        if (Status != OrderStatus.Paid)
            throw new DomainException($"Cannot complete order in '{Status}' status. Order must be fully paid first.", "INVALID_STATE_TRANSITION");

        Status = OrderStatus.Completed;
    }

    public void CancelOrder()
    {
        if (Status == OrderStatus.Completed || Status == OrderStatus.Paid)
            throw new DomainException($"Cannot cancel order once it is in '{Status}' status.", "INVALID_STATE_TRANSITION");

        Status = OrderStatus.Cancelled;
    }
}
