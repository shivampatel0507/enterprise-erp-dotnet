using ERP.Application.Services;
using ERP.Domain.Entities.O2C;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Repositories;

public class SalesOrderRepository : ISalesOrderRepository
{
    private readonly ErpDbContext _context;

    public SalesOrderRepository(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<Customer?> GetCustomerByIdAsync(int customerId)
    {
        return await _context.Customers.FirstOrDefaultAsync(c => c.Id == customerId);
    }

    public async Task<InventoryItem?> GetInventoryItemByIdAsync(int itemId)
    {
        return await _context.Inventory.FirstOrDefaultAsync(i => i.Id == itemId);
    }

    public async Task<SalesOrder?> GetSalesOrderByIdAsync(int orderId)
    {
        return await _context.SalesOrders
            .Include(s => s.Customer)
            .Include(s => s.Details)
                .ThenInclude(d => d.InventoryItem)
            .Include(s => s.Invoice)
            .FirstOrDefaultAsync(s => s.Id == orderId);
    }

    public async Task<Invoice?> GetInvoiceByIdAsync(int invoiceId)
    {
        return await _context.Invoices
            .Include(i => i.SalesOrder)
            .Include(i => i.Customer)
            .FirstOrDefaultAsync(i => i.Id == invoiceId);
    }

    public async Task AddSalesOrderAsync(SalesOrder order)
    {
        await _context.SalesOrders.AddAsync(order);
    }

    public async Task AddInvoiceAsync(Invoice invoice)
    {
        await _context.Invoices.AddAsync(invoice);
    }

    public async Task AddPaymentAsync(Payment payment)
    {
        await _context.Payments.AddAsync(payment);
    }

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
