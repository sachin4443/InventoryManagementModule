import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { toast } from '../../utils/notify'
import { FileDown, Plus, Trash2 } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { EntitySelect, applyServerErrors } from '../../components/forms'
import { KeyValue, Modal, PageHeader, Skeleton, StatusBadge, useConfirm } from '../../components/ui'
import { fmtDate, fmtMoney, fmtNumber, today } from '../../utils/format'
import { MasterPage } from '../inventory/MasterPage'
import { ERP_MASTERS } from './erpMasters'

// ---------------- Third-party work orders ----------------
export function SubcontractingPage() {
  const { can } = useAuth()
  const confirm = useConfirm()
  const [key, setKey] = useState(0)
  const [form, setForm] = useState<any>(null)
  const [view, setView] = useState<any>(null)
  const [receive, setReceive] = useState<any>(null)
  const reload = () => setKey((k) => k + 1)
  const open = async (id: string) => setView(await api.get(`/subcontracting/${id}`))
  const act = async (fn: () => Promise<any>, msg: string) => { try { const r = await fn(); toast.success(msg); reload(); if (view) await open(view.order.id); return r } catch (e) { applyServerErrors(e) } }
  const m = 'subcontract-orders'
  return (
    <>
      <PageHeader title="Third-party work orders (job work)" subtitle="Send material to a job worker on a challan → receive finished goods (materials consumed at the job worker, output valued at material + job-work charge) → bill the job-work charges → ITC-04"
        actions={can(m, 'Add') && <button className="btn btn-primary" onClick={() => setForm({ plannedQuantity: 1, serviceRate: 0, dueDate: today(), materials: [] })}><Plus size={16} /> New work order</button>} />
      <DataTable endpoint="/subcontracting" refreshKey={key} onRowClick={(r) => open(r.id)} columns={[
        { key: 'number', label: 'Order' }, { key: 'orderDate', label: 'Date', render: (r) => fmtDate(r.orderDate) }, { key: 'supplier', label: 'Job worker', render: (r) => r.supplier?.name },
        { key: 'product', label: 'Product', render: (r) => r.product?.name }, { key: 'plannedQuantity', label: 'Planned', render: (r) => fmtNumber(r.plannedQuantity) }, { key: 'receivedQuantity', label: 'Received', render: (r) => fmtNumber(r.receivedQuantity) },
        { key: 'serviceRate', label: 'Rate', render: (r) => fmtMoney(r.serviceRate) }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
      ]} />
      <Modal show={!!form} title="New third-party work order" size="lg" onClose={() => setForm(null)} footer={<><button className="btn btn-light" onClick={() => setForm(null)}>Cancel</button>
        <button className="btn btn-primary" onClick={async () => { const r = await act(() => api.post('/subcontracting', { ...form, dueDate: form.dueDate ? new Date(form.dueDate).toISOString() : null }), 'Work order created'); if (r) { setForm(null); open(r.id) } }}>Create</button></>}>
        {form && <div className="row g-2">
          <div className="col-md-6"><label className="form-label">Job worker (supplier) *</label><EntitySelect resource="suppliers" value={form.supplierId} onChange={(v) => setForm({ ...form, supplierId: v })} /></div>
          <div className="col-md-6"><label className="form-label">Our warehouse (send from / receive into) *</label><EntitySelect resource="warehouses" value={form.warehouseId} onChange={(v) => setForm({ ...form, warehouseId: v })} /></div>
          <div className="col-md-6"><label className="form-label">Bill of materials</label><EntitySelect resource="/production/boms" value={form.billOfMaterialId} onChange={(v, row) => setForm({ ...form, billOfMaterialId: v, productId: row?.productId ?? form.productId })} /></div>
          <div className="col-md-6"><label className="form-label">Finished product *</label><EntitySelect resource="products" value={form.productId} onChange={(v) => setForm({ ...form, productId: v })} /></div>
          <div className="col-md-4"><label className="form-label">Quantity</label><input type="number" className="form-control" value={form.plannedQuantity} onChange={(e) => setForm({ ...form, plannedQuantity: Number(e.target.value) })} /></div>
          <div className="col-md-4"><label className="form-label">Job-work rate / unit</label><input type="number" className="form-control" value={form.serviceRate} onChange={(e) => setForm({ ...form, serviceRate: Number(e.target.value) })} /></div>
          <div className="col-md-4"><label className="form-label">Due date</label><input type="date" className="form-control" value={form.dueDate} onChange={(e) => setForm({ ...form, dueDate: e.target.value })} /></div>
          {!form.billOfMaterialId && <div className="col-12"><h6 className="mt-2">Material to send (per unit of output)</h6>
            {form.materials.map((x: any, i: number) => <div key={i} className="d-flex gap-2 mb-2"><div className="flex-grow-1"><EntitySelect resource="products" value={x.productId} onChange={(v) => setForm({ ...form, materials: form.materials.map((y: any, j: number) => j === i ? { ...y, productId: v } : y) })} /></div>
              <input type="number" className="form-control" style={{ width: 120 }} value={x.quantityPerUnit} onChange={(e) => setForm({ ...form, materials: form.materials.map((y: any, j: number) => j === i ? { ...y, quantityPerUnit: Number(e.target.value) } : y) })} />
              <button className="btn btn-link text-danger" onClick={() => setForm({ ...form, materials: form.materials.filter((_: any, j: number) => j !== i) })}><Trash2 size={14} /></button></div>)}
            <button className="btn btn-sm btn-light" onClick={() => setForm({ ...form, materials: [...form.materials, { productId: null, quantityPerUnit: 1 }] })}>+ Material</button></div>}
          <div className="col-12"><label className="form-label">Notes / process instructions</label><textarea className="form-control" rows={2} value={form.notes ?? ''} onChange={(e) => setForm({ ...form, notes: e.target.value })} /></div>
        </div>}
      </Modal>
      <Modal show={!!view} title={`Work order ${view?.order.number}`} size="xl" onClose={() => setView(null)}>
        {view && (() => {
          const o = view.order
          return <>
            <div className="d-flex flex-wrap gap-2 mb-3"><StatusBadge status={o.status} />
              {['Draft', 'Issued', 'PartiallyReceived'].includes(o.status) && o.materials.some((x: any) => x.sentQuantity < x.requiredQuantity) && can(m, 'Edit') && <button className="btn btn-sm btn-primary" onClick={async () => { const c = await confirm({ message: 'Send all pending material to the job worker on a job-work challan?', input: { label: 'Vehicle no. (optional)' } }); if (c.ok) act(() => api.post(`/subcontracting/${o.id}/dispatch`, { vehicleNo: c.value || null }), 'Material sent – challan created') }}>Send material (challan)</button>}
              {['Issued', 'PartiallyReceived'].includes(o.status) && can(m, 'Edit') && <button className="btn btn-sm btn-success" onClick={() => setReceive({ quantity: o.plannedQuantity - o.receivedQuantity })}>Receive finished goods</button>}
              {o.materials.some((x: any) => x.sentQuantity - x.consumedQuantity - x.returnedQuantity > 0) && can(m, 'Edit') && <button className="btn btn-sm btn-outline-secondary" onClick={async () => { if ((await confirm({ message: 'Return all unused material lying with the job worker?' })).ok) act(() => api.post(`/subcontracting/${o.id}/return`, {}), 'Material returned') }}>Return unused material</button>}
              {o.serviceCost > 0 && !o.purchaseInvoiceId && can('purchase-invoices', 'Add') && <button className="btn btn-sm btn-outline-primary" onClick={async () => { const r = await act(() => api.post(`/subcontracting/${o.id}/invoice`), 'Draft job-work invoice created'); if (r) window.location.assign(`/app/documents/purchase-invoices/${r.id}`) }}>Create job-work invoice</button>}
              {o.purchaseInvoiceId && <Link className="btn btn-sm btn-link" to={`/app/documents/purchase-invoices/${o.purchaseInvoiceId}`}>View job-work invoice</Link>}
              {o.status === 'Draft' && can(m, 'Delete') && <button className="btn btn-sm btn-outline-danger" onClick={() => act(() => api.post(`/subcontracting/${o.id}/cancel`), 'Cancelled')}>Cancel</button>}
            </div>
            <KeyValue items={[['Job worker', `${o.supplier?.name}${o.supplier?.gstin ? ` (${o.supplier.gstin})` : ''}`], ['Product', o.product?.name], ['Planned / received', `${fmtNumber(o.plannedQuantity)} / ${fmtNumber(o.receivedQuantity)}`],
              ['Job-worker warehouse', view.jobWorkerWarehouse?.name], ['Material cost', fmtMoney(o.materialCost)], ['Job-work cost', fmtMoney(o.serviceCost)], ['Due', fmtDate(o.dueDate)]]} />
            <h6 className="mt-3">Materials</h6>
            <table className="table table-sm small"><thead><tr><th>Material</th><th className="text-end">Per unit</th><th className="text-end">Required</th><th className="text-end">Sent</th><th className="text-end">Consumed</th><th className="text-end">Returned</th><th className="text-end">With job worker</th></tr></thead>
              <tbody>{o.materials.map((x: any) => <tr key={x.id}><td>{x.product?.name}</td><td className="text-end">{fmtNumber(x.quantityPerUnit)}</td><td className="text-end">{fmtNumber(x.requiredQuantity)}</td><td className="text-end">{fmtNumber(x.sentQuantity)}</td><td className="text-end">{fmtNumber(x.consumedQuantity)}</td><td className="text-end">{fmtNumber(x.returnedQuantity)}</td><td className="text-end fw-semibold">{fmtNumber(x.sentQuantity - x.consumedQuantity - x.returnedQuantity)}</td></tr>)}</tbody></table>
            <h6>Challans & receipts</h6>
            {view.movements.length === 0 ? <div className="small text-secondary">No movements yet.</div> :
              <table className="table table-sm small"><thead><tr><th>No.</th><th>Type</th><th>Date</th><th className="text-end">Qty</th><th className="text-end">Value</th><th>Vehicle</th><th></th></tr></thead>
                <tbody>{view.movements.map((mv: any) => <tr key={mv.id}><td>{mv.number}</td><td>{mv.movementType}</td><td>{fmtDate(mv.movementDate)}</td><td className="text-end">{fmtNumber(mv.quantity)}</td><td className="text-end">{fmtMoney(mv.value)}</td><td>{mv.vehicleNo}</td>
                  <td><button className="btn btn-sm btn-link p-0" onClick={() => api.download(`/subcontracting/challans/${mv.id}/pdf`)}><FileDown size={14} /> PDF</button></td></tr>)}</tbody></table>}
          </>
        })()}
      </Modal>
      <Modal show={!!receive} title="Receive finished goods from job worker" onClose={() => setReceive(null)} footer={<><button className="btn btn-light" onClick={() => setReceive(null)}>Cancel</button>
        <button className="btn btn-success" onClick={async () => { const r = await act(() => api.post(`/subcontracting/${view.order.id}/receive`, receive), 'Goods received'); if (r) { toast.info(`Unit cost ${fmtMoney(r.unitCost)} (material ${fmtMoney(r.materialCost)} + job work ${fmtMoney(r.serviceCost)})`); setReceive(null) } }}>Receive</button></>}>
        {receive && <div className="row g-2">
          <div className="col-6"><label className="form-label">Quantity received</label><input type="number" className="form-control" value={receive.quantity} onChange={(e) => setReceive({ ...receive, quantity: Number(e.target.value) })} /></div>
          <div className="col-6"><label className="form-label">Batch no.</label><input className="form-control" value={receive.batchNo ?? ''} onChange={(e) => setReceive({ ...receive, batchNo: e.target.value })} /></div>
          <div className="col-12"><label className="form-label">Remarks</label><input className="form-control" value={receive.remarks ?? ''} onChange={(e) => setReceive({ ...receive, remarks: e.target.value })} /></div>
        </div>}
      </Modal>
    </>
  )
}

