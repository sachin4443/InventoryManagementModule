import { useEffect, useState } from 'react'
import { toast } from '../../utils/notify'
import { FileDown, LogIn, Plus } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { EntitySelect, applyServerErrors } from '../../components/forms'
import { KeyValue, Modal, PageHeader, Skeleton, StatCard, StatusBadge, Tabs, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney, fmtNumber, today } from '../../utils/format'
import { MasterPage } from '../inventory/MasterPage'
import { ERP_MASTERS } from './erpMasters'

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const STATUS_CODE: Record<string, string> = { Present: 'P', Absent: 'A', HalfDay: '½', Leave: 'L', Holiday: 'H', WeekOff: 'W', '': '·' }
const STATUS_CLASS: Record<string, string> = { Present: 'text-success', Absent: 'text-danger fw-bold', HalfDay: 'text-warning', Leave: 'text-info', Holiday: 'text-secondary', WeekOff: 'text-secondary' }

export function HrSetupPage() {
  const [tab, setTab] = useState('holidays')
  return <><Tabs tabs={[{ key: 'holidays', label: 'Holidays' }, { key: 'leave-types', label: 'Leave types' }]} active={tab} onChange={setTab} /><MasterPage key={tab} cfg={ERP_MASTERS[tab]} /></>
}

