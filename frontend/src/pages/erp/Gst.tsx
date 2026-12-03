import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from '../../utils/notify'
import { FileJson, Send } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { applyServerErrors } from '../../components/forms'
import { KeyValue, Modal, PageHeader, Skeleton, StatCard, StatusBadge, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney, today } from '../../utils/format'

const EINVOICE_TYPES = ['sales-invoices', 'sales-returns']
const EWAY_TYPES = ['sales-invoices', 'delivery-challans', 'purchase-returns']
export const gstApplicable = (type: string) => EINVOICE_TYPES.includes(type) || EWAY_TYPES.includes(type)

/** E-invoice (IRN) and e-way bill actions shown on a posted document. */
export function GstPanel({ type, id, doc }: { type: string; id: string; doc: any }) {
  const { can } = useAuth()
  const confirm = useConfirm()
  const [s, setS] = useState<any>(null)
  const [irnForm, setIrnForm] = useState<any>(null)
  const [ewb, setEwb] = useState<any>(null)
  const load = () => api.get(`/gst/${type}/${id}`).then(setS).catch(() => setS(null))
  useEffect(() => { load() }, [type, id]) // eslint-disable-line react-hooks/exhaustive-deps
  if (!s || !can('gst-compliance')) return null
  const act = async (fn: () => Promise<any>, msg: string) => { try { await fn(); toast.success(msg); load() } catch (e) { applyServerErrors(e) } }
  const gsp = s.mode === 'Gsp'
  const e = s.einvoice, w = s.ewaybill
  const ewbBody = () => ({ ...ewb, transDocDate: ewb.transDocDate ? new Date(ewb.transDocDate).toISOString() : null, distanceKm: Number(ewb.distanceKm) })
  return (
    <div className="card mb-3 border-primary-subtle"><div className="card-header bg-transparent fw-semibold d-flex align-items-center gap-2">GST compliance <span className="badge text-bg-light border">{gsp ? 'GSP API mode' : 'Manual / JSON mode'}</span>
      <span className="ms-auto small text-secondary">Place of supply {doc.placeOfSupplyCode ?? '–'} · {doc.isInterState ? 'Inter-state (IGST)' : 'Intra-state (CGST + SGST)'}</span></div>
      <div className="card-body row g-3">
        {s.einvoiceApplicable && <div className="col-md-6">
          <h6>E-invoice (IRN)</h6>
          {e?.status === 'Generated' ? <>
            <KeyValue items={[['Status', <StatusBadge status="Generated" />], ['IRN', <span className="font-monospace small text-break">{e.irn}</span>], ['Ack no.', e.ackNo], ['Ack date', fmtDateTime(e.ackDate)]]} />
            {can('gst-compliance', 'Delete') && <button className="btn btn-sm btn-outline-danger mt-2" onClick={async () => { const c = await confirm({ message: 'Cancel the IRN (allowed within 24 hours on the IRP)?', input: { label: 'Reason', required: true }, variant: 'danger' }); if (c.ok) act(() => api.post(`/gst/${type}/${id}/irn/cancel`, { reason: c.value }), 'IRN cancelled') }}>Cancel IRN</button>}
          </> : <>
            <div className="small text-secondary mb-2">{e?.status === 'Cancelled' ? 'IRN cancelled.' : e?.status === 'Failed' ? `Last attempt failed: ${e.error}` : 'No IRN yet. B2B invoices of e-invoice-enabled taxpayers need an IRN before delivery.'}</div>
            <div className="d-flex flex-wrap gap-2">
              <button className="btn btn-sm btn-outline-secondary" onClick={() => api.download(`/gst/${type}/${id}/einvoice-json`).catch(applyServerErrors)}><FileJson size={14} /> Download e-invoice JSON</button>
              {gsp && can('gst-compliance', 'Add') && <button className="btn btn-sm btn-primary" onClick={() => act(() => api.post(`/gst/${type}/${id}/irn`), 'IRN generated')}><Send size={14} /> Generate IRN via GSP</button>}
              {can('gst-compliance', 'Add') && <button className="btn btn-sm btn-outline-primary" onClick={() => setIrnForm({ irn: '', ackNo: '', ackDate: today() })}>Record IRN manually</button>}
            </div>
          </>}
        </div>}
        {s.ewaybillApplicable && <div className="col-md-6">
          <h6>E-way bill</h6>
          {w?.status === 'Generated' ? <>
            <KeyValue items={[['EWB no.', <b>{w.ewbNo}</b>], ['Generated', fmtDateTime(w.ewbDate)], ['Valid up to', fmtDateTime(w.validUpto)], ['Vehicle', w.vehicleNo ?? '–'], ['Distance', `${w.distanceKm} km`]]} />
            {can('gst-compliance', 'Edit') && <button className="btn btn-sm btn-outline-secondary mt-2 me-2" onClick={async () => { const c = await confirm({ message: 'New vehicle number (Part-B update)', input: { label: 'Vehicle no.', required: true } }); if (c.ok) act(() => api.post(`/gst/${type}/${id}/ewaybill/vehicle`, { vehicleNo: c.value, reason: 'Transhipment' }), 'Vehicle updated') }}>Update vehicle</button>}
            {can('gst-compliance', 'Delete') && <button className="btn btn-sm btn-outline-danger mt-2" onClick={async () => { const c = await confirm({ message: 'Cancel the e-way bill (allowed within 24 hours)?', input: { label: 'Reason', required: true }, variant: 'danger' }); if (c.ok) act(() => api.post(`/gst/${type}/${id}/ewaybill/cancel`, { reason: c.value }), 'E-way bill cancelled') }}>Cancel EWB</button>}
          </> : <>
            <div className="small text-secondary mb-2">{doc.grandTotal >= s.ewayBillThreshold ? `Consignment value ${fmtMoney(doc.grandTotal)} ≥ ${fmtMoney(s.ewayBillThreshold)} – an e-way bill is required before movement.` : `Below the ${fmtMoney(s.ewayBillThreshold)} threshold – optional.`}</div>
            {can('gst-compliance', 'Add') && <button className="btn btn-sm btn-primary" onClick={() => setEwb({ distanceKm: 100, transMode: '1', vehicleType: 'R', vehicleNo: doc.vehicleNo ?? '', transporterName: doc.transporter ?? '', mode: gsp ? 'gsp' : 'manual', ewbNo: '' })}>Create e-way bill</button>}
          </>}
        </div>}
      </div>
      <Modal show={!!irnForm} title="Record IRN generated on the IRP" onClose={() => setIrnForm(null)} footer={<><button className="btn btn-light" onClick={() => setIrnForm(null)}>Cancel</button>
        <button className="btn btn-primary" onClick={async () => { await act(() => api.post(`/gst/${type}/${id}/irn/manual`, { ...irnForm, ackDate: irnForm.ackDate ? new Date(irnForm.ackDate).toISOString() : null }), 'IRN recorded'); setIrnForm(null) }}>Save</button></>}>
        {irnForm && <div className="row g-2">
          <div className="col-12"><label className="form-label">IRN (64 characters)</label><input className="form-control font-monospace" value={irnForm.irn} onChange={(e) => setIrnForm({ ...irnForm, irn: e.target.value })} /></div>
          <div className="col-6"><label className="form-label">Ack no.</label><input className="form-control" value={irnForm.ackNo} onChange={(e) => setIrnForm({ ...irnForm, ackNo: e.target.value })} /></div>
          <div className="col-6"><label className="form-label">Ack date</label><input type="date" className="form-control" value={irnForm.ackDate} onChange={(e) => setIrnForm({ ...irnForm, ackDate: e.target.value })} /></div>
          <div className="col-12"><label className="form-label">Signed QR code (optional)</label><textarea className="form-control font-monospace small" rows={2} value={irnForm.signedQrCode ?? ''} onChange={(e) => setIrnForm({ ...irnForm, signedQrCode: e.target.value })} /></div>
        </div>}
      </Modal>
      <Modal show={!!ewb} title="E-way bill – Part A / Part B" size="lg" onClose={() => setEwb(null)} footer={<>
        <button className="btn btn-light me-auto" onClick={() => setEwb(null)}>Cancel</button>
        <button className="btn btn-outline-secondary" onClick={() => api.download(`/gst/${type}/${id}/ewaybill-json`, { method: 'post', body: ewbBody() }).catch(applyServerErrors)}><FileJson size={14} /> Download JSON</button>
        {gsp && <button className="btn btn-primary" onClick={async () => { await act(() => api.post(`/gst/${type}/${id}/ewaybill`, ewbBody()), 'E-way bill generated'); setEwb(null) }}>Generate via GSP</button>}
        <button className="btn btn-success" disabled={!/^\d{12}$/.test(ewb?.ewbNo ?? '')} onClick={async () => { await act(() => api.post(`/gst/${type}/${id}/ewaybill/manual`, { ewbNo: ewb.ewbNo, ewbDate: new Date().toISOString(), transport: ewbBody() }), 'E-way bill recorded'); setEwb(null) }}>Record EWB no.</button></>}>
        {ewb && <div className="row g-2">
          <div className="col-md-3"><label className="form-label">Distance (km)</label><input type="number" className="form-control" value={ewb.distanceKm} onChange={(e) => setEwb({ ...ewb, distanceKm: e.target.value })} /></div>
          <div className="col-md-3"><label className="form-label">Mode</label><select className="form-select" value={ewb.transMode} onChange={(e) => setEwb({ ...ewb, transMode: e.target.value })}><option value="1">Road</option><option value="2">Rail</option><option value="3">Air</option><option value="4">Ship</option></select></div>
          <div className="col-md-3"><label className="form-label">Vehicle no.</label><input className="form-control" placeholder="MH12AB1234" value={ewb.vehicleNo} onChange={(e) => setEwb({ ...ewb, vehicleNo: e.target.value.toUpperCase() })} /></div>
          <div className="col-md-3"><label className="form-label">Vehicle type</label><select className="form-select" value={ewb.vehicleType} onChange={(e) => setEwb({ ...ewb, vehicleType: e.target.value })}><option value="R">Regular</option><option value="O">Over-dimensional</option></select></div>
          <div className="col-md-4"><label className="form-label">Transporter GSTIN / ID</label><input className="form-control" value={ewb.transporterId ?? ''} onChange={(e) => setEwb({ ...ewb, transporterId: e.target.value.toUpperCase() })} /></div>
          <div className="col-md-4"><label className="form-label">Transporter name</label><input className="form-control" value={ewb.transporterName ?? ''} onChange={(e) => setEwb({ ...ewb, transporterName: e.target.value })} /></div>
          <div className="col-md-2"><label className="form-label">LR / doc no.</label><input className="form-control" value={ewb.transDocNo ?? ''} onChange={(e) => setEwb({ ...ewb, transDocNo: e.target.value })} /></div>
          <div className="col-md-2"><label className="form-label">LR date</label><input type="date" className="form-control" value={ewb.transDocDate ?? ''} onChange={(e) => setEwb({ ...ewb, transDocDate: e.target.value })} /></div>
          <div className="col-12"><hr /><label className="form-label">Already generated on the portal? Enter the 12-digit EWB number</label><input className="form-control font-monospace" value={ewb.ewbNo} onChange={(e) => setEwb({ ...ewb, ewbNo: e.target.value.replace(/\D/g, '').slice(0, 12) })} /></div>
        </div>}
      </Modal>
    </div>
  )
}

