# Overview

Base URL: `/api/v1`. **284 operations** in 32 controllers. Interactive documentation (OpenAPI 3 / Swagger UI) is served at `/swagger` by the running API.

## Conventions

* **Authentication:** `Authorization: Bearer <access token>` (JWT, 30 min). Obtain via `POST /api/v1/auth/login`; renew with `POST /api/v1/auth/refresh` (rotating refresh tokens, reuse detection).
* **Envelope:** success → `{ "success": true, "data": … }`; error → `{ "success": false, "code": "…", "message": "…", "errors": { "field": ["…"] } }`.
* **Status codes:** 401 unauthenticated · 402 subscription expired / plan limit · 403 forbidden (permission, module not enabled, suspended organisation) · 404 not found (also for other tenants' records) · 409 conflict / duplicate · 422 validation · 423 locked out · 429 rate limited.
* **Lists:** `page`, `pageSize` (≤ 5000), `search`, `sort`, `desc`, `dateFrom`, `dateTo`; any other query parameter that matches a property is an exact-match filter.
* **Tenancy:** the organisation is resolved from the token – no organisation id is ever accepted from the client for tenant data.
* **Rate limits:** authentication and setup endpoints are limited per IP (default 20/min).

## Generic resources

`/api/v1/masters/{resource}` serves: categories, brands, units, unit-conversions, products, warehouses, warehouse-locations, suppliers, customers, branches, departments, designations, asset-categories, assets, budgets, quality-inspections, asset-maintenance.

`/api/v1/documents/{type}` serves: purchase-requisitions, purchase-quotations, purchase-orders, goods-receipts, purchase-invoices, purchase-returns, sales-quotations, sales-orders, online-orders, sales-invoices, delivery-challans, sales-returns, opening-stock, stock-inward, stock-outward, stock-adjustments, stock-transfers, stock-audits. Lifecycle: `POST` (draft) → `submit` (approval) → `post` (stock / ledger effect) → optional `cancel` (reversal).

# Approvals

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/approvals` |  |
| GET | `/api/v1/approvals/document-types` |  |
| GET | `/api/v1/approvals/pending` |  |
| GET | `/api/v1/approvals/workflows` |  |
| POST | `/api/v1/approvals/workflows` |  |
| DELETE | `/api/v1/approvals/workflows/{id}` |  |
| PUT | `/api/v1/approvals/workflows/{id}` |  |
| POST | `/api/v1/approvals/{id}/approve` |  |
| POST | `/api/v1/approvals/{id}/reject` |  |

# Assets

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/assets/assignments` |  |
| POST | `/api/v1/assets/assignments` |  |
| POST | `/api/v1/assets/assignments/{id}/return` |  |
| GET | `/api/v1/assets/depreciation` |  |
| POST | `/api/v1/assets/depreciation/run` |  |
| GET | `/api/v1/assets/disposals` |  |
| POST | `/api/v1/assets/disposals` |  |
| POST | `/api/v1/assets/transfers` |  |
| GET | `/api/v1/assets/{id}/history` |  |

# AuditLogs

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/audit-logs` |  |

# Auth

| Method | Path | Description |
|---|---|---|
| POST | `/api/v1/auth/change-password` |  |
| POST | `/api/v1/auth/forgot-password` |  |
| POST | `/api/v1/auth/login` |  |
| POST | `/api/v1/auth/logout` |  |
| GET | `/api/v1/auth/me` |  |
| POST | `/api/v1/auth/refresh` |  |
| POST | `/api/v1/auth/reset-password` |  |
| POST | `/api/v1/auth/send-verification` |  |
| GET | `/api/v1/auth/sessions` |  |
| DELETE | `/api/v1/auth/sessions/{id}` |  |
| POST | `/api/v1/auth/verify-email` |  |

# Crm

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/crm/activities/{entityType}/{entityId}` |  |
| POST | `/api/v1/crm/leads/{id}/convert` |  |
| POST | `/api/v1/crm/leads/{id}/status` |  |
| POST | `/api/v1/crm/opportunities/{id}/quotation` |  |
| POST | `/api/v1/crm/opportunities/{id}/stage` |  |
| GET | `/api/v1/crm/pipeline` |  |

# Dashboard

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/dashboard` |  |

# Documents

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/documents/purchase-quotations/compare/{requisitionId}` |  |
| GET | `/api/v1/documents/stock-audits/count-sheet` |  |
| GET | `/api/v1/documents/types` |  |
| GET | `/api/v1/documents/{type}` |  |
| POST | `/api/v1/documents/{type}` |  |
| DELETE | `/api/v1/documents/{type}/{id}` |  |
| GET | `/api/v1/documents/{type}/{id}` |  |
| PUT | `/api/v1/documents/{type}/{id}` |  |
| POST | `/api/v1/documents/{type}/{id}/actions/{action}` |  |
| GET | `/api/v1/documents/{type}/{id}/approvals` |  |
| POST | `/api/v1/documents/{type}/{id}/cancel` |  |
| GET | `/api/v1/documents/{type}/{id}/pdf` |  |
| GET | `/api/v1/documents/{type}/{id}/pending-lines` |  |
| POST | `/api/v1/documents/{type}/{id}/post` |  |
| POST | `/api/v1/documents/{type}/{id}/submit` |  |

# Employees

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/employees` |  |
| POST | `/api/v1/employees` |  |
| DELETE | `/api/v1/employees/{id}` |  |
| GET | `/api/v1/employees/{id}` |  |
| PUT | `/api/v1/employees/{id}` |  |
| PUT | `/api/v1/employees/{id}/permissions` |  |
| POST | `/api/v1/employees/{id}/reset-password` |  |

# Files

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/files` |  |
| POST | `/api/v1/files` |  |
| GET | `/api/v1/files/public/{id}` | Non-sensitive images (logos, product images) for use in <img> tags. |
| DELETE | `/api/v1/files/{id}` |  |
| GET | `/api/v1/files/{id}` |  |

# Finance

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/finance/accounts` |  |
| POST | `/api/v1/finance/bank/clear` |  |
| GET | `/api/v1/finance/bank/{accountId}` |  |
| POST | `/api/v1/finance/bank/{accountId}/statement` |  |
| GET | `/api/v1/finance/settings` |  |
| PUT | `/api/v1/finance/settings` |  |
| GET | `/api/v1/finance/vouchers` |  |
| POST | `/api/v1/finance/vouchers` |  |
| GET | `/api/v1/finance/vouchers/{id}` |  |
| POST | `/api/v1/finance/vouchers/{id}/reverse` |  |

# Gst

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/gst/dashboard` |  |
| GET | `/api/v1/gst/settings` |  |
| PUT | `/api/v1/gst/settings` |  |
| POST | `/api/v1/gst/settings/test` |  |
| GET | `/api/v1/gst/{type}/{id}` |  |
| GET | `/api/v1/gst/{type}/{id}/einvoice-json` | Downloads the NIC e-invoice JSON (for manual upload on the IRP / offline tool). |
| POST | `/api/v1/gst/{type}/{id}/ewaybill` |  |
| POST | `/api/v1/gst/{type}/{id}/ewaybill-json` |  |
| POST | `/api/v1/gst/{type}/{id}/ewaybill/cancel` |  |
| POST | `/api/v1/gst/{type}/{id}/ewaybill/manual` |  |
| POST | `/api/v1/gst/{type}/{id}/ewaybill/vehicle` |  |
| POST | `/api/v1/gst/{type}/{id}/irn` |  |
| POST | `/api/v1/gst/{type}/{id}/irn/cancel` |  |
| POST | `/api/v1/gst/{type}/{id}/irn/manual` |  |

# Hr

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/hr/attendance` |  |
| POST | `/api/v1/hr/attendance` |  |
| GET | `/api/v1/hr/leaves` |  |
| POST | `/api/v1/hr/leaves` |  |
| GET | `/api/v1/hr/leaves/balance/{employeeId}` |  |
| POST | `/api/v1/hr/leaves/{id}/cancel` |  |
| POST | `/api/v1/hr/leaves/{id}/decide` |  |
| GET | `/api/v1/hr/me` |  |
| POST | `/api/v1/hr/me/check` |  |
| GET | `/api/v1/hr/me/leaves` |  |
| GET | `/api/v1/hr/payroll` |  |
| POST | `/api/v1/hr/payroll` |  |
| GET | `/api/v1/hr/payroll/{id}` |  |
| POST | `/api/v1/hr/payroll/{id}/pay` |  |
| POST | `/api/v1/hr/payroll/{id}/post` |  |
| GET | `/api/v1/hr/payslips/{id}/pdf` |  |

# LicenceSeats

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/licence-seats` |  |
| PUT | `/api/v1/licence-seats` |  |

# ManufacturingPlanning

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/manufacturing/boms/{bomId}/operations` |  |
| PUT | `/api/v1/manufacturing/boms/{bomId}/operations` |  |
| GET | `/api/v1/manufacturing/mrp` |  |
| POST | `/api/v1/manufacturing/mrp/apply` |  |
| POST | `/api/v1/manufacturing/operations/{id}/progress` |  |
| GET | `/api/v1/manufacturing/work-centre-load` |  |

# Masters

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/masters/{resource}` |  |
| POST | `/api/v1/masters/{resource}` |  |
| GET | `/api/v1/masters/{resource}/export` |  |
| POST | `/api/v1/masters/{resource}/import` |  |
| DELETE | `/api/v1/masters/{resource}/{id}` |  |
| GET | `/api/v1/masters/{resource}/{id}` |  |
| PUT | `/api/v1/masters/{resource}/{id}` |  |

# Me

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/me/branding` |  |
| GET | `/api/v1/me/menu` |  |
| GET | `/api/v1/me/preferences` |  |
| PUT | `/api/v1/me/preferences` |  |
| GET | `/api/v1/me/profile` |  |
| PUT | `/api/v1/me/profile` |  |

# Notifications

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/notifications` |  |
| POST | `/api/v1/notifications/read-all` |  |
| POST | `/api/v1/notifications/{id}/read` |  |

# OrganisationBackups

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/backups` |  |
| POST | `/api/v1/backups/export` |  |
| GET | `/api/v1/backups/{id}/download` |  |
| POST | `/api/v1/backups/{id}/verify` |  |

# Payments

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/payments/customer` |  |
| POST | `/api/v1/payments/customer` |  |
| POST | `/api/v1/payments/customer/{id}/cancel` |  |
| GET | `/api/v1/payments/ledger/{partyType}/{partyId}` |  |
| GET | `/api/v1/payments/supplier` |  |
| POST | `/api/v1/payments/supplier` |  |
| POST | `/api/v1/payments/supplier/{id}/cancel` |  |

# Production

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/production/boms` |  |
| POST | `/api/v1/production/boms` |  |
| PUT | `/api/v1/production/boms/{id}` |  |
| GET | `/api/v1/production/boms/{id}/estimate` |  |
| GET | `/api/v1/production/orders` |  |
| POST | `/api/v1/production/orders` |  |
| GET | `/api/v1/production/orders/{id}` |  |
| POST | `/api/v1/production/orders/{id}/cancel` |  |
| POST | `/api/v1/production/orders/{id}/complete` |  |
| POST | `/api/v1/production/orders/{id}/issue` |  |
| POST | `/api/v1/production/orders/{id}/release` |  |

# Products

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/products/lookup` | Barcode / QR / SKU / code lookup used by scanners, POS and barcode-based stock operations. |
| POST | `/api/v1/products/{id}/barcodes` |  |
| DELETE | `/api/v1/products/{id}/barcodes/{barcodeId}` |  |
| PUT | `/api/v1/products/{id}/components` |  |
| POST | `/api/v1/products/{id}/generate-barcode` | Generates an EAN-13 compatible internal barcode for a product without one. |
| GET | `/api/v1/products/{id}/stock` |  |
| GET | `/api/v1/products/{id}/variants` |  |
| POST | `/api/v1/products/{id}/variants` | Generates variant products (one per attribute combination) under a parent product. |

# Public

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/public/app-info` |  |
| GET | `/api/v1/public/branding/{code}` | Organisation login-page branding by code. |
| GET | `/api/v1/public/health` |  |

# Reports

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/reports` |  |
| POST | `/api/v1/reports/custom/run` |  |
| GET | `/api/v1/reports/jobs` |  |
| POST | `/api/v1/reports/jobs` |  |
| GET | `/api/v1/reports/jobs/{id}/download` |  |
| GET | `/api/v1/reports/templates` |  |
| POST | `/api/v1/reports/templates` |  |
| DELETE | `/api/v1/reports/templates/{id}` |  |
| POST | `/api/v1/reports/{code}/export` |  |
| POST | `/api/v1/reports/{code}/run` |  |

# Roles

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/roles` |  |
| POST | `/api/v1/roles` |  |
| GET | `/api/v1/roles/module-tree` |  |
| DELETE | `/api/v1/roles/{id}` |  |
| PUT | `/api/v1/roles/{id}` |  |

# Root

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/root/audit` |  |
| GET | `/api/v1/root/backups` |  |
| POST | `/api/v1/root/backups` |  |
| GET | `/api/v1/root/backups/{id}/download` |  |
| POST | `/api/v1/root/backups/{id}/verify` |  |
| GET | `/api/v1/root/business-types` |  |
| POST | `/api/v1/root/business-types` |  |
| PUT | `/api/v1/root/business-types/{id}` |  |
| GET | `/api/v1/root/dashboard` |  |
| GET | `/api/v1/root/inventory-levels` |  |
| POST | `/api/v1/root/jobs/run` | Runs scheduled jobs immediately (subscription status refresh, alerts). |
| GET | `/api/v1/root/licences` |  |
| POST | `/api/v1/root/licences` |  |
| GET | `/api/v1/root/licences/{id}` |  |
| GET | `/api/v1/root/licences/{id}/download` |  |
| POST | `/api/v1/root/licences/{id}/reissue` |  |
| POST | `/api/v1/root/licences/{id}/revoke` |  |
| GET | `/api/v1/root/modules` |  |
| PUT | `/api/v1/root/modules/{code}` |  |
| GET | `/api/v1/root/organisations` |  |
| POST | `/api/v1/root/organisations` |  |
| GET | `/api/v1/root/organisations/{id}` |  |
| PUT | `/api/v1/root/organisations/{id}` |  |
| GET | `/api/v1/root/organisations/{id}/activity` |  |
| PUT | `/api/v1/root/organisations/{id}/branding` |  |
| POST | `/api/v1/root/organisations/{id}/configuration` |  |
| POST | `/api/v1/root/organisations/{id}/delete` |  |
| POST | `/api/v1/root/organisations/{id}/export` |  |
| POST | `/api/v1/root/organisations/{id}/extend` |  |
| GET | `/api/v1/root/organisations/{id}/login-history` |  |
| PUT | `/api/v1/root/organisations/{id}/modules` |  |
| POST | `/api/v1/root/organisations/{id}/reset-admin-password` |  |
| POST | `/api/v1/root/organisations/{id}/status` |  |
| POST | `/api/v1/root/organisations/{id}/subscription` |  |
| GET | `/api/v1/root/organisations/{id}/usage` |  |
| GET | `/api/v1/root/organisations/{id}/users` |  |
| GET | `/api/v1/root/payments` |  |
| POST | `/api/v1/root/payments` |  |
| GET | `/api/v1/root/plans` |  |
| POST | `/api/v1/root/plans` |  |
| DELETE | `/api/v1/root/plans/{id}` |  |
| PUT | `/api/v1/root/plans/{id}` |  |
| GET | `/api/v1/root/settings` |  |
| PUT | `/api/v1/root/settings` |  |
| POST | `/api/v1/root/settings/test-email` |  |
| GET | `/api/v1/root/templates` |  |
| POST | `/api/v1/root/templates` |  |
| GET | `/api/v1/root/templates/resolve` |  |
| DELETE | `/api/v1/root/templates/{id}` |  |
| GET | `/api/v1/root/templates/{id}` |  |
| PUT | `/api/v1/root/templates/{id}` |  |
| POST | `/api/v1/root/templates/{id}/duplicate` |  |
| GET | `/api/v1/root/users` |  |
| POST | `/api/v1/root/users` |  |
| PUT | `/api/v1/root/users/{id}` |  |

# Settings

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/settings/branding` |  |
| PUT | `/api/v1/settings/branding` |  |
| GET | `/api/v1/settings/communication` |  |
| PUT | `/api/v1/settings/communication` |  |
| POST | `/api/v1/settings/communication/test-email` |  |
| POST | `/api/v1/settings/communication/test-sms` |  |
| GET | `/api/v1/settings/general` |  |
| PUT | `/api/v1/settings/general` |  |

# Setup

| Method | Path | Description |
|---|---|---|
| POST | `/api/v1/setup/complete` | Completes first-run setup: creates the first Root Admin. Requires the one-time setup token. |
| POST | `/api/v1/setup/save-database` | Saves the PostgreSQL connection (without password) to appsettings.Local.json. Password must be supplied via DB_PASSWORD environment variable. Restart required. |
| GET | `/api/v1/setup/status` | Installation status (public). Never reveals secrets. |
| POST | `/api/v1/setup/test-database` | Tests a PostgreSQL connection (only before installation). |

# Stock

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/stock/balances` |  |
| GET | `/api/v1/stock/batches` |  |
| POST | `/api/v1/stock/batches/recall` | Batch recall: blocks the batch from sales issue across all warehouses and notifies stock users. |
| GET | `/api/v1/stock/ledger` |  |
| GET | `/api/v1/stock/reorder` |  |
| GET | `/api/v1/stock/reservations` |  |
| POST | `/api/v1/stock/reservations` |  |
| POST | `/api/v1/stock/reservations/{id}/release` |  |
| GET | `/api/v1/stock/serials` |  |

# Subcontracting

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/subcontracting` |  |
| POST | `/api/v1/subcontracting` |  |
| GET | `/api/v1/subcontracting/challans/{movementId}/pdf` |  |
| GET | `/api/v1/subcontracting/{id}` |  |
| POST | `/api/v1/subcontracting/{id}/cancel` |  |
| POST | `/api/v1/subcontracting/{id}/dispatch` |  |
| POST | `/api/v1/subcontracting/{id}/invoice` |  |
| POST | `/api/v1/subcontracting/{id}/receive` |  |
| POST | `/api/v1/subcontracting/{id}/return` |  |

# Subscription

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/subscription` |  |
| POST | `/api/v1/subscription/activate` |  |
| POST | `/api/v1/subscription/activate-file` |  |
| GET | `/api/v1/subscription/public-key` | Public verification key for offline licence validation. |
| POST | `/api/v1/subscription/verify` |  |

# Tally

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/tally/compatibility` |  |
| GET | `/api/v1/tally/export` |  |
| GET | `/api/v1/tally/logs` |  |
| GET | `/api/v1/tally/mappings` |  |
| PUT | `/api/v1/tally/mappings` |  |
| GET | `/api/v1/tally/masters/{type}` |  |
| GET | `/api/v1/tally/settings` |  |
| PUT | `/api/v1/tally/settings` |  |
| POST | `/api/v1/tally/sync` |  |
| POST | `/api/v1/tally/test` |  |

# Tasks

| Method | Path | Description |
|---|---|---|
| GET | `/api/v1/tasks` |  |
| POST | `/api/v1/tasks` |  |
| GET | `/api/v1/tasks/users` |  |
| DELETE | `/api/v1/tasks/{id}` |  |
| GET | `/api/v1/tasks/{id}` |  |
| PUT | `/api/v1/tasks/{id}` |  |
| POST | `/api/v1/tasks/{id}/comments` |  |
| POST | `/api/v1/tasks/{id}/status` |  |
