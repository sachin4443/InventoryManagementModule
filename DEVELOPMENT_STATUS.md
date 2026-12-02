# Development Status – Inventory Management – One Solution

Last updated: 2026-12-02 (UI redesign). This file is the hand-over record for continuing development in later sessions. Status values are strict: **Done** means implemented end-to-end (database → API → UI) and exercised by automated tests or the browser acceptance run; **Partial** names exactly what is missing; nothing incomplete is marked Done.

## Phase summary

| Phase | Status |
|---|---|
| 1 Foundation – solution, PostgreSQL/EF Core, auto create + migrate, first-run setup, auth/JWT/refresh, tenant architecture | Done |
| 2 SaaS administration – root dashboard, business types, inventory levels, module templates, organisation provisioning, dynamic menus, plans, licence keys | Done |
| 3 Organisation administration – dashboard, branding, settings, employees, roles/permissions, departments, branches, warehouses | Done |
| 4 Core inventory – products, categories, units, balances, ledger, inward, outward, adjustments, transfers, stock audit | Done |
| 5 Business modules – purchase, GRN, sales, returns, suppliers, customers, assets, manufacturing, business-specific screens | Done (see partial items) |
| 6 Advanced – barcode/QR, batch/serial/expiry, approvals, notifications, tasks, reports, Tally | Done (Tally verified with mock server only) |
| 7 Quality & deployment – security, isolation tests, automated tests, backup/restore, installers, PDF documentation | Done |
| 8 ERP expansion – named-user licence seats, GST engine + e-invoice / e-way bill, third-party work orders, routing / MRP, double-entry finance, CRM, HRMS & payroll, process flows | Done (GSP API not verified against a live provider) |

## Module status

