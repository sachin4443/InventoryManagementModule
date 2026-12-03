import { useEffect, useRef, useState } from 'react'
import { toast } from '../../utils/notify'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { EntitySelect, applyServerErrors, type FieldDef } from '../../components/forms'
import { Modal, PageHeader, StatusBadge, Tabs, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney, fmtNumber, humanize } from '../../utils/format'
import { MasterPage, activeColumn, type MasterConfig } from './MasterPage'

const PRODUCT_TYPES = ['Simple', 'Variant', 'Composite', 'Service', 'Consumable', 'RawMaterial', 'FinishedGood', 'NonStock']

export const productFields: FieldDef[] = [
  { name: 'name', label: 'Product name', required: true, col: 8, section: 'Basic information' }, { name: 'productType', label: 'Product type', type: 'select', required: true, options: PRODUCT_TYPES.map((t) => ({ value: t, label: humanize(t) })), col: 4 },
  { name: 'code', label: 'Product code', help: 'Blank = auto', col: 4 }, { name: 'sku', label: 'SKU', help: 'Blank = code', col: 4 }, { name: 'barcode', label: 'Barcode', col: 4 },
  { name: 'categoryId', label: 'Category', type: 'entity', resource: 'categories', col: 4 }, { name: 'subCategoryId', label: 'Sub-category', type: 'entity', resource: 'categories', col: 4 }, { name: 'brandId', label: 'Brand', type: 'entity', resource: 'brands', col: 4 },
  { name: 'unitId', label: 'Unit', type: 'entity', resource: 'units', labelKey: 'code', required: true, col: 4 }, { name: 'manufacturer', label: 'Manufacturer', col: 4 }, { name: 'hsnCode', label: 'HSN / SAC code', col: 4 },
  { name: 'description', label: 'Description', type: 'textarea', col: 12 },
  { name: 'purchasePrice', label: 'Purchase price', type: 'number', min: 0, col: 3, section: 'Pricing & tax' }, { name: 'sellingPrice', label: 'Retail selling price', type: 'number', min: 0, col: 3 },
  { name: 'wholesalePrice', label: 'Wholesale price', type: 'number', min: 0, col: 3 }, { name: 'mrp', label: 'MRP', type: 'number', min: 0, col: 3 },
  { name: 'gstRate', label: 'GST rate %', type: 'select', required: true, options: [0, 0.25, 3, 5, 12, 18, 28].map((r) => ({ value: r, label: `${r}%` })), col: 3 },
  { name: 'minimumStock', label: 'Minimum stock', type: 'number', min: 0, col: 3, section: 'Stock control' }, { name: 'maximumStock', label: 'Maximum stock', type: 'number', min: 0, col: 3 },
  { name: 'reorderLevel', label: 'Reorder level', type: 'number', min: 0, col: 3 }, { name: 'reorderQuantity', label: 'Reorder quantity', type: 'number', min: 0, col: 3 },
  { name: 'trackBatch', label: 'Batch tracking', type: 'checkbox', col: 3 }, { name: 'trackSerial', label: 'Serial / IMEI tracking', type: 'checkbox', col: 3 }, { name: 'trackExpiry', label: 'Expiry tracking', type: 'checkbox', col: 3 }, { name: 'isActive', label: 'Active', type: 'checkbox', col: 3 },
  { name: 'warrantyMonths', label: 'Warranty (months)', type: 'number', min: 0, col: 3 }, { name: 'shelfLifeDays', label: 'Shelf life (days)', type: 'number', min: 0, col: 3 },
  { name: 'imageUrl', label: 'Primary image', type: 'image', entityType: 'ProductImage', col: 6 },
]

