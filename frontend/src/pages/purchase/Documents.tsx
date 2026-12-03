import { useEffect, useMemo, useRef, useState } from 'react'
import { Link, useNavigate, useParams, useSearchParams } from 'react-router-dom'
import { toast } from '../../utils/notify'
import { FileDown, Plus, Printer, ScanBarcode, Trash2 } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { EntitySelect, applyServerErrors } from '../../components/forms'
import { ErrorState, KeyValue, PageHeader, Skeleton, StatusBadge, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney, fmtNumber, humanize, toInputDate, today } from '../../utils/format'
import { GstPanel, gstApplicable } from '../erp/Gst'

export interface Caps { key: string; title: string; moduleCode: string; party: string; hasWarehouse: boolean; hasToWarehouse: boolean; affectsStock: boolean; postLabel: string; sources: string[]; approvable: boolean; pricing: boolean }

let capsCache: Caps[] | null = null
export function useCaps(type: string) {
  const [caps, setCaps] = useState<Caps | null>(capsCache?.find((c) => c.key === type) ?? null)
  useEffect(() => {
    if (capsCache) { setCaps(capsCache.find((c) => c.key === type) ?? null); return }
    api.get<Caps[]>('/documents/types').then((c) => { capsCache = c; setCaps(c.find((x) => x.key === type) ?? null) })
  }, [type])
  return caps
}

const FOLLOW_UPS: Record<string, { type: string; label: string }[]> = {
  'purchase-requisitions': [{ type: 'purchase-quotations', label: 'Create supplier quotation' }, { type: 'purchase-orders', label: 'Create purchase order' }],
  'purchase-quotations': [{ type: 'purchase-orders', label: 'Create purchase order' }],
  'purchase-orders': [{ type: 'goods-receipts', label: 'Receive goods (GRN)' }],
  'goods-receipts': [{ type: 'purchase-invoices', label: 'Create purchase invoice' }, { type: 'purchase-returns', label: 'Create purchase return' }],
  'sales-quotations': [{ type: 'sales-orders', label: 'Create sales order' }],
  'sales-orders': [{ type: 'sales-invoices', label: 'Create invoice' }, { type: 'delivery-challans', label: 'Create delivery challan' }],
  'online-orders': [{ type: 'sales-invoices', label: 'Create invoice' }, { type: 'delivery-challans', label: 'Create delivery challan' }],
  'delivery-challans': [{ type: 'sales-invoices', label: 'Create invoice' }],
  'sales-invoices': [{ type: 'sales-returns', label: 'Create sales return' }],
}

const HEADER_EXTRAS: Record<string, { name: string; label: string; type: 'date' | 'text' | 'select' | 'number'; options?: string[] }[]> = {
  'purchase-requisitions': [{ name: 'requiredBy', label: 'Required by', type: 'date' }, { name: 'purpose', label: 'Purpose', type: 'text' }],
  'purchase-quotations': [{ name: 'validUntil', label: 'Valid until', type: 'date' }, { name: 'deliveryDays', label: 'Delivery days', type: 'number' }],
  'purchase-orders': [{ name: 'expectedDate', label: 'Expected delivery', type: 'date' }, { name: 'paymentTerms', label: 'Payment terms', type: 'text' }, { name: 'shippingAddress', label: 'Ship to', type: 'text' }],
  'goods-receipts': [{ name: 'supplierInvoiceNo', label: 'Supplier invoice no.', type: 'text' }, { name: 'vehicleNo', label: 'Vehicle no.', type: 'text' }],
  'purchase-invoices': [{ name: 'supplierInvoiceNo', label: 'Supplier invoice no.', type: 'text' }, { name: 'dueDate', label: 'Due date', type: 'date' }],
  'purchase-returns': [{ name: 'returnReason', label: 'Return reason', type: 'text' }],
  'sales-quotations': [{ name: 'validUntil', label: 'Valid until', type: 'date' }, { name: 'priceList', label: 'Price list', type: 'select', options: ['Retail', 'Wholesale'] }],
  'sales-orders': [{ name: 'deliveryDate', label: 'Delivery date', type: 'date' }, { name: 'priceList', label: 'Price list', type: 'select', options: ['Retail', 'Wholesale'] }, { name: 'shippingAddress', label: 'Ship to', type: 'text' }],
  'online-orders': [{ name: 'channel', label: 'Channel', type: 'select', options: ['Online', 'Marketplace'] }, { name: 'externalOrderNo', label: 'Marketplace / web order no.', type: 'text' }, { name: 'deliveryDate', label: 'Promised delivery', type: 'date' }, { name: 'shippingAddress', label: 'Ship to', type: 'text' }],
  'sales-invoices': [{ name: 'dueDate', label: 'Due date', type: 'date' }, { name: 'priceList', label: 'Price list', type: 'select', options: ['Retail', 'Wholesale'] }, { name: 'placeOfSupply', label: 'Place of supply', type: 'text' }, { name: 'billingAddress', label: 'Billing address', type: 'text' }],
  'delivery-challans': [{ name: 'vehicleNo', label: 'Vehicle no.', type: 'text' }, { name: 'transporter', label: 'Transporter', type: 'text' }, { name: 'shippingAddress', label: 'Ship to', type: 'text' }],
  'sales-returns': [{ name: 'returnReason', label: 'Return reason', type: 'text' }],
  'stock-outward': [{ name: 'issuedTo', label: 'Issued to (person / purpose)', type: 'text' }],
  'stock-adjustments': [{ name: 'adjustmentType', label: 'Adjustment type', type: 'select', options: ['Increase', 'Decrease', 'Damage', 'Expiry', 'Lost', 'Reconciliation'] }, { name: 'reason', label: 'Reason', type: 'text' }],
  'stock-audits': [{ name: 'isCycleCount', label: 'Count type', type: 'select', options: ['Full', 'Cycle'] }],
}

