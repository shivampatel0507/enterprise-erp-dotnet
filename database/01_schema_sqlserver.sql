-- ===============================================================================
-- Enterprise Modular ERP Database Schema - SQL Server 2022 Dialect
-- Target Role Showcase: IT Executive (.NET / SQL / ERP)
-- Modules: Order-to-Cash (O2C) & Procure-to-Pay (P2P)
-- ===============================================================================

USE master;
GO

IF NOT EXISTS (SELECT * FROM sys.databases WHERE name = 'EnterpriseERPDB')
BEGIN
    CREATE DATABASE EnterpriseERPDB;
END
GO

USE EnterpriseERPDB;
GO

-- Cleanup existing tables if re-executing
IF OBJECT_ID('dbo.AccountsPayableInvoices', 'U') IS NOT NULL DROP TABLE dbo.AccountsPayableInvoices;
IF OBJECT_ID('dbo.GoodsReceiptDetails', 'U') IS NOT NULL DROP TABLE dbo.GoodsReceiptDetails;
IF OBJECT_ID('dbo.GoodsReceiptNotes', 'U') IS NOT NULL DROP TABLE dbo.GoodsReceiptNotes;
IF OBJECT_ID('dbo.PurchaseOrderDetails', 'U') IS NOT NULL DROP TABLE dbo.PurchaseOrderDetails;
IF OBJECT_ID('dbo.PurchaseOrders', 'U') IS NOT NULL DROP TABLE dbo.PurchaseOrders;
IF OBJECT_ID('dbo.PurchaseRequisitions', 'U') IS NOT NULL DROP TABLE dbo.PurchaseRequisitions;
IF OBJECT_ID('dbo.Vendors', 'U') IS NOT NULL DROP TABLE dbo.Vendors;

IF OBJECT_ID('dbo.Payments', 'U') IS NOT NULL DROP TABLE dbo.Payments;
IF OBJECT_ID('dbo.Invoices', 'U') IS NOT NULL DROP TABLE dbo.Invoices;
IF OBJECT_ID('dbo.OrderDetails', 'U') IS NOT NULL DROP TABLE dbo.OrderDetails;
IF OBJECT_ID('dbo.SalesOrders', 'U') IS NOT NULL DROP TABLE dbo.SalesOrders;
IF OBJECT_ID('dbo.Inventory', 'U') IS NOT NULL DROP TABLE dbo.Inventory;
IF OBJECT_ID('dbo.Customers', 'U') IS NOT NULL DROP TABLE dbo.Customers;
GO

-- ===============================================================================
-- 1. ORDER TO CASH (O2C) CORE TABLES
-- ===============================================================================

-- 1.1 Customers Table
CREATE TABLE dbo.Customers (
    CustomerId INT IDENTITY(1,1) NOT NULL,
    CustomerCode VARCHAR(20) NOT NULL,
    CustomerName NVARCHAR(150) NOT NULL,
    Email NVARCHAR(100) NULL,
    CreditLimit DECIMAL(18, 2) NOT NULL CONSTRAINT DF_Customers_CreditLimit DEFAULT (0.00),
    CurrentBalance DECIMAL(18, 2) NOT NULL CONSTRAINT DF_Customers_CurrentBalance DEFAULT (0.00),
    IsActive BIT NOT NULL CONSTRAINT DF_Customers_IsActive DEFAULT (1),
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Customers_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Customers PRIMARY KEY CLUSTERED (CustomerId),
    CONSTRAINT UQ_Customers_CustomerCode UNIQUE (CustomerCode)
);

-- 1.2 Inventory Table
CREATE TABLE dbo.Inventory (
    ItemId INT IDENTITY(1,1) NOT NULL,
    ItemSKU VARCHAR(30) NOT NULL,
    ItemName NVARCHAR(150) NOT NULL,
    Category NVARCHAR(50) NOT NULL,
    UnitPrice DECIMAL(18, 2) NOT NULL,
    QuantityOnHand INT NOT NULL CONSTRAINT DF_Inventory_OnHand DEFAULT (0),
    QuantityAllocated INT NOT NULL CONSTRAINT DF_Inventory_Allocated DEFAULT (0),
    ReorderLevel INT NOT NULL CONSTRAINT DF_Inventory_Reorder DEFAULT (10),
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Customers_Inventory_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Inventory PRIMARY KEY CLUSTERED (ItemId),
    CONSTRAINT UQ_Inventory_ItemSKU UNIQUE (ItemSKU),
    CONSTRAINT CK_Inventory_Quantities CHECK (QuantityOnHand >= 0 AND QuantityAllocated >= 0 AND QuantityOnHand >= QuantityAllocated)
);

