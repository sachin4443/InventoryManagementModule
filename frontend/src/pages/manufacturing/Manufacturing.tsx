import { useState } from 'react'
import { toast } from '../../utils/notify'
import { Plus } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { EntitySelect, applyServerErrors } from '../../components/forms'
import { Modal, PageHeader, StatusBadge, useConfirm } from '../../components/ui'
import { fmtDate, fmtMoney, fmtNumber, humanize, today } from '../../utils/format'
import { ProductionOperations } from '../erp/Manufacturing'

export function BomPage() {
  const { can } = useAuth()
  const [edit, setEdit] = useState<any>(null)
  const [estimate, setEstimate] = useState<any>(null)
  const [key, setKey] = useState(0)
  const save = async () => {
    try {
      const body = { ...edit, items: edit.items.filter((i: any) => i.productId) }
      if (edit.id) await api.put(`/production/boms/${edit.id}`, body); else await api.post('/production/boms', body)
      toast.success('BOM saved'); setEdit(null); setKey((k) => k + 1)
    } catch (e) { applyServerErrors(e) }
  }
  return (
    <>
      <PageHeader title="Bill of materials" subtitle="Raw materials, quantities and scrap allowance per output quantity" actions={can('bom', 'Add') && <button className="btn btn-primary" onClick={() => setEdit({ name: '', outputQuantity: 1, labourCost: 0, overheadCost: 0, isActive: true, items: [{ productId: null, quantity: 1, scrapPercent: 0 }] })}><Plus size={16} /> New BOM</button>} />
      <DataTable endpoint="/production/boms" refreshKey={key} columns={[{ key: 'code', label: 'Code' }, { key: 'name', label: 'Name' }, { key: 'product', label: 'Produces', render: (r) => `${r.product?.name} × ${fmtNumber(r.outputQuantity)}` }, { key: 'items', label: 'Materials', render: (r) => r.items.map((i: any) => `${i.product?.name} ${fmtNumber(i.quantity)}`).join(', ') }, { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> }]}
        actions={(r) => <>
          <button className="btn btn-sm btn-outline-secondary" onClick={async () => setEstimate(await api.get(`/production/boms/${r.id}/estimate`, { quantity: r.outputQuantity }))}>Cost estimate</button>
          {can('bom', 'Edit') && <button className="btn btn-sm btn-outline-primary" onClick={() => setEdit({ ...r, items: r.items.map((i: any) => ({ productId: i.productId, quantity: i.quantity, scrapPercent: i.scrapPercent })) })}>Edit</button>}
        </>} />
      <Modal show={!!edit} title="Bill of materials" size="lg" onClose={() => setEdit(null)} footer={<><button className="btn btn-light" onClick={() => setEdit(null)}>Cancel</button><button className="btn btn-primary" onClick={save}>Save</button></>}>
        {edit && <>
          <div className="row g-2 mb-3">
            <div className="col-md-6"><label className="form-label">Name *</label><input className="form-control" value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></div>
            <div className="col-md-3"><label className="form-label">Code</label><input className="form-control" value={edit.code ?? ''} onChange={(e) => setEdit({ ...edit, code: e.target.value })} placeholder="auto" /></div>
            <div className="col-md-3"><label className="form-label">Output qty</label><input type="number" className="form-control" value={edit.outputQuantity} onChange={(e) => setEdit({ ...edit, outputQuantity: Number(e.target.value) })} /></div>
            <div className="col-md-6"><label className="form-label">Finished product *</label><EntitySelect resource="products" value={edit.productId} onChange={(v) => setEdit({ ...edit, productId: v })} /></div>
            <div className="col-md-3"><label className="form-label">Labour cost</label><input type="number" className="form-control" value={edit.labourCost} onChange={(e) => setEdit({ ...edit, labourCost: Number(e.target.value) })} /></div>
            <div className="col-md-3"><label className="form-label">Overhead cost</label><input type="number" className="form-control" value={edit.overheadCost} onChange={(e) => setEdit({ ...edit, overheadCost: Number(e.target.value) })} /></div>
          </div>
          <h6>Raw materials</h6>
          {edit.items.map((it: any, i: number) => <div key={i} className="d-flex gap-2 mb-2">
            <div className="flex-grow-1"><EntitySelect resource="products" value={it.productId} onChange={(v) => setEdit({ ...edit, items: edit.items.map((x: any, j: number) => j === i ? { ...x, productId: v } : x) })} /></div>
            <input type="number" className="form-control" style={{ width: 100 }} placeholder="Qty" value={it.quantity} onChange={(e) => setEdit({ ...edit, items: edit.items.map((x: any, j: number) => j === i ? { ...x, quantity: Number(e.target.value) } : x) })} />
            <input type="number" className="form-control" style={{ width: 100 }} placeholder="Scrap %" value={it.scrapPercent} onChange={(e) => setEdit({ ...edit, items: edit.items.map((x: any, j: number) => j === i ? { ...x, scrapPercent: Number(e.target.value) } : x) })} />
            <button className="btn btn-outline-danger" onClick={() => setEdit({ ...edit, items: edit.items.filter((_: any, j: number) => j !== i) })}>×</button>
          </div>)}
          <button className="btn btn-sm btn-light" onClick={() => setEdit({ ...edit, items: [...edit.items, { productId: null, quantity: 1, scrapPercent: 0 }] })}>+ Material</button>
        </>}
      </Modal>
      <Modal show={!!estimate} title="Production cost estimate" onClose={() => setEstimate(null)} size="lg">
        {estimate && <><table className="table table-sm small"><thead><tr><th>Material</th><th className="text-end">Required</th><th className="text-end">Available</th><th className="text-end">Unit cost</th><th className="text-end">Cost</th></tr></thead>
          <tbody>{estimate.lines.map((l: any) => <tr key={l.productId} className={l.shortage > 0 ? 'table-warning' : ''}><td>{l.product}</td><td className="text-end">{fmtNumber(l.required)}</td><td className="text-end">{fmtNumber(l.available)}</td><td className="text-end">{fmtMoney(l.unitCost)}</td><td className="text-end">{fmtMoney(l.cost)}</td></tr>)}</tbody></table>
          <div className="small">Material {fmtMoney(estimate.materialCost)} · Labour {fmtMoney(estimate.labourCost)} · Overhead {fmtMoney(estimate.overheadCost)} · <b>Total {fmtMoney(estimate.totalCost)} · Unit {fmtMoney(estimate.unitCost)}</b></div></>}
      </Modal>
    </>
  )
}

