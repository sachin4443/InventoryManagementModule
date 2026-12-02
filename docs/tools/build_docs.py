#!/usr/bin/env python3
"""
Builds the PDF documentation set from the Markdown sources in docs/ and the real screenshots in
docs/screenshots (captured by frontend/e2e/acceptance.spec.ts against the running application).

Pipeline: Markdown --(pandoc)--> HTML (with print CSS) --(Chromium via Playwright)--> PDF.
Also generates Database_Documentation.md from the live PostgreSQL schema and API_Documentation.md
from the live Swagger document, so those manuals always reflect the implemented system.

Usage: python3 docs/tools/build_docs.py [--api http://localhost:5080] [--skip-db] [--skip-api]
Requires: pandoc, node + playwright (frontend/node_modules), psql (for DB docs).
"""
import argparse, base64, glob, html, json, os, re, subprocess, sys, urllib.request

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..'))
DOCS = os.path.join(ROOT, 'docs')
SHOTS = os.path.join(DOCS, 'screenshots')
OUT = os.path.join(DOCS, 'pdf')

CSS = """
@page { size: A4; margin: 16mm 14mm 18mm 14mm; }
body { font-family: 'Segoe UI', Roboto, Helvetica, Arial, sans-serif; font-size: 10.5pt; color: #1f2937; line-height: 1.5; }
h1 { color: #0f766e; font-size: 20pt; border-bottom: 3px solid #0f766e; padding-bottom: 4px; page-break-before: always; margin-top: 0; }
h1:first-of-type { page-break-before: avoid; }
h2 { color: #134e4a; font-size: 14pt; margin-top: 18px; border-bottom: 1px solid #d1d5db; padding-bottom: 2px; }
h3 { color: #1f2937; font-size: 11.5pt; margin-top: 14px; }
code { background: #f1f5f9; padding: 1px 4px; border-radius: 3px; font-size: 9pt; }
pre { background: #0f172a; color: #e2e8f0; padding: 8px 10px; border-radius: 6px; font-size: 8.5pt; white-space: pre-wrap; word-break: break-all; }
pre code { background: none; color: inherit; }
table { border-collapse: collapse; width: 100%; margin: 8px 0; font-size: 9pt; page-break-inside: auto; }
th { background: #0f766e; color: #fff; text-align: left; padding: 4px 6px; }
td { border-bottom: 1px solid #e5e7eb; padding: 3px 6px; vertical-align: top; }
tr { page-break-inside: avoid; }
img { max-width: 100%; border: 1px solid #cbd5e1; border-radius: 6px; box-shadow: 0 1px 3px rgba(0,0,0,.12); margin: 6px 0 2px; }
figure { margin: 8px 0 12px; page-break-inside: avoid; }
figcaption { font-size: 8.5pt; color: #64748b; text-align: center; }
blockquote { border-left: 4px solid #f59e0b; background: #fffbeb; margin: 8px 0; padding: 6px 10px; color: #78350f; }
.cover { height: 250mm; display: flex; flex-direction: column; justify-content: center; text-align: center; page-break-after: always; }
.cover h1 { border: none; font-size: 28pt; page-break-before: avoid; }
.cover .sub { font-size: 15pt; color: #334155; }
.cover .meta { margin-top: 40px; color: #64748b; font-size: 10pt; }
nav#TOC { page-break-after: always; }
nav#TOC ul { list-style: none; padding-left: 14px; }
nav#TOC > ul { padding-left: 0; }
nav#TOC a { color: #0f172a; text-decoration: none; }
.mobile img { max-width: 32%; display: inline-block; margin-right: 1%; }
"""


def shot_path(name):
    matches = sorted(glob.glob(os.path.join(SHOTS, f'*-{name}.jpg')))
    if not matches:
        print(f'  ! screenshot not found: {name}', file=sys.stderr)
        return None
    return matches[0]


def resolve_shots(md):
    """Replace ![caption](shot:name) with an embedded figure using the real screenshot file."""
    def repl(m):
        caption, name = m.group(1), m.group(2)
        p = shot_path(name)
        if not p:
            return f'> Screenshot "{name}" is not available in this build.'
        data = base64.b64encode(open(p, 'rb').read()).decode()
        return f'<figure><img src="data:image/jpeg;base64,{data}" alt="{html.escape(caption)}"/><figcaption>{html.escape(caption)}</figcaption></figure>'
    return re.sub(r'!\[([^\]]*)\]\(shot:([a-z0-9-]+)\)', repl, md)


