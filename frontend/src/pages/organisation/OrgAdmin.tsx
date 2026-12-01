import { useEffect, useState } from 'react'
import { toast } from 'react-toastify'
import { Plus } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable } from '../../components/DataTable'
import { DynamicForm, EntitySelect, ImageUpload, SimpleSelect, applyServerErrors, type FieldDef } from '../../components/forms'
import { KeyValue, Modal, PageHeader, Skeleton, StatusBadge, Tabs, useConfirm } from '../../components/ui'
import { ACTIONS, flagValue, fmtDate, fmtDateTime, hasFlag, humanize, toMask } from '../../utils/format'

// ---------------- Employees ----------------
export function EmployeesPage() {
  const { can } = useAuth()
  const [edit, setEdit] = useState<any>(null)
  const [roles, setRoles] = useState<any[]>([])
  const [warehouses, setWarehouses] = useState<any[]>([])
  const [key, setKey] = useState(0)
  const confirm = useConfirm()
  useEffect(() => { api.get<any[]>('/roles').then(setRoles).catch(() => {}); api.get<any>('/masters/warehouses', { pageSize: 200 }).then((r) => setWarehouses(r.items)).catch(() => {}) }, [])
  const open = async (id?: string) => setEdit(id ? await api.get(`/employees/${id}`) : { isActive: true, createLogin: true, roleIds: [], warehouseIds: [] })
  const save = async () => {
    try {
      const body = { ...edit, createLogin: edit.createLogin && !edit.hasLogin, joiningDate: edit.joiningDate ? new Date(edit.joiningDate).toISOString() : null }
      if (edit.id) await api.put(`/employees/${edit.id}`, body); else await api.post('/employees', body)
      toast.success('Employee saved'); setEdit(null); setKey((k) => k + 1)
    } catch (e) { applyServerErrors(e) }
  }
  const F = (k: string, label: string, type = 'text', col = 4) => <div className={`col-md-${col}`}><label className="form-label">{label}</label><input type={type} className="form-control" value={k === 'joiningDate' ? (edit[k] ?? '').slice(0, 10) : edit[k] ?? ''} onChange={(e) => setEdit({ ...edit, [k]: e.target.value })} /></div>
  return (
    <>
      <PageHeader title="Employees & users" subtitle="Employee master, login credentials, roles, branch/department and warehouse restrictions" actions={can('employees', 'Add') && <button className="btn btn-primary" onClick={() => open()}><Plus size={16} /> Add employee</button>} />
      <DataTable endpoint="/employees" refreshKey={key} onRowClick={can('employees', 'Edit') ? (r) => open(r.id) : undefined} columns={[
        { key: 'employeeCode', label: 'Code' }, { key: 'fullName', label: 'Name', render: (r) => <div className="d-flex align-items-center gap-2">{r.photoUrl && <img src={r.photoUrl} alt="" width={28} height={28} className="rounded-circle" />}<span>{r.fullName}{r.isOwner && <span className="badge text-bg-primary ms-1">Owner</span>}</span></div> },
        { key: 'department', label: 'Department' }, { key: 'designation', label: 'Designation', hideOnMobile: true }, { key: 'branch', label: 'Branch', hideOnMobile: true },
        { key: 'username', label: 'Login', render: (r) => r.hasLogin ? <>{r.username} <span className="small text-secondary">{r.roles.map((x: any) => x.name).join(', ')}</span></> : <span className="text-secondary small">no login</span> },
        { key: 'lastLoginAt', label: 'Last login', render: (r) => fmtDateTime(r.lastLoginAt), hideOnMobile: true }, { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> },
      ]} actions={(r, reload) => <>
        {r.hasLogin && can('employees', 'Edit') && <button className="btn btn-sm btn-outline-secondary" onClick={async () => { if ((await confirm({ message: `Reset password for ${r.fullName}?` })).ok) { const x = await api.post<any>(`/employees/${r.id}/reset-password`); await confirm({ title: 'Temporary password', message: <code className="fs-5">{x.temporaryPassword}</code>, confirmText: 'Done' }) } }}>Reset password</button>}
        {r.isActive && !r.isOwner && can('employees', 'Delete') && <button className="btn btn-sm btn-outline-danger" onClick={async () => { if ((await confirm({ message: `Deactivate ${r.fullName}? Their login will be disabled.`, variant: 'danger' })).ok) { try { await api.del(`/employees/${r.id}`); reload() } catch (e) { applyServerErrors(e) } } }}>Deactivate</button>}
      </>} />
      <Modal show={!!edit} title={edit?.id ? `Edit ${edit.fullName}` : 'Add employee'} size="xl" onClose={() => setEdit(null)} footer={<><button className="btn btn-light" onClick={() => setEdit(null)}>Cancel</button><button className="btn btn-primary" onClick={save}>Save</button></>}>
        {edit && <div className="row g-3">
          {F('employeeCode', 'Employee code (blank = auto)')}{F('fullName', 'Full name *', 'text', 8)}{F('email', 'Email', 'email')}{F('mobile', 'Mobile')}{F('joiningDate', 'Joining date', 'date')}
          <div className="col-md-4"><label className="form-label">Department</label><EntitySelect resource="departments" value={edit.departmentId} onChange={(v) => setEdit({ ...edit, departmentId: v })} /></div>
          <div className="col-md-4"><label className="form-label">Designation</label><EntitySelect resource="designations" value={edit.designationId} onChange={(v) => setEdit({ ...edit, designationId: v })} /></div>
          <div className="col-md-4"><label className="form-label">Branch</label><EntitySelect resource="branches" value={edit.branchId} onChange={(v) => setEdit({ ...edit, branchId: v })} /></div>
          <div className="col-md-6"><label className="form-label">Reporting manager</label><EntitySelect resource="/employees" labelKey="fullName" value={edit.reportingManagerId} onChange={(v) => setEdit({ ...edit, reportingManagerId: v })} /></div>
          <div className="col-md-6"><label className="form-label">Profile photo</label><ImageUpload value={edit.photoUrl} onChange={(v) => setEdit({ ...edit, photoUrl: v })} entityType="EmployeePhoto" /></div>
          {F('address', 'Address', 'text', 12)}
          <div className="col-12"><div className="form-check form-switch"><input id="eact" type="checkbox" className="form-check-input" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} /><label htmlFor="eact" className="form-check-label">Active</label></div></div>
          <div className="col-12"><h6 className="mt-2 mb-0">Login credentials & access</h6></div>
          {!edit.hasLogin && <div className="col-12"><div className="form-check form-switch"><input id="cl" type="checkbox" className="form-check-input" checked={edit.createLogin} onChange={(e) => setEdit({ ...edit, createLogin: e.target.checked })} /><label htmlFor="cl" className="form-check-label">Create a login for this employee</label></div></div>}
          {(edit.createLogin || edit.hasLogin) && <>
            <div className="col-md-4"><label className="form-label">Username</label><input className="form-control" disabled={edit.hasLogin} value={edit.username ?? ''} onChange={(e) => setEdit({ ...edit, username: e.target.value })} placeholder="defaults to email" /></div>
            <div className="col-md-4"><label className="form-label">{edit.hasLogin ? 'New password (optional)' : 'Password *'}</label><input type="password" className="form-control" value={edit.password ?? ''} onChange={(e) => setEdit({ ...edit, password: e.target.value })} /><div className="form-text">Temporary – user must change at first login.</div></div>
            <div className="col-md-4"><label className="form-label">Roles</label><SimpleSelect isMulti value={edit.roleIds} options={roles.map((r) => ({ value: r.id, label: r.name }))} onChange={(v) => setEdit({ ...edit, roleIds: v })} /></div>
            <div className="col-md-12"><label className="form-label">Warehouse restriction (empty = all warehouses)</label><SimpleSelect isMulti value={edit.warehouseIds} options={warehouses.map((w) => ({ value: w.id, label: w.name }))} onChange={(v) => setEdit({ ...edit, warehouseIds: v })} /></div>
          </>}
          {edit.hasLogin && edit.id && <div className="col-12"><UserOverrides employeeId={edit.id} overrides={edit.permissionOverrides ?? []} /></div>}
        </div>}
      </Modal>
    </>
  )
}

