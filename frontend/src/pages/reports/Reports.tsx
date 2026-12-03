import { useEffect, useMemo, useState } from 'react'
import { toast } from '../../utils/notify'
import { FileDown, Play } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { EntitySelect, applyServerErrors } from '../../components/forms'
import { Modal, PageHeader, Skeleton, StatusBadge, Tabs, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney, fmtNumber } from '../../utils/format'

export interface ReportResult { code: string; title: string; columns: { key: string; label: string; type: string; total: boolean }[]; rows: any[]; totals: Record<string, any>; appliedFilters: Record<string, string> }

function cell(v: any, type: string) {
  if (v === null || v === undefined) return ''
  if (type === 'currency') return fmtMoney(v)
  if (type === 'number') return fmtNumber(v)
  if (type === 'date') return fmtDate(v)
  if (typeof v === 'boolean') return v ? 'Yes' : 'No'
  return String(v)
}

export function ReportTable({ data }: { data: ReportResult }) {
  return (
    <div className="table-responsive" style={{ maxHeight: '65vh' }}>
      <table className="table table-sm table-hover mb-0">
        <thead className="sticky-top bg-body"><tr>{data.columns.map((c) => <th key={c.key} className={c.type === 'number' || c.type === 'currency' ? 'text-end' : ''}>{c.label}</th>)}</tr></thead>
        <tbody>
          {data.rows.length === 0 && <tr><td colSpan={data.columns.length} className="text-center text-secondary py-4">No records for the selected filters.</td></tr>}
          {data.rows.slice(0, 2000).map((r, i) => <tr key={i}>{data.columns.map((c) => <td key={c.key} className={c.type === 'number' || c.type === 'currency' ? 'text-end' : ''}>{cell(r[c.key], c.type)}</td>)}</tr>)}
        </tbody>
        {Object.keys(data.totals).length > 0 && <tfoot className="fw-bold"><tr>{data.columns.map((c, i) => <td key={c.key} className={c.type === 'number' || c.type === 'currency' ? 'text-end' : ''}>{i === 0 ? 'Total' : c.key in data.totals ? cell(data.totals[c.key], c.type) : ''}</td>)}</tr></tfoot>}
      </table>
      {data.rows.length > 2000 && <div className="small text-secondary p-2">Showing first 2,000 of {data.rows.length} rows. Export to see all rows.</div>}
    </div>
  )
}

export function FilterBar({ f, setF }: { f: any; setF: (f: any) => void }) {
  return (
    <div className="row g-2">
      <div className="col-6 col-md-2"><label className="form-label small">From</label><input type="date" className="form-control form-control-sm" value={f.dateFrom ?? ''} onChange={(e) => setF({ ...f, dateFrom: e.target.value || undefined })} /></div>
      <div className="col-6 col-md-2"><label className="form-label small">To</label><input type="date" className="form-control form-control-sm" value={f.dateTo ?? ''} onChange={(e) => setF({ ...f, dateTo: e.target.value || undefined })} /></div>
      <div className="col-md-2"><label className="form-label small">Warehouse</label><EntitySelect resource="warehouses" value={f.warehouseId} onChange={(v) => setF({ ...f, warehouseId: v })} placeholder="All" /></div>
      <div className="col-md-2"><label className="form-label small">Category</label><EntitySelect resource="categories" value={f.categoryId} onChange={(v) => setF({ ...f, categoryId: v })} placeholder="All" /></div>
      <div className="col-md-2"><label className="form-label small">Product</label><EntitySelect resource="products" value={f.productId} onChange={(v) => setF({ ...f, productId: v })} placeholder="All" /></div>
      <div className="col-md-2"><label className="form-label small">Branch</label><EntitySelect resource="branches" value={f.branchId} onChange={(v) => setF({ ...f, branchId: v })} placeholder="All" /></div>
      <div className="col-md-3"><label className="form-label small">Supplier</label><EntitySelect resource="suppliers" value={f.supplierId} onChange={(v) => setF({ ...f, supplierId: v })} placeholder="All" /></div>
      <div className="col-md-3"><label className="form-label small">Customer</label><EntitySelect resource="customers" value={f.customerId} onChange={(v) => setF({ ...f, customerId: v })} placeholder="All" /></div>
      <div className="col-md-2"><label className="form-label small">Days (dead/expiry)</label><input type="number" className="form-control form-control-sm" value={f.days ?? ''} onChange={(e) => setF({ ...f, days: e.target.value ? Number(e.target.value) : undefined })} /></div>
      <div className="col-md-2"><label className="form-label small">Top N</label><input type="number" className="form-control form-control-sm" value={f.top ?? ''} onChange={(e) => setF({ ...f, top: e.target.value ? Number(e.target.value) : undefined })} /></div>
      <div className="col-md-2"><label className="form-label small">Status</label><input className="form-control form-control-sm" value={f.status ?? ''} onChange={(e) => setF({ ...f, status: e.target.value || undefined })} placeholder="e.g. Posted" /></div>
    </div>
  )
}

