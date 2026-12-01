import { useEffect, useState } from 'react'
import { api } from '../../api/client'
import type { FieldDef } from '../../components/forms'
import { StatusBadge } from '../../components/ui'
import { fmtDate, fmtMoney, fmtNumber } from '../../utils/format'
import { activeColumn, type MasterConfig } from './MasterPage'

const STATES = ['Andhra Pradesh', 'Assam', 'Bihar', 'Chhattisgarh', 'Delhi', 'Goa', 'Gujarat', 'Haryana', 'Himachal Pradesh', 'Jharkhand', 'Karnataka', 'Kerala', 'Madhya Pradesh', 'Maharashtra', 'Odisha', 'Punjab', 'Rajasthan', 'Tamil Nadu', 'Telangana', 'Uttar Pradesh', 'Uttarakhand', 'West Bengal']
const stateOptions = STATES.map((s) => ({ value: s, label: s }))
const gstin: Partial<FieldDef> = { pattern: /^[0-9]{2}[A-Za-z0-9]{13}$/, patternMessage: 'GSTIN must be 15 characters' }
const pan: Partial<FieldDef> = { pattern: /^[A-Za-z]{5}[0-9]{4}[A-Za-z]$/, patternMessage: 'PAN format ABCDE1234F' }
const codeField: FieldDef = { name: 'code', label: 'Code', help: 'Leave blank to auto-generate', col: 4 }
const nameField: FieldDef = { name: 'name', label: 'Name', required: true, col: 8 }
const activeField: FieldDef = { name: 'isActive', label: 'Active', type: 'checkbox' }

export function PartyLedger({ type, id }: { type: 'supplier' | 'customer'; id: string }) {
  const [l, setL] = useState<any>(null)
  useEffect(() => { api.get(`/payments/ledger/${type}/${id}`).then(setL).catch(() => {}) }, [type, id])
  if (!l) return null
  return (
    <div>
      <h6>{type === 'supplier' ? 'Supplier' : 'Customer'} ledger <span className="small text-secondary">Opening {fmtMoney(l.opening)} · Closing <b>{fmtMoney(l.closing)}</b></span></h6>
      <div className="table-responsive" style={{ maxHeight: 260 }}><table className="table table-sm small"><thead><tr><th>Date</th><th>Type</th><th>Number</th><th className="text-end">Debit</th><th className="text-end">Credit</th><th className="text-end">Balance</th></tr></thead>
        <tbody>{l.entries.length === 0 && <tr><td colSpan={6} className="text-secondary">No transactions.</td></tr>}{l.entries.map((e: any, i: number) => <tr key={i}><td>{fmtDate(e.date)}</td><td>{e.type}</td><td>{e.number}</td><td className="text-end">{e.debit ? fmtMoney(e.debit) : ''}</td><td className="text-end">{e.credit ? fmtMoney(e.credit) : ''}</td><td className="text-end">{fmtMoney(e.balance)}</td></tr>)}</tbody></table></div>
    </div>
  )
}

function Locations({ warehouseId }: { warehouseId: string }) {
  const [rows, setRows] = useState<any[]>([])
  const [form, setForm] = useState({ locationType: 'Rack', code: '', name: '' })
  const load = () => api.get<any>('/masters/warehouse-locations', { warehouseId, pageSize: 500 }).then((r) => setRows(r.items))
  useEffect(() => { load() }, [warehouseId]) // eslint-disable-line react-hooks/exhaustive-deps
  return (
    <div>
      <h6>Racks, shelves & bins</h6>
      <div className="d-flex flex-wrap gap-2 mb-2">
        <select className="form-select form-select-sm w-auto" value={form.locationType} onChange={(e) => setForm({ ...form, locationType: e.target.value })}>{['Zone', 'Rack', 'Shelf', 'Bin'].map((t) => <option key={t}>{t}</option>)}</select>
        <input className="form-control form-control-sm w-auto" placeholder="Code" value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value })} />
        <input className="form-control form-control-sm w-auto" placeholder="Name" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} />
        <button className="btn btn-sm btn-outline-primary" onClick={async () => { await api.post('/masters/warehouse-locations', { ...form, warehouseId }); setForm({ ...form, code: '', name: '' }); load() }}>Add location</button>
      </div>
      <div className="d-flex flex-wrap gap-2">{rows.map((r) => <span key={r.id} className="badge text-bg-light border">{r.locationType}: {r.code} {r.name}<button className="btn btn-link btn-sm p-0 ms-1 text-danger" onClick={async () => { await api.del(`/masters/warehouse-locations/${r.id}`); load() }}>×</button></span>)}{rows.length === 0 && <span className="small text-secondary">No locations defined.</span>}</div>
    </div>
  )
}

