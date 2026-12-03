import { useEffect, useRef, useState } from 'react'
import { toast } from '../../utils/notify'
import JsBarcode from 'jsbarcode'
import QRCode from 'qrcode'
import { Camera, Minus, Plus, Printer, ScanBarcode, Trash2 } from 'lucide-react'
import { api } from '../../api/client'
import { EntitySelect, applyServerErrors } from '../../components/forms'
import { PageHeader, Tabs } from '../../components/ui'
import { fmtMoney, fmtNumber } from '../../utils/format'

/** Point-of-sale billing: scan → cart → creates and posts a sales invoice (stock OUT) and records the receipt. */
export function PosPage() {
  const [warehouseId, setWarehouseId] = useState<string | null>(null)
  const [customerId, setCustomerId] = useState<string | null>(null)
  const [priceList, setPriceList] = useState('Retail')
  const [cart, setCart] = useState<any[]>([])
  const [code, setCode] = useState('')
  const [mode, setMode] = useState('Cash')
  const [busy, setBusy] = useState(false)
  const [last, setLast] = useState<any>(null)
  const ref = useRef<HTMLInputElement>(null)

  const add = (p: any, qty = 1, serial?: string) => setCart((c) => {
    const i = c.findIndex((x) => x.productId === p.id && !serial)
    const rate = priceList === 'Wholesale' && p.wholesalePrice > 0 ? p.wholesalePrice : p.sellingPrice
    if (i >= 0) return c.map((x, j) => (j === i ? { ...x, quantity: x.quantity + qty } : x))
    return [...c, { productId: p.id, name: p.name, code: p.code, quantity: qty, rate, taxPercent: p.gstRate, discountPercent: 0, serialNumbers: serial }]
  })
  const scan = async () => {
    if (!code.trim()) return
    try { const r = await api.get<any>('/products/lookup', { code: code.trim(), warehouseId }); add(r.product, Number(r.packQuantity || 1), r.serial?.serialNo) } catch (e) { applyServerErrors(e) }
    setCode(''); ref.current?.focus()
  }
  const lineTotal = (l: any) => { const g = l.quantity * l.rate; const n = g - g * l.discountPercent / 100; return n + n * l.taxPercent / 100 }
  const total = cart.reduce((s, l) => s + lineTotal(l), 0)

  const checkout = async () => {
    if (!warehouseId || !customerId) { toast.warn('Select warehouse and customer (create a "Walk-in Customer" for counter sales).'); return }
    if (cart.length === 0) return
    setBusy(true)
    try {
      const inv = await api.post<any>('/documents/sales-invoices', { warehouseId, customerId, priceList, channel: 'Pos', items: cart.map((l) => ({ productId: l.productId, quantity: l.quantity, rate: l.rate, discountPercent: l.discountPercent, taxPercent: l.taxPercent, serialNumbers: l.serialNumbers })) })
      await api.post(`/documents/sales-invoices/${inv.id}/post`)
      const full = await api.get<any>(`/documents/sales-invoices/${inv.id}`)
      await api.post('/payments/customer', { partyId: customerId, invoiceId: inv.id, amount: full.document.grandTotal, mode, paymentDate: new Date().toISOString() })
      setLast({ id: inv.id, number: inv.number, total: full.document.grandTotal })
      toast.success(`Bill ${inv.number} completed`)
      setCart([])
    } catch (e) { applyServerErrors(e) } finally { setBusy(false); ref.current?.focus() }
  }

  return (
    <>
      <PageHeader title="POS billing" subtitle="Scan barcodes or search products. Checkout posts a sales invoice, issues stock and records the payment." />
      <div className="row g-3">
        <div className="col-lg-8">
          <div className="card mb-3"><div className="card-body row g-2">
            <div className="col-md-4"><label className="form-label small">Store / warehouse</label><EntitySelect resource="warehouses" value={warehouseId} onChange={setWarehouseId} /></div>
            <div className="col-md-4"><label className="form-label small">Customer</label><EntitySelect resource="customers" value={customerId} onChange={(v, row) => { setCustomerId(v); if (row?.customerType === 'Wholesale') setPriceList('Wholesale') }} /></div>
            <div className="col-md-4"><label className="form-label small">Price list</label><select className="form-select" value={priceList} onChange={(e) => setPriceList(e.target.value)}><option>Retail</option><option>Wholesale</option></select></div>
            <div className="col-md-8"><div className="input-group"><span className="input-group-text"><ScanBarcode size={16} /></span><input ref={ref} autoFocus className="form-control form-control-lg" placeholder="Scan barcode / type SKU and press Enter" value={code} onChange={(e) => setCode(e.target.value)} onKeyDown={(e) => e.key === 'Enter' && scan()} aria-label="Scan" /></div></div>
            <div className="col-md-4"><EntitySelect key={cart.length} resource="products" value={null} placeholder="…or search product" onChange={(_, row) => row && add(row)} /></div>
          </div></div>
          <div className="card"><div className="table-responsive"><table className="table mb-0 align-middle">
            <thead><tr><th>Item</th><th style={{ width: 150 }}>Qty</th><th className="text-end">Rate</th><th style={{ width: 90 }}>Disc %</th><th className="text-end">Amount</th><th></th></tr></thead>
            <tbody>
              {cart.length === 0 && <tr><td colSpan={6} className="text-center text-secondary py-4">Cart is empty – scan a product to begin.</td></tr>}
              {cart.map((l, i) => <tr key={i}>
                <td><div className="fw-semibold">{l.name}</div><div className="small text-secondary">{l.code} · GST {l.taxPercent}%{l.serialNumbers && ` · S/N ${l.serialNumbers}`}</div></td>
                <td><div className="input-group input-group-sm"><button className="btn btn-outline-secondary" onClick={() => setCart(cart.map((x, j) => j === i ? { ...x, quantity: Math.max(1, x.quantity - 1) } : x))} aria-label="Less"><Minus size={12} /></button><input className="form-control text-center" value={l.quantity} onChange={(e) => setCart(cart.map((x, j) => j === i ? { ...x, quantity: Number(e.target.value) || 1 } : x))} aria-label="Qty" /><button className="btn btn-outline-secondary" onClick={() => setCart(cart.map((x, j) => j === i ? { ...x, quantity: x.quantity + 1 } : x))} aria-label="More"><Plus size={12} /></button></div></td>
                <td className="text-end">{fmtMoney(l.rate)}</td>
                <td><input type="number" className="form-control form-control-sm" value={l.discountPercent} onChange={(e) => setCart(cart.map((x, j) => j === i ? { ...x, discountPercent: Number(e.target.value) } : x))} aria-label="Discount" /></td>
                <td className="text-end fw-semibold">{fmtMoney(lineTotal(l))}</td>
                <td><button className="btn btn-link text-danger btn-sm" onClick={() => setCart(cart.filter((_, j) => j !== i))} aria-label="Remove"><Trash2 size={14} /></button></td>
              </tr>)}
            </tbody></table></div></div>
        </div>
        <div className="col-lg-4">
          <div className="card position-sticky" style={{ top: 76 }}><div className="card-body">
            <div className="d-flex justify-content-between small"><span>Items</span><span>{fmtNumber(cart.reduce((s, l) => s + l.quantity, 0))}</span></div>
            <div className="display-6 fw-bold my-2">{fmtMoney(total)}</div>
            <label className="form-label small">Payment mode</label>
            <div className="btn-group w-100 mb-3">{['Cash', 'UPI', 'Card'].map((m) => <button key={m} className={`btn ${mode === m ? 'btn-primary' : 'btn-outline-primary'}`} onClick={() => setMode(m)}>{m}</button>)}</div>
            <button className="btn btn-success btn-lg w-100" disabled={busy || cart.length === 0} onClick={checkout}>{busy ? 'Processing…' : 'Checkout'}</button>
            {last && <div className="alert alert-success mt-3 small mb-0">Last bill <b>{last.number}</b> – {fmtMoney(last.total)} <button className="btn btn-sm btn-link" onClick={() => api.openBlob(`/documents/sales-invoices/${last.id}/pdf`)}><Printer size={14} /> Print</button></div>}
          </div></div>
        </div>
      </div>
    </>
  )
}

