# 1. Software Introduction

**Inventory Management – One Solution** is a multi-tenant SaaS ERP and inventory platform. One installation (one application and one PostgreSQL database) serves many organisations; every organisation's products, stock, people, documents, reports, settings and files are isolated from every other organisation.

The platform has two faces:

* **Root Admin panel** (`/root`) – used by the SaaS operator to create organisations, choose their business type and inventory level, manage subscription plans and signed licence keys, configure module templates, and monitor the platform.
* **Organisation panel** (`/app`) – used by each organisation's administrator and employees. Menus, screens and actions are generated dynamically from the organisation's enabled modules, its subscription and each user's role rights.

**Business types:** General Business / ERP, Retail / Wholesale, Manufacturing, IT Company / Hardware Inventory, E-Commerce / Online Store, Printing / Stationery, Other (plus custom categories added by the Root Admin).

**Inventory levels:** Basic Inventory, Complete Inventory Management and Advanced ERP Level Inventory – each level includes the previous one.

Every stock-changing operation writes an immutable entry in the **stock ledger** (`StockTransactions`); current stock (`StockBalances`) and cost layers (`StockBatches`) are maintained from it with FIFO, LIFO, FEFO or weighted-average costing.

# 2. System Requirements

| Component | Requirement |
|---|---|
| Server OS | Windows 10/11 or Server 2019+, Linux (Ubuntu 22.04+, Debian 12, RHEL 9), macOS 13+ |
| Runtime | .NET 10 SDK (development) or ASP.NET Core 10 runtime (production) |
| Frontend tooling | Node.js 20 or newer with npm |
| Database | PostgreSQL 14 or newer (tested with 16) |
| Memory / disk | 2 GB RAM minimum (4 GB recommended), 2 GB free disk plus space for uploads and backups |
| Browsers | Current Chrome, Edge, Firefox, Safari; Android and iOS phones and tablets |
| Optional | PostgreSQL client tools (`pg_dump`, `pg_restore`) for platform backups; TallyPrime / Tally.ERP 9 with the HTTP/ODBC server enabled for live Tally sync |

# 3. Installation Guide

1. Install the .NET 10 SDK, Node.js 20+ and PostgreSQL.
2. Copy `.env.example` to `.env` and set `DB_HOST`, `DB_PORT` (default 5431), `DB_NAME` (default `InventryMgmt`), `DB_USER` and `DB_PASSWORD`. The `.env` file is never committed.
3. Start everything with one command:
   * Linux / macOS: `./run.sh`
   * Windows PowerShell: `.\run.ps1`
   * Windows Command Prompt: `run.bat`
4. The launcher checks .NET, Node.js/npm and PostgreSQL connectivity, builds the API, **creates the database if it does not exist**, applies EF Core migrations, seeds system data (module catalogue, business types, inventory levels, 21 module templates and the permanent Free plan), installs frontend packages, starts the API and the React app, and prints the URLs and the first-run setup token.
5. Open the printed web URL (default `http://localhost:5173`).

Existing databases are never dropped or recreated; only pending migrations are applied. Busy ports are detected and the next free port is used. See the separate *Installation Guide* for production deployment.

# 4. First Run Setup

On the very first start no Root Admin exists, so every visit to the web application is redirected to the **Initial setup** page. Setup is protected by a one-time **setup token** printed in the server console and stored on the server in `App_Data/setup-token.txt` – a visitor without server access cannot claim the installation.

![First-run setup – database status, application settings and the first Root Admin account](shot:first-run-setup)

**Fields**

* *PostgreSQL connection* – shows whether the configured database is reachable. Before installation you can test another connection and save it (the password is never written to files – set `DB_PASSWORD` in `.env`).
* *Setup token* – the token from the server console / `App_Data/setup-token.txt`.
* *Application name / URL* – used in emails and links.
* *Root Admin account* – full name, username, email, password and confirmation. Passwords need 8+ characters with upper- and lower-case letters, a digit and a special character.

**Steps:** enter the token, application details and Root Admin details → **Complete setup**. The account is created, the installation is marked complete, the token is destroyed and the setup route is permanently disabled. Server operators can alternatively run `scripts/bootstrap-root.sh <username> <email>` (password from `ROOT_ADMIN_PASSWORD` or an interactive prompt).

