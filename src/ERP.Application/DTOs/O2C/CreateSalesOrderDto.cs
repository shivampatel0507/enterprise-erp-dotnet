namespace ERP.Application.DTOs.O2C;

public class CreateSalesOrderDto
{
    public int CustomerId { get; set; }
    public List<SalesOrderLineItemDto> Items { get; set; } = new();
}

public class SalesOrderLineItemDto
{
    public int ItemId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; } = 0.00m;
}