function ProductExtras({ p }: { p: any }) {
  const [tab, setTab] = useState('stock')
  const [stock, setStock] = useState<any[]>([])
  const [barcodes, setBarcodes] = useState<any[]>(p.barcodes ?? [])
  const [bc, setBc] = useState({ barcode: '', packQuantity: 1 })
  const [components, setComponents] = useState<any[]>((p.components ?? []).map((c: any) => ({ componentProductId: c.componentProductId, quantity: c.quantity })))
  const [variants, setVariants] = useState<any[]>([])
  const [attrs, setAttrs] = useState('Size: S, M, L\nColour: Red, Blue')
  const [images, setImages] = useState<any[]>(p.images ?? [])
  const fileRef = useRef<HTMLInputElement>(null)
  useEffect(() => {
    api.get<any[]>(`/products/${p.id}/stock`).then(setStock)
    api.get<any[]>(`/products/${p.id}/variants`).then(setVariants)
  }, [p.id])
  return (
    <>
      <Tabs active={tab} onChange={setTab} tabs={[{ key: 'stock', label: 'Stock' }, { key: 'barcodes', label: 'Barcodes' }, { key: 'images', label: 'Images' }, { key: 'components', label: 'Kit components' }, { key: 'variants', label: 'Variants' }]} />
      {tab === 'stock' && <table className="table table-sm small"><thead><tr><th>Warehouse</th><th className="text-end">Qty</th><th className="text-end">Reserved</th><th className="text-end">Avg cost</th><th className="text-end">Value</th></tr></thead>
        <tbody>{stock.length === 0 && <tr><td colSpan={5} className="text-secondary">No stock.</td></tr>}{stock.map((s) => <tr key={s.warehouseId}><td>{s.warehouse}</td><td className="text-end">{fmtNumber(s.quantity)}</td><td className="text-end">{fmtNumber(s.reservedQuantity)}</td><td className="text-end">{fmtMoney(s.averageCost)}</td><td className="text-end">{fmtMoney(s.totalValue)}</td></tr>)}</tbody></table>}
      {tab === 'barcodes' && <div>
        <div className="d-flex gap-2 mb-2 flex-wrap">
          <input className="form-control form-control-sm w-auto" placeholder="Additional barcode" value={bc.barcode} onChange={(e) => setBc({ ...bc, barcode: e.target.value })} />
          <input type="number" className="form-control form-control-sm" style={{ width: 110 }} placeholder="Pack qty" value={bc.packQuantity} onChange={(e) => setBc({ ...bc, packQuantity: Number(e.target.value) })} />
          <button className="btn btn-sm btn-outline-primary" onClick={async () => { try { const b = await api.post(`/products/${p.id}/barcodes`, bc); setBarcodes([...barcodes, b]); setBc({ barcode: '', packQuantity: 1 }) } catch (e) { applyServerErrors(e) } }}>Add</button>
          {!p.barcode && <button className="btn btn-sm btn-outline-success" onClick={async () => { const r = await api.post<any>(`/products/${p.id}/generate-barcode`); toast.success(`Barcode ${r.barcode} assigned – reopen to see it`) }}>Generate EAN-13</button>}
        </div>
        {p.barcode && <div className="small mb-1">Primary: <code>{p.barcode}</code></div>}
        {barcodes.map((b) => <div key={b.id} className="small">{b.barcode} × {b.packQuantity} <button className="btn btn-link btn-sm text-danger p-0" onClick={async () => { await api.del(`/products/${p.id}/barcodes/${b.id}`); setBarcodes(barcodes.filter((x) => x.id !== b.id)) }}>remove</button></div>)}
      </div>}
      {tab === 'images' && <div>
        <input ref={fileRef} type="file" accept="image/*" hidden onChange={async (e) => { const f = e.target.files?.[0]; if (!f) return; const fd = new FormData(); fd.append('file', f); fd.append('entityType', 'ProductImage'); fd.append('entityId', p.id); try { const r = await api.upload<any>('/files', fd); setImages([...images, { id: r.id, url: r.url }]) } catch (er) { applyServerErrors(er) } }} />
        <button className="btn btn-sm btn-outline-primary mb-2" onClick={() => fileRef.current?.click()}>Upload image</button>
        <div className="d-flex flex-wrap gap-2">{images.map((i) => <img key={i.id} src={i.url} alt="" height={90} className="border rounded" />)}{images.length === 0 && <span className="small text-secondary">No images.</span>}</div>
      </div>}
      {tab === 'components' && <div>
        <p className="small text-secondary">Composite / kit products issue their components when sold or issued.</p>
        {components.map((c, i) => <div key={i} className="d-flex gap-2 mb-2"><div className="flex-grow-1"><EntitySelect resource="products" value={c.componentProductId} onChange={(v) => setComponents(components.map((x, j) => j === i ? { ...x, componentProductId: v } : x))} /></div>
          <input type="number" className="form-control" style={{ width: 100 }} value={c.quantity} onChange={(e) => setComponents(components.map((x, j) => j === i ? { ...x, quantity: Number(e.target.value) } : x))} />
          <button className="btn btn-outline-danger" onClick={() => setComponents(components.filter((_, j) => j !== i))}>×</button></div>)}
        <button className="btn btn-sm btn-light me-2" onClick={() => setComponents([...components, { componentProductId: null, quantity: 1 }])}>+ Component</button>
        <button className="btn btn-sm btn-primary" onClick={async () => { try { await api.put(`/products/${p.id}/components`, components.filter((c) => c.componentProductId)); toast.success('Components saved') } catch (e) { applyServerErrors(e) } }}>Save components</button>
      </div>}
      {tab === 'variants' && <div>
        <p className="small text-secondary">One line per attribute: <code>Name: value1, value2</code>. A variant product (own SKU & stock) is created for each combination.</p>
        <textarea className="form-control font-monospace small mb-2" rows={3} value={attrs} onChange={(e) => setAttrs(e.target.value)} />
        <button className="btn btn-sm btn-primary mb-2" onClick={async () => {
          const attributes = Object.fromEntries(attrs.split('\n').filter((l) => l.includes(':')).map((l) => { const [k, v] = l.split(':'); return [k.trim(), v.split(',').map((x) => x.trim()).filter(Boolean)] }))
          try { const r = await api.post<any[]>(`/products/${p.id}/variants`, { attributes }); toast.success(`${r.length} variant(s) created`); setVariants(await api.get(`/products/${p.id}/variants`)) } catch (e) { applyServerErrors(e) }
        }}>Generate variants</button>
        {variants.map((v) => <div key={v.id} className="small">{v.sku} – {v.name}</div>)}
      </div>}
    </>
  )
}