function UserOverrides({ employeeId, overrides }: { employeeId: string; overrides: any[] }) {
  const [tree, setTree] = useState<any[]>([])
  const [rows, setRows] = useState<Record<string, { allow: number; deny: number }>>(Object.fromEntries(overrides.map((o) => [o.moduleCode, { allow: toMask(o.allow), deny: toMask(o.deny) }])))
  const [open, setOpen] = useState(false)
  useEffect(() => { if (open) api.get<any[]>('/roles/module-tree').then(setTree) }, [open])
  return (
    <details onToggle={(e) => setOpen((e.target as HTMLDetailsElement).open)}>
      <summary className="small fw-semibold">User-specific permission overrides (grant / deny on top of roles)</summary>
      {tree.map((g) => <div key={g.group} className="mt-2"><div className="small text-uppercase text-secondary fw-bold">{g.group}</div>
        {g.modules.map((m: any) => { const r = rows[m.code] ?? { allow: 0, deny: 0 }; return (
          <div key={m.code} className="d-flex flex-wrap gap-2 align-items-center small border-bottom py-1"><span style={{ width: 200 }}>{m.name}</span>
            {ACTIONS.filter((a) => hasFlag(toMask(m.supportedActions), a)).map((a) => {
              const state = hasFlag(r.allow, a) ? 'allow' : hasFlag(r.deny, a) ? 'deny' : 'inherit'
              const next = state === 'inherit' ? 'allow' : state === 'allow' ? 'deny' : 'inherit'
              return <button key={a} type="button" className={`btn btn-sm py-0 ${state === 'allow' ? 'btn-success' : state === 'deny' ? 'btn-danger' : 'btn-outline-secondary'}`}
                onClick={() => setRows({ ...rows, [m.code]: { allow: next === 'allow' ? r.allow | flagValue(a) : r.allow & ~flagValue(a), deny: next === 'deny' ? r.deny | flagValue(a) : r.deny & ~flagValue(a) } })}>{a}</button>
            })}
          </div>) })}
      </div>)}
      {open && <button className="btn btn-sm btn-primary mt-2" onClick={async () => { try { await api.put(`/employees/${employeeId}/permissions`, Object.entries(rows).map(([moduleCode, v]) => ({ moduleCode, allow: v.allow, deny: v.deny, dataScope: null }))); toast.success('Overrides saved') } catch (e) { applyServerErrors(e) } }}>Save overrides</button>}
    </details>
  )
}

// ---------------- Roles (visual rights tree) ----------------
export function RolesPage() {
  const { can } = useAuth()
  const [roles, setRoles] = useState<any[] | null>(null)
  const [tree, setTree] = useState<any[]>([])
  const [sel, setSel] = useState<any>(null)
  const confirm = useConfirm()
  const load = () => api.get<any[]>('/roles').then((r) => { setRoles(r); if (sel) setSel(r.find((x) => x.id === sel.id) ? toEdit(r.find((x) => x.id === sel.id)) : null) })
  const toEdit = (r: any) => ({ ...r, perms: Object.fromEntries(r.permissions.map((p: any) => [p.moduleCode, { actions: toMask(p.actions), scope: p.dataScope }])) })
  useEffect(() => { load(); api.get<any[]>('/roles/module-tree').then(setTree) }, []) // eslint-disable-line react-hooks/exhaustive-deps
  if (!roles) return <Skeleton />
  const setPerm = (code: string, actions: number, scope?: string) => setSel({ ...sel, perms: { ...sel.perms, [code]: { actions, scope: scope ?? sel.perms[code]?.scope ?? 'All' } } })
  const save = async () => {
    const body = { name: sel.name, code: sel.code, description: sel.description, hierarchyLevel: sel.hierarchyLevel ?? 50, permissions: Object.entries(sel.perms).filter(([, v]: any) => v.actions).map(([moduleCode, v]: any) => ({ moduleCode, actions: v.actions, dataScope: v.scope ?? 'All' })) }
    try { const r = sel.id ? await api.put<any>(`/roles/${sel.id}`, body) : await api.post<any>('/roles', body); toast.success('Role saved'); setSel({ ...sel, id: r.id }); load() } catch (e) { applyServerErrors(e) }
  }
  const readOnly = sel?.code === 'ORG_ADMIN' || !can('roles', sel?.id ? 'Edit' : 'Add')
  return (
    <>
      <PageHeader title="Roles & rights" subtitle="Visual role rights tree: module × action permissions with data scope (own / department / branch / all)" actions={can('roles', 'Add') && <button className="btn btn-primary" onClick={() => setSel({ name: '', perms: {}, hierarchyLevel: 50 })}><Plus size={16} /> New role</button>} />
      <div className="row g-3">
        <div className="col-lg-3"><div className="list-group">{roles.map((r) => <button key={r.id} className={`list-group-item list-group-item-action d-flex justify-content-between ${sel?.id === r.id ? 'active' : ''}`} onClick={() => setSel(toEdit(r))}><span>{r.name}{r.isSystem && <span className="small opacity-75"> · system</span>}</span><span className="badge text-bg-light">{r.users}</span></button>)}</div></div>
        <div className="col-lg-9">{!sel ? <div className="card"><div className="card-body text-secondary">Select a role to view or edit its rights.</div></div> : (
          <div className="card"><div className="card-body">
            <div className="row g-2 mb-3">
              <div className="col-md-5"><label className="form-label">Role name</label><input className="form-control" disabled={readOnly} value={sel.name} onChange={(e) => setSel({ ...sel, name: e.target.value })} /></div>
              <div className="col-md-5"><label className="form-label">Description</label><input className="form-control" disabled={readOnly} value={sel.description ?? ''} onChange={(e) => setSel({ ...sel, description: e.target.value })} /></div>
              <div className="col-md-2"><label className="form-label">Level</label><input type="number" className="form-control" disabled={readOnly} value={sel.hierarchyLevel ?? 50} onChange={(e) => setSel({ ...sel, hierarchyLevel: Number(e.target.value) })} /></div>
            </div>
            {sel.code === 'ORG_ADMIN' && <div className="alert alert-info small">Organisation Admin always has every permission on enabled modules.</div>}
            <div className="rights-tree">
              {tree.map((g) => <div key={g.group} className="mb-3">
                <div className="d-flex align-items-center gap-2 border-bottom pb-1 mb-1"><strong className="small text-uppercase">{g.group}</strong>
                  {!readOnly && <><button className="btn btn-link btn-sm p-0" onClick={() => { const p = { ...sel.perms }; g.modules.forEach((m: any) => (p[m.code] = { actions: toMask(m.supportedActions), scope: p[m.code]?.scope ?? 'All' })); setSel({ ...sel, perms: p }) }}>grant all</button>
                    <button className="btn btn-link btn-sm p-0 text-danger" onClick={() => { const p = { ...sel.perms }; g.modules.forEach((m: any) => delete p[m.code]); setSel({ ...sel, perms: p }) }}>clear</button></>}</div>
                {g.modules.map((m: any) => {
                  const cur = sel.code === 'ORG_ADMIN' ? toMask(m.supportedActions) : sel.perms[m.code]?.actions ?? 0
                  return <div key={m.code} className="module-row d-flex flex-wrap align-items-center gap-2 py-1 ps-3 small">
                    <span style={{ width: 210 }} className="fw-medium">└ {m.name}</span>
                    {ACTIONS.filter((a) => hasFlag(toMask(m.supportedActions), a)).map((a) => <label key={a} className="form-check-label"><input type="checkbox" className="form-check-input me-1" disabled={readOnly} checked={hasFlag(cur, a)} onChange={(e) => setPerm(m.code, e.target.checked ? cur | flagValue(a) | flagValue('View') : a === 'View' ? 0 : cur & ~flagValue(a))} />{a}</label>)}
                    {cur > 0 && <select className="form-select form-select-sm ms-auto" style={{ width: 150 }} disabled={readOnly} value={sel.perms[m.code]?.scope ?? 'All'} onChange={(e) => setPerm(m.code, cur, e.target.value)} aria-label="Data scope">
                      <option value="Own">View own data</option><option value="Department">Department data</option><option value="Branch">Branch data</option><option value="All">All data</option></select>}
                  </div>
                })}
              </div>)}
            </div>
            {!readOnly && <div className="d-flex gap-2 justify-content-end">
              {sel.id && !sel.isSystem && <button className="btn btn-outline-danger" onClick={async () => { if ((await confirm({ message: 'Delete this role?', variant: 'danger' })).ok) { try { await api.del(`/roles/${sel.id}`); setSel(null); load() } catch (e) { applyServerErrors(e) } } }}>Delete</button>}
              <button className="btn btn-primary" onClick={save}>Save role</button></div>}
          </div></div>)}
        </div>
      </div>
    </>
  )
}