# 5. Root Admin Login

![Sign-in page](shot:login)

Open `/login`, enter the username (or email) and password and click **Sign in**. Five failed attempts lock the account for 15 minutes; authentication endpoints are rate limited per IP. Access tokens are short-lived JWTs that are silently renewed with rotating refresh tokens; re-use of an old refresh token revokes the whole session. *Forgot password?* sends a time-limited reset link when SMTP is configured.

# 6. Root Admin Dashboard

![Platform dashboard](shot:root-dashboard)

The dashboard is computed live from the database: total / active / free / paid / suspended organisations, expired subscriptions, registered and active users, **Monthly and Annual Recurring Revenue**, renewals due in 30 days, recent registrations and payments, licence activations, registration and revenue charts, and system health (database status, uptime, memory).

# 7. Organisation Creation

Root Admin › **Organisations › + New organisation**. The form collects the organisation information (C), business type (A), inventory level (B), subscription (E), the initial administrator (D) and automatic configuration options (F).

![Organisation information, regional and branding fields](shot:organisation-create-info)

| Field | Meaning |
|---|---|
| Organisation name / code | Display name and unique short code (used in login branding: `/login?org=CODE`) |
| GSTIN / PAN / CIN | Validated tax identifiers (GSTIN 15 characters, PAN `ABCDE1234F`) |
| Email, mobile, contact person, website, address, country, state, city, PIN | Contact details used on documents and reports |
| Currency, time zone, financial-year start | Regional settings; document numbers restart each financial year |
| Primary / secondary colour, default theme | Initial branding (logo and favicon are uploaded on the organisation's Branding tab) |

![Initial organisation administrator](shot:organisation-admin)

**What happens after saving** – in a single database transaction the platform: creates the organisation and its settings; creates the administrator account (organisation owner); assigns the subscription; creates the *Head Office* branch and *Main Warehouse* (if selected); generates the default roles (Organisation Admin, Branch / Department / Warehouse / Inventory / Purchase / Sales Manager, Accountant, Storekeeper, Employee) with permissions limited to the enabled modules; enables the template modules (which become the organisation's menus); creates the 12 standard units, a *General* category and an *Administration* department; stores a configuration snapshot; and writes an audit-log entry. A welcome email with a secure set-password link is sent when platform SMTP is configured.

![Organisation overview after provisioning](shot:organisation-overview)

![All organisations](shot:organisations-list)

From the organisation page the Root Admin can edit details, activate / deactivate / suspend, delete (only after deactivation and by typing the organisation code – data is retained), reset the administrator password, change or extend the subscription, generate activation keys, configure modules and branding, and view usage, users, login history and activity.

# 8. Business Type Selection

![Business type, inventory level and subscription plan](shot:organisation-business-type-level)

Choose one business type. The type adds business-specific modules on top of the inventory level:

| Business type | Additional modules |
|---|---|
| General Business / ERP | Asset management, stock transfers (+ production at Advanced level) |
| Retail / Wholesale | POS billing, barcode, sales orders / invoices / returns, receipts, purchase orders, GRN, stock audit (reconciliation), branches (multi-store), retail & wholesale price lists |
| Manufacturing | BOM, production orders (WIP, consumption, finished goods, scrap, costing), quality control, batches, purchase & sales |
| IT Company / Hardware | IT assets, assignments, maintenance / repair / AMC, depreciation, software licences, serial & IMEI tracking |
| E-Commerce / Online | Online orders & fulfilment (pick, pack, ship, tracking), reservations, multi-warehouse transfers, returns |
| Printing / Stationery | Job / printing orders with job costing, BOM, production, delivery challans, QC |

Root Admin › **Business Types** adds custom categories; templates are generated for each inventory level automatically.

# 9. Inventory Level Selection

| Level | Includes |
|---|---|
| Basic Inventory | Product master, categories, brands, units, opening stock, stock inward / outward / adjustment, warehouse, suppliers, customers, current stock, stock ledger, reports, tasks, employees, roles, settings |
| Complete Inventory Management | Basic + purchase orders, GRN, purchase invoices/returns, supplier payments, multiple warehouses and transfers, reservations, barcode / QR, physical stock audit, batch / serial tracking, reorder alerts, sales orders / invoices / returns, asset tracking, approval workflow, branches, audit logs, backups |
| Advanced ERP Level | Complete + purchase requisitions and quotation comparison, sales quotations, delivery challans, asset maintenance / depreciation / disposal, budgets, custom report builder, Tally integration, FIFO/FEFO costing defaults, production (where relevant) |

# 10. Module Configuration

![Modules included from the template](shot:organisation-modules)

The module list is pre-filled from the template for the chosen business type and level and can be adjusted before saving. After creation, **Organisation › Modules & features** lets the Root Admin enable/disable modules, rename menu items and restrict the actions (View, Add, Edit, Delete, Approve, Reject, Export, Print, Import) available in each module. Organisation roles can never exceed these entitlements, and the backend enforces them on every request.

![Organisation module and feature configuration](shot:organisation-module-config)

**Module templates** (Root Admin › Module Templates) define the defaults for every business type × level combination. Templates can be created, edited, duplicated, enabled/disabled and given default role definitions.

![Module templates](shot:module-templates)

![Template editor – modules, menu labels and feature actions](shot:module-template-editor)

# 11. Subscription Plan Creation

Root Admin › **Subscription Plans**. A permanent **Free** plan is created automatically: lifetime validity, no renewal, no charges, and it cannot be deleted. Its limits and modules can be edited.

![Creating a paid plan](shot:plan-create)

Each plan has name, code, description, price, currency, billing type (Monthly, Quarterly, Half-yearly, Yearly, Custom duration, Lifetime), trial days, grace period, limits (users, branches, warehouses, products, storage) and the enabled modules (empty = everything configured for the organisation). Limits are enforced when users, products, warehouses, branches or files are added.

![Plans](shot:plans-list)

# 12. Activation Key Generation

Organisation › **Subscription** tab › *Generate key*, or Root Admin › **Licence Keys › + Generate key**. Each key contains the licence number, organisation, plan, start and expiry dates, allowed users / branches / warehouses and modules, and is **digitally signed with ECDSA P-256**. The private signing key is generated on the server (`App_Data/keys/licence-private.pem`) and never leaves it; the public key is available at `/api/v1/subscription/public-key` for offline verification.

![Generating a key from the organisation subscription tab](shot:organisation-subscription-licence)

![Viewing, copying and downloading a licence key with its activation history](shot:licence-key-view)

Keys can be copied, downloaded as `.lic` files, revoked (an active subscription using the key is cancelled; data is preserved) and reissued. A key can be activated only once and only by the organisation it was issued for; tampered keys fail signature verification.

# 13. Organisation Login

Organisation users sign in on the same page. Opening `/login?org=ACME` shows the organisation's logo, colours and login message.

![Organisation-branded login page](shot:organisation-login-branding)

After login the user lands on the organisation dashboard with menus generated from the enabled modules and the user's rights.

# 14. Organisation Dashboard

![Organisation dashboard](shot:organisation-dashboard)

Widgets: total products, categories, stock quantity and value, low-stock and out-of-stock items, warehouses, suppliers, customers, pending purchase orders and GRNs, stock inward / outward today, assets and assigned assets, pending approvals and open tasks. Charts: 30-day stock movement, monthly inventory value (reconstructed from the ledger), purchases vs sales; lists of top-moving, dead and expiring products and recent transactions. Each widget is shown only when the user has rights to the underlying module, and **Customise widgets** hides or shows widgets per user (saved in the database).

# 15. Organisation Branding

**Administration › Branding & Theme** (if allowed by the Root Admin): logo, favicon, primary / secondary / sidebar / header / button colours, default theme and the login page message. Changes apply immediately to every user of the organisation.

![Branding & theme](shot:branding)

General details (name, GSTIN, PAN, address, currency, time zone, financial year, date and number formats) and inventory policy (valuation method, negative stock, expiry alert days) are on **Organisation Settings**.

![Organisation settings](shot:organisation-settings)

# 16. Employee Management

**Administration › Employees & Users** maintains employees (code, name, email, mobile, department, designation, branch, reporting manager, joining date, photo, status) and, optionally, their login credentials. A login receives one or more roles, an optional **warehouse restriction** and optional user-specific permission overrides (grant / deny on top of roles). New users must change the temporary password at first login. Deactivating an employee disables the login and signs out all sessions; the organisation owner cannot be deactivated.

![Adding an employee with a login and role](shot:employee-create)

![Employees](shot:employees)

Departments, designations and branches are maintained on their own screens.

![Departments](shot:departments)

# 17. Role and Rights Management

**Administration › Roles & Rights** shows a visual rights tree: modules grouped by area, with the actions each module supports and a **data scope** per module – *own data*, *department data*, *branch data* or *all data*. Custom roles can be created; system roles can be adjusted; the Organisation Admin role always has full access to enabled modules.

![Visual role rights tree](shot:role-rights-tree)

Permissions are enforced by the API (HTTP 403 for missing rights); menus and buttons are hidden in the UI accordingly.

# 18. Product Management

**Inventory › Products** supports simple, variant, composite (kit), service, consumable, raw material, finished goods and non-stock items with code, SKU, barcode, category / sub-category, brand, manufacturer, unit, HSN, GST rate, purchase / retail / wholesale price, MRP, minimum / maximum / reorder levels, warranty, shelf life, images and batch / serial / expiry tracking. Saved products show stock per warehouse, additional barcodes (with pack quantities), images, kit components and variant generation (e.g. *Size: S, M, L*).

![Creating a product](shot:product-create)

![Products](shot:products)

Products, categories, brands, units, suppliers, customers, warehouses and other masters support search, sorting, pagination, Excel / CSV export and CSV / Excel import (existing codes are updated, new codes created; each row is validated).

# 19. Warehouse Management

**Inventory › Warehouses & Locations**: warehouses / stores / godowns per branch with manager and address, and racks, shelves and bins inside each warehouse. Users can be restricted to specific warehouses. Opening stock is entered with **Opening Stock** documents.

![Warehouses](shot:warehouses)

Suppliers (GSTIN, PAN, bank details, payment terms, rating, ledger) and customers (type, GST, billing / shipping address, credit limit and days, ledger) are maintained under Purchase and Sales.

![Suppliers](shot:suppliers)

![Customers](shot:customers)

# 20. Purchase Workflow

Requisition → (supplier quotations & comparison) → **Purchase Order** → approval → **Issue PO** → **GRN** (partial receipts) → purchase invoice → supplier payment; purchase returns post stock out.

1. **Purchase › Purchase Orders › New**. Select supplier and receiving warehouse, expected date and terms, then add lines by product search or barcode scan. Rates default from the product; discounts and GST are calculated per line.

![Purchase order editor](shot:purchase-order-editor)

2. **Save draft** → **Submit for approval**. If an approval workflow exists for purchase orders the PO waits in *My Approvals*; otherwise it is approved immediately.
3. **Issue PO** marks the order as issued to the supplier; the next step buttons appear.

![Issued purchase order](shot:purchase-order-view)

Supplier quotations raised against a requisition are compared side by side (*Compare quotations*), and one can be selected before the PO is created from it. Purchase invoices created from a GRN update the supplier ledger; supplier payments reduce the invoice balance.

# 21. GRN Workflow

On an issued PO click **Receive goods (GRN)**. The GRN is pre-filled with the pending quantities; receive fewer for a **partial receipt**. Batch number, manufacturing and expiry dates and serial / IMEI numbers are entered here for tracked products.

![GRN against the purchase order with serial numbers](shot:grn-editor)

**Post GRN** increases stock through `PURCHASE` ledger entries at the net purchase rate, creates cost layers and serial records, and updates the PO's received quantity (status *Partially processed* or *Completed*). Receiving more than ordered is rejected; posting twice is prevented.

![Posted GRN with its stock ledger entries](shot:grn-posted-ledger)

![Current stock after the GRN](shot:current-stock)

# 22. Stock Inward

**Inventory › Stock Inward** records receipts that are not purchases (returns from departments, free samples, found stock). Scan a barcode or choose products, enter quantity and unit cost (and batch / expiry / serials when tracked), save and **Post Inward**.

![Stock inward with barcode scan](shot:stock-inward-editor)

# 23. Stock Outward

**Inventory › Stock Outward** issues stock to departments, projects or people (*Issued to*). Posting reduces stock at the cost determined by the organisation's valuation method; negative stock is blocked unless allowed in settings. Serial-tracked items require the issued serial numbers.

![Stock outward register](shot:stock-outward-list)

**Stock Adjustments** record increases, decreases, damage, expiry and lost stock with a mandatory reason, and can require approval. **Stock Reservations** hold stock for orders; reserved stock is excluded from available quantity.

# 24. Stock Transfer

**Inventory › Stock Transfers**: choose the source and destination warehouses and the items. **Dispatch & Receive** posts a `TRANSFER_OUT` from the source and matching `TRANSFER_IN` entries at the destination at the same cost, carrying batch and expiry information.

![Stock transfer](shot:stock-transfer-editor)

![Posted transfer with matching ledger entries](shot:stock-transfer-posted)

![Stock ledger](shot:stock-ledger)

Cancelling a posted document never edits history: reversal entries are added and the originals are marked *reversed*.

# 25. Stock Audit

**Inventory › Stock Audit**: select the warehouse (and optionally a category), click **Load count sheet** to list system quantities, enter the counted quantities, save and **Approve Variance & Adjust**. Variances are posted as adjustment entries and the variance value is recorded. Barcode scanning can be used to count.

![Counting sheet with variance](shot:stock-audit-count)

![Posted audit](shot:stock-audit-posted)

**Batch / Serial / Expiry** lists cost layers with manufacturing and expiry dates (FIFO / FEFO allocation), serial numbers with status and warranty, and supports **batch recall** (blocks the batch for sales and lists affected sales). **Reorder Alerts** suggests purchase quantities net of reservations and open purchase orders.

![Batches and expiry](shot:batches-expiry)

![Reorder alerts](shot:reorder-alerts)

# 26. Asset Management

**Assets › Asset Register** tracks each asset from purchase to disposal: code, category, make / model, serial / IMEI, purchase details, warranty, AMC, software licence key and seats, branch / department / location, book value and status.

1. **Assign** an available asset to an employee (optionally with an expected return date). If an approval workflow exists for asset assignments, the assignment waits for approval.

![Assigning an asset](shot:asset-assign)

![Asset register](shot:asset-register)

2. **Asset Assignments** lists current and past assignments; **Return** records the condition (damaged returns go to *In repair*).

![Asset assignments](shot:asset-assignments)

3. **Maintenance & Repair** schedules preventive maintenance, repairs and AMC visits with vendor and cost. **Depreciation** runs straight-line or written-down-value depreciation per category (idempotent per period). **Asset Disposal** records scrap / sale / donation with book value and gain/loss. **History** on each asset shows the complete lifecycle.

![Asset depreciation](shot:asset-depreciation)

# 27. Barcode / QR Management

**Inventory › Barcode / QR** generates Code 128 / EAN-13 barcodes and QR codes, builds label sheets (copies, price) and prints them. The *Scan product* tab looks products up by barcode, SKU, serial number or IMEI using a USB / Bluetooth scanner or – where the browser supports it – the device camera. Every stock document, the POS and the stock audit have a barcode input for scanning items directly.

![Printable barcode and QR labels](shot:barcode-labels)

**POS billing** (Retail): scan items, choose retail or wholesale price list, apply discounts and **Checkout** – a sales invoice is posted (stock out) and the payment recorded; the bill can be printed.

![POS cart](shot:pos-cart)

![Completed POS bill](shot:pos-completed)

Sales orders reserve stock on confirmation; invoices created from them consume the reservation and post stock out; delivery challans, sales returns (with credit note numbers) and customer receipts complete the sales cycle.

![Sales invoice](shot:sales-invoice)

# 28. Reports and Exports

**Reports** contains more than 50 reports in six groups – Inventory (current stock, warehouse-wise, valuation, movement, ledger, inward, outward, adjustment, transfer, low / out of / dead stock, fast / slow moving, batch, expiry, serial numbers, audit variance), Purchase (summary, details, supplier-wise, product-wise, pending POs, GRN, returns, GST, supplier outstanding), Sales (summary, details, product-wise with margin, customer-wise, returns, GST, daily, monthly, outstanding), Assets (register, employee-wise, department-wise, assignments, returns, warranty / AMC expiry, maintenance, depreciation, disposal), Employees & Tasks (employees, login history, role rights, task assignment / completion, overdue) and Manufacturing.

1. Choose a report, set filters (dates, warehouse, category, product, branch, supplier, customer, days, top N, status) and click **Generate**.
2. Export to **PDF** (organisation logo and name, title, filters, date, page numbers, totals), **Excel (.xlsx)**, **CSV**, **JSON** or print. Large exports can be queued and downloaded from *Background exports*.

![Stock valuation report](shot:report-stock-valuation)

![Purchase summary](shot:report-purchase-summary)

![Asset register report](shot:report-asset-register)

The **Custom Report Builder** selects a dataset, columns, filters (=, ≠, contains, >, <, empty…), grouping with totals and sorting; templates can be saved, shared and scheduled (daily / weekly / monthly) for email delivery.

![Custom report builder grouped by transaction type](shot:report-builder)

Reports always respect the organisation boundary, the user's warehouse restrictions and branch data scope.

# 29. Tally Integration

**Integration › Tally Integration** connects to TallyPrime or Tally.ERP 9 through the Tally XML-over-HTTP server (default port 9000).

1. *Connection*: host, port, company name and the ledger names for purchase, sales and GST. **Test connection** detects the Tally product from the server banner and lists the open companies.

![Tally connection test](shot:tally-connection)

2. *Mappings*: map suppliers, customers, stock items, units, godowns, GST rates and voucher types to Tally names (names can be fetched from Tally).

![Tally mappings](shot:tally-mappings)

3. *Sync & export*: push purchase / sales vouchers, debit / credit notes, stock journals (transfers, adjustments) and payment / receipt vouchers; or download Tally XML / CSV files for manual import (*Gateway of Tally › Import › Vouchers*). Automatic sync runs at the configured interval. Every voucher carries `REMOTEID` = document id and successfully exported documents are skipped later (duplicate prevention).

![Sync history and failed sync log](shot:tally-sync-history)

![Compatibility report](shot:tally-compatibility)

> The XML protocol has been verified against an automated mock Tally server. Compatibility with a specific Tally edition is confirmed only by a successful *Test connection* against that installation.

# 30. Task Management

**Operations › Tasks**: create tasks with description, priority, due date, department and checklist, and assign them to one or more colleagues. Assignees are notified in-app (real time) and by email. Tasks have comments, attachments, status changes and a history; filters show *Mine* and *Overdue*. Reminders are sent for tasks due within 24 hours or overdue.

![Creating a task](shot:task-create)

![Task with comments](shot:task-detail)

**Approval workflows** (Operations › Approval Workflows) define one or more approval levels by role for purchase requisitions and orders, stock adjustments, transfers, outward issues, audits, purchase and sales returns, sales orders, asset assignments and disposals – optionally only above an amount. Approvers act from **My Approvals**; the full history (pending, approved, rejected, cancelled, resubmitted) is kept.

![Approval workflows](shot:approval-workflows)

![My approvals](shot:approvals-inbox)

# 31. Email and SMS Settings

**Administration › Email & SMS Settings**: SMTP host, port, username, password, from address / name and SSL/TLS; generic HTTP SMS gateway URL, API key and sender ID; WhatsApp flag (future integration); support contacts and notification templates. Passwords and API keys are stored encrypted (ASP.NET Data Protection) and are never sent back to the browser. **Test email** and **Test SMS** send a test message using the saved settings. Platform SMTP for welcome and password-reset emails is configured by the Root Admin under *Platform Settings*.

![Email & SMS settings](shot:email-sms-settings)

# 32. Theme and Personalisation

Each user can choose light or dark mode, a personal theme colour, sidebar collapsed / expanded, dashboard widgets, table density (compact / normal / comfortable), language and date format, and notification channels (in-app, email, SMS) on **Profile & preferences**. Preferences are stored in the database and follow the user to any device. The profile page also changes the password and lists / signs out active sessions.

![Preferences in dark mode](shot:preferences-dark-mode)

![Dashboard in dark mode](shot:dashboard-dark)

The interface is responsive: on phones the sidebar becomes a slide-in menu, tables turn into cards and forms stack vertically.

<div class="mobile">

![Mobile dashboard](shot:mobile-dashboard)
![Mobile product list](shot:mobile-products)
![Mobile menu](shot:mobile-menu)

</div>

# 33. Subscription Renewal

**Administration › Subscription & Licence** shows the plan, status, expiry and grace dates, usage against limits, subscription and activation history, and the available plans.

![Subscription page](shot:subscription)

When a subscription expires the organisation sees a banner; business operations (create, edit, post, delete) are blocked with HTTP 402 while data stays readable (configurable read-only mode) – **data is never deleted**. During the grace period operations continue with a warning. Free plans never expire.

![Expired subscription banner](shot:subscription-expired-banner)

To renew, paste the activation key (or upload the `.lic` file for offline activation) and click **Activate licence**. The key's signature, organisation, revocation status, previous use and expiry are checked; the new subscription starts immediately.

![Activating a licence key](shot:subscription-activation)

![Renewed subscription](shot:subscription-renewed)

# 34. Backup and Restore

* **Root Admin › Backups** runs PostgreSQL custom-format backups (`pg_dump`) on demand or on a schedule (Platform Settings: interval and retention), records size and SHA-256 checksum, verifies backups (checksum + `pg_restore --list`) and offers downloads.
* **Organisation › Backup & Export** exports all of the organisation's data as JSON files in a ZIP with a manifest. Organisations only see their own exports.
* Command line: `scripts/db-backup.sh` (or `.ps1`) and `scripts/db-restore.sh <file> <new-database>` – restores always go into a **new** database and never overwrite an existing one.

![Platform backups](shot:platform-backups)

![Organisation data export](shot:organisation-backups)

# 35. Troubleshooting

| Symptom | Cause and fix |
|---|---|
| Launcher stops with *PostgreSQL is not reachable* | Start PostgreSQL, check `DB_HOST` / `DB_PORT` in `.env` (default port 5431). |
| *Database initialisation failed* | Wrong `DB_USER` / `DB_PASSWORD`, or the user may not create databases – create the database manually or grant `CREATEDB`. |
| Setup page says the token is invalid | Use the latest token from the console or `App_Data/setup-token.txt`; tokens change if the file is deleted. |
| *Module is not enabled for your organisation* | The Root Admin must enable the module (Organisation › Modules) or the plan does not include it. |
| HTTP 402 / *Subscription expired* | Activate a new licence key or ask the Root Admin to extend the subscription. |
| *Insufficient stock* | Check the warehouse balance, reservations and batch; or allow negative stock in Organisation Settings. |
| *requires exactly N serial number(s)* | Serial-tracked products need one serial per unit, comma-separated. |
| Tally test fails | Enable *TallyPrime › Help › Settings › Connectivity › Client/Server configuration* (HTTP port 9000) and open the company; check firewalls. |
| Emails not sent | Configure SMTP (organisation or platform) and use *Test email*; without SMTP, reset links are written to the server log. |
| Port already in use | The launcher automatically selects the next free port and prints it. |

Server logs are in `App_Data/logs`; every change is visible in **Audit Logs** with user, time, IP and changed values.

# 36. FAQ

**Can one organisation see another organisation's data?** No. Every tenant table carries `OrganisationId`; queries are filtered by the tenant from the signed token, writes are checked in the data layer, references to other tenants' records are rejected and returned as *not found*. Automated tests verify this.

**Can stock be edited directly?** No. Stock changes only through posted documents, each producing immutable ledger entries. Corrections use reversals.

**Which costing methods are supported?** Weighted average, FIFO, LIFO (where permitted) and FEFO, selectable per organisation.

**Does the Free plan expire?** Never – it has lifetime validity with no renewal or charges.

**Can a licence key be reused?** No – a key can be activated once, only by its organisation, and revoked or superseded keys are refused.

**Can the Root Admin read organisation business data?** Platform administrators manage organisations, subscriptions and configuration; they cannot use organisation business modules, and privileged access to tenant records is flagged in the audit log.

**How do I add more users or warehouses?** Upgrade the plan (Root Admin) or activate a licence with higher limits.

**Where is the API?** `/api/v1` with Swagger UI at `/swagger` (see the *API Documentation*).

![Swagger UI of the REST API](shot:swagger)