const toBody = (f: any) => ({ ...f, dateFrom: f.dateFrom ? new Date(f.dateFrom).toISOString() : null, dateTo: f.dateTo ? new Date(f.dateTo).toISOString() : null })

export function ReportsPage() {
  const { can } = useAuth()
  const [cat, setCat] = useState<any[] | null>(null)
  const [tab, setTab] = useState(new URLSearchParams(location.search).get('tab') ?? 'run')
  const [code, setCode] = useState('')
  const [f, setF] = useState<any>({})
  const [data, setData] = useState<ReportResult | null>(null)
  const [busy, setBusy] = useState(false)
  useEffect(() => { api.get<any[]>('/reports').then((c) => { setCat(c); setCode(c[0]?.code ?? '') }) }, [])
  const groups = useMemo(() => { const g = new Map<string, any[]>(); cat?.forEach((r) => g.set(r.category, [...(g.get(r.category) ?? []), r])); return [...g.entries()] }, [cat])
  if (!cat) return <Skeleton />
  const run = async () => { setBusy(true); try { setData(await api.post(`/reports/${code}/run`, toBody(f))) } catch (e) { applyServerErrors(e) } finally { setBusy(false) } }
  const exp = (format: string) => api.download(`/reports/${code}/export`, { method: 'post', body: toBody(f), params: { format } }).catch(applyServerErrors)
  const queue = async (format: string) => { try { await api.post('/reports/jobs', { reportCode: code, format, filter: toBody(f) }); toast.info('Export queued – you will be notified when ready.'); setTab('exports') } catch (e) { applyServerErrors(e) } }
  return (
    <>
      <PageHeader title="Reports" subtitle={`${cat.length} reports · inventory, purchase, sales, assets, employees & tasks, manufacturing`} />
      <Tabs active={tab} onChange={setTab} tabs={[{ key: 'run', label: 'Run report' }, { key: 'exports', label: 'Background exports' }]} />
      {tab === 'run' && <div className="row g-3">
        <div className="col-lg-3"><div className="card"><div className="list-group list-group-flush" style={{ maxHeight: '75vh', overflowY: 'auto' }}>
          {groups.map(([g, items]) => <div key={g}><div className="px-3 pt-2 small text-uppercase text-secondary fw-bold">{g}</div>
            {items.map((r) => <button key={r.code} className={`list-group-item list-group-item-action border-0 py-1 small ${code === r.code ? 'active' : ''}`} onClick={() => { setCode(r.code); setData(null) }}>{r.title}</button>)}</div>)}
        </div></div></div>
        <div className="col-lg-9">
          <div className="card mb-3"><div className="card-body">
            <h5 className="mb-3">{cat.find((c) => c.code === code)?.title}</h5>
            <FilterBar f={f} setF={setF} />
            <div className="d-flex flex-wrap gap-2 mt-3">
              <button className="btn btn-primary" onClick={run} disabled={busy}><Play size={14} /> {busy ? 'Running…' : 'Generate'}</button>
              {can('reports', 'Export') && <><button className="btn btn-outline-secondary" onClick={() => exp('pdf')}><FileDown size={14} /> PDF</button><button className="btn btn-outline-secondary" onClick={() => exp('xlsx')}>Excel</button><button className="btn btn-outline-secondary" onClick={() => exp('csv')}>CSV</button><button className="btn btn-outline-secondary" onClick={() => exp('json')}>JSON</button>
                <button className="btn btn-outline-secondary" onClick={() => window.print()} disabled={!data}>Print</button>
                <button className="btn btn-link" onClick={() => queue('xlsx')}>Queue large export</button></>}
            </div>
          </div></div>
          {data && <div className="card"><div className="card-header bg-transparent small">{data.rows.length} rows · generated {fmtDateTime(new Date())} {Object.entries(data.appliedFilters).map(([k, v]) => <span key={k} className="badge text-bg-light border ms-1">{k}: {v}</span>)}</div><ReportTable data={data} /></div>}
        </div>
      </div>}
      {tab === 'exports' && <DataTable endpoint="/reports/jobs" clientSide columns={[{ key: 'createdAt', label: 'Requested', render: (r) => fmtDateTime(r.createdAt) }, { key: 'reportCode', label: 'Report' }, { key: 'format', label: 'Format' }, { key: 'status', label: 'Status', render: (r) => <><StatusBadge status={r.status} /> {r.error && <span className="small text-danger">{r.error}</span>}</> }, { key: 'rowCount', label: 'Rows' }]}
        actions={(r) => r.status === 'Completed' && <button className="btn btn-sm btn-outline-primary" onClick={() => api.download(`/reports/jobs/${r.id}/download`)}>Download</button>} />}
    </>
  )
}