// ---------------- Settings ----------------
const SETTINGS_FIELDS: FieldDef[] = [
  { name: 'name', label: 'Organisation name', required: true, section: 'General' }, { name: 'gstin', label: 'GSTIN' }, { name: 'pan', label: 'PAN' }, { name: 'cin', label: 'CIN' },
  { name: 'email', label: 'Email', type: 'email' }, { name: 'mobile', label: 'Contact number' }, { name: 'contactPerson', label: 'Contact person' }, { name: 'website', label: 'Website' },
  { name: 'address', label: 'Address', type: 'textarea', col: 12 }, { name: 'city', label: 'City', col: 4 }, { name: 'state', label: 'State', col: 4 }, { name: 'pinCode', label: 'PIN code', col: 4 },
  { name: 'currency', label: 'Currency', type: 'select', required: true, options: ['INR', 'USD', 'EUR', 'GBP', 'AED', 'SGD'].map((c) => ({ value: c, label: c })), col: 4, section: 'Regional' },
  { name: 'timeZone', label: 'Time zone', type: 'select', required: true, options: ['Asia/Kolkata', 'Asia/Dubai', 'Asia/Singapore', 'Europe/London', 'America/New_York', 'UTC'].map((c) => ({ value: c, label: c })), col: 4 },
  { name: 'financialYearStartMonth', label: 'Financial year start month', type: 'number', min: 1, max: 12, col: 4 },
  { name: 'dateFormat', label: 'Date format', type: 'select', required: true, options: ['dd-MM-yyyy', 'dd/MM/yyyy', 'MM/dd/yyyy', 'yyyy-MM-dd', 'dd MMM yyyy'].map((c) => ({ value: c, label: c })), col: 4 },
  { name: 'numberFormat', label: 'Number format', type: 'select', required: true, options: [{ value: 'en-IN', label: '1,23,456.78 (Indian)' }, { value: 'en-US', label: '123,456.78 (International)' }], col: 4 },
  { name: 'valuationMethod', label: 'Stock valuation method', type: 'select', required: true, options: [{ value: 'WeightedAverage', label: 'Weighted average cost' }, { value: 'FIFO', label: 'FIFO' }, { value: 'LIFO', label: 'LIFO (only where permitted)' }, { value: 'FEFO', label: 'FEFO (expiry-sensitive)' }], col: 4, section: 'Inventory policy' },
  { name: 'allowNegativeStock', label: 'Allow negative stock', type: 'checkbox', col: 4 }, { name: 'expiryAlertDays', label: 'Expiry alert (days before)', type: 'number', min: 1, col: 4 },
]

export function OrgSettingsPage() {
  const [d, setD] = useState<any>(null)
  useEffect(() => { api.get('/settings/general').then(setD) }, [])
  if (!d) return <Skeleton />
  return (
    <>
      <PageHeader title="Organisation settings" subtitle={`${d.code} · ${d.businessType} · ${d.inventoryLevel}`} />
      <div className="card"><div className="card-body"><DynamicForm fields={SETTINGS_FIELDS} initial={d} onSubmit={async (v) => { await api.put('/settings/general', v); toast.success('Settings saved – reload to apply regional formats') }} /></div></div>
    </>
  )
}

