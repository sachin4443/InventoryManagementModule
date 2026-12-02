import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Area, AreaChart, Bar, BarChart, CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { EmptyState, ErrorState, Icon, Modal, StatCard } from '../../components/ui'
import { ChartCard, axisProps, gridProps, tooltipProps } from '../../components/charts'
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

const TONE: Record<string, string> = { lowStockItems: 'warning', outOfStockItems: 'danger', pendingApprovals: 'info', openTasks: 'info' }

function greeting() { const h = new Date().getHours(); return h < 12 ? 'Good morning' : h < 17 ? 'Good afternoon' : 'Good evening' }

export default function OrgDashboard() {
  const { can, preferences, savePreferences, branding, user } = useAuth()
  const [d, setD] = useState<any>(null)
  const [err, setErr] = useState<string | null>(null)
  const [customise, setCustomise] = useState(false)
  const load = () => api.get('/dashboard').then(setD).catch((e) => setErr(e.message))
  useEffect(() => { load() }, [])
  const hidden: string[] = (() => { try { return JSON.parse(preferences?.dashboardWidgetsJson ?? '[]') } catch { return [] } })()
  if (err) return <ErrorState message={err} onRetry={load} />
  if (!d) return <DashboardSkeleton />
  const visible = WIDGETS.filter((w) => (!w.module || can(w.module)) && !hidden.includes(w.key))
  const show = (k: string) => !hidden.includes(k)
  const maxTop = Math.max(1, ...d.topMovingProducts.map((t: any) => t.quantity))
  return (
    <>
      <div className="welcome">
        <div>
          <h1>{greeting()}, {user?.fullName?.split(' ')[0] ?? 'there'}</h1>
          <p>{branding?.name ?? 'Your workspace'} · {new Date().toLocaleDateString(undefined, { weekday: 'long', day: 'numeric', month: 'long', year: 'numeric' })}</p>
        </div>
        <div className="page-actions">
          {can('reports') && <Link to="/app/reports" className="btn btn-outline-secondary btn-sm"><Icon name="BarChart3" size={14} /> Reports</Link>}
          <button className="btn btn-outline-secondary btn-sm" onClick={() => setCustomise(true)}><Icon name="SlidersHorizontal" size={14} /> Customise</button>
        </div>
      </div>
      <div className="row g-3 mb-3">
        {visible.map((w) => (
          <div className="col-6 col-md-4 col-xl-3 col-xxl-2" key={w.key}>
            <Link to={w.link ?? '#'} className="text-decoration-none text-reset d-block h-100"><StatCard label={w.label} icon={w.icon} tone={TONE[w.key] && d.widgets[w.key] > 0 ? TONE[w.key] : undefined} value={w.money ? fmtMoney(d.widgets[w.key]) : fmtNumber(d.widgets[w.key])} /></Link>
          </div>
        ))}
      </div>
      <div className="row g-3">
        {show('chart-movement') && can('stock-ledger') && <div className="col-xl-8"><ChartCard title="Stock movement" subtitle="Units in and out over the last 30 days" legend={[['Inward', 'var(--chart-2)'], ['Outward', 'var(--chart-4)']]} height={290}>
          <ResponsiveContainer><AreaChart data={d.stockMovement} margin={{ left: -18, right: 6, top: 6 }}>
            <defs>
              <linearGradient id="gIn" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="var(--chart-2)" stopOpacity={0.25} /><stop offset="100%" stopColor="var(--chart-2)" stopOpacity={0} /></linearGradient>
              <linearGradient id="gOut" x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor="var(--chart-4)" stopOpacity={0.2} /><stop offset="100%" stopColor="var(--chart-4)" stopOpacity={0} /></linearGradient>
            </defs>
            <CartesianGrid {...gridProps} /><XAxis dataKey="date" {...axisProps} interval="preserveStartEnd" minTickGap={24} /><YAxis {...axisProps} /><Tooltip {...tooltipProps} />
            <Area type="monotone" dataKey="in" name="Inward" stroke="var(--chart-2)" strokeWidth={2} fill="url(#gIn)" />
            <Area type="monotone" dataKey="out" name="Outward" stroke="var(--chart-4)" strokeWidth={2} fill="url(#gOut)" />
          </AreaChart></ResponsiveContainer>
        </ChartCard></div>}
        {show('chart-value') && can('stock-balances') && <div className="col-xl-4"><ChartCard title="Inventory value" subtitle="Month-end value from the stock ledger" height={290}>
          <ResponsiveContainer><LineChart data={d.monthlyInventoryValue} margin={{ left: -6, right: 8, top: 6 }}><CartesianGrid {...gridProps} /><XAxis dataKey="month" {...axisProps} tickFormatter={(v: string) => v.split(' ')[0]} /><YAxis {...axisProps} tickFormatter={compact} /><Tooltip {...tooltipProps} formatter={(v: any) => fmtMoney(v)} />
            <Line dataKey="value" name="Value" stroke="var(--chart-1)" strokeWidth={2.2} dot={{ r: 3, fill: 'var(--surface)', strokeWidth: 2 }} activeDot={{ r: 5 }} /></LineChart></ResponsiveContainer>
        </ChartCard></div>}
        {show('chart-purchase') && (can('goods-receipts') || can('sales-invoices')) && <div className="col-xl-7"><ChartCard title="Purchases vs sales" subtitle="Last 6 months" legend={[['Purchases', 'var(--chart-1)'], ['Sales', 'var(--chart-2)']]}>
          <ResponsiveContainer><BarChart data={d.purchaseChart} margin={{ left: -6, right: 6, top: 6 }} barGap={4}><CartesianGrid {...gridProps} /><XAxis dataKey="month" {...axisProps} /><YAxis {...axisProps} tickFormatter={compact} /><Tooltip {...tooltipProps} formatter={(v: any) => fmtMoney(v)} />
            <Bar dataKey="purchase" name="Purchases (GRN)" fill="var(--chart-1)" radius={[4, 4, 0, 0]} maxBarSize={26} /><Bar dataKey="sales" name="Sales" fill="var(--chart-2)" radius={[4, 4, 0, 0]} maxBarSize={26} /></BarChart></ResponsiveContainer>
        </ChartCard></div>}
        {show('top') && <div className="col-xl-5"><div className="card h-100"><div className="card-header">Top moving products <span className="small text-secondary fw-normal ms-auto">30 days</span></div>
          <div className="card-body d-grid gap-3 align-content-start">
            {d.topMovingProducts.length === 0 && <EmptyState title="No movement yet" message="Outward stock movements will appear here." />}
            {d.topMovingProducts.map((t: any) => <div key={t.product}><div className="d-flex justify-content-between small mb-1"><span className="text-truncate me-2 fw-medium">{t.product}</span><span className="text-secondary">{fmtNumber(t.quantity)}</span></div>
              <div className="progress" style={{ height: 6 }}><div className="progress-bar" style={{ width: `${(t.quantity / maxTop) * 100}%` }} /></div></div>)}
          </div></div></div>}
        {show('low') && <div className="col-md-6 col-xl-4"><ListCard title="Low stock" icon="BellRing" rows={d.lowStock.map((t: any) => [t.name, `${fmtNumber(t.quantity)} / ${fmtNumber(t.reorderLevel)}`])} empty="No low stock items." link="/app/reorder" /></div>}
        {show('dead') && <div className="col-md-6 col-xl-4"><ListCard title="Dead stock" icon="TrendingDown" rows={d.deadStock.map((t: any) => [`${t.product} · ${t.warehouse}`, fmtMoney(t.value)])} empty="No idle stock for 90+ days." /></div>}
        {show('expiring') && <div className="col-md-6 col-xl-4"><ListCard title="Expiring in 30 days" icon="Disc" rows={d.expiringProducts.map((t: any) => [`${t.product} (${t.batchNo})`, fmtDate(t.expiryDate)])} empty="Nothing expiring soon." link="/app/batches" /></div>}
        {show('recent') && <div className="col-12"><div className="card"><div className="card-header">Recent activity {can('stock-ledger') && <Link to="/app/stock-ledger" className="small fw-normal ms-auto">View ledger</Link>}</div>
          {d.recentTransactions.length === 0 ? <EmptyState title="No activity yet" message="Stock transactions will appear here as you post documents." /> :
            <div className="table-responsive"><table className="table mb-0 table-cards"><thead><tr><th>Date</th><th>Type</th><th>Reference</th><th>Product</th><th>Warehouse</th><th className="text-end">Qty</th></tr></thead><tbody>
              {d.recentTransactions.map((t: any, i: number) => <tr key={i}><td data-label="Date" className="text-secondary">{fmtDate(t.transactionDate)}</td><td data-label="Type"><span className={`badge badge-status ${t.quantity < 0 ? 'text-bg-danger' : 'text-bg-success'}`}>{humanize(t.type)}</span></td><td data-label="Ref" className="fw-medium">{t.referenceNumber}</td><td data-label="Product">{t.product}</td><td data-label="Warehouse" className="text-secondary">{t.warehouse}</td><td data-label="Qty" className={`text-end fw-medium ${t.quantity < 0 ? 'text-danger' : 'text-success'}`}>{t.quantity > 0 ? '+' : ''}{fmtNumber(t.quantity)}</td></tr>)}
            </tbody></table></div>}
        </div></div>}
      </div>
      <Modal show={customise} title="Customise dashboard" onClose={() => setCustomise(false)}>
        <p className="small text-secondary">Choose the widgets you want to see. Your choice is saved to your profile.</p>
        <div className="row g-2">
          {[...WIDGETS.filter((w) => !w.module || can(w.module)).map((w) => [w.key, w.label]), ['chart-movement', 'Stock movement chart'], ['chart-value', 'Inventory value chart'], ['chart-purchase', 'Purchases vs sales'], ['top', 'Top moving products'], ['low', 'Low stock list'], ['dead', 'Dead stock'], ['expiring', 'Expiring products'], ['recent', 'Recent activity']].map(([k, l]) => (
            <div className="col-sm-6" key={k}><div className="form-check form-switch"><input id={`w-${k}`} type="checkbox" className="form-check-input" checked={!hidden.includes(k)} onChange={(e) => savePreferences({ dashboardWidgetsJson: JSON.stringify(e.target.checked ? hidden.filter((h) => h !== k) : [...hidden, k]) })} /><label htmlFor={`w-${k}`} className="form-check-label">{l}</label></div></div>
          ))}
        </div>
      </Modal>
    </>
  )
}

