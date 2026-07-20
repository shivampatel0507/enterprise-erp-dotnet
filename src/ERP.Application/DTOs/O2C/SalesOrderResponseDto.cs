namespace ERP.Application.DTOs.O2C;

public class SalesOrderResponseDto
{
    public int OrderId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public int CustomerId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime OrderDate { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public List<SalesOrderDetailResponseDto> Details { get; set; } = new();
}

public class SalesOrderDetailResponseDto
{
    public int OrderDetailId { get; set; }
    public int ItemId { get; set; }
    public string ItemSKU { get; set; } = string.Empty;
    public string ItemName { get; set; } = string.Empty;
    public int QuantityOrdered { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal LineTotal { get; set; }
}