-- 1.3 Sales Orders Table (State Machine: Draft -> Submitted -> InventoryAllocated -> Invoiced -> Paid -> Completed / Cancelled)
CREATE TABLE dbo.SalesOrders (
    OrderId INT IDENTITY(1,1) NOT NULL,
    OrderNumber VARCHAR(30) NOT NULL,
    CustomerId INT NOT NULL,
    OrderDate DATETIME2(7) NOT NULL CONSTRAINT DF_SalesOrders_OrderDate DEFAULT (SYSUTCDATETIME()),
    OrderStatus VARCHAR(30) NOT NULL CONSTRAINT DF_SalesOrders_OrderStatus DEFAULT ('Draft'),
    TotalAmount DECIMAL(18, 2) NOT NULL CONSTRAINT DF_SalesOrders_Total DEFAULT (0.00),
    TaxAmount DECIMAL(18, 2) NOT NULL CONSTRAINT DF_SalesOrders_Tax DEFAULT (0.00),
    ShippingAmount DECIMAL(18, 2) NOT NULL CONSTRAINT DF_SalesOrders_Shipping DEFAULT (0.00),
    GrandTotal DECIMAL(18, 2) NOT NULL CONSTRAINT DF_SalesOrders_GrandTotal DEFAULT (0.00),
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_SalesOrders_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_SalesOrders PRIMARY KEY CLUSTERED (OrderId),
    CONSTRAINT UQ_SalesOrders_OrderNumber UNIQUE (OrderNumber),
    CONSTRAINT FK_SalesOrders_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers (CustomerId),
    CONSTRAINT CK_SalesOrders_Status CHECK (OrderStatus IN ('Draft', 'Submitted', 'InventoryAllocated', 'Invoiced', 'Paid', 'Completed', 'Cancelled'))
);

-- 1.4 Order Details Table
CREATE TABLE dbo.OrderDetails (
    OrderDetailId INT IDENTITY(1,1) NOT NULL,
    OrderId INT NOT NULL,
    ItemId INT NOT NULL,
    QuantityOrdered INT NOT NULL,
    UnitPrice DECIMAL(18, 2) NOT NULL,
    DiscountAmount DECIMAL(18, 2) NOT NULL CONSTRAINT DF_OrderDetails_Discount DEFAULT (0.00),
    LineTotal DECIMAL(18, 2) NOT NULL,
    CONSTRAINT PK_OrderDetails PRIMARY KEY CLUSTERED (OrderDetailId),
    CONSTRAINT FK_OrderDetails_SalesOrders FOREIGN KEY (OrderId) REFERENCES dbo.SalesOrders (OrderId) ON DELETE CASCADE,
    CONSTRAINT FK_OrderDetails_Inventory FOREIGN KEY (ItemId) REFERENCES dbo.Inventory (ItemId),
    CONSTRAINT CK_OrderDetails_Quantity CHECK (QuantityOrdered > 0)
);

