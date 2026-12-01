import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Area, AreaChart, Bar, BarChart, CartesianGrid, Legend, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { ErrorState, Modal, PageHeader, Skeleton, StatCard } from '../../components/ui'
import { fmtDate, fmtMoney, fmtNumber, humanize } from '../../utils/format'

const WIDGETS: { key: string; label: string; icon: string; module?: string; money?: boolean; link?: string }[] = [
  { key: 'totalProducts', label: 'Total Products', icon: 'Package', module: 'products', link: '/app/products' },
  { key: 'totalCategories', label: 'Total Categories', icon: 'FolderTree', module: 'categories', link: '/app/categories' },
  { key: 'totalStockQuantity', label: 'Total Stock Quantity', icon: 'Layers', module: 'stock-balances', link: '/app/stock' },
  { key: 'totalStockValue', label: 'Total Stock Value', icon: 'BadgeIndianRupee', module: 'stock-balances', money: true, link: '/app/stock' },
  { key: 'lowStockItems', label: 'Low Stock Items', icon: 'BellRing', module: 'reorder', link: '/app/reorder' },
  { key: 'outOfStockItems', label: 'Out of Stock Items', icon: 'PackagePlus', module: 'reorder', link: '/app/reorder' },
  { key: 'totalWarehouses', label: 'Total Warehouses', icon: 'Warehouse', module: 'warehouses', link: '/app/warehouses' },
  { key: 'totalSuppliers', label: 'Total Suppliers', icon: 'Truck', module: 'suppliers', link: '/app/suppliers' },
  { key: 'totalCustomers', label: 'Total Customers', icon: 'Users', module: 'customers', link: '/app/customers' },
  { key: 'pendingPurchaseOrders', label: 'Pending Purchase Orders', icon: 'ShoppingCart', module: 'purchase-orders', link: '/app/documents/purchase-orders' },
  { key: 'pendingGrns', label: 'Pending GRNs', icon: 'PackageCheck', module: 'goods-receipts', link: '/app/documents/goods-receipts' },
  { key: 'stockInwardToday', label: 'Stock Inward Today', icon: 'ArrowDownToLine', module: 'stock-ledger', link: '/app/stock-ledger' },
  { key: 'stockOutwardToday', label: 'Stock Outward Today', icon: 'ArrowUpFromLine', module: 'stock-ledger', link: '/app/stock-ledger' },
  { key: 'totalAssets', label: 'Total Assets', icon: 'Laptop', module: 'assets', link: '/app/assets' },
  { key: 'assignedAssets', label: 'Assigned Assets', icon: 'UserCheck', module: 'assets', link: '/app/asset-assignments' },
  { key: 'pendingApprovals', label: 'Pending Approvals', icon: 'Stamp', module: 'approvals', link: '/app/approvals' },
  { key: 'openTasks', label: 'Open Tasks', icon: 'ListTodo', module: 'tasks', link: '/app/tasks' },
]

