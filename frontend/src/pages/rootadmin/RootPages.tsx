import { useEffect, useState } from 'react'
import { toast } from '../../utils/notify'
import { api } from '../../api/client'
import { DataTable } from '../../components/DataTable'
import { DynamicForm, EntitySelect, applyServerErrors, type FieldDef } from '../../components/forms'
import { Modal, PageHeader, Skeleton, StatusBadge, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney, toMask } from '../../utils/format'
import { ModulePicker } from './Organisations'

const BILLING = ['Free', 'Monthly', 'Quarterly', 'HalfYearly', 'Yearly', 'Custom', 'Lifetime']

const SEAT_PRODUCTS: Record<string, string> = { INVENTORY: 'Inventory & assets', PURCHASE: 'Purchase', SALES: 'Sales & POS', CRM: 'CRM', MANUFACTURING: 'Manufacturing', FINANCE: 'Finance & accounts', HRMS: 'HR & payroll', GST: 'GST e-invoice / e-way bill' }

/** Named-user seats per licensed product (blank = every user of the organisation). */
function SeatEditor({ seats, onChange }: { seats: Record<string, number>; onChange: (s: Record<string, number>) => void }) {
  return (
    <div className="row g-2">{Object.entries(SEAT_PRODUCTS).map(([code, name]) => <div key={code} className="col-6 col-md-3">
      <label className="form-label small">{name}</label>
      <input type="number" min={0} className="form-control form-control-sm" placeholder="All users" value={seats[code] ?? ''} onChange={(e) => { const n = { ...seats }; if (e.target.value === '') delete n[code]; else n[code] = Number(e.target.value); onChange(n) }} />
    </div>)}</div>
  )
}

