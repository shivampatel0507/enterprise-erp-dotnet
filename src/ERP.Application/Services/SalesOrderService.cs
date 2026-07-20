using ERP.Application.DTOs.O2C;
using ERP.Application.Interfaces;
using ERP.Domain.Common;
using ERP.Domain.Entities.O2C;
using ERP.Domain.Enums;

namespace ERP.Application.Services;

public class SalesOrderService : ISalesOrderService
{
    private readonly Func<ISalesOrderRepository> _repoFactory;
    private readonly IErpAuditLogger _auditLogger;

    public SalesOrderService(Func<ISalesOrderRepository> repoFactory, IErpAuditLogger auditLogger)
    {
        _repoFactory = repoFactory;
        _auditLogger = auditLogger;
    }

    public async Task<SalesOrderResponseDto> CreateOrderAsync(CreateSalesOrderDto dto)
    {
        var repo = _repoFactory();
        var customer = await repo.GetCustomerByIdAsync(dto.CustomerId);
        if (customer == null || !customer.IsActive)
            throw new DomainException($"Customer ID '{dto.CustomerId}' not found or inactive.", "CUSTOMER_NOT_FOUND");

        var order = new SalesOrder
        {
            CustomerId = dto.CustomerId,
            OrderNumber = $"SO-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}"
        };

        foreach (var itemDto in dto.Items)
        {
            var inventoryItem = await repo.GetInventoryItemByIdAsync(itemDto.ItemId);
            if (inventoryItem == null)
                throw new DomainException($"Inventory item ID '{itemDto.ItemId}' not found.", "ITEM_NOT_FOUND");

            order.AddDetail(itemDto.ItemId, itemDto.Quantity, itemDto.UnitPrice, itemDto.Discount);
        }

        // Credit limit validation before placement
        if (!customer.HasSufficientCredit(order.GrandTotal))
        {
            throw new DomainException($"Credit Limit Exceeded! Customer '{customer.CustomerName}' current balance: {customer.CurrentBalance:C}, Credit Limit: {customer.CreditLimit:C}, New Order: {order.GrandTotal:C}.", "CREDIT_LIMIT_EXCEEDED");
        }

        order.SubmitOrder();
        await repo.AddSalesOrderAsync(order);
        await repo.SaveChangesAsync();

        await _auditLogger.LogWorkflowEventAsync("O2C", "SalesOrder", order.OrderNumber, "Draft", order.Status.ToString(), "SystemUser");

        return MapToResponseDto(order);
    }

    public async Task<SalesOrderResponseDto> ProcessOrderWorkflowAsync(int orderId)
    {
        var repo = _repoFactory();
        var order = await repo.GetSalesOrderByIdAsync(orderId);
        if (order == null)
            throw new DomainException($"Sales Order ID '{orderId}' not found.", "ORDER_NOT_FOUND");

        var oldStatus = order.Status.ToString();

        if (order.Status == OrderStatus.Submitted)
        {
            // Inventory Allocation Step
            foreach (var detail in order.Details)
            {
                var inventoryItem = await repo.GetInventoryItemByIdAsync(detail.ItemId);
                if (inventoryItem == null)
                    throw new DomainException($"Inventory item ID '{detail.ItemId}' missing.", "ITEM_NOT_FOUND");

                inventoryItem.AllocateStock(detail.QuantityOrdered);
            }

            order.AllocateInventory();
            await repo.SaveChangesAsync();

            await _auditLogger.LogWorkflowEventAsync("O2C", "SalesOrder", order.OrderNumber, oldStatus, order.Status.ToString(), "InventoryEngine");
        }

        return MapToResponseDto(order);
    }

    public async Task<InvoiceResponseDto> GenerateInvoiceAsync(int orderId)
    {
        var repo = _repoFactory();
        var order = await repo.GetSalesOrderByIdAsync(orderId);
        if (order == null)
            throw new DomainException($"Sales Order ID '{orderId}' not found.", "ORDER_NOT_FOUND");

        if (order.Invoice != null)
            throw new DomainException($"Invoice already generated for Order '{order.OrderNumber}'.", "DUPLICATE_INVOICE");

        // Order State Transition: InventoryAllocated -> Invoiced
        order.MarkInvoiced();

        // Fulfill allocated inventory stock
        foreach (var detail in order.Details)
        {
            var item = await repo.GetInventoryItemByIdAsync(detail.ItemId);
            item?.FulfillAllocation(detail.QuantityOrdered);
        }

        var invoice = new Invoice
        {
            InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            OrderId = order.Id,
            CustomerId = order.CustomerId,
            InvoiceDate = DateTime.UtcNow,
            DueDate = DateTime.UtcNow.AddDays(30),
            TotalAmount = order.GrandTotal
        };
        invoice.InitializeBalance();

        // Update customer balance
        var customer = await repo.GetCustomerByIdAsync(order.CustomerId);
        customer?.AddBalance(invoice.TotalAmount);

        await repo.AddInvoiceAsync(invoice);
        await repo.SaveChangesAsync();

        await _auditLogger.LogWorkflowEventAsync("O2C", "Invoice", invoice.InvoiceNumber, "Unpaid", invoice.InvoiceStatus.ToString(), "BillingService");

        return new InvoiceResponseDto
        {
            InvoiceId = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            CustomerId = customer?.Id ?? 0,
            CustomerName = customer?.CustomerName ?? string.Empty,
            InvoiceDate = invoice.InvoiceDate,
            DueDate = invoice.DueDate,
            InvoiceStatus = invoice.InvoiceStatus.ToString(),
            TotalAmount = invoice.TotalAmount,
            BalanceDue = invoice.BalanceDue
        };
    }

