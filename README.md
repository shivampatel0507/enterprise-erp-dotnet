# Enterprise Modular ERP Backend & Reporting Engine (.NET 8 / SQL Server 2022 / Oracle 19c)

This repository showcases an enterprise-ready, modular ERP backend and Crystal Reports data provider engine engineered specifically for an **IT Executive (.NET / SQL / ERP)** portfolio.

---

## 🏛️ Architectural Blueprint: Clean Architecture (Onion Architecture)

```
  +-------------------------------------------------------------+
  |                        ERP.WebApi                           |
  | (Controllers, Swagger OpenAPI, ERP Error Middleware)        |
  +------------------------------+------------------------------+
                                 |
  +------------------------------v------------------------------+
  |                      ERP.Infrastructure                     |
  | (EF Core 8 / Dapper Data Access, DB Exception Analyzer)     |
  +------------------------------+------------------------------+
                                 |
  +------------------------------v------------------------------+
  |                       ERP.Application                       |
  | (Services, Workflow State Machines, Crystal DTO Datasets)   |
  +------------------------------+------------------------------+
                                 |
  +------------------------------v------------------------------+
  |                         ERP.Domain                          |
  | (Entities, Workflow Enums, Domain Exceptions, Audit Models)   |
  +-------------------------------------------------------------+
```

---

## 🔄 Core Functional Modules & State Machines

### 1. Order-to-Cash (O2C) Module
- **Entities**: `Customers`, `Inventory`, `SalesOrders`, `OrderDetails`, `Invoices`, `Payments`.
- **Workflow State Machine**:
  ```
  [Draft] ---> [Submitted] ---> [InventoryAllocated] ---> [Invoiced] ---> [Paid] ---> [Completed]
      |
      +---> [Cancelled]
  ```
- **Business Rules**:
  - Validates Customer Credit Limits prior to order placement (`CurrentBalance + OrderTotal <= CreditLimit`).
  - Reserves available stock upon `Submitted` state and fulfills allocation upon `Invoice` generation.
  - Automatically adjusts AR Balances and transitions invoice status upon payment receipt.

### 2. Procure-to-Pay (P2P) Module
- **Entities**: `Vendors`, `PurchaseRequisitions`, `PurchaseOrders`, `PurchaseOrderDetails`, `GoodsReceiptNotes` (GRN), `AccountsPayableInvoices`.
- **Workflow State Machine**:
  ```
  [Requisition Draft] ---> [PO Pending Approval] ---> [PO Approved] ---> [GRN Matched] ---> [3-Way Invoice Verified] ---> [PO Closed]
  ```
- **3-Way Matching Engine**:
  - Compares PO Header/Line totals, Goods Received values (`QuantityAccepted * UnitPrice`), and Vendor AP Invoice totals.
  - Places AP Invoice on `VarianceHold` if discrepancy exceeds tolerance; otherwise marks `MatchedSuccess` and closes PO.

---

## 🗄️ Database & Reporting Engine Integration

### Dual Database Compatibility (SQL Server 2022 & Oracle 19c)
- `database/01_schema_sqlserver.sql`: T-SQL DDL script with IDENTITY keys, default constraints, check constraints, clustered PKs, and non-clustered performance indexes.
- `database/02_schema_oracle.sql`: PL/SQL DDL script for Oracle 19c featuring identity columns, NUMBER(18,2) precision, timestamp fields, B-Tree indexes, and cascade constraints.

### Crystal Reports Data Provider Engine
- `database/03_query_executive_sales_aging.sql`: Crosstab AR Aging query utilizing Window Functions (`DENSE_RANK() OVER`, `SUM() OVER`), CTEs, correlated subqueries, and `CASE` pivot buckets (0-30, 31-60, 61-90, 90+ days overdue).
- `database/04_query_po_subreport_dataset.sql`: Relational parent-child query producing nested datasets (Master PO, Line Items, Receiving History, 3-Way Match Verification) and `FOR JSON PATH` schemas optimized for subreport runtime binding.

---

## 🛡️ ERP Troubleshooting & DBA Diagnostic Middleware

- `ErpErrorLoggingMiddleware`: Production-grade error handling middleware capturing database exceptions and domain validation errors.
- `DbExceptionAnalyzer`: Analyzes database error numbers (SQL Server `2601/2627` Unique Key Violations, `547` Foreign Key Faults, `2628` String Truncations; Oracle `ORA-00001`, `ORA-02292`) and enriches log output with actionable **DBA Diagnostic Advice** and correlation IDs for enterprise L2/L3 support workflows.

---

## 🚀 Getting Started

### Prerequisites
- .NET 8 SDK
- SQL Server 2022 / LocalDB OR Oracle 19c Database

### Build & Run
```bash
# Build the solution
dotnet build EnterpriseERP.sln

# Run Web API
dotnet run --project src/ERP.WebApi/ERP.WebApi.csproj
```

Open Swagger UI at `https://localhost:7198/swagger` to test O2C / P2P endpoints and Reporting dataset generators.
