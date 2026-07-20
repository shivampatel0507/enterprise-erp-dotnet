namespace ERP.Application.DTOs.Reporting;

public class ExecutiveSalesAgingDto
{
    public long SalesRank { get; set; }
    public string CustomerCode { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public decimal CreditLimit { get; set; }
    public decimal LifetimeSalesAmount { get; set; }
    public DateTime? LastOrderDate { get; set; }
    public decimal RevenueContributionPct { get; set; }
    public int OpenInvoiceCount { get; set; }
    public decimal TotalInvoicedAmount { get; set; }
    public decimal TotalBalanceDue { get; set; }
    
    // Crosstab AR Aging Buckets
    public decimal Current_0_to_30_Days { get; set; }
    public decimal Aging_31_to_60_Days { get; set; }
    public decimal Aging_61_to_90_Days { get; set; }
    public decimal Overdue_Above_90_Days { get; set; }
    public string AccountRiskStatus { get; set; } = string.Empty;
}