| Module | Status | Notes |
|---|---|---|
| First-run setup (token-protected) + CLI bootstrap | Done | `/setup`, `bootstrap-root` command; setup disabled after install |
| Authentication: login, lockout, rate limit, JWT, refresh rotation + reuse detection, sessions, change/forgot/reset password, email verification | Done | Email delivery needs SMTP configuration |
| Tenant isolation | Done | Named global filters + SaveChanges guard + reference validation; integration tests |
| Root dashboard (MRR/ARR, health, charts) | Done | |
| Organisations: create/provision (transactional), edit, activate/suspend/deactivate, safeguarded delete, reset admin password, usage, users, login history, activity, branding, modules & feature actions, business type/level change | Done | |
| Business types (incl. custom), inventory levels, module catalogue, module templates (create/edit/duplicate/default roles) | Done | |
| Subscription plans incl. permanent Free plan; limits enforcement (users, products, warehouses, branches, storage) | Done | |
| Licence keys (ECDSA P-256), activation (online + .lic file), verify, revoke, reissue, history, duplicate prevention | Done | |
| Subscription expiry: grace, read-only, write block (402), alerts, renewal | Done | |
| Payments (subscription) | Done | Manual recording – no payment gateway |
| Organisation dashboard with per-user widget configuration | Done | |
| Settings (general, regional, inventory policy), branding, email/SMS with tests & encrypted secrets, notification templates | Done | SMS adapter is a generic HTTP JSON gateway |
| User personalisation (theme, colour, sidebar, widgets, density, language, date format, notifications) | Done | Language preference stored; UI labels are English only |
| Employees, logins, roles, visual rights tree, data scope, user overrides, warehouse restrictions | Done | |
| Products (all 8 types, variants, kits, images, barcodes, tracking flags), categories (nested), brands, units + conversions | Done | Unit conversions are master data; documents use the product's base unit |
| Warehouses, racks/shelves/bins, branches | Done | Locations can be referenced on lines; no put-away optimisation |
| Stock ledger engine (immutable, reversals, row locks, posting keys, FIFO/LIFO/FEFO/WAC, batches, serials, negative stock policy) | Done | |
| Opening stock, inward, outward, adjustments (increase/decrease/damage/expiry/lost/reconciliation), transfers, reservations, stock audit / cycle count | Done | |
| Batch / serial / expiry, FEFO, expiry alerts, batch recall | Done | |
| Barcode / QR generation, label printing, scanning (keyboard wedge + camera where supported) in documents, POS and audit | Done | Camera scanning needs a browser with BarcodeDetector |
| Purchase: requisition, supplier quotations + comparison, PO + approval, GRN (partial), invoice, return, supplier payments, supplier ledger | Done | "Indent" is the requisition |
| Sales: quotation, order (reservation), online orders + fulfilment, invoice, delivery challan, return + credit note, customer receipts, ledger, credit limit, retail/wholesale price lists, POS | Done | Shipping carrier / marketplace APIs not connected (tracking recorded manually) |
| Assets: register, assignment (+approval), return, transfer, maintenance/repair/AMC, depreciation (SL/WDV), disposal (+approval), software licences, history | Done | |
| Manufacturing: BOM, cost estimate, production / job / printing orders, material issue (WIP), finished goods (partial + final), scrap, QC, costing | Done | Creating production orders and new BOMs was broken by a validation bug until this session (found by the new test, fixed) |
| Work centres, BOM routing, operation time booking → labour cost, work-centre load | Done | No finite-capacity scheduling (load is reported, not levelled) |
| MRP (sales-order + dependent demand, reorder levels, BOM explosion, open POs / production / job work) → requisition + production orders | Done | Single run on demand; no time-phased buckets or lead-time offsetting |
| Third-party work orders: job-worker warehouse, challan (Rule 55 PDF), receipt with material consumption + job-work costing, material return, job-work invoice, ITC-04 register | Done | |
| Named-user licence seats per product (plan + signed licence), assignment UI, enforcement (`NO_LICENCE_SEAT`), trimming on downgrade | Done | |
| GST engine: place of supply, CGST/SGST vs IGST, cess, document & PDF split; GSTR-1 (B2B, B2C, CDNR, HSN), GSTR-3B summary | Done | Reports are for review / filing preparation; no direct GSTN return upload |
| E-invoice: NIC v1.1 JSON + validation, manual IRN recording, cancel (24 h), QR on invoice PDF; GSP generate | Partial | Manual mode verified end-to-end. **GSP API mode not tested against a real GSP / NIC sandbox** (request format follows the common GSP convention) |
| E-way bill: Part A/B JSON, manual EWB recording, validity, vehicle update, cancel; GSP generate | Partial | Same as e-invoice: GSP call untested against a live provider |
| Finance: chart of accounts, automatic postings (purchase / sales invoices & returns, POS, payments, depreciation, payroll), manual vouchers with balance check, reversals, period lock, trial balance, P&L, balance sheet, ledger, day book, ageing, bank reconciliation (manual + statement import) | Done | Periodic inventory (stock value from the stock ledger); no multi-currency, no cost centres, no TDS/TCS on purchases |
| CRM: leads, activities / follow-ups, conversion → customer + opportunity, pipeline Kanban, quotation link, auto-won on sales order, pipeline & lead-source reports | Done | No e-mail campaign / marketing automation |
| HRMS: holidays, leave types, leave apply / approve / cancel with balances, attendance register + self check-in/out, salary structures, payroll (pro-rata, PF, ESI, PT, TDS), payroll journal, salary payment, payslip PDF, self-service, salary / PF-ESI / attendance / leave reports | Done | PT and TDS are per-employee amounts (no state slabs / tax computation); no PF/ESI challan file export; leave carry-forward is not automated |
| Process flows page | Done | |
| Tasks: create, multi-assign, priority, due, checklist, comments, attachments, history, notifications, reminders, overdue | Done | |
| Approval workflows (multi-level, amount threshold) and history | Done | |
| Notifications: in-app (SignalR realtime + polling), email, alerts (low stock, expiry, approvals, transfers, asset returns, tasks, subscription) | Done | SMS notifications are sent only via the test/adapter API, not automatically |
| Reports: 55 reports, PDF/XLSX/CSV/JSON/print, background export queue | Done | |
| Custom report builder: columns, filters, group, sort, date range, saved templates, scheduled email delivery | Done | |
| Tally integration: settings, test/version detection, mappings, master fetch, voucher export (purchase, sales, debit/credit notes, stock journal, payment/receipt), auto sync, sync log, duplicate prevention, XML/CSV file export | Partial | Protocol verified only against the automated mock Tally server; **not tested against a live TallyPrime / Tally.ERP 9**. Import of vouchers from Tally into the platform is not implemented (masters can be fetched for mapping). |
| Files: storage abstraction (local), validation (type/size/magic bytes), quotas, tenant-scoped download, public images | Done | S3 provider not implemented (interface ready) |
| Backup: platform pg_dump (manual/scheduled, checksum, verify, download, retention), organisation JSON export, scripts | Partial | Organisation-level *restore* from a JSON export is not implemented; restore is platform-level via `scripts/db-restore.sh` into a new database |
| Budgets | Partial | Budgets are maintained; no automatic budget-vs-actual check on purchase orders |
| "API Integrations" (Advanced level) | Partial | Full REST API + Swagger with JWT; no per-organisation API keys or webhooks |
| One-command launchers (run.sh / run.ps1 / run.bat) | Done | run.sh executed end-to-end in this environment; run.ps1/run.bat written to the same steps but not executed (no Windows host available) |
| UI/UX redesign: design system (Inter, tokens, light default + dark palette), light collapsible sidebar with icon mode, command palette (Ctrl K), header theme switch, redesigned dashboards / charts / tables / forms / modals / auth screens, 14 px base sizing for 100 % zoom | Done | Theme persisted in user preferences and the browser; verified by the acceptance run in both themes |
| User profile: details, email change (password-confirmed, re-verification), mobile, address, photo upload with preview / replace / remove, password change with strength meter, sessions, recent sign-ins, account information (`GET/PUT /api/v1/me/profile`) | Done | |
| PDF documentation with real screenshots | Done | `docs/pdf/*.pdf` generated by `docs/tools/build_docs.py` |

