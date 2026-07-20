using Dapper;
using ERP.Application.DTOs.Reporting;
using ERP.Application.Services;
using ERP.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ERP.Infrastructure.Reporting;

public class DbReportingProvider : IDbReportingProvider
{
    private readonly ErpDbContext _context;

    public DbReportingProvider(ErpDbContext context)
    {
        _context = context;
    }

    public async Task<IEnumerable<ExecutiveSalesAgingDto>> ExecuteExecutiveSalesAgingQueryAsync()
    {
        const string sql = @"
        WITH CustomerSalesSummary AS (
            SELECT 
                c.CustomerId,
                c.CustomerCode,
                c.CustomerName,
                c.CreditLimit,
                c.CurrentBalance,
                COUNT(DISTINCT so.OrderId) AS TotalOrdersPlaced,
                ISNULL(SUM(so.GrandTotal), 0.00) AS LifetimeSalesAmount,
                DENSE_RANK() OVER (ORDER BY ISNULL(SUM(so.GrandTotal), 0.00) DESC) AS SalesRank,
                SUM(ISNULL(SUM(so.GrandTotal), 0.00)) OVER () AS TotalCompanyRevenue
            FROM dbo.Customers c
            LEFT JOIN dbo.SalesOrders so ON c.CustomerId = so.CustomerId AND so.OrderStatus NOT IN ('Cancelled', 'Draft')
            GROUP BY c.CustomerId, c.CustomerCode, c.CustomerName, c.CreditLimit, c.CurrentBalance
        ),
        InvoiceAgingDetails AS (
            SELECT 
                inv.CustomerId,
                COUNT(inv.InvoiceId) AS TotalActiveInvoices,
                SUM(inv.TotalAmount) AS TotalInvoicedAmount,
                SUM(inv.BalanceDue) AS TotalBalanceDue,
                SUM(CASE WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) <= 30 THEN inv.BalanceDue ELSE 0.00 END) AS Aging_0_30_Days,
                SUM(CASE WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) BETWEEN 31 AND 60 THEN inv.BalanceDue ELSE 0.00 END) AS Aging_31_60_Days,
                SUM(CASE WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) BETWEEN 61 AND 90 THEN inv.BalanceDue ELSE 0.00 END) AS Aging_61_90_Days,
                SUM(CASE WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) > 90 THEN inv.BalanceDue ELSE 0.00 END) AS Aging_Over_90_Days
            FROM dbo.Invoices inv
            WHERE inv.InvoiceStatus IN ('Unpaid', 'PartiallyPaid')
            GROUP BY inv.CustomerId
        )
        SELECT 
            css.SalesRank,
            css.CustomerCode,
            css.CustomerName,
            css.CreditLimit,
            css.LifetimeSalesAmount,
            (SELECT MAX(so_sub.OrderDate) FROM dbo.SalesOrders so_sub WHERE so_sub.CustomerId = css.CustomerId) AS LastOrderDate,
            CASE WHEN css.TotalCompanyRevenue > 0 THEN CAST((css.LifetimeSalesAmount / css.TotalCompanyRevenue) * 100 AS DECIMAL(5,2)) ELSE 0.00 END AS RevenueContributionPct,
            ISNULL(iad.TotalActiveInvoices, 0) AS OpenInvoiceCount,
            ISNULL(iad.TotalInvoicedAmount, 0.00) AS TotalInvoicedAmount,
            ISNULL(iad.TotalBalanceDue, 0.00) AS TotalBalanceDue,
            ISNULL(iad.Aging_0_30_Days, 0.00) AS Current_0_to_30_Days,
            ISNULL(iad.Aging_31_60_Days, 0.00) AS Aging_31_to_60_Days,
            ISNULL(iad.Aging_61_90_Days, 0.00) AS Aging_61_to_90_Days,
            ISNULL(iad.Aging_Over_90_Days, 0.00) AS Overdue_Above_90_Days,
            CASE 
                WHEN ISNULL(iad.Aging_Over_90_Days, 0.00) > 0 THEN 'CRITICAL: High Overdue Risk'
                WHEN css.CurrentBalance > css.CreditLimit THEN 'WARNING: Credit Limit Exceeded'
                ELSE 'NORMAL: Good Standing'
            END AS AccountRiskStatus
        FROM CustomerSalesSummary css
        LEFT JOIN InvoiceAgingDetails iad ON css.CustomerId = iad.CustomerId
        ORDER BY css.SalesRank ASC;";

        using var connection = _context.Database.GetDbConnection();
        return await connection.QueryAsync<ExecutiveSalesAgingDto>(sql);
    }

    public async Task<IEnumerable<PoCrystalDatasetDto>> ExecutePurchaseOrderCrystalDatasetQueryAsync(int? vendorId)
    {
        var query = _context.PurchaseOrders
            .Include(p => p.Vendor)
            .Include(p => p.Details).ThenInclude(d => d.InventoryItem)
            .Include(p => p.GoodsReceiptNotes).ThenInclude(g => g.Details)
            .Include(p => p.APInvoices)
            .AsQueryable();

        if (vendorId.HasValue)
        {
            query = query.Where(p => p.VendorId == vendorId.Value);
        }

        var pos = await query.ToListAsync();

        return pos.Select(p => new PoCrystalDatasetDto
        {
            MasterPOId = p.Id,
            PONumber = p.PONumber,
            PODate = p.PODate,
            POStatus = p.Status.ToString(),
            POTotalAmount = p.TotalAmount,
            ApprovedBy = p.ApprovedBy,
            ApprovalDate = p.ApprovalDate,
            VendorCode = p.Vendor.VendorCode,
            VendorName = p.Vendor.VendorName,
            PaymentTerms = p.Vendor.PaymentTerms,
            LineItems = p.Details.Select(d => new PoLineSubreportItemDto
            {
                PODetailId = d.Id,
                ItemId = d.ItemId,
                ItemSKU = d.InventoryItem.ItemSKU,
                ItemDescription = d.InventoryItem.ItemName,
                QuantityOrdered = d.QuantityOrdered,
                POUnitPrice = d.UnitPrice,
                POLineTotal = d.LineTotal,
                QuantityPendingReceipt = d.QuantityOrdered - (p.GoodsReceiptNotes.SelectMany(g => g.Details).Where(grd => grd.PODetailId == d.Id).Sum(grd => (int?)grd.QuantityAccepted) ?? 0)
            }).ToList(),
            GoodsReceipts = p.GoodsReceiptNotes.SelectMany(g => g.Details.Select(grd => new GrnReceivingSubreportItemDto
            {
                GRNNumber = g.GRNNumber,
                ReceivedDate = g.ReceivedDate,
                ReceivedBy = g.ReceivedBy,
                QuantityReceived = grd.QuantityReceived,
                QuantityAccepted = grd.QuantityAccepted,
                QuantityRejected = grd.QuantityRejected
            })).ToList(),
            APInvoices = p.APInvoices.Select(a => new ApMatchSubreportItemDto
            {
                APInvoiceNumber = a.APInvoiceNumber,
                APInvoiceDate = a.InvoiceDate,
                APInvoiceTotal = a.TotalAmount,
                ThreeWayMatchStatus = a.MatchStatus.ToString(),
                APPaymentStatus = a.PaymentStatus,
                UnitPriceVariance = 0.00m
            }).ToList()
        });
    }
}