-- 1.5 Invoices Table (AR Aging Source)
CREATE TABLE dbo.Invoices (
    InvoiceId INT IDENTITY(1,1) NOT NULL,
    InvoiceNumber VARCHAR(30) NOT NULL,
    OrderId INT NOT NULL,
    CustomerId INT NOT NULL,
    InvoiceDate DATETIME2(7) NOT NULL CONSTRAINT DF_Invoices_InvoiceDate DEFAULT (SYSUTCDATETIME()),
    DueDate DATETIME2(7) NOT NULL,
    InvoiceStatus VARCHAR(20) NOT NULL CONSTRAINT DF_Invoices_Status DEFAULT ('Unpaid'),
    TotalAmount DECIMAL(18, 2) NOT NULL,
    BalanceDue DECIMAL(18, 2) NOT NULL,
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Invoices_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Invoices PRIMARY KEY CLUSTERED (InvoiceId),
    CONSTRAINT UQ_Invoices_InvoiceNumber UNIQUE (InvoiceNumber),
    CONSTRAINT FK_Invoices_SalesOrders FOREIGN KEY (OrderId) REFERENCES dbo.SalesOrders (OrderId),
    CONSTRAINT FK_Invoices_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers (CustomerId),
    CONSTRAINT CK_Invoices_Status CHECK (InvoiceStatus IN ('Unpaid', 'PartiallyPaid', 'Paid', 'Cancelled'))
);

-- 1.6 Payments Table
CREATE TABLE dbo.Payments (
    PaymentId INT IDENTITY(1,1) NOT NULL,
    PaymentNumber VARCHAR(30) NOT NULL,
    InvoiceId INT NOT NULL,
    CustomerId INT NOT NULL,
    PaymentDate DATETIME2(7) NOT NULL CONSTRAINT DF_Payments_PaymentDate DEFAULT (SYSUTCDATETIME()),
    PaymentAmount DECIMAL(18, 2) NOT NULL,
    PaymentMethod VARCHAR(30) NOT NULL,
    TransactionReference VARCHAR(100) NULL,
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Payments_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Payments PRIMARY KEY CLUSTERED (PaymentId),
    CONSTRAINT UQ_Payments_PaymentNumber UNIQUE (PaymentNumber),
    CONSTRAINT FK_Payments_Invoices FOREIGN KEY (InvoiceId) REFERENCES dbo.Invoices (InvoiceId),
    CONSTRAINT FK_Payments_Customers FOREIGN KEY (CustomerId) REFERENCES dbo.Customers (CustomerId),
    CONSTRAINT CK_Payments_Amount CHECK (PaymentAmount > 0)
);


-- ===============================================================================
-- 2. PROCURE TO PAY (P2P) CORE TABLES
-- ===============================================================================

-- 2.1 Vendors Table
CREATE TABLE dbo.Vendors (
    VendorId INT IDENTITY(1,1) NOT NULL,
    VendorCode VARCHAR(20) NOT NULL,
    VendorName NVARCHAR(150) NOT NULL,
    PaymentTerms VARCHAR(30) NOT NULL CONSTRAINT DF_Vendors_Terms DEFAULT ('Net30'),
    Email NVARCHAR(100) NULL,
    Phone VARCHAR(20) NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Vendors_IsActive DEFAULT (1),
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_Vendors_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_Vendors PRIMARY KEY CLUSTERED (VendorId),
    CONSTRAINT UQ_Vendors_VendorCode UNIQUE (VendorCode)
);

-- 2.2 Purchase Requisitions Table
CREATE TABLE dbo.PurchaseRequisitions (
    RequisitionId INT IDENTITY(1,1) NOT NULL,
    RequisitionNumber VARCHAR(30) NOT NULL,
    RequestedBy NVARCHAR(100) NOT NULL,
    RequestDate DATETIME2(7) NOT NULL CONSTRAINT DF_PurchaseRequisitions_RequestDate DEFAULT (SYSUTCDATETIME()),
    Status VARCHAR(30) NOT NULL CONSTRAINT DF_PurchaseRequisitions_Status DEFAULT ('PendingApproval'),
    TotalEstimatedCost DECIMAL(18, 2) NOT NULL CONSTRAINT DF_PurchaseRequisitions_Cost DEFAULT (0.00),
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_PurchaseRequisitions_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_PurchaseRequisitions PRIMARY KEY CLUSTERED (RequisitionId),
    CONSTRAINT UQ_PurchaseRequisitions_Number UNIQUE (RequisitionNumber),
    CONSTRAINT CK_PurchaseRequisitions_Status CHECK (Status IN ('Draft', 'PendingApproval', 'Approved', 'Rejected', 'ConvertedToPO'))
);

