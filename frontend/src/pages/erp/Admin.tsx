import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from '../../utils/notify'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { applyServerErrors } from '../../components/forms'
import { Icon, PageHeader, Skeleton } from '../../components/ui'

// ---------------- Named-user licence seats ----------------
export function LicenceSeatsPage() {
  const { can, reload } = useAuth()
  const [d, setD] = useState<any>(null)
  const load = () => api.get('/licence-seats').then(setD).catch(applyServerErrors)
  useEffect(() => { load() }, [])
  if (!d) return <Skeleton rows={6} />
  const limited = d.products.filter((p: any) => p.limited)
  const toggle = async (u: any, code: string) => {
    const products = u.products.includes(code) ? u.products.filter((x: string) => x !== code) : [...u.products, code]
    try { await api.put('/licence-seats', { userId: u.id, products }); toast.success('Seat assignment saved'); load(); reload() } catch (e) { applyServerErrors(e) }
  }
  return (
    <>
      <PageHeader title="Licence seats" subtitle="Your licence / plan can limit how many named users may use a product (e.g. 2 Finance seats). Assign seats to users here; users without a seat do not see that product's modules." />
      <div className="row g-3 mb-3">{d.products.map((p: any) => <div key={p.code} className="col-6 col-md-3"><div className="card h-100"><div className="card-body">
        <div className="small text-secondary">{p.name}</div>
        <div className="fs-5 fw-semibold">{p.limited ? `${p.used} / ${p.total} seats` : 'All users'}</div>
        {p.limited && <div className="progress mt-2" style={{ height: 6 }}><div className={`progress-bar ${p.used >= p.total ? 'bg-danger' : ''}`} style={{ width: `${Math.min(100, (p.used / Math.max(1, p.total)) * 100)}%` }} /></div>}
      </div></div></div>)}</div>
      {limited.length === 0 ? <div className="alert alert-info">Your subscription does not restrict any product to named users – every user with the right role can use every enabled module.</div> :
        <div className="card"><div className="table-responsive"><table className="table table-sm mb-0 align-middle">
          <thead><tr><th>User</th>{limited.map((p: any) => <th key={p.code} className="text-center">{p.name}</th>)}</tr></thead>
          <tbody>{d.users.map((u: any) => <tr key={u.id}><td>{u.fullName} <span className="small text-secondary">{u.username}</span>{u.isOrganisationOwner && <span className="badge text-bg-light border ms-1">Owner – always licensed</span>}</td>
            {limited.map((p: any) => <td key={p.code} className="text-center"><input type="checkbox" className="form-check-input" checked={u.products.includes(p.code)} disabled={!can('licence-seats', 'Edit') || (!u.products.includes(p.code) && p.used >= p.total)} onChange={() => toggle(u, p.code)} /></td>)}</tr>)}</tbody>
        </table></div></div>}
    </>
  )
}