export function GstDashboardPage() {
  const [d, setD] = useState<any>(null)
  useEffect(() => { api.get('/gst/dashboard').then(setD).catch(applyServerErrors) }, [])
  if (!d) return <Skeleton rows={8} />
  return (
    <>
      <PageHeader title="E-invoice & e-way bill" subtitle={<>Last 30 days of posted sales invoices · mode <b>{d.mode === 'Gsp' ? 'GSP API' : 'Manual (JSON download / portal entry)'}</b> · <Link to="/app/reports">GSTR-1 / GSTR-3B / HSN reports</Link></>} />
      <div className="row g-3 mb-3">
        <div className="col-6 col-md-3"><StatCard label="Invoices" value={d.summary.invoices} icon="ReceiptText" /></div>
        <div className="col-6 col-md-3"><StatCard label="IRN pending (B2B)" value={d.summary.einvoicePending} icon="FileCheck" tone={d.summary.einvoicePending ? 'warning' : undefined} /></div>
        <div className="col-6 col-md-3"><StatCard label="IRN generated" value={d.summary.einvoiceGenerated} icon="BadgeCheck" /></div>
        <div className="col-6 col-md-3"><StatCard label="E-way bills pending" value={d.summary.ewayPending} icon="Truck" tone={d.summary.ewayPending ? 'warning' : undefined} /></div>
      </div>
      <div className="card"><div className="table-responsive"><table className="table table-sm table-hover mb-0 table-cards">
        <thead><tr><th>Invoice</th><th>Date</th><th>Customer</th><th>GSTIN</th><th className="text-end">Value</th><th>Tax</th><th>E-invoice</th><th>E-way bill</th></tr></thead>
        <tbody>{d.rows.length === 0 && <tr><td colSpan={8} className="text-center text-secondary py-4">No posted invoices in the period.</td></tr>}
          {d.rows.map((r: any) => <tr key={r.id}>
            <td data-label="Invoice"><Link to={`/app/documents/sales-invoices/${r.id}`}>{r.number}</Link></td><td data-label="Date">{fmtDate(r.documentDate)}</td><td data-label="Customer">{r.customer}</td><td data-label="GSTIN" className="small font-monospace">{r.customerGstin ?? 'B2C'}</td>
            <td data-label="Value" className="text-end">{fmtMoney(r.grandTotal)}</td><td data-label="Tax" className="small">{r.isInterState ? `IGST ${fmtMoney(r.igstTotal)}` : `CGST ${fmtMoney(r.cgstTotal)} + SGST ${fmtMoney(r.sgstTotal)}`}</td>
            <td data-label="E-invoice">{r.einvoiceRequired ? <StatusBadge status={r.einvoiceStatus} /> : <span className="small text-secondary">N/A (B2C)</span>}</td>
            <td data-label="E-way bill">{r.ewayRequired || r.ewbNo ? <>{r.ewbNo ? <span className="font-monospace small">{r.ewbNo}</span> : <StatusBadge status={r.ewayStatus} />}</> : <span className="small text-secondary">Below threshold</span>}</td>
          </tr>)}</tbody></table></div></div>
    </>
  )
}

