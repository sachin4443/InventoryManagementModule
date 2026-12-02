/**
 * End-to-end acceptance workflow (spec section 26) executed against the real running application.
 * It also captures the real screenshots used in the PDF documentation (docs/screenshots).
 *
 * Preconditions: a freshly installed instance (run.sh) whose first-run setup has NOT been completed,
 * and SETUP_TOKEN_FILE pointing to App_Data/setup-token.txt (default ../App_Data/setup-token.txt).
 */
import { test, expect, type Page, type APIRequestContext } from '@playwright/test'
import { readFileSync, mkdirSync, writeFileSync, existsSync } from 'node:fs'
import { createServer } from 'node:http'
import path from 'node:path'

const SHOTS = path.resolve(process.cwd(), '../docs/screenshots')
const TOKEN_FILE = process.env.SETUP_TOKEN_FILE ?? path.resolve(process.cwd(), '../App_Data/setup-token.txt')
mkdirSync(SHOTS, { recursive: true })
mkdirSync(path.resolve(SHOTS, '../sample-exports'), { recursive: true })

const ROOT = { user: 'rootadmin', email: 'root@onesolution.local', pass: 'Root@12345' }
const ADMIN = { user: 'acme.admin', email: 'admin@acme-traders.test', pass: 'Acme@12345' }

let n = 0
async function shot(page: Page, name: string, fullPage = false) {
  await page.waitForTimeout(500)
  n++
  await page.screenshot({ path: path.join(SHOTS, `${String(n).padStart(2, '0')}-${name}.jpg`), type: 'jpeg', quality: 78, fullPage })
}

async function selectEntity(page: Page, input: ReturnType<Page['locator']>, text: string) {
  await input.click()
  await input.pressSequentially(text, { delay: 20 })
  const option = page.locator('.react-select__option', { hasText: text }).first()
  await option.waitFor({ timeout: 15000 })
  await option.click()
}

async function login(page: Page, user: string, pass: string) {
  await page.goto('/login')
  await page.fill('#login-user', user)
  await page.fill('#login-pass', pass)
  await page.click('form button.btn-primary')
  await page.waitForURL(/\/(app|root)/)
  await page.waitForLoadState('networkidle')
}

async function logout(page: Page) {
  await page.evaluate(() => localStorage.clear())
  await page.goto('/login')
}

/** Authenticated API helper bound to the current browser session token. */
async function apiFor(page: Page, request: APIRequestContext) {
  const auth = await page.evaluate(() => JSON.parse(localStorage.getItem('imos.auth') ?? '{}'))
  const headers = { Authorization: `Bearer ${auth.accessToken}` }
  const call = async (method: 'get' | 'post' | 'put', url: string, data?: any) => {
    const res = await request[method](`/api/v1${url}`, { headers, data })
    const body = await res.json().catch(() => ({}))
    if (!res.ok()) throw new Error(`${method.toUpperCase()} ${url} → ${res.status()} ${JSON.stringify(body)}`)
    return body.data
  }
  return { get: (u: string) => call('get', u), post: (u: string, d?: any) => call('post', u, d ?? {}), put: (u: string, d: any) => call('put', u, d) }
}

function startMockTally(port: number) {
  const server = createServer((req, res) => {
    let body = ''
    req.on('data', (c) => (body += c))
    req.on('end', () => {
      res.setHeader('Content-Type', 'text/xml')
      if (req.method === 'GET') return res.end('<RESPONSE>TallyPrime Server is Running</RESPONSE>')
      if (body.includes('ListOfCompanies')) return res.end('<ENVELOPE><COLLECTION><COMPANY NAME="Acme Traders (Tally)"><NAME>Acme Traders (Tally)</NAME></COMPANY></COLLECTION></ENVELOPE>')
      if (body.includes('<VOUCHER')) return res.end('<RESPONSE><CREATED>1</CREATED><ALTERED>0</ALTERED><ERRORS>0</ERRORS></RESPONSE>')
      res.end('<ENVELOPE><COLLECTION><LEDGER NAME="Purchase Accounts"/><LEDGER NAME="Sales Accounts"/><LEDGER NAME="Tech Distributors Pvt Ltd"/></COLLECTION></ENVELOPE>')
    })
  })
  server.listen(port, '127.0.0.1')
  return server
}

test.describe.configure({ mode: 'serial' })