// ---------------- Work centres & routing ----------------
export function WorkCentresPage() {
  const { can } = useAuth()
  const [load, setLoad] = useState<any[] | null>(null)
  const [bom, setBom] = useState<string | null>(null)
  const [ops, setOps] = useState<any[]>([])
  useEffect(() => { api.get<any[]>('/manufacturing/work-centre-load').then(setLoad).catch(() => setLoad([])) }, [])
  useEffect(() => { if (bom) api.get<any[]>(`/manufacturing/boms/${bom}/operations`).then((r) => setOps(r.map((o) => ({ ...o })))); else setOps([]) }, [bom])
  return (
    <>
      <MasterPage cfg={ERP_MASTERS['work-centres']} />
      <div className="row g-3 mt-1">
        <div className="col-lg-5"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Work-centre load (open operations)</div>
          {!load ? <Skeleton rows={3} /> : <table className="table table-sm mb-0 small"><thead><tr><th>Work centre</th><th className="text-end">Open ops</th><th className="text-end">Remaining h</th><th className="text-end">Days of work</th></tr></thead>
            <tbody>{load.length === 0 && <tr><td colSpan={4} className="text-secondary">No work centres yet.</td></tr>}{load.map((w) => <tr key={w.id}><td>{w.name}</td><td className="text-end">{w.openOperations}</td><td className="text-end">{fmtNumber(w.remainingHours)}</td><td className="text-end">{fmtNumber(w.daysOfWork)}</td></tr>)}</tbody></table>}
        </div></div>
        <div className="col-lg-7"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Routing (operations) for a bill of materials</div><div className="card-body">
          <EntitySelect resource="/production/boms" value={bom} onChange={setBom} placeholder="Select a BOM…" />
          {bom && <>
            <table className="table table-sm mt-2 align-middle"><thead><tr><th>Operation</th><th>Work centre</th><th>Setup min</th><th>Run min / unit</th><th></th></tr></thead>
              <tbody>{ops.map((o, i) => <tr key={i}>
                <td><input className="form-control form-control-sm" value={o.name} onChange={(e) => setOps(ops.map((x, j) => j === i ? { ...x, name: e.target.value } : x))} /></td>
                <td style={{ minWidth: 180 }}><EntitySelect resource="work-centres" value={o.workCenterId} onChange={(v) => setOps(ops.map((x, j) => j === i ? { ...x, workCenterId: v } : x))} /></td>
                <td><input type="number" className="form-control form-control-sm" value={o.setupMinutes} onChange={(e) => setOps(ops.map((x, j) => j === i ? { ...x, setupMinutes: Number(e.target.value) } : x))} /></td>
                <td><input type="number" className="form-control form-control-sm" value={o.runMinutesPerUnit} onChange={(e) => setOps(ops.map((x, j) => j === i ? { ...x, runMinutesPerUnit: Number(e.target.value) } : x))} /></td>
                <td><button className="btn btn-sm btn-link text-danger" onClick={() => setOps(ops.filter((_, j) => j !== i))}><Trash2 size={14} /></button></td></tr>)}</tbody></table>
            <div className="d-flex gap-2"><button className="btn btn-sm btn-light" onClick={() => setOps([...ops, { sequence: (ops.length + 1) * 10, name: '', workCenterId: null, setupMinutes: 0, runMinutesPerUnit: 1 }])}>+ Operation</button>
              {can('bom', 'Edit') && <button className="btn btn-sm btn-primary" onClick={async () => { try { setOps(await api.put(`/manufacturing/boms/${bom}/operations`, ops.map((o, i) => ({ ...o, sequence: (i + 1) * 10 })))); toast.success('Routing saved – new production orders copy these operations') } catch (e) { applyServerErrors(e) } }}>Save routing</button>}</div>
          </>}
        </div></div></div>
      </div>
    </>
  )
}

