# Inventory Management – One Solution

Multi-tenant SaaS ERP & inventory management platform – **ASP.NET Core (.NET 10) + EF Core 10 + PostgreSQL** backend and **React + Vite + TypeScript + Bootstrap 5** frontend.

One application and one database serve many organisations with complete data isolation. A Root Admin creates organisations, chooses their **business type** (General ERP, Retail/Wholesale, Manufacturing, IT Hardware, E-Commerce, Printing/Stationery, Other) and **inventory level** (Basic, Complete, Advanced ERP); the platform then provisions modules, menus, roles, permissions, defaults and a subscription automatically. Organisations run purchase, sales, stock, assets, manufacturing, tasks, approvals, reports and Tally integration on an immutable stock ledger – plus a complete ERP layer:

* **Licensing** – plans and ECDSA-signed licence keys control modules, limits and **named-user seats per product** (Inventory, Purchase, Sales, CRM, Manufacturing, Finance, HRMS, GST).
* **GST** – CGST/SGST/IGST/cess by place of supply, GSTR-1 / GSTR-3B / HSN reports, **e-invoice (IRN + QR)** and **e-way bill** (manual JSON mode or GSP API).
* **Manufacturing** – BOM, routing on work centres, production with partial output, **MRP**, and **third-party work orders** (job-work challans, ITC-04).
* **Finance** – chart of accounts, automatic double-entry postings, vouchers, period lock, bank reconciliation, trial balance, P&L, balance sheet.
* **CRM** – leads, follow-ups, opportunity pipeline, quotation → sales order (auto-won).
* **HRMS** – holidays, leave, attendance, payroll (PF/ESI/PT/TDS), payslips and employee self-service.

The **Process Flows** page in the app links every end-to-end flow (procure-to-pay, lead-to-cash, plan-to-produce, job work, hire-to-pay, record-to-report).

## Quick start

```bash
cp .env.example .env        # set DB_PASSWORD (PostgreSQL on localhost:5431, database InventryMgmt)
./run.sh                    # Windows: .\run.ps1  or  run.bat
```

The launcher checks .NET 10 / Node.js / PostgreSQL, creates and migrates the database, seeds system data, starts the API (`http://localhost:5080`, Swagger at `/swagger`) and the web app (`http://localhost:5173`) and prints the **first-run setup token**. Open the web app, complete the setup (creates the first Root Admin) and sign in.

## Repository layout

```
InventoryManagement.sln
src/
  InventoryManagement.Domain/          entities & enums (tenant, document and ledger model)
  InventoryManagement.Application/     services: access control, provisioning, stock engine, documents,
                                       approvals, reports, licensing, settings, tasks, assets, production
  InventoryManagement.Persistence/     EF Core DbContext (tenant filters, audit, guards), migrations, seeding
  InventoryManagement.Infrastructure/  JWT, ECDSA licence signing, SMTP/SMS, file storage, PDF/Excel/CSV export,
                                       Tally connector, backups, background jobs
  InventoryManagement.API/             REST API /api/v1, middleware, SignalR hub, Swagger, CLI commands
frontend/                              React app (layouts, pages per area, reusable components, e2e tests)
tests/InventoryManagement.Tests/       xUnit unit + integration tests against PostgreSQL
scripts/                               migrate, backup/restore, root bootstrap
database/migrations.sql                idempotent SQL of all migrations
docs/                                  Markdown sources, real screenshots, generated PDFs (docs/pdf)
run.sh · run.ps1 · run.bat             one-command launchers
```

## Documentation

| Document | Source | PDF |
|---|---|---|
| Complete User Manual & System Administration Guide | `docs/Complete_User_Manual.md` | `docs/pdf/Complete_User_Manual.pdf` |
| Installation Guide | `docs/Installation_Guide.md` | `docs/pdf/Installation_Guide.pdf` |
| Database Documentation (generated from the live schema) | `docs/Database_Documentation.md` | `docs/pdf/Database_Documentation.pdf` |
| API Documentation (generated from Swagger) | `docs/API_Documentation.md` | `docs/pdf/API_Documentation.pdf` |
| Administrator Guide | `docs/Administrator_Guide.md` | `docs/pdf/Administrator_Guide.pdf` |

Screenshots in `docs/screenshots` are captured from the running application by the end-to-end acceptance test (`frontend/e2e/acceptance.spec.ts`). Rebuild the PDFs with `python3 docs/tools/build_docs.py`.

## Tests

```bash
DB_PASSWORD=... dotnet test          # backend unit + integration tests (database InventryMgmt_Test)
cd frontend && npm test              # frontend unit tests (Vitest)
cd frontend && npm run e2e           # full acceptance workflow in a browser (fresh instance required)
```

Development progress, implemented scope, test results and known limitations are tracked in [DEVELOPMENT_STATUS.md](DEVELOPMENT_STATUS.md).
