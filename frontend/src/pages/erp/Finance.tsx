import { useEffect, useMemo, useRef, useState } from 'react'
import { toast } from '../../utils/notify'
import { FileDown, Plus, Trash2, Upload } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { DynamicForm, EntitySelect, applyServerErrors } from '../../components/forms'
import { KeyValue, Modal, PageHeader, Skeleton, StatusBadge, Tabs, useConfirm } from '../../components/ui'
import { fmtDate, fmtMoney, today } from '../../utils/format'
import { ReportTable, type ReportResult } from '../reports/Reports'
import { ACCOUNT_FIELDS } from './erpMasters'

// ---------------- Chart of accounts ----------------
export function ChartOfAccountsPage() {
  const { can } = useAuth()
  const [rows, setRows] = useState<any[] | null>(null)
  const [edit, setEdit] = useState<any>(null)
  const confirm = useConfirm()
  const load = () => api.get<any[]>('/finance/accounts').then(setRows).catch((e) => applyServerErrors(e))
  useEffect(() => { load() }, [])
  const tree = useMemo(() => {
    if (!rows) return []
    const out: { a: any; depth: number }[] = []
    const walk = (parent: string | null, depth: number) => rows.filter((r) => (r.parentId ?? null) === parent).sort((x, y) => x.code.localeCompare(y.code)).forEach((a) => { out.push({ a, depth }); walk(a.id, depth + 1) })
    walk(null, 0)
    return out
  }, [rows])
  if (!rows) return <Skeleton rows={10} />
  return (
    <>
      <PageHeader title="Chart of accounts" subtitle="Groups and ledgers with live balances (Dr +, Cr −). System ledgers receive automatic postings from invoices, payments, payroll and depreciation."
        actions={can('chart-of-accounts', 'Add') && <button className="btn btn-primary" onClick={() => setEdit({ accountType: 'Expense', isActive: true, openingBalance: 0 })}><Plus size={16} /> New account</button>} />
      <div className="card"><div className="table-responsive"><table className="table table-sm table-hover mb-0">
        <thead><tr><th>Code</th><th>Account</th><th>Type</th><th>Flags</th><th className="text-end">Balance</th><th></th></tr></thead>
        <tbody>{tree.map(({ a, depth }) => <tr key={a.id} className={a.isGroup ? 'fw-semibold table-light' : ''}>
          <td className="font-monospace small">{a.code}</td>
          <td style={{ paddingLeft: 12 + depth * 18 }}>{a.name}</td>
          <td className="small">{a.accountType}</td>
          <td className="small">{[a.isGroup && 'Group', a.isSystem && 'System', a.isBank && 'Bank', a.isCash && 'Cash'].filter(Boolean).join(' · ')}</td>
          <td className="text-end">{a.balance === 0 ? '–' : `${fmtMoney(Math.abs(a.balance))} ${a.balance > 0 ? 'Dr' : 'Cr'}`}</td>
          <td className="text-end text-nowrap">
            {can('chart-of-accounts', 'Edit') && <button className="btn btn-sm btn-link" onClick={async () => setEdit(await api.get(`/masters/accounts/${a.id}`))}>Edit</button>}
            {!a.isSystem && can('chart-of-accounts', 'Delete') && <button className="btn btn-sm btn-link text-danger" onClick={async () => { if ((await confirm({ message: `Delete ${a.name}?`, variant: 'danger' })).ok) { try { await api.del(`/masters/accounts/${a.id}`); load() } catch (e) { applyServerErrors(e) } } }}>Delete</button>}
          </td></tr>)}</tbody>
      </table></div></div>
      <Modal show={!!edit} title={edit?.id ? `Edit ${edit.name}` : 'New account'} size="lg" onClose={() => setEdit(null)}>
        {edit && <DynamicForm fields={edit.isSystem ? ACCOUNT_FIELDS.filter((f) => !['accountType', 'parentId', 'isGroup', 'code'].includes(f.name)) : ACCOUNT_FIELDS} initial={edit} isEdit={!!edit.id} onCancel={() => setEdit(null)} onSubmit={async (v) => {
          if (edit.id) await api.put(`/masters/accounts/${edit.id}`, v); else await api.post('/masters/accounts', v)
          toast.success('Account saved'); setEdit(null); load()
        }} />}
      </Modal>
    </>
  )
}

// ---------------- Vouchers ----------------
const VOUCHER_TYPES = ['Journal', 'Payment', 'Receipt', 'Contra', 'Expense', 'DebitNote', 'CreditNote', 'Opening']