def md_to_html(md_path, title, subtitle):
    md = open(md_path, encoding='utf-8').read()
    md = resolve_shots(md)
    res = subprocess.run(['pandoc', '--from', 'gfm+raw_html', '--to', 'html5', '--toc', '--toc-depth=2', '--standalone', '--metadata', f'title={title}'],
                         input=md.encode(), capture_output=True, check=True)
    body = res.stdout.decode()
    body = re.sub(r'<header id="title-block-header">.*?</header>', '', body, flags=re.S)
    cover = (f'<div class="cover"><h1>{html.escape(title)}</h1><div class="sub">{html.escape(subtitle)}</div>'
             f'<div class="meta">Inventory Management – One Solution · Multi-tenant SaaS ERP &amp; Inventory Platform<br/>Generated from the implemented application</div></div>')
    body = body.replace('<body>', f'<body>{cover}', 1)
    body = body.replace('</head>', f'<style>{CSS}</style></head>', 1)
    return body


def render_pdf(html_path, pdf_path):
    script = f"""
const {{ chromium }} = require('@playwright/test');
const fs = require('fs');
(async () => {{
  const exe = fs.existsSync('/opt/pw-browsers/chromium') ? '/opt/pw-browsers/chromium' : undefined;
  const b = await chromium.launch(exe ? {{ executablePath: exe }} : {{}});
  const p = await b.newPage();
  await p.goto('file://{html_path}', {{ waitUntil: 'load' }});
  await p.pdf({{ path: '{pdf_path}', format: 'A4', printBackground: true, displayHeaderFooter: true,
    headerTemplate: '<div></div>',
    footerTemplate: '<div style="font-size:8px;color:#64748b;width:100%;text-align:center">Inventory Management – One Solution · Page <span class=pageNumber></span> of <span class=totalPages></span></div>',
    margin: {{ top: '16mm', bottom: '18mm', left: '14mm', right: '14mm' }} }});
  await b.close();
}})();
"""
    subprocess.run(['node', '-e', script], cwd=os.path.join(ROOT, 'frontend'), check=True)