    public async Task<InvoiceResponseDto> ProcessPaymentAsync(ProcessPaymentDto dto)
    {
        var repo = _repoFactory();
        var invoice = await repo.GetInvoiceByIdAsync(dto.InvoiceId);
        if (invoice == null)
            throw new DomainException($"Invoice ID '{dto.InvoiceId}' not found.", "INVOICE_NOT_FOUND");

        var customer = await repo.GetCustomerByIdAsync(invoice.CustomerId);
        if (customer == null)
            throw new DomainException("Customer not found.", "CUSTOMER_NOT_FOUND");

        invoice.ApplyPayment(dto.PaymentAmount);
        customer.ReduceBalance(dto.PaymentAmount);

        var payment = new Payment
        {
            PaymentNumber = $"PAY-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            InvoiceId = invoice.Id,
            CustomerId = customer.Id,
            PaymentAmount = dto.PaymentAmount,
            PaymentMethod = dto.PaymentMethod,
            TransactionReference = dto.TransactionReference
        };

        if (invoice.InvoiceStatus == InvoiceStatus.Paid)
        {
            var order = await repo.GetSalesOrderByIdAsync(invoice.OrderId);
            order?.MarkPaid();
            order?.CompleteOrder();
        }

        await repo.AddPaymentAsync(payment);
        await repo.SaveChangesAsync();

        await _auditLogger.LogWorkflowEventAsync("O2C", "Payment", payment.PaymentNumber, "Applied", invoice.InvoiceStatus.ToString(), "ARClerk");

        return new InvoiceResponseDto
        {
            InvoiceId = invoice.Id,
            InvoiceNumber = invoice.InvoiceNumber,
            OrderId = invoice.OrderId,
            OrderNumber = invoice.SalesOrder?.OrderNumber ?? string.Empty,
            CustomerId = customer.Id,
            CustomerName = customer.CustomerName,
            InvoiceDate = invoice.InvoiceDate,
            DueDate = invoice.DueDate,
            InvoiceStatus = invoice.InvoiceStatus.ToString(),
            TotalAmount = invoice.TotalAmount,
            BalanceDue = invoice.BalanceDue
        };
    }

    public async Task<SalesOrderResponseDto?> GetOrderByIdAsync(int orderId)
    {
        var repo = _repoFactory();
        var order = await repo.GetSalesOrderByIdAsync(orderId);
        return order == null ? null : MapToResponseDto(order);
    }

    private static SalesOrderResponseDto MapToResponseDto(SalesOrder order)
    {
        return new SalesOrderResponseDto
        {
            OrderId = order.Id,
            OrderNumber = order.OrderNumber,
            CustomerId = order.CustomerId,
            CustomerName = order.Customer?.CustomerName ?? string.Empty,
            OrderDate = order.OrderDate,
            OrderStatus = order.Status.ToString(),
            TotalAmount = order.TotalAmount,
            TaxAmount = order.TaxAmount,
            ShippingAmount = order.ShippingAmount,
            GrandTotal = order.GrandTotal,
            Details = order.Details.Select(d => new SalesOrderDetailResponseDto
            {
                OrderDetailId = d.Id,
                ItemId = d.ItemId,
                ItemSKU = d.InventoryItem?.ItemSKU ?? string.Empty,
                ItemName = d.InventoryItem?.ItemName ?? string.Empty,
                QuantityOrdered = d.QuantityOrdered,
                UnitPrice = d.UnitPrice,
                DiscountAmount = d.DiscountAmount,
                LineTotal = d.LineTotal
            }).ToList()
        };
    }
}

public interface ISalesOrderRepository
{
    Task<Customer?> GetCustomerByIdAsync(int customerId);
    Task<InventoryItem?> GetInventoryItemByIdAsync(int itemId);
    Task<SalesOrder?> GetSalesOrderByIdAsync(int orderId);
    Task<Invoice?> GetInvoiceByIdAsync(int invoiceId);
    Task AddSalesOrderAsync(SalesOrder order);
    Task AddInvoiceAsync(Invoice invoice);
    Task AddPaymentAsync(Payment payment);
    Task SaveChangesAsync();
}
