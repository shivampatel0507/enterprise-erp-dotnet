using ERP.Application.DTOs.P2P;

namespace ERP.Application.Interfaces;

public interface IPurchaseOrderService
{
    Task<PurchaseOrderResponseDto> CreatePurchaseOrderAsync(CreatePurchaseOrderDto dto);
    Task<PurchaseOrderResponseDto> ApprovePurchaseOrderAsync(int poId, string approverUsername);
    Task<PurchaseOrderResponseDto> ProcessGoodsReceiptAsync(GoodsReceiptDto dto);
    Task<bool> VerifyThreeWayMatchAsync(ApInvoiceMatchDto dto);
}
