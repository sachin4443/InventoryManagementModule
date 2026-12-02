import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react'
import * as L from 'lucide-react'
import { humanize } from '../utils/format'

const ICONS: Record<string, L.LucideIcon> = {
  LayoutDashboard: L.LayoutDashboard, Building2: L.Building2, BadgeIndianRupee: L.BadgeIndianRupee, KeyRound: L.KeyRound, Wallet: L.Wallet,
  LayoutTemplate: L.LayoutTemplate, Boxes: L.Boxes, Briefcase: L.Briefcase, ShieldCheck: L.ShieldCheck, ScrollText: L.ScrollText,
  DatabaseBackup: L.DatabaseBackup, Settings: L.Settings, Package: L.Package, FolderTree: L.FolderTree, Tag: L.Tag, Ruler: L.Ruler,
  Warehouse: L.Warehouse, Layers: L.Layers, BookOpen: L.BookOpen, PackagePlus: L.PackagePlus, ArrowDownToLine: L.ArrowDownToLine,
  ArrowUpFromLine: L.ArrowUpFromLine, SlidersHorizontal: L.SlidersHorizontal, ArrowLeftRight: L.ArrowLeftRight, Lock: L.Lock,
  ClipboardCheck: L.ClipboardCheck, ScanBarcode: L.ScanBarcode, QrCode: L.QrCode, BellRing: L.BellRing, Truck: L.Truck,
  ClipboardList: L.ClipboardList, FileSpreadsheet: L.FileSpreadsheet, ShoppingCart: L.ShoppingCart, PackageCheck: L.PackageCheck,
  Receipt: L.Receipt, Undo2: L.Undo2, Banknote: L.Banknote, Users: L.Users, MonitorSmartphone: L.MonitorSmartphone, FileText: L.FileText,
  ShoppingBag: L.ShoppingBag, Globe: L.Globe, ReceiptText: L.ReceiptText, Undo: L.Undo, HandCoins: L.HandCoins, Shapes: L.Shapes,
  Laptop: L.Laptop, UserCheck: L.UserCheck, Wrench: L.Wrench, TrendingDown: L.TrendingDown, Trash2: L.Trash2, Disc: L.Disc,
  Network: L.Network, Factory: L.Factory, Printer: L.Printer, BadgeCheck: L.BadgeCheck, ListTodo: L.ListTodo, Stamp: L.Stamp,
  GitBranch: L.GitBranch, PiggyBank: L.PiggyBank, BarChart3: L.BarChart3, Blocks: L.Blocks, Link: L.Link, IdCard: L.IdCard,
  Award: L.Award, GitFork: L.GitFork, Palette: L.Palette, Mail: L.Mail,
  Workflow: L.Workflow, UserPlus: L.UserPlus, Target: L.Target, PhoneCall: L.PhoneCall, FileCheck: L.FileCheck, Settings2: L.Settings2,
  Handshake: L.Handshake, Cog: L.Cog, Calculator: L.Calculator, ListTree: L.ListTree, NotebookPen: L.NotebookPen, Scale: L.Scale,
  Landmark: L.Landmark, CalendarDays: L.CalendarDays, CalendarCheck: L.CalendarCheck, Plane: L.Plane, IndianRupee: L.IndianRupee, UserRound: L.UserRound,
}

export function Icon({ name, size = 18, className }: { name: string; size?: number; className?: string }) {
  const C = ICONS[name] ?? L.Circle
  return <C size={size} className={className} />
}

export function PageHeader({ title, subtitle, actions, breadcrumbs }: { title: string; subtitle?: ReactNode; actions?: ReactNode; breadcrumbs?: { label: string; to?: string }[] }) {
  return (
    <div className="page-header">
      <div className="min-w-0">
        {breadcrumbs && (
          <nav aria-label="breadcrumb">
            <ol className="breadcrumb small mb-1">
              {breadcrumbs.map((b, i) => (
                <li key={i} className={`breadcrumb-item ${i === breadcrumbs.length - 1 ? 'active' : ''}`}>{b.to ? <a href={b.to}>{b.label}</a> : b.label}</li>
              ))}
            </ol>
          </nav>
        )}
        <h1>{title}</h1>
        {subtitle && <div className="text-secondary small mt-1">{subtitle}</div>}
      </div>
      {actions && <div className="d-flex flex-wrap gap-2">{actions}</div>}
    </div>
  )
}