export function ProductionOrdersPage({ jobOrders = false }: { jobOrders?: boolean }) {
  const module = jobOrders ? 'job-orders' : 'production-orders'
  const { can } = useAuth()
  const confirm = useConfirm()
  const [form, setForm] = useState<any>(null)
  const [view, setView] = useState<any>(null)
  const [complete, setComplete] = useState<any>(null)
  const [key, setKey] = useState(0)
  const reload = () => setKey((k) => k + 1)
  const open = async (id: string) => setView(await api.get(`/production/orders/${id}`))
  const act = async (url: string, msg: string, body?: any) => { try { await api.post(url, body); toast.success(msg); reload(); if (view) open(view.order.id) } catch (e) { applyServerErrors(e) } }
  return (
    <>
      <PageHeader title={jobOrders ? 'Job / printing orders' : 'Production orders'} subtitle={jobOrders ? 'Customer job work with material consumption and job costing' : 'Plan → release → issue materials (WIP) → finished goods receipt with costing, scrap and QC'}
        actions={can(module, 'Add') && <button className="btn btn-primary" onClick={() => setForm({ jobType: jobOrders ? 'Printing' : 'Production', plannedQuantity: 1, labourCost: 0, overheadCost: 0, quotedPrice: 0, materials: [], dueDate: today() })}><Plus size={16} /> New order</button>} />
      <DataTable endpoint="/production/orders" params={{ jobOrders }} refreshKey={key} onRowClick={(r) => open(r.id)} columns={[
        { key: 'number', label: 'Order' }, ...(jobOrders ? [{ key: 'customer', label: 'Customer', render: (r: any) => r.customer?.name }, { key: 'jobType', label: 'Job type', render: (r: any) => humanize(r.jobType) }] : []),
        { key: 'product', label: 'Product', render: (r) => r.product?.name }, { key: 'plannedQuantity', label: 'Planned', render: (r) => fmtNumber(r.plannedQuantity) }, { key: 'producedQuantity', label: 'Produced', render: (r) => fmtNumber(r.producedQuantity) },
        { key: 'dueDate', label: 'Due', render: (r) => fmtDate(r.dueDate) }, { key: 'totalCost', label: 'Cost', render: (r) => fmtMoney(r.totalCost || r.materialCost) }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
      ]} />
      <Modal show={!!form} title="New order" size="lg" onClose={() => setForm(null)} footer={<><button className="btn btn-light" onClick={() => setForm(null)}>Cancel</button><button className="btn btn-primary" onClick={async () => { try { await api.post('/production/orders', { ...form, startDate: form.startDate ? new Date(form.startDate).toISOString() : null, dueDate: form.dueDate ? new Date(form.dueDate).toISOString() : null }); toast.success('Order created'); setForm(null); reload() } catch (e) { applyServerErrors(e) } }}>Create</button></>}>
        {form && <div className="row g-2">
          {jobOrders && <><div className="col-md-6"><label className="form-label">Customer *</label><EntitySelect resource="customers" value={form.customerId} onChange={(v) => setForm({ ...form, customerId: v })} /></div>
            <div className="col-md-6"><label className="form-label">Job type</label><select className="form-select" value={form.jobType} onChange={(e) => setForm({ ...form, jobType: e.target.value })}><option value="Printing">Printing</option><option value="JobWork">Job work</option><option value="CustomOrder">Custom order / corporate gifting</option></select></div></>}
          <div className="col-md-6"><label className="form-label">Bill of materials</label><EntitySelect resource="/production/boms" value={form.billOfMaterialId} onChange={(v, row) => setForm({ ...form, billOfMaterialId: v, productId: row?.productId ?? form.productId })} /></div>
          <div className="col-md-6"><label className="form-label">Product to produce *</label><EntitySelect resource="products" value={form.productId} onChange={(v) => setForm({ ...form, productId: v })} /></div>
          <div className="col-md-4"><label className="form-label">Planned qty</label><input type="number" className="form-control" value={form.plannedQuantity} onChange={(e) => setForm({ ...form, plannedQuantity: Number(e.target.value) })} /></div>
          <div className="col-md-4"><label className="form-label">Raw material warehouse *</label><EntitySelect resource="warehouses" value={form.warehouseId} onChange={(v) => setForm({ ...form, warehouseId: v })} /></div>
          <div className="col-md-4"><label className="form-label">Output warehouse *</label><EntitySelect resource="warehouses" value={form.outputWarehouseId} onChange={(v) => setForm({ ...form, outputWarehouseId: v })} /></div>
          <div className="col-md-3"><label className="form-label">Due date</label><input type="date" className="form-control" value={form.dueDate} onChange={(e) => setForm({ ...form, dueDate: e.target.value })} /></div>
          <div className="col-md-3"><label className="form-label">Labour cost</label><input type="number" className="form-control" value={form.labourCost} onChange={(e) => setForm({ ...form, labourCost: Number(e.target.value) })} /></div>
          <div className="col-md-3"><label className="form-label">Overhead</label><input type="number" className="form-control" value={form.overheadCost} onChange={(e) => setForm({ ...form, overheadCost: Number(e.target.value) })} /></div>
          {jobOrders && <div className="col-md-3"><label className="form-label">Quoted price</label><input type="number" className="form-control" value={form.quotedPrice} onChange={(e) => setForm({ ...form, quotedPrice: Number(e.target.value) })} /></div>}
          <div className="col-12"><label className="form-label">Specifications</label><textarea className="form-control" rows={2} value={form.specifications ?? ''} onChange={(e) => setForm({ ...form, specifications: e.target.value })} /></div>
          {!form.billOfMaterialId && <div className="col-12"><h6 className="mt-2">Materials (when no BOM)</h6>
            {form.materials.map((m: any, i: number) => <div key={i} className="d-flex gap-2 mb-2"><div className="flex-grow-1"><EntitySelect resource="products" value={m.productId} onChange={(v) => setForm({ ...form, materials: form.materials.map((x: any, j: number) => j === i ? { ...x, productId: v } : x) })} /></div><input type="number" className="form-control" style={{ width: 110 }} value={m.quantity} onChange={(e) => setForm({ ...form, materials: form.materials.map((x: any, j: number) => j === i ? { ...x, quantity: Number(e.target.value) } : x) })} /></div>)}
            <button className="btn btn-sm btn-light" onClick={() => setForm({ ...form, materials: [...form.materials, { productId: null, quantity: 1, scrapPercent: 0 }] })}>+ Material</button></div>}
        </div>}
      </Modal>
      <Modal show={!!view} title={`Order ${view?.order.number}`} size="xl" onClose={() => setView(null)}>
        {view && <>
          <div className="d-flex flex-wrap gap-2 mb-3">
            <StatusBadge status={view.order.status} />
            {view.order.status === 'Planned' && can(module, 'Edit') && <button className="btn btn-sm btn-outline-primary" onClick={() => act(`/production/orders/${view.order.id}/release`, 'Order released')}>Release</button>}
            {['Released', 'InProgress'].includes(view.order.status) && view.order.materials.some((m: any) => m.issuedQuantity < m.requiredQuantity) && can(module, 'Edit') && <button className="btn btn-sm btn-outline-warning" onClick={() => act(`/production/orders/${view.order.id}/issue`, 'Materials issued (WIP)')}>Issue materials</button>}
            {view.order.status === 'InProgress' && can(module, 'Edit') && <button className="btn btn-sm btn-success" onClick={() => setComplete({ quantity: view.order.plannedQuantity, scrapQuantity: 0, rejectedQuantity: 0 })}>Record output & complete</button>}
            {!['Completed', 'Cancelled'].includes(view.order.status) && can(module, 'Delete') && <button className="btn btn-sm btn-outline-danger" onClick={async () => { if ((await confirm({ message: 'Cancel order? Issued materials are returned to stock via reversal.', variant: 'danger' })).ok) act(`/production/orders/${view.order.id}/cancel`, 'Cancelled') }}>Cancel</button>}
          </div>
          <div className="small mb-2">{view.order.product?.name} · planned {fmtNumber(view.order.plannedQuantity)} · produced {fmtNumber(view.order.producedQuantity)} · scrap {fmtNumber(view.order.scrapQuantity)} · material {fmtMoney(view.order.materialCost)} · total {fmtMoney(view.order.totalCost)} · unit {fmtMoney(view.order.unitCost)}{view.order.quotedPrice > 0 && ` · quoted ${fmtMoney(view.order.quotedPrice)} (margin ${fmtMoney(view.order.quotedPrice - view.order.totalCost)})`}</div>
          <table className="table table-sm small"><thead><tr><th>Material</th><th className="text-end">Required</th><th className="text-end">Issued</th><th className="text-end">Issued cost</th></tr></thead>
            <tbody>{view.order.materials.map((m: any) => <tr key={m.id}><td>{m.product?.name}</td><td className="text-end">{fmtNumber(m.requiredQuantity)}</td><td className="text-end">{fmtNumber(m.issuedQuantity)}</td><td className="text-end">{fmtMoney(m.issuedCost)}</td></tr>)}</tbody></table>
          <ProductionOperations orderId={view.order.id} operations={view.operations} onChanged={() => open(view.order.id)} />
          {view.inspections.length > 0 && <div className="small">QC: {view.inspections.map((q: any) => `${q.result} (${fmtNumber(q.passedQuantity)} passed / ${fmtNumber(q.rejectedQuantity)} rejected)`).join('; ')}</div>}
          {view.transactions.length > 0 && <><h6 className="mt-3">Stock movements</h6><ul className="small">{view.transactions.map((t: any) => <li key={t.id}>{t.transactionType} {fmtNumber(t.quantity)} @ {fmtMoney(t.unitCost)}{t.isReversed && ' (reversed)'}</li>)}</ul></>}
        </>}
      </Modal>
      <Modal show={!!complete} title="Finished goods receipt" onClose={() => setComplete(null)} footer={<><button className="btn btn-light" onClick={() => setComplete(null)}>Cancel</button><button className="btn btn-success" onClick={async () => { await act(`/production/orders/${view.order.id}/complete`, complete.partial ? 'Partial output recorded' : 'Production completed', complete); setComplete(null) }}>Complete</button></>}>
        {complete && <div className="row g-2">
          {(['quantity', 'scrapQuantity', 'rejectedQuantity'] as const).map((k) => <div className="col-4" key={k}><label className="form-label small">{humanize(k)}</label><input type="number" className="form-control" value={complete[k]} onChange={(e) => setComplete({ ...complete, [k]: Number(e.target.value) })} /></div>)}
          <div className="col-6"><label className="form-label small">Batch no.</label><input className="form-control" value={complete.batchNo ?? ''} onChange={(e) => setComplete({ ...complete, batchNo: e.target.value })} /></div>
          <div className="col-6"><label className="form-label small">Inspector</label><input className="form-control" value={complete.inspector ?? ''} onChange={(e) => setComplete({ ...complete, inspector: e.target.value })} /></div>
          <div className="col-12"><div className="form-check"><input id="partial" type="checkbox" className="form-check-input" checked={!!complete.partial} onChange={(e) => setComplete({ ...complete, partial: e.target.checked })} /><label htmlFor="partial" className="form-check-label small">Partial output – keep the order open for the remaining quantity</label></div></div>
          <div className="col-12"><label className="form-label small">Scrap reason / QC notes</label><input className="form-control" value={complete.qcNotes ?? ''} onChange={(e) => setComplete({ ...complete, qcNotes: e.target.value, scrapReason: e.target.value })} /></div>
        </div>}
      </Modal>
    </>
  )
}