export function ProductsPage() {
  const cfg: MasterConfig = {
    resource: 'products', module: 'products', title: 'Products', singular: 'Product', modalSize: 'xl', subtitle: 'Simple, variant, composite, service, consumable, raw material, finished goods and non-stock items',
    fields: productFields, defaults: { productType: 'Simple', gstRate: 18 },
    columns: [
      { key: 'name', label: 'Product', sortable: true, render: (r) => <div className="d-flex gap-2 align-items-center">{r.imageUrl ? <img src={r.imageUrl} alt="" width={34} height={34} className="rounded border object-fit-cover" /> : <div className="rounded bg-body-secondary" style={{ width: 34, height: 34 }} />}<div><div className="fw-semibold">{r.name}</div><div className="small text-secondary">{r.code} · {r.sku}</div></div></div> },
      { key: 'productType', label: 'Type', render: (r) => humanize(r.productType) }, { key: 'category', label: 'Category', render: (r) => r.category?.name, hideOnMobile: true },
      { key: 'unit', label: 'Unit', render: (r) => r.unit?.code }, { key: 'sellingPrice', label: 'Price', render: (r) => fmtMoney(r.sellingPrice), sortable: true },
      { key: 'gstRate', label: 'GST', render: (r) => `${r.gstRate}%`, hideOnMobile: true },
      { key: 'track', label: 'Tracking', hideOnMobile: true, render: (r) => <span className="small">{[r.trackBatch && 'Batch', r.trackSerial && 'Serial', r.trackExpiry && 'Expiry'].filter(Boolean).join(', ')}</span> }, activeColumn,
    ],
    detail: (p) => <ProductExtras p={p} />,
  }
  return <MasterPage cfg={cfg} />
}