export function BrandingPage() {
  const { setBranding, reload } = useAuth()
  const [b, setB] = useState<any>(null)
  useEffect(() => { api.get('/settings/branding').then(setB) }, [])
  if (!b) return <Skeleton />
  const color = (k: string, label: string) => <div className="col-6 col-md-4 col-lg-2" key={k}><label className="form-label small">{label}</label><input type="color" className="form-control form-control-color w-100" disabled={!b.allowCustomBranding} value={b[k] ?? '#000000'} onChange={(e) => { const nb = { ...b, [k]: e.target.value }; setB(nb); setBranding(nb) }} /></div>
  return (
    <>
      <PageHeader title="Branding & theme" subtitle="Logo, favicon, colours and login page branding for your organisation" />
      {!b.allowCustomBranding && <div className="alert alert-warning">Branding for your organisation is managed by the platform administrator.</div>}
      <div className="card"><div className="card-body"><div className="row g-3">
        <div className="col-md-6"><label className="form-label">Logo</label><ImageUpload value={b.logoUrl} onChange={(v) => setB({ ...b, logoUrl: v })} entityType="OrganisationLogo" /></div>
        <div className="col-md-6"><label className="form-label">Favicon</label><ImageUpload value={b.faviconUrl} onChange={(v) => setB({ ...b, faviconUrl: v })} entityType="OrganisationFavicon" /></div>
        {color('primaryColor', 'Primary')}{color('secondaryColor', 'Secondary')}{color('sidebarColor', 'Sidebar')}{color('headerColor', 'Header')}{color('buttonColor', 'Buttons')}
        <div className="col-md-4"><label className="form-label">Default theme</label><select className="form-select" value={b.defaultTheme} onChange={(e) => setB({ ...b, defaultTheme: e.target.value })}><option value="light">Light</option><option value="dark">Dark</option><option value="custom">Custom</option></select></div>
        <div className="col-md-8"><label className="form-label">Login page message</label><input className="form-control" value={b.loginBannerText ?? ''} onChange={(e) => setB({ ...b, loginBannerText: e.target.value })} /><div className="form-text">Shown on <code>/login?org={b.code}</code></div></div>
      </div>
        <div className="text-end mt-3"><button className="btn btn-primary" disabled={!b.allowCustomBranding} onClick={async () => { try { await api.put('/settings/branding', b); toast.success('Branding saved'); reload() } catch (e) { applyServerErrors(e) } }}>Save branding</button></div>
      </div></div>
    </>
  )
}

export function CommunicationPage() {
  const [d, setD] = useState<any>(null)
  const [to, setTo] = useState('')
  const [mobile, setMobile] = useState('')
  const load = () => api.get('/settings/communication').then(setD)
  useEffect(() => { load() }, [])
  if (!d) return <Skeleton />
  const F = (k: string, label: string, type = 'text', col = 4) => <div className={`col-md-${col}`} key={k}><label className="form-label">{label}</label><input type={type} className="form-control" value={d[k] ?? ''} onChange={(e) => setD({ ...d, [k]: type === 'number' ? Number(e.target.value) : e.target.value })} /></div>
  const templates = [{ code: 'WELCOME', channel: 'Email' }, { code: 'LOW_STOCK', channel: 'Email' }, { code: 'APPROVAL_REQUIRED', channel: 'Email' }, { code: 'TASK_ASSIGNED', channel: 'Email' }, { code: 'LOW_STOCK', channel: 'SMS' }]
  const tpl = (c: string, ch: string) => d.templates.find((t: any) => t.code === c && t.channel === ch) ?? { code: c, channel: ch, subject: '', body: '' }
  return (
    <>
      <PageHeader title="Email & SMS settings" subtitle="Credentials are stored encrypted and are never returned to the browser." />
      <div className="card mb-3"><div className="card-body"><h6>SMTP</h6><div className="row g-3">
        {F('smtpHost', 'SMTP host')}{F('smtpPort', 'Port', 'number', 2)}{F('smtpUsername', 'Username', 'text', 3)}
        <div className="col-md-3"><label className="form-label">Password {d.smtpPasswordConfigured && <span className="badge text-bg-success">configured</span>}</label><input type="password" className="form-control" placeholder={d.smtpPasswordConfigured ? '•••••• (unchanged)' : ''} onChange={(e) => setD({ ...d, smtpPassword: e.target.value })} /></div>
        {F('fromEmail', 'From email', 'email')}{F('fromName', 'From name')}
        <div className="col-md-4"><div className="form-check form-switch mt-4"><input id="ssl" type="checkbox" className="form-check-input" checked={d.smtpUseSsl} onChange={(e) => setD({ ...d, smtpUseSsl: e.target.checked })} /><label htmlFor="ssl" className="form-check-label">SSL / TLS</label></div></div>
      </div>
        <div className="input-group mt-3" style={{ maxWidth: 420 }}><input className="form-control" placeholder="Send test to…" value={to} onChange={(e) => setTo(e.target.value)} /><button className="btn btn-outline-secondary" onClick={async () => { try { const r = await api.post<any>('/settings/communication/test-email', { to }); r.success ? toast.success(r.message) : toast.error(r.message) } catch (e) { applyServerErrors(e) } }}>Test email</button></div>
      </div></div>
      <div className="card mb-3"><div className="card-body"><h6>SMS gateway (generic HTTP JSON API)</h6><div className="row g-3">
        {F('smsProvider', 'Provider name')}{F('smsApiUrl', 'API URL', 'url', 5)}{F('smsSenderId', 'Sender ID', 'text', 3)}
        <div className="col-md-4"><label className="form-label">API key {d.smsApiKeyConfigured && <span className="badge text-bg-success">configured</span>}</label><input type="password" className="form-control" placeholder={d.smsApiKeyConfigured ? '•••••• (unchanged)' : ''} onChange={(e) => setD({ ...d, smsApiKey: e.target.value })} /></div>
        <div className="col-md-4"><div className="form-check form-switch mt-4"><input id="wa" type="checkbox" className="form-check-input" checked={d.whatsAppEnabled} onChange={(e) => setD({ ...d, whatsAppEnabled: e.target.checked })} /><label htmlFor="wa" className="form-check-label">WhatsApp (future-ready flag)</label></div></div>
      </div>
        <div className="input-group mt-3" style={{ maxWidth: 420 }}><input className="form-control" placeholder="Mobile number" value={mobile} onChange={(e) => setMobile(e.target.value)} /><button className="btn btn-outline-secondary" onClick={async () => { try { const r = await api.post<any>('/settings/communication/test-sms', { to: mobile }); r.success ? toast.success(r.message) : toast.error(r.message) } catch (e) { applyServerErrors(e) } }}>Test SMS</button></div>
      </div></div>
      <div className="card mb-3"><div className="card-body"><h6>Support contact</h6><div className="row g-3">{F('supportEmail', 'Support email', 'email')}{F('supportPhone', 'Support number')}</div></div></div>
      <div className="card mb-3"><div className="card-body"><h6>Notification templates</h6>
        {templates.map(({ code, channel }) => { const t = tpl(code, channel); return <div key={code + channel} className="row g-2 mb-2"><div className="col-md-3 small fw-semibold pt-2">{humanize(code)} ({channel})</div>
          <div className="col-md-3"><input className="form-control form-control-sm" placeholder="Subject" value={t.subject} onChange={(e) => setD({ ...d, templates: [...d.templates.filter((x: any) => !(x.code === code && x.channel === channel)), { ...t, subject: e.target.value }] })} /></div>
          <div className="col-md-6"><input className="form-control form-control-sm" placeholder="Body – placeholders like {{name}}" value={t.body} onChange={(e) => setD({ ...d, templates: [...d.templates.filter((x: any) => !(x.code === code && x.channel === channel)), { ...t, body: e.target.value }] })} /></div></div> })}
      </div></div>
      <div className="text-end"><button className="btn btn-primary" onClick={async () => { try { await api.put('/settings/communication', d); toast.success('Saved'); load() } catch (e) { applyServerErrors(e) } }}>Save settings</button></div>
    </>
  )
}