/** Shop-floor operations of a production order (time booking → labour cost). */
export function ProductionOperations({ orderId, operations, onChanged }: { orderId: string; operations: any[]; onChanged: () => void }) {
  const confirm = useConfirm()
  if (!operations?.length) return null
  return (
    <><h6 className="mt-3">Operations (routing)</h6>
      <table className="table table-sm small"><thead><tr><th>#</th><th>Operation</th><th>Work centre</th><th className="text-end">Planned min</th><th className="text-end">Actual min</th><th className="text-end">Cost</th><th>Status</th><th></th></tr></thead>
        <tbody>{operations.map((o) => <tr key={o.id}><td>{o.sequence}</td><td>{o.name}</td><td>{o.workCenter?.name}</td><td className="text-end">{fmtNumber(o.plannedMinutes)}</td><td className="text-end">{fmtNumber(o.actualMinutes)}</td><td className="text-end">{fmtMoney(o.cost)}</td><td><StatusBadge status={o.status} /></td>
          <td>{o.status !== 'Completed' && <button className="btn btn-sm btn-link p-0" onClick={async () => {
            const c = await confirm({ title: `Book time – ${o.name}`, message: 'Minutes worked (the operation is marked completed).', input: { label: 'Minutes', required: true } })
            if (c.ok) { try { await api.post(`/manufacturing/operations/${o.id}/progress`, { minutes: Number(c.value), completedQuantity: 0, complete: true }); toast.success('Operation completed'); onChanged() } catch (e) { applyServerErrors(e) } }
          }}>Complete</button>}</td></tr>)}</tbody></table>
      <input type="hidden" value={orderId} />
    </>
  )
}