-- 2.3 Purchase Orders Table
CREATE TABLE dbo.PurchaseOrders (
    POId INT IDENTITY(1,1) NOT NULL,
    PONumber VARCHAR(30) NOT NULL,
    VendorId INT NOT NULL,
    RequisitionId INT NULL,
    PODate DATETIME2(7) NOT NULL CONSTRAINT DF_PurchaseOrders_PODate DEFAULT (SYSUTCDATETIME()),
    Status VARCHAR(30) NOT NULL CONSTRAINT DF_PurchaseOrders_Status DEFAULT ('Draft'),
    TotalAmount DECIMAL(18, 2) NOT NULL CONSTRAINT DF_PurchaseOrders_Total DEFAULT (0.00),
    ApprovedBy NVARCHAR(100) NULL,
    ApprovalDate DATETIME2(7) NULL,
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_PurchaseOrders_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_PurchaseOrders PRIMARY KEY CLUSTERED (POId),
    CONSTRAINT UQ_PurchaseOrders_PONumber UNIQUE (PONumber),
    CONSTRAINT FK_PurchaseOrders_Vendors FOREIGN KEY (VendorId) REFERENCES dbo.Vendors (VendorId),
    CONSTRAINT FK_PurchaseOrders_Requisitions FOREIGN KEY (RequisitionId) REFERENCES dbo.PurchaseRequisitions (RequisitionId),
    CONSTRAINT CK_PurchaseOrders_Status CHECK (Status IN ('Draft', 'PendingApproval', 'Approved', 'GRNMatched', 'InvoiceVerified', 'Closed', 'Cancelled'))
);

-- 2.4 Purchase Order Details Table
CREATE TABLE dbo.PurchaseOrderDetails (
    PODetailId INT IDENTITY(1,1) NOT NULL,
    POId INT NOT NULL,
    ItemId INT NOT NULL,
    QuantityOrdered INT NOT NULL,
    UnitPrice DECIMAL(18, 2) NOT NULL,
    LineTotal DECIMAL(18, 2) NOT NULL,
    CONSTRAINT PK_PurchaseOrderDetails PRIMARY KEY CLUSTERED (PODetailId),
    CONSTRAINT FK_PurchaseOrderDetails_PO FOREIGN KEY (POId) REFERENCES dbo.PurchaseOrders (POId) ON DELETE CASCADE,
    CONSTRAINT FK_PurchaseOrderDetails_Inventory FOREIGN KEY (ItemId) REFERENCES dbo.Inventory (ItemId),
    CONSTRAINT CK_PurchaseOrderDetails_Qty CHECK (QuantityOrdered > 0)
);

-- 2.5 Goods Receipt Notes (GRN) Table
CREATE TABLE dbo.GoodsReceiptNotes (
    GRNId INT IDENTITY(1,1) NOT NULL,
    GRNNumber VARCHAR(30) NOT NULL,
    POId INT NOT NULL,
    VendorId INT NOT NULL,
    ReceivedDate DATETIME2(7) NOT NULL CONSTRAINT DF_GRN_ReceivedDate DEFAULT (SYSUTCDATETIME()),
    ReceivedBy NVARCHAR(100) NOT NULL,
    Status VARCHAR(30) NOT NULL CONSTRAINT DF_GRN_Status DEFAULT ('Received'),
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_GRN_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_GoodsReceiptNotes PRIMARY KEY CLUSTERED (GRNId),
    CONSTRAINT UQ_GoodsReceiptNotes_GRNNumber UNIQUE (GRNNumber),
    CONSTRAINT FK_GoodsReceiptNotes_PO FOREIGN KEY (POId) REFERENCES dbo.PurchaseOrders (POId),
    CONSTRAINT FK_GoodsReceiptNotes_Vendors FOREIGN KEY (VendorId) REFERENCES dbo.Vendors (VendorId)
);