export function PlansPage() {
  const [edit, setEdit] = useState<any>(null)
  const [modules, setModules] = useState<any[]>([])
  const [selected, setSelected] = useState<string[]>([])
  const [seats, setSeats] = useState<Record<string, number>>({})
  const [key, setKey] = useState(0)
  const confirm = useConfirm()
  useEffect(() => { api.get<any[]>('/root/modules').then(setModules) }, [])
  const open = (p: any) => { setEdit(p); setSelected(p?.enabledModulesJson ? JSON.parse(p.enabledModulesJson) : []); setSeats(p?.productSeatsJson ? JSON.parse(p.productSeatsJson) : {}) }
  const fields: FieldDef[] = [
    { name: 'name', label: 'Plan name', required: true }, { name: 'code', label: 'Plan code', required: true },
    { name: 'description', label: 'Description', type: 'textarea', col: 12 },
    { name: 'price', label: 'Price', type: 'number', min: 0, required: true, col: 4 }, { name: 'currency', label: 'Currency', col: 4 },
    { name: 'billingType', label: 'Billing type', type: 'select', required: true, options: BILLING.map((b) => ({ value: b, label: b })), col: 4 },
    { name: 'durationDays', label: 'Duration (days, custom plans)', type: 'number', min: 1, col: 4 },
    { name: 'trialDays', label: 'Trial period (days)', type: 'number', min: 0, col: 4 }, { name: 'graceDays', label: 'Grace period (days)', type: 'number', min: 0, col: 4 },
    { name: 'maxUsers', label: 'Max users', type: 'number', min: 1, required: true, col: 3 }, { name: 'maxBranches', label: 'Max branches', type: 'number', min: 1, required: true, col: 3 },
    { name: 'maxWarehouses', label: 'Max warehouses', type: 'number', min: 1, required: true, col: 3 }, { name: 'maxProducts', label: 'Max products', type: 'number', min: 1, required: true, col: 3 },
    { name: 'storageLimitMb', label: 'Storage limit (MB)', type: 'number', min: 1, col: 4 }, { name: 'supportLevel', label: 'Support level', col: 4 },
    { name: 'renewalRules', label: 'Renewal rules', col: 4 }, { name: 'autoRenew', label: 'Auto renew', type: 'checkbox', col: 4 }, { name: 'isActive', label: 'Active', type: 'checkbox', col: 4 },
  ]
  return (
    <>
      <PageHeader title="Subscription plans" subtitle="The permanent Free plan never expires and cannot be deleted." actions={<button className="btn btn-primary" onClick={() => open({ isActive: true, currency: 'INR', billingType: 'Monthly', maxUsers: 5, maxBranches: 1, maxWarehouses: 1, maxProducts: 500, storageLimitMb: 512, graceDays: 7, trialDays: 0 })}>+ New plan</button>} />
      <DataTable endpoint="/root/plans" clientSide refreshKey={key} columns={[
        { key: 'name', label: 'Plan', render: (r) => <><b>{r.name}</b> <span className="text-secondary small">{r.code}</span>{r.isFree && <span className="badge text-bg-success ms-1">Free · lifetime</span>}</> },
        { key: 'price', label: 'Price', render: (r) => r.isFree ? 'Free' : `${fmtMoney(r.price, r.currency)} / ${r.billingType}` },
        { key: 'limits', label: 'Limits', render: (r) => <span className="small">{r.maxUsers} users · {r.maxWarehouses} WH · {r.maxProducts} products</span> },
        { key: 'modules', label: 'Modules', render: (r) => { const m = JSON.parse(r.enabledModulesJson || '[]'); return m.length ? `${m.length} modules` : 'All configured' } },
        { key: 'seats', label: 'Seats', hideOnMobile: true, render: (r) => { const st = JSON.parse(r.productSeatsJson || '{}'); const e = Object.entries(st); return e.length ? <span className="small">{e.map(([k, v]) => `${k} ${v}`).join(' · ')}</span> : <span className="small text-secondary">All users</span> } },
        { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> },
      ]} actions={(r, reload) => <>
        <button className="btn btn-sm btn-outline-primary" onClick={() => open(r)}>Edit</button>
        {!r.isFree && <button className="btn btn-sm btn-outline-danger" onClick={async () => { if ((await confirm({ message: `Delete plan ${r.name}? Plans in use are deactivated instead.`, variant: 'danger' })).ok) { try { await api.del(`/root/plans/${r.id}`); reload() } catch (e) { applyServerErrors(e) } } }}>Delete</button>}
      </>} />
      <Modal show={!!edit} title={edit?.id ? `Edit ${edit.name}` : 'New plan'} onClose={() => setEdit(null)} size="xl">
        {edit && <DynamicForm fields={fields} initial={edit} onCancel={() => setEdit(null)} onSubmit={async (v) => {
          const body = { ...v, enabledModules: selected, productSeats: seats }
          if (edit.id) await api.put(`/root/plans/${edit.id}`, body); else await api.post('/root/plans', body)
          toast.success('Plan saved'); setEdit(null); setKey((k) => k + 1)
        }} extra={<>
          <h6 className="mt-4">Named-user licence seats <span className="small text-secondary">(how many users may use each product; blank = all users)</span></h6>
          <SeatEditor seats={seats} onChange={setSeats} />
          <h6 className="mt-4">Enabled modules <span className="small text-secondary">(leave empty to allow every module configured for the organisation)</span></h6>
          <ModulePicker modules={modules} selected={selected} onChange={setSelected} />
        </>} />}
      </Modal>
    </>
  )
}