export function VouchersPage() {
  const { can } = useAuth()
  const [key, setKey] = useState(0)
  const [form, setForm] = useState<any>(null)
  const [view, setView] = useState<any>(null)
  const confirm = useConfirm()
  const newVoucher = () => setForm({ voucherType: 'Journal', entryDate: today(), narration: '', lines: [{ accountId: null, debit: 0, credit: 0 }, { accountId: null, debit: 0, credit: 0 }] })
  const dr = form?.lines.reduce((s: number, l: any) => s + (Number(l.debit) || 0), 0) ?? 0
  const cr = form?.lines.reduce((s: number, l: any) => s + (Number(l.credit) || 0), 0) ?? 0
  const setLine = (i: number, patch: any) => setForm({ ...form, lines: form.lines.map((l: any, j: number) => j === i ? { ...l, ...patch } : l) })
  return (
    <>
      <PageHeader title="Vouchers & journals" subtitle="Automatic postings (sales, purchase, payments, payroll, depreciation) and manual journal, payment, receipt, contra and expense vouchers"
        actions={can('vouchers', 'Add') && <button className="btn btn-primary" onClick={newVoucher}><Plus size={16} /> New voucher</button>} />
      <DataTable endpoint="/finance/vouchers" refreshKey={key} onRowClick={async (r) => setView(await api.get(`/finance/vouchers/${r.id}`))} columns={[
        { key: 'entryDate', label: 'Date', render: (r) => fmtDate(r.entryDate) }, { key: 'number', label: 'Voucher' }, { key: 'voucherType', label: 'Type' },
        { key: 'narration', label: 'Narration', hideOnMobile: true }, { key: 'sourceNumber', label: 'Source', render: (r) => r.sourceNumber ?? (r.isAutomatic ? '' : 'Manual') },
        { key: 'totalDebit', label: 'Amount', render: (r) => fmtMoney(r.totalDebit) }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
      ]} />
      <Modal show={!!form} title="New voucher" size="xl" onClose={() => setForm(null)} footer={<>
        <span className={`me-auto small ${Math.abs(dr - cr) < 0.005 && dr > 0 ? 'text-success' : 'text-danger'}`}>Debit {fmtMoney(dr)} · Credit {fmtMoney(cr)} {Math.abs(dr - cr) >= 0.005 && `· difference ${fmtMoney(Math.abs(dr - cr))}`}</span>
        <button className="btn btn-light" onClick={() => setForm(null)}>Cancel</button>
        <button className="btn btn-primary" disabled={Math.abs(dr - cr) >= 0.005 || dr === 0} onClick={async () => {
          try { await api.post('/finance/vouchers', { ...form, entryDate: new Date(form.entryDate).toISOString(), lines: form.lines.filter((l: any) => l.accountId) }); toast.success('Voucher posted'); setForm(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) }
        }}>Post voucher</button></>}>
        {form && <>
          <div className="row g-2 mb-3">
            <div className="col-md-3"><label className="form-label">Type</label><select className="form-select" value={form.voucherType} onChange={(e) => setForm({ ...form, voucherType: e.target.value })}>{VOUCHER_TYPES.map((t) => <option key={t}>{t}</option>)}</select></div>
            <div className="col-md-3"><label className="form-label">Date</label><input type="date" className="form-control" value={form.entryDate} onChange={(e) => setForm({ ...form, entryDate: e.target.value })} /></div>
            <div className="col-md-6"><label className="form-label">Narration</label><input className="form-control" value={form.narration} onChange={(e) => setForm({ ...form, narration: e.target.value })} /></div>
          </div>
          <table className="table table-sm align-middle"><thead><tr><th style={{ width: '40%' }}>Account</th><th>Party (optional)</th><th className="text-end">Debit</th><th className="text-end">Credit</th><th></th></tr></thead>
            <tbody>{form.lines.map((l: any, i: number) => <tr key={i}>
              <td><EntitySelect resource="accounts" params={{ isGroup: false }} value={l.accountId} onChange={(v) => setLine(i, { accountId: v })} /></td>
              <td><div className="d-flex gap-1"><select className="form-select form-select-sm" style={{ width: 110 }} value={l.partyType ?? ''} onChange={(e) => setLine(i, { partyType: e.target.value || null, partyId: null })}><option value="">–</option><option>Customer</option><option>Supplier</option></select>
                {l.partyType && <div className="flex-grow-1"><EntitySelect resource={l.partyType === 'Customer' ? 'customers' : 'suppliers'} value={l.partyId} onChange={(v) => setLine(i, { partyId: v })} /></div>}</div></td>
              <td><input type="number" min={0} className="form-control text-end" value={l.debit} onChange={(e) => setLine(i, { debit: Number(e.target.value), credit: Number(e.target.value) ? 0 : l.credit })} /></td>
              <td><input type="number" min={0} className="form-control text-end" value={l.credit} onChange={(e) => setLine(i, { credit: Number(e.target.value), debit: Number(e.target.value) ? 0 : l.debit })} /></td>
              <td>{form.lines.length > 2 && <button className="btn btn-sm btn-link text-danger" onClick={() => setForm({ ...form, lines: form.lines.filter((_: any, j: number) => j !== i) })}><Trash2 size={14} /></button>}</td>
            </tr>)}</tbody></table>
          <button className="btn btn-sm btn-light" onClick={() => setForm({ ...form, lines: [...form.lines, { accountId: null, debit: 0, credit: Math.max(0, dr - cr) }] })}>+ Line</button>
        </>}
      </Modal>
      <Modal show={!!view} title={`Voucher ${view?.number}`} size="lg" onClose={() => setView(null)}>
        {view && <>
          <KeyValue items={[['Date', fmtDate(view.entryDate)], ['Type', view.voucherType], ['Status', <StatusBadge status={view.status} />], ['Source', view.sourceNumber ?? 'Manual'], ['Narration', view.narration]]} />
          <table className="table table-sm mt-3"><thead><tr><th>Account</th><th>Party</th><th className="text-end">Debit</th><th className="text-end">Credit</th></tr></thead>
            <tbody>{view.lines.map((l: any) => <tr key={l.id}><td>{l.account?.code} {l.account?.name}</td><td className="small">{l.partyType}</td><td className="text-end">{l.debit ? fmtMoney(l.debit) : ''}</td><td className="text-end">{l.credit ? fmtMoney(l.credit) : ''}</td></tr>)}</tbody>
            <tfoot className="fw-bold"><tr><td colSpan={2}>Total</td><td className="text-end">{fmtMoney(view.totalDebit)}</td><td className="text-end">{fmtMoney(view.totalCredit)}</td></tr></tfoot></table>
          {view.status === 'Posted' && !view.isAutomatic && view.voucherType !== 'Reversal' && can('vouchers', 'Delete') && <button className="btn btn-sm btn-outline-danger" onClick={async () => {
            const c = await confirm({ message: 'Reverse this voucher? A reversal entry is posted; history is kept.', input: { label: 'Reason', required: true }, variant: 'danger' })
            if (c.ok) { try { await api.post(`/finance/vouchers/${view.id}/reverse`, { reason: c.value }); toast.success('Reversed'); setView(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }
          }}>Reverse voucher</button>}
          {view.isAutomatic && <div className="small text-secondary">Automatic posting – cancel the source document to reverse it.</div>}
        </>}
      </Modal>
    </>
  )
}

// ---------------- Financial statements ----------------
const STATEMENTS = [
  { key: 'trial-balance', label: 'Trial balance' }, { key: 'profit-loss', label: 'Profit & loss' }, { key: 'balance-sheet', label: 'Balance sheet' },
  { key: 'general-ledger', label: 'Ledger' }, { key: 'day-book', label: 'Day book' }, { key: 'receivables-ageing', label: 'Receivables ageing' }, { key: 'payables-ageing', label: 'Payables ageing' },
]

export function FinancialStatementsPage() {
  const [tab, setTab] = useState('trial-balance')
  const fyStart = (() => { const d = new Date(); const y = d.getMonth() >= 3 ? d.getFullYear() : d.getFullYear() - 1; return `${y}-04-01` })()
  const [f, setF] = useState<any>({ dateFrom: fyStart, dateTo: today() })
  const [data, setData] = useState<ReportResult | null>(null)
  const [loading, setLoading] = useState(false)
  const body = () => ({ ...f, dateFrom: tab === 'balance-sheet' || !f.dateFrom ? null : new Date(f.dateFrom).toISOString(), dateTo: f.dateTo ? new Date(f.dateTo).toISOString() : null })
  const run = async () => { setLoading(true); try { setData(await api.post(`/reports/${tab}/run`, body())) } catch (e) { applyServerErrors(e) } finally { setLoading(false) } }
  useEffect(() => { setData(null); run() }, [tab]) // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <>
      <PageHeader title="Financial statements" subtitle="Trial balance, profit & loss (periodic inventory – stock from the stock ledger), balance sheet, ledgers, day book and ageing"
        actions={data && <div className="btn-group btn-group-sm">{['pdf', 'xlsx', 'csv'].map((fm) => <button key={fm} className="btn btn-outline-secondary" onClick={() => api.download(`/reports/${tab}/export`, { method: 'post', body: body(), params: { format: fm } })}><FileDown size={14} /> {fm.toUpperCase()}</button>)}</div>} />
      <Tabs tabs={STATEMENTS} active={tab} onChange={setTab} />
      <div className="card mb-3"><div className="card-body row g-2 align-items-end">
        {tab !== 'balance-sheet' && <div className="col-6 col-md-2"><label className="form-label small">From</label><input type="date" className="form-control form-control-sm" value={f.dateFrom ?? ''} onChange={(e) => setF({ ...f, dateFrom: e.target.value })} /></div>}
        <div className="col-6 col-md-2"><label className="form-label small">{tab === 'balance-sheet' ? 'As of' : 'To'}</label><input type="date" className="form-control form-control-sm" value={f.dateTo ?? ''} onChange={(e) => setF({ ...f, dateTo: e.target.value })} /></div>
        {tab === 'general-ledger' && <div className="col-md-4"><label className="form-label small">Account</label><EntitySelect resource="accounts" params={{ isGroup: false }} value={f.accountId} onChange={(v) => setF({ ...f, accountId: v })} /></div>}
        <div className="col-auto"><button className="btn btn-sm btn-primary" onClick={run}>Show</button></div>
      </div></div>
      <div className="card">{loading || !data ? <Skeleton rows={8} /> : <ReportTable data={data} />}</div>
    </>
  )
}

// ---------------- Bank reconciliation ----------------
export function BankReconciliationPage() {
  const { can } = useAuth()
  const [account, setAccount] = useState<string | null>(null)
  const [data, setData] = useState<any>(null)
  const [selected, setSelected] = useState<string[]>([])
  const [clearDate, setClearDate] = useState(today())
  const [unclearedOnly, setUnclearedOnly] = useState(true)
  const fileRef = useRef<HTMLInputElement>(null)
  const load = async (id = account) => { if (!id) return; setSelected([]); try { setData(await api.get(`/finance/bank/${id}`, { unclearedOnly })) } catch (e) { applyServerErrors(e) } }
  useEffect(() => { load() }, [account, unclearedOnly]) // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <>
      <PageHeader title="Bank reconciliation" subtitle="Tick entries that appear in the bank statement, or import the statement (CSV/Excel with Date, Description, Withdrawal, Deposit / Amount, Reference) to auto-match" />
      <div className="card mb-3"><div className="card-body row g-2 align-items-end">
        <div className="col-md-4"><label className="form-label small">Bank account</label><EntitySelect resource="accounts" params={{ isBank: true }} value={account} onChange={setAccount} /></div>
        <div className="col-auto"><div className="form-check"><input id="unc" type="checkbox" className="form-check-input" checked={unclearedOnly} onChange={(e) => setUnclearedOnly(e.target.checked)} /><label htmlFor="unc" className="form-check-label small">Uncleared only</label></div></div>
        {account && can('bank-reconciliation', 'Import') && <div className="col-auto"><input ref={fileRef} type="file" accept=".csv,.xlsx" hidden onChange={async (e) => {
          const file = e.target.files?.[0]; e.target.value = ''; if (!file) return
          const fd = new FormData(); fd.append('file', file)
          try { const r = await api.upload<any>(`/finance/bank/${account}/statement`, fd); toast.success(`${r.matched} entries matched, ${r.unmatched.length} statement rows unmatched`); load() } catch (er) { applyServerErrors(er) }
        }} /><button className="btn btn-sm btn-outline-secondary" onClick={() => fileRef.current?.click()}><Upload size={14} /> Import statement</button></div>}
      </div></div>
      {data && <>
        <div className="row g-3 mb-3">
          <div className="col-md-4"><div className="card"><div className="card-body"><div className="small text-secondary">Balance as per books</div><div className="fs-5 fw-semibold">{fmtMoney(data.bookBalance)}</div></div></div></div>
          <div className="col-md-4"><div className="card"><div className="card-body"><div className="small text-secondary">Balance as per bank (cleared)</div><div className="fs-5 fw-semibold">{fmtMoney(data.clearedBalance)}</div></div></div></div>
          <div className="col-md-4"><div className="card"><div className="card-body"><div className="small text-secondary">Un-reconciled difference</div><div className={`fs-5 fw-semibold ${data.unreconciled ? 'text-danger' : 'text-success'}`}>{fmtMoney(data.unreconciled)}</div></div></div></div>
        </div>
        <div className="card"><div className="card-header bg-transparent d-flex flex-wrap gap-2 align-items-center">
          <span className="me-auto fw-semibold">{data.account.name}</span>
          {can('bank-reconciliation', 'Edit') && <><input type="date" className="form-control form-control-sm w-auto" value={clearDate} onChange={(e) => setClearDate(e.target.value)} />
            <button className="btn btn-sm btn-success" disabled={!selected.length} onClick={async () => { await api.post('/finance/bank/clear', { lineIds: selected, clearedDate: new Date(clearDate).toISOString() }); toast.success('Marked as cleared'); load() }}>Mark cleared ({selected.length})</button>
            <button className="btn btn-sm btn-outline-secondary" disabled={!selected.length} onClick={async () => { await api.post('/finance/bank/clear', { lineIds: selected, clearedDate: null }); load() }}>Un-clear</button></>}
        </div>
          <div className="table-responsive"><table className="table table-sm mb-0"><thead><tr><th></th><th>Date</th><th>Voucher</th><th>Narration</th><th className="text-end">Deposit (Dr)</th><th className="text-end">Withdrawal (Cr)</th><th>Cleared</th></tr></thead>
            <tbody>{data.rows.length === 0 && <tr><td colSpan={7} className="text-secondary text-center py-3">No entries.</td></tr>}{data.rows.map((r: any) => <tr key={r.id}>
              <td><input type="checkbox" className="form-check-input" checked={selected.includes(r.id)} onChange={(e) => setSelected(e.target.checked ? [...selected, r.id] : selected.filter((x) => x !== r.id))} /></td>
              <td>{fmtDate(r.entryDate)}</td><td>{r.number}</td><td className="small">{r.narration}</td><td className="text-end">{r.debit ? fmtMoney(r.debit) : ''}</td><td className="text-end">{r.credit ? fmtMoney(r.credit) : ''}</td><td className="small">{r.clearedDate ? fmtDate(r.clearedDate) : '–'}</td></tr>)}</tbody></table></div></div>
      </>}
    </>
  )
}