export function SubscriptionPage() {
  const { reload } = useAuth()
  const [d, setD] = useState<any>(null)
  const [key, setKey] = useState('')
  const [verify, setVerify] = useState<any>(null)
  const load = () => api.get('/subscription').then(setD)
  useEffect(() => { load() }, [])
  if (!d) return <Skeleton />
  const s = d.state
  const activate = async () => { try { const r = await api.post<any>('/subscription/activate', { licenceKey: key }); toast.success(`Licence ${r.licenceNumber} activated – ${r.plan}`); setKey(''); load(); reload() } catch (e) { applyServerErrors(e) } }
  return (
    <>
      <PageHeader title="Subscription & licence" />
      <div className="row g-3">
        <div className="col-lg-5"><div className={`card border-${s.canWrite ? 'success' : 'danger'}`}><div className="card-body">
          <div className="small text-secondary">Current plan</div>
          <div className="fs-4 fw-bold">{s.planName} <StatusBadge status={s.status} /></div>
          <p className="mb-2">{s.message}</p>
          <KeyValue items={[['Valid until', s.endDate ? fmtDate(s.endDate) : 'Never expires'], ['Grace until', s.graceEndsAt ? fmtDate(s.graceEndsAt) : '—'], ['Users', `${d.usage.users} / ${s.maxUsers}`], ['Products', `${d.usage.products} / ${s.maxProducts}`], ['Warehouses', `${d.usage.warehouses} / ${s.maxWarehouses}`], ['Branches', `${d.usage.branches} / ${s.maxBranches}`]]} />
        </div></div></div>
        <div className="col-lg-7"><div className="card"><div className="card-body">
          <h6>Activate / renew licence</h6>
          <p className="small text-secondary">Paste the activation key provided by your platform administrator, or upload the <code>.lic</code> file (offline activation). Keys are verified with a digital signature and can be activated only once.</p>
          <textarea className="form-control font-monospace small mb-2" rows={4} placeholder="IMOS1.…" value={key} onChange={(e) => setKey(e.target.value)} />
          <div className="d-flex flex-wrap gap-2">
            <button className="btn btn-primary" disabled={!key.trim()} onClick={activate}>Activate licence</button>
            <button className="btn btn-outline-secondary" disabled={!key.trim()} onClick={async () => setVerify(await api.post('/subscription/verify', { licenceKey: key }))}>Verify only</button>
            <label className="btn btn-outline-secondary mb-0">Upload .lic<input type="file" accept=".lic,.txt" hidden onChange={async (e) => { const f = e.target.files?.[0]; if (!f) return; const fd = new FormData(); fd.append('file', f); try { const r = await api.upload<any>('/subscription/activate-file', fd); toast.success(`Licence ${r.licenceNumber} activated`); load(); reload() } catch (er) { applyServerErrors(er) } }} /></label>
          </div>
          {verify && <div className={`alert mt-2 small ${verify.valid ? 'alert-success' : 'alert-danger'}`}>{verify.valid ? <>Signature valid · plan {verify.payload.planCode} · expires {verify.payload.exp ? fmtDate(verify.payload.exp) : 'never'} · users {verify.payload.users}</> : verify.message}</div>}
        </div></div></div>
        <div className="col-lg-6"><div className="card"><div className="card-header bg-transparent fw-semibold">Subscription history</div><ul className="list-group list-group-flush small">{d.history.map((h: any) => <li key={h.id} className="list-group-item d-flex justify-content-between"><span>{h.plan} {h.isCurrent && <span className="badge text-bg-primary">current</span>}<br /><span className="text-secondary">{fmtDate(h.startDate)} → {h.endDate ? fmtDate(h.endDate) : 'never'}</span></span><StatusBadge status={h.status} /></li>)}</ul></div></div>
        <div className="col-lg-6"><div className="card"><div className="card-header bg-transparent fw-semibold">Activation history</div><ul className="list-group list-group-flush small">{d.activations.length === 0 && <li className="list-group-item text-secondary">None</li>}{d.activations.map((a: any) => <li key={a.id} className="list-group-item">{fmtDateTime(a.createdAt)} – <span className={a.success ? 'text-success' : 'text-danger'}>{a.message}</span> ({a.mode})</li>)}</ul></div></div>
        <div className="col-12"><div className="card"><div className="card-header bg-transparent fw-semibold">Available plans</div><div className="card-body row g-2">{d.plans.map((p: any) => <div className="col-md-3" key={p.code}><div className="border rounded p-2 h-100"><b>{p.name}</b><div>{p.isFree ? 'Free forever' : `₹${p.price} / ${p.billingType}`}</div><div className="small text-secondary">{p.maxUsers} users · {p.maxWarehouses} warehouses · {p.maxProducts} products</div></div></div>)}<div className="small text-secondary">Contact your platform administrator to purchase or renew a plan.</div></div></div></div>
      </div>
    </>
  )
}