// ---------------- Process flows ----------------
interface Step { label: string; to?: string; module?: string; note?: string }
const FLOWS: { title: string; icon: string; product: string; steps: Step[] }[] = [
  { title: 'Procure to pay', icon: 'ShoppingCart', product: 'Purchase + Finance', steps: [
    { label: 'Purchase requisition', to: '/app/documents/purchase-requisitions', module: 'purchase-requisitions' }, { label: 'Supplier quotations & comparison', to: '/app/documents/purchase-quotations', module: 'purchase-quotations' },
    { label: 'Purchase order (approval)', to: '/app/documents/purchase-orders', module: 'purchase-orders' }, { label: 'Goods receipt (GRN) → stock', to: '/app/documents/goods-receipts', module: 'goods-receipts' },
    { label: 'Purchase invoice → input GST + creditor', to: '/app/documents/purchase-invoices', module: 'purchase-invoices' }, { label: 'Supplier payment → bank', to: '/app/supplier-payments', module: 'supplier-payments' },
    { label: 'Bank reconciliation', to: '/app/finance/bank-reconciliation', module: 'bank-reconciliation' }] },
  { title: 'Lead to cash', icon: 'Target', product: 'CRM + Sales + GST + Finance', steps: [
    { label: 'Lead & follow-ups', to: '/app/crm/leads', module: 'crm-leads' }, { label: 'Convert → customer + opportunity', to: '/app/crm/opportunities', module: 'crm-opportunities' },
    { label: 'Sales quotation', to: '/app/documents/sales-quotations', module: 'sales-quotations' }, { label: 'Sales order (stock reserved) → opportunity won', to: '/app/documents/sales-orders', module: 'sales-orders' },
    { label: 'Delivery challan / e-way bill', to: '/app/documents/delivery-challans', module: 'delivery-challans' }, { label: 'Tax invoice (CGST/SGST/IGST) → e-invoice IRN + QR', to: '/app/documents/sales-invoices', module: 'sales-invoices' },
    { label: 'Customer receipt → debtors cleared', to: '/app/customer-payments', module: 'customer-payments' }, { label: 'GSTR-1 / GSTR-3B', to: '/app/reports', module: 'reports' }] },
  { title: 'Plan to produce', icon: 'Factory', product: 'Manufacturing', steps: [
    { label: 'BOM + routing on work centres', to: '/app/bom', module: 'bom' }, { label: 'MRP: net requirements', to: '/app/mrp', module: 'mrp' },
    { label: 'Requisition / PO for shortages', to: '/app/documents/purchase-requisitions', module: 'purchase-requisitions' }, { label: 'Production order: release → issue material (WIP)', to: '/app/production', module: 'production-orders' },
    { label: 'Operations: time booking → labour cost', to: '/app/production', module: 'production-orders' }, { label: 'Finished goods (partial / final) + QC', to: '/app/quality', module: 'quality-inspections' }] },
  { title: 'Third-party work order (job work)', icon: 'Handshake', product: 'Manufacturing + GST', steps: [
    { label: 'Work order to job worker', to: '/app/subcontracting', module: 'subcontract-orders' }, { label: 'Job-work challan: material → job-worker warehouse', to: '/app/subcontracting', module: 'subcontract-orders' },
    { label: 'Receive finished goods (material + job-work cost)', to: '/app/subcontracting', module: 'subcontract-orders' }, { label: 'Return unused material', to: '/app/subcontracting', module: 'subcontract-orders' },
    { label: 'Job-work invoice → expense + input GST', to: '/app/documents/purchase-invoices', module: 'purchase-invoices' }, { label: 'ITC-04 register', to: '/app/reports', module: 'reports' }] },
  { title: 'Hire to pay', icon: 'IndianRupee', product: 'HRMS + Finance', steps: [
    { label: 'Employee + login', to: '/app/employees', module: 'employees' }, { label: 'Holidays & leave types', to: '/app/hr/setup', module: 'hr-setup' },
    { label: 'Check-in / attendance', to: '/app/hr/attendance', module: 'attendance' }, { label: 'Leave apply → approve', to: '/app/hr/leaves', module: 'leave-applications' },
    { label: 'Salary structure → payroll (PF/ESI/PT/TDS)', to: '/app/hr/payroll', module: 'payroll' }, { label: 'Post journal → pay → payslips', to: '/app/hr/payroll', module: 'payroll' }] },
  { title: 'Record to report', icon: 'Scale', product: 'Finance', steps: [
    { label: 'Chart of accounts', to: '/app/finance/accounts', module: 'chart-of-accounts' }, { label: 'Automatic postings + manual vouchers', to: '/app/finance/vouchers', module: 'vouchers' },
    { label: 'Bank reconciliation', to: '/app/finance/bank-reconciliation', module: 'bank-reconciliation' }, { label: 'Period lock', to: '/app/finance/settings', module: 'finance-settings' },
    { label: 'Trial balance · P&L · balance sheet', to: '/app/finance/reports', module: 'finance-reports' }, { label: 'Tally export', to: '/app/tally', module: 'tally' }] },
]

export function ProcessFlowsPage() {
  const { can } = useAuth()
  return (
    <>
      <PageHeader title="Process flows" subtitle="End-to-end business flows of the ERP. Steps you can open are linked; greyed steps are not licensed / permitted for your user." />
      <div className="row g-3">{FLOWS.map((f) => <div key={f.title} className="col-lg-6"><div className="card h-100"><div className="card-header bg-transparent d-flex align-items-center gap-2"><Icon name={f.icon} /> <b>{f.title}</b><span className="ms-auto small text-secondary">{f.product}</span></div>
        <div className="card-body"><ol className="flow-steps list-unstyled mb-0">{f.steps.map((s, i) => {
          const ok = !s.module || can(s.module)
          return <li key={i} className={`d-flex align-items-start gap-2 mb-2 ${ok ? '' : 'opacity-50'}`}><span className="badge rounded-pill text-bg-primary">{i + 1}</span>{ok && s.to ? <Link to={s.to}>{s.label}</Link> : <span>{s.label}</span>}</li>
        })}</ol></div></div></div>)}</div>
    </>
  )
}