## Database migrations

| Migration | Contents |
|---|---|
| `InitialCreate` | Complete schema (≈110 tables), indexes, unique filtered indexes, FKs, `xmin` concurrency |
| `ErpExpansion` | 24 tables (licence seats, GST settings, e-invoice, e-way bill, subcontracting, work centres, routing, accounts, journals, finance settings, CRM, HRMS, payroll) and GST columns on documents / lines |

Idempotent SQL: `database/migrations.sql`. New migrations: `scripts/migrate.sh add <Name>`.

## API endpoints

REST API under `/api/v1` (see `docs/API_Documentation.md` / Swagger `/swagger`). Main groups: `setup`, `auth`, `public`, `root/*` (dashboard, organisations, plans, licences, payments, templates, modules, business types, users, audit, settings, backups, jobs), `me`, `dashboard`, `masters/{resource}` (17 resources incl. import/export), `products`, `stock`, `documents/{type}` (18 document types: CRUD, submit, post, cancel, actions, pending-lines, pdf), `payments`, `assets`, `production`, `tasks`, `approvals`, `notifications`, `employees`, `roles`, `settings`, `subscription`, `reports`, `tally`, `backups`, `audit-logs`, `files`, `licence-seats`, `gst`, `subcontracting`, `manufacturing` (routing, operations, MRP), `finance`, `crm`, `hr`; SignalR hub `/hubs/notifications`.

## Frontend screens

Auth: setup, login (org-branded), forgot/reset password, verify email. Root: dashboard, organisations (list/create/detail with 8 tabs), plans, licences, payments, templates, module catalogue, business types, platform admins, audit, backups, settings, profile. Organisation: dashboard, products, categories, brands, units, warehouses, current stock, stock ledger, 18 document types (list/editor/view), reservations, batches/serials, barcode/QR, reorder, suppliers, customers, supplier & customer payments, quotation comparison, POS, asset categories/register/assignments/maintenance/depreciation/disposal/software licences, BOM, production & job orders, quality control, tasks, approvals, approval workflows, budgets, reports, report builder, Tally, employees, departments, designations, branches, roles & rights, settings, branding, email & SMS, subscription, audit logs, backups, profile & preferences, process flows, licence seats, GST dashboard / settings / invoice compliance panel, third-party work orders, work centres & routing, MRP, chart of accounts, vouchers, financial statements, bank reconciliation, finance settings, leads, opportunities pipeline, activities, HR setup, attendance, leaves, payroll, self-service. All screens are responsive (mobile card tables, slide-in navigation).

## Test results (this session)

| Suite | Result |
|---|---|
| Backend xUnit (unit + integration on PostgreSQL) | 40 / 40 passed (incl. GST split, balanced journals, voucher lock, job work, routing / partial output / MRP, CRM conversion, leave + payroll, seat enforcement) |
| Frontend Vitest | 9 / 9 passed |
| Browser acceptance workflow (Playwright, spec §26 steps 1–24 + ERP flows on a fresh install started with `run.sh`, 104 screenshots, light + dark, profile edit and photo upload) | 1 / 1 passed (4.0 min) |
| Smoke: every root and organisation menu page rendered without console/API errors | 72 / 72 pages |

## Bugs found and fixed by the automated runs

* Null JSON values on non-nullable string columns (plans, sales orders) → 500; patcher now keeps non-null defaults.
* Child rows added through navigations were treated as *Modified* (client-side GUID keys) → keys marked never store-generated.
* Asset category reference validated against product categories → validator now uses navigation types.
* Select inputs with numeric values blocked form submission → schema normalises values.
* Production orders and new BOMs could not be created (child rows validated against the unsaved parent) → validator accepts the parent being created.
* Voucher numbers collided across voucher types → per-type prefixes.
* Tally mappings tab crashed on camelCase keys; Swagger generation failed on the file-upload action → both fixed.

## Known issues / limitations

* Tally: no live Tally installation was available – only the mock server was used (see table above).
* SMTP and SMS sending were not tested against real providers (test buttons report the provider response).
* Refresh tokens are kept in browser `localStorage` (convenient for SPA, but exposed to XSS if a script injection ever occurs; CSP is set to reduce that risk).
* `run.ps1` / `run.bat` were not executed on Windows in this session.
* Hangfire was not used; scheduled operations use .NET hosted background services (documented equivalent).
* UI text is English only.
* GST e-invoice / e-way bill **GSP mode** was not exercised against a real GSP or the NIC sandbox (no credentials in this environment); manual mode is fully tested.
* Payroll statutory logic covers common central rules (PF ceiling, ESI threshold); state professional-tax slabs and income-tax computation are not automated.
* Finance uses periodic inventory: COGS is derived from stock values in reports rather than posted per invoice.