def build_db_doc(env):
    """Database documentation generated from information_schema of the live database."""
    def q(sql):
        r = subprocess.run(['psql', '-h', env['DB_HOST'], '-p', env['DB_PORT'], '-U', env['DB_USER'], '-d', env['DB_NAME'], '-At', '-F', '\t', '-c', sql],
                           capture_output=True, text=True, env={**os.environ, 'PGPASSWORD': env.get('DB_PASSWORD', '')}, check=True)
        return [l.split('\t') for l in r.stdout.strip().splitlines() if l]
    tables = [t[0] for t in q("select table_name from information_schema.tables where table_schema='public' and table_type='BASE TABLE' and table_name <> '__EFMigrationsHistory' order by 1")]
    cols = q("select table_name, column_name, data_type, coalesce(character_maximum_length::text,''), coalesce(numeric_precision::text,''), coalesce(numeric_scale::text,''), is_nullable from information_schema.columns where table_schema='public' order by table_name, ordinal_position")
    fks = q("""select tc.table_name, kcu.column_name, ccu.table_name, rc.delete_rule from information_schema.table_constraints tc
               join information_schema.key_column_usage kcu on tc.constraint_name=kcu.constraint_name and tc.table_schema=kcu.table_schema
               join information_schema.constraint_column_usage ccu on ccu.constraint_name=tc.constraint_name
               join information_schema.referential_constraints rc on rc.constraint_name=tc.constraint_name
               where tc.constraint_type='FOREIGN KEY' and tc.table_schema='public' order by 1,2""")
    idx = q("select tablename, indexname, indexdef from pg_indexes where schemaname='public' order by 1,2")
    migrations = q('select "MigrationId", "ProductVersion" from "__EFMigrationsHistory" order by 1')
    groups = {
        'SaaS platform': ['SystemSettings', 'BusinessTypes', 'InventoryLevels', 'ModuleDefinitions', 'ModuleTemplates', 'ModuleTemplateItems', 'Organisations', 'OrganisationSettings', 'OrganisationModules', 'OrganisationConfigurationSnapshots', 'SubscriptionPlans', 'OrganisationSubscriptions', 'LicenceKeys', 'LicenceActivations', 'Payments', 'AuditLogs', 'BackupRecords'],
        'Identity & organisation': ['Users', 'Roles', 'UserRoles', 'RolePermissions', 'UserPermissions', 'UserWarehouses', 'Branches', 'Departments', 'Designations', 'EmployeeProfiles', 'RefreshTokens', 'LoginHistories', 'UserTokens', 'UserPreferences'],
        'Inventory & stock ledger': ['Categories', 'Brands', 'Units', 'UnitConversions', 'Products', 'ProductImages', 'ProductBarcodes', 'ProductComponents', 'Warehouses', 'WarehouseLocations', 'StockBalances', 'StockTransactions', 'StockBatches', 'ProductSerialNumbers', 'StockReservations', 'StockEntries', 'StockEntryItems', 'StockAdjustments', 'StockAdjustmentItems', 'StockTransfers', 'StockTransferItems', 'StockAudits', 'StockAuditItems', 'DocumentSequences', 'Budgets'],
        'Purchase': ['Suppliers', 'PurchaseRequisitions', 'PurchaseRequisitionItems', 'PurchaseQuotations', 'PurchaseQuotationItems', 'PurchaseOrders', 'PurchaseOrderItems', 'GoodsReceipts', 'GoodsReceiptItems', 'PurchaseInvoices', 'PurchaseInvoiceItems', 'PurchaseReturns', 'PurchaseReturnItems', 'SupplierPayments'],
        'Sales': ['Customers', 'SalesQuotations', 'SalesQuotationItems', 'SalesOrders', 'SalesOrderItems', 'SalesInvoices', 'SalesInvoiceItems', 'DeliveryChallans', 'DeliveryChallanItems', 'SalesReturns', 'SalesReturnItems', 'CustomerPayments'],
        'Assets': ['AssetCategories', 'Assets', 'AssetAssignments', 'AssetTransfers', 'AssetMaintenances', 'AssetDepreciations', 'AssetDisposals'],
        'Manufacturing': ['BillOfMaterials', 'BillOfMaterialItems', 'ProductionOrders', 'ProductionMaterials', 'ProductionOutputs', 'QualityInspections', 'ProductionScraps'],
        'Operations, reports & integration': ['TaskItems', 'TaskAssignments', 'TaskComments', 'Attachments', 'Notifications', 'NotificationTemplates', 'ApprovalWorkflows', 'ApprovalSteps', 'ApprovalRequests', 'ApprovalHistories', 'ReportTemplates', 'ReportExportJobs', 'IntegrationSettings', 'TallyMappings', 'TallySyncLogs'],
        'Licensing & GST compliance': ['UserLicenceSeats', 'GstComplianceSettings', 'EInvoiceRecords', 'EwayBills'],
        'Subcontracting & routing': ['SubcontractOrders', 'SubcontractMaterials', 'SubcontractMovements', 'WorkCenters', 'BomOperations', 'ProductionOperations'],
        'Finance': ['Accounts', 'JournalEntries', 'JournalLines', 'FinanceSettings'],
        'CRM': ['Leads', 'Opportunities', 'CrmActivities'],
        'HRMS & payroll': ['Holidays', 'LeaveTypes', 'LeaveApplications', 'AttendanceRecords', 'SalaryStructures', 'PayrollRuns', 'Payslips'],
    }
    grouped = {t for g in groups.values() for t in g}
    leftovers = [t for t in tables if t not in grouped]
    if leftovers: groups['Other'] = leftovers
    out = ['# Overview', '',
           f'The platform uses a single PostgreSQL database with **{len(tables)} tables**. Tenant-owned tables carry an `OrganisationId` foreign key '
           'to `Organisations`, enforced by EF Core global query filters **and** by service-level checks / the `SaveChanges` tenant guard. '
           'Primary keys are time-ordered UUID v7 values; quantities and money use `numeric(18,4)`; all timestamps are stored in UTC (`timestamp with time zone`) '
           'and displayed in the organisation time zone. Master data uses soft delete (`IsDeleted`); posted stock transactions are immutable '
           '(corrections are reversal rows). Optimistic concurrency uses PostgreSQL `xmin` on documents, stock balances and batches.', '',
           '## Applied migrations', '', '| Migration | EF Core version |', '|---|---|'] + [f'| {m[0]} | {m[1]} |' for m in migrations] + ['',
           '## Relationship diagram', '', 'Key relationships between the main entities (arrows point to the referenced table):', '', '<div>' + er_svg(fks) + '</div>', '']
    for g, ts in groups.items():
        out += [f'# {g}', '']
        for t in [x for x in ts if x in tables]:
            out += [f'## {t}', '', '| Column | Type | Null |', '|---|---|---|']
            for c in [c for c in cols if c[0] == t]:
                typ = c[2] + (f'({c[3]})' if c[3] else f'({c[4]},{c[5]})' if c[2] == 'numeric' and c[4] else '')
                out.append(f'| {c[1]} | {typ} | {"yes" if c[6] == "YES" else "no"} |')
            rel = [f for f in fks if f[0] == t]
            if rel:
                out += ['', '**Foreign keys:** ' + '; '.join(f'`{f[1]}` → `{f[2]}` ({f[3].lower()})' for f in rel)]
            ix = [i for i in idx if i[0] == t and not i[1].startswith('PK_')]
            if ix:
                out += ['', '**Indexes:** ' + '; '.join(f'`{i[1]}`' + (' (unique)' if 'UNIQUE' in i[2] else '') for i in ix)]
            out.append('')
    open(os.path.join(DOCS, 'Database_Documentation.md'), 'w', encoding='utf-8').write('\n'.join(out))