function UnitConversions({ unitId }: { unitId: string }) {
  const [rows, setRows] = useState<any[]>([])
  const [to, setTo] = useState('')
  const [factor, setFactor] = useState(1)
  const [units, setUnits] = useState<any[]>([])
  const load = () => api.get<any>('/masters/unit-conversions', { fromUnitId: unitId, pageSize: 200 }).then((r) => setRows(r.items))
  useEffect(() => { load(); api.get<any>('/masters/units', { pageSize: 200 }).then((r) => setUnits(r.items)) }, [unitId]) // eslint-disable-line react-hooks/exhaustive-deps
  const name = (id: string) => units.find((u) => u.id === id)?.code ?? ''
  return (
    <div>
      <h6>Unit conversions</h6>
      <div className="d-flex flex-wrap gap-2 align-items-center mb-2">1 {name(unitId)} =
        <input type="number" className="form-control form-control-sm" style={{ width: 100 }} value={factor} onChange={(e) => setFactor(Number(e.target.value))} />
        <select className="form-select form-select-sm w-auto" value={to} onChange={(e) => setTo(e.target.value)}><option value="">unit…</option>{units.filter((u) => u.id !== unitId).map((u) => <option key={u.id} value={u.id}>{u.code}</option>)}</select>
        <button className="btn btn-sm btn-outline-primary" disabled={!to} onClick={async () => { await api.post('/masters/unit-conversions', { fromUnitId: unitId, toUnitId: to, factor }); load() }}>Add</button>
      </div>
      {rows.map((r) => <div key={r.id} className="small">1 {name(r.fromUnitId)} = {fmtNumber(r.factor)} {name(r.toUnitId)} <button className="btn btn-link btn-sm text-danger p-0" onClick={async () => { await api.del(`/masters/unit-conversions/${r.id}`); load() }}>remove</button></div>)}
    </div>
  )
}

