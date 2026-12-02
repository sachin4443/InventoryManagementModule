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

# 32. Profile, Theme and Personalisation

**Navigation.** The light sidebar groups modules by area; click a group title to fold it, and use the button in the header (or *Preferences › Sidebar*) to collapse the sidebar to icons. Press **Ctrl K** (⌘K on Mac) or click *Search or jump to…* to open the command palette and jump to any module you have access to. The header also holds the **light / dark switch**, notifications and your user menu.

**My profile** (user menu › *My profile*) has four tabs:

* **Profile** – full name, mobile number, email address and (for employees) address. Upload a profile photo by browsing or drag-and-drop (PNG, JPG, WEBP or GIF, up to 2 MB); the photo is shown as a preview and only stored when you click **Save changes**. *Remove* deletes the current photo. Changing the email address asks for your current password and the new address must be verified again. Name, mobile, email and photo are kept in sync with your employee record.
* **Password & security** – change the password (with live strength check), send the email verification link, see and sign out active sessions and review recent sign-ins.
* **Preferences** – light or dark theme, personal accent colour, table density, sidebar mode, language, date format and notification channels (in-app, email, SMS).
* **Account** – username, account type, roles, organisation, member since, last sign-in and employee details.

Light is the default theme. The selected theme applies to every screen (sidebar, header, cards, tables, forms, dropdowns, modals and charts), is stored in your profile and in the browser, and is restored after a refresh or the next sign-in.

![Profile photo preview before saving](shot:profile-edit-photo-preview)

![My profile](shot:profile)

![Password and security](shot:profile-security)

![Preferences in dark mode](shot:preferences-dark-mode)

![Dashboard in dark mode](shot:dashboard-dark)

![Product list in dark mode](shot:products-dark)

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

# 35. ERP Process Flows

**Main › Process Flows** shows the end-to-end business flows of the ERP. Each step links to the screen that performs it. Steps the current user cannot open (no role right, module not enabled, or no licence seat) are greyed out.

| Flow | Steps |
|---|---|
| Procure to pay | Requisition → supplier quotations → purchase order (approval) → GRN (stock) → purchase invoice (input GST, creditor) → supplier payment (bank) → bank reconciliation |
| Lead to cash | Lead → follow-ups → convert (customer + opportunity) → quotation → sales order (stock reserved, opportunity won) → delivery challan / e-way bill → tax invoice (CGST/SGST/IGST, IRN + QR) → receipt → GSTR-1 / GSTR-3B |
| Plan to produce | BOM + routing → MRP → requisition for shortages → production order (release, issue material) → operation time booking → finished goods (partial / final) + QC |
| Third-party work order | Work order → job-work challan → receive finished goods → return unused material → job-work invoice → ITC-04 |
| Hire to pay | Employee → holidays & leave types → attendance → leave approval → salary structure → payroll → journal → salary payment → payslips |
| Record to report | Chart of accounts → automatic postings and manual vouchers → bank reconciliation → period lock → trial balance, P&L, balance sheet → Tally export |

![Process flows](shot:erp-process-flows)

# 36. Licence Seats (Named Users)

A plan or a licence key can limit how many **named users** may use a licensed product: Inventory, Purchase, Sales, CRM, Manufacturing, Finance, HRMS and GST. The Root Admin sets the seat counts in **Subscription Plans** (section *Named-user licence seats*) or when generating a licence key; a blank value means every user of the organisation.

In the organisation, **Administration › Licence Seats** shows used / total seats per product and lets the administrator tick which users hold a seat. A user without a seat does not see that product's modules, and the API answers `403 NO_LICENCE_SEAT`. The organisation owner is always licensed. When a licence with fewer seats is activated, the most recently assigned seats above the new limit are released automatically.

![Licence seats](shot:licence-seats)

# 37. GST, E-Invoice and E-Way Bill

**GST calculation.** Every purchase and sales document determines the *place of supply* from the organisation's (or branch's) GSTIN / state and the party's GSTIN / state. Intra-state documents split GST into CGST + SGST; inter-state documents use IGST. Product cess is added on top. The document view and the invoice PDF show the split; the PDF also shows the IRN, acknowledgement, e-way bill number and the signed QR code once they exist.

**E-invoice (IRN).** On a posted sales invoice or sales return, the *GST compliance* panel offers:

* **Download e-invoice JSON** – the NIC schema v1.1 payload, validated (GSTINs, HSN, state codes, totals), for upload on the IRP or the offline utility.
* **Generate IRN via GSP** – in GSP mode the payload is sent to your GST Suvidha Provider and the IRN, acknowledgement and signed QR are stored.
* **Record IRN manually** – enter the 64-character IRN (and acknowledgement number / date / signed QR) obtained from the portal.
* **Cancel IRN** within 24 hours. A document with an active IRN or e-way bill cannot be cancelled until those are cancelled.

