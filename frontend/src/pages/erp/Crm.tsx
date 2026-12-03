import { useEffect, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { toast } from '../../utils/notify'
import { Plus } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DynamicForm, EntitySelect, applyServerErrors, type FieldDef } from '../../components/forms'
import { Modal, PageHeader, Skeleton, StatCard, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney } from '../../utils/format'
import { MasterPage } from '../inventory/MasterPage'
import { ACTIVITY_TYPES, ERP_MASTERS } from './erpMasters'

const STAGES = ['Prospecting', 'Qualification', 'Proposal', 'Negotiation', 'Won', 'Lost']

/** Activity timeline + quick log form for a lead / opportunity. */
function Activities({ entityType, entityId }: { entityType: string; entityId: string }) {
  const [rows, setRows] = useState<any[]>([])
  const [f, setF] = useState<any>({ activityType: 'Call', subject: '', nextFollowUpAt: '' })
  const load = () => api.get<any[]>(`/crm/activities/${entityType}/${entityId}`).then(setRows).catch(() => {})
  useEffect(() => { load() }, [entityId]) // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <div>
      <h6>Activities & follow-ups</h6>
      <div className="d-flex flex-wrap gap-2 mb-2">
        <select className="form-select form-select-sm w-auto" value={f.activityType} onChange={(e) => setF({ ...f, activityType: e.target.value })}>{ACTIVITY_TYPES.map((t) => <option key={t}>{t}</option>)}</select>
        <input className="form-control form-control-sm" style={{ maxWidth: 260 }} placeholder="Subject / outcome" value={f.subject} onChange={(e) => setF({ ...f, subject: e.target.value })} />
        <input type="date" className="form-control form-control-sm w-auto" title="Next follow-up" value={f.nextFollowUpAt} onChange={(e) => setF({ ...f, nextFollowUpAt: e.target.value })} />
        <button className="btn btn-sm btn-outline-primary" disabled={!f.subject} onClick={async () => {
          try { await api.post('/masters/crm-activities', { entityType, entityId, activityType: f.activityType, subject: f.subject, activityDate: new Date().toISOString(), nextFollowUpAt: f.nextFollowUpAt ? new Date(f.nextFollowUpAt).toISOString() : null, isDone: true }); setF({ ...f, subject: '', nextFollowUpAt: '' }); load() } catch (e) { applyServerErrors(e) }
        }}>Log activity</button>
      </div>
      <ul className="list-group list-group-flush small" style={{ maxHeight: 240, overflow: 'auto' }}>
        {rows.length === 0 && <li className="list-group-item text-secondary">No activities yet.</li>}
        {rows.map((a) => <li key={a.id} className="list-group-item"><b>{a.activityType}</b> · {a.subject} <span className="text-secondary">· {fmtDateTime(a.activityDate)}{a.nextFollowUpAt && ` · next ${fmtDate(a.nextFollowUpAt)}`}</span>{a.notes && <div className="text-secondary">{a.notes}</div>}</li>)}
      </ul>
    </div>
  )
}

export function LeadsPage() {
  const { can } = useAuth()
  const confirm = useConfirm()
  const navigate = useNavigate()
  const cfg = {
    ...ERP_MASTERS.leads,
    detail: (r: any) => <Activities entityType="Lead" entityId={r.id} />,
    rowActions: (r: any, reload: () => void) => <>
      {!['Converted', 'Lost'].includes(r.status) && can('crm-leads', 'Edit') && <button className="btn btn-sm btn-success" onClick={async () => {
        const c = await confirm({ title: `Convert ${r.name}`, message: 'Creates a customer and an opportunity (qualification stage). Activity history stays on the lead.', input: { label: 'Expected deal value (optional)' }, confirmText: 'Convert', variant: 'success' })
        if (!c.ok) return
        try { const res = await api.post<any>(`/crm/leads/${r.id}/convert`, { createOpportunity: true, expectedValue: c.value ? Number(c.value) : null }); toast.success(`Customer ${res.customerCode} and opportunity ${res.opportunityNumber} created`); reload(); navigate('/app/crm/opportunities') } catch (e) { applyServerErrors(e) }
      }}>Convert</button>}
      {['New', 'Contacted'].includes(r.status) && can('crm-leads', 'Edit') && <button className="btn btn-sm btn-outline-success" onClick={async () => { try { await api.post(`/crm/leads/${r.id}/status`, { status: 'Qualified' }); reload() } catch (e) { applyServerErrors(e) } }}>Qualify</button>}
      {!['Converted', 'Lost'].includes(r.status) && can('crm-leads', 'Edit') && <button className="btn btn-sm btn-outline-secondary" onClick={async () => { const c = await confirm({ message: 'Mark lead as lost?', input: { label: 'Reason', required: true }, variant: 'danger' }); if (c.ok) { try { await api.post(`/crm/leads/${r.id}/status`, { status: 'Lost', lostReason: c.value }); reload() } catch (e) { applyServerErrors(e) } } }}>Lost</button>}
    </>,
  }
  return <MasterPage cfg={cfg} />
}