def er_svg(fks):
    nodes = {
        'Organisations': (330, 20), 'Users': (40, 120), 'Roles': (40, 220), 'RolePermissions': (40, 320), 'OrganisationSubscriptions': (560, 120),
        'SubscriptionPlans': (760, 120), 'LicenceKeys': (760, 220), 'OrganisationModules': (330, 120),
        'Products': (330, 300), 'Categories': (180, 420), 'Units': (330, 420), 'Warehouses': (560, 300), 'StockBalances': (560, 420),
        'StockTransactions': (760, 420), 'StockBatches': (760, 320), 'Suppliers': (40, 520), 'PurchaseOrders': (180, 520), 'GoodsReceipts': (330, 560),
        'Customers': (560, 520), 'SalesInvoices': (760, 540), 'Assets': (40, 420), 'AssetCategories': (40, 640), 'AssetAssignments': (180, 640), 'EmployeeProfiles': (330, 660),
    }
    w, h = 140, 30
    edges = {(a, c) for a, _, c, _ in fks if a in nodes and c in nodes and a != c}
    svg = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 920 720" width="100%" style="font-family:Arial;font-size:11px">',
           '<defs><marker id="arr" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="6" markerHeight="6" orient="auto"><path d="M0,0L10,5L0,10z" fill="#64748b"/></marker></defs>']
    for a, b in sorted(edges):
        (x1, y1), (x2, y2) = nodes[a], nodes[b]
        svg.append(f'<line x1="{x1 + w / 2}" y1="{y1 + h / 2}" x2="{x2 + w / 2}" y2="{y2 + h / 2}" stroke="#94a3b8" stroke-width="1" marker-end="url(#arr)" opacity=".8"/>')
    for n, (x, y) in nodes.items():
        fill = '#0f766e' if n == 'Organisations' else '#134e4a' if n.startswith('Stock') else '#1e3a8a'
        svg.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="6" fill="{fill}"/><text x="{x + w / 2}" y="{y + 19}" fill="#fff" text-anchor="middle">{n}</text>')
    svg.append('<text x="10" y="710" fill="#64748b">Every tenant table (all except platform tables) also references Organisations via OrganisationId – omitted for clarity.</text></svg>')
    return ''.join(svg)


