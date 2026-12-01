# Development Status – Inventory Management – One Solution

Last updated: 2026-12-01. This file is the hand-over record for continuing development in later sessions. Status values are strict: **Done** means implemented end-to-end (database → API → UI) and exercised by automated tests or the browser acceptance run; **Partial** names exactly what is missing; nothing incomplete is marked Done.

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
| Manufacturing: BOM, cost estimate, production / job / printing orders, material issue (WIP), finished goods, scrap, QC, costing | Done | Single-step output per order |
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
| PDF documentation with real screenshots | Done | `docs/pdf/*.pdf` generated by `docs/tools/build_docs.py` |

## Database migrations

| Migration | Contents |
|---|---|
| `InitialCreate` | Complete schema (≈110 tables), indexes, unique filtered indexes, FKs, `xmin` concurrency |

Idempotent SQL: `database/migrations.sql`. New migrations: `scripts/migrate.sh add <Name>`.

## API endpoints

REST API under `/api/v1` (see `docs/API_Documentation.md` / Swagger `/swagger`). Main groups: `setup`, `auth`, `public`, `root/*` (dashboard, organisations, plans, licences, payments, templates, modules, business types, users, audit, settings, backups, jobs), `me`, `dashboard`, `masters/{resource}` (17 resources incl. import/export), `products`, `stock`, `documents/{type}` (18 document types: CRUD, submit, post, cancel, actions, pending-lines, pdf), `payments`, `assets`, `production`, `tasks`, `approvals`, `notifications`, `employees`, `roles`, `settings`, `subscription`, `reports`, `tally`, `backups`, `audit-logs`, `files`; SignalR hub `/hubs/notifications`.

## Frontend screens

Auth: setup, login (org-branded), forgot/reset password, verify email. Root: dashboard, organisations (list/create/detail with 8 tabs), plans, licences, payments, templates, module catalogue, business types, platform admins, audit, backups, settings, profile. Organisation: dashboard, products, categories, brands, units, warehouses, current stock, stock ledger, 18 document types (list/editor/view), reservations, batches/serials, barcode/QR, reorder, suppliers, customers, supplier & customer payments, quotation comparison, POS, asset categories/register/assignments/maintenance/depreciation/disposal/software licences, BOM, production & job orders, quality control, tasks, approvals, approval workflows, budgets, reports, report builder, Tally, employees, departments, designations, branches, roles & rights, settings, branding, email & SMS, subscription, audit logs, backups, profile & preferences. All screens are responsive (mobile card tables, slide-in navigation).

## Test results (this session)

| Suite | Result |
|---|---|
| Backend xUnit (unit + integration on PostgreSQL) | 30 / 30 passed |
| Frontend Vitest | 9 / 9 passed |
| Browser acceptance workflow (Playwright, spec §26 steps 1–24 on a fresh install started with `run.sh`, 78 screenshots) | 1 / 1 passed (2.7 min) |
| Smoke: every root and organisation menu page rendered without console/API errors | 72 / 72 pages |

## Bugs found and fixed by the automated runs

* Null JSON values on non-nullable string columns (plans, sales orders) → 500; patcher now keeps non-null defaults.
* Child rows added through navigations were treated as *Modified* (client-side GUID keys) → keys marked never store-generated.
* Asset category reference validated against product categories → validator now uses navigation types.
* Select inputs with numeric values blocked form submission → schema normalises values.
* Tally mappings tab crashed on camelCase keys; Swagger generation failed on the file-upload action → both fixed.

## Known issues / limitations

* Tally: no live Tally installation was available – only the mock server was used (see table above).
* SMTP and SMS sending were not tested against real providers (test buttons report the provider response).
* Refresh tokens are kept in browser `localStorage` (convenient for SPA, but exposed to XSS if a script injection ever occurs; CSP is set to reduce that risk).
* `run.ps1` / `run.bat` were not executed on Windows in this session.
* Hangfire was not used; scheduled operations use .NET hosted background services (documented equivalent).
* UI text is English only.
