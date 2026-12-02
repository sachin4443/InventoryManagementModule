# Roles in the platform

| Level | Who | Scope |
|---|---|---|
| Root Admin | SaaS owner, created at first-run setup | Everything on the platform: organisations, plans, licences, templates, modules, business types, platform administrators, settings, backups, audit |
| Super Admin | Additional SaaS administrators (Root Admin › Platform Administrators) | Same as Root Admin except managing platform administrators and platform settings |
| Organisation Owner / Admin | Initial administrator of each organisation | All enabled modules of their own organisation |
| Branch / Department / Warehouse / Inventory / Purchase / Sales Manager, Accountant, Storekeeper, Employee | Default organisation roles | Module rights and data scope as configured in Roles & Rights |
| Custom roles | Created by organisation admins | Any subset of enabled modules × actions × data scope |

Platform administrators cannot operate organisation business modules (products, stock, documents) through the organisation API; organisation-level actions they perform (plan changes, module configuration) are flagged *privileged access* in the audit log.

# Root Admin tasks

## Organisations

* **Create** – Organisations › New: information, business type, inventory level, plan, modules, administrator. Provisioning is transactional (organisation, admin, roles, permissions, modules/menus, subscription, branch, warehouse, units, category, department, snapshot, audit).
* **Activate / deactivate / suspend** – suspension requires a reason (shown on login) and signs out all users of the organisation.
* **Delete** – only after deactivation, by typing the organisation code. Users are disabled; business data is retained.
* **Reset admin password** – produces a temporary password; the admin must change it at next login.
* **Change / extend subscription, generate activation key** – Subscription tab.
* **Modules & features** – enable modules, rename menu labels, restrict actions per module.
* **Business type / inventory level** – Details tab › re-apply template (adds modules, never deletes data).
* **Branding** – logo, favicon, colours, theme, login text; *Allow organisation admins to customise branding* switch.
* **Usage, users, login history, activity** – read-only monitoring.

## Plans and licences

* The **Free** plan is permanent: lifetime, no charges, cannot be deleted. Edit its limits and modules as required.
* Paid plans: Monthly, Quarterly, Half-yearly, Yearly, Custom (days) or Lifetime, with trial and grace days.
* Licence keys are ECDSA-signed tokens bound to one organisation. They can be generated, copied, downloaded (`.lic`), revoked and reissued (only before activation). Each activation attempt (success or failure) is recorded.
* **Named-user seats** – a plan (and optionally an individual licence key) can limit the number of users per licensed product: Inventory, Purchase, Sales, CRM, Manufacturing, Finance, HRMS, GST. Blank = all users. Seats travel inside the signed licence, so they cannot be altered by the organisation; activating a key with fewer seats releases the excess assignments.
* Payments received can be recorded under Payments; MRR / ARR on the dashboard are computed from active paid subscriptions.

## Templates, modules and business types

* Module templates exist for every business type × inventory level and determine the modules, menu labels, feature actions and default roles of new organisations.
* Custom business types automatically receive templates for all three inventory levels.
* The module catalogue lets you rename modules, change icons/order and deactivate modules.

## Platform settings

* Application name / URL, support contacts.
* Platform SMTP (used for welcome emails, password reset and notifications of organisations without their own SMTP). The password is stored encrypted; *Send test email* verifies the configuration.
* Automatic backup interval (hours) and retention (days).
* **Run scheduled jobs now** (API `POST /api/v1/root/jobs/run`) refreshes subscription statuses and alerts immediately.

# Organisation Admin tasks

1. **Settings** – name, tax ids, address, currency, time zone, financial-year start, date and number formats, valuation method (weighted average / FIFO / LIFO / FEFO), negative stock policy, expiry alert days.
2. **Branding** – logo, favicon, colours, theme, login message (if permitted).
3. **Email & SMS** – organisation SMTP and SMS gateway with test buttons; notification templates.
4. **People** – departments, designations, branches, employees with logins, roles and warehouse restrictions; user-specific grant/deny overrides.
5. **Roles & rights** – visual module tree with actions and data scope.
6. **Approval workflows** – multi-level approvals by role, optionally above an amount.
7. **Subscription** – view status and usage, activate or renew licences online or with a `.lic` file.
8. **Audit logs** – every create/update/delete in the organisation with old/new values.
9. **Backup & export** – JSON export of all organisation data.
10. **Licence seats** – assign the seats of seat-limited products to named users (Administration › Licence Seats).
11. **GST portal settings** – manual (JSON) or GSP mode, credentials (encrypted), e-way bill threshold. Set the organisation GSTIN / state first: place of supply and the CGST/SGST vs IGST split depend on it.
12. **Finance settings** – automatic posting, default bank / cash accounts and the period lock date. Review the generated chart of accounts and add bank accounts and opening balances before go-live.
13. **HR setup** – holidays, leave types and salary structures; link every employee to a login so they can use self-service.