export function LicencesPage() {
  const [gen, setGen] = useState(false)
  const [form, setForm] = useState<any>({})
  const [plans, setPlans] = useState<any[]>([])
  const [view, setView] = useState<any>(null)
  const [key, setKey] = useState(0)
  const confirm = useConfirm()
  useEffect(() => { api.get<any[]>('/root/plans').then(setPlans) }, [])
  const showKey = async (id: string) => setView(await api.get(`/root/licences/${id}`))
  return (
    <>
      <PageHeader title="Licence keys" subtitle="ECDSA-signed activation keys. The private signing key never leaves the server." actions={<button className="btn btn-primary" onClick={() => { setForm({ planId: plans[0]?.id }); setGen(true) }}>+ Generate key</button>} />
      <DataTable endpoint="/root/licences" refreshKey={key} columns={[
        { key: 'licenceNumber', label: 'Licence', render: (r) => <span className="font-monospace small">{r.licenceNumber}</span> },
        { key: 'organisation', label: 'Organisation' }, { key: 'plan', label: 'Plan' },
        { key: 'startDate', label: 'Start', render: (r) => fmtDate(r.startDate) }, { key: 'expiryDate', label: 'Expiry', render: (r) => r.expiryDate ? fmtDate(r.expiryDate) : 'Never' },
        { key: 'allowedUsers', label: 'Users', hideOnMobile: true }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
        { key: 'generatedByName', label: 'Generated by', hideOnMobile: true },
      ]} actions={(r, reload) => <>
        <button className="btn btn-sm btn-outline-primary" onClick={() => showKey(r.id)}>View</button>
        <button className="btn btn-sm btn-outline-secondary" onClick={() => api.download(`/root/licences/${r.id}/download`)}>Download</button>
        {r.status !== 'Revoked' && <button className="btn btn-sm btn-outline-danger" onClick={async () => { const c = await confirm({ message: 'Revoke this licence? An active subscription using it will be cancelled (data preserved).', input: { label: 'Reason', required: true }, variant: 'danger' }); if (c.ok) { await api.post(`/root/licences/${r.id}/revoke`, { reason: c.value }); reload() } }}>Revoke</button>}
        {r.status === 'Generated' && <button className="btn btn-sm btn-outline-warning" onClick={async () => { const k = await api.post<any>(`/root/licences/${r.id}/reissue`); toast.success(`Reissued as ${k.licenceNumber}`); reload() }}>Reissue</button>}
      </>} />
      <Modal show={gen} title="Generate activation key" onClose={() => setGen(false)} size="lg" footer={<><button className="btn btn-light" onClick={() => setGen(false)}>Cancel</button>
        <button className="btn btn-primary" onClick={async () => { try { const k = await api.post<any>('/root/licences', { ...form, seats: form.seats && Object.keys(form.seats).length ? form.seats : null, startDate: form.startDate ? new Date(form.startDate).toISOString() : null, expiryDate: form.expiryDate ? new Date(form.expiryDate).toISOString() : null, allowedUsers: form.allowedUsers || null, allowedBranches: form.allowedBranches || null, allowedWarehouses: form.allowedWarehouses || null }); setGen(false); setKey((x) => x + 1); showKey(k.id) } catch (e) { applyServerErrors(e) } }}>Generate</button></>}>
        <div className="row g-3">
          <div className="col-md-6"><label className="form-label">Organisation *</label><EntitySelect resource="/root/organisations" value={form.organisationId} onChange={(v) => setForm({ ...form, organisationId: v })} /></div>
          <div className="col-md-6"><label className="form-label">Plan *</label><select className="form-select" value={form.planId ?? ''} onChange={(e) => setForm({ ...form, planId: e.target.value })}>{plans.map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select></div>
          <div className="col-md-6"><label className="form-label">Start date</label><input type="date" className="form-control" value={form.startDate ?? ''} onChange={(e) => setForm({ ...form, startDate: e.target.value })} /></div>
          <div className="col-md-6"><label className="form-label">Expiry date (blank = by plan)</label><input type="date" className="form-control" value={form.expiryDate ?? ''} onChange={(e) => setForm({ ...form, expiryDate: e.target.value })} /></div>
          {(['allowedUsers', 'allowedBranches', 'allowedWarehouses'] as const).map((k) => <div className="col-md-4" key={k}><label className="form-label">{k.replace('allowed', 'Allowed ')}</label><input type="number" min={1} className="form-control" placeholder="Plan default" value={form[k] ?? ''} onChange={(e) => setForm({ ...form, [k]: Number(e.target.value) })} /></div>)}
          <div className="col-12"><label className="form-label">Notes</label><input className="form-control" value={form.notes ?? ''} onChange={(e) => setForm({ ...form, notes: e.target.value })} /></div>
          <div className="col-12"><h6 className="mb-1">Named-user seats <span className="small text-secondary">(blank = plan default)</span></h6><SeatEditor seats={form.seats ?? {}} onChange={(st) => setForm({ ...form, seats: st })} /></div>
        </div>
      </Modal>
      <Modal show={!!view} title={`Licence ${view?.licenceNumber}`} onClose={() => setView(null)} size="lg">
        {view && <>
          <div className="small mb-2">{view.organisation} · {view.plan} · <StatusBadge status={view.status} /> · valid {fmtDate(view.startDate)} → {view.expiryDate ? fmtDate(view.expiryDate) : 'never'}</div>
          <textarea className="form-control font-monospace small" rows={6} readOnly value={view.token} />
          <div className="d-flex gap-2 mt-2"><button className="btn btn-sm btn-primary" onClick={() => { navigator.clipboard.writeText(view.token); toast.success('Copied to clipboard') }}>Copy key</button>
            <button className="btn btn-sm btn-outline-secondary" onClick={() => api.download(`/root/licences/${view.id}/download`)}>Download .lic</button></div>
          <h6 className="mt-3">Activation history</h6>
          {view.history.length === 0 ? <div className="small text-secondary">No activation attempts yet.</div> :
            <ul className="small">{view.history.map((h: any) => <li key={h.id}>{fmtDateTime(h.createdAt)} – {h.success ? 'Success' : 'Failed'}: {h.message} ({h.mode})</li>)}</ul>}
        </>}
      </Modal>
    </>
  )
}

export function TemplatesPage() {
  const [edit, setEdit] = useState<any>(null)
  const [ref, setRef] = useState<any>({ types: [], levels: [], modules: [] })
  const [key, setKey] = useState(0)
  const confirm = useConfirm()
  useEffect(() => { Promise.all([api.get('/root/business-types'), api.get('/root/inventory-levels'), api.get('/root/modules')]).then(([types, levels, modules]) => setRef({ types, levels, modules })) }, [])
  const open = async (id?: string) => {
    if (!id) { setEdit({ name: '', businessTypeId: ref.types[0]?.id, inventoryLevelId: ref.levels[0]?.id, isDefault: false, isActive: true, items: [], selected: [], actions: {}, labels: {} }); return }
    const t = await api.get<any>(`/root/templates/${id}`)
    setEdit({ ...t, selected: t.items.map((i: any) => i.moduleCode), actions: Object.fromEntries(t.items.map((i: any) => [i.moduleCode, toMask(i.allowedActions)])), labels: Object.fromEntries(t.items.filter((i: any) => i.customLabel).map((i: any) => [i.moduleCode, i.customLabel])) })
  }
  const save = async () => {
    const body = {
      name: edit.name, description: edit.description, businessTypeId: edit.businessTypeId, inventoryLevelId: edit.inventoryLevelId, isDefault: edit.isDefault, isActive: edit.isActive, defaultRolesJson: edit.defaultRolesJson || null,
      items: edit.selected.map((c: string, i: number) => ({ moduleCode: c, customLabel: edit.labels[c] || null, parentCode: null, sortOrder: i, allowedActions: edit.actions[c] ?? 0 })),
    }
    try { if (edit.id) await api.put(`/root/templates/${edit.id}`, body); else await api.post('/root/templates', body); toast.success('Template saved'); setEdit(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) }
  }
  return (
    <>
      <PageHeader title="Module templates" subtitle="Each business type × inventory level has a template defining modules, menus and feature access applied when an organisation is created." actions={<button className="btn btn-primary" onClick={() => open()}>+ New template</button>} />
      <DataTable endpoint="/root/templates" clientSide refreshKey={key} columns={[
        { key: 'name', label: 'Template' }, { key: 'businessType', label: 'Business type' }, { key: 'inventoryLevel', label: 'Level' },
        { key: 'moduleCount', label: 'Modules' }, { key: 'isDefault', label: 'Default', render: (r) => r.isDefault ? '✓' : '' }, { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> },
      ]} actions={(r, reload) => <>
        <button className="btn btn-sm btn-outline-primary" onClick={() => open(r.id)}>Edit</button>
        <button className="btn btn-sm btn-outline-secondary" onClick={async () => { await api.post(`/root/templates/${r.id}/duplicate`); toast.success('Duplicated'); reload() }}>Duplicate</button>
        <button className="btn btn-sm btn-outline-danger" onClick={async () => { if ((await confirm({ message: 'Delete template? Templates in use are deactivated.', variant: 'danger' })).ok) { await api.del(`/root/templates/${r.id}`); reload() } }}>Delete</button>
      </>} />
      <Modal show={!!edit} title={edit?.id ? 'Edit template' : 'New template'} onClose={() => setEdit(null)} size="xl" footer={<><button className="btn btn-light" onClick={() => setEdit(null)}>Cancel</button><button className="btn btn-primary" onClick={save}>Save template</button></>}>
        {edit && <>
          <div className="row g-3 mb-3">
            <div className="col-md-6"><label className="form-label">Name *</label><input className="form-control" value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></div>
            <div className="col-md-3"><label className="form-label">Business type</label><select className="form-select" value={edit.businessTypeId} onChange={(e) => setEdit({ ...edit, businessTypeId: e.target.value })}>{ref.types.map((t: any) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></div>
            <div className="col-md-3"><label className="form-label">Inventory level</label><select className="form-select" value={edit.inventoryLevelId} onChange={(e) => setEdit({ ...edit, inventoryLevelId: e.target.value })}>{ref.levels.map((t: any) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></div>
            <div className="col-12"><label className="form-label">Description</label><input className="form-control" value={edit.description ?? ''} onChange={(e) => setEdit({ ...edit, description: e.target.value })} /></div>
            <div className="col-md-3"><div className="form-check form-switch"><input id="tdef" className="form-check-input" type="checkbox" checked={edit.isDefault} onChange={(e) => setEdit({ ...edit, isDefault: e.target.checked })} /><label htmlFor="tdef" className="form-check-label">Default for combination</label></div></div>
            <div className="col-md-3"><div className="form-check form-switch"><input id="tact" className="form-check-input" type="checkbox" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} /><label htmlFor="tact" className="form-check-label">Active</label></div></div>
            <div className="col-12"><label className="form-label">Default roles (JSON, optional)</label><textarea className="form-control font-monospace small" rows={3} placeholder='[{"code":"STOREKEEPER","name":"Storekeeper","level":50,"groups":{"Inventory":"View, Add, Edit"},"scope":"Own"}]' value={edit.defaultRolesJson ?? ''} onChange={(e) => setEdit({ ...edit, defaultRolesJson: e.target.value })} />
              <div className="form-text">Leave blank to use the standard role set (Organisation Admin, Branch/Warehouse/Inventory/Purchase/Sales Manager, Accountant, Storekeeper, Employee).</div></div>
          </div>
          <ModulePicker modules={ref.modules} selected={edit.selected} onChange={(s) => setEdit({ ...edit, selected: s })} actions={edit.actions} onActionsChange={(c, m) => setEdit({ ...edit, actions: { ...edit.actions, [c]: m } })} labels={edit.labels} onLabelChange={(c, l) => setEdit({ ...edit, labels: { ...edit.labels, [c]: l } })} />
        </>}
      </Modal>
    </>
  )
}

export function BusinessTypesPage() {
  const [edit, setEdit] = useState<any>(null)
  const [key, setKey] = useState(0)
  return (
    <>
      <PageHeader title="Business types" subtitle="Add custom business categories – templates are generated automatically for every inventory level." actions={<button className="btn btn-primary" onClick={() => setEdit({ isActive: true })}>+ New business type</button>} />
      <DataTable endpoint="/root/business-types" clientSide refreshKey={key} columns={[{ key: 'name', label: 'Name' }, { key: 'code', label: 'Code' }, { key: 'description', label: 'Description' }, { key: 'isSystem', label: 'Type', render: (r) => r.isSystem ? 'System' : 'Custom' }, { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> }]}
        actions={(r) => <button className="btn btn-sm btn-outline-primary" onClick={() => setEdit(r)}>Edit</button>} />
      <Modal show={!!edit} title="Business type" onClose={() => setEdit(null)}>
        {edit && <DynamicForm fields={[{ name: 'name', label: 'Name', required: true }, { name: 'code', label: 'Code', required: true, readOnlyOnEdit: true }, { name: 'description', label: 'Description', type: 'textarea', col: 12 }, { name: 'sortOrder', label: 'Sort order', type: 'number' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]}
          initial={edit} isEdit={!!edit.id} onCancel={() => setEdit(null)} onSubmit={async (v) => { if (edit.id) await api.put(`/root/business-types/${edit.id}`, v); else await api.post('/root/business-types', v); toast.success('Saved'); setEdit(null); setKey((k) => k + 1) }} />}
      </Modal>
    </>
  )
}

export function ModulesCatalogPage() {
  const [edit, setEdit] = useState<any>(null)
  const [key, setKey] = useState(0)
  return (
    <>
      <PageHeader title="Module catalogue" subtitle="Platform-wide modules, menu items and permission resources." />
      <DataTable endpoint="/root/modules" clientSide pageSize={100} refreshKey={key} columns={[{ key: 'group', label: 'Group' }, { key: 'name', label: 'Module' }, { key: 'code', label: 'Code', render: (r) => <code>{r.code}</code> }, { key: 'route', label: 'Route', hideOnMobile: true }, { key: 'supportedActions', label: 'Actions', hideOnMobile: true, render: (r) => <span className="small">{r.supportedActions}</span> }, { key: 'isCore', label: 'Core', render: (r) => r.isCore ? '✓' : '' }]}
        actions={(r) => <button className="btn btn-sm btn-outline-primary" onClick={() => setEdit(r)}>Edit</button>} />
      <Modal show={!!edit} title="Edit module" onClose={() => setEdit(null)}>
        {edit && <DynamicForm fields={[{ name: 'name', label: 'Display name', required: true }, { name: 'icon', label: 'Icon' }, { name: 'sortOrder', label: 'Sort order', type: 'number' }, { name: 'description', label: 'Description', type: 'textarea', col: 12 }, { name: 'isActive', label: 'Active', type: 'checkbox' }]}
          initial={edit} onCancel={() => setEdit(null)} onSubmit={async (v) => { await api.put(`/root/modules/${edit.code}`, v); toast.success('Saved'); setEdit(null); setKey((k) => k + 1) }} />}
      </Modal>
    </>
  )
}

export function PlatformUsersPage() {
  const [edit, setEdit] = useState<any>(null)
  const [key, setKey] = useState(0)
  return (
    <>
      <PageHeader title="Platform administrators" subtitle="Root Admins and Super Admins (SaaS administrators)." actions={<button className="btn btn-primary" onClick={() => setEdit({ userType: 'SuperAdmin', isActive: true })}>+ New administrator</button>} />
      <DataTable endpoint="/root/users" clientSide refreshKey={key} columns={[{ key: 'fullName', label: 'Name' }, { key: 'username', label: 'Username' }, { key: 'email', label: 'Email' }, { key: 'userType', label: 'Role' }, { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> }, { key: 'lastLoginAt', label: 'Last login', render: (r) => fmtDateTime(r.lastLoginAt) }]}
        actions={(r) => <button className="btn btn-sm btn-outline-primary" onClick={() => setEdit(r)}>Edit</button>} />
      <Modal show={!!edit} title="Platform administrator" onClose={() => setEdit(null)}>
        {edit && <DynamicForm fields={[{ name: 'fullName', label: 'Full name', required: true }, { name: 'username', label: 'Username', required: true }, { name: 'email', label: 'Email', type: 'email', required: true }, { name: 'userType', label: 'Role', type: 'select', required: true, options: [{ value: 'SuperAdmin', label: 'Super Admin' }, { value: 'RootAdmin', label: 'Root Admin' }] }, { name: 'password', label: edit.id ? 'New password (optional)' : 'Password', type: 'password', required: !edit.id }, { name: 'isActive', label: 'Active', type: 'checkbox' }]}
          initial={edit} onCancel={() => setEdit(null)} onSubmit={async (v) => { if (edit.id) await api.put(`/root/users/${edit.id}`, v); else await api.post('/root/users', v); toast.success('Saved'); setEdit(null); setKey((k) => k + 1) }} />}
      </Modal>
    </>
  )
}

export function PaymentsPage() {
  const [edit, setEdit] = useState<any>(null)
  const [key, setKey] = useState(0)
  return (
    <>
      <PageHeader title="Payments" subtitle="Subscription payments received from organisations." actions={<button className="btn btn-primary" onClick={() => setEdit({ currency: 'INR', method: 'BankTransfer', status: 'Completed' })}>+ Record payment</button>} />
      <DataTable endpoint="/root/payments" clientSide refreshKey={key} columns={[{ key: 'paymentDate', label: 'Date', render: (r) => fmtDate(r.paymentDate) }, { key: 'organisation', label: 'Organisation' }, { key: 'amount', label: 'Amount', render: (r) => fmtMoney(r.amount, r.currency) }, { key: 'method', label: 'Method' }, { key: 'reference', label: 'Reference' }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> }]} />
      <Modal show={!!edit} title="Record payment" onClose={() => setEdit(null)}>
        {edit && <DynamicForm fields={[{ name: 'organisationId', label: 'Organisation', type: 'entity', resource: '/root/organisations', required: true, col: 12 }, { name: 'amount', label: 'Amount', type: 'number', min: 0.01, required: true }, { name: 'currency', label: 'Currency' }, { name: 'paymentDate', label: 'Date', type: 'date', required: true }, { name: 'method', label: 'Method', type: 'select', required: true, options: ['BankTransfer', 'UPI', 'Card', 'Cheque', 'Cash'].map((m) => ({ value: m, label: m })) }, { name: 'reference', label: 'Reference' }, { name: 'status', label: 'Status', type: 'select', required: true, options: ['Completed', 'Pending', 'Failed', 'Refunded'].map((m) => ({ value: m, label: m })) }, { name: 'notes', label: 'Notes', type: 'textarea', col: 12 }]}
          initial={{ ...edit, paymentDate: new Date().toISOString() }} onCancel={() => setEdit(null)} onSubmit={async (v) => { await api.post('/root/payments', v); toast.success('Payment recorded'); setEdit(null); setKey((k) => k + 1) }} />}
      </Modal>
    </>
  )
}

export function AuditPage({ endpoint = '/root/audit', title = 'Audit logs' }: { endpoint?: string; title?: string }) {
  const [view, setView] = useState<any>(null)
  return (
    <>
      <PageHeader title={title} subtitle="Every create / update / delete with user, time, IP and changed values. Platform access to organisation data is flagged." />
      <DataTable endpoint={endpoint} columns={[
        { key: 'createdAt', label: 'Time', render: (r) => fmtDateTime(r.createdAt) }, { key: 'userName', label: 'User' }, { key: 'action', label: 'Action' },
        { key: 'entityType', label: 'Entity' }, { key: 'ipAddress', label: 'IP', hideOnMobile: true },
        { key: 'isPrivilegedAccess', label: '', render: (r) => r.isPrivilegedAccess ? <span className="badge text-bg-warning">Platform access</span> : null },
      ]} onRowClick={setView} />
      <Modal show={!!view} title={`${view?.action} ${view?.entityType}`} onClose={() => setView(null)} size="lg">
        <pre className="small bg-body-secondary p-2 rounded" style={{ whiteSpace: 'pre-wrap' }}>{view && JSON.stringify(JSON.parse(view.changes || '{}'), null, 2)}</pre>
      </Modal>
    </>
  )
}

export function PlatformSettingsPage() {
  const [s, setS] = useState<Record<string, string> | null>(null)
  const [to, setTo] = useState('')
  useEffect(() => { api.get('/root/settings').then(setS) }, [])
  if (!s) return <Skeleton />
  const F = (k: string, label: string, type = 'text') => <div className="col-md-6" key={k}><label className="form-label">{label}</label><input type={type} className="form-control" value={s[k] ?? ''} onChange={(e) => setS({ ...s, [k]: e.target.value })} /></div>
  return (
    <>
      <PageHeader title="Platform settings" />
      <div className="card"><div className="card-body">
        <h6>Application</h6>
        <div className="row g-3 mb-4">{F('App.Name', 'Application name')}{F('App.Url', 'Application URL')}{F('Support.Email', 'Support email')}{F('Support.Phone', 'Support number')}</div>
        <h6>Platform SMTP (welcome emails, password reset)</h6>
        <div className="row g-3 mb-2">{F('Smtp.Host', 'SMTP host')}{F('Smtp.Port', 'SMTP port', 'number')}{F('Smtp.Username', 'Username')}{F('Smtp.Password', 'Password (stored encrypted)', 'password')}{F('Smtp.FromEmail', 'From email')}{F('Smtp.FromName', 'From name')}
          <div className="col-md-6"><div className="form-check form-switch mt-4"><input id="ssl" className="form-check-input" type="checkbox" checked={s['Smtp.UseSsl'] !== 'false'} onChange={(e) => setS({ ...s, 'Smtp.UseSsl': String(e.target.checked) })} /><label htmlFor="ssl" className="form-check-label">SSL / TLS</label></div></div></div>
        <div className="input-group mb-4" style={{ maxWidth: 420 }}><input className="form-control" placeholder="test@example.com" value={to} onChange={(e) => setTo(e.target.value)} /><button className="btn btn-outline-secondary" onClick={async () => { const r = await api.post<any>('/root/settings/test-email', { to }); r.success ? toast.success(r.message) : toast.error(r.message) }}>Send test email</button></div>
        <h6>Backup & data retention</h6>
        <div className="row g-3">{F('Backup.ScheduleHours', 'Automatic platform backup every (hours, 0 = off)', 'number')}{F('Backup.RetentionDays', 'Keep platform backups (days)', 'number')}{F('Data.AuditRetentionDays', 'Audit log retention (days, informational)', 'number')}</div>
        <div className="text-end mt-3"><button className="btn btn-primary" onClick={async () => { try { await api.put('/root/settings', s); toast.success('Settings saved') } catch (e) { applyServerErrors(e) } }}>Save settings</button></div>
      </div></div>
    </>
  )
}

export function BackupsPage({ platform = true }: { platform?: boolean }) {
  const [key, setKey] = useState(0)
  const [busy, setBusy] = useState(false)
  const base = platform ? '/root/backups' : '/backups'
  return (
    <>
      <PageHeader title={platform ? 'Platform backups' : 'Backup & data export'}
        subtitle={platform ? 'PostgreSQL custom-format dumps (pg_dump). Restore with scripts/db-restore.sh. Organisation exports are listed per organisation.' : 'Export all of your organisation data as JSON (zip). Only your organisation\'s exports are visible here.'}
        actions={<button className="btn btn-primary" disabled={busy} onClick={async () => { setBusy(true); try { const r = await api.post<any>(platform ? '/root/backups' : '/backups/export'); r.status === 'Failed' ? toast.error(r.error) : toast.success('Backup completed'); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } finally { setBusy(false) } }}>{busy ? 'Working…' : platform ? 'Run backup now' : 'Export organisation data'}</button>} />
      <DataTable endpoint={base} clientSide refreshKey={key} columns={[
        { key: 'createdAt', label: 'Created', render: (r) => fmtDateTime(r.createdAt) }, { key: 'type', label: 'Type' }, { key: 'fileName', label: 'File' },
        { key: 'sizeBytes', label: 'Size', render: (r) => `${(r.sizeBytes / 1024 / 1024).toFixed(2)} MB` }, { key: 'status', label: 'Status', render: (r) => <><StatusBadge status={r.status} /> {r.error && <span className="small text-danger">{r.error}</span>}</> },
        { key: 'verificationPassed', label: 'Verified', render: (r) => r.verifiedAt ? (r.verificationPassed ? <span className="text-success">✓ {fmtDate(r.verifiedAt)}</span> : <span className="text-danger">✗ failed</span>) : '—' },
      ]} actions={(r, reload) => r.status === 'Completed' && <>
        <button className="btn btn-sm btn-outline-secondary" onClick={async () => { await api.post(`${base}/${r.id}/verify`); reload() }}>Verify</button>
        <button className="btn btn-sm btn-outline-primary" onClick={() => api.download(`${base}/${r.id}/download`)}>Download</button>
      </>} />
    </>
  )
}
