-- ===============================================================================
-- ERP Purchase Order Details & Subreports Data Source Query
-- Primary Purpose: Master-Subreport Data Provider for Crystal Reports P2P Audits
-- Structure: Unified Parent-Child Relational Dataset with Hierarchical Grouping Keys
-- Engine Compatibility: SQL Server 2022 / Oracle 19c Compatible
-- ===============================================================================

SELECT 
    po.POId AS MasterPOId,
    po.PONumber,
    po.PODate,
    po.Status AS POStatus,
    po.TotalAmount AS POTotalAmount,
    po.ApprovedBy,
    po.ApprovalDate,
    
    -- Vendor Master Info
    v.VendorCode,
    v.VendorName,
    v.PaymentTerms,
    v.Email AS VendorEmail,

    -- Requisition Linkage
    pr.RequisitionNumber,
    pr.RequestedBy AS Requisitioner,

    -- PO Line Details (Subreport 1 Dataset)
    pod.PODetailId,
    pod.ItemId,
    inv.ItemSKU,
    inv.ItemName AS ItemDescription,
    pod.QuantityOrdered,
    pod.UnitPrice AS POUnitPrice,
    pod.LineTotal AS POLineTotal,

    -- Goods Receipt Details (Subreport 2 Dataset - Receiving Audit)
    grn.GRNNumber,
    grn.ReceivedDate,
    grn.ReceivedBy,
    grd.QuantityReceived,
    grd.QuantityAccepted,
    grd.QuantityRejected,

    -- Accounts Payable Invoice Match (Subreport 3 Dataset - 3-Way Matching Engine)
    api.APInvoiceNumber,
    api.InvoiceDate AS APInvoiceDate,
    api.TotalAmount AS APInvoiceTotal,
    api.MatchStatus AS ThreeWayMatchStatus,
    api.PaymentStatus AS APPaymentStatus,

    -- Quantity Variance Audit Column for Subreport Display
    (pod.QuantityOrdered - ISNULL(grd.QuantityAccepted, 0)) AS QuantityPendingReceipt,

    -- Price Variance Audit Column (PO Line Price vs AP Invoice Unit Price)
    CASE 
        WHEN api.TotalAmount IS NOT NULL AND pod.QuantityOrdered > 0 
        THEN (api.TotalAmount / pod.QuantityOrdered) - pod.UnitPrice 
        ELSE 0.00 
    END AS UnitPriceVariance

FROM dbo.PurchaseOrders po
INNER JOIN dbo.Vendors v ON po.VendorId = v.VendorId
LEFT JOIN dbo.PurchaseRequisitions pr ON po.RequisitionId = pr.RequisitionId
INNER JOIN dbo.PurchaseOrderDetails pod ON po.POId = pod.POId
INNER JOIN dbo.Inventory inv ON pod.ItemId = inv.ItemId
LEFT JOIN dbo.GoodsReceiptNotes grn ON po.POId = grn.POId
LEFT JOIN dbo.GoodsReceiptDetails grd ON grn.GRNId = grd.GRNId AND pod.PODetailId = grd.PODetailId
LEFT JOIN dbo.AccountsPayableInvoices api ON po.POId = api.POId AND (grn.GRNId IS NULL OR api.GRNId = grn.GRNId)
ORDER BY po.POId DESC, pod.PODetailId ASC;
GO

-- ===============================================================================
-- OPTIONAL: JSON Hierarchical Payload for Subreport Engine Consumption (.NET 8)
-- ===============================================================================

SELECT 
    po.POId,
    po.PONumber,
    po.PODate,
    po.Status AS POStatus,
    po.TotalAmount,
    v.VendorName,
    v.VendorCode,
    (
        SELECT 
            pod.PODetailId,
            inv.ItemSKU,
            inv.ItemName,
            pod.QuantityOrdered,
            pod.UnitPrice,
            pod.LineTotal
        FROM dbo.PurchaseOrderDetails pod
        INNER JOIN dbo.Inventory inv ON pod.ItemId = inv.ItemId
        WHERE pod.POId = po.POId
        FOR JSON PATH
    ) AS LineItemsSubreport,
    (
        SELECT 
            grn.GRNNumber,
            grn.ReceivedDate,
            grn.ReceivedBy,
            grd.QuantityReceived,
            grd.QuantityAccepted,
            grd.QuantityRejected
        FROM dbo.GoodsReceiptNotes grn
        INNER JOIN dbo.GoodsReceiptDetails grd ON grn.GRNId = grd.GRNId
        WHERE grn.POId = po.POId
        FOR JSON PATH
    ) AS GoodsReceiptSubreport,
    (
        SELECT 
            api.APInvoiceNumber,
            api.InvoiceDate,
            api.TotalAmount,
            api.MatchStatus,
            api.PaymentStatus
        FROM dbo.AccountsPayableInvoices api
        WHERE api.POId = po.POId
        FOR JSON PATH
    ) AS AccountsPayableSubreport
FROM dbo.PurchaseOrders po
INNER JOIN dbo.Vendors v ON po.VendorId = v.VendorId
ORDER BY po.POId DESC
FOR JSON PATH, ROOT('PurchaseOrders');
GO
