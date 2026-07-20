using ERP.Application.DTOs.O2C;
using ERP.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ERP.WebApi.Controllers;

[ApiController]
[Route("api/o2c/[controller]")]
[Produces("application/json")]
public class SalesOrdersController : ControllerBase
{
    private readonly ISalesOrderService _salesOrderService;

    public SalesOrdersController(ISalesOrderService salesOrderService)
    {
        _salesOrderService = salesOrderService;
    }

    /// <summary>
    /// Order Placement Endpoint (O2C Step 1)
    /// Validates Customer Credit Limit & Submits Sales Order
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreateSalesOrder([FromBody] CreateSalesOrderDto dto)
    {
        var result = await _salesOrderService.CreateOrderAsync(dto);
        return CreatedAtAction(nameof(GetOrderById), new { orderId = result.OrderId }, result);
    }

    /// <summary>
    /// Fetches Sales Order Details by Id
    /// </summary>
    [HttpGet("{orderId:int}")]
    public async Task<IActionResult> GetOrderById(int orderId)
    {
        var result = await _salesOrderService.GetOrderByIdAsync(orderId);
        if (result == null) return NotFound(new { Message = $"Sales Order #{orderId} not found." });
        return Ok(result);
    }

    /// <summary>
    /// Inventory Allocation Step (O2C Step 2)
    /// Allocates stock quantities for line items
    /// </summary>
    [HttpPost("{orderId:int}/allocate-inventory")]
    public async Task<IActionResult> AllocateInventory(int orderId)
    {
        var result = await _salesOrderService.ProcessOrderWorkflowAsync(orderId);
        return Ok(result);
    }

    /// <summary>
    /// Invoice Generation Step (O2C Step 3)
    /// Fulfills allocated inventory & creates Customer Invoice
    /// </summary>
    [HttpPost("{orderId:int}/generate-invoice")]
    public async Task<IActionResult> GenerateInvoice(int orderId)
    {
        var result = await _salesOrderService.GenerateInvoiceAsync(orderId);
        return Ok(result);
    }

    /// <summary>
    /// Payment Receipt Processing (O2C Step 4)
    /// Applies Payment, updates AR Balance, and marks order completed
    /// </summary>
    [HttpPost("process-payment")]
    public async Task<IActionResult> ProcessPayment([FromBody] ProcessPaymentDto dto)
    {
        var result = await _salesOrderService.ProcessPaymentAsync(dto);
        return Ok(result);
    }
}