const OPS = [{ v: 'eq', l: '=' }, { v: 'neq', l: '≠' }, { v: 'contains', l: 'contains' }, { v: 'gt', l: '>' }, { v: 'gte', l: '≥' }, { v: 'lt', l: '<' }, { v: 'lte', l: '≤' }, { v: 'empty', l: 'is empty' }, { v: 'notempty', l: 'not empty' }]

export function ReportBuilderPage() {
  const { can } = useAuth()
  const confirm = useConfirm()
  const [cat, setCat] = useState<any[]>([])
  const [templates, setTemplates] = useState<any[]>([])
  const [code, setCode] = useState('')
  const [cols, setCols] = useState<{ key: string; label: string }[]>([])
  const [cfg, setCfg] = useState<any>({ columns: [], filters: [], groupBy: '', sortBy: '', sortDesc: false, parameters: {} })
  const [data, setData] = useState<ReportResult | null>(null)
  const [save, setSave] = useState<any>(null)
  const loadTemplates = () => api.get<any[]>('/reports/templates').then(setTemplates)
  useEffect(() => { api.get<any[]>('/reports').then((c) => { setCat(c); setCode(c[0]?.code) }); loadTemplates() }, [])
  useEffect(() => { if (code) api.post<ReportResult>(`/reports/${code}/run`, { top: 1 }).then((d) => { setCols(d.columns); setCfg((c: any) => ({ ...c, columns: d.columns.map((x) => x.key), filters: [], groupBy: '', sortBy: '' })) }).catch(() => {}) }, [code])
  const body = () => ({ reportCode: code, config: { ...cfg, parameters: toBody(cfg.parameters) } })
  const run = async () => { try { setData(await api.post('/reports/custom/run', body())) } catch (e) { applyServerErrors(e) } }
  return (
    <>
      <PageHeader title="Custom report builder" subtitle="Pick a dataset, choose columns, add filters, group, sort, save as template and schedule delivery" />
      <div className="row g-3">
        <div className="col-lg-4"><div className="card"><div className="card-body">
          <label className="form-label">Dataset</label>
          <select className="form-select mb-3" value={code} onChange={(e) => setCode(e.target.value)}>{cat.map((c) => <option key={c.code} value={c.code}>{c.category} – {c.title}</option>)}</select>
          <label className="form-label">Columns</label>
          <div className="border rounded p-2 mb-3" style={{ maxHeight: 200, overflowY: 'auto' }}>{cols.map((c) => <div className="form-check" key={c.key}><input id={`c-${c.key}`} type="checkbox" className="form-check-input" checked={cfg.columns.includes(c.key)} onChange={(e) => setCfg({ ...cfg, columns: e.target.checked ? [...cfg.columns, c.key] : cfg.columns.filter((x: string) => x !== c.key) })} /><label htmlFor={`c-${c.key}`} className="form-check-label small">{c.label}</label></div>)}</div>
          <label className="form-label">Filters</label>
          {cfg.filters.map((fl: any, i: number) => <div key={i} className="d-flex gap-1 mb-1"><select className="form-select form-select-sm" value={fl.column} onChange={(e) => setCfg({ ...cfg, filters: cfg.filters.map((x: any, j: number) => j === i ? { ...x, column: e.target.value } : x) })}>{cols.map((c) => <option key={c.key} value={c.key}>{c.label}</option>)}</select>
            <select className="form-select form-select-sm" style={{ width: 90 }} value={fl.op} onChange={(e) => setCfg({ ...cfg, filters: cfg.filters.map((x: any, j: number) => j === i ? { ...x, op: e.target.value } : x) })}>{OPS.map((o) => <option key={o.v} value={o.v}>{o.l}</option>)}</select>
            <input className="form-control form-control-sm" value={fl.value ?? ''} onChange={(e) => setCfg({ ...cfg, filters: cfg.filters.map((x: any, j: number) => j === i ? { ...x, value: e.target.value } : x) })} />
            <button className="btn btn-sm btn-outline-danger" onClick={() => setCfg({ ...cfg, filters: cfg.filters.filter((_: any, j: number) => j !== i) })}>×</button></div>)}
          <button className="btn btn-sm btn-light mb-3" onClick={() => setCfg({ ...cfg, filters: [...cfg.filters, { column: cols[0]?.key, op: 'eq', value: '' }] })}>+ Filter</button>
          <div className="row g-2 mb-3">
            <div className="col-6"><label className="form-label small">Group by</label><select className="form-select form-select-sm" value={cfg.groupBy} onChange={(e) => setCfg({ ...cfg, groupBy: e.target.value })}><option value="">None</option>{cols.map((c) => <option key={c.key} value={c.key}>{c.label}</option>)}</select></div>
            <div className="col-6"><label className="form-label small">Sort by</label><select className="form-select form-select-sm" value={cfg.sortBy} onChange={(e) => setCfg({ ...cfg, sortBy: e.target.value })}><option value="">Default</option>{cols.map((c) => <option key={c.key} value={c.key}>{c.label}</option>)}</select></div>
            <div className="col-12"><div className="form-check"><input id="sd" type="checkbox" className="form-check-input" checked={cfg.sortDesc} onChange={(e) => setCfg({ ...cfg, sortDesc: e.target.checked })} /><label htmlFor="sd" className="form-check-label small">Descending</label></div></div>
            <div className="col-6"><label className="form-label small">From</label><input type="date" className="form-control form-control-sm" value={cfg.parameters.dateFrom ?? ''} onChange={(e) => setCfg({ ...cfg, parameters: { ...cfg.parameters, dateFrom: e.target.value || undefined } })} /></div>
            <div className="col-6"><label className="form-label small">To</label><input type="date" className="form-control form-control-sm" value={cfg.parameters.dateTo ?? ''} onChange={(e) => setCfg({ ...cfg, parameters: { ...cfg.parameters, dateTo: e.target.value || undefined } })} /></div>
          </div>
          <div className="d-flex flex-wrap gap-2">
            <button className="btn btn-primary btn-sm" onClick={run}><Play size={14} /> Generate</button>
            {can('report-builder', 'Export') && <><button className="btn btn-outline-secondary btn-sm" onClick={() => api.download('/reports/custom/run', { method: 'post', body: { ...body(), format: 'pdf' } })}>PDF</button><button className="btn btn-outline-secondary btn-sm" onClick={() => api.download('/reports/custom/run', { method: 'post', body: { ...body(), format: 'xlsx' } })}>Excel</button><button className="btn btn-outline-secondary btn-sm" onClick={() => api.download('/reports/custom/run', { method: 'post', body: { ...body(), format: 'csv' } })}>CSV</button></>}
            {can('report-builder', 'Add') && <button className="btn btn-outline-success btn-sm" onClick={() => setSave({ name: '', schedule: 'None', scheduleFormat: 'xlsx', isShared: false })}>Save template</button>}
          </div>
        </div></div>
          <div className="card mt-3"><div className="card-header bg-transparent fw-semibold">Saved templates</div><ul className="list-group list-group-flush small">
            {templates.length === 0 && <li className="list-group-item text-secondary">None yet.</li>}
            {templates.map((t) => <li key={t.id} className="list-group-item d-flex justify-content-between align-items-center"><button className="btn btn-link btn-sm p-0 text-start" onClick={() => { setCode(t.reportCode); setTimeout(() => setCfg(JSON.parse(t.configJson)), 400) }}>{t.name}</button><span>{t.schedule !== 'None' && <span className="badge text-bg-info me-1">{t.schedule}</span>}<button className="btn btn-sm btn-link text-danger p-0" onClick={async () => { if ((await confirm({ message: 'Delete template?' })).ok) { await api.del(`/reports/templates/${t.id}`); loadTemplates() } }}>×</button></span></li>)}
          </ul></div>
        </div>
        <div className="col-lg-8">{data ? <div className="card"><div className="card-header bg-transparent small">{data.rows.length} rows</div><ReportTable data={data} /></div> : <div className="card"><div className="card-body text-secondary">Configure and click Generate.</div></div>}</div>
      </div>
      <Modal show={!!save} title="Save report template" onClose={() => setSave(null)} footer={<><button className="btn btn-light" onClick={() => setSave(null)}>Cancel</button><button className="btn btn-primary" onClick={async () => { try { await api.post('/reports/templates', { ...save, reportCode: code, config: { ...cfg, parameters: toBody(cfg.parameters) } }); toast.success('Template saved'); setSave(null); loadTemplates() } catch (e) { applyServerErrors(e) } }}>Save</button></>}>
        {save && <div className="d-grid gap-3">
          <div><label className="form-label">Name</label><input className="form-control" value={save.name} onChange={(e) => setSave({ ...save, name: e.target.value })} /></div>
          <div className="row g-2"><div className="col"><label className="form-label">Schedule</label><select className="form-select" value={save.schedule} onChange={(e) => setSave({ ...save, schedule: e.target.value })}>{['None', 'Daily', 'Weekly', 'Monthly'].map((s) => <option key={s}>{s}</option>)}</select></div>
            <div className="col"><label className="form-label">Format</label><select className="form-select" value={save.scheduleFormat} onChange={(e) => setSave({ ...save, scheduleFormat: e.target.value })}>{['xlsx', 'pdf', 'csv'].map((s) => <option key={s}>{s}</option>)}</select></div></div>
          <div><label className="form-label">Email recipients (comma separated)</label><input className="form-control" value={save.recipients ?? ''} onChange={(e) => setSave({ ...save, recipients: e.target.value })} /></div>
          <div className="form-check"><input id="shr" type="checkbox" className="form-check-input" checked={save.isShared} onChange={(e) => setSave({ ...save, isShared: e.target.checked })} /><label htmlFor="shr" className="form-check-label">Share with organisation</label></div>
        </div>}
      </Modal>
    </>
  )
}