# Security model

* **Passwords** – ASP.NET Core Identity PBKDF2 hashing with automatic rehash; complexity policy; lockout after 5 failures for 15 minutes; login rate limiting per IP.
* **Tokens** – 30-minute JWT access tokens (HMAC-SHA256, per-installation secret) and 7-day refresh tokens stored hashed, rotated on every use with reuse detection that revokes the whole session; sessions can be listed and revoked.
* **Tenant isolation** – organisation resolved from the token; EF Core named global query filters on every tenant table; `SaveChanges` guard rejects cross-tenant writes and ownership changes; reference validation on every foreign id; 404 for foreign records. Integration tests verify these rules.
* **Authorisation** – module entitlement (organisation modules ∩ plan) ∩ role/user permissions ∩ subscription state, checked server-side for every request; data scope (own / department / branch / all) and warehouse restrictions applied to lists and reports.
* **Subscription enforcement** – expired subscriptions block write operations (HTTP 402) while preserving data (optional read-only access).
* **Input & files** – FluentValidation and service validation; strict JSON allow-lists prevent over-posting; uploads restricted by extension, size (5 MB images / 20 MB documents) and magic bytes; storage quota per plan; tenant-scoped downloads.
* **Secrets** – SMTP passwords and SMS keys encrypted with ASP.NET Data Protection and never returned to clients; licence private key and data-protection keys kept in `App_Data/keys`; database password only in environment variables.
* **HTTP** – security headers (CSP, X-Frame-Options, X-Content-Type-Options, Referrer-Policy, Permissions-Policy), HSTS in production, CORS allow-list. CSRF is not applicable because the API uses bearer tokens instead of cookies.
* **Audit** – automatic audit entries for all business entities with sensitive values masked; login history for all accounts; immutable stock ledger.
* **Data retention** – posted stock transactions are never deleted (reversals only); master data is soft-deleted; organisations are soft-deleted.

# Background jobs

A hosted service (every 15 minutes by default) refreshes subscription status, sends subscription-expiry, low-stock, batch-expiry, task and asset-return reminders (deduplicated per day), queues scheduled reports and runs Tally auto-sync. A second worker processes queued report exports. Scheduled platform backups run when configured.

# Backup and restore

* Platform: Root Admin › Backups (pg_dump custom format, checksum, verification, download) or `scripts/db-backup.sh`.
* Restore: `scripts/db-restore.sh <file.dump> <NewDatabaseName>` restores into a new database (existing databases are never overwritten); point `DB_NAME` to it and restart.
* Organisation: Backup & Export produces a JSON/ZIP export visible only to that organisation.
* Also back up `App_Data` (uploads and keys).

# Troubleshooting

| Problem | Resolution |
|---|---|
| Users of one organisation cannot log in | Check organisation status (suspended / inactive) and user active flag. |
| A menu is missing for a user | Module not enabled for the organisation or plan, or the role lacks *View*. |
| *PLAN_LIMIT_REACHED* | Upgrade the plan or activate a licence with higher limits. |
| Duplicate-posting message | The document was already posted; cancel it to reverse if needed. |
| Licence activation fails | Message states the reason: invalid signature, other organisation, revoked, superseded, already used or expired. |
| Tally sync failures | See Tally › Sync history (error text from Tally); fix mappings / ledgers and *Sync now* again – successful vouchers are skipped. |
| Backup fails with *pg_dump was not found* | Install PostgreSQL client tools or set `Backup:PgDumpPath`. |
| Reset a forgotten Root Admin password | Another Root Admin can set a new password under Platform Administrators. |