def build_api_doc(api):
    spec = json.load(urllib.request.urlopen(f'{api}/swagger/v1/swagger.json'))
    groups = {}
    for path, ops in spec['paths'].items():
        for method, op in ops.items():
            tag = (op.get('tags') or ['Other'])[0]
            groups.setdefault(tag, []).append((method.upper(), path, op.get('summary', '')))
    out = ['# Overview', '',
           f'Base URL: `/api/v1`. **{sum(len(v) for v in groups.values())} operations** in {len(groups)} controllers. '
           'Interactive documentation (OpenAPI 3 / Swagger UI) is served at `/swagger` by the running API.', '',
           '## Conventions', '',
           '* **Authentication:** `Authorization: Bearer <access token>` (JWT, 30 min). Obtain via `POST /api/v1/auth/login`; renew with `POST /api/v1/auth/refresh` (rotating refresh tokens, reuse detection).',
           '* **Envelope:** success → `{ "success": true, "data": … }`; error → `{ "success": false, "code": "…", "message": "…", "errors": { "field": ["…"] } }`.',
           '* **Status codes:** 401 unauthenticated · 402 subscription expired / plan limit · 403 forbidden (permission, module not enabled, suspended organisation) · 404 not found (also for other tenants\' records) · 409 conflict / duplicate · 422 validation · 423 locked out · 429 rate limited.',
           '* **Lists:** `page`, `pageSize` (≤ 5000), `search`, `sort`, `desc`, `dateFrom`, `dateTo`; any other query parameter that matches a property is an exact-match filter.',
           '* **Tenancy:** the organisation is resolved from the token – no organisation id is ever accepted from the client for tenant data.',
           '* **Rate limits:** authentication and setup endpoints are limited per IP (default 20/min).', '',
           '## Generic resources', '',
           '`/api/v1/masters/{resource}` serves: categories, brands, units, unit-conversions, products, warehouses, warehouse-locations, suppliers, customers, branches, departments, designations, asset-categories, assets, budgets, quality-inspections, asset-maintenance.', '',
           '`/api/v1/documents/{type}` serves: purchase-requisitions, purchase-quotations, purchase-orders, goods-receipts, purchase-invoices, purchase-returns, sales-quotations, sales-orders, online-orders, sales-invoices, delivery-challans, sales-returns, opening-stock, stock-inward, stock-outward, stock-adjustments, stock-transfers, stock-audits. '
           'Lifecycle: `POST` (draft) → `submit` (approval) → `post` (stock / ledger effect) → optional `cancel` (reversal).', '']
    for tag in sorted(groups):
        out += [f'# {tag}', '', '| Method | Path | Description |', '|---|---|---|']
        for m, p, s in sorted(groups[tag], key=lambda x: (x[1], x[0])):
            out.append(f'| {m} | `{p}` | {s.replace("|", "/")} |')
        out.append('')
    open(os.path.join(DOCS, 'API_Documentation.md'), 'w', encoding='utf-8').write('\n'.join(out))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--api', default=os.environ.get('API_URL', 'http://localhost:5080'))
    ap.add_argument('--skip-db', action='store_true')
    ap.add_argument('--skip-api', action='store_true')
    a = ap.parse_args()
    env = {'DB_HOST': 'localhost', 'DB_PORT': '5431', 'DB_NAME': 'InventryMgmt', 'DB_USER': 'postgres', 'DB_PASSWORD': ''}
    envfile = os.path.join(ROOT, '.env')
    if os.path.exists(envfile):
        for line in open(envfile):
            if '=' in line and not line.strip().startswith('#'):
                k, v = line.strip().split('=', 1); env[k] = v
    env.update({k: os.environ[k] for k in env if k in os.environ})
    os.makedirs(OUT, exist_ok=True)
    if not a.skip_db: build_db_doc(env)
    if not a.skip_api: build_api_doc(a.api)
    docs = [
        ('Complete_User_Manual', 'Inventory Management – One Solution', 'Complete User Manual & System Administration Guide'),
        ('Installation_Guide', 'Installation Guide', 'Installing, configuring and running the platform'),
        ('Database_Documentation', 'Database Documentation', 'PostgreSQL schema, relationships and data rules'),
        ('API_Documentation', 'API Documentation', 'REST API v1 reference'),
        ('Administrator_Guide', 'Administrator Guide', 'Root Admin and Organisation Admin operations, security, backup and troubleshooting'),
    ]
    for name, title, sub in docs:
        src = os.path.join(DOCS, f'{name}.md')
        html_path = os.path.join(OUT, f'{name}.html')
        open(html_path, 'w', encoding='utf-8').write(md_to_html(src, title, sub))
        render_pdf(html_path, os.path.join(OUT, f'{name}.pdf'))
        os.remove(html_path)
        print(f'  ✓ {name}.pdf')


if __name__ == '__main__':
    main()