export function StatCard({ label, value, icon, hint, tone }: { label: string; value: ReactNode; icon: string; hint?: ReactNode; tone?: string }) {
  return (
    <div className="card stat-card h-100">
      <div className="card-body d-flex gap-3 align-items-center">
        <div className="icon" style={tone ? { background: `${tone}22`, color: tone } : undefined}><Icon name={icon} size={22} /></div>
        <div className="min-w-0">
          <div className="text-secondary small text-truncate">{label}</div>
          <div className="value">{value}</div>
          {hint && <div className="small text-secondary">{hint}</div>}
        </div>
      </div>
    </div>
  )
}

const STATUS_COLORS: Record<string, string> = {
  Draft: 'secondary', PendingApproval: 'warning', Pending: 'warning', Approved: 'info', Rejected: 'danger', Posted: 'success', Completed: 'success',
  PartiallyProcessed: 'primary', Cancelled: 'dark', Active: 'success', Inactive: 'secondary', Suspended: 'danger', Expired: 'danger', Grace: 'warning',
  Trial: 'info', Generated: 'info', Activated: 'success', Revoked: 'danger', Superseded: 'secondary', Available: 'success', Assigned: 'primary',
  InRepair: 'warning', Disposed: 'dark', Lost: 'danger', Open: 'primary', InProgress: 'info', OnHold: 'warning', Released: 'info', Planned: 'secondary',
  Scheduled: 'secondary', Queued: 'secondary', Running: 'info', Failed: 'danger', InStock: 'success', Sold: 'secondary', Issued: 'info',
  Low: 'secondary', Medium: 'info', High: 'warning', Critical: 'danger', Passed: 'success', Consumed: 'secondary', Shipped: 'info', Delivered: 'success', Packed: 'primary',
}

export function StatusBadge({ status }: { status?: string | null }) {
  if (!status) return null
  return <span className={`badge text-bg-${STATUS_COLORS[status] ?? 'secondary'}`}>{humanize(status)}</span>
}

export function Spinner({ label = 'Loading…' }: { label?: string }) {
  return <div className="d-flex align-items-center gap-2 text-secondary p-3"><div className="spinner-border spinner-border-sm" role="status" />{label}</div>
}

export function Skeleton({ rows = 5 }: { rows?: number }) {
  return <div className="p-3 d-grid gap-3">{Array.from({ length: rows }).map((_, i) => <div key={i} className="skeleton" style={{ width: `${90 - (i % 3) * 15}%` }} />)}</div>
}

export function EmptyState({ title = 'Nothing here yet', message, action }: { title?: string; message?: ReactNode; action?: ReactNode }) {
  return (
    <div className="empty-state">
      <L.Inbox size={40} className="mb-2 opacity-50" />
      <div className="fw-semibold">{title}</div>
      {message && <div className="small mt-1">{message}</div>}
      {action && <div className="mt-3">{action}</div>}
    </div>
  )
}

export function ErrorState({ message, onRetry }: { message: string; onRetry?: () => void }) {
  return (
    <div className="alert alert-danger d-flex align-items-center justify-content-between gap-2 m-0">
      <span><L.CircleAlert size={16} className="me-2" />{message}</span>
      {onRetry && <button className="btn btn-sm btn-outline-danger" onClick={onRetry}>Retry</button>}
    </div>
  )
}