export const MASTER_CONFIGS: Record<string, MasterConfig> = {
  categories: {
    resource: 'categories', module: 'categories', title: 'Categories', singular: 'Category', subtitle: 'Main categories, sub-categories and nested categories',
    fields: [codeField, nameField, { name: 'parentId', label: 'Parent category (for sub-categories)', type: 'entity', resource: 'categories' }, { name: 'imageUrl', label: 'Category image', type: 'image', entityType: 'CategoryImage' }, { name: 'description', label: 'Description', type: 'textarea', col: 12 }, activeField],
    columns: [{ key: 'code', label: 'Code', sortable: true }, { key: 'name', label: 'Name', sortable: true, render: (r) => <>{r.imageUrl && <img src={r.imageUrl} alt="" height={24} className="me-2 rounded" />}{r.name}</> }, { key: 'parentId', label: 'Type', render: (r) => r.parentId ? 'Sub-category' : 'Main' }, activeColumn],
  },
  brands: {
    resource: 'brands', module: 'brands', title: 'Brands', singular: 'Brand',
    fields: [codeField, nameField, { name: 'manufacturer', label: 'Manufacturer' }, activeField],
    columns: [{ key: 'code', label: 'Code', sortable: true }, { key: 'name', label: 'Name', sortable: true }, { key: 'manufacturer', label: 'Manufacturer' }, activeColumn],
  },
  units: {
    resource: 'units', module: 'units', title: 'Units of measure', singular: 'Unit', subtitle: 'PCS, KG, GM, LTR, ML, BOX, PACK, DOZEN, METER, FEET, SQFT, CARTON and custom units with conversions',
    fields: [{ ...codeField, required: true, help: undefined }, nameField, { name: 'decimalPlaces', label: 'Decimal places', type: 'number', min: 0, max: 4 }, activeField],
    columns: [{ key: 'code', label: 'Code', sortable: true }, { key: 'name', label: 'Name', sortable: true }, { key: 'decimalPlaces', label: 'Decimals' }, activeColumn],
    detail: (r) => <UnitConversions unitId={r.id} />,
  },
  warehouses: {
    resource: 'warehouses', module: 'warehouses', title: 'Warehouses & stores', singular: 'Warehouse', subtitle: 'Multiple warehouses / stores with rack, shelf and bin locations',
    fields: [codeField, nameField, { name: 'warehouseType', label: 'Type', type: 'select', required: true, options: ['Warehouse', 'Store', 'Godown', 'Transit', 'Virtual'].map((v) => ({ value: v, label: v })) }, { name: 'branchId', label: 'Branch', type: 'entity', resource: 'branches' },
      { name: 'address', label: 'Address', col: 8 }, { name: 'city', label: 'City', col: 4 }, { name: 'managerEmployeeId', label: 'Manager', type: 'entity', resource: '/employees', labelKey: 'fullName' }, { name: 'isDefault', label: 'Default warehouse', type: 'checkbox' }, activeField],
    defaults: { warehouseType: 'Warehouse' },
    columns: [{ key: 'code', label: 'Code', sortable: true }, { key: 'name', label: 'Name', sortable: true }, { key: 'warehouseType', label: 'Type' }, { key: 'branch', label: 'Branch', render: (r) => r.branch?.name }, { key: 'city', label: 'City' }, activeColumn],
    detail: (r) => <Locations warehouseId={r.id} />,
  },
  suppliers: {
    resource: 'suppliers', module: 'suppliers', title: 'Suppliers', singular: 'Supplier', modalSize: 'xl',
    fields: [codeField, nameField, { name: 'contactPerson', label: 'Contact person', col: 4 }, { name: 'email', label: 'Email', type: 'email', col: 4 }, { name: 'mobile', label: 'Mobile', col: 4 },
      { name: 'phone', label: 'Phone', col: 4 }, { name: 'gstin', label: 'GSTIN', col: 4, ...gstin }, { name: 'pan', label: 'PAN', col: 4, ...pan },
      { name: 'address', label: 'Address', col: 12, section: 'Address' }, { name: 'city', label: 'City', col: 3 }, { name: 'state', label: 'State', type: 'select', options: stateOptions, col: 3 }, { name: 'pinCode', label: 'PIN', col: 3 }, { name: 'country', label: 'Country', col: 3 },
      { name: 'bankName', label: 'Bank name', col: 4, section: 'Bank & terms' }, { name: 'bankAccountNo', label: 'Account no.', col: 4 }, { name: 'ifsc', label: 'IFSC', col: 4 },
      { name: 'paymentTermsDays', label: 'Payment terms (days)', type: 'number', min: 0, col: 4 }, { name: 'openingBalance', label: 'Opening balance', type: 'number', col: 4 }, { name: 'rating', label: 'Rating (0-5)', type: 'number', min: 0, max: 5, col: 4 },
      { name: 'notes', label: 'Notes', type: 'textarea', col: 12 }, activeField],
    columns: [{ key: 'code', label: 'Code', sortable: true }, { key: 'name', label: 'Name', sortable: true }, { key: 'contactPerson', label: 'Contact', hideOnMobile: true }, { key: 'mobile', label: 'Mobile' }, { key: 'gstin', label: 'GSTIN', hideOnMobile: true }, { key: 'city', label: 'City' }, { key: 'rating', label: 'Rating', render: (r) => r.rating ? '★'.repeat(Math.round(r.rating)) : '' }, activeColumn],
    detail: (r) => <PartyLedger type="supplier" id={r.id} />,
  },
  customers: {
    resource: 'customers', module: 'customers', title: 'Customers', singular: 'Customer', modalSize: 'xl',
    fields: [codeField, nameField, { name: 'customerType', label: 'Customer type', type: 'select', required: true, options: ['Retail', 'Wholesale', 'Corporate', 'Online', 'Distributor'].map((v) => ({ value: v, label: v })), col: 4 },
      { name: 'contactPerson', label: 'Contact person', col: 4 }, { name: 'email', label: 'Email', type: 'email', col: 4 }, { name: 'mobile', label: 'Mobile', col: 4 }, { name: 'phone', label: 'Phone', col: 4 },
      { name: 'gstin', label: 'GSTIN', col: 4, ...gstin }, { name: 'pan', label: 'PAN', col: 4, ...pan },
      { name: 'billingAddress', label: 'Billing address', type: 'textarea', col: 6, section: 'Addresses' }, { name: 'shippingAddress', label: 'Shipping address', type: 'textarea', col: 6 },
      { name: 'city', label: 'City', col: 4 }, { name: 'state', label: 'State', type: 'select', options: stateOptions, col: 4 }, { name: 'pinCode', label: 'PIN', col: 4 },
      { name: 'creditLimit', label: 'Credit limit (0 = none)', type: 'number', min: 0, col: 4, section: 'Credit' }, { name: 'creditDays', label: 'Credit days', type: 'number', min: 0, col: 4 }, { name: 'openingBalance', label: 'Opening balance', type: 'number', col: 4 },
      { name: 'notes', label: 'Notes', type: 'textarea', col: 12 }, activeField],
    defaults: { customerType: 'Retail' },
    columns: [{ key: 'code', label: 'Code', sortable: true }, { key: 'name', label: 'Name', sortable: true }, { key: 'customerType', label: 'Type' }, { key: 'mobile', label: 'Mobile' }, { key: 'gstin', label: 'GSTIN', hideOnMobile: true }, { key: 'creditLimit', label: 'Credit limit', render: (r) => r.creditLimit ? fmtMoney(r.creditLimit) : '—', hideOnMobile: true }, activeColumn],
    detail: (r) => <PartyLedger type="customer" id={r.id} />,
  },
  branches: {
    resource: 'branches', module: 'branches', title: 'Branches', singular: 'Branch',
    fields: [codeField, nameField, { name: 'address', label: 'Address', col: 12 }, { name: 'city', label: 'City', col: 4 }, { name: 'state', label: 'State', type: 'select', options: stateOptions, col: 4 }, { name: 'gstin', label: 'GSTIN', col: 4, ...gstin }, { name: 'phone', label: 'Phone' }, { name: 'email', label: 'Email', type: 'email' }, { name: 'isHeadOffice', label: 'Head office', type: 'checkbox' }, activeField],
    columns: [{ key: 'code', label: 'Code' }, { key: 'name', label: 'Name' }, { key: 'city', label: 'City' }, { key: 'isHeadOffice', label: 'HQ', render: (r) => r.isHeadOffice ? '✓' : '' }, activeColumn],
  },
  departments: {
    resource: 'departments', module: 'departments', title: 'Departments', singular: 'Department',
    fields: [codeField, nameField, { name: 'parentId', label: 'Parent department', type: 'entity', resource: 'departments' }, { name: 'branchId', label: 'Branch', type: 'entity', resource: 'branches' }, { name: 'managerEmployeeId', label: 'Department manager', type: 'entity', resource: '/employees', labelKey: 'fullName' }, { name: 'description', label: 'Description', type: 'textarea', col: 12 }, activeField],
    columns: [{ key: 'code', label: 'Code' }, { key: 'name', label: 'Name' }, { key: 'description', label: 'Description', hideOnMobile: true }, activeColumn],
  },
  designations: {
    resource: 'designations', module: 'designations', title: 'Designations', singular: 'Designation',
    fields: [codeField, nameField, { name: 'description', label: 'Description', type: 'textarea', col: 12 }, activeField],
    columns: [{ key: 'code', label: 'Code' }, { key: 'name', label: 'Name' }, activeColumn],
  },
  'asset-categories': {
    resource: 'asset-categories', module: 'asset-categories', title: 'Asset categories', singular: 'Asset category',
    fields: [codeField, nameField, { name: 'kind', label: 'Kind', type: 'select', required: true, options: ['Hardware', 'Software', 'Furniture', 'Vehicle', 'Equipment', 'Other'].map((v) => ({ value: v, label: v })) },
      { name: 'depreciationMethod', label: 'Depreciation method', type: 'select', required: true, options: [{ value: 'StraightLine', label: 'Straight line' }, { value: 'WrittenDownValue', label: 'Written down value' }, { value: 'None', label: 'None' }] },
      { name: 'usefulLifeYears', label: 'Useful life (years)', type: 'number', min: 0, col: 4 }, { name: 'salvagePercent', label: 'Salvage %', type: 'number', min: 0, max: 100, col: 4 }, { name: 'depreciationRatePercent', label: 'WDV rate % (optional)', type: 'number', min: 0, max: 100, col: 4 }, activeField],
    defaults: { kind: 'Hardware', depreciationMethod: 'StraightLine', usefulLifeYears: 3, salvagePercent: 5 },
    columns: [{ key: 'code', label: 'Code' }, { key: 'name', label: 'Name' }, { key: 'kind', label: 'Kind' }, { key: 'depreciationMethod', label: 'Depreciation' }, { key: 'usefulLifeYears', label: 'Life (yrs)' }, activeColumn],
  },
  budgets: {
    resource: 'budgets', module: 'budgets', title: 'Budgets', singular: 'Budget', subtitle: 'Departmental / category purchase budgets – compare with the purchase reports',
    fields: [{ name: 'name', label: 'Name', required: true, col: 12 }, { name: 'departmentId', label: 'Department', type: 'entity', resource: 'departments' }, { name: 'categoryId', label: 'Category', type: 'entity', resource: 'categories' },
      { name: 'periodStart', label: 'Period start', type: 'date', required: true, col: 4 }, { name: 'periodEnd', label: 'Period end', type: 'date', required: true, col: 4 }, { name: 'amount', label: 'Amount', type: 'number', min: 0.01, required: true, col: 4 }, { name: 'notes', label: 'Notes', type: 'textarea', col: 12 }, activeField],
    columns: [{ key: 'name', label: 'Budget' }, { key: 'periodStart', label: 'From', render: (r) => fmtDate(r.periodStart) }, { key: 'periodEnd', label: 'To', render: (r) => fmtDate(r.periodEnd) }, { key: 'amount', label: 'Amount', render: (r) => fmtMoney(r.amount) }, activeColumn],
  },
  'quality-inspections': {
    resource: 'quality-inspections', module: 'quality-inspections', title: 'Quality control', singular: 'Inspection', subtitle: 'Incoming (GRN) and production quality inspections',
    fields: [{ name: 'productId', label: 'Product', type: 'entity', resource: 'products', required: true }, { name: 'inspectionDate', label: 'Date', type: 'date', required: true },
      { name: 'inspectedQuantity', label: 'Inspected qty', type: 'number', min: 0, required: true, col: 4 }, { name: 'passedQuantity', label: 'Passed qty', type: 'number', min: 0, required: true, col: 4 }, { name: 'rejectedQuantity', label: 'Rejected qty', type: 'number', min: 0, required: true, col: 4 },
      { name: 'inspector', label: 'Inspector' }, { name: 'notes', label: 'Notes', type: 'textarea', col: 12 }],
    defaults: { inspectionDate: new Date().toISOString(), inspectedQuantity: 0, passedQuantity: 0, rejectedQuantity: 0 },
    columns: [{ key: 'inspectionDate', label: 'Date', render: (r) => fmtDate(r.inspectionDate) }, { key: 'product', label: 'Product', render: (r) => r.product?.name }, { key: 'inspectedQuantity', label: 'Inspected' }, { key: 'passedQuantity', label: 'Passed' }, { key: 'rejectedQuantity', label: 'Rejected' }, { key: 'result', label: 'Result', render: (r) => <StatusBadge status={r.result} /> }, { key: 'inspector', label: 'Inspector' }],
  },
  'asset-maintenance': {
    resource: 'asset-maintenance', module: 'asset-maintenance', title: 'Maintenance, repair & AMC', singular: 'Maintenance record',
    fields: [{ name: 'assetId', label: 'Asset', type: 'entity', resource: 'assets', required: true, getLabel: undefined } as FieldDef, { name: 'maintenanceType', label: 'Type', type: 'select', required: true, options: [{ value: 'Preventive', label: 'Preventive maintenance' }, { value: 'Repair', label: 'Repair' }, { value: 'AmcVisit', label: 'AMC visit' }, { value: 'Inspection', label: 'Inspection' }] },
      { name: 'status', label: 'Status', type: 'select', required: true, options: ['Scheduled', 'InProgress', 'Completed', 'Cancelled'].map((v) => ({ value: v, label: v })) }, { name: 'vendor', label: 'Vendor' },
      { name: 'scheduledDate', label: 'Scheduled', type: 'date', required: true }, { name: 'completedDate', label: 'Completed', type: 'date' }, { name: 'cost', label: 'Cost', type: 'number', min: 0 },
      { name: 'description', label: 'Problem / work description', type: 'textarea', col: 12 }, { name: 'resolution', label: 'Resolution', type: 'textarea', col: 12 }],
    defaults: { maintenanceType: 'Preventive', status: 'Scheduled', scheduledDate: new Date().toISOString() },
    columns: [{ key: 'scheduledDate', label: 'Scheduled', render: (r) => fmtDate(r.scheduledDate) }, { key: 'asset', label: 'Asset', render: (r) => r.asset ? `${r.asset.assetCode} – ${r.asset.name}` : '' }, { key: 'maintenanceType', label: 'Type' }, { key: 'vendor', label: 'Vendor' }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> }, { key: 'cost', label: 'Cost', render: (r) => fmtMoney(r.cost) }],
  },
}
