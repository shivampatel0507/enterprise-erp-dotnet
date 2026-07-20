using ERP.Application.DTOs.P2P;
using ERP.Application.Interfaces;
using ERP.Domain.Common;
using ERP.Domain.Entities.P2P;

namespace ERP.Application.Services;

public class PurchaseOrderService : IPurchaseOrderService
{
    private readonly Func<IPurchaseOrderRepository> _repoFactory;
    private readonly IErpAuditLogger _auditLogger;

    public PurchaseOrderService(Func<IPurchaseOrderRepository> repoFactory, IErpAuditLogger auditLogger)
    {
        _repoFactory = repoFactory;
        _auditLogger = auditLogger;
    }

    public async Task<PurchaseOrderResponseDto> CreatePurchaseOrderAsync(CreatePurchaseOrderDto dto)
    {
        var repo = _repoFactory();
        var vendor = await repo.GetVendorByIdAsync(dto.VendorId);
        if (vendor == null || !vendor.IsActive)
            throw new DomainException($"Vendor ID '{dto.VendorId}' not found or inactive.", "VENDOR_NOT_FOUND");

        var po = new PurchaseOrder
        {
            VendorId = dto.VendorId,
            RequisitionId = dto.RequisitionId,
            PONumber = $"PO-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}"
        };

        foreach (var item in dto.LineItems)
        {
            po.AddDetail(item.ItemId, item.QuantityOrdered, item.UnitPrice);
        }

        po.SubmitForApproval();
        await repo.AddPurchaseOrderAsync(po);
        await repo.SaveChangesAsync();

        await _auditLogger.LogWorkflowEventAsync("P2P", "PurchaseOrder", po.PONumber, "Draft", po.Status.ToString(), "PurchasingAgent");

        return MapToResponseDto(po);
    }

    public async Task<PurchaseOrderResponseDto> ApprovePurchaseOrderAsync(int poId, string approverUsername)
    {
        var repo = _repoFactory();
        var po = await repo.GetPurchaseOrderByIdAsync(poId);
        if (po == null)
            throw new DomainException($"Purchase Order ID '{poId}' not found.", "PO_NOT_FOUND");

        var oldStatus = po.Status.ToString();
        po.Approve(approverUsername);

        if (po.RequisitionId.HasValue)
        {
            var req = await repo.GetRequisitionByIdAsync(po.RequisitionId.Value);
            req?.ConvertToPO();
        }

        await repo.SaveChangesAsync();

        await _auditLogger.LogWorkflowEventAsync("P2P", "PurchaseOrder", po.PONumber, oldStatus, po.Status.ToString(), approverUsername);

        return MapToResponseDto(po);
    }

    public async Task<PurchaseOrderResponseDto> ProcessGoodsReceiptAsync(GoodsReceiptDto dto)
    {
        var repo = _repoFactory();
        var po = await repo.GetPurchaseOrderByIdAsync(dto.POId);
        if (po == null)
            throw new DomainException($"Purchase Order ID '{dto.POId}' not found.", "PO_NOT_FOUND");

        var grn = new GoodsReceiptNote
        {
            GRNNumber = $"GRN-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}",
            POId = po.Id,
            VendorId = dto.VendorId,
            ReceivedBy = dto.ReceivedBy,
            ReceivedDate = DateTime.UtcNow
        };

        foreach (var line in dto.Lines)
        {
            grn.Details.Add(new GoodsReceiptDetail
            {
                PODetailId = line.PODetailId,
                ItemId = line.ItemId,
                QuantityReceived = line.QuantityReceived,
                QuantityAccepted = line.QuantityAccepted,
                QuantityRejected = line.QuantityRejected
            });

            // Update physical inventory on hand
            var invItem = await repo.GetInventoryItemByIdAsync(line.ItemId);
            if (invItem != null)
            {
                invItem.QuantityOnHand += line.QuantityAccepted;
            }
        }

        po.MatchGRN();
        await repo.AddGoodsReceiptNoteAsync(grn);
        await repo.SaveChangesAsync();

        await _auditLogger.LogWorkflowEventAsync("P2P", "GRN", grn.GRNNumber, "Pending", po.Status.ToString(), dto.ReceivedBy);

        return MapToResponseDto(po);
    }