function LeaveForm({ forEmployee, onDone }: { forEmployee: boolean; onDone: () => void }) {
  const [f, setF] = useState<any>({ fromDate: today(), toDate: today(), halfDay: false })
  const [types, setTypes] = useState<any[]>([])
  useEffect(() => { api.get<any>('/masters/leave-types', { pageSize: 100, isActive: true }).then((r) => setTypes(r.items)).catch(() => {}) }, [])
  return (
    <div className="row g-2">
      {forEmployee && <div className="col-12"><label className="form-label">Employee</label><EntitySelect resource="/employees" labelKey="fullName" value={f.employeeId} onChange={(v) => setF({ ...f, employeeId: v })} /></div>}
      <div className="col-md-4"><label className="form-label">Leave type</label><select className="form-select" value={f.leaveTypeId ?? ''} onChange={(e) => setF({ ...f, leaveTypeId: e.target.value })}><option value="">Select…</option>{types.map((t) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></div>
      <div className="col-md-3"><label className="form-label">From</label><input type="date" className="form-control" value={f.fromDate} onChange={(e) => setF({ ...f, fromDate: e.target.value, toDate: f.halfDay ? e.target.value : f.toDate })} /></div>
      <div className="col-md-3"><label className="form-label">To</label><input type="date" className="form-control" value={f.toDate} disabled={f.halfDay} onChange={(e) => setF({ ...f, toDate: e.target.value })} /></div>
      <div className="col-md-2 d-flex align-items-end"><div className="form-check"><input id="hd" type="checkbox" className="form-check-input" checked={f.halfDay} onChange={(e) => setF({ ...f, halfDay: e.target.checked, toDate: f.fromDate })} /><label htmlFor="hd" className="form-check-label">Half day</label></div></div>
      <div className="col-12"><label className="form-label">Reason</label><input className="form-control" value={f.reason ?? ''} onChange={(e) => setF({ ...f, reason: e.target.value })} /></div>
      <div className="col-12"><button className="btn btn-primary" disabled={!f.leaveTypeId} onClick={async () => {
        try { const r = await api.post<any>('/hr/leaves', { ...f, fromDate: new Date(f.fromDate).toISOString(), toDate: new Date(f.toDate).toISOString() }); toast.success(`Leave ${r.number} applied for ${r.days} day(s)`); onDone() } catch (e) { applyServerErrors(e) }
      }}>Apply</button></div>
    </div>
  )
}

export function LeavesPage() {
  const { can } = useAuth()
  const confirm = useConfirm()
  const [key, setKey] = useState(0)
  const [apply, setApply] = useState(false)
  const decide = async (r: any, approve: boolean) => {
    const c = await confirm({ message: `${approve ? 'Approve' : 'Reject'} ${r.number} (${r.employee?.fullName}, ${fmtNumber(r.days)} day(s))?`, input: { label: 'Comment' }, variant: approve ? 'success' : 'danger' })
    if (c.ok) { try { await api.post(`/hr/leaves/${r.id}/decide`, { approve, comment: c.value }); toast.success(approve ? 'Approved – attendance marked' : 'Rejected'); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }
  }
  return (
    <>
      <PageHeader title="Leave management" subtitle="Employees apply from self-service (or HR applies on their behalf) → approve / reject → attendance is marked automatically; balances are checked against the annual quota"
        actions={can('leave-applications', 'Add') && <button className="btn btn-primary" onClick={() => setApply(true)}><Plus size={16} /> Apply for employee</button>} />
      <DataTable endpoint="/hr/leaves" refreshKey={key} columns={[
        { key: 'number', label: 'No.' }, { key: 'employee', label: 'Employee', render: (r) => r.employee?.fullName }, { key: 'leaveType', label: 'Type', render: (r) => r.leaveType?.name },
        { key: 'fromDate', label: 'From', render: (r) => fmtDate(r.fromDate) }, { key: 'toDate', label: 'To', render: (r) => fmtDate(r.toDate) }, { key: 'days', label: 'Days', render: (r) => fmtNumber(r.days) },
        { key: 'reason', label: 'Reason', hideOnMobile: true }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
      ]} actions={(r) => r.status === 'Pending' ? <>
        {can('leave-applications', 'Approve') && <button className="btn btn-sm btn-success" onClick={() => decide(r, true)}>Approve</button>}
        {can('leave-applications', 'Reject') && <button className="btn btn-sm btn-outline-danger" onClick={() => decide(r, false)}>Reject</button>}
      </> : r.status === 'Approved' && can('leave-applications', 'Edit') ? <button className="btn btn-sm btn-outline-secondary" onClick={async () => { try { await api.post(`/hr/leaves/${r.id}/cancel`); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Cancel</button> : null} />
      <Modal show={apply} title="Apply leave for an employee" size="lg" onClose={() => setApply(false)}><LeaveForm forEmployee onDone={() => { setApply(false); setKey((k) => k + 1) }} /></Modal>
    </>
  )
}

export function AttendancePage() {
  const { can } = useAuth()
  const now = new Date()
  const [ym, setYm] = useState({ year: now.getFullYear(), month: now.getMonth() + 1 })
  const [reg, setReg] = useState<any>(null)
  const [mark, setMark] = useState<any>(null)
  const load = () => api.get('/hr/attendance', ym).then(setReg).catch(applyServerErrors)
  useEffect(() => { load() }, [ym]) // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <>
      <PageHeader title="Attendance" subtitle="Monthly register (P present · A absent · ½ half day · L leave · H holiday · W week-off). Employees check in / out from self-service; HR marks or corrects in bulk."
        actions={<>
          <select className="form-select form-select-sm w-auto" value={ym.month} onChange={(e) => setYm({ ...ym, month: Number(e.target.value) })}>{MONTHS.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}</select>
          <input type="number" className="form-control form-control-sm" style={{ width: 90 }} value={ym.year} onChange={(e) => setYm({ ...ym, year: Number(e.target.value) })} />
          {can('attendance', 'Edit') && <button className="btn btn-primary btn-sm" onClick={() => setMark({ date: today(), lines: Object.fromEntries((reg?.rows ?? []).map((r: any) => [r.employeeId, 'Present'])) })}>Mark attendance</button>}
        </>} />
      {!reg ? <Skeleton rows={6} /> : <div className="card"><div className="table-responsive"><table className="table table-sm table-bordered mb-0 small text-center">
        <thead><tr><th className="text-start">Employee</th>{Array.from({ length: reg.days }, (_, i) => <th key={i}>{i + 1}</th>)}<th>P</th><th>A</th><th>½</th><th>L</th></tr></thead>
        <tbody>{reg.rows.length === 0 && <tr><td colSpan={reg.days + 5} className="text-secondary py-3">No employees.</td></tr>}
          {reg.rows.map((r: any) => <tr key={r.employeeId}><td className="text-start text-nowrap">{r.fullName}<div className="text-secondary">{r.employeeCode}</div></td>
            {r.days.map((d: string, i: number) => <td key={i} className={STATUS_CLASS[d] ?? 'text-secondary'}>{STATUS_CODE[d] ?? d}</td>)}
            <td>{r.present}</td><td>{r.absent}</td><td>{r.halfDay}</td><td>{r.leave}</td></tr>)}</tbody></table></div></div>}
      <Modal show={!!mark} title="Mark attendance" size="lg" onClose={() => setMark(null)} footer={<><button className="btn btn-light" onClick={() => setMark(null)}>Cancel</button>
        <button className="btn btn-primary" onClick={async () => { try { await api.post('/hr/attendance', { date: new Date(mark.date).toISOString(), lines: Object.entries(mark.lines).map(([employeeId, status]) => ({ employeeId, status })) }); toast.success('Attendance saved'); setMark(null); load() } catch (e) { applyServerErrors(e) } }}>Save</button></>}>
        {mark && <>
          <input type="date" className="form-control mb-3" style={{ maxWidth: 200 }} value={mark.date} onChange={(e) => setMark({ ...mark, date: e.target.value })} />
          <table className="table table-sm"><tbody>{reg.rows.map((r: any) => <tr key={r.employeeId}><td>{r.fullName}</td><td>
            <div className="btn-group btn-group-sm">{['Present', 'Absent', 'HalfDay', 'Leave'].map((s) => <button key={s} className={`btn ${mark.lines[r.employeeId] === s ? 'btn-primary' : 'btn-outline-secondary'}`} onClick={() => setMark({ ...mark, lines: { ...mark.lines, [r.employeeId]: s } })}>{s === 'HalfDay' ? 'Half day' : s}</button>)}</div>
          </td></tr>)}</tbody></table>
        </>}
      </Modal>
    </>
  )
}

export function PayrollPage() {
  const { can } = useAuth()
  const confirm = useConfirm()
  const [tab, setTab] = useState('runs')
  const [runs, setRuns] = useState<any[] | null>(null)
  const [view, setView] = useState<any>(null)
  const prev = new Date(new Date().getFullYear(), new Date().getMonth() - 1, 1)
  const [period, setPeriod] = useState({ year: prev.getFullYear(), month: prev.getMonth() + 1 })
  const load = () => api.get<any[]>('/hr/payroll').then(setRuns).catch(applyServerErrors)
  useEffect(() => { load() }, [])
  const open = async (id: string) => setView(await api.get(`/hr/payroll/${id}`))
  const act = async (fn: () => Promise<any>, msg: string) => { try { await fn(); toast.success(msg); load(); if (view) open(view.run.id) } catch (e) { applyServerErrors(e) } }
  return (
    <>
      <PageHeader title="Payroll & salary" subtitle="Salary structure → monthly processing (pro-rata on paid days, PF 12% capped at ₹15,000 basic, ESI 0.75% / 3.25% up to ₹21,000 gross, PT, TDS) → post journal → pay → payslips" />
      <Tabs tabs={[{ key: 'runs', label: 'Payroll runs' }, { key: 'structures', label: 'Salary structures' }]} active={tab} onChange={setTab} />
      {tab === 'structures' ? <MasterPage cfg={ERP_MASTERS['salary-structures']} /> : <>
        {can('payroll', 'Add') && <div className="card mb-3"><div className="card-body d-flex flex-wrap gap-2 align-items-end">
          <div><label className="form-label small">Month</label><select className="form-select form-select-sm" value={period.month} onChange={(e) => setPeriod({ ...period, month: Number(e.target.value) })}>{MONTHS.map((m, i) => <option key={m} value={i + 1}>{m}</option>)}</select></div>
          <div><label className="form-label small">Year</label><input type="number" className="form-control form-control-sm" style={{ width: 100 }} value={period.year} onChange={(e) => setPeriod({ ...period, year: Number(e.target.value) })} /></div>
          <button className="btn btn-primary btn-sm" onClick={() => act(() => api.post('/hr/payroll', period), 'Payroll processed')}>Process payroll</button>
          <span className="small text-secondary">Re-processing is allowed until the payroll is posted.</span>
        </div></div>}
        {!runs ? <Skeleton rows={4} /> : <div className="card"><table className="table table-sm table-hover mb-0"><thead><tr><th>Period</th><th className="text-end">Gross</th><th className="text-end">Deductions</th><th className="text-end">Net pay</th><th className="text-end">Employer PF/ESI</th><th>Status</th></tr></thead>
          <tbody>{runs.length === 0 && <tr><td colSpan={6} className="text-secondary text-center py-3">No payroll processed yet.</td></tr>}
            {runs.map((r) => <tr key={r.id} role="button" onClick={() => open(r.id)}><td>{MONTHS[r.month - 1]} {r.year}</td><td className="text-end">{fmtMoney(r.totalGross)}</td><td className="text-end">{fmtMoney(r.totalDeductions)}</td><td className="text-end fw-semibold">{fmtMoney(r.totalNet)}</td><td className="text-end">{fmtMoney(r.totalEmployerContribution)}</td><td><StatusBadge status={r.status} /></td></tr>)}</tbody></table></div>}
      </>}
      <Modal show={!!view} title={view ? `Payroll ${MONTHS[view.run.month - 1]} ${view.run.year}` : ''} size="xl" onClose={() => setView(null)}>
        {view && <>
          <div className="d-flex flex-wrap gap-2 mb-3"><StatusBadge status={view.run.status} />
            {view.run.status === 'Processed' && can('payroll', 'Approve') && <button className="btn btn-sm btn-primary" onClick={async () => { if ((await confirm({ message: 'Post the payroll journal (salary expense, PF/ESI/PT/TDS payables)? The run becomes read-only.' })).ok) act(() => api.post(`/hr/payroll/${view.run.id}/post`), 'Payroll posted to accounts') }}>Post to accounts</button>}
            {view.run.status === 'Posted' && can('payroll', 'Approve') && <button className="btn btn-sm btn-success" onClick={async () => { if ((await confirm({ message: `Record salary payment of ${fmtMoney(view.run.totalNet)} from the default bank account?`, variant: 'success' })).ok) act(() => api.post(`/hr/payroll/${view.run.id}/pay`, {}), 'Salary payment recorded') }}>Mark salaries paid</button>}
          </div>
          <div className="table-responsive"><table className="table table-sm small"><thead><tr><th>Employee</th><th className="text-end">Paid days</th><th className="text-end">LOP</th><th className="text-end">Gross</th><th className="text-end">PF</th><th className="text-end">ESI</th><th className="text-end">PT</th><th className="text-end">TDS</th><th className="text-end">Net pay</th><th></th></tr></thead>
            <tbody>{view.payslips.map((p: any) => <tr key={p.id}><td>{p.employee?.fullName}</td><td className="text-end">{fmtNumber(p.paidDays)}</td><td className="text-end">{fmtNumber(p.lopDays)}</td><td className="text-end">{fmtMoney(p.gross)}</td><td className="text-end">{fmtMoney(p.pfEmployee)}</td><td className="text-end">{fmtMoney(p.esiEmployee)}</td><td className="text-end">{fmtMoney(p.professionalTax)}</td><td className="text-end">{fmtMoney(p.tds)}</td><td className="text-end fw-semibold">{fmtMoney(p.netPay)}</td>
              <td><button className="btn btn-sm btn-link p-0" onClick={() => api.download(`/hr/payslips/${p.id}/pdf`)}><FileDown size={14} /> Payslip</button></td></tr>)}</tbody></table></div>
        </>}
      </Modal>
    </>
  )
}

export function SelfServicePage() {
  const [me, setMe] = useState<any>(null)
  const [key, setKey] = useState(0)
  const load = () => api.get('/hr/me').then(setMe).catch(applyServerErrors)
  useEffect(() => { load() }, [])
  if (!me) return <Skeleton rows={6} />
  if (!me.linked) return <div className="alert alert-info">Your login is not linked to an employee profile yet. Ask HR to link it (Employees › edit › login).</div>
  const t = me.today
  return (
    <>
      <PageHeader title={`Hello, ${me.employee.fullName}`} subtitle={`${me.employee.employeeCode} · ${me.employee.designation ?? ''} ${me.employee.department ? `· ${me.employee.department}` : ''}`}
        actions={<button className="btn btn-primary" disabled={!!t?.checkOut || t?.status === 'Leave'} onClick={async () => { try { await api.post('/hr/me/check'); toast.success(t?.checkIn ? 'Checked out' : 'Checked in'); load() } catch (e) { applyServerErrors(e) } }}><LogIn size={16} /> {t?.checkIn && !t?.checkOut ? 'Check out' : 'Check in'}</button>} />
      <div className="row g-3 mb-3">
        <div className="col-md-4"><StatCard label="Today" value={t ? t.status : 'Not checked in'} icon="CalendarCheck" hint={t?.checkIn ? `In ${fmtDateTime(t.checkIn)}${t.checkOut ? ` · out ${fmtDateTime(t.checkOut)}` : ''}` : undefined} /></div>
        {me.balances.slice(0, 2).map((b: any) => <div key={b.leaveTypeId} className="col-md-4"><StatCard label={`${b.name} balance`} value={b.quota ? fmtNumber(b.available) : 'Unlimited'} icon="Plane" hint={`Taken ${fmtNumber(b.taken)} · pending ${fmtNumber(b.pending)}`} /></div>)}
      </div>
      <div className="row g-3">
        <div className="col-lg-7"><div className="card mb-3"><div className="card-header bg-transparent fw-semibold">Apply for leave</div><div className="card-body"><LeaveForm forEmployee={false} onDone={() => { setKey((k) => k + 1); load() }} /></div></div>
          <div className="card"><div className="card-header bg-transparent fw-semibold">My leave applications</div>
            <DataTable endpoint="/hr/me/leaves" refreshKey={key} columns={[{ key: 'number', label: 'No.' }, { key: 'leaveType', label: 'Type', render: (r) => r.leaveType?.name }, { key: 'fromDate', label: 'From', render: (r) => fmtDate(r.fromDate) }, { key: 'days', label: 'Days', render: (r) => fmtNumber(r.days) }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> }]}
              actions={(r, rl) => ['Pending', 'Approved'].includes(r.status) ? <button className="btn btn-sm btn-outline-secondary" onClick={async () => { try { await api.post(`/hr/leaves/${r.id}/cancel`); rl(); load() } catch (e) { applyServerErrors(e) } }}>Cancel</button> : null} /></div></div>
        <div className="col-lg-5">
          <div className="card mb-3"><div className="card-header bg-transparent fw-semibold">My payslips</div><ul className="list-group list-group-flush">
            {me.payslips.length === 0 && <li className="list-group-item small text-secondary">No payslips yet.</li>}
            {me.payslips.map((p: any) => <li key={p.id} className="list-group-item d-flex justify-content-between align-items-center small">{MONTHS[p.month - 1]} {p.year} · net {fmtMoney(p.netPay)}<button className="btn btn-sm btn-outline-primary" onClick={() => api.download(`/hr/payslips/${p.id}/pdf`)}><FileDown size={14} /> PDF</button></li>)}</ul></div>
          <div className="card"><div className="card-header bg-transparent fw-semibold">Upcoming holidays</div><div className="card-body"><KeyValue items={me.holidays.map((h: any) => [fmtDate(h.holidayDate), h.name])} />{me.holidays.length === 0 && <span className="small text-secondary">None configured.</span>}</div></div>
        </div>
      </div>
    </>
  )
}