// ---------------- Finance settings ----------------
export function FinanceSettingsPage() {
  const [s, setS] = useState<any>(null)
  useEffect(() => { api.get('/finance/settings').then((x: any) => setS({ ...x, lockDate: x.lockDate ? x.lockDate.slice(0, 10) : '' })).catch(applyServerErrors) }, [])
  if (!s) return <Skeleton rows={4} />
  return (
    <>
      <PageHeader title="Finance settings" subtitle="Automatic posting, default bank / cash accounts and period lock" />
      <div className="card"><div className="card-body row g-3">
        <div className="col-12"><div className="form-check form-switch"><input id="ap" type="checkbox" className="form-check-input" checked={s.autoPostDocuments} onChange={(e) => setS({ ...s, autoPostDocuments: e.target.checked })} /><label htmlFor="ap" className="form-check-label">Automatically post invoices, returns, payments, depreciation and payroll to the books</label></div></div>
        <div className="col-md-4"><label className="form-label">Default bank account</label><EntitySelect resource="accounts" params={{ isBank: true }} value={s.defaultBankAccountId} onChange={(v) => setS({ ...s, defaultBankAccountId: v })} /></div>
        <div className="col-md-4"><label className="form-label">Default cash account</label><EntitySelect resource="accounts" params={{ isCash: true }} value={s.defaultCashAccountId} onChange={(v) => setS({ ...s, defaultCashAccountId: v })} /></div>
        <div className="col-md-4"><label className="form-label">Books locked up to</label><input type="date" className="form-control" value={s.lockDate} onChange={(e) => setS({ ...s, lockDate: e.target.value })} /><div className="form-text">No voucher can be posted or reversed on or before this date.</div></div>
        <div className="col-12"><button className="btn btn-primary" onClick={async () => { try { await api.put('/finance/settings', { ...s, lockDate: s.lockDate ? new Date(s.lockDate).toISOString() : null }); toast.success('Saved') } catch (e) { applyServerErrors(e) } }}>Save</button></div>
      </div></div>
    </>
  )
}