// ---------------- Assets ----------------
export function AssetsPage({ software = false }: { software?: boolean }) {
  const { can } = useAuth()
  const [assign, setAssign] = useState<any>(null)
  const [transfer, setTransfer] = useState<any>(null)
  const [history, setHistory] = useState<any>(null)
  const [key, setKey] = useState(0)
  const fields: FieldDef[] = [
    { name: 'assetCode', label: 'Asset code', help: 'Blank = auto', col: 4, section: 'Asset' }, { name: 'name', label: 'Asset name', required: true, col: 8 },
    { name: 'categoryId', label: 'Category', type: 'entity', resource: 'asset-categories', required: true, col: 4 }, { name: 'make', label: 'Make', col: 4 }, { name: 'model', label: 'Model', col: 4 },
    { name: 'serialNumber', label: 'Serial number', col: 4 }, { name: 'imei', label: 'IMEI', col: 4 }, { name: 'productId', label: 'Linked product', type: 'entity', resource: 'products', col: 4 },
    { name: 'specification', label: 'Specification', type: 'textarea', col: 12 },
    { name: 'purchaseDate', label: 'Purchase date', type: 'date', col: 3, section: 'Purchase & warranty' }, { name: 'purchaseCost', label: 'Purchase cost', type: 'number', min: 0, col: 3 }, { name: 'supplierId', label: 'Supplier', type: 'entity', resource: 'suppliers', col: 3 }, { name: 'invoiceNumber', label: 'Invoice no.', col: 3 },
    { name: 'warrantyExpiry', label: 'Warranty expiry', type: 'date', col: 3 }, { name: 'amcVendor', label: 'AMC vendor', col: 3 }, { name: 'amcStart', label: 'AMC start', type: 'date', col: 3 }, { name: 'amcExpiry', label: 'AMC expiry', type: 'date', col: 3 }, { name: 'amcCost', label: 'AMC cost', type: 'number', min: 0, col: 3 },
    ...(software ? [{ name: 'licenceKey', label: 'Software licence key', col: 6, section: 'Software licence' }, { name: 'licenceSeats', label: 'Seats', type: 'number', min: 0, col: 3 }, { name: 'licenceExpiry', label: 'Licence expiry', type: 'date', col: 3 }] as FieldDef[] : []),
    { name: 'branchId', label: 'Branch', type: 'entity', resource: 'branches', col: 4, section: 'Location' }, { name: 'departmentId', label: 'Department', type: 'entity', resource: 'departments', col: 4 }, { name: 'location', label: 'Location / room', col: 4 },
    { name: 'notes', label: 'Notes', type: 'textarea', col: 12 },
  ]
  const cfg: MasterConfig = {
    resource: 'assets', module: software ? 'software-licences' : 'assets', title: software ? 'Software licences' : 'Asset register', singular: software ? 'Software licence' : 'Asset', modalSize: 'xl',
    subtitle: 'Track every asset from purchase until disposal', fields, params: software ? { kind: 'Software' } : undefined,
    columns: [
      { key: 'assetCode', label: 'Code', sortable: true }, { key: 'name', label: 'Asset', sortable: true, render: (r) => <><div className="fw-semibold">{r.name}</div><div className="small text-secondary">{[r.make, r.model, r.serialNumber].filter(Boolean).join(' · ')}</div></> },
      { key: 'category', label: 'Category', render: (r) => r.category?.name }, { key: 'assignedEmployee', label: 'Assigned to', render: (r) => r.assignedEmployee?.fullName ?? '—' },
      ...(software ? [{ key: 'licenceSeats', label: 'Seats' }, { key: 'licenceExpiry', label: 'Expiry', render: (r: any) => fmtDate(r.licenceExpiry) }] : [{ key: 'warrantyExpiry', label: 'Warranty', render: (r: any) => fmtDate(r.warrantyExpiry), hideOnMobile: true }]),
      { key: 'currentValue', label: 'Book value', render: (r) => fmtMoney(r.currentValue), hideOnMobile: true }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
    ],
    rowActions: (r) => <>
      <button className="btn btn-sm btn-outline-secondary" onClick={async () => setHistory(await api.get(`/assets/${r.id}/history`))}>History</button>
      {r.status === 'Available' && can('asset-assignments', 'Add') && <button className="btn btn-sm btn-outline-success" onClick={() => setAssign({ assetId: r.id, name: r.name })}>Assign</button>}
      {r.status !== 'Disposed' && can('assets', 'Edit') && <button className="btn btn-sm btn-outline-secondary" onClick={() => setTransfer({ assetId: r.id, name: r.name })}>Transfer</button>}
    </>,
  }
  return (
    <>
      <MasterPage key={key} cfg={cfg} />
      <Modal show={!!assign} title={`Assign ${assign?.name}`} onClose={() => setAssign(null)} footer={<><button className="btn btn-light" onClick={() => setAssign(null)}>Cancel</button><button className="btn btn-primary" onClick={async () => { try { const r = await api.post<any>('/assets/assignments', { ...assign, expectedReturnDate: assign.expectedReturnDate ? new Date(assign.expectedReturnDate).toISOString() : null }); toast.success(r.pendingApproval ? 'Assignment submitted for approval' : 'Asset assigned'); setAssign(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Assign</button></>}>
        {assign && <div className="d-grid gap-3">
          <div><label className="form-label">Employee</label><EntitySelect resource="/employees" labelKey="fullName" value={assign.employeeId} onChange={(v) => setAssign({ ...assign, employeeId: v })} /></div>
          <div><label className="form-label">Department (optional)</label><EntitySelect resource="departments" value={assign.departmentId} onChange={(v) => setAssign({ ...assign, departmentId: v })} /></div>
          <div><label className="form-label">Expected return date</label><input type="date" className="form-control" value={assign.expectedReturnDate ?? ''} onChange={(e) => setAssign({ ...assign, expectedReturnDate: e.target.value })} /></div>
          <div><label className="form-label">Remarks</label><input className="form-control" value={assign.remarks ?? ''} onChange={(e) => setAssign({ ...assign, remarks: e.target.value })} /></div>
        </div>}
      </Modal>
      <Modal show={!!transfer} title={`Transfer ${transfer?.name}`} onClose={() => setTransfer(null)} footer={<><button className="btn btn-light" onClick={() => setTransfer(null)}>Cancel</button><button className="btn btn-primary" onClick={async () => { try { await api.post('/assets/transfers', transfer); toast.success('Asset transferred'); setTransfer(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Transfer</button></>}>
        {transfer && <div className="d-grid gap-3">
          <div><label className="form-label">To branch</label><EntitySelect resource="branches" value={transfer.toBranchId} onChange={(v) => setTransfer({ ...transfer, toBranchId: v })} /></div>
          <div><label className="form-label">To department</label><EntitySelect resource="departments" value={transfer.toDepartmentId} onChange={(v) => setTransfer({ ...transfer, toDepartmentId: v })} /></div>
          <div><label className="form-label">To location</label><input className="form-control" value={transfer.toLocation ?? ''} onChange={(e) => setTransfer({ ...transfer, toLocation: e.target.value })} /></div>
          <div><label className="form-label">Reason</label><input className="form-control" value={transfer.reason ?? ''} onChange={(e) => setTransfer({ ...transfer, reason: e.target.value })} /></div>
        </div>}
      </Modal>
      <Modal show={!!history} title={`Asset lifecycle – ${history?.asset?.assetCode}`} onClose={() => setHistory(null)} size="lg">
        {history && <div className="small">
          <p><b>{history.asset.name}</b> · {history.asset.category?.name} · purchased {fmtDate(history.asset.purchaseDate)} for {fmtMoney(history.asset.purchaseCost)} · book value {fmtMoney(history.asset.currentValue)} · <StatusBadge status={history.asset.status} /></p>
          <h6>Assignments</h6><ul>{history.assignments.map((a: any) => <li key={a.id}>{a.employee?.fullName ?? 'Department'} · {fmtDate(a.assignedAt)} → {a.returnedAt ? fmtDate(a.returnedAt) : 'current'} {a.returnCondition && `(${a.returnCondition})`}</li>)}{history.assignments.length === 0 && <li className="text-secondary">None</li>}</ul>
          <h6>Transfers</h6><ul>{history.transfers.map((t: any) => <li key={t.id}>{fmtDate(t.transferDate)} {t.fromLocation} → {t.toLocation} {t.reason}</li>)}{history.transfers.length === 0 && <li className="text-secondary">None</li>}</ul>
          <h6>Maintenance</h6><ul>{history.maintenance.map((m: any) => <li key={m.id}>{fmtDate(m.scheduledDate)} {m.maintenanceType} – {m.status} {fmtMoney(m.cost)}</li>)}{history.maintenance.length === 0 && <li className="text-secondary">None</li>}</ul>
          <h6>Depreciation</h6><ul>{history.depreciation.map((d: any) => <li key={d.id}>{fmtDate(d.periodEnd)}: {fmtMoney(d.amount)} (closing {fmtMoney(d.closingValue)})</li>)}{history.depreciation.length === 0 && <li className="text-secondary">None</li>}</ul>
          <h6>Disposal</h6><ul>{history.disposals.map((d: any) => <li key={d.id}>{fmtDate(d.disposalDate)} {d.method} – {d.status}</li>)}{history.disposals.length === 0 && <li className="text-secondary">None</li>}</ul>
        </div>}
      </Modal>
    </>
  )
}

export function AssetAssignmentsPage() {
  const { can } = useAuth()
  const confirm = useConfirm()
  return (
    <>
      <PageHeader title="Asset assignments" subtitle="Assign assets to employees/departments and record returns. Use Asset register › Assign to create a new assignment." />
      <DataTable endpoint="/assets/assignments" columns={[
        { key: 'asset', label: 'Asset', render: (r) => r.asset ? `${r.asset.assetCode} – ${r.asset.name}` : '' }, { key: 'employee', label: 'Employee', render: (r) => r.employee?.fullName ?? '—' },
        { key: 'assignedAt', label: 'Assigned', render: (r) => fmtDate(r.assignedAt) }, { key: 'expectedReturnDate', label: 'Expected return', render: (r) => fmtDate(r.expectedReturnDate) },
        { key: 'returnedAt', label: 'Returned', render: (r) => r.returnedAt ? `${fmtDate(r.returnedAt)} (${r.returnCondition ?? ''})` : '' }, { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : r.returnedAt ? 'Completed' : 'Pending'} /> },
      ]} actions={(r, reload) => r.isActive && can('asset-assignments', 'Edit') && <button className="btn btn-sm btn-outline-primary" onClick={async () => {
        const c = await confirm({ title: 'Return asset', message: 'Record the return of this asset. Enter condition (Good / Damaged / ...):', input: { label: 'Condition', required: true, placeholder: 'Good' } })
        if (c.ok) { try { await api.post(`/assets/assignments/${r.id}/return`, { condition: c.value }); toast.success('Asset returned'); reload() } catch (e) { applyServerErrors(e) } }
      }}>Return</button>} />
    </>
  )
}

export function DepreciationPage() {
  const [end, setEnd] = useState(new Date().toISOString().slice(0, 10))
  const [key, setKey] = useState(0)
  const { can } = useAuth()
  return (
    <>
      <PageHeader title="Asset depreciation" subtitle="Straight-line or written-down-value depreciation per asset category. Runs are idempotent per period."
        actions={can('asset-depreciation', 'Add') && <div className="input-group"><input type="date" className="form-control" value={end} onChange={(e) => setEnd(e.target.value)} /><button className="btn btn-primary" onClick={async () => { try { const r = await api.post<any>('/assets/depreciation/run', { periodEnd: new Date(end).toISOString() }); toast.success(`${r.assetsProcessed} asset(s) depreciated, total ${fmtMoney(r.totalDepreciation)}`); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Run depreciation</button></div>} />
      <DataTable endpoint="/assets/depreciation" refreshKey={key} columns={[{ key: 'asset', label: 'Asset', render: (r) => `${r.asset?.assetCode} – ${r.asset?.name}` }, { key: 'periodStart', label: 'From', render: (r) => fmtDate(r.periodStart) }, { key: 'periodEnd', label: 'To', render: (r) => fmtDate(r.periodEnd) }, { key: 'method', label: 'Method' }, { key: 'openingValue', label: 'Opening', render: (r) => fmtMoney(r.openingValue) }, { key: 'amount', label: 'Depreciation', render: (r) => fmtMoney(r.amount) }, { key: 'closingValue', label: 'Closing', render: (r) => fmtMoney(r.closingValue) }]} />
    </>
  )
}

export function DisposalsPage() {
  const [form, setForm] = useState<any>(null)
  const [key, setKey] = useState(0)
  const { can } = useAuth()
  return (
    <>
      <PageHeader title="Asset disposal" actions={can('asset-disposals', 'Add') && <button className="btn btn-primary" onClick={() => setForm({ method: 'Scrapped', saleAmount: 0 })}>+ Dispose asset</button>} />
      <DataTable endpoint="/assets/disposals" refreshKey={key} columns={[{ key: 'disposalDate', label: 'Date', render: (r) => fmtDate(r.disposalDate) }, { key: 'asset', label: 'Asset', render: (r) => `${r.asset?.assetCode} – ${r.asset?.name}` }, { key: 'method', label: 'Method' }, { key: 'bookValue', label: 'Book value', render: (r) => fmtMoney(r.bookValue) }, { key: 'saleAmount', label: 'Sale amount', render: (r) => fmtMoney(r.saleAmount) }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> }, { key: 'reason', label: 'Reason' }]} />
      <Modal show={!!form} title="Dispose asset" onClose={() => setForm(null)} footer={<><button className="btn btn-light" onClick={() => setForm(null)}>Cancel</button><button className="btn btn-danger" onClick={async () => { try { const r = await api.post<any>('/assets/disposals', form); toast.success(r.status === 'PendingApproval' ? 'Submitted for approval' : 'Asset disposed'); setForm(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Dispose</button></>}>
        {form && <div className="d-grid gap-3">
          <div><label className="form-label">Asset</label><EntitySelect resource="assets" value={form.assetId} onChange={(v) => setForm({ ...form, assetId: v })} getLabel={(a) => `${a.assetCode} – ${a.name}`} /></div>
          <div><label className="form-label">Method</label><select className="form-select" value={form.method} onChange={(e) => setForm({ ...form, method: e.target.value })}>{['Scrapped', 'Sold', 'Donated', 'Lost', 'Returned to vendor'].map((m) => <option key={m}>{m}</option>)}</select></div>
          <div><label className="form-label">Sale amount</label><input type="number" className="form-control" value={form.saleAmount} onChange={(e) => setForm({ ...form, saleAmount: Number(e.target.value) })} /></div>
          <div><label className="form-label">Reason</label><input className="form-control" value={form.reason ?? ''} onChange={(e) => setForm({ ...form, reason: e.target.value })} /></div>
        </div>}
      </Modal>
    </>
  )
}

// ---------------- Stock views ----------------
export function StockBalancesPage() {
  const [warehouseId, setWarehouseId] = useState<string | null>(null)
  const [categoryId, setCategoryId] = useState<string | null>(null)
  const [nonZero, setNonZero] = useState(true)
  return (
    <>
      <PageHeader title="Current stock" subtitle="Warehouse-wise stock balances maintained by the stock ledger" />
      <DataTable endpoint="/stock/balances" params={{ warehouseId, categoryId, nonZero }} filters={<>
        <div style={{ minWidth: 200 }}><EntitySelect resource="warehouses" value={warehouseId} onChange={setWarehouseId} placeholder="All warehouses" /></div>
        <div style={{ minWidth: 200 }}><EntitySelect resource="categories" value={categoryId} onChange={setCategoryId} placeholder="All categories" /></div>
        <div className="form-check"><input id="nz" type="checkbox" className="form-check-input" checked={nonZero} onChange={(e) => setNonZero(e.target.checked)} /><label htmlFor="nz" className="form-check-label small">Hide zero stock</label></div>
      </>} columns={[
        { key: 'product', label: 'Product', render: (r) => <><div className="fw-semibold">{r.product}</div><div className="small text-secondary">{r.code}</div></> }, { key: 'category', label: 'Category', hideOnMobile: true },
        { key: 'warehouse', label: 'Warehouse' }, { key: 'quantity', label: 'On hand', className: 'text-end', render: (r) => <span className={r.isLow ? 'text-danger fw-semibold' : ''}>{fmtNumber(r.quantity)}</span> },
        { key: 'reservedQuantity', label: 'Reserved', className: 'text-end', render: (r) => fmtNumber(r.reservedQuantity) }, { key: 'available', label: 'Available', className: 'text-end', render: (r) => fmtNumber(r.available) },
        { key: 'averageCost', label: 'Avg cost', className: 'text-end', render: (r) => fmtMoney(r.averageCost), hideOnMobile: true }, { key: 'totalValue', label: 'Value', className: 'text-end', render: (r) => fmtMoney(r.totalValue) },
        { key: 'lastMovementAt', label: 'Last movement', render: (r) => fmtDate(r.lastMovementAt), hideOnMobile: true },
      ]} />
    </>
  )
}

export function StockLedgerPage() {
  const [productId, setProductId] = useState<string | null>(null)
  const [warehouseId, setWarehouseId] = useState<string | null>(null)
  const [type, setType] = useState('')
  return (
    <>
      <PageHeader title="Stock ledger" subtitle="Immutable record of every stock movement. Corrections appear as reversal entries." />
      <DataTable endpoint="/stock/ledger" params={{ productId, warehouseId, transactionType: type || undefined }} filters={<>
        <div style={{ minWidth: 200 }}><EntitySelect resource="products" value={productId} onChange={setProductId} placeholder="All products" /></div>
        <div style={{ minWidth: 180 }}><EntitySelect resource="warehouses" value={warehouseId} onChange={setWarehouseId} placeholder="All warehouses" /></div>
        <select className="form-select form-select-sm w-auto" value={type} onChange={(e) => setType(e.target.value)} aria-label="Type"><option value="">All types</option>{['IN', 'OUT', 'TRANSFER_OUT', 'TRANSFER_IN', 'ADJUSTMENT', 'PURCHASE', 'PURCHASE_RETURN', 'SALES', 'SALES_RETURN', 'OPENING_STOCK', 'PRODUCTION_CONSUMPTION', 'PRODUCTION_OUTPUT', 'DAMAGE', 'EXPIRY', 'LOST', 'REVERSAL'].map((t) => <option key={t}>{t}</option>)}</select>
      </>} columns={[
        { key: 'transactionDate', label: 'Date', render: (r) => fmtDateTime(r.transactionDate) }, { key: 'transactionType', label: 'Type', render: (r) => <span className={`badge ${r.quantity > 0 ? 'text-bg-success' : 'text-bg-danger'}`}>{r.transactionType}</span> },
        { key: 'referenceNumber', label: 'Reference' }, { key: 'product', label: 'Product' }, { key: 'warehouse', label: 'Warehouse' },
        { key: 'quantity', label: 'Qty', className: 'text-end', render: (r) => fmtNumber(r.quantity) }, { key: 'unitCost', label: 'Unit cost', className: 'text-end', render: (r) => fmtMoney(r.unitCost), hideOnMobile: true },
        { key: 'balanceAfter', label: 'Balance', className: 'text-end', render: (r) => fmtNumber(r.balanceAfter) }, { key: 'batchNo', label: 'Batch', hideOnMobile: true },
        { key: 'isReversed', label: '', render: (r) => r.isReversed ? <span className="badge text-bg-secondary">reversed</span> : null },
      ]} />
    </>
  )
}

export function BatchesPage() {
  const [tab, setTab] = useState('batches')
  const [expiring, setExpiring] = useState('')
  const confirm = useConfirm()
  const { can } = useAuth()
  return (
    <>
      <PageHeader title="Batch / serial / expiry" subtitle="FIFO / FEFO cost layers, expiry alerts, serial & IMEI tracking and batch recall" />
      <Tabs active={tab} onChange={setTab} tabs={[{ key: 'batches', label: 'Batches & expiry' }, { key: 'serials', label: 'Serial numbers' }]} />
      {tab === 'batches' ? <DataTable endpoint="/stock/batches" params={{ expiringDays: expiring || undefined }} filters={<select className="form-select form-select-sm w-auto" value={expiring} onChange={(e) => setExpiring(e.target.value)} aria-label="Expiry"><option value="">All batches</option><option value="30">Expiring in 30 days</option><option value="90">Expiring in 90 days</option></select>}
        columns={[{ key: 'product', label: 'Product', render: (r) => r.product?.name }, { key: 'batchNo', label: 'Batch' }, { key: 'warehouse', label: 'Warehouse', render: (r) => r.warehouse?.name },
          { key: 'manufacturingDate', label: 'Mfg', render: (r) => fmtDate(r.manufacturingDate) }, { key: 'expiryDate', label: 'Expiry', render: (r) => <span className={r.expiryDate && new Date(r.expiryDate) < new Date(Date.now() + 30 * 864e5) ? 'text-danger fw-semibold' : ''}>{fmtDate(r.expiryDate)}</span> },
          { key: 'quantityAvailable', label: 'Available', className: 'text-end', render: (r) => fmtNumber(r.quantityAvailable) }, { key: 'unitCost', label: 'Cost', className: 'text-end', render: (r) => fmtMoney(r.unitCost) },
          { key: 'isRecalled', label: 'Recall', render: (r) => r.isRecalled ? <span className="badge text-bg-danger" title={r.recallReason}>Recalled</span> : null }]}
        actions={(r, reload) => !r.isRecalled && can('batches', 'Edit') && <button className="btn btn-sm btn-outline-danger" onClick={async () => {
          const c = await confirm({ title: `Recall batch ${r.batchNo}`, message: 'Recalled batches are blocked from sales issue in all warehouses and users are notified.', input: { label: 'Reason', required: true }, variant: 'danger' })
          if (c.ok) { const res = await api.post<any>('/stock/batches/recall', { reason: c.value }, { productId: r.productId, batchNo: r.batchNo }); toast.warn(`Batch recalled. ${res.soldTransactions.length} sales transaction(s) contained this batch.`); reload() }
        }}>Recall</button>} />
        : <DataTable endpoint="/stock/serials" columns={[{ key: 'product', label: 'Product', render: (r) => r.product?.name }, { key: 'serialNo', label: 'Serial' }, { key: 'imei', label: 'IMEI' }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> }, { key: 'batchNo', label: 'Batch' }, { key: 'warrantyExpiry', label: 'Warranty', render: (r) => fmtDate(r.warrantyExpiry) }]} />}
    </>
  )
}

export function ReservationsPage() {
  const [form, setForm] = useState<any>(null)
  const [key, setKey] = useState(0)
  const { can } = useAuth()
  return (
    <>
      <PageHeader title="Stock reservations" subtitle="Reserved stock is excluded from available quantity. Sales orders reserve automatically on confirmation." actions={can('stock-reservations', 'Add') && <button className="btn btn-primary" onClick={() => setForm({ quantity: 1 })}>+ Reserve stock</button>} />
      <DataTable endpoint="/stock/reservations" refreshKey={key} columns={[{ key: 'createdAt', label: 'Date', render: (r) => fmtDate(r.createdAt) }, { key: 'product', label: 'Product', render: (r) => r.product?.name }, { key: 'quantity', label: 'Qty', render: (r) => fmtNumber(r.quantity) }, { key: 'referenceType', label: 'Source' }, { key: 'referenceNumber', label: 'Reference' }, { key: 'expiresAt', label: 'Expires', render: (r) => fmtDate(r.expiresAt) }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status === 'Active' ? 'Active' : r.status} /> }]}
        actions={(r, reload) => r.status === 'Active' && can('stock-reservations', 'Edit') && <button className="btn btn-sm btn-outline-secondary" onClick={async () => { await api.post(`/stock/reservations/${r.id}/release`); toast.success('Released'); reload() }}>Release</button>} />
      <Modal show={!!form} title="Reserve stock" onClose={() => setForm(null)} footer={<><button className="btn btn-light" onClick={() => setForm(null)}>Cancel</button><button className="btn btn-primary" onClick={async () => { try { await api.post('/stock/reservations', { ...form, expiresAt: form.expiresAt ? new Date(form.expiresAt).toISOString() : null }); toast.success('Stock reserved'); setForm(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Reserve</button></>}>
        {form && <div className="d-grid gap-3">
          <div><label className="form-label">Product</label><EntitySelect resource="products" value={form.productId} onChange={(v) => setForm({ ...form, productId: v })} /></div>
          <div><label className="form-label">Warehouse</label><EntitySelect resource="warehouses" value={form.warehouseId} onChange={(v) => setForm({ ...form, warehouseId: v })} /></div>
          <div><label className="form-label">Quantity</label><input type="number" className="form-control" value={form.quantity} onChange={(e) => setForm({ ...form, quantity: Number(e.target.value) })} /></div>
          <div><label className="form-label">Reference</label><input className="form-control" value={form.reference ?? ''} onChange={(e) => setForm({ ...form, reference: e.target.value })} /></div>
          <div><label className="form-label">Expires</label><input type="date" className="form-control" value={form.expiresAt ?? ''} onChange={(e) => setForm({ ...form, expiresAt: e.target.value })} /></div>
        </div>}
      </Modal>
    </>
  )
}

export function ReorderPage() {
  return (
    <>
      <PageHeader title="Reorder alerts" subtitle="Products at or below reorder level with suggested purchase quantities (net of reservations and open purchase orders)" />
      <DataTable endpoint="/stock/reorder" clientSide pageSize={50} columns={[
        { key: 'name', label: 'Product', render: (r) => <><div className="fw-semibold">{r.name}</div><div className="small text-secondary">{r.code}</div></> },
        { key: 'severity', label: 'Severity', render: (r) => <span className={`badge text-bg-${r.severity === 'out' ? 'danger' : r.severity === 'critical' ? 'warning' : 'info'}`}>{r.severity}</span> },
        { key: 'stock', label: 'On hand', className: 'text-end', render: (r) => fmtNumber(r.stock) }, { key: 'reserved', label: 'Reserved', className: 'text-end', render: (r) => fmtNumber(r.reserved) },
        { key: 'reorderLevel', label: 'Reorder level', className: 'text-end', render: (r) => fmtNumber(r.reorderLevel) }, { key: 'onOrder', label: 'On order', className: 'text-end', render: (r) => fmtNumber(r.onOrder) },
        { key: 'suggested', label: 'Suggested qty', className: 'text-end fw-semibold', render: (r) => fmtNumber(r.suggested) }, { key: 'estimatedCost', label: 'Est. cost', className: 'text-end', render: (r) => fmtMoney(r.estimatedCost) },
      ]} />
    </>
  )
}