export function ProfilePage() {
  const { user, preferences, savePreferences, reload } = useAuth()
  const [pw, setPw] = useState({ currentPassword: '', newPassword: '', confirm: '' })
  const [profile, setProfile] = useState({ fullName: user?.fullName ?? '', mobile: '', profileImageUrl: user?.profileImageUrl ?? null })
  const [tab, setTab] = useState('preferences')
  const [sessions, setSessions] = useState<any[]>([])
  useEffect(() => { if (tab === 'sessions') api.get<any[]>('/auth/sessions').then(setSessions) }, [tab])
  if (!preferences) return <Skeleton />
  const notif = (() => { try { return JSON.parse(preferences.notificationPrefsJson) } catch { return { inApp: true, email: true, sms: false } } })()
  return (
    <>
      <PageHeader title="Profile & personalisation" subtitle={`${user?.fullName} · ${user?.email}`} />
      <Tabs active={tab} onChange={setTab} tabs={[{ key: 'preferences', label: 'Preferences' }, { key: 'profile', label: 'Profile' }, { key: 'password', label: 'Password' }, { key: 'sessions', label: 'Sessions' }]} />
      {tab === 'preferences' && <div className="card"><div className="card-body row g-3">
        <div className="col-md-4"><label className="form-label">Theme</label><select className="form-select" value={preferences.theme} onChange={(e) => savePreferences({ theme: e.target.value as any })}><option value="light">Light</option><option value="dark">Dark</option></select></div>
        <div className="col-md-4"><label className="form-label">Theme colour</label><div className="d-flex gap-2"><input type="color" className="form-control form-control-color" value={preferences.themeColor ?? '#2563eb'} onChange={(e) => savePreferences({ themeColor: e.target.value })} /><button className="btn btn-light btn-sm" onClick={() => savePreferences({ themeColor: null })}>Use organisation colour</button></div></div>
        <div className="col-md-4"><label className="form-label">Table density</label><select className="form-select" value={preferences.tableDensity} onChange={(e) => savePreferences({ tableDensity: e.target.value })}><option value="compact">Compact</option><option value="normal">Normal</option><option value="comfortable">Comfortable</option></select></div>
        <div className="col-md-4"><label className="form-label">Sidebar</label><select className="form-select" value={preferences.sidebarCollapsed ? '1' : '0'} onChange={(e) => savePreferences({ sidebarCollapsed: e.target.value === '1' })}><option value="0">Expanded</option><option value="1">Collapsed</option></select></div>
        <div className="col-md-4"><label className="form-label">Language</label><select className="form-select" value={preferences.language} onChange={(e) => savePreferences({ language: e.target.value })}><option value="en">English</option><option value="hi">हिन्दी (labels in English)</option></select></div>
        <div className="col-md-4"><label className="form-label">Date format</label><select className="form-select" value={preferences.dateFormat ?? ''} onChange={(e) => savePreferences({ dateFormat: e.target.value || null })}><option value="">Organisation default</option>{['dd-MM-yyyy', 'dd/MM/yyyy', 'MM/dd/yyyy', 'yyyy-MM-dd', 'dd MMM yyyy'].map((f) => <option key={f}>{f}</option>)}</select></div>
        <div className="col-12"><label className="form-label">Notifications</label><div className="d-flex gap-3">{['inApp', 'email', 'sms'].map((k) => <div className="form-check" key={k}><input id={`n-${k}`} type="checkbox" className="form-check-input" checked={!!notif[k]} onChange={(e) => savePreferences({ notificationPrefsJson: JSON.stringify({ ...notif, [k]: e.target.checked }) })} /><label htmlFor={`n-${k}`} className="form-check-label">{humanize(k)}</label></div>)}</div></div>
      </div></div>}
      {tab === 'profile' && <div className="card"><div className="card-body row g-3">
        <div className="col-md-6"><label className="form-label">Full name</label><input className="form-control" value={profile.fullName} onChange={(e) => setProfile({ ...profile, fullName: e.target.value })} /></div>
        <div className="col-md-6"><label className="form-label">Mobile</label><input className="form-control" value={profile.mobile} onChange={(e) => setProfile({ ...profile, mobile: e.target.value })} /></div>
        <div className="col-md-6"><label className="form-label">Photo</label><ImageUpload value={profile.profileImageUrl} onChange={(v) => setProfile({ ...profile, profileImageUrl: v })} entityType="ProfileImage" /></div>
        <div className="col-12 d-flex gap-2"><button className="btn btn-primary" onClick={async () => { try { await api.put('/me/profile', profile); toast.success('Profile saved'); reload() } catch (e) { applyServerErrors(e) } }}>Save profile</button>
          {!user?.emailConfirmed && <button className="btn btn-outline-secondary" onClick={async () => { try { await api.post('/auth/send-verification'); toast.success('Verification email sent') } catch (e) { applyServerErrors(e) } }}>Verify email</button>}</div>
      </div></div>}
      {tab === 'password' && <div className="card" style={{ maxWidth: 480 }}><div className="card-body d-grid gap-3">
        {(['currentPassword', 'newPassword', 'confirm'] as const).map((k) => <div key={k}><label className="form-label">{humanize(k)}</label><input type="password" className="form-control" value={pw[k]} onChange={(e) => setPw({ ...pw, [k]: e.target.value })} /></div>)}
        <button className="btn btn-primary" onClick={async () => { if (pw.newPassword !== pw.confirm) { toast.error('Passwords do not match'); return } try { await api.post('/auth/change-password', pw); toast.success('Password changed'); setPw({ currentPassword: '', newPassword: '', confirm: '' }); reload() } catch (e) { applyServerErrors(e) } }}>Change password</button>
      </div></div>}
      {tab === 'sessions' && <div className="card"><ul className="list-group list-group-flush">{sessions.map((s) => <li key={s.sessionId} className="list-group-item d-flex justify-content-between align-items-center small"><span>{s.userAgent?.slice(0, 80)}<br /><span className="text-secondary">{s.createdByIp} · last active {fmtDateTime(s.lastUsedAt)}</span></span><button className="btn btn-sm btn-outline-danger" onClick={async () => { await api.del(`/auth/sessions/${s.sessionId}`); setSessions(sessions.filter((x) => x.sessionId !== s.sessionId)) }}>Sign out</button></li>)}</ul></div>}
    </>
  )
}