// ---------------- MRP ----------------
export function MrpPage() {
  const { can } = useAuth()
  const [rows, setRows] = useState<any[] | null>(null)
  const [selected, setSelected] = useState<Record<string, number>>({})
  const [warehouse, setWarehouse] = useState<string | null>(null)
  const run = async () => { setRows(null); try { const r = await api.get<any[]>('/manufacturing/mrp'); setRows(r); setSelected(Object.fromEntries(r.map((x) => [x.productId, x.suggestedQuantity]))) } catch (e) { applyServerErrors(e); setRows([]) } }
  useEffect(() => { run() }, [])
  return (
    <>
      <PageHeader title="Material requirement planning (MRP)" subtitle="Net requirement = open sales orders + production demand + reorder level − free stock − open POs − planned production. Items with a BOM are suggested for production (components exploded), others for purchase."
        actions={<button className="btn btn-outline-secondary" onClick={run}>Re-run MRP</button>} />
      {!rows ? <Skeleton rows={6} /> : <>
        <div className="card"><div className="table-responsive"><table className="table table-sm mb-0 table-cards">
          <thead><tr><th></th><th>Product</th><th>Action</th><th className="text-end">Demand</th><th className="text-end">Reorder lvl</th><th className="text-end">Free stock</th><th className="text-end">Incoming</th><th className="text-end">Net req.</th><th className="text-end">Order qty</th><th>Driven by</th></tr></thead>
          <tbody>{rows.length === 0 && <tr><td colSpan={10} className="text-center text-secondary py-4">Nothing to plan – stock and open orders cover all demand.</td></tr>}
            {rows.map((r) => <tr key={r.productId}>
              <td><input type="checkbox" className="form-check-input" checked={r.productId in selected} onChange={(e) => { const s = { ...selected }; if (e.target.checked) s[r.productId] = r.suggestedQuantity; else delete s[r.productId]; setSelected(s) }} /></td>
              <td data-label="Product">{r.name} <span className="small text-secondary">{r.code}</span></td><td data-label="Action"><span className={`badge ${r.action === 'Produce' ? 'text-bg-info' : 'text-bg-warning'}`}>{r.action}</span></td>
              <td data-label="Demand" className="text-end">{fmtNumber(r.demand)}</td><td data-label="Reorder" className="text-end">{fmtNumber(r.reorder)}</td><td data-label="Stock" className="text-end">{fmtNumber(r.available)}</td><td data-label="Incoming" className="text-end">{fmtNumber(r.incoming)}</td>
              <td data-label="Net" className="text-end fw-semibold">{fmtNumber(r.netRequirement)}</td>
              <td data-label="Qty" className="text-end"><input type="number" className="form-control form-control-sm text-end" style={{ width: 100, display: 'inline-block' }} value={selected[r.productId] ?? ''} disabled={!(r.productId in selected)} onChange={(e) => setSelected({ ...selected, [r.productId]: Number(e.target.value) })} /></td>
              <td data-label="Source" className="small">{r.source}</td></tr>)}</tbody></table></div></div>
        {rows.length > 0 && can('mrp', 'Add') && <div className="card mt-3"><div className="card-body d-flex flex-wrap gap-2 align-items-end">
          <div style={{ minWidth: 260 }}><label className="form-label small">Warehouse for requisition / production</label><EntitySelect resource="warehouses" value={warehouse} onChange={setWarehouse} /></div>
          <button className="btn btn-primary" disabled={!warehouse || Object.keys(selected).length === 0} onClick={async () => {
            try {
              const lines = rows.filter((r) => r.productId in selected).map((r) => ({ productId: r.productId, action: r.action, quantity: selected[r.productId], billOfMaterialId: r.billOfMaterialId }))
              const res = await api.post<any>('/manufacturing/mrp/apply', { warehouseId: warehouse, lines })
              toast.success(`Created ${res.requisition ? 'a purchase requisition and ' : ''}${res.productionOrders.length} production order(s)`); run()
            } catch (e) { applyServerErrors(e) }
          }}>Create requisition & production orders</button>
          <Link to="/app/documents/purchase-requisitions" className="btn btn-link">Open requisitions</Link><Link to="/app/production" className="btn btn-link">Open production orders</Link>
        </div></div>}
      </>}
    </>
  )
}