**E-way bill.** Sales invoices, delivery challans and purchase returns can carry an e-way bill (Part A + Part B: distance, mode, vehicle, transporter, LR). Download the JSON, generate through the GSP, or record the 12-digit EWB number. Validity is calculated (1 day per 200 km, 20 km for over-dimensional cargo). The vehicle can be updated and the bill cancelled.

![E-way bill entry](shot:gst-eway-bill-entry)

![Invoice with IRN and e-way bill](shot:gst-invoice-irn-ewb)

**GST Compliance › E-Invoice & E-Way Bill** lists recent invoices with their IRN and e-way bill status. **GST Portal Settings** selects *Manual* mode (no credentials) or *GSP* mode (API URL, client id / secret, user name / password – secrets are encrypted and never returned) and the e-way bill threshold.

![GST compliance dashboard](shot:gst-dashboard)

![GST portal settings](shot:gst-settings)

**Returns.** The report catalogue contains GSTR-1 B2B (4A), B2C large / small, credit notes (9B), HSN-wise summary (12), GSTR-3B summary (3.1, 4, 6.1), e-invoice and e-way bill registers and ITC-04.

> GSP mode follows the common GSP request format; each GSP differs slightly, so verify against your provider's sandbox before going live. Manual mode works everywhere.

# 38. Third-Party Work Orders (Job Work)

**Manufacturing › Third-party Work Orders** handles goods processed by an external job worker (printing, dyeing, plating, assembly…).

1. **New work order** – job worker (a supplier), finished product, quantity, job-work rate per unit and the materials to send (from a BOM or entered per unit). A virtual warehouse *Job worker – name* is created automatically to track material lying with the job worker.
2. **Send material (challan)** – stock moves from your warehouse to the job-worker warehouse at cost; a job-work delivery challan (Rule 55) PDF is available.
3. **Receive finished goods** – partial receipts are allowed. Materials are consumed at the job worker in proportion and the finished goods are valued at *material cost + job-work charge*.
4. **Return unused material** – brings back what is still lying with the job worker.
5. **Create job-work invoice** – a draft purchase invoice for the job-work service (HSN 998898). Posting it books *Job Work Charges* and input GST.
6. **ITC-04** report lists goods sent and received back.

![Job work order](shot:job-work-order)

# 39. Manufacturing Planning: Work Centres, Routing and MRP

* **Work Centres & Routing** – define work centres with cost per hour and daily capacity, then the routing (operations, setup minutes, run minutes per unit) of each BOM. New production orders copy the routing; on the order, **Complete** on an operation books the minutes and the labour cost (minutes × hourly rate) replaces the estimated labour cost. The work-centre load table shows remaining hours and days of work.
* **Partial output** – when recording finished goods tick *Partial output*; partial receipts are valued at the planned unit cost and the final receipt absorbs the remaining cost.
* **Material Planning (MRP)** – net requirement = open sales orders + production demand + reorder level − free stock − open purchase orders − planned production / job work. Items with an active BOM are suggested for production (components are exploded), others for purchase. Select lines and click **Create requisition & production orders**.

![Work centres and routing](shot:work-centres-routing)

![MRP](shot:mrp)

# 40. CRM: Leads, Follow-ups and Opportunities

* **Leads** – contact, company, source, expected value, requirement, owner and next follow-up. Logging an activity moves the follow-up date and marks a new lead *Contacted*. Overdue follow-ups appear in red and on the pipeline. Leads can be qualified, marked lost (with reason) or **converted**: a customer and an opportunity are created and the history is kept.
* **Opportunities pipeline** – Kanban by stage (Prospecting 10 %, Qualification 25 %, Proposal 50 %, Negotiation 75 %, Won, Lost) with open, weighted and won values and win rate. **Create quotation** creates a draft sales quotation for the customer and moves the opportunity to *Proposal*. When a sales order created from that quotation is posted, the opportunity is automatically **Won**.
* **Follow-ups & Activities** – calls, meetings, e-mails, visits and demos.
* Reports: *Sales Pipeline* and *Lead Source & Conversion*.

![Leads](shot:crm-leads)

![Opportunities pipeline](shot:crm-opportunities-pipeline)

# 41. Finance and Accounting

Every organisation gets a standard Indian chart of accounts (assets, liabilities, equity, income, expenses with GST input / output ledgers, debtors, creditors, payroll payables…). Further groups and ledgers, bank and cash accounts and opening balances can be added in **Finance › Chart of Accounts**.

**Automatic double-entry postings** (each posted once, reversed when the source is cancelled):

| Source | Debit | Credit |
|---|---|---|
| Purchase invoice | Purchases / Job Work / Expenses, Input CGST/SGST/IGST/Cess, freight | Sundry Creditors (supplier) |
| Purchase return | Sundry Creditors | Purchase Returns, Input GST |
| Sales invoice / POS | Sundry Debtors (customer) | Sales, Output CGST/SGST/IGST/Cess, other income |
| Sales return | Sales Returns, Output GST | Sundry Debtors |
| Supplier payment / customer receipt | Creditors / bank or cash | Bank or cash / Debtors |
| Depreciation run | Depreciation | Accumulated Depreciation |
| Payroll / salary payment | Salaries, employer PF/ESI | PF, ESI, PT, TDS payable, Salary Payable / bank |