export function ActivitiesPage() { return <MasterPage cfg={ERP_MASTERS['crm-activities']} /> }

const OPP_FIELDS: FieldDef[] = [
  { name: 'name', label: 'Opportunity', required: true, col: 8 }, { name: 'customerId', label: 'Customer', type: 'entity', resource: 'customers', col: 4 },
  { name: 'expectedValue', label: 'Expected value', type: 'number', min: 0, col: 4 }, { name: 'expectedCloseDate', label: 'Expected close', type: 'date', col: 4 },
  { name: 'ownerUserId', label: 'Owner', type: 'entity', resource: '/tasks/users', labelKey: 'fullName', col: 4 }, { name: 'notes', label: 'Notes', type: 'textarea', col: 12 },
]

export function OpportunitiesPage() {
  const { can } = useAuth()
  const confirm = useConfirm()
  const [p, setP] = useState<any>(null)
  const [edit, setEdit] = useState<any>(null)
  const [quote, setQuote] = useState<any>(null)
  const load = () => api.get('/crm/pipeline').then(setP).catch(applyServerErrors)
  useEffect(() => { load() }, [])
  const stage = async (o: any, s: string) => {
    let lostReason: string | undefined
    if (s === 'Lost') { const c = await confirm({ message: `Mark ${o.number} as lost?`, input: { label: 'Reason', required: true }, variant: 'danger' }); if (!c.ok) return; lostReason = c.value }
    try { await api.post(`/crm/opportunities/${o.id}/stage`, { stage: s, lostReason }); load() } catch (e) { applyServerErrors(e) }
  }
  if (!p) return <Skeleton rows={8} />
  return (
    <>
      <PageHeader title="Opportunities pipeline" subtitle="Prospecting → qualification → proposal (quotation) → negotiation → won (sales order) / lost"
        actions={can('crm-opportunities', 'Add') && <button className="btn btn-primary" onClick={() => setEdit({ expectedValue: 0 })}><Plus size={16} /> New opportunity</button>} />
      <div className="row g-3 mb-3">
        <div className="col-6 col-md-3"><StatCard label="Open pipeline" value={fmtMoney(p.stages.filter((s: any) => !['Won', 'Lost'].includes(s.stage)).reduce((a: number, s: any) => a + s.value, 0))} icon="Target" /></div>
        <div className="col-6 col-md-3"><StatCard label="Weighted forecast" value={fmtMoney(p.stages.filter((s: any) => !['Won', 'Lost'].includes(s.stage)).reduce((a: number, s: any) => a + s.weighted, 0))} icon="TrendingDown" /></div>
        <div className="col-6 col-md-3"><StatCard label="Won value" value={fmtMoney(p.wonValue)} icon="Award" /></div>
        <div className="col-6 col-md-3"><StatCard label="Win rate" value={`${p.winRate}%`} icon="BarChart3" /></div>
      </div>
      {p.dueFollowUps.length > 0 && <div className="alert alert-warning small"><b>Follow-ups due:</b> {p.dueFollowUps.map((l: any) => <span key={l.id} className="me-3">{l.number} {l.name} ({fmtDate(l.nextFollowUpAt)})</span>)} <Link to="/app/crm/leads">Open leads</Link></div>}
      <div className="d-flex gap-3 overflow-auto pb-2 kanban">
        {p.stages.map((s: any) => <div key={s.stage} className="flex-shrink-0" style={{ width: 260 }}>
          <div className="d-flex justify-content-between small fw-semibold mb-2"><span>{s.stage} <span className="badge text-bg-secondary">{s.count}</span></span><span>{fmtMoney(s.value)}</span></div>
          {s.items.map((o: any) => <div key={o.id} className="card mb-2 shadow-sm"><div className="card-body p-2 small">
            <div className="fw-semibold">{o.name}</div>
            <div className="text-secondary">{o.number} · {o.customer ?? 'No customer'}</div>
            <div>{fmtMoney(o.expectedValue)} · {o.probability}%{o.expectedCloseDate && ` · close ${fmtDate(o.expectedCloseDate)}`}</div>
            {o.salesQuotationId && <Link to={`/app/documents/sales-quotations/${o.salesQuotationId}`}>Quotation</Link>} {o.salesOrderId && <Link to={`/app/documents/sales-orders/${o.salesOrderId}`}>Sales order</Link>}
            {!['Won', 'Lost'].includes(o.stage ?? s.stage) && can('crm-opportunities', 'Edit') && <div className="d-flex flex-wrap gap-1 mt-1">
              <select className="form-select form-select-sm" value="" onChange={(e) => e.target.value && stage(o, e.target.value)}><option value="">Move to…</option>{STAGES.filter((x) => x !== s.stage).map((x) => <option key={x}>{x}</option>)}</select>
              {!o.salesQuotationId && can('sales-quotations', 'Add') && <button className="btn btn-sm btn-outline-primary w-100" onClick={() => setQuote({ id: o.id, lines: [{ productId: null, quantity: 1, rate: 0 }] })}>Create quotation</button>}
            </div>}
          </div></div>)}
        </div>)}
      </div>
      <Modal show={!!edit} title="New opportunity" size="lg" onClose={() => setEdit(null)}>
        {edit && <DynamicForm fields={OPP_FIELDS} initial={edit} onCancel={() => setEdit(null)} onSubmit={async (v) => { await api.post('/masters/opportunities', v); toast.success('Opportunity created'); setEdit(null); load() }} />}
      </Modal>
      <Modal show={!!quote} title="Quotation for opportunity" size="lg" onClose={() => setQuote(null)} footer={<><button className="btn btn-light" onClick={() => setQuote(null)}>Cancel</button>
        <button className="btn btn-primary" onClick={async () => { try { const r = await api.post<any>(`/crm/opportunities/${quote.id}/quotation`, quote.lines.filter((l: any) => l.productId)); toast.success('Draft quotation created'); setQuote(null); load(); window.open(`/app/documents/sales-quotations/${r.id}`, '_self') } catch (e) { applyServerErrors(e) } }}>Create draft quotation</button></>}>
        {quote && <>{quote.lines.map((l: any, i: number) => <div key={i} className="d-flex gap-2 mb-2">
          <div className="flex-grow-1"><EntitySelect resource="products" value={l.productId} onChange={(v, row) => setQuote({ ...quote, lines: quote.lines.map((x: any, j: number) => j === i ? { ...x, productId: v, rate: row?.sellingPrice ?? x.rate } : x) })} /></div>
          <input type="number" className="form-control" style={{ width: 90 }} value={l.quantity} onChange={(e) => setQuote({ ...quote, lines: quote.lines.map((x: any, j: number) => j === i ? { ...x, quantity: Number(e.target.value) } : x) })} />
          <input type="number" className="form-control" style={{ width: 120 }} value={l.rate} onChange={(e) => setQuote({ ...quote, lines: quote.lines.map((x: any, j: number) => j === i ? { ...x, rate: Number(e.target.value) } : x) })} />
        </div>)}<button className="btn btn-sm btn-light" onClick={() => setQuote({ ...quote, lines: [...quote.lines, { productId: null, quantity: 1, rate: 0 }] })}>+ Product</button></>}
      </Modal>
    </>
  )
}