    public async Task<bool> VerifyThreeWayMatchAsync(ApInvoiceMatchDto dto)
    {
        var repo = _repoFactory();
        var po = await repo.GetPurchaseOrderByIdAsync(dto.POId);
        if (po == null)
            throw new DomainException($"PO '{dto.POId}' not found.", "PO_NOT_FOUND");

        var grn = await repo.GetGoodsReceiptNoteByIdAsync(dto.GRNId);
        if (grn == null)
            throw new DomainException($"GRN '{dto.GRNId}' not found.", "GRN_NOT_FOUND");

        var acceptedGoodsValue = grn.Details.Sum(d => d.QuantityAccepted * (po.Details.FirstOrDefault(p => p.PODetailId == d.PODetailId)?.UnitPrice ?? 0));

        var apInvoice = new AccountsPayableInvoice
        {
            APInvoiceNumber = dto.APInvoiceNumber,
            POId = po.Id,
            GRNId = grn.Id,
            VendorId = dto.VendorId,
            InvoiceDate = dto.InvoiceDate,
            DueDate = dto.DueDate,
            TotalAmount = dto.InvoiceTotalAmount
        };

        apInvoice.PerformThreeWayMatch(po.TotalAmount, acceptedGoodsValue);

        if (apInvoice.MatchStatus == Domain.Enums.ThreeWayMatchStatus.MatchedSuccess)
        {
            po.VerifyInvoice();
            po.ClosePO();
        }

        await repo.AddAccountsPayableInvoiceAsync(apInvoice);
        await repo.SaveChangesAsync();

        await _auditLogger.LogWorkflowEventAsync("P2P", "APInvoice", apInvoice.APInvoiceNumber, "Matching", apInvoice.MatchStatus.ToString(), "APAuditor");

        return apInvoice.MatchStatus == Domain.Enums.ThreeWayMatchStatus.MatchedSuccess;
    }

    private static PurchaseOrderResponseDto MapToResponseDto(PurchaseOrder po)
    {
        return new PurchaseOrderResponseDto
        {
            POId = po.Id,
            PONumber = po.PONumber,
            VendorId = po.VendorId,
            VendorName = po.Vendor?.VendorName ?? string.Empty,
            RequisitionId = po.RequisitionId,
            PODate = po.PODate,
            Status = po.Status.ToString(),
            TotalAmount = po.TotalAmount,
            ApprovedBy = po.ApprovedBy,
            ApprovalDate = po.ApprovalDate,
            LineItems = po.Details.Select(d => new PurchaseOrderDetailResponseDto
            {
                PODetailId = d.Id,
                ItemId = d.ItemId,
                ItemSKU = d.InventoryItem?.ItemSKU ?? string.Empty,
                ItemName = d.InventoryItem?.ItemName ?? string.Empty,
                QuantityOrdered = d.QuantityOrdered,
                UnitPrice = d.UnitPrice,
                LineTotal = d.LineTotal
            }).ToList()
        };
    }
}

public interface IPurchaseOrderRepository
{
    Task<Vendor?> GetVendorByIdAsync(int vendorId);
    Task<PurchaseOrder?> GetPurchaseOrderByIdAsync(int poId);
    Task<PurchaseRequisition?> GetRequisitionByIdAsync(int requisitionId);
    Task<GoodsReceiptNote?> GetGoodsReceiptNoteByIdAsync(int grnId);
    Task<Domain.Entities.O2C.InventoryItem?> GetInventoryItemByIdAsync(int itemId);
    Task AddPurchaseOrderAsync(PurchaseOrder po);
    Task AddGoodsReceiptNoteAsync(GoodsReceiptNote grn);
    Task AddAccountsPayableInvoiceAsync(AccountsPayableInvoice apInvoice);
    Task SaveChangesAsync();
}
