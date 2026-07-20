using ERP.Application.Services;
using ERP.Domain.Entities.O2C;
using ERP.Domain.Entities.P2P;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class PurchaseOrderRepository : IPurchaseOrderRepository
{
    private readonly ErpDbContext _context;

    public PurchaseOrderRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<Vendor?> GetVendorByIdAsync(int vendorId)
    {
        return await _context.Vendors.FirstOrDefaultAsync(v => v.Id == vendorId);
    }

    public async Task<PurchaseOrder?> GetPurchaseOrderByIdAsync(int poId)
    {
        return await _context.PurchaseOrders
            .Include(p => p.Vendor)
            .Include(p => p.Details)
                .ThenInclude(d => d.InventoryItem)
            .FirstOrDefaultAsync(p => p.Id == poId);
    }

    public async Task<PurchaseRequisition?> GetRequisitionByIdAsync(int requisitionId)
    {
        return await _context.PurchaseRequisitions.FirstOrDefaultAsync(r => r.Id == requisitionId);
    }

    public async Task<GoodsReceiptNote?> GetGoodsReceiptNoteByIdAsync(int grnId)
    {
        return await _context.GoodsReceiptNotes
            .Include(g => g.Details)
            .FirstOrDefaultAsync(g => g.Id == grnId);
    }

    public async Task<InventoryItem?> GetInventoryItemByIdAsync(int itemId)
    {
        return await _context.Inventory.FirstOrDefaultAsync(i => i.Id == itemId);
    }

    public async Task AddPurchaseOrderAsync(PurchaseOrder po)
    {
        await _context.PurchaseOrders.AddAsync(po);
    }

    public async Task AddGoodsReceiptNoteAsync(GoodsReceiptNote grn)
    {
        await _context.GoodsReceiptNotes.AddAsync(grn);
    }

    public async Task AddAccountsPayableInvoiceAsync(AccountsPayableInvoice apInvoice)
    {
        await _context.AccountsPayableInvoices.AddAsync(apInvoice);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