-- 2.6 Goods Receipt Details Table
CREATE TABLE dbo.GoodsReceiptDetails (
    GRNDetailId INT IDENTITY(1,1) NOT NULL,
    GRNId INT NOT NULL,
    PODetailId INT NOT NULL,
    ItemId INT NOT NULL,
    QuantityReceived INT NOT NULL,
    QuantityAccepted INT NOT NULL,
    QuantityRejected INT NOT NULL CONSTRAINT DF_GRNDetails_Rejected DEFAULT (0),
    CONSTRAINT PK_GoodsReceiptDetails PRIMARY KEY CLUSTERED (GRNDetailId),
    CONSTRAINT FK_GoodsReceiptDetails_GRN FOREIGN KEY (GRNId) REFERENCES dbo.GoodsReceiptNotes (GRNId) ON DELETE CASCADE,
    CONSTRAINT FK_GoodsReceiptDetails_PODetail FOREIGN KEY (PODetailId) REFERENCES dbo.PurchaseOrderDetails (PODetailId),
    CONSTRAINT FK_GoodsReceiptDetails_Inventory FOREIGN KEY (ItemId) REFERENCES dbo.Inventory (ItemId)
);

-- 2.7 Accounts Payable (AP) Invoices Table (3-Way Matching Engine)
CREATE TABLE dbo.AccountsPayableInvoices (
    APInvoiceId INT IDENTITY(1,1) NOT NULL,
    APInvoiceNumber VARCHAR(30) NOT NULL,
    POId INT NOT NULL,
    GRNId INT NOT NULL,
    VendorId INT NOT NULL,
    InvoiceDate DATETIME2(7) NOT NULL,
    DueDate DATETIME2(7) NOT NULL,
    TotalAmount DECIMAL(18, 2) NOT NULL,
    MatchStatus VARCHAR(30) NOT NULL CONSTRAINT DF_APInvoices_MatchStatus DEFAULT ('PendingMatch'),
    PaymentStatus VARCHAR(30) NOT NULL CONSTRAINT DF_APInvoices_PaymentStatus DEFAULT ('Unpaid'),
    CreatedAt DATETIME2(7) NOT NULL CONSTRAINT DF_APInvoices_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_AccountsPayableInvoices PRIMARY KEY CLUSTERED (APInvoiceId),
    CONSTRAINT UQ_AccountsPayableInvoices_Number UNIQUE (APInvoiceNumber),
    CONSTRAINT FK_APInvoices_PO FOREIGN KEY (POId) REFERENCES dbo.PurchaseOrders (POId),
    CONSTRAINT FK_APInvoices_GRN FOREIGN KEY (GRNId) REFERENCES dbo.GoodsReceiptNotes (GRNId),
    CONSTRAINT FK_APInvoices_Vendors FOREIGN KEY (VendorId) REFERENCES dbo.Vendors (VendorId),
    CONSTRAINT CK_APInvoices_MatchStatus CHECK (MatchStatus IN ('PendingMatch', 'MatchedSuccess', 'VarianceHold', 'Rejected'))
);

-- ===============================================================================
-- 3. INDEXING STRATEGY FOR HIGH TRANSACTIONAL & REPORTING PERFORMANCE
-- ===============================================================================

-- Non-Clustered Indexes on Foreign Keys and High Frequency Search Filters
CREATE NONCLUSTERED INDEX IX_SalesOrders_CustomerId_Date ON dbo.SalesOrders (CustomerId, OrderDate) INCLUDE (OrderStatus, GrandTotal);
CREATE NONCLUSTERED INDEX IX_Invoices_DueDate_Status ON dbo.Invoices (DueDate, InvoiceStatus) INCLUDE (CustomerId, BalanceDue, TotalAmount);
CREATE NONCLUSTERED INDEX IX_Payments_InvoiceId ON dbo.Payments (InvoiceId, PaymentDate);
CREATE NONCLUSTERED INDEX IX_PurchaseOrders_Vendor_Status ON dbo.PurchaseOrders (VendorId, Status) INCLUDE (TotalAmount);
CREATE NONCLUSTERED INDEX IX_GRN_POId ON dbo.GoodsReceiptNotes (POId, ReceivedDate);
CREATE NONCLUSTERED INDEX IX_APInvoices_PO_GRN ON dbo.AccountsPayableInvoices (POId, GRNId, MatchStatus);
GO