export function Modal({ show, title, onClose, children, footer, size }: { show: boolean; title: ReactNode; onClose: () => void; children: ReactNode; footer?: ReactNode; size?: 'sm' | 'lg' | 'xl' }) {
  useEffect(() => {
    if (!show) return
    const onKey = (e: KeyboardEvent) => e.key === 'Escape' && onClose()
    document.addEventListener('keydown', onKey)
    document.body.classList.add('modal-open')
    return () => { document.removeEventListener('keydown', onKey); document.body.classList.remove('modal-open') }
  }, [show, onClose])
  if (!show) return null
  return (
    <>
      <div className="modal fade show d-block" tabIndex={-1} role="dialog" aria-modal="true" onMouseDown={(e) => e.target === e.currentTarget && onClose()}>
        <div className={`modal-dialog modal-dialog-scrollable modal-fullscreen-sm-down ${size ? `modal-${size}` : ''}`}>
          <div className="modal-content">
            <div className="modal-header">
              <h5 className="modal-title">{title}</h5>
              <button type="button" className="btn-close" aria-label="Close" onClick={onClose} />
            </div>
            <div className="modal-body">{children}</div>
            {footer && <div className="modal-footer">{footer}</div>}
          </div>
        </div>
      </div>
      <div className="modal-backdrop fade show" />
    </>
  )
}

interface ConfirmOptions { title?: string; message: ReactNode; confirmText?: string; variant?: string; input?: { label: string; required?: boolean; placeholder?: string } }
type ConfirmFn = (o: ConfirmOptions) => Promise<{ ok: boolean; value?: string }>
const ConfirmContext = createContext<ConfirmFn>(async () => ({ ok: false }))

export function ConfirmProvider({ children }: { children: ReactNode }) {
  const [state, setState] = useState<(ConfirmOptions & { resolve: (r: { ok: boolean; value?: string }) => void }) | null>(null)
  const [value, setValue] = useState('')
  const confirm = useCallback<ConfirmFn>((o) => new Promise((resolve) => { setValue(''); setState({ ...o, resolve }) }), [])
  const close = (ok: boolean) => { state?.resolve({ ok, value }); setState(null) }
  return (
    <ConfirmContext.Provider value={confirm}>
      {children}
      <Modal show={!!state} title={state?.title ?? 'Please confirm'} onClose={() => close(false)} size="sm"
        footer={<>
          <button className="btn btn-light" onClick={() => close(false)}>Cancel</button>
          <button className={`btn btn-${state?.variant ?? 'primary'}`} disabled={!!state?.input?.required && !value.trim()} onClick={() => close(true)}>{state?.confirmText ?? 'Confirm'}</button>
        </>}>
        <div>{state?.message}</div>
        {state?.input && (
          <div className="mt-3">
            <label className="form-label">{state.input.label}</label>
            <textarea className="form-control" rows={2} value={value} placeholder={state.input.placeholder} onChange={(e) => setValue(e.target.value)} autoFocus />
          </div>
        )}
      </Modal>
    </ConfirmContext.Provider>
  )
}
export const useConfirm = () => useContext(ConfirmContext)

export function Tabs({ tabs, active, onChange }: { tabs: { key: string; label: ReactNode }[]; active: string; onChange: (k: string) => void }) {
  return (
    <ul className="nav nav-tabs mb-3 flex-nowrap overflow-auto" style={{ whiteSpace: 'nowrap' }}>
      {tabs.map((t) => (
        <li className="nav-item" key={t.key}>
          <button type="button" className={`nav-link ${active === t.key ? 'active' : ''}`} onClick={() => onChange(t.key)}>{t.label}</button>
        </li>
      ))}
    </ul>
  )
}

/** Debounced value hook for search boxes. */
export function useDebounced<T>(value: T, ms = 350) {
  const [v, setV] = useState(value)
  useEffect(() => { const t = setTimeout(() => setV(value), ms); return () => clearTimeout(t) }, [value, ms])
  return v
}

export function useInterval(fn: () => void, ms: number) {
  const ref = useRef(fn)
  ref.current = fn
  useEffect(() => { const t = setInterval(() => ref.current(), ms); return () => clearInterval(t) }, [ms])
}

export function KeyValue({ items }: { items: [string, ReactNode][] }) {
  return (
    <dl className="row mb-0 small">
      {items.map(([k, v]) => (
        <div className="col-sm-6 col-lg-4 mb-2" key={k}>
          <dt className="text-secondary fw-normal">{k}</dt>
          <dd className="mb-0 fw-medium text-break">{v ?? '—'}</dd>
        </div>
      ))}
    </dl>
  )
}