Inventory uses the **periodic method**: stock values in the profit & loss and balance sheet come from the stock ledger. Opening stock entered through *Opening Stock* is shown as *Opening stock introduced* in equity.

* **Vouchers & Journals** – journal, payment, receipt, contra, expense, debit / credit note and opening vouchers; debits must equal credits, lines may carry a customer or supplier. Manual vouchers are reversed (never deleted); automatic ones are reversed by cancelling the source document.
* **Financial Statements** – trial balance, profit & loss, balance sheet, ledger (account statement), day book, receivables and payables ageing – all exportable to PDF, Excel and CSV.
* **Bank Reconciliation** – tick entries that appear in the bank statement or import the statement (CSV / Excel with Date, Description, Withdrawal, Deposit or Amount, Reference) to auto-match by amount within ±5 days. Book balance, cleared balance and difference are shown.
* **Finance Settings** – automatic posting on/off, default bank and cash accounts, and the **period lock date** (no posting or reversal on or before it).

![Chart of accounts](shot:finance-chart-of-accounts)

![Vouchers](shot:finance-vouchers)

![Voucher entry](shot:finance-voucher-entry)

![Trial balance](shot:finance-trial-balance)

![Profit and loss](shot:finance-profit-loss)

![Balance sheet](shot:finance-balance-sheet)

![Bank reconciliation](shot:finance-bank-reconciliation)

# 42. HR, Attendance, Leave and Payroll

* **Holidays & Leave Types** – mandatory / optional holidays and leave types with annual quota, paid / unpaid and carry-forward.
* **Leave Management** – employees apply from self-service (or HR on their behalf). Working days exclude Sundays and holidays; the balance is checked. Approval marks attendance automatically; an approved leave can be cancelled until payroll is processed. Nobody can approve their own leave.
* **Attendance** – monthly register (P, A, ½, L, H, W). Employees check in / out from self-service (under 4 hours = half day); HR marks or corrects attendance in bulk. Attendance cannot be changed once payroll for the month exists.
* **Payroll & Salary** – salary structure per employee (basic, HRA, allowances, PF / ESI applicability, professional tax, TDS, bank / PAN / UAN). **Process payroll** for a month: paid days = month days − loss of pay (absences, unpaid leave, half days, days before joining); earnings are pro-rated; PF 12 % of basic capped at ₹15,000 (employee and employer); ESI 0.75 % / 3.25 % when the monthly gross is up to ₹21,000; PT and TDS. Re-processing is allowed until **Post to accounts**, which books the payroll journal; **Mark salaries paid** books the bank payment and notifies employees. Payslips are available as PDF.
* **My HR (self-service)** – every user linked to an employee profile can check in / out, see leave balances and holidays, apply for and cancel leave and download payslips.
* Reports: Salary Register, PF / ESI Statement, Attendance Summary, Leave Register.

![Leave management](shot:hr-leave-management)

![Attendance register](shot:hr-attendance-register)

![Payroll run](shot:hr-payroll-run)

![Employee self-service](shot:hr-self-service)

> The statutory rates are the common central rules at the time of writing. Professional tax and TDS are entered per employee; check state-specific rules before using payroll for compliance filings.

# 43. Troubleshooting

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
| *NO_LICENCE_SEAT* | The product is seat-limited; an administrator assigns a seat in Administration › Licence Seats. |
| *Books are locked up to …* | The finance period lock date covers the voucher date; change it in Finance Settings. |
| *Cancel the e-invoice (IRN) first* | Cancel the IRN / e-way bill in the GST compliance panel, then cancel the document. |
| Trial balance shows *Rounding* lines | Paise-level differences from tax rounding are booked to General Expenses automatically. |

Server logs are in `App_Data/logs`; every change is visible in **Audit Logs** with user, time, IP and changed values.

# 44. FAQ

**Can one organisation see another organisation's data?** No. Every tenant table carries `OrganisationId`; queries are filtered by the tenant from the signed token, writes are checked in the data layer, references to other tenants' records are rejected and returned as *not found*. Automated tests verify this.

**Can stock be edited directly?** No. Stock changes only through posted documents, each producing immutable ledger entries. Corrections use reversals.

**Which costing methods are supported?** Weighted average, FIFO, LIFO (where permitted) and FEFO, selectable per organisation.

**Does the Free plan expire?** Never – it has lifetime validity with no renewal or charges.

**Can a licence key be reused?** No – a key can be activated once, only by its organisation, and revoked or superseded keys are refused.

**Can the Root Admin read organisation business data?** Platform administrators manage organisations, subscriptions and configuration; they cannot use organisation business modules, and privileged access to tenant records is flagged in the audit log.

**How do I add more users or warehouses?** Upgrade the plan (Root Admin) or activate a licence with higher limits.

**Where is the API?** `/api/v1` with Swagger UI at `/swagger` (see the *API Documentation*).

![Swagger UI of the REST API](shot:swagger)