test('complete acceptance workflow with documentation screenshots', async ({ page, request, browser }) => {
  const consoleErrors: string[] = []
  page.on('pageerror', (e) => consoleErrors.push(e.message))

  // ---------- Step 1-2: first-run setup ----------
  await page.goto('/login')
  await page.waitForURL(/\/setup/)
  await shot(page, 'first-run-setup', true)
  const token = readFileSync(TOKEN_FILE, 'utf8').trim()
  await page.fill('#s-setupToken', token)
  await page.fill('#s-fullName', 'Platform Root Admin')
  await page.fill('#s-username', ROOT.user)
  await page.fill('#s-email', ROOT.email)
  await page.fill('#s-password', ROOT.pass)
  await page.fill('#s-confirmPassword', ROOT.pass)
  await page.click('button:has-text("Complete setup")')
  await page.waitForURL(/\/login/)
  await shot(page, 'login')

  // ---------- Step 3: root admin ----------
  await login(page, ROOT.user, ROOT.pass)
  await expect(page.locator('h1')).toHaveText('Platform Dashboard')
  await shot(page, 'root-dashboard')
  const rootApi = await apiFor(page, request)

  // ---------- Step 4: subscription plans (Free plan exists permanently) ----------
  await page.click('a:has-text("Subscription Plans")')
  await expect(page.locator('td', { hasText: 'Free · lifetime' })).toBeVisible()
  await page.click('button:has-text("+ New plan")')
  await page.fill('#f-name', 'Business Yearly')
  await page.fill('#f-code', 'BIZ-YEARLY')
  await page.fill('#f-price', '24000')
  await page.selectOption('#f-billingType', 'Yearly')
  await page.fill('#f-maxUsers', '25'); await page.fill('#f-maxBranches', '5'); await page.fill('#f-maxWarehouses', '10'); await page.fill('#f-maxProducts', '10000')
  await page.fill('#f-graceDays', '7')
  await shot(page, 'plan-create')
  await page.click('.modal button[type=submit]')
  await expect(page.locator('td', { hasText: 'Business Yearly' })).toBeVisible()
  await shot(page, 'plans-list')

  // Module templates
  await page.click('a:has-text("Module Templates")')
  await expect(page.locator('td', { hasText: 'General Business / ERP – Advanced ERP Level Inventory' })).toBeVisible()
  await shot(page, 'module-templates')
  await page.locator('tr', { hasText: 'Retail / Wholesale Shop – Basic Inventory' }).locator('button:has-text("Edit")').click()
  await page.waitForSelector('.modal')
  await shot(page, 'module-template-editor')
  await page.click('.modal .btn-close')

  // ---------- Steps 5-8: create organisation ----------
  await page.goto('/root/organisations/new')
  await page.fill('#f-name', 'Acme Traders Pvt Ltd')
  await page.fill('#f-code', 'ACME')
  await page.fill('#f-gstin', '27ABCDE1234F1Z5')
  await page.fill('#f-pan', 'ABCDE1234F')
  await page.fill('#f-email', 'accounts@acme-traders.test')
  await page.fill('#f-mobile', '+91 98200 00000')
  await page.fill('#f-contactPerson', 'Asha Mehta')
  await page.fill('#f-address', 'Plot 12, MIDC Industrial Area')
  await page.fill('#f-state', 'Maharashtra'); await page.fill('#f-city', 'Pune'); await page.fill('#f-pinCode', '411019')
  await shot(page, 'organisation-create-info')
  await page.locator('label', { hasText: 'General Business / ERP' }).click()
  await page.locator('label', { hasText: 'Advanced ERP Level Inventory' }).click()
  await page.locator('select[aria-label="Plan"]').selectOption({ label: 'Business Yearly – ₹24000 / Yearly' })
  await page.waitForTimeout(800)
  await page.locator('h6', { hasText: 'A. Business type' }).scrollIntoViewIfNeeded()
  await shot(page, 'organisation-business-type-level')
  await page.locator('h6', { hasText: 'Modules (' }).scrollIntoViewIfNeeded()
  await shot(page, 'organisation-modules')
  await page.fill('#adm-fullName', 'Asha Mehta'); await page.fill('#adm-email', ADMIN.email); await page.fill('#adm-mobile', '9820000000')
  await page.fill('#adm-username', ADMIN.user); await page.fill('#adm-password', ADMIN.pass); await page.fill('#adm-confirmPassword', ADMIN.pass)
  await page.locator('#adm-fullName').scrollIntoViewIfNeeded()
  await shot(page, 'organisation-admin')
  await page.click('button:has-text("Create organisation")')
  await page.waitForURL(/\/root\/organisations\/[0-9a-f-]{36}/)
  await expect(page.locator('h1')).toHaveText('Acme Traders Pvt Ltd')
  await shot(page, 'organisation-overview')
  const orgId = page.url().split('/').pop()!
  await page.click('button.nav-link:has-text("Modules & features")')
  await shot(page, 'organisation-module-config')
  await page.click('button.nav-link:has-text("Subscription")')
  await page.click('button:has-text("Generate key for selected plan")')
  await expect(page.locator('textarea.font-monospace')).toBeVisible()
  await shot(page, 'organisation-subscription-licence')

  // Root Admin grants an extra module (POS) to this General ERP organisation
  const details = await rootApi.get(`/root/organisations/${orgId}`)
  await rootApi.put(`/root/organisations/${orgId}/modules`, [...details.modules.map((m: any, i: number) => ({ moduleCode: m.moduleCode, isEnabled: m.isEnabled, customLabel: m.customLabel, sortOrder: i, allowedActions: 0 })),
    { moduleCode: 'pos', isEnabled: true, customLabel: null, sortOrder: 99, allowedActions: 0 }])

  // Licence keys screen
  await page.goto('/root/licences')
  await page.waitForSelector('td .font-monospace')
  await page.locator('tbody tr').first().locator('button:has-text("View")').click()
  await page.waitForSelector('.modal textarea')
  await shot(page, 'licence-key-view')
  await page.click('.modal .btn-close')

  // A second organisation (for tenant isolation checks)
  const types = await rootApi.get('/root/business-types'); const levels = await rootApi.get('/root/inventory-levels'); const plans = await rootApi.get('/root/plans')
  await rootApi.post('/root/organisations', {
    name: 'Globex Retail', code: 'GLOBEX', businessTypeId: types.find((t: any) => t.code === 'RETAIL').id, inventoryLevelId: levels.find((l: any) => l.code === 'COMPLETE').id,
    planId: plans.find((p: any) => p.isFree).id, sendWelcomeEmail: false, state: 'Gujarat',
    admin: { fullName: 'Gita Globex', email: 'admin@globex.test', username: 'globex.admin', password: 'Globex@12345', confirmPassword: 'Globex@12345' },
  })
  await page.goto('/root/organisations')
  await expect(page.locator('td', { hasText: 'Globex Retail' })).toBeVisible()
  await shot(page, 'organisations-list')
  await page.goto('/root/settings'); await shot(page, 'platform-settings')
  await page.goto('/root/backups'); await page.click('button:has-text("Run backup now")'); await page.waitForTimeout(2500); await shot(page, 'platform-backups')
  await page.goto('/root/audit'); await shot(page, 'platform-audit')
  await logout(page)

  // ---------- Step 9-10: organisation admin, branding ----------
  await login(page, ADMIN.user, ADMIN.pass)
  await expect(page.locator('.welcome')).toContainText('Acme Traders')
  const api = await apiFor(page, request)
  await page.goto('/app/branding')
  // Build a logo image from real rendered HTML
  const logoPage = await browser.newPage({ viewport: { width: 240, height: 80 }, deviceScaleFactor: 1 })
  await logoPage.setContent('<div style="width:240px;height:80px;display:flex;align-items:center;justify-content:center;gap:10px;font:700 30px Arial;background:#fff;color:#0f766e"><div style="width:44px;height:44px;border-radius:10px;background:#0f766e;color:#fff;display:grid;place-items:center">A</div>ACME</div>')
  const logoPath = path.resolve(SHOTS, '../acme-logo.png')
  writeFileSync(logoPath, await logoPage.screenshot({ type: 'png' }))
  await logoPage.close()
  await page.locator('input[type=file]').first().setInputFiles(logoPath)
  await page.waitForTimeout(1500)
  await page.locator('input[type=color]').nth(0).fill('#0f766e')
  await page.locator('input[type=color]').nth(2).fill('#134e4a')
  await page.fill('input.form-control >> nth=-1', 'Welcome to Acme Traders inventory portal')
  await page.click('button:has-text("Save branding")')
  await page.waitForTimeout(1500)
  await shot(page, 'branding')
  await page.goto('/app/settings'); await shot(page, 'organisation-settings')
  const brandedLogin = await browser.newPage({ viewport: { width: 1440, height: 900 }, deviceScaleFactor: 2 })
  await brandedLogin.goto('/login?org=ACME'); await brandedLogin.waitForTimeout(1500)
  await brandedLogin.screenshot({ path: path.join(SHOTS, `${String(++n).padStart(2, '0')}-organisation-login-branding.jpg`), type: 'jpeg', quality: 78 })
  await brandedLogin.close()

  // ---------- Step 11: departments, employees, roles ----------
  await page.goto('/app/departments')
  for (const d of ['Stores', 'Purchase', 'IT']) {
    await page.click('button:has-text("New Department")')
    await page.fill('#f-name', d)
    await page.click('.modal button[type=submit]')
    await expect(page.locator('td', { hasText: d }).first()).toBeVisible()
  }
  await shot(page, 'departments')
  await page.goto('/app/roles')
  await page.click('button.list-group-item:has-text("Warehouse Manager")')
  await shot(page, 'role-rights-tree')
  await page.click('button:has-text("New role")')
  await page.locator('label', { hasText: 'Role name' }).locator('xpath=following-sibling::input').fill('Auditor')
  await page.locator('.module-row', { hasText: 'Current Stock' }).locator('input[type=checkbox]').first().check()
  await page.locator('.module-row', { hasText: 'Stock Ledger' }).locator('input[type=checkbox]').first().check()
  await page.locator('.module-row', { hasText: 'Reports' }).first().locator('input[type=checkbox]').first().check()
  await page.click('button:has-text("Save role")')
  await page.waitForTimeout(800)

  await page.goto('/app/employees')
  await page.click('button:has-text("Add employee")')
  const modal = page.locator('.modal')
  await modal.locator('label:has-text("Full name *") + input').fill('Ravi Kumar')
  await modal.locator('label:has-text("Email") + input').first().fill('ravi@acme-traders.test')
  await modal.locator('label:has-text("Mobile") + input').fill('9811111111')
  await selectEntity(page, modal.locator('label:has-text("Department") + div input').first(), 'Stores')
  await modal.locator('label:has-text("Username") + input').fill('ravi.kumar')
  await modal.locator('label:has-text("Password") + input').fill('Ravi@12345')
  await modal.locator('label:has-text("Roles") + div input').click()
  await page.locator('.react-select__option', { hasText: 'Storekeeper' }).click()
  await shot(page, 'employee-create')
  await page.click('.modal-footer button:has-text("Save")')
  await expect(page.locator('td', { hasText: 'Ravi Kumar' })).toBeVisible()
  await api.post('/employees', { fullName: 'Neha Sharma', email: 'neha@acme-traders.test', createLogin: true, username: 'neha.sharma', password: 'Neha@12345', roleIds: [(await api.get('/roles')).find((r: any) => r.code === 'PURCHASE_MANAGER').id] })
  await page.reload(); await page.waitForLoadState('networkidle')
  await shot(page, 'employees')

  // ---------- Step 12: products, suppliers, customers, warehouses ----------
  const units = (await api.get('/masters/units?pageSize=50')).items
  const pcs = units.find((u: any) => u.code === 'PCS').id
  const cat = await api.post('/masters/categories', { name: 'Laptops & Computers', code: 'LAP' })
  const cat2 = await api.post('/masters/categories', { name: 'Accessories', code: 'ACC' })
  const brand = await api.post('/masters/brands', { name: 'Dell', code: 'DELL' })
  await page.goto('/app/products')
  await page.click('button:has-text("New Product")')
  await page.fill('#f-name', 'Dell Latitude 5440 Laptop')
  await page.selectOption('#f-productType', 'Simple')
  await selectEntity(page, page.locator('#f-categoryId'), 'Laptops')
  await selectEntity(page, page.locator('#f-brandId'), 'Dell')
  await selectEntity(page, page.locator('#f-unitId'), 'PCS')
  await page.fill('#f-hsnCode', '8471')
  await page.fill('#f-purchasePrice', '62000'); await page.fill('#f-sellingPrice', '72000'); await page.fill('#f-wholesalePrice', '69000'); await page.fill('#f-mrp', '78000')
  await page.selectOption('#f-gstRate', '18')
  await page.fill('#f-reorderLevel', '5'); await page.fill('#f-minimumStock', '2'); await page.fill('#f-reorderQuantity', '10')
  await page.check('#f-trackSerial')
  await page.fill('#f-warrantyMonths', '36')
  await shot(page, 'product-create')
  await page.click('.modal button[type=submit]')
  await expect(page.locator('td', { hasText: 'Dell Latitude 5440 Laptop' })).toBeVisible()
  const mk = (name: string, price: number, extra: any = {}) => api.post('/masters/products', { name, unitId: pcs, categoryId: cat2.id, purchasePrice: price, sellingPrice: Math.round(price * 1.25), mrp: Math.round(price * 1.4), gstRate: 18, reorderLevel: 10, productType: 'Simple', ...extra })
  const mouse = await mk('Logitech Wireless Mouse M185', 450, { barcode: '8901030865275' })
  const keyboard = await mk('Logitech Keyboard K120', 650)
  const cable = await mk('HDMI Cable 2m', 180, { trackBatch: true })
  const toner = await mk('HP 88A Toner Cartridge', 3200, { trackBatch: true, trackExpiry: true })
  await page.reload(); await page.waitForLoadState('networkidle')
  await shot(page, 'products')
  const laptop = (await api.get('/masters/products?search=Latitude')).items[0]

  const wh1 = (await api.get('/masters/warehouses')).items[0]
  const wh2 = await api.post('/masters/warehouses', { name: 'Mumbai Store', code: 'WH-MUM', warehouseType: 'Store', city: 'Mumbai' })
  await page.goto('/app/warehouses'); await shot(page, 'warehouses')
  const supplier = await api.post('/masters/suppliers', { name: 'Tech Distributors Pvt Ltd', contactPerson: 'Vikram', mobile: '9822222222', gstin: '27AAACT1234A1Z5', state: 'Maharashtra', city: 'Pune', paymentTermsDays: 30, rating: 4 })
  await api.post('/masters/suppliers', { name: 'Office Supplies Co', state: 'Gujarat', city: 'Ahmedabad', rating: 3 })
  const customer = await api.post('/masters/customers', { name: 'Zenith Software Ltd', customerType: 'Corporate', gstin: '27AAACZ9999K1Z2', state: 'Maharashtra', city: 'Pune', creditDays: 15 })
  const walkin = await api.post('/masters/customers', { name: 'Walk-in Customer', customerType: 'Retail' })
  await page.goto('/app/suppliers'); await shot(page, 'suppliers')
  await page.goto('/app/customers'); await shot(page, 'customers')

  // Opening stock for accessories
  const op = await api.post('/documents/opening-stock', { warehouseId: wh1.id, items: [
    { productId: mouse.id, quantity: 40, rate: 450 }, { productId: keyboard.id, quantity: 25, rate: 650 },
    { productId: cable.id, quantity: 100, rate: 180, batchNo: 'HD-2611' }, { productId: toner.id, quantity: 12, rate: 3200, batchNo: 'TN-01', expiryDate: new Date(Date.now() + 20 * 864e5).toISOString() } ] })
  await api.post(`/documents/opening-stock/${op.id}/post`)

  // ---------- Step 13: purchase order (UI) ----------
  await page.goto('/app/documents/purchase-orders/new')
  await selectEntity(page, page.locator('#h-supplierId'), 'Tech Distributors')
  await selectEntity(page, page.locator('#h-warehouseId'), 'Main Warehouse')
  await page.fill('#h-expectedDate', new Date(Date.now() + 7 * 864e5).toISOString().slice(0, 10))
  await page.fill('#h-paymentTerms', '30 days')
  const firstRow = page.locator('tbody tr').first()
  await selectEntity(page, firstRow.locator('input').first(), 'Dell Latitude')
  await firstRow.locator('input[aria-label=Quantity]').fill('10')
  await page.click('button:has-text("Add line")')
  const second = page.locator('tbody tr').nth(1)
  await selectEntity(page, second.locator('input').first(), 'Logitech Wireless')
  await second.locator('input[aria-label=Quantity]').fill('50')
  await shot(page, 'purchase-order-editor')
  await page.click('button:has-text("Save draft")')
  await page.waitForURL(/purchase-orders\/[0-9a-f-]{36}$/)
  await page.click('button:has-text("Submit for approval")')
  await expect(page.locator('.badge', { hasText: 'Approved' }).first()).toBeVisible()
  await page.click('button:has-text("Issue PO")')
  await page.click('.modal-footer button:has-text("Issue PO")')
  await expect(page.locator('.badge', { hasText: 'Posted' }).first()).toBeVisible()
  await shot(page, 'purchase-order-view')

  // ---------- Step 14-15: GRN from PO (partial receipt with serials) ----------
  await page.click('a:has-text("Receive goods (GRN)")')
  await page.waitForURL(/goods-receipts\/new/)
  await page.waitForSelector('tbody tr')
  const rows = page.locator('tbody tr')
  await rows.nth(0).locator('input[aria-label=Quantity]').fill('6')
  await rows.nth(0).locator('input[aria-label=Serials]').fill('DL5440-A001, DL5440-A002, DL5440-A003, DL5440-A004, DL5440-A005, DL5440-A006')
  await page.fill('#h-supplierInvoiceNo', 'TD/INV/8891')
  await shot(page, 'grn-editor')
  await page.click('button:has-text("Save draft")')
  await page.waitForURL(/goods-receipts\/[0-9a-f-]{36}$/)
  await page.click('button:has-text("Post GRN")')
  await page.click('.modal-footer button:has-text("Post GRN")')
  await expect(page.locator('.badge', { hasText: 'Posted' }).first()).toBeVisible()
  await expect(page.locator('td', { hasText: 'PURCHASE' }).first()).toBeVisible()
  await shot(page, 'grn-posted-ledger', true)
  const grnId = page.url().split('/').pop()
  await page.goto('/app/stock')
  await expect(page.locator('td', { hasText: 'Dell Latitude 5440 Laptop' })).toBeVisible()
  expect((await api.get(`/stock/balances?productId=${laptop.id}`)).items[0].quantity).toBe(6)
  await shot(page, 'current-stock')

  // Purchase invoice from GRN (API) + supplier payment
  const pendingGrn = await api.get(`/documents/goods-receipts/${grnId}/pending-lines`)
  const pi = await api.post('/documents/purchase-invoices', { supplierId: supplier.id, sourceDocumentId: grnId, sourceDocumentType: 'goods-receipts', supplierInvoiceNo: 'TD/INV/8891', items: pendingGrn.items.map((i: any) => ({ ...i, rate: i.rate })) })
  await api.post(`/documents/purchase-invoices/${pi.id}/post`)
  const piFull = await api.get(`/documents/purchase-invoices/${pi.id}`)
  await api.post('/payments/supplier', { partyId: supplier.id, invoiceId: pi.id, amount: Math.round(piFull.document.grandTotal / 2), mode: 'BankTransfer', reference: 'NEFT-001', paymentDate: new Date().toISOString() })

  // ---------- Step 16: stock outward, transfer, audit ----------
  const out = await api.post('/documents/stock-outward', { warehouseId: wh1.id, issuedTo: 'IT Department', items: [{ productId: laptop.id, quantity: 2, serialNumbers: 'DL5440-A001, DL5440-A002' }, { productId: mouse.id, quantity: 5 }] })
  await api.post(`/documents/stock-outward/${out.id}/post`)
  await page.goto('/app/documents/stock-transfers/new')
  await selectEntity(page, page.locator('#h-warehouseId'), 'Main Warehouse')
  await selectEntity(page, page.locator('#h-toWarehouseId'), 'Mumbai Store')
  const tr = page.locator('tbody tr').first()
  await selectEntity(page, tr.locator('input').first(), 'Logitech Keyboard')
  await tr.locator('input[aria-label=Quantity]').fill('8')
  await shot(page, 'stock-transfer-editor')
  await page.click('button:has-text("Save draft")')
  await page.waitForURL(/stock-transfers\/[0-9a-f-]{36}$/)
  await page.click('button:has-text("Dispatch & Receive")')
  await page.click('.modal-footer button:has-text("Dispatch & Receive")')
  await expect(page.locator('td', { hasText: 'TRANSFER_IN' })).toBeVisible()
  await shot(page, 'stock-transfer-posted', true)
  await page.goto('/app/stock-ledger'); await page.waitForLoadState('networkidle'); await shot(page, 'stock-ledger')
  // Stock inward (barcode scan into a document) and outward register
  await page.goto('/app/documents/stock-inward/new')
  await selectEntity(page, page.locator('#h-warehouseId'), 'Main Warehouse')
  await page.fill('input[aria-label="Scan barcode"]', '8901030865275'); await page.keyboard.press('Enter')
  await page.waitForTimeout(800)
  await page.locator('tbody tr').first().locator('input[aria-label=Quantity]').fill('20')
  await page.fill('#h-reference', 'Replenishment from local vendor')
  await shot(page, 'stock-inward-editor')
  await page.click('button:has-text("Save draft")')
  await page.waitForURL(/stock-inward\/[0-9a-f-]{36}$/)
  await page.click('button:has-text("Post Inward")'); await page.click('.modal-footer button:has-text("Post Inward")')
  await expect(page.locator('.badge', { hasText: 'Posted' }).first()).toBeVisible()
  await page.goto('/app/documents/stock-outward'); await page.waitForLoadState('networkidle'); await shot(page, 'stock-outward-list')

  await page.goto('/app/documents/stock-audits/new')
  await selectEntity(page, page.locator('#h-warehouseId'), 'Main Warehouse')
  await page.click('button:has-text("Load count sheet")')
  await page.waitForTimeout(1200)
  const mouseRow = page.locator('tbody tr', { hasText: 'Logitech Wireless' })
  await mouseRow.locator('input[aria-label=Quantity]').fill('33')
  await shot(page, 'stock-audit-count')
  await page.click('button:has-text("Save draft")')
  await page.waitForURL(/stock-audits\/[0-9a-f-]{36}$/)
  await page.click('button:has-text("Approve Variance & Adjust")')
  await page.click('.modal-footer button:has-text("Approve Variance & Adjust")')
  await expect(page.locator('.badge', { hasText: 'Posted' }).first()).toBeVisible()
  await shot(page, 'stock-audit-posted')

  // Sales flow: order → invoice
  const so = await api.post('/documents/sales-orders', { customerId: customer.id, warehouseId: wh1.id, items: [{ productId: laptop.id, quantity: 2, rate: 72000 }, { productId: mouse.id, quantity: 2 }] })
  await api.post(`/documents/sales-orders/${so.id}/post`)
  const soLines = await api.get(`/documents/sales-orders/${so.id}/pending-lines`)
  const inv = await api.post('/documents/sales-invoices', { customerId: customer.id, warehouseId: wh1.id, sourceDocumentId: so.id, sourceDocumentType: 'sales-orders',
    items: soLines.items.map((i: any) => ({ ...i, serialNumbers: i.productName.includes('Latitude') ? 'DL5440-A003, DL5440-A004' : undefined })) })
  await api.post(`/documents/sales-invoices/${inv.id}/post`)
  await page.goto(`/app/documents/sales-invoices/${inv.id}`); await page.waitForLoadState('networkidle'); await shot(page, 'sales-invoice')
  await api.post('/payments/customer', { partyId: customer.id, invoiceId: inv.id, amount: 50000, mode: 'UPI', reference: 'UPI-77812', paymentDate: new Date().toISOString() })

  // POS sale (UI)
  await page.goto('/app/pos')
  await selectEntity(page, page.locator('.card').first().locator('input').nth(0), 'Main Warehouse')
  await selectEntity(page, page.locator('.card').first().locator('input').nth(1), 'Walk-in')
  await page.fill('input[aria-label=Scan]', '8901030865275'); await page.keyboard.press('Enter')
  await page.waitForTimeout(800)
  await selectEntity(page, page.locator('.card').first().locator('input').last(), 'Logitech Keyboard')
  await page.waitForTimeout(500)
  await shot(page, 'pos-cart')
  await page.click('button:has-text("Checkout")')
  await expect(page.locator('.alert-success', { hasText: 'Last bill' })).toBeVisible()
  await shot(page, 'pos-completed')

  // ---------- Step 17: assets ----------
  const acat = await api.post('/masters/asset-categories', { name: 'Laptops', code: 'AC-LAP', kind: 'Hardware', depreciationMethod: 'StraightLine', usefulLifeYears: 3, salvagePercent: 5 })
  await api.post('/masters/asset-categories', { name: 'Software', code: 'AC-SW', kind: 'Software', depreciationMethod: 'StraightLine', usefulLifeYears: 1, salvagePercent: 0 })
  const asset = await api.post('/masters/assets', { name: 'Dell Latitude 5440 – Ravi', categoryId: acat.id, make: 'Dell', model: 'Latitude 5440', serialNumber: 'DL5440-A001', purchaseDate: new Date(Date.now() - 200 * 864e5).toISOString(), purchaseCost: 62000, supplierId: supplier.id, warrantyExpiry: new Date(Date.now() + 60 * 864e5).toISOString() })
  await api.post('/masters/assets', { name: 'HP LaserJet Pro M404', categoryId: acat.id, make: 'HP', model: 'M404dn', serialNumber: 'HPM404-778', purchaseDate: new Date(Date.now() - 400 * 864e5).toISOString(), purchaseCost: 21000, amcVendor: 'PrintCare', amcExpiry: new Date(Date.now() + 25 * 864e5).toISOString() })
  await page.goto('/app/assets')
  await page.locator('tr', { hasText: 'Dell Latitude 5440 – Ravi' }).locator('button:has-text("Assign")').click()
  await selectEntity(page, page.locator('.modal input').first(), 'Ravi')
  await page.locator('.modal input[type=date]').fill(new Date(Date.now() + 365 * 864e5).toISOString().slice(0, 10))
  await shot(page, 'asset-assign')
  await page.click('.modal-footer button:has-text("Assign")')
  await expect(page.locator('tr', { hasText: 'Dell Latitude 5440 – Ravi' }).locator('.badge', { hasText: 'Assigned' })).toBeVisible()
  await shot(page, 'asset-register')
  await page.goto('/app/asset-assignments'); await shot(page, 'asset-assignments')
  await api.post('/assets/depreciation/run', { periodEnd: new Date().toISOString() })
  await page.goto('/app/asset-depreciation'); await shot(page, 'asset-depreciation')
  expect(asset.id).toBeTruthy()

  // ---------- Step 18: tasks ----------
  await page.goto('/app/tasks')
  await page.click('button:has-text("New task")')
  await page.locator('.modal label:has-text("Title") + input').fill('Quarterly physical stock count – Main Warehouse')
  await page.locator('.modal textarea').first().fill('Count racks A–D and reconcile variances in the stock audit screen.')
  await page.locator('.modal label:has-text("Assign to") + div input').click()
  await page.locator('.react-select__option', { hasText: 'Ravi Kumar' }).click()
  await page.locator('.modal label:has-text("Assign to") + div input').click()
  await page.locator('.react-select__option', { hasText: 'Neha Sharma' }).click()
  await page.locator('.modal select').first().selectOption('High')
  await page.locator('.modal input[type=date]').fill(new Date(Date.now() + 3 * 864e5).toISOString().slice(0, 10))
  await page.click('.modal button:has-text("+ Item")'); await page.locator('.modal .input-group input.form-control').last().fill('Rack A – accessories')
  await shot(page, 'task-create')
  await page.click('.modal-footer button:has-text("Save")')
  await expect(page.locator('td', { hasText: 'Quarterly physical stock count' })).toBeVisible()
  await page.click('td:has-text("Quarterly physical stock count")')
  await page.fill('input[placeholder="Write a comment…"]', 'Started with rack A.')
  await page.click('button:has-text("Post")')
  await page.waitForTimeout(800)
  await shot(page, 'task-detail')
  await page.click('.modal .btn-close')

  // Approval workflow
  const roles = await api.get('/roles')
  await api.post('/approvals/workflows', { documentType: 'stock-adjustments', name: 'Stock adjustment approval', isActive: true, minimumAmount: 0, steps: [{ level: 1, name: 'Inventory manager', roleId: roles.find((r: any) => r.code === 'INVENTORY_MANAGER').id }, { level: 2, name: 'Organisation admin', roleId: roles.find((r: any) => r.code === 'ORG_ADMIN').id }] })
  const adj = await api.post('/documents/stock-adjustments', { warehouseId: wh1.id, adjustmentType: 'Damage', reason: 'Damaged in transit', items: [{ productId: cable.id, quantity: 3, batchNo: 'HD-2611' }] })
  await api.post(`/documents/stock-adjustments/${adj.id}/submit`)
  await page.goto('/app/approval-workflows'); await shot(page, 'approval-workflows')
  await page.goto('/app/approvals'); await shot(page, 'approvals-inbox')
  await page.locator('button:has-text("Approve")').first().click(); await page.click('.modal-footer button:has-text("Confirm")')
  await page.waitForTimeout(800)
  await page.locator('button:has-text("Approve")').first().click(); await page.click('.modal-footer button:has-text("Confirm")')
  await page.waitForTimeout(800)
  await api.post(`/documents/stock-adjustments/${adj.id}/post`)

  // ---------- Step 19-20: reports and exports ----------
  await page.goto('/app/reports')
  await page.click('button.list-group-item:has-text("Stock Valuation")')
  await page.click('button:has-text("Generate")')
  await expect(page.locator('tfoot')).toBeVisible()
  await shot(page, 'report-stock-valuation')
  for (const fmt of ['PDF', 'Excel', 'CSV']) {
    const [dl] = await Promise.all([page.waitForEvent('download'), page.click(`button:has-text("${fmt}")`)])
    expect(await dl.failure()).toBeNull()
    await dl.saveAs(path.resolve(SHOTS, `../sample-exports/stock-valuation.${fmt === 'Excel' ? 'xlsx' : fmt.toLowerCase()}`))
  }
  await page.click('button.list-group-item:has-text("Purchase Summary")'); await page.click('button:has-text("Generate")'); await page.waitForTimeout(800); await shot(page, 'report-purchase-summary')
  await page.click('button.list-group-item:has-text("Asset Register")'); await page.click('button:has-text("Generate")'); await page.waitForTimeout(800); await shot(page, 'report-asset-register')
  await page.goto('/app/report-builder'); await page.waitForTimeout(1500)
  await page.locator('select').first().selectOption({ label: 'Inventory – Stock Ledger' })
  await page.waitForTimeout(1500)
  await page.locator('label:has-text("Group by") + select').selectOption({ label: 'Type' })
  await page.click('button:has-text("Generate")'); await page.waitForTimeout(1200)
  await shot(page, 'report-builder')

  // ---------- Step 21: Tally ----------
  const tally = startMockTally(9099)
  try {
    await page.goto('/app/tally')
    await page.locator('label:has-text("Tally host / IP") + input').fill('127.0.0.1')
    await page.locator('label:has-text("Port") + input').fill('9099')
    await page.locator('label:has-text("Company name in Tally") + input').fill('Acme Traders (Tally)')
    await page.check('#ten')
    await page.click('button:has-text("Save")'); await page.waitForTimeout(600)
    await page.click('button:has-text("Test connection")')
    await expect(page.locator('.alert-success', { hasText: 'Connected to TallyPrime' })).toBeVisible()
    await shot(page, 'tally-connection')
    await page.click('button.nav-link:has-text("Mappings")'); await page.waitForTimeout(1000); await shot(page, 'tally-mappings')
    await page.click('button.nav-link:has-text("Sync & export")')
    await page.click('button:has-text("Sync now")'); await page.waitForTimeout(1500)
    await page.click('button.nav-link:has-text("Sync history")'); await page.waitForTimeout(1000); await shot(page, 'tally-sync-history')
    await page.click('button.nav-link:has-text("Compatibility")'); await shot(page, 'tally-compatibility')
  } finally { tally.close() }

  // Barcode labels
  await page.goto('/app/barcodes')
  await selectEntity(page, page.locator('.card input').first(), 'Logitech Wireless')
  await selectEntity(page, page.locator('.card input').first(), 'HDMI')
  await page.locator('label:has-text("Copies each") + input').fill('2')
  await page.waitForTimeout(800)
  await shot(page, 'barcode-labels')

  // ================= ERP: process flows, GST, finance, job work, manufacturing, CRM, HRMS =================
  await page.goto('/app/flows'); await page.waitForLoadState('networkidle'); await shot(page, 'erp-process-flows', true)

  // GST: inter-state invoice → IGST; e-invoice IRN and e-way bill recorded (manual mode)
  const kaCust = await api.post('/masters/customers', { name: 'Bengaluru Retail LLP', customerType: 'Corporate', gstin: '29AABCB1234C1Z9', state: 'Karnataka', city: 'Bengaluru', billingAddress: '12 MG Road' })
  const igstInv = await api.post('/documents/sales-invoices', { customerId: kaCust.id, warehouseId: wh1.id, vehicleNo: 'MH12AB1234', items: [{ productId: mouse.id, quantity: 10, rate: 650 }] })
  await api.post(`/documents/sales-invoices/${igstInv.id}/post`)
  await page.goto(`/app/documents/sales-invoices/${igstInv.id}`); await page.waitForLoadState('networkidle')
  await expect(page.locator('text=Inter-state (IGST)')).toBeVisible()
  await page.click('button:has-text("Record IRN manually")')
  await page.locator('.modal input.font-monospace').fill('a1b2c3d4e5f60718293a4b5c6d7e8f90a1b2c3d4e5f60718293a4b5c6d7e8f90')
  await page.locator('.modal input').nth(1).fill('112410000123456')
  await page.click('.modal button:has-text("Save")')
  await expect(page.locator('.Toastify__toast', { hasText: 'IRN recorded' })).toBeVisible()
  await page.click('button:has-text("Create e-way bill")')
  await page.locator('.modal input').first().fill('148')
  await page.locator('.modal input.font-monospace').fill('331009876543')
  await shot(page, 'gst-eway-bill-entry')
  await page.click('.modal button:has-text("Record EWB no.")')
  await expect(page.locator('.Toastify__toast', { hasText: 'E-way bill recorded' })).toBeVisible()
  await page.waitForTimeout(600); await shot(page, 'gst-invoice-irn-ewb', true)
  await page.goto('/app/gst'); await page.waitForLoadState('networkidle'); await shot(page, 'gst-dashboard')
  await page.goto('/app/gst-settings'); await page.waitForLoadState('networkidle'); await shot(page, 'gst-settings')
  await api.post('/payments/customer', { partyId: kaCust.id, invoiceId: igstInv.id, amount: 3000, mode: 'BankTransfer', reference: 'NEFT-55421' })

  // Third-party work order (job work)
  const rawBag = await api.post('/masters/products', { name: 'Plain Laptop Sleeve', unitId: (await api.get('/masters/units?search=PCS')).items[0].id, purchasePrice: 120, sellingPrice: 150, gstRate: 12, productType: 'RawMaterial', hsnCode: '42029200', reorderLevel: 150, reorderQuantity: 100 })
  const brandedBag = await api.post('/masters/products', { name: 'Printed Laptop Sleeve (ACME logo)', unitId: rawBag.unitId, purchasePrice: 180, sellingPrice: 260, gstRate: 12, productType: 'FinishedGood', hsnCode: '42029200' })
  await api.post(`/documents/stock-inward/${(await api.post('/documents/stock-inward', { warehouseId: wh1.id, items: [{ productId: rawBag.id, quantity: 200, rate: 120 }] })).id}/post`)
  const printer = await api.post('/masters/suppliers', { name: 'Pixel Screen Printers', gstin: '27AAKFP7788M1Z3', state: 'Maharashtra', city: 'Pune' })
  const sco = await api.post('/subcontracting', { supplierId: printer.id, productId: brandedBag.id, plannedQuantity: 100, serviceRate: 35, warehouseId: wh1.id, dueDate: new Date(Date.now() + 7 * 864e5).toISOString(), notes: '2-colour screen print, front logo', materials: [{ productId: rawBag.id, quantityPerUnit: 1 }] })
  await api.post(`/subcontracting/${sco.id}/dispatch`, { vehicleNo: 'MH12CD4321' })
  await api.post(`/subcontracting/${sco.id}/receive`, { quantity: 60, batchNo: 'PRT-0601' })
  await page.goto('/app/subcontracting'); await page.waitForLoadState('networkidle')
  await page.locator('tr', { hasText: sco.number }).click()
  await expect(page.locator('.modal h6', { hasText: 'Challans & receipts' })).toBeVisible()
  await shot(page, 'job-work-order')
  await page.click('.modal .btn-close')

  // Manufacturing: work centres + routing + MRP
  const wcCut = await api.post('/masters/work-centres', { code: 'WC-PRINT', name: 'Screen printing table', costPerHour: 400, capacityHoursPerDay: 8 })
  await api.post('/masters/work-centres', { code: 'WC-PACK', name: 'Packing line', costPerHour: 250, capacityHoursPerDay: 8 })
  const bom = await api.post('/production/boms', { name: 'Printed sleeve', productId: brandedBag.id, outputQuantity: 1, labourCost: 0, overheadCost: 5, isActive: true, items: [{ productId: rawBag.id, quantity: 1, scrapPercent: 2 }] })
  await api.put(`/manufacturing/boms/${bom.id}/operations`, [{ sequence: 10, name: 'Print logo', workCenterId: wcCut.id, setupMinutes: 20, runMinutesPerUnit: 1.5 }])
  await page.goto('/app/work-centres'); await page.waitForLoadState('networkidle')
  await selectEntity(page, page.locator('.card', { hasText: 'Routing (operations)' }).locator('input').first(), 'Printed sleeve')
  await page.waitForTimeout(800); await shot(page, 'work-centres-routing', true)
  await page.goto('/app/mrp'); await page.waitForLoadState('networkidle'); await page.waitForTimeout(800); await shot(page, 'mrp')

  // CRM: lead → activity → convert → opportunity pipeline
  const lead = await api.post('/masters/leads', { name: 'Rohit Kulkarni', companyName: 'Kulkarni Infotech', mobile: '9890011223', email: 'rohit@kulkarni-infotech.test', source: 'Website', expectedValue: 450000, requirement: '20 laptops with accessories', city: 'Nashik', state: 'Maharashtra', nextFollowUpAt: new Date(Date.now() + 864e5).toISOString() })
  await api.post('/masters/leads', { name: 'Sneha Joshi', companyName: 'Joshi Clinics', mobile: '9822012345', source: 'Referral', expectedValue: 120000, requirement: 'Billing PCs' })
  await api.post('/masters/crm-activities', { entityType: 'Lead', entityId: lead.id, activityType: 'Call', subject: 'Discussed configuration and budget', activityDate: new Date().toISOString(), nextFollowUpAt: new Date(Date.now() + 2 * 864e5).toISOString(), isDone: true })
  await page.goto('/app/crm/leads'); await page.waitForLoadState('networkidle'); await shot(page, 'crm-leads')
  const conv = await api.post(`/crm/leads/${lead.id}/convert`, { createOpportunity: true, expectedValue: 450000 })
  await api.post(`/crm/opportunities/${conv.opportunityId}/quotation`, [{ productId: mouse.id, quantity: 20, rate: 600 }])
  await api.post('/masters/opportunities', { name: 'Annual AMC – Zenith Software', customerId: customer.id, expectedValue: 180000 })
  await page.goto('/app/crm/opportunities'); await page.waitForLoadState('networkidle'); await shot(page, 'crm-opportunities-pipeline', true)

  // Finance: chart of accounts, vouchers, statements, bank reconciliation
  const accounts = await api.get('/finance/accounts')
  const acc = (code: string) => accounts.find((a: any) => a.systemCode === code).id
  await api.post('/finance/vouchers', { voucherType: 'Expense', narration: 'Office rent – current month', lines: [{ accountId: acc('GENERAL_EXP'), debit: 35000, credit: 0 }, { accountId: acc('BANK'), debit: 0, credit: 35000 }] })
  await api.post('/finance/vouchers', { voucherType: 'Contra', narration: 'Cash withdrawn for petty cash', lines: [{ accountId: acc('CASH'), debit: 10000, credit: 0 }, { accountId: acc('BANK'), debit: 0, credit: 10000 }] })
  await page.goto('/app/finance/accounts'); await page.waitForLoadState('networkidle'); await shot(page, 'finance-chart-of-accounts', true)
  await page.goto('/app/finance/vouchers'); await page.waitForLoadState('networkidle'); await shot(page, 'finance-vouchers')
  await page.click('button:has-text("New voucher")'); await page.waitForTimeout(500); await shot(page, 'finance-voucher-entry'); await page.click('.modal .btn-close')
  await page.goto('/app/finance/reports'); await page.waitForLoadState('networkidle'); await page.waitForTimeout(800); await shot(page, 'finance-trial-balance')
  await page.click('button.nav-link:has-text("Profit & loss")'); await page.waitForTimeout(1200); await shot(page, 'finance-profit-loss')
  await page.click('button.nav-link:has-text("Balance sheet")'); await page.waitForTimeout(1200); await shot(page, 'finance-balance-sheet')
  await page.goto('/app/finance/bank-reconciliation'); await page.waitForLoadState('networkidle')
  await selectEntity(page, page.locator('.card input').first(), 'Primary Bank')
  await page.waitForTimeout(800); await shot(page, 'finance-bank-reconciliation')

  // HRMS: holidays, leave types, salary structures, leave, attendance, payroll, self-service
  await api.post('/masters/holidays', { holidayDate: new Date(new Date().getFullYear(), 7, 15).toISOString(), name: 'Independence Day' })
  const cl = await api.post('/masters/leave-types', { code: 'CL', name: 'Casual Leave', annualQuota: 12, isPaid: true })
  await api.post('/masters/leave-types', { code: 'LWP', name: 'Leave Without Pay', annualQuota: 0, isPaid: false })
  const emps = (await api.get('/employees?pageSize=50')).items
  for (const e of emps) { const full = await api.get(`/employees/${e.id}`); await api.put(`/employees/${e.id}`, { ...full, joiningDate: new Date(Date.now() - 400 * 864e5).toISOString() }) }
  for (const [i, e] of emps.entries()) await api.post('/masters/salary-structures', { employeeId: e.id, effectiveFrom: new Date(Date.now() - 400 * 864e5).toISOString(), basic: 18000 + i * 6000, hra: 7200 + i * 2400, specialAllowance: 3000, professionalTax: 200, pfApplicable: true, esiApplicable: true, pan: 'ABCPM1234K', uan: `10012345678${i}` })
  const prevMonth = new Date(new Date().getFullYear(), new Date().getMonth() - 1, 10)
  const neha = emps.find((e: any) => e.fullName === 'Neha Sharma') ?? emps[0]
  const lv = await api.post('/hr/leaves', { employeeId: neha.id, leaveTypeId: cl.id, fromDate: prevMonth.toISOString(), toDate: prevMonth.toISOString(), halfDay: false, reason: 'Family function' })
  await api.post(`/hr/leaves/${lv.id}/decide`, { approve: true, comment: 'Approved' })
  await api.post('/hr/leaves', { employeeId: neha.id, leaveTypeId: cl.id, fromDate: new Date(Date.now() + 5 * 864e5).toISOString(), toDate: new Date(Date.now() + 6 * 864e5).toISOString(), halfDay: false, reason: 'Personal work' })
  await page.goto('/app/hr/leaves'); await page.waitForLoadState('networkidle'); await shot(page, 'hr-leave-management')
  const run = await api.post('/hr/payroll', { year: prevMonth.getFullYear(), month: prevMonth.getMonth() + 1 })
  await api.post(`/hr/payroll/${run.id}/post`)
  await page.goto('/app/hr/attendance'); await page.locator('select').first().selectOption(String(prevMonth.getMonth() + 1)); await page.waitForTimeout(1000); await shot(page, 'hr-attendance-register')
  await page.goto('/app/hr/payroll'); await page.waitForLoadState('networkidle')
  await page.locator('tr', { hasText: String(prevMonth.getFullYear()) }).first().click()
  await expect(page.locator('.modal', { hasText: 'Net pay' })).toBeVisible()
  await shot(page, 'hr-payroll-run')
  await page.click('.modal .btn-close')
  await page.goto('/app/hr/me'); await page.waitForLoadState('networkidle'); await page.waitForTimeout(600); await shot(page, 'hr-self-service')
  const pl = await api.post('/reports/profit-loss/run', {})
  expect(pl.rows.some((r: any) => r.Particulars === 'NET PROFIT')).toBeTruthy()

  // Communication, subscription, backups, personalisation
  await page.goto('/app/communication'); await shot(page, 'email-sms-settings')
  await page.goto('/app/subscription'); await shot(page, 'subscription')
  await page.goto('/app/backups'); await page.click('button:has-text("Export organisation data")'); await page.waitForTimeout(2000); await shot(page, 'organisation-backups')
  await page.goto('/app/batches'); await shot(page, 'batches-expiry')
  await page.goto('/app/reorder'); await shot(page, 'reorder-alerts')
  await page.goto('/app'); await page.waitForLoadState('networkidle'); await page.waitForTimeout(1200); await shot(page, 'organisation-dashboard')
  // Profile: edit details and upload a photo (preview before saving), verify it persists and appears in the header
  await page.goto('/app/profile'); await page.waitForLoadState('networkidle')
  await page.fill('#p-mobile', '+91 98200 12345')
  await page.locator('input[aria-label="Choose profile photo"]').setInputFiles(logoPath)
  await expect(page.locator('text=New photo selected')).toBeVisible()
  await shot(page, 'profile-edit-photo-preview')
  await page.click('button:has-text("Save changes")')
  await expect(page.locator('.Toastify__toast', { hasText: 'Profile saved' })).toBeVisible()
  await page.reload(); await page.waitForLoadState('networkidle')
  await expect(page.locator('#p-mobile')).toHaveValue('+91 98200 12345')
  await expect(page.locator('.user-chip .avatar img')).toBeVisible()
  await shot(page, 'profile')
  await page.goto('/app/profile?tab=security'); await page.waitForLoadState('networkidle'); await page.fill('#pw-newPassword', 'Weak'); await shot(page, 'profile-security')
  await page.goto('/app/profile?tab=preferences'); await page.waitForLoadState('networkidle')
  await page.click('button.theme-card:has-text("Dark")'); await page.waitForTimeout(800)
  expect(await page.evaluate(() => document.documentElement.getAttribute('data-bs-theme'))).toBe('dark')
  await shot(page, 'preferences-dark-mode')
  await page.goto('/app'); await page.waitForTimeout(1200); await shot(page, 'dashboard-dark')
  await page.goto('/app/products'); await page.waitForLoadState('networkidle'); await shot(page, 'products-dark')
  await page.reload(); await page.waitForLoadState('networkidle')
  expect(await page.evaluate(() => document.documentElement.getAttribute('data-bs-theme'))).toBe('dark') // persists after refresh
  await page.click('button[aria-label="Light theme"]'); await page.waitForTimeout(600)
  expect(await page.evaluate(() => document.documentElement.getAttribute('data-bs-theme'))).toBe('light')

  // ---------- Step 23: tenant isolation ----------
  const globexLogin = await request.post('/api/v1/auth/login', { data: { usernameOrEmail: 'globex.admin', password: 'Globex@12345' } })
  const globexToken = (await globexLogin.json()).data.accessToken
  const leak = await request.get(`/api/v1/masters/products/${laptop.id}`, { headers: { Authorization: `Bearer ${globexToken}` } })
  expect(leak.status()).toBe(404)
  const globexProducts = await (await request.get('/api/v1/masters/products', { headers: { Authorization: `Bearer ${globexToken}` } })).json()
  expect(globexProducts.data.total).toBe(0)

  // Mobile layout
  const mobile = await browser.newContext({ viewport: { width: 390, height: 844 }, deviceScaleFactor: 2, isMobile: true, hasTouch: true })
  const mp = await mobile.newPage()
  await mp.goto('/login'); await mp.fill('#login-user', ADMIN.user); await mp.fill('#login-pass', ADMIN.pass); await mp.click('form button.btn-primary'); await mp.waitForURL(/\/app/)
  await mp.waitForTimeout(1500); await mp.screenshot({ path: path.join(SHOTS, `${String(++n).padStart(2, '0')}-mobile-dashboard.jpg`), type: 'jpeg', quality: 78 })
  await mp.goto('/app/products'); await mp.waitForTimeout(1200); await mp.screenshot({ path: path.join(SHOTS, `${String(++n).padStart(2, '0')}-mobile-products.jpg`), type: 'jpeg', quality: 78 })
  await mp.click('button[aria-label="Open menu"]'); await mp.waitForTimeout(500); await mp.screenshot({ path: path.join(SHOTS, `${String(++n).padStart(2, '0')}-mobile-menu.jpg`), type: 'jpeg', quality: 78 })
  expect(await mp.evaluate(() => document.documentElement.scrollWidth <= window.innerWidth + 1)).toBeTruthy()
  await mobile.close()
  await logout(page)

  // ---------- Step 22: subscription expiry & renewal ----------
  await login(page, ROOT.user, ROOT.pass)
  const rootApi2 = await apiFor(page, request)
  const biz = (await rootApi2.get('/root/plans')).find((p: any) => p.code === 'BIZ-YEARLY')
  await rootApi2.post(`/root/organisations/${orgId}/subscription`, { planId: biz.id, startDate: new Date(Date.now() - 400 * 864e5).toISOString(), endDate: new Date(Date.now() - 30 * 864e5).toISOString(), notes: 'Expired for acceptance test' })
  const key = await rootApi2.post('/root/licences', { organisationId: orgId, planId: biz.id, seats: { FINANCE: 2, HRMS: 2 } })
  await logout(page)
  await login(page, ADMIN.user, ADMIN.pass)
  await expect(page.locator('.app-banner.danger', { hasText: 'Subscription Expired' })).toBeVisible()
  await shot(page, 'subscription-expired-banner')
  const blocked = await (await apiFor(page, request)).post('/masters/brands', { name: 'Blocked' }).catch((e: Error) => e.message)
  expect(String(blocked)).toContain('402')
  await page.goto('/app/subscription')
  await page.fill('textarea', key.token)
  await shot(page, 'subscription-activation')
  await page.click('button:has-text("Activate licence")')
  await expect(page.locator('.Toastify__toast', { hasText: 'activated' })).toBeVisible()
  await page.reload(); await page.waitForLoadState('networkidle')
  await shot(page, 'subscription-renewed')
  await page.goto('/app/licence-seats'); await page.waitForLoadState('networkidle'); await page.waitForTimeout(600); await shot(page, 'licence-seats')

  // Swagger
  await page.goto('/swagger/index.html'); await page.waitForTimeout(1500); await shot(page, 'swagger')

  expect(consoleErrors).toEqual([])
  if (!existsSync(SHOTS)) throw new Error('screenshots missing')
})
