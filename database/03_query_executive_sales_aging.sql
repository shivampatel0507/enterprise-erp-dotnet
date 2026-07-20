-- ===============================================================================
-- ERP Executive Sales Performance & Accounts Receivable (AR) Aging Crosstab Query
-- Primary Purpose: Native Data Source for Crystal Reports Executive Dashboard
-- Technologies: Joins, CTEs, Window Functions (DENSE_RANK, SUM OVER), Correlated Subquery
-- Engine Compatibility: SQL Server 2022 & ANSI SQL (Oracle 19c Compatible syntax)
-- ===============================================================================

WITH CustomerSalesSummary AS (
    SELECT 
        c.CustomerId,
        c.CustomerCode,
        c.CustomerName,
        c.CreditLimit,
        c.CurrentBalance,
        COUNT(DISTINCT so.OrderId) AS TotalOrdersPlaced,
        ISNULL(SUM(so.GrandTotal), 0.00) AS LifetimeSalesAmount,
        -- Window Function: Calculate Customer Rank based on Total Sales Revenue
        DENSE_RANK() OVER (ORDER BY ISNULL(SUM(so.GrandTotal), 0.00) DESC) AS SalesRank,
        -- Window Function: Total Aggregate Revenue across entire company for percentage share calculation
        SUM(ISNULL(SUM(so.GrandTotal), 0.00)) OVER () AS TotalCompanyRevenue
    FROM dbo.Customers c
    LEFT JOIN dbo.SalesOrders so 
        ON c.CustomerId = so.CustomerId 
        AND so.OrderStatus NOT IN ('Cancelled', 'Draft')
    GROUP BY c.CustomerId, c.CustomerCode, c.CustomerName, c.CreditLimit, c.CurrentBalance
),
InvoiceAgingDetails AS (
    SELECT 
        inv.CustomerId,
        COUNT(inv.InvoiceId) AS TotalActiveInvoices,
        SUM(inv.TotalAmount) AS TotalInvoicedAmount,
        SUM(inv.BalanceDue) AS TotalBalanceDue,
        -- Crosstab Pivoting: Aging Buckets based on Days Overdue
        SUM(CASE 
                WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) <= 30 THEN inv.BalanceDue 
                ELSE 0.00 
            END) AS Aging_0_30_Days,
        SUM(CASE 
                WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) BETWEEN 31 AND 60 THEN inv.BalanceDue 
                ELSE 0.00 
            END) AS Aging_31_60_Days,
        SUM(CASE 
                WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) BETWEEN 61 AND 90 THEN inv.BalanceDue 
                ELSE 0.00 
            END) AS Aging_61_90_Days,
        SUM(CASE 
                WHEN DATEDIFF(DAY, inv.DueDate, GETUTCDATE()) > 90 THEN inv.BalanceDue 
                ELSE 0.00 
            END) AS Aging_Over_90_Days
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
    
    -- Correlated Subquery: Fetch Last Order Date dynamically for executive insight
    (SELECT MAX(so_sub.OrderDate) 
     FROM dbo.SalesOrders so_sub 
     WHERE so_sub.CustomerId = css.CustomerId) AS LastOrderDate,

    -- Percentage of Total Sales Contribution
    CASE 
        WHEN css.TotalCompanyRevenue > 0 
        THEN CAST((css.LifetimeSalesAmount / css.TotalCompanyRevenue) * 100 AS DECIMAL(5,2))
        ELSE 0.00 
    END AS RevenueContributionPct,

    ISNULL(iad.TotalActiveInvoices, 0) AS OpenInvoiceCount,
    ISNULL(iad.TotalInvoicedAmount, 0.00) AS TotalInvoicedAmount,
    ISNULL(iad.TotalBalanceDue, 0.00) AS TotalBalanceDue,
    
    -- Crosstab AR Aging Columns for Crystal Reports Matrix Section
    ISNULL(iad.Aging_0_30_Days, 0.00) AS Current_0_to_30_Days,
    ISNULL(iad.Aging_31_60_Days, 0.00) AS Aging_31_to_60_Days,
    ISNULL(iad.Aging_61_90_Days, 0.00) AS Aging_61_to_90_Days,
    ISNULL(iad.Aging_Over_90_Days, 0.00) AS Overdue_Above_90_Days,

    -- Risk Flagging Logic for Executive Management
    CASE 
        WHEN ISNULL(iad.Aging_Over_90_Days, 0.00) > 0 THEN 'CRITICAL: High Overdue Risk'
        WHEN css.CurrentBalance > css.CreditLimit THEN 'WARNING: Credit Limit Exceeded'
        ELSE 'NORMAL: Good Standing'
    END AS AccountRiskStatus

FROM CustomerSalesSummary css
LEFT JOIN InvoiceAgingDetails iad ON css.CustomerId = iad.CustomerId
ORDER BY css.SalesRank ASC;