function BarcodeSvg({ value, format = 'CODE128', height = 50 }: { value: string; format?: string; height?: number }) {
  const ref = useRef<SVGSVGElement>(null)
  useEffect(() => { try { if (ref.current) JsBarcode(ref.current, value, { format, height, fontSize: 12, margin: 4, width: 1.6 }) } catch { /* invalid for symbology */ } }, [value, format, height])
  return <svg ref={ref} />
}

function QrImg({ value, size = 110 }: { value: string; size?: number }) {
  const [src, setSrc] = useState('')
  useEffect(() => { QRCode.toDataURL(value, { width: size, margin: 1 }).then(setSrc) }, [value, size])
  return src ? <img src={src} alt="QR" width={size} height={size} /> : null
}

/** Barcode / QR generation, label printing and scanning (keyboard-wedge scanners and device camera where supported). */
export function BarcodePage() {
  const [tab, setTab] = useState('labels')
  const [items, setItems] = useState<any[]>([])
  const [copies, setCopies] = useState(1)
  const [kind, setKind] = useState<'barcode' | 'qr' | 'both'>('both')
  const [showPrice, setShowPrice] = useState(true)
  const [scanCode, setScanCode] = useState('')
  const [scanned, setScanned] = useState<any[]>([])
  const [camera, setCamera] = useState(false)
  const videoRef = useRef<HTMLVideoElement>(null)

  const lookup = async (c: string) => {
    try { const r = await api.get<any>('/products/lookup', { code: c }); setScanned((s) => [{ code: c, ...r, at: new Date() }, ...s].slice(0, 30)); toast.success(`${r.product.name} – stock ${fmtNumber(r.stock)}`) } catch (e) { applyServerErrors(e) }
  }
  useEffect(() => {
    if (!camera) return
    const BD = (window as any).BarcodeDetector
    if (!BD) { toast.warn('Camera scanning is not supported by this browser. Use a USB/Bluetooth scanner or type the code.'); setCamera(false); return }
    let stream: MediaStream | null = null; let timer: any
    const detector = new BD({ formats: ['code_128', 'ean_13', 'ean_8', 'qr_code', 'upc_a', 'code_39'] })
    navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } }).then((s) => {
      stream = s
      if (videoRef.current) { videoRef.current.srcObject = s; videoRef.current.play() }
      timer = setInterval(async () => {
        if (!videoRef.current) return
        const codes = await detector.detect(videoRef.current).catch(() => [])
        if (codes[0]) { lookup(codes[0].rawValue); setCamera(false) }
      }, 500)
    }).catch(() => { toast.error('Camera permission denied'); setCamera(false) })
    return () => { clearInterval(timer); stream?.getTracks().forEach((t) => t.stop()) }
  }, [camera]) // eslint-disable-line react-hooks/exhaustive-deps

  return (
    <>
      <PageHeader title="Barcode / QR" subtitle="Generate and print product labels; scan for lookup. Barcode-based inward/outward/audit is available in every document via the scan box." />
      <Tabs active={tab} onChange={setTab} tabs={[{ key: 'labels', label: 'Generate & print labels' }, { key: 'scan', label: 'Scan product' }]} />
      {tab === 'labels' && <>
        <div className="card mb-3 no-print"><div className="card-body row g-2 align-items-end">
          <div className="col-md-5"><label className="form-label small">Add product</label><EntitySelect resource="products" value={null} onChange={(_, row) => row && setItems((i) => [...i, row])} placeholder="Search products…" /></div>
          <div className="col-md-2"><label className="form-label small">Copies each</label><input type="number" min={1} className="form-control" value={copies} onChange={(e) => setCopies(Math.max(1, Number(e.target.value)))} /></div>
          <div className="col-md-2"><label className="form-label small">Type</label><select className="form-select" value={kind} onChange={(e) => setKind(e.target.value as any)}><option value="both">Barcode + QR</option><option value="barcode">Barcode</option><option value="qr">QR code</option></select></div>
          <div className="col-md-1"><div className="form-check"><input id="sp" type="checkbox" className="form-check-input" checked={showPrice} onChange={(e) => setShowPrice(e.target.checked)} /><label htmlFor="sp" className="form-check-label small">Price</label></div></div>
          <div className="col-md-2 d-flex gap-2"><button className="btn btn-primary" onClick={() => window.print()} disabled={!items.length}><Printer size={14} /> Print</button><button className="btn btn-light" onClick={() => setItems([])}>Clear</button></div>
        </div></div>
        <div className="label-sheet">
          {items.flatMap((p) => Array.from({ length: copies }).map((_, i) => (
            <div className="label-card" key={`${p.id}-${i}`}>
              <div className="fw-semibold small text-truncate">{p.name}</div>
              {kind !== 'qr' && <BarcodeSvg value={p.barcode || p.sku || p.code} format={p.barcode && /^\d{13}$/.test(p.barcode) ? 'EAN13' : 'CODE128'} />}
              {kind !== 'barcode' && <div><QrImg value={`IMOS:${p.sku || p.code}`} size={kind === 'qr' ? 120 : 80} /></div>}
              {showPrice && <div className="small">MRP {fmtMoney(p.mrp || p.sellingPrice)}</div>}
            </div>
          )))}
          {items.length === 0 && <div className="text-secondary small">Add products to build a label sheet.</div>}
        </div>
      </>}
      {tab === 'scan' && <div className="row g-3">
        <div className="col-lg-5"><div className="card"><div className="card-body">
          <div className="input-group mb-2"><span className="input-group-text"><ScanBarcode size={16} /></span><input autoFocus className="form-control" placeholder="Scan or type code and press Enter" value={scanCode} onChange={(e) => setScanCode(e.target.value)} onKeyDown={(e) => { if (e.key === 'Enter' && scanCode.trim()) { lookup(scanCode.trim()); setScanCode('') } }} /></div>
          <button className="btn btn-outline-secondary btn-sm" onClick={() => setCamera((c) => !c)}><Camera size={14} /> {camera ? 'Stop camera' : 'Scan with camera'}</button>
          {camera && <video ref={videoRef} className="w-100 mt-2 rounded border" muted playsInline />}
        </div></div></div>
        <div className="col-lg-7"><div className="card"><ul className="list-group list-group-flush">
          {scanned.length === 0 && <li className="list-group-item text-secondary small">Scanned products appear here.</li>}
          {scanned.map((s, i) => <li key={i} className="list-group-item d-flex justify-content-between"><span><b>{s.product.name}</b> <span className="small text-secondary">{s.code}{s.serial && ` · serial ${s.serial.status}`}</span></span><span>Stock {fmtNumber(s.stock)} · {fmtMoney(s.product.sellingPrice)}</span></li>)}
        </ul></div></div>
      </div>}
    </>
  )
}