export function GstSettingsPage() {
  const { can } = useAuth()
  const [s, setS] = useState<any>(null)
  const load = () => api.get('/gst/settings').then((x: any) => setS({ ...x, clientSecret: '', apiPassword: '' })).catch(applyServerErrors)
  useEffect(() => { load() }, [])
  if (!s) return <Skeleton rows={6} />
  const save = async () => { try { await api.put('/gst/settings', s); toast.success('Saved'); load() } catch (e) { applyServerErrors(e) } }
  return (
    <>
      <PageHeader title="GST portal settings" subtitle="Manual mode works without any credentials (download JSON, upload on the IRP / EWB portal and record the numbers). GSP mode calls your GST Suvidha Provider's API." />
      <div className="card mb-3"><div className="card-body">
        <KeyValue items={[['Organisation GSTIN', s.organisationGstin ?? <span className="text-danger">Not set – add it in Organisation settings</span>], ['State', `${s.organisationState ?? '–'} (${s.stateCode ?? '–'})`], ['Last connection test', s.lastTestedAt ? `${fmtDateTime(s.lastTestedAt)} – ${s.lastTestMessage}` : 'Never']]} />
      </div></div>
      <div className="card"><div className="card-body row g-3">
        <div className="col-md-4"><label className="form-label">Mode</label><select className="form-select" value={s.mode} onChange={(e) => setS({ ...s, mode: e.target.value })}><option value="Manual">Manual (JSON / portal)</option><option value="Gsp">GSP API</option></select></div>
        <div className="col-md-4"><div className="form-check form-switch mt-4"><input id="ei" type="checkbox" className="form-check-input" checked={s.eInvoiceEnabled} onChange={(e) => setS({ ...s, eInvoiceEnabled: e.target.checked })} /><label htmlFor="ei" className="form-check-label">E-invoicing applicable</label></div></div>
        <div className="col-md-4"><div className="form-check form-switch mt-4"><input id="ew" type="checkbox" className="form-check-input" checked={s.ewayBillEnabled} onChange={(e) => setS({ ...s, ewayBillEnabled: e.target.checked })} /><label htmlFor="ew" className="form-check-label">E-way bill applicable</label></div></div>
        <div className="col-md-4"><label className="form-label">E-way bill threshold (₹)</label><input type="number" className="form-control" value={s.ewayBillThreshold} onChange={(e) => setS({ ...s, ewayBillThreshold: Number(e.target.value) })} /></div>
        {s.mode === 'Gsp' && <>
          <div className="col-md-8"><label className="form-label">GSP API base URL</label><input className="form-control" placeholder="https://gsp.example.com/api" value={s.gspBaseUrl ?? ''} onChange={(e) => setS({ ...s, gspBaseUrl: e.target.value })} /></div>
          <div className="col-md-6"><label className="form-label">Client ID</label><input className="form-control" value={s.clientId ?? ''} onChange={(e) => setS({ ...s, clientId: e.target.value })} /></div>
          <div className="col-md-6"><label className="form-label">Client secret {s.clientSecretConfigured && <span className="badge text-bg-success">saved</span>}</label><input type="password" className="form-control" placeholder={s.clientSecretConfigured ? 'Leave blank to keep' : ''} value={s.clientSecret} onChange={(e) => setS({ ...s, clientSecret: e.target.value })} /></div>
          <div className="col-md-6"><label className="form-label">API username</label><input className="form-control" value={s.apiUsername ?? ''} onChange={(e) => setS({ ...s, apiUsername: e.target.value })} /></div>
          <div className="col-md-6"><label className="form-label">API password {s.apiPasswordConfigured && <span className="badge text-bg-success">saved</span>}</label><input type="password" className="form-control" placeholder={s.apiPasswordConfigured ? 'Leave blank to keep' : ''} value={s.apiPassword} onChange={(e) => setS({ ...s, apiPassword: e.target.value })} /></div>
          <div className="col-12 small text-secondary">Secrets are encrypted at rest and never returned to the browser.</div>
        </>}
        {can('gst-settings', 'Edit') && <div className="col-12 d-flex gap-2"><button className="btn btn-primary" onClick={save}>Save</button>
          <button className="btn btn-outline-secondary" onClick={async () => { try { const r = await api.post<any>('/gst/settings/test'); r.success ? toast.success(r.message) : toast.error(r.message); load() } catch (e) { applyServerErrors(e) } }}>Test connection</button></div>}
      </div></div>
    </>
  )
}
