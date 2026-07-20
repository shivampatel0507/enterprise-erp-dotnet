using ERP.Application.DTOs.O2C;

namespace ERP.Application.Interfaces;

public interface ISalesOrderService
{
    Task<SalesOrderResponseDto> CreateOrderAsync(CreateSalesOrderDto dto);
    Task<SalesOrderResponseDto> ProcessOrderWorkflowAsync(int orderId);
    Task<InvoiceResponseDto> GenerateInvoiceAsync(int orderId);
    Task<InvoiceResponseDto> ProcessPaymentAsync(ProcessPaymentDto dto);
    Task<SalesOrderResponseDto?> GetOrderByIdAsync(int orderId);
}
