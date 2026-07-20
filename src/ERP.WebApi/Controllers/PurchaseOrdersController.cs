using ERP.Application.DTOs.P2P;
using ERP.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace ERP.WebApi.Controllers;

[ApiController]
[Route("api/p2p/[controller]")]
[Produces("application/json")]
public class PurchaseOrdersController : ControllerBase
{
    private readonly IPurchaseOrderService _poService;

    public PurchaseOrdersController(IPurchaseOrderService poService)
    {
        _poService = poService;
    }

    /// <summary>
    /// Purchase Order Creation (P2P Step 1)
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> CreatePurchaseOrder([FromBody] CreatePurchaseOrderDto dto)
    {
        var result = await _poService.CreatePurchaseOrderAsync(dto);
        return Ok(result);
    }

    /// <summary>
    /// Purchase Order Approval Workflow (P2P Step 2)
    /// </summary>
    [HttpPost("{poId:int}/approve")]
    public async Task<IActionResult> ApprovePO(int poId, [FromQuery] string approver)
    {
        var result = await _poService.ApprovePurchaseOrderAsync(poId, string.IsNullOrWhiteSpace(approver) ? "ExecutiveApprover" : approver);
        return Ok(result);
    }

    /// <summary>
    /// Goods Receipt Note (GRN) Matching (P2P Step 3)
    /// Increases physical inventory stock on hand
    /// </summary>
    [HttpPost("process-grn")]
    public async Task<IActionResult> ProcessGoodsReceipt([FromBody] GoodsReceiptDto dto)
    {
        var result = await _poService.ProcessGoodsReceiptAsync(dto);
        return Ok(result);
    }

    /// <summary>
    /// 3-Way Invoice Matching Engine (P2P Step 4)
    /// Compares PO, GRN, and AP Invoice total amounts
    /// </summary>
    [HttpPost("verify-3way-match")]
    public async Task<IActionResult> VerifyThreeWayMatch([FromBody] ApInvoiceMatchDto dto)
    {
        var matched = await _poService.VerifyThreeWayMatchAsync(dto);
        return Ok(new
        {
            APInvoiceNumber = dto.APInvoiceNumber,
            MatchedSuccessfully = matched,
            Status = matched ? "3-Way Match Verified. PO Closed." : "Price/Quantity Variance Hold"
        });
    }
}