// ---------------- Tasks ----------------
export function TasksPage() {
  const { can, user } = useAuth()
  const [form, setForm] = useState<any>(null)
  const [view, setView] = useState<any>(null)
  const [users, setUsers] = useState<any[]>([])
  const [filter, setFilter] = useState<'all' | 'mine' | 'overdue'>('all')
  const [comment, setComment] = useState('')
  const [key, setKey] = useState(0)
  useEffect(() => { api.get<any[]>('/tasks/users').then(setUsers) }, [])
  useEffect(() => { const id = new URLSearchParams(location.search).get('open'); if (id) api.get(`/tasks/${id}`).then(setView) }, [])
  const open = async (id: string) => setView(await api.get(`/tasks/${id}`))
  const save = async () => { try { if (form.id) await api.put(`/tasks/${form.id}`, { ...form, dueDate: form.dueDate ? new Date(form.dueDate).toISOString() : null }); else await api.post('/tasks', { ...form, dueDate: form.dueDate ? new Date(form.dueDate).toISOString() : null }); toast.success('Task saved'); setForm(null); setKey((k) => k + 1) } catch (e) { applyServerErrors(e) } }
  return (
    <>
      <PageHeader title="Tasks" subtitle="Assign work to team members with priorities, checklists, comments and attachments" actions={can('tasks', 'Add') && <button className="btn btn-primary" onClick={() => setForm({ title: '', priority: 'Medium', status: 'Open', assigneeIds: [], checklist: [] })}><Plus size={16} /> New task</button>} />
      <DataTable endpoint="/tasks" params={{ mine: filter === 'mine' || undefined, overdue: filter === 'overdue' || undefined }} refreshKey={key} onRowClick={(r) => open(r.id)}
        filters={<div className="btn-group btn-group-sm">{(['all', 'mine', 'overdue'] as const).map((f) => <button key={f} className={`btn ${filter === f ? 'btn-primary' : 'btn-outline-primary'}`} onClick={() => setFilter(f)}>{humanize(f)}</button>)}</div>}
        columns={[{ key: 'title', label: 'Task', render: (r) => <><div className="fw-semibold">{r.title}</div>{r.checklist?.length > 0 && <div className="small text-secondary">{r.checklist.filter((c: any) => c.done).length}/{r.checklist.length} checklist</div>}</> },
          { key: 'assignees', label: 'Assignees', render: (r) => r.assignees.map((a: any) => a.fullName).join(', ') }, { key: 'priority', label: 'Priority', render: (r) => <StatusBadge status={r.priority} /> },
          { key: 'dueDate', label: 'Due', render: (r) => <span className={r.isOverdue ? 'text-danger fw-semibold' : ''}>{fmtDate(r.dueDate)}{r.isOverdue && ' (overdue)'}</span> }, { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> }]} />
      <Modal show={!!form} title={form?.id ? 'Edit task' : 'New task'} size="lg" onClose={() => setForm(null)} footer={<><button className="btn btn-light" onClick={() => setForm(null)}>Cancel</button><button className="btn btn-primary" onClick={save}>Save</button></>}>
        {form && <div className="row g-3">
          <div className="col-12"><label className="form-label">Title *</label><input className="form-control" value={form.title} onChange={(e) => setForm({ ...form, title: e.target.value })} /></div>
          <div className="col-12"><label className="form-label">Description</label><textarea className="form-control" rows={3} value={form.description ?? ''} onChange={(e) => setForm({ ...form, description: e.target.value })} /></div>
          <div className="col-md-12"><label className="form-label">Assign to *</label><SimpleSelect isMulti value={form.assigneeIds} options={users.map((u) => ({ value: u.id, label: u.fullName }))} onChange={(v) => setForm({ ...form, assigneeIds: v })} /></div>
          <div className="col-md-4"><label className="form-label">Priority</label><select className="form-select" value={form.priority} onChange={(e) => setForm({ ...form, priority: e.target.value })}>{['Low', 'Medium', 'High', 'Critical'].map((p) => <option key={p}>{p}</option>)}</select></div>
          <div className="col-md-4"><label className="form-label">Status</label><select className="form-select" value={form.status} onChange={(e) => setForm({ ...form, status: e.target.value })}>{['Open', 'InProgress', 'OnHold', 'Completed', 'Cancelled'].map((p) => <option key={p} value={p}>{humanize(p)}</option>)}</select></div>
          <div className="col-md-4"><label className="form-label">Due date</label><input type="date" className="form-control" value={(form.dueDate ?? '').slice(0, 10)} onChange={(e) => setForm({ ...form, dueDate: e.target.value })} /></div>
          <div className="col-md-6"><label className="form-label">Department</label><EntitySelect resource="departments" value={form.departmentId} onChange={(v) => setForm({ ...form, departmentId: v })} /></div>
          <div className="col-12"><label className="form-label">Checklist</label>
            {form.checklist.map((c: any, i: number) => <div key={i} className="input-group input-group-sm mb-1"><div className="input-group-text"><input type="checkbox" className="form-check-input mt-0" checked={c.done} onChange={(e) => setForm({ ...form, checklist: form.checklist.map((x: any, j: number) => j === i ? { ...x, done: e.target.checked } : x) })} /></div><input className="form-control" value={c.text} onChange={(e) => setForm({ ...form, checklist: form.checklist.map((x: any, j: number) => j === i ? { ...x, text: e.target.value } : x) })} /><button className="btn btn-outline-danger" onClick={() => setForm({ ...form, checklist: form.checklist.filter((_: any, j: number) => j !== i) })}>×</button></div>)}
            <button className="btn btn-sm btn-light" onClick={() => setForm({ ...form, checklist: [...form.checklist, { text: '', done: false }] })}>+ Item</button></div>
        </div>}
      </Modal>
      <Modal show={!!view} title={view?.title} size="lg" onClose={() => { setView(null); setKey((k) => k + 1) }}>
        {view && <>
          <div className="d-flex flex-wrap gap-2 mb-2"><StatusBadge status={view.status} /><StatusBadge status={view.priority} /><span className="small">Due {fmtDate(view.dueDate)} · {view.assignees.map((a: any) => a.fullName).join(', ')}</span>
            <div className="ms-auto d-flex gap-1">
              {can('tasks', 'Edit') && ['Open', 'InProgress', 'Completed'].map((s) => <button key={s} className="btn btn-sm btn-outline-primary" disabled={view.status === s} onClick={async () => { await api.post(`/tasks/${view.id}/status`, { status: s }); open(view.id) }}>{humanize(s)}</button>)}
              {can('tasks', 'Edit') && <button className="btn btn-sm btn-outline-secondary" onClick={() => { setForm({ ...view, assigneeIds: view.assignees.map((a: any) => a.userId) }); setView(null) }}>Edit</button>}
            </div></div>
          {view.description && <p className="small" style={{ whiteSpace: 'pre-wrap' }}>{view.description}</p>}
          {view.checklist?.length > 0 && <ul className="small">{view.checklist.map((c: any, i: number) => <li key={i} className={c.done ? 'text-decoration-line-through text-secondary' : ''}>{c.text}</li>)}</ul>}
          <h6>Attachments</h6>
          <div className="small mb-2">{view.attachments.map((a: any) => <button key={a.id} className="btn btn-link btn-sm p-0 me-2" onClick={() => api.download(`/files/${a.id}`)}>{a.fileName}</button>)}
            <label className="btn btn-sm btn-light mb-0">Attach file<input type="file" hidden onChange={async (e) => { const f = e.target.files?.[0]; if (!f) return; const fd = new FormData(); fd.append('file', f); fd.append('entityType', 'Task'); fd.append('entityId', view.id); try { await api.upload('/files', fd); open(view.id) } catch (er) { applyServerErrors(er) } }} /></label></div>
          <h6>Comments</h6>
          <div className="d-grid gap-2 mb-2">{view.comments.map((c: any) => <div key={c.id} className={`p-2 rounded small ${c.userName === user?.username ? 'bg-primary-subtle' : 'bg-body-secondary'}`}><b>{c.userName}</b> <span className="text-secondary">{fmtDateTime(c.createdAt)}</span><div>{c.comment}</div></div>)}</div>
          <div className="input-group"><input className="form-control" placeholder="Write a comment…" value={comment} onChange={(e) => setComment(e.target.value)} /><button className="btn btn-primary" disabled={!comment.trim()} onClick={async () => { await api.post(`/tasks/${view.id}/comments`, { comment }); setComment(''); open(view.id) }}>Post</button></div>
          <h6 className="mt-3">History</h6><ul className="small text-secondary">{view.history.map((h: any, i: number) => <li key={i}>{fmtDateTime(h.createdAt)} – {h.action} by {h.userName}</li>)}</ul>
        </>}
      </Modal>
    </>
  )
}