export function TallyPage() {
  const { can } = useAuth()
  const [s, setS] = useState<any>(null)
  const [tab, setTab] = useState('connection')
  const [test, setTest] = useState<any>(null)
  const [compat, setCompat] = useState<any>(null)
  const [maps, setMaps] = useState<any>(null)
  const [mapType, setMapType] = useState('supplier')
  const [tallyNames, setTallyNames] = useState<string[]>([])
  const [syncType, setSyncType] = useState('purchase-invoices')
  const [key, setKey] = useState(0)
  useEffect(() => { api.get('/tally/settings').then(setS); api.get('/tally/compatibility').then(setCompat) }, [])
  useEffect(() => { if (tab === 'mappings' && !maps) api.get('/tally/mappings').then(setMaps) }, [tab, maps])
  if (!s) return <Skeleton />
  const F = (k: string, label: string, type = 'text', col = 4) => <div className={`col-md-${col}`} key={k}><label className="form-label">{label}</label><input type={type} className="form-control" value={s[k] ?? ''} onChange={(e) => setS({ ...s, [k]: type === 'number' ? Number(e.target.value) : e.target.value })} /></div>
  const types = ['purchase-invoices', 'sales-invoices', 'purchase-returns', 'sales-returns', 'stock-transfers', 'stock-adjustments', 'supplier-payments', 'customer-payments']
  return (
    <>
      <PageHeader title="Tally integration" subtitle="Tally XML over HTTP (TallyPrime / Tally.ERP 9) with XML & CSV file export fallback" />
      <Tabs active={tab} onChange={setTab} tabs={[{ key: 'connection', label: 'Connection' }, { key: 'mappings', label: 'Mappings' }, { key: 'sync', label: 'Sync & export' }, { key: 'logs', label: 'Sync history' }, { key: 'compat', label: 'Compatibility' }]} />
      {tab === 'connection' && <div className="card"><div className="card-body">
        <div className="row g-3">
          {F('host', 'Tally host / IP')}{F('port', 'Port', 'number', 2)}{F('companyName', 'Company name in Tally', 'text', 6)}
          {F('purchaseLedger', 'Purchase ledger', 'text', 3)}{F('salesLedger', 'Sales ledger', 'text', 3)}{F('cgstLedger', 'CGST ledger', 'text', 2)}{F('sgstLedger', 'SGST ledger', 'text', 2)}{F('igstLedger', 'IGST ledger', 'text', 2)}
          <div className="col-md-3"><div className="form-check form-switch mt-4"><input id="ten" type="checkbox" className="form-check-input" checked={s.isEnabled} onChange={(e) => setS({ ...s, isEnabled: e.target.checked })} /><label htmlFor="ten" className="form-check-label">Integration enabled</label></div></div>
          <div className="col-md-3"><div className="form-check form-switch mt-4"><input id="tas" type="checkbox" className="form-check-input" checked={s.autoSync} onChange={(e) => setS({ ...s, autoSync: e.target.checked })} /><label htmlFor="tas" className="form-check-label">Automatic sync</label></div></div>
          {F('syncIntervalMinutes', 'Sync interval (minutes)', 'number', 3)}
        </div>
        <div className="d-flex gap-2 mt-3">
          {can('tally', 'Edit') && <button className="btn btn-primary" onClick={async () => { try { setS(await api.put('/tally/settings', s)); toast.success('Settings saved') } catch (e) { applyServerErrors(e) } }}>Save</button>}
          {can('tally', 'Edit') && <button className="btn btn-outline-primary" onClick={async () => { const r = await api.post<any>('/tally/test'); setTest(r); setS(await api.get('/tally/settings')) }}>Test connection</button>}
        </div>
        {(test || s.lastTestedAt) && <div className={`alert mt-3 small ${(test?.success ?? s.lastTestSuccess) ? 'alert-success' : 'alert-danger'}`}>
          {test?.message ?? s.lastTestMessage}{s.detectedProduct && <div>Detected: <b>{s.detectedProduct}</b> {s.detectedVersion}</div>}
          {test?.companies?.length > 0 && <div>Companies: {test.companies.join(', ')}</div>}<div className="text-secondary">Last tested {fmtDateTime(s.lastTestedAt)}</div></div>}
      </div></div>}
      {tab === 'mappings' && (!maps ? <Skeleton /> : <div className="card"><div className="card-body">
        <div className="d-flex flex-wrap gap-2 mb-3">
          <select className="form-select w-auto" value={mapType} onChange={(e) => setMapType(e.target.value)}>{Object.keys(maps).map((k) => <option key={k} value={k}>{k === 'stockItem' ? 'Stock items' : k === 'gst' ? 'GST' : k === 'voucher' ? 'Voucher types' : `${k[0].toUpperCase()}${k.slice(1)}s`}</option>)}</select>
          <button className="btn btn-outline-secondary" onClick={async () => { const t = mapType === 'stockItem' ? 'stockitems' : mapType === 'godown' ? 'godowns' : mapType === 'unit' ? 'units' : 'ledgers'; const r = await api.get<any>(`/tally/masters/${t}`); if (r.success) { setTallyNames(r.names); toast.success(`${r.names.length} names fetched from Tally`) } else toast.error(r.message) }}>Fetch names from Tally</button>
          {can('tally', 'Edit') && <button className="btn btn-primary ms-auto" onClick={async () => { await api.put('/tally/mappings', Object.entries(maps).flatMap(([type, rows]: any) => rows.map((r: any) => ({ mappingType: type[0].toUpperCase() + type.slice(1), localId: r.localId, localName: r.localName, tallyName: r.tallyName })))); toast.success('Mappings saved') }}>Save mappings</button>}
        </div>
        <datalist id="tally-names">{tallyNames.map((n) => <option key={n} value={n} />)}</datalist>
        <table className="table table-sm"><thead><tr><th>Local</th><th>Tally name</th></tr></thead><tbody>
          {(maps[mapType] ?? []).map((r: any, i: number) => <tr key={i}><td className="small">{r.localName}</td><td><input list="tally-names" className="form-control form-control-sm" value={r.tallyName} onChange={(e) => setMaps({ ...maps, [mapType]: maps[mapType].map((x: any, j: number) => j === i ? { ...x, tallyName: e.target.value } : x) })} /></td></tr>)}
        </tbody></table>
      </div></div>)}
      {tab === 'sync' && <div className="card"><div className="card-body">
        <div className="row g-2 align-items-end">
          <div className="col-md-4"><label className="form-label">Voucher type</label><select className="form-select" value={syncType} onChange={(e) => setSyncType(e.target.value)}>{types.map((t) => <option key={t} value={t}>{t}</option>)}</select></div>
          <div className="col-md-8 d-flex flex-wrap gap-2">
            {can('tally', 'Add') && <button className="btn btn-primary" onClick={async () => { try { const r = await api.post<any>('/tally/sync', { type: syncType, force: false }); toast.info(`Exported ${r.exported}, failed ${r.failed}, skipped (already synced) ${r.skipped}`); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Sync now (push to Tally)</button>}
            {can('tally', 'Export') && <><button className="btn btn-outline-secondary" onClick={() => api.download('/tally/export', { params: { type: syncType, format: 'xml' } })}>Download Tally XML</button><button className="btn btn-outline-secondary" onClick={() => api.download('/tally/export', { params: { type: syncType, format: 'csv' } })}>Download CSV</button></>}
          </div>
        </div>
        <p className="small text-secondary mt-3 mb-0">Successfully exported documents are skipped on later syncs (duplicate prevention); each voucher carries REMOTEID = document id. Manual import: Gateway of Tally › Import › Vouchers › select the downloaded XML.</p>
      </div></div>}
      {tab === 'logs' && <DataTable endpoint="/tally/logs" refreshKey={key} columns={[{ key: 'createdAt', label: 'Time', render: (r) => fmtDateTime(r.createdAt) }, { key: 'documentType', label: 'Type' }, { key: 'documentNumber', label: 'Document' }, { key: 'success', label: 'Result', render: (r) => r.success ? <span className="text-success">Success</span> : <span className="text-danger">{r.error}</span> }, { key: 'isManual', label: 'Mode', render: (r) => r.isManual ? 'Manual' : 'Automatic' }]} />}
      {tab === 'compat' && compat && <div className="card"><div className="card-body">
        <p><b>Protocol:</b> {compat.protocol}</p>
        <table className="table table-sm"><thead><tr><th>Product</th><th>Method</th><th>Status</th></tr></thead><tbody>{compat.adapters.map((a: any, i: number) => <tr key={i}><td>{a.product}</td><td>{a.method}</td><td className="small">{a.status}</td></tr>)}</tbody></table>
        <div className="alert alert-warning small mb-0">{compat.note}</div>
      </div></div>}
    </>
  )
}
