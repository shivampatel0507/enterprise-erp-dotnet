using ERP.Domain.Common;

namespace ERP.Domain.Entities.O2C;

public class InventoryItem : BaseEntity<int>
{
    public string ItemSKU { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int QuantityOnHand { get; set; }
    public int QuantityAllocated { get; set; }
    public int ReorderLevel { get; set; }

    public int AvailableQuantity => QuantityOnHand - QuantityAllocated;

    public void AllocateStock(int quantity)
    {
        if (quantity <= 0)
            throw new DomainException("Allocation quantity must be greater than zero.", "INVALID_QUANTITY");

        if (AvailableQuantity < quantity)
            throw new DomainException($"Insufficient available stock for SKU '{ItemSKU}'. Requested: {quantity}, Available: {AvailableQuantity}", "INSUFFICIENT_STOCK");

        QuantityAllocated += quantity;
    }

    public void FulfillAllocation(int quantity)
    {
        if (quantity > QuantityAllocated)
            throw new DomainException("Cannot fulfill more than allocated stock.", "INVALID_FULFILLMENT");

        QuantityAllocated -= quantity;
        QuantityOnHand -= quantity;
    }

    public void ReleaseAllocation(int quantity)
    {
        QuantityAllocated -= quantity;
        if (QuantityAllocated < 0) QuantityAllocated = 0;
    }
}