// ---------------- Approvals ----------------
export function ApprovalsPage() {
  const [pending, setPending] = useState<any[] | null>(null)
  const confirm = useConfirm()
  const load = () => api.get<any[]>('/approvals/pending').then(setPending)
  useEffect(() => { load() }, [])
  const act = async (r: any, approve: boolean) => {
    const c = await confirm({ title: approve ? 'Approve' : 'Reject', message: `${approve ? 'Approve' : 'Reject'} ${r.documentNumber}?`, input: { label: approve ? 'Comment (optional)' : 'Reason', required: !approve }, variant: approve ? 'success' : 'danger' })
    if (!c.ok) return
    try { await api.post(`/approvals/${r.id}/${approve ? 'approve' : 'reject'}`, { comment: c.value }); toast.success(approve ? 'Approved' : 'Rejected'); load() } catch (e) { applyServerErrors(e) }
  }
  const link = (r: any) => r.documentType.startsWith('asset-') ? `/app/${r.documentType === 'asset-assignments' ? 'asset-assignments' : 'asset-disposals'}` : `/app/documents/${r.documentType}/${r.documentId}`
  return (
    <>
      <PageHeader title="My approvals" subtitle="Requests waiting for your approval at the current level" />
      {!pending ? <Skeleton /> : <div className="card"><div className="table-responsive"><table className="table mb-0 table-cards"><thead><tr><th>Document</th><th>Type</th><th>Level</th><th>Requested by</th><th>Requested</th><th className="text-end">Actions</th></tr></thead>
        <tbody>{pending.length === 0 && <tr><td colSpan={6} className="text-center text-secondary py-4">Nothing waiting for you.</td></tr>}
          {pending.map((r) => <tr key={r.id}><td data-label="Document"><a href={link(r)}>{r.documentNumber}</a></td><td data-label="Type">{humanize(r.documentType)}</td><td data-label="Level">{r.currentLevel} / {r.totalLevels}</td><td data-label="By">{r.requestedBy}</td><td data-label="When">{fmtDateTime(r.createdAt)}</td>
            <td className="text-end actions-cell"><button className="btn btn-sm btn-success me-1" onClick={() => act(r, true)}>Approve</button><button className="btn btn-sm btn-outline-danger" onClick={() => act(r, false)}>Reject</button></td></tr>)}</tbody></table></div></div>}
    </>
  )
}

export function ApprovalWorkflowsPage() {
  const [list, setList] = useState<any[] | null>(null)
  const [types, setTypes] = useState<string[]>([])
  const [roles, setRoles] = useState<any[]>([])
  const [edit, setEdit] = useState<any>(null)
  const confirm = useConfirm()
  const load = () => api.get<any[]>('/approvals/workflows').then(setList)
  useEffect(() => { load(); api.get<string[]>('/approvals/document-types').then(setTypes); api.get<any[]>('/roles').then(setRoles) }, [])
  return (
    <>
      <PageHeader title="Approval workflows" subtitle="Multi-level approvals per document type (optionally above an amount). Without a workflow, documents are auto-approved." actions={<button className="btn btn-primary" onClick={() => setEdit({ documentType: types[0], name: '', isActive: true, minimumAmount: 0, steps: [{ level: 1, name: 'Level 1', roleId: null }] })}><Plus size={16} /> New workflow</button>} />
      {!list ? <Skeleton /> : <div className="row g-3">{list.length === 0 && <div className="text-secondary">No workflows configured.</div>}{list.map((w) => <div className="col-md-6 col-xl-4" key={w.id}><div className="card h-100"><div className="card-body">
        <div className="d-flex justify-content-between"><b>{w.name}</b><StatusBadge status={w.isActive ? 'Active' : 'Inactive'} /></div>
        <div className="small text-secondary">{humanize(w.documentType)}{w.minimumAmount > 0 && ` · above ₹${w.minimumAmount}`}</div>
        <ol className="small mt-2 mb-2">{w.steps.map((s: any) => <li key={s.id}>{s.name}: {roles.find((r) => r.id === s.roleId)?.name ?? 'specific user'}</li>)}</ol>
        <button className="btn btn-sm btn-outline-primary me-1" onClick={() => setEdit({ ...w })}>Edit</button>
        <button className="btn btn-sm btn-outline-danger" onClick={async () => { if ((await confirm({ message: 'Delete workflow?', variant: 'danger' })).ok) { try { await api.del(`/approvals/workflows/${w.id}`); load() } catch (e) { applyServerErrors(e) } } }}>Delete</button>
      </div></div></div>)}</div>}
      <Modal show={!!edit} title="Approval workflow" onClose={() => setEdit(null)} size="lg" footer={<><button className="btn btn-light" onClick={() => setEdit(null)}>Cancel</button><button className="btn btn-primary" onClick={async () => { try { if (edit.id) await api.put(`/approvals/workflows/${edit.id}`, edit); else await api.post('/approvals/workflows', edit); toast.success('Workflow saved'); setEdit(null); load() } catch (e) { applyServerErrors(e) } }}>Save</button></>}>
        {edit && <div className="row g-3">
          <div className="col-md-6"><label className="form-label">Name</label><input className="form-control" value={edit.name} onChange={(e) => setEdit({ ...edit, name: e.target.value })} /></div>
          <div className="col-md-6"><label className="form-label">Document type</label><select className="form-select" value={edit.documentType} onChange={(e) => setEdit({ ...edit, documentType: e.target.value })}>{types.map((t) => <option key={t} value={t}>{humanize(t)}</option>)}</select></div>
          <div className="col-md-6"><label className="form-label">Apply above amount</label><input type="number" className="form-control" value={edit.minimumAmount} onChange={(e) => setEdit({ ...edit, minimumAmount: Number(e.target.value) })} /></div>
          <div className="col-md-6"><div className="form-check form-switch mt-4"><input id="wact" type="checkbox" className="form-check-input" checked={edit.isActive} onChange={(e) => setEdit({ ...edit, isActive: e.target.checked })} /><label htmlFor="wact" className="form-check-label">Active</label></div></div>
          <div className="col-12"><h6>Levels</h6>{edit.steps.map((s: any, i: number) => <div key={i} className="d-flex gap-2 mb-2"><span className="pt-2 small">L{i + 1}</span><input className="form-control" style={{ maxWidth: 200 }} value={s.name} onChange={(e) => setEdit({ ...edit, steps: edit.steps.map((x: any, j: number) => j === i ? { ...x, name: e.target.value } : x) })} />
            <select className="form-select" value={s.roleId ?? ''} onChange={(e) => setEdit({ ...edit, steps: edit.steps.map((x: any, j: number) => j === i ? { ...x, roleId: e.target.value || null } : x) })}><option value="">Approver role…</option>{roles.map((r) => <option key={r.id} value={r.id}>{r.name}</option>)}</select>
            <button className="btn btn-outline-danger" onClick={() => setEdit({ ...edit, steps: edit.steps.filter((_: any, j: number) => j !== i) })}>×</button></div>)}
            <button className="btn btn-sm btn-light" onClick={() => setEdit({ ...edit, steps: [...edit.steps, { level: edit.steps.length + 1, name: `Level ${edit.steps.length + 1}`, roleId: null }] })}>+ Level</button></div>
        </div>}
      </Modal>
    </>
  )
}