export function DocumentListPage() {
  const { type = '' } = useParams()
  const caps = useCaps(type)
  const { can } = useAuth()
  const navigate = useNavigate()
  const [status, setStatus] = useState('')
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  if (!caps) return <Skeleton rows={6} />
  const isOnline = type === 'online-orders'
  return (
    <>
      <PageHeader title={caps.title} subtitle={caps.affectsStock ? 'Posting updates the stock ledger automatically.' : undefined}
        actions={can(caps.moduleCode, 'Add') && <Link to={`/app/documents/${type}/new`} className="btn btn-primary"><Plus size={16} /> New</Link>} />
      <DataTable endpoint={`/documents/${type}`} params={{ status: status || undefined, dateFrom: from || undefined, dateTo: to || undefined }} onRowClick={(r) => navigate(`/app/documents/${type}/${r.id}`)}
        searchPlaceholder="Search number, reference…"
        filters={<>
          <select className="form-select form-select-sm w-auto" value={status} onChange={(e) => setStatus(e.target.value)} aria-label="Status"><option value="">All statuses</option>{['Draft', 'PendingApproval', 'Approved', 'Rejected', 'Posted', 'PartiallyProcessed', 'Completed', 'Cancelled'].map((s) => <option key={s} value={s}>{humanize(s)}</option>)}</select>
          <input type="date" className="form-control form-control-sm w-auto" value={from} onChange={(e) => setFrom(e.target.value)} aria-label="From" />
          <input type="date" className="form-control form-control-sm w-auto" value={to} onChange={(e) => setTo(e.target.value)} aria-label="To" />
        </>}
        columns={[
          { key: 'number', label: 'Number', sortable: true, render: (r) => <span className="fw-semibold">{r.number}</span> },
          { key: 'documentDate', label: 'Date', sortable: true, render: (r) => fmtDate(r.documentDate) },
          ...(caps.party !== 'none' ? [{ key: 'party', label: humanize(caps.party) }] : []),
          ...(caps.hasWarehouse ? [{ key: 'warehouse', label: caps.hasToWarehouse ? 'From' : 'Warehouse' }] : []),
          ...(caps.hasToWarehouse ? [{ key: 'toWarehouse', label: 'To' }] : []),
          ...(isOnline ? [{ key: 'fulfil', label: 'Fulfilment', render: (r: any) => <><StatusBadge status={r.extra?.fulfilmentStatus} /> <span className="small">{r.extra?.externalOrderNo}</span></> }] : []),
          { key: 'sourceDocumentNumber', label: 'Against', hideOnMobile: true },
          ...(caps.pricing ? [{ key: 'grandTotal', label: 'Total', className: 'text-end', sortable: true, render: (r: any) => fmtMoney(r.grandTotal) }] : []),
          ...(type.endsWith('invoices') ? [{ key: 'balance', label: 'Balance', className: 'text-end', render: (r: any) => fmtMoney(r.extra?.balance) }] : []),
          { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
        ]} />
    </>
  )
}

interface Line { productId: string | null; productName?: string; description?: string; unitId?: string | null; quantity: number; rate: number | null; discountPercent: number; taxPercent: number | null; batchNo?: string; expiryDate?: string; manufacturingDate?: string; serialNumbers?: string; sourceLineId?: string | null; systemQuantity?: number | null; direction?: number; trackBatch?: boolean; trackSerial?: boolean; trackExpiry?: boolean }

const emptyLine = (): Line => ({ productId: null, quantity: 1, rate: null, discountPercent: 0, taxPercent: null, direction: 1 })

export function DocumentEditorPage() {
  const { type = '', id } = useParams()
  const [params] = useSearchParams()
  const caps = useCaps(type)
  const navigate = useNavigate()
  const [header, setHeader] = useState<any>({ documentDate: today() })
  const [lines, setLines] = useState<Line[]>([emptyLine()])
  const [loading, setLoading] = useState(!!id || !!params.get('sourceId'))
  const [saving, setSaving] = useState(false)
  const [scan, setScan] = useState('')
  const scanRef = useRef<HTMLInputElement>(null)

  useEffect(() => {
    if (id) {
      api.get<any>(`/documents/${type}/${id}`).then(({ document: d }) => {
        setHeader({ ...d, documentDate: toInputDate(d.documentDate), isCycleCount: d.isCycleCount ? 'Cycle' : 'Full', ...Object.fromEntries(['dueDate', 'expectedDate', 'validUntil', 'requiredBy', 'deliveryDate'].map((k) => [k, toInputDate(d[k])])) })
        setLines(d.items.map((i: any) => ({ ...i, productName: i.product?.name, expiryDate: toInputDate(i.expiryDate), manufacturingDate: toInputDate(i.manufacturingDate), trackBatch: i.product?.trackBatch, trackSerial: i.product?.trackSerial, trackExpiry: i.product?.trackExpiry })))
      }).finally(() => setLoading(false))
    } else if (params.get('sourceId')) {
      const src = params.get('source')!
      api.get<any>(`/documents/${src}/${params.get('sourceId')}/pending-lines`).then((p) => {
        setHeader((h: any) => ({ ...h, sourceDocumentId: p.id, sourceDocumentType: src === 'online-orders' ? 'sales-orders' : src, sourceDocumentNumber: p.number, supplierId: p.supplierId, customerId: p.customerId, warehouseId: p.warehouseId }))
        setLines(p.items.map((i: any) => ({ ...i, productName: i.productName, expiryDate: toInputDate(i.expiryDate), manufacturingDate: toInputDate(i.manufacturingDate) })))
        if (p.items.length === 0) toast.info('All lines of the source document have already been processed.')
      }).catch(applyServerErrors).finally(() => setLoading(false))
    }
  }, [id, type, params])

  const totals = useMemo(() => {
    let sub = 0, disc = 0, tax = 0
    for (const l of lines) {
      const g = l.quantity * (l.rate ?? 0); const d = g * (l.discountPercent || 0) / 100; const t = (g - d) * (l.taxPercent ?? 0) / 100
      sub += g; disc += d; tax += t
    }
    return { sub, disc, tax, total: sub - disc + tax + Number(header.otherCharges || 0) }
  }, [lines, header.otherCharges])

  if (!caps || loading) return <Skeleton rows={8} />
  const setLine = (i: number, patch: Partial<Line>) => setLines((ls) => ls.map((l, j) => (j === i ? { ...l, ...patch } : l)))
  const isSales = caps.party === 'customer'
  const onProduct = (i: number, row: any) => {
    if (!row) { setLine(i, { productId: null }); return }
    const rate = caps.key.startsWith('stock-') || caps.key === 'opening-stock' ? row.purchasePrice : isSales ? (header.priceList === 'Wholesale' && row.wholesalePrice > 0 ? row.wholesalePrice : row.sellingPrice) : row.purchasePrice
    setLine(i, { productId: row.id, productName: row.name, unitId: row.unitId, rate, taxPercent: caps.pricing ? row.gstRate : 0, trackBatch: row.trackBatch, trackSerial: row.trackSerial, trackExpiry: row.trackExpiry })
  }
  const addByScan = async () => {
    if (!scan.trim()) return
    try {
      const r = await api.get<any>('/products/lookup', { code: scan.trim(), warehouseId: header.warehouseId })
      const existing = lines.findIndex((l) => l.productId === r.product.id)
      if (existing >= 0 && !r.serial) setLine(existing, { quantity: lines[existing].quantity + Number(r.packQuantity || 1) })
      else {
        const blank = lines.findIndex((l) => !l.productId)
        const line: Line = { ...emptyLine(), quantity: Number(r.packQuantity || 1), serialNumbers: r.serial?.serialNo }
        const idx = blank >= 0 ? blank : lines.length
        setLines((ls) => (blank >= 0 ? ls.map((l, j) => (j === blank ? line : l)) : [...ls, line]))
        setTimeout(() => onProduct(idx, r.product), 0)
      }
      toast.success(`Added ${r.product.name}`)
    } catch (e) { applyServerErrors(e) }
    setScan(''); scanRef.current?.focus()
  }
  const loadCountSheet = async () => {
    if (!header.warehouseId) { toast.warn('Select the warehouse first'); return }
    const rows = await api.get<any[]>('/documents/stock-audits/count-sheet', { warehouseId: header.warehouseId, categoryId: header.categoryId })
    setLines(rows.map((r) => ({ ...emptyLine(), productId: r.productId, productName: r.productName, systemQuantity: r.systemQuantity, quantity: r.systemQuantity, rate: 0 })))
    toast.info(`${rows.length} products loaded. Enter the counted quantities.`)
  }

  const save = async () => {
    setSaving(true)
    const body = {
      ...header, documentDate: header.documentDate ? new Date(header.documentDate).toISOString() : null,
      ...Object.fromEntries(['dueDate', 'expectedDate', 'validUntil', 'requiredBy', 'deliveryDate'].map((k) => [k, header[k] ? new Date(header[k]).toISOString() : null])),
      isCycleCount: header.isCycleCount === 'Cycle', otherCharges: Number(header.otherCharges || 0), deliveryDays: header.deliveryDays ? Number(header.deliveryDays) : null,
      items: lines.filter((l) => l.productId).map((l) => ({ ...l, rate: l.rate ?? null, expiryDate: l.expiryDate ? new Date(l.expiryDate).toISOString() : null, manufacturingDate: l.manufacturingDate ? new Date(l.manufacturingDate).toISOString() : null })),
    }
    try {
      const r = id ? await api.put<any>(`/documents/${type}/${id}`, body) : await api.post<any>(`/documents/${type}`, body)
      toast.success(`${r.number} saved`)
      navigate(`/app/documents/${type}/${r.id}`)
    } catch (e) { applyServerErrors(e) } finally { setSaving(false) }
  }

  const H = (name: string, label: string, node: React.ReactNode, col = 3) => <div className={`col-sm-6 col-lg-${col}`} key={name}><label className="form-label" htmlFor={`h-${name}`}>{label}</label>{node}</div>
  const showBatch = lines.some((l) => l.trackBatch || l.trackExpiry || l.batchNo) || ['goods-receipts', 'stock-inward', 'opening-stock'].includes(type)
  const showSerial = lines.some((l) => l.trackSerial || l.serialNumbers)
  const isAudit = type === 'stock-audits'
  const isRecon = type === 'stock-adjustments' && header.adjustmentType === 'Reconciliation'

  return (
    <>
      <PageHeader title={`${id ? 'Edit' : 'New'} ${caps.title.replace(/s$/, '').replace(/ies$/, 'y')}`} breadcrumbs={[{ label: caps.title, to: `/app/documents/${type}` }, { label: id ? header.number : 'New' }]}
        subtitle={header.sourceDocumentNumber && <>Against <b>{header.sourceDocumentNumber}</b></>} />
      <div className="card mb-3"><div className="card-body"><div className="row g-3">
        {H('documentDate', 'Date', <input id="h-documentDate" type="date" className="form-control" value={header.documentDate ?? ''} onChange={(e) => setHeader({ ...header, documentDate: e.target.value })} />)}
        {caps.party === 'supplier' && H('supplierId', 'Supplier *', <EntitySelect inputId="h-supplierId" resource="suppliers" value={header.supplierId} onChange={(v) => setHeader({ ...header, supplierId: v })} />, 5)}
        {caps.party === 'customer' && H('customerId', 'Customer *', <EntitySelect inputId="h-customerId" resource="customers" value={header.customerId} onChange={(v, row) => setHeader({ ...header, customerId: v, shippingAddress: header.shippingAddress || row?.shippingAddress, billingAddress: header.billingAddress || row?.billingAddress, priceList: row?.customerType === 'Wholesale' ? 'Wholesale' : header.priceList })} />, 5)}
        {type === 'stock-inward' && H('supplierId', 'Supplier (optional)', <EntitySelect resource="suppliers" value={header.supplierId} onChange={(v) => setHeader({ ...header, supplierId: v })} />, 4)}
        {caps.hasWarehouse && H('warehouseId', caps.hasToWarehouse ? 'From warehouse *' : `Warehouse${caps.affectsStock ? ' *' : ''}`, <EntitySelect inputId="h-warehouseId" resource="warehouses" value={header.warehouseId} onChange={(v) => setHeader({ ...header, warehouseId: v })} />, 4)}
        {caps.hasToWarehouse && H('toWarehouseId', 'To warehouse *', <EntitySelect inputId="h-toWarehouseId" resource="warehouses" value={header.toWarehouseId} onChange={(v) => setHeader({ ...header, toWarehouseId: v })} />, 4)}
        {['purchase-requisitions', 'stock-outward'].includes(type) && H('departmentId', 'Department', <EntitySelect resource="departments" value={header.departmentId} onChange={(v) => setHeader({ ...header, departmentId: v })} />, 4)}
        {isAudit && H('categoryId', 'Category (optional)', <EntitySelect resource="categories" value={header.categoryId} onChange={(v) => setHeader({ ...header, categoryId: v })} />, 4)}
        {(HEADER_EXTRAS[type] ?? []).map((f) => H(f.name, f.label, f.type === 'select'
          ? <select id={`h-${f.name}`} className="form-select" value={header[f.name] ?? f.options![0]} onChange={(e) => setHeader({ ...header, [f.name]: e.target.value })}>{f.options!.map((o) => <option key={o}>{o}</option>)}</select>
          : <input id={`h-${f.name}`} type={f.type} className="form-control" value={header[f.name] ?? ''} onChange={(e) => setHeader({ ...header, [f.name]: e.target.value })} />))}
        {H('reference', 'Reference', <input id="h-reference" className="form-control" value={header.reference ?? ''} onChange={(e) => setHeader({ ...header, reference: e.target.value })} />)}
        {H('remarks', 'Remarks', <input id="h-remarks" className="form-control" value={header.remarks ?? ''} onChange={(e) => setHeader({ ...header, remarks: e.target.value })} />, 6)}
      </div></div></div>

      <div className="card mb-3">
        <div className="card-header bg-transparent d-flex flex-wrap gap-2 align-items-center">
          <strong className="me-auto">Items</strong>
          {isAudit && <button className="btn btn-sm btn-outline-primary" onClick={loadCountSheet}>Load count sheet</button>}
          <div className="input-group input-group-sm" style={{ maxWidth: 300 }}>
            <span className="input-group-text"><ScanBarcode size={14} /></span>
            <input ref={scanRef} className="form-control" placeholder="Scan barcode / SKU / serial…" value={scan} onChange={(e) => setScan(e.target.value)} onKeyDown={(e) => { if (e.key === 'Enter') { e.preventDefault(); addByScan() } }} aria-label="Scan barcode" />
          </div>
        </div>
        <div className="table-responsive">
          <table className="table table-sm align-middle mb-0">
            <thead><tr>
              <th style={{ minWidth: 240 }}>Product</th>
              {isAudit && <th className="text-end">System qty</th>}
              {isRecon && <th>Direction</th>}
              <th style={{ width: 110 }}>{isAudit ? 'Counted qty' : 'Qty'}</th>
              {!isAudit && <th style={{ width: 120 }}>{caps.pricing ? 'Rate' : 'Unit cost'}</th>}
              {caps.pricing && <><th style={{ width: 80 }}>Disc %</th><th style={{ width: 80 }}>GST %</th></>}
              {showBatch && <><th style={{ width: 120 }}>Batch</th><th style={{ width: 140 }}>Expiry</th></>}
              {showSerial && <th style={{ minWidth: 160 }}>Serial / IMEI (comma sep.)</th>}
              {isAudit ? <th className="text-end">Variance</th> : <th className="text-end">Amount</th>}
              <th></th>
            </tr></thead>
            <tbody>
              {lines.map((l, i) => {
                const gross = l.quantity * (l.rate ?? 0); const net = gross - gross * (l.discountPercent || 0) / 100; const amt = net + net * (l.taxPercent ?? 0) / 100
                return (
                  <tr key={i}>
                    <td>{l.sourceLineId ? <span className="small">{l.productName}</span> : <EntitySelect resource="products" value={l.productId} onChange={(_, row) => onProduct(i, row)} />}</td>
                    {isAudit && <td className="text-end">{fmtNumber(l.systemQuantity ?? 0)}</td>}
                    {isRecon && <td><select className="form-select form-select-sm" value={l.direction} onChange={(e) => setLine(i, { direction: Number(e.target.value) })}><option value={1}>+ Increase</option><option value={-1}>− Decrease</option></select></td>}
                    <td><input type="number" min={0} step="any" className="form-control form-control-sm" value={l.quantity} onChange={(e) => setLine(i, { quantity: Number(e.target.value) })} aria-label="Quantity" /></td>
                    {!isAudit && <td><input type="number" min={0} step="any" className="form-control form-control-sm" value={l.rate ?? ''} onChange={(e) => setLine(i, { rate: e.target.value === '' ? null : Number(e.target.value) })} aria-label="Rate" /></td>}
                    {caps.pricing && <><td><input type="number" min={0} max={100} className="form-control form-control-sm" value={l.discountPercent} onChange={(e) => setLine(i, { discountPercent: Number(e.target.value) })} aria-label="Discount" /></td>
                      <td><input type="number" min={0} className="form-control form-control-sm" value={l.taxPercent ?? ''} onChange={(e) => setLine(i, { taxPercent: e.target.value === '' ? null : Number(e.target.value) })} aria-label="GST" /></td></>}
                    {showBatch && <><td><input className="form-control form-control-sm" value={l.batchNo ?? ''} onChange={(e) => setLine(i, { batchNo: e.target.value })} placeholder={l.trackBatch ? 'required' : ''} aria-label="Batch" /></td>
                      <td><input type="date" className="form-control form-control-sm" value={l.expiryDate ?? ''} onChange={(e) => setLine(i, { expiryDate: e.target.value })} aria-label="Expiry" /></td></>}
                    {showSerial && <td><input className="form-control form-control-sm" value={l.serialNumbers ?? ''} onChange={(e) => setLine(i, { serialNumbers: e.target.value })} placeholder={l.trackSerial ? `${l.quantity} serial(s)` : ''} aria-label="Serials" /></td>}
                    <td className="text-end text-nowrap">{isAudit ? <span className={(l.quantity - (l.systemQuantity ?? 0)) !== 0 ? 'text-danger fw-semibold' : ''}>{fmtNumber(l.quantity - (l.systemQuantity ?? 0))}</span> : fmtMoney(caps.pricing ? amt : gross)}</td>
                    <td><button className="btn btn-sm btn-link text-danger" onClick={() => setLines(lines.filter((_, j) => j !== i))} aria-label="Remove line"><Trash2 size={14} /></button></td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
        <div className="card-footer bg-transparent d-flex flex-wrap gap-3 align-items-start">
          <button className="btn btn-sm btn-light" onClick={() => setLines([...lines, emptyLine()])}><Plus size={14} /> Add line</button>
          {caps.pricing && <div className="ms-auto small" style={{ minWidth: 240 }}>
            <div className="d-flex justify-content-between"><span>Sub total</span><span>{fmtMoney(totals.sub)}</span></div>
            <div className="d-flex justify-content-between"><span>Discount</span><span>−{fmtMoney(totals.disc)}</span></div>
            <div className="d-flex justify-content-between"><span>GST</span><span>{fmtMoney(totals.tax)}</span></div>
            <div className="d-flex justify-content-between align-items-center"><span>Other charges</span><input type="number" className="form-control form-control-sm text-end" style={{ width: 110 }} value={header.otherCharges ?? 0} onChange={(e) => setHeader({ ...header, otherCharges: e.target.value })} aria-label="Other charges" /></div>
            <div className="d-flex justify-content-between fw-bold fs-6 border-top mt-1 pt-1"><span>Grand total</span><span>{fmtMoney(totals.total)}</span></div>
          </div>}
        </div>
      </div>
      <div className="d-flex justify-content-end gap-2">
        <button className="btn btn-light" onClick={() => navigate(-1)}>Cancel</button>
        <button className="btn btn-primary" onClick={save} disabled={saving}>{saving ? 'Saving…' : 'Save draft'}</button>
      </div>
    </>
  )
}

export function DocumentViewPage() {
  const { type = '', id = '' } = useParams()
  const caps = useCaps(type)
  const { can } = useAuth()
  const confirm = useConfirm()
  const navigate = useNavigate()
  const [data, setData] = useState<any>(null)
  const [err, setErr] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const load = () => api.get(`/documents/${type}/${id}`).then(setData).catch((e) => setErr(e.message))
  useEffect(() => { load() }, [type, id]) // eslint-disable-line react-hooks/exhaustive-deps
  if (err) return <ErrorState message={err} onRetry={load} />
  if (!data || !caps) return <Skeleton rows={8} />
  const d = data.document
  const act = async (fn: () => Promise<any>, ok: string) => { setBusy(true); try { await fn(); toast.success(ok); await load() } catch (e) { applyServerErrors(e) } finally { setBusy(false) } }
  const m = caps.moduleCode
  const party = d.supplier?.name ?? d.customer?.name

  return (
    <>
      <PageHeader title={`${d.number}`} breadcrumbs={[{ label: caps.title, to: `/app/documents/${type}` }, { label: d.number }]}
        subtitle={<><StatusBadge status={d.status} /> {fmtDate(d.documentDate)} {party && `· ${party}`} {d.sourceDocumentNumber && `· against ${d.sourceDocumentNumber}`} {d.creditNoteNumber && `· Credit note ${d.creditNoteNumber}`}</>}
        actions={<>
          {['Draft', 'Rejected'].includes(d.status) && can(m, 'Edit') && <Link className="btn btn-outline-primary btn-sm" to={`/app/documents/${type}/${id}/edit`}>Edit</Link>}
          {['Draft', 'Rejected'].includes(d.status) && caps.approvable && can(m, 'Edit') && <button className="btn btn-outline-warning btn-sm" disabled={busy} onClick={() => act(() => api.post(`/documents/${type}/${id}/submit`), 'Submitted')}>Submit for approval</button>}
          {['Draft', 'Approved'].includes(d.status) && can(m, 'Add') && <button className="btn btn-success btn-sm" disabled={busy} onClick={async () => { if ((await confirm({ message: `${caps.postLabel} ${d.number}?${caps.affectsStock ? ' Stock will be updated in the ledger.' : ''}`, variant: 'success', confirmText: caps.postLabel })).ok) act(() => api.post(`/documents/${type}/${id}/post`), `${d.number}: ${caps.postLabel} done`) }}>{caps.postLabel}</button>}
          {can(m, 'Print') && <><button className="btn btn-outline-secondary btn-sm" onClick={() => api.openBlob(`/documents/${type}/${id}/pdf`)}><Printer size={14} /> Print</button>
            <button className="btn btn-outline-secondary btn-sm" onClick={() => api.download(`/documents/${type}/${id}/pdf`)}><FileDown size={14} /> PDF</button></>}
          {d.status !== 'Cancelled' && can(m, 'Delete') && <button className="btn btn-outline-danger btn-sm" disabled={busy} onClick={async () => {
            const c = await confirm({ title: 'Cancel document', message: ['Posted', 'Completed', 'PartiallyProcessed'].includes(d.status) ? 'Posted stock movements will be reversed with reversal entries (history is preserved).' : 'Cancel this document?', input: { label: 'Reason', required: true }, variant: 'danger', confirmText: 'Cancel document' })
            if (c.ok) act(() => api.post(`/documents/${type}/${id}/cancel`, { reason: c.value }), 'Cancelled')
          }}>Cancel</button>}
          {d.status === 'Draft' && can(m, 'Delete') && <button className="btn btn-link text-danger btn-sm" onClick={async () => { if ((await confirm({ message: 'Delete this draft?', variant: 'danger' })).ok) { await api.del(`/documents/${type}/${id}`); navigate(`/app/documents/${type}`) } }}>Delete draft</button>}
        </>} />
      {['Posted', 'Approved', 'PartiallyProcessed', 'Completed'].includes(d.status) && (FOLLOW_UPS[type] ?? []).length > 0 && (
        <div className="alert alert-light border d-flex flex-wrap gap-2 align-items-center py-2">
          <span className="small text-secondary me-2">Next steps:</span>
          {FOLLOW_UPS[type].filter((f) => can(f.type, 'Add') || can(f.type === 'goods-receipts' ? 'goods-receipts' : f.type, 'Add')).map((f) => <Link key={f.type} className="btn btn-sm btn-primary" to={`/app/documents/${f.type}/new?source=${type}&sourceId=${id}`}>{f.label}</Link>)}
          {type === 'purchase-requisitions' && <Link className="btn btn-sm btn-outline-secondary" to={`/app/quotation-compare/${id}`}>Compare quotations</Link>}
        </div>
      )}
      {(type === 'online-orders' || (type === 'sales-orders' && d.channel !== 'Direct')) && d.status !== 'Draft' && d.status !== 'Cancelled' && <Fulfilment type={type} d={d} onSaved={load} />}
      {type === 'purchase-quotations' && d.status !== 'Cancelled' && can(m, 'Approve') && !d.isSelected && <div className="mb-3"><button className="btn btn-sm btn-outline-success" onClick={() => act(() => api.post(`/documents/${type}/${id}/actions/select`, {}), 'Quotation selected')}>Select this quotation</button></div>}
      <div className="card mb-3"><div className="card-body">
        <KeyValue items={[
          ['Status', <StatusBadge status={d.status} />], ['Date', fmtDate(d.documentDate)], ['Reference', d.reference], ['Remarks', d.remarks],
          ...(d.reason ? [['Reason', d.reason]] as [string, any][] : []), ...(d.adjustmentType ? [['Adjustment type', d.adjustmentType]] as [string, any][] : []),
          ...(d.postedAt ? [['Posted', fmtDateTime(d.postedAt)]] as [string, any][] : []), ...(d.cancellationReason ? [['Cancellation', d.cancellationReason]] as [string, any][] : []),
          ...(d.paidAmount !== undefined ? [['Paid / received', fmtMoney(d.paidAmount)], ['Balance', fmtMoney(d.grandTotal - d.paidAmount)]] as [string, any][] : []),
          ...(d.varianceValue !== undefined ? [['Variance value', fmtMoney(d.varianceValue)]] as [string, any][] : []),
        ]} />
      </div></div>
      {gstApplicable(type) && ['Posted', 'Completed', 'PartiallyProcessed'].includes(d.status) && <GstPanel type={type} id={id} doc={d} />}
      <div className="card mb-3"><div className="table-responsive"><table className="table table-sm mb-0 table-cards">
        <thead><tr><th>#</th><th>Product</th>{type === 'stock-audits' && <th className="text-end">System</th>}<th className="text-end">{type === 'stock-audits' ? 'Counted' : 'Qty'}</th><th className="text-end">Processed</th>{caps.pricing && <><th className="text-end">Rate</th><th className="text-end">Disc</th><th className="text-end">GST</th></>}<th>Batch / Serial</th><th className="text-end">Amount</th></tr></thead>
        <tbody>{d.items.map((l: any) => <tr key={l.id}>
          <td data-label="#">{l.lineNo}</td><td data-label="Product">{l.product?.name}<div className="small text-secondary">{l.product?.code}</div></td>
          {type === 'stock-audits' && <td data-label="System" className="text-end">{fmtNumber(l.systemQuantity)}</td>}
          <td data-label="Qty" className="text-end">{fmtNumber(l.quantity)}</td><td data-label="Processed" className="text-end">{fmtNumber(l.processedQuantity)}</td>
          {caps.pricing && <><td data-label="Rate" className="text-end">{fmtMoney(l.rate)}</td><td data-label="Disc" className="text-end">{fmtMoney(l.discountAmount)}</td><td data-label="GST" className="text-end">{fmtMoney(l.taxAmount)} <span className="small text-secondary">({l.taxPercent}%)</span></td></>}
          <td data-label="Batch" className="small">{[l.batchNo, l.expiryDate && `exp ${fmtDate(l.expiryDate)}`, l.serialNumbers].filter(Boolean).join(' · ')}</td>
          <td data-label="Amount" className="text-end">{fmtMoney(l.amount)}</td></tr>)}</tbody>
        {caps.pricing && <tfoot><tr><td colSpan={9} className="text-end small">Sub total {fmtMoney(d.subTotal)} · Discount {fmtMoney(d.discountTotal)} · GST {fmtMoney(d.taxTotal)}{(d.igstTotal || d.cgstTotal) ? <span className="text-secondary"> ({d.isInterState ? `IGST ${fmtMoney(d.igstTotal)}` : `CGST ${fmtMoney(d.cgstTotal)} + SGST ${fmtMoney(d.sgstTotal)}`}{d.cessTotal ? ` + cess ${fmtMoney(d.cessTotal)}` : ''})</span> : null} {d.otherCharges ? `· Other ${fmtMoney(d.otherCharges)}` : ''} · <b className="fs-6">Total {fmtMoney(d.grandTotal)}</b></td></tr></tfoot>}
      </table></div></div>
      <div className="row g-3">
        {data.stockTransactions.length > 0 && <div className="col-lg-7"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Stock ledger entries</div>
          <div className="table-responsive"><table className="table table-sm small mb-0"><thead><tr><th>Type</th><th className="text-end">Qty</th><th className="text-end">Unit cost</th><th>Batch</th><th className="text-end">Balance</th><th></th></tr></thead>
            <tbody>{data.stockTransactions.map((t: any) => <tr key={t.id}><td>{t.transactionType}</td><td className="text-end">{fmtNumber(t.quantity)}</td><td className="text-end">{fmtMoney(t.unitCost)}</td><td>{t.batchNo}</td><td className="text-end">{fmtNumber(t.balanceAfter)}</td><td>{t.isReversed && <span className="badge text-bg-secondary">reversed</span>}</td></tr>)}</tbody></table></div></div></div>}
        {data.approvals.length > 0 && <div className="col-lg-5"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Approval history</div>
          <ul className="list-group list-group-flush small">{data.approvals.flatMap((r: any) => r.history).map((h: any) => <li key={h.id} className="list-group-item"><StatusBadge status={h.action} /> L{h.level} · {h.userName} · {fmtDateTime(h.createdAt)}{h.comment && <div className="text-secondary">{h.comment}</div>}</li>)}</ul></div></div>}
      </div>
    </>
  )
}

function Fulfilment({ type, d, onSaved }: { type: string; d: any; onSaved: () => void }) {
  const [f, setF] = useState({ fulfilmentStatus: d.fulfilmentStatus, carrier: d.carrier ?? '', trackingNumber: d.trackingNumber ?? '', packageCount: d.packageCount ?? 0 })
  return (
    <div className="card mb-3 border-info"><div className="card-body">
      <h6 className="mb-2">Order fulfilment (pick → pack → ship)</h6>
      <div className="row g-2 align-items-end">
        <div className="col-sm-3"><label className="form-label small">Status</label><select className="form-select form-select-sm" value={f.fulfilmentStatus} onChange={(e) => setF({ ...f, fulfilmentStatus: e.target.value })}>{['Pending', 'Picking', 'Packed', 'Shipped', 'Delivered', 'Returned'].map((s) => <option key={s}>{s}</option>)}</select></div>
        <div className="col-sm-3"><label className="form-label small">Carrier</label><input className="form-control form-control-sm" value={f.carrier} onChange={(e) => setF({ ...f, carrier: e.target.value })} /></div>
        <div className="col-sm-3"><label className="form-label small">Tracking no.</label><input className="form-control form-control-sm" value={f.trackingNumber} onChange={(e) => setF({ ...f, trackingNumber: e.target.value })} /></div>
        <div className="col-sm-1"><label className="form-label small">Packages</label><input type="number" className="form-control form-control-sm" value={f.packageCount} onChange={(e) => setF({ ...f, packageCount: Number(e.target.value) })} /></div>
        <div className="col-sm-2"><button className="btn btn-sm btn-primary w-100" onClick={async () => { try { await api.post(`/documents/${type}/${d.id}/actions/fulfilment`, f); toast.success('Fulfilment updated'); onSaved() } catch (e) { applyServerErrors(e) } }}>Update</button></div>
      </div>
      <div className="small text-secondary mt-2">Shipping-carrier and marketplace APIs are not connected; tracking details are recorded manually.</div>
    </div></div>
  )
}

export function QuotationComparePage() {
  const { id = '' } = useParams()
  const [d, setD] = useState<any>(null)
  useEffect(() => { api.get(`/documents/purchase-quotations/compare/${id}`).then(setD) }, [id])
  if (!d) return <Skeleton />
  return (
    <>
      <PageHeader title="Supplier quotation comparison" breadcrumbs={[{ label: 'Purchase requisitions', to: '/app/documents/purchase-requisitions' }, { label: 'Compare' }]} />
      <div className="card mb-3"><div className="table-responsive"><table className="table mb-0"><thead><tr><th>Quotation</th><th>Supplier</th><th className="text-end">Total</th><th>Delivery days</th><th>Valid until</th><th>Status</th></tr></thead>
        <tbody>{d.quotations.length === 0 && <tr><td colSpan={6} className="text-secondary">No quotations raised against this requisition yet.</td></tr>}{d.quotations.map((q: any, i: number) => <tr key={q.id} className={i === 0 ? 'table-success' : ''}><td><Link to={`/app/documents/purchase-quotations/${q.id}`}>{q.number}</Link> {q.isSelected && <span className="badge text-bg-success">selected</span>}</td><td>{q.supplier}</td><td className="text-end">{fmtMoney(q.grandTotal)}</td><td>{q.deliveryDays}</td><td>{fmtDate(q.validUntil)}</td><td><StatusBadge status={q.status} /></td></tr>)}</tbody></table></div></div>
      {d.products.map((p: any) => <div className="card mb-2" key={p.productId}><div className="card-body py-2"><b>{p.product}</b>
        <div className="d-flex flex-wrap gap-2 mt-1">{p.offers.map((o: any, i: number) => <span key={i} className={`badge ${i === 0 ? 'text-bg-success' : 'text-bg-light border'}`}>{o.supplier}: {fmtMoney(o.netRate)} / unit</span>)}</div></div></div>)}
    </>
  )
}

export function PaymentsPage({ kind }: { kind: 'supplier' | 'customer' }) {
  const { can } = useAuth()
  const module = kind === 'supplier' ? 'supplier-payments' : 'customer-payments'
  const [form, setForm] = useState<any>(null)
  const [key, setKey] = useState(0)
  const confirm = useConfirm()
  return (
    <>
      <PageHeader title={kind === 'supplier' ? 'Supplier payments' : 'Customer payments (receipts)'} actions={can(module, 'Add') && <button className="btn btn-primary" onClick={() => setForm({ mode: kind === 'supplier' ? 'BankTransfer' : 'Cash', paymentDate: today() })}><Plus size={16} /> Record payment</button>} />
      <DataTable endpoint={`/payments/${kind}`} refreshKey={key} columns={[{ key: 'number', label: 'Number' }, { key: 'paymentDate', label: 'Date', render: (r) => fmtDate(r.paymentDate) }, { key: 'party', label: kind === 'supplier' ? 'Supplier' : 'Customer', render: (r) => (r.supplier ?? r.customer)?.name }, { key: 'amount', label: 'Amount', className: 'text-end', render: (r) => fmtMoney(r.amount) }, { key: 'mode', label: 'Mode' }, { key: 'reference', label: 'Reference' }, { key: 'isCancelled', label: 'Status', render: (r) => <StatusBadge status={r.isCancelled ? 'Cancelled' : 'Completed'} /> }]}
        actions={(r, reload) => !r.isCancelled && can(module, 'Delete') && <button className="btn btn-sm btn-outline-danger" onClick={async () => { if ((await confirm({ message: 'Cancel this payment? The invoice balance will be restored.', variant: 'danger' })).ok) { await api.post(`/payments/${kind}/${r.id}/cancel`); reload() } }}>Cancel</button>} />
      {form && <div className="modal d-block" style={{ background: 'rgba(0,0,0,.4)' }}><div className="modal-dialog"><div className="modal-content"><div className="modal-header"><h5 className="modal-title">Record payment</h5><button className="btn-close" onClick={() => setForm(null)} /></div>
        <div className="modal-body d-grid gap-3">
          <div><label className="form-label">{kind === 'supplier' ? 'Supplier' : 'Customer'}</label><EntitySelect resource={kind === 'supplier' ? 'suppliers' : 'customers'} value={form.partyId} onChange={(v) => setForm({ ...form, partyId: v, invoiceId: null })} /></div>
          {form.partyId && <div><label className="form-label">Against invoice (optional)</label><EntitySelect key={form.partyId} resource={`/documents/${kind === 'supplier' ? 'purchase-invoices' : 'sales-invoices'}`} params={{ [kind === 'supplier' ? 'supplierId' : 'customerId']: form.partyId, status: 'Posted' }} getLabel={(r) => `${r.number} · balance ${fmtMoney(r.extra?.balance)}`} value={form.invoiceId} onChange={(v, row) => setForm({ ...form, invoiceId: v, amount: row?.extra?.balance ?? form.amount })} /></div>}
          <div className="row g-2"><div className="col"><label className="form-label">Amount</label><input type="number" className="form-control" value={form.amount ?? ''} onChange={(e) => setForm({ ...form, amount: Number(e.target.value) })} /></div><div className="col"><label className="form-label">Date</label><input type="date" className="form-control" value={form.paymentDate} onChange={(e) => setForm({ ...form, paymentDate: e.target.value })} /></div></div>
          <div className="row g-2"><div className="col"><label className="form-label">Mode</label><select className="form-select" value={form.mode} onChange={(e) => setForm({ ...form, mode: e.target.value })}>{['Cash', 'BankTransfer', 'UPI', 'Cheque', 'Card'].map((m) => <option key={m}>{m}</option>)}</select></div><div className="col"><label className="form-label">Reference</label><input className="form-control" value={form.reference ?? ''} onChange={(e) => setForm({ ...form, reference: e.target.value })} /></div></div>
          {can('chart-of-accounts') && <div><label className="form-label">Bank / cash account <span className="small text-secondary">(blank = default for the mode)</span></label><EntitySelect resource="accounts" params={form.mode === 'Cash' ? { isCash: true } : { isBank: true }} value={form.accountId} onChange={(v) => setForm({ ...form, accountId: v })} /></div>}
        </div>
        <div className="modal-footer"><button className="btn btn-light" onClick={() => setForm(null)}>Cancel</button><button className="btn btn-primary" onClick={async () => { try { await api.post(`/payments/${kind}`, { ...form, paymentDate: new Date(form.paymentDate).toISOString() }); toast.success('Payment recorded'); setForm(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }}>Save</button></div>
      </div></div></div>}
    </>
  )
}