export default function OrgDashboard() {
  const { can, preferences, savePreferences, branding } = useAuth()
  const [d, setD] = useState<any>(null)
  const [err, setErr] = useState<string | null>(null)
  const [customise, setCustomise] = useState(false)
  const load = () => api.get('/dashboard').then(setD).catch((e) => setErr(e.message))
  useEffect(() => { load() }, [])
  const hidden: string[] = (() => { try { return JSON.parse(preferences?.dashboardWidgetsJson ?? '[]') } catch { return [] } })()
  if (err) return <ErrorState message={err} onRetry={load} />
  if (!d) return <Skeleton rows={10} />
  const visible = WIDGETS.filter((w) => (!w.module || can(w.module)) && !hidden.includes(w.key))
  const show = (k: string) => !hidden.includes(k)
  return (
    <>
      <PageHeader title={`Welcome to ${branding?.name ?? 'your dashboard'}`} subtitle={`Live inventory overview · ${fmtDate(new Date())}`} actions={<button className="btn btn-outline-secondary btn-sm" onClick={() => setCustomise(true)}>Customise widgets</button>} />
      <div className="row g-3 mb-3">
        {visible.map((w) => (
          <div className="col-6 col-md-4 col-xl-3" key={w.key}>
            <Link to={w.link ?? '#'} className="text-decoration-none text-reset"><StatCard label={w.label} icon={w.icon} value={w.money ? fmtMoney(d.widgets[w.key]) : fmtNumber(d.widgets[w.key])} /></Link>
          </div>
        ))}
      </div>
      <div className="row g-3">
        {show('chart-movement') && can('stock-ledger') && <div className="col-xl-8"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Stock movement (30 days)</div><div className="card-body" style={{ height: 280 }}>
          <ResponsiveContainer><AreaChart data={d.stockMovement}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="date" fontSize={11} /><YAxis fontSize={11} /><Tooltip /><Legend /><Area type="monotone" dataKey="in" name="Inward" stroke="#16a34a" fill="#16a34a33" /><Area type="monotone" dataKey="out" name="Outward" stroke="#dc2626" fill="#dc262633" /></AreaChart></ResponsiveContainer>
        </div></div></div>}
        {show('chart-value') && can('stock-balances') && <div className="col-xl-4"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Monthly inventory value</div><div className="card-body" style={{ height: 280 }}>
          <ResponsiveContainer><LineChart data={d.monthlyInventoryValue}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="month" fontSize={10} /><YAxis fontSize={10} /><Tooltip formatter={(v: any) => fmtMoney(v)} /><Line dataKey="value" stroke="var(--app-primary)" strokeWidth={2} /></LineChart></ResponsiveContainer>
        </div></div></div>}
        {show('chart-purchase') && (can('goods-receipts') || can('sales-invoices')) && <div className="col-xl-6"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Purchases vs sales (6 months)</div><div className="card-body" style={{ height: 260 }}>
          <ResponsiveContainer><BarChart data={d.purchaseChart}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="month" fontSize={11} /><YAxis fontSize={11} /><Tooltip formatter={(v: any) => fmtMoney(v)} /><Legend /><Bar dataKey="purchase" name="Purchases (GRN)" fill="var(--app-primary)" /><Bar dataKey="sales" name="Sales" fill="#16a34a" /></BarChart></ResponsiveContainer>
        </div></div></div>}
        {show('top') && <div className="col-xl-6"><ListCard title="Top moving products (30 days)" rows={d.topMovingProducts.map((t: any) => [t.product, fmtNumber(t.quantity)])} empty="No outward movement yet." /></div>}
        {show('low') && <div className="col-md-6 col-xl-4"><ListCard title="Low stock" rows={d.lowStock.map((t: any) => [t.name, `${fmtNumber(t.quantity)} / reorder ${fmtNumber(t.reorderLevel)}`])} empty="No low stock items." link="/app/reorder" /></div>}
        {show('dead') && <div className="col-md-6 col-xl-4"><ListCard title="Dead stock (90+ days idle)" rows={d.deadStock.map((t: any) => [`${t.product} · ${t.warehouse}`, fmtMoney(t.value)])} empty="No dead stock." /></div>}
        {show('expiring') && <div className="col-md-6 col-xl-4"><ListCard title="Expiring products (30 days)" rows={d.expiringProducts.map((t: any) => [`${t.product} (${t.batchNo})`, fmtDate(t.expiryDate)])} empty="Nothing expiring soon." link="/app/batches" /></div>}
        {show('recent') && <div className="col-12"><div className="card"><div className="card-header bg-transparent fw-semibold">Recent transactions</div>
          <div className="table-responsive"><table className="table table-sm mb-0 table-cards"><thead><tr><th>Date</th><th>Type</th><th>Reference</th><th>Product</th><th>Warehouse</th><th className="text-end">Qty</th></tr></thead><tbody>
            {d.recentTransactions.length === 0 && <tr><td colSpan={6} className="text-secondary small p-3">No stock transactions yet.</td></tr>}
            {d.recentTransactions.map((t: any, i: number) => <tr key={i}><td data-label="Date">{fmtDate(t.transactionDate)}</td><td data-label="Type">{humanize(t.type)}</td><td data-label="Ref">{t.referenceNumber}</td><td data-label="Product">{t.product}</td><td data-label="Warehouse">{t.warehouse}</td><td data-label="Qty" className={`text-end ${t.quantity < 0 ? 'text-danger' : 'text-success'}`}>{fmtNumber(t.quantity)}</td></tr>)}
          </tbody></table></div></div></div>}
      </div>
      <Modal show={customise} title="Dashboard widgets" onClose={() => setCustomise(false)}>
        <p className="small text-secondary">Choose which widgets you see. Saved to your profile.</p>
        {[...WIDGETS.filter((w) => !w.module || can(w.module)).map((w) => [w.key, w.label]), ['chart-movement', 'Stock movement chart'], ['chart-value', 'Monthly inventory value'], ['chart-purchase', 'Purchase chart'], ['top', 'Top moving products'], ['low', 'Low stock list'], ['dead', 'Dead stock'], ['expiring', 'Expiring products'], ['recent', 'Recent transactions']].map(([k, l]) => (
          <div className="form-check" key={k}><input id={`w-${k}`} type="checkbox" className="form-check-input" checked={!hidden.includes(k)} onChange={(e) => savePreferences({ dashboardWidgetsJson: JSON.stringify(e.target.checked ? hidden.filter((h) => h !== k) : [...hidden, k]) })} /><label htmlFor={`w-${k}`} className="form-check-label">{l}</label></div>
        ))}
      </Modal>
    </>
  )
}

function ListCard({ title, rows, empty, link }: { title: string; rows: [string, string][]; empty: string; link?: string }) {
  return (
    <div className="card h-100">
      <div className="card-header bg-transparent fw-semibold d-flex justify-content-between">{title}{link && <Link to={link} className="small">View all</Link>}</div>
      <ul className="list-group list-group-flush">
        {rows.length === 0 && <li className="list-group-item small text-secondary">{empty}</li>}
        {rows.map(([a, b], i) => <li key={i} className="list-group-item d-flex justify-content-between small"><span className="text-truncate me-2">{a}</span><span className="fw-semibold text-nowrap">{b}</span></li>)}
      </ul>
    </div>
  )
}