const compact = (v: number) => new Intl.NumberFormat(undefined, { notation: 'compact', maximumFractionDigits: 1 }).format(v)

export function DashboardSkeleton() {
  return (
    <>
      <div className="mb-4"><div className="skeleton mb-2" style={{ width: 260, height: 22 }} /><div className="skeleton" style={{ width: 340 }} /></div>
      <div className="row g-3 mb-3">{Array.from({ length: 6 }).map((_, i) => <div className="col-6 col-md-4 col-xl-2" key={i}><div className="card"><div className="card-body"><div className="skeleton mb-3" style={{ width: '60%' }} /><div className="skeleton" style={{ height: 22, width: '45%' }} /></div></div></div>)}</div>
      <div className="row g-3"><div className="col-xl-8"><div className="card"><div className="card-body"><div className="skeleton" style={{ height: 240 }} /></div></div></div><div className="col-xl-4"><div className="card"><div className="card-body"><div className="skeleton" style={{ height: 240 }} /></div></div></div></div>
    </>
  )
}

function ListCard({ title, rows, empty, link, icon }: { title: string; rows: [string, string][]; empty: string; link?: string; icon: string }) {
  return (
    <div className="card h-100">
      <div className="card-header"><Icon name={icon} size={15} className="text-secondary" />{title}{link && <Link to={link} className="small fw-normal ms-auto">View all</Link>}</div>
      {rows.length === 0 ? <EmptyState title="All clear" message={empty} /> :
        <div>{rows.map(([a, b], i) => <div key={i} className="list-row"><span className="text-truncate">{a}</span><span className="fw-medium text-nowrap">{b}</span></div>)}</div>}
    </div>
  )
}
