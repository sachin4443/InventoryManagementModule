import { useEffect, useMemo, useState } from 'react'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { toast } from '../../utils/notify'
import { api } from '../../api/client'
import { DataTable } from '../../components/DataTable'
import { DynamicForm, ImageUpload, applyServerErrors, type FieldDef } from '../../components/forms'
import { ErrorState, KeyValue, PageHeader, Skeleton, StatusBadge, Tabs, useConfirm } from '../../components/ui'
import { ACTIONS, flagValue, fmtDate, fmtDateTime, hasFlag, toMask } from '../../utils/format'

export function OrganisationsPage() {
  const navigate = useNavigate()
  const [status, setStatus] = useState('')
  return (
    <>
      <PageHeader title="Organisations" subtitle="All tenant organisations on the platform" actions={<Link to="/root/organisations/new" className="btn btn-primary">+ New organisation</Link>} />
      <DataTable endpoint="/root/organisations" params={{ status: status || undefined }} onRowClick={(r) => navigate(`/root/organisations/${r.id}`)} defaultSort="CreatedAt"
        filters={<select className="form-select form-select-sm w-auto" value={status} onChange={(e) => setStatus(e.target.value)} aria-label="Status"><option value="">All statuses</option><option>Active</option><option>Inactive</option><option>Suspended</option></select>}
        columns={[
          { key: 'name', label: 'Organisation', sortable: true, render: (r) => <><div className="fw-semibold">{r.name}</div><div className="small text-secondary">{r.code}</div></> },
          { key: 'businessType', label: 'Business type' },
          { key: 'inventoryLevel', label: 'Inventory level', hideOnMobile: true },
          { key: 'plan', label: 'Plan', render: (r) => <>{r.plan} <StatusBadge status={r.subscriptionStatus} /></> },
          { key: 'subscriptionEnd', label: 'Valid till', render: (r) => r.subscriptionEnd ? fmtDate(r.subscriptionEnd) : 'Never expires' },
          { key: 'users', label: 'Users' },
          { key: 'status', label: 'Status', render: (r) => <StatusBadge status={r.status} /> },
          { key: 'createdAt', label: 'Created', sortable: true, render: (r) => fmtDate(r.createdAt), hideOnMobile: true },
        ]} />
    </>
  )
}

const BASIC_FIELDS: FieldDef[] = [
  { name: 'name', label: 'Organisation name', required: true, section: 'Organisation information' },
  { name: 'code', label: 'Organisation code', required: true, pattern: /^[A-Za-z0-9_-]{2,20}$/, patternMessage: '2-20 letters, digits, - or _', help: 'Unique short code (used on login branding).' },
  { name: 'gstin', label: 'GSTIN', pattern: /^[0-9]{2}[A-Za-z0-9]{13}$/, patternMessage: '15 characters, e.g. 27ABCDE1234F1Z5' },
  { name: 'pan', label: 'PAN', pattern: /^[A-Za-z]{5}[0-9]{4}[A-Za-z]$/, patternMessage: 'Format ABCDE1234F' },
  { name: 'cin', label: 'CIN (optional)' },
  { name: 'email', label: 'Organisation email', type: 'email' },
  { name: 'mobile', label: 'Mobile number' },
  { name: 'contactPerson', label: 'Contact person' },
  { name: 'website', label: 'Website', type: 'url', placeholder: 'https://' },
  { name: 'address', label: 'Address', type: 'textarea', col: 12 },
  { name: 'country', label: 'Country' }, { name: 'state', label: 'State' }, { name: 'city', label: 'City' }, { name: 'pinCode', label: 'PIN code' },
  { name: 'currency', label: 'Currency', type: 'select', required: true, options: ['INR', 'USD', 'EUR', 'GBP', 'AED', 'SGD'].map((c) => ({ value: c, label: c })) },
  { name: 'timeZone', label: 'Time zone', type: 'select', required: true, options: ['Asia/Kolkata', 'Asia/Dubai', 'Asia/Singapore', 'Europe/London', 'America/New_York', 'UTC'].map((c) => ({ value: c, label: c })) },
  { name: 'financialYearStartMonth', label: 'Financial year starts (month)', type: 'select', required: true, options: ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'].map((m, i) => ({ value: i + 1, label: m })) },
  { name: 'primaryColor', label: 'Primary colour', type: 'color', section: 'Branding' },
  { name: 'secondaryColor', label: 'Secondary colour', type: 'color' },
  { name: 'defaultTheme', label: 'Default theme', type: 'select', required: true, options: [{ value: 'light', label: 'Light' }, { value: 'dark', label: 'Dark' }] },
]

/** Module checklist grouped by area, used for templates and organisation configuration. */
export function ModulePicker({ modules, selected, onChange, actions, onActionsChange, labels, onLabelChange }: {
  modules: any[]; selected: string[]; onChange: (codes: string[]) => void
  actions?: Record<string, number>; onActionsChange?: (code: string, mask: number) => void
  labels?: Record<string, string>; onLabelChange?: (code: string, label: string) => void
}) {
  const groups = useMemo(() => {
    const g = new Map<string, any[]>()
    for (const m of modules) g.set(m.group, [...(g.get(m.group) ?? []), m])
    return [...g.entries()]
  }, [modules])
  const toggle = (code: string) => onChange(selected.includes(code) ? selected.filter((c) => c !== code) : [...selected, code])
  return (
    <div className="row g-3">
      {groups.map(([group, items]) => (
        <div className="col-12 col-lg-6" key={group}>
          <div className="border rounded p-2 h-100">
            <div className="d-flex justify-content-between align-items-center mb-1">
              <strong className="small text-uppercase text-secondary">{group}</strong>
              <div className="small">
                <button type="button" className="btn btn-link btn-sm p-0 me-2" onClick={() => onChange([...new Set([...selected, ...items.map((i) => i.code)])])}>All</button>
                <button type="button" className="btn btn-link btn-sm p-0" onClick={() => onChange(selected.filter((c) => !items.some((i) => i.code === c) || items.find((i) => i.code === c)?.isCore))}>None</button>
              </div>
            </div>
            {items.map((m) => (
              <div key={m.code} className="py-1 border-top">
                <div className="form-check">
                  <input className="form-check-input" type="checkbox" id={`mod-${m.code}`} checked={selected.includes(m.code) || m.isCore} disabled={m.isCore} onChange={() => toggle(m.code)} />
                  <label className="form-check-label small" htmlFor={`mod-${m.code}`}>{m.name}{m.isCore && <span className="badge text-bg-light ms-1">core</span>}</label>
                </div>
                {selected.includes(m.code) && onLabelChange && (
                  <input className="form-control form-control-sm mt-1" placeholder="Custom menu label (optional)" value={labels?.[m.code] ?? ''} onChange={(e) => onLabelChange(m.code, e.target.value)} />
                )}
                {selected.includes(m.code) && onActionsChange && (
                  <div className="d-flex flex-wrap gap-2 mt-1 ms-4">
                    {ACTIONS.filter((a) => hasFlag(toMask(m.supportedActions), a)).map((a) => (
                      <label key={a} className="small form-check-label">
                        <input type="checkbox" className="form-check-input me-1" checked={hasFlag(actions?.[m.code] ?? toMask(m.supportedActions), a)}
                          onChange={(e) => { const cur = actions?.[m.code] ?? toMask(m.supportedActions); onActionsChange(m.code, e.target.checked ? cur | flagValue(a) : cur & ~flagValue(a)) }} />{a}
                      </label>
                    ))}
                  </div>
                )}
              </div>
            ))}
          </div>
        </div>
      ))}
    </div>
  )
}

export function OrganisationCreatePage() {
  const navigate = useNavigate()
  const [ref, setRef] = useState<{ types: any[]; levels: any[]; plans: any[]; modules: any[] } | null>(null)
  const [businessTypeId, setBusinessTypeId] = useState('')
  const [levelId, setLevelId] = useState('')
  const [planId, setPlanId] = useState('')
  const [modules, setModules] = useState<string[]>([])
  const [template, setTemplate] = useState<any>(null)
  const [admin, setAdmin] = useState({ fullName: '', email: '', mobile: '', username: '', password: '', confirmPassword: '' })
  const [defaults, setDefaults] = useState({ createDefaultBranch: true, createDefaultWarehouse: true, sendWelcomeEmail: true })
  const [subscriptionEnd, setSubscriptionEnd] = useState('')

  useEffect(() => {
    Promise.all([api.get<any[]>('/root/business-types'), api.get<any[]>('/root/inventory-levels'), api.get<any[]>('/root/plans'), api.get<any[]>('/root/modules')])
      .then(([types, levels, plans, mods]) => {
        setRef({ types: types.filter((t) => t.isActive), levels, plans: plans.filter((p) => p.isActive), modules: mods })
        setBusinessTypeId(types[0]?.id ?? ''); setLevelId(levels[0]?.id ?? ''); setPlanId(plans.find((p) => p.isFree)?.id ?? plans[0]?.id ?? '')
      }).catch((e) => toast.error(e.message))
  }, [])

  useEffect(() => {
    if (!businessTypeId || !levelId) return
    api.get<any>('/root/templates/resolve', { businessTypeId, inventoryLevelId: levelId }).then((t) => { setTemplate(t); setModules(t?.items?.map((i: any) => i.moduleCode) ?? []) }).catch(() => {})
  }, [businessTypeId, levelId])

  if (!ref) return <Skeleton rows={10} />
  const plan = ref.plans.find((p) => p.id === planId)

  const submit = async (values: any) => {
    if (admin.password !== admin.confirmPassword) { toast.error('Administrator passwords do not match'); return }
    const res = await api.post<any>('/root/organisations', {
      ...values, businessTypeId, inventoryLevelId: levelId, planId, moduleCodes: modules, moduleTemplateId: template?.id, admin, ...defaults,
      subscriptionEnd: subscriptionEnd ? new Date(subscriptionEnd).toISOString() : null,
    })
    toast.success(`Organisation ${res.name} created and provisioned`)
    navigate(`/root/organisations/${res.id}`)
  }

  return (
    <>
      <PageHeader title="Create organisation" breadcrumbs={[{ label: 'Organisations', to: '/root/organisations' }, { label: 'New' }]}
        subtitle="Creates the organisation, administrator, subscription, default roles & permissions, modules, menus, branch, warehouse, units and categories in one transaction." />
      <div className="card"><div className="card-body">
        <DynamicForm fields={BASIC_FIELDS} initial={{ currency: 'INR', timeZone: 'Asia/Kolkata', financialYearStartMonth: 4, country: 'India', primaryColor: '#2563eb', secondaryColor: '#64748b', defaultTheme: 'light' }}
          submitLabel="Create organisation" onCancel={() => navigate('/root/organisations')} onSubmit={submit}
          extra={<>
            <h6 className="text-secondary text-uppercase small fw-bold mt-4 mb-2">A. Business type & B. Inventory level</h6>
            <div className="row g-3">
              <div className="col-md-6">
                <label className="form-label">Business type <span className="text-danger">*</span></label>
                <div className="d-grid gap-1">
                  {ref.types.map((t) => (
                    <label key={t.id} className={`border rounded p-2 d-flex gap-2 cursor-pointer ${businessTypeId === t.id ? 'border-primary bg-primary-subtle' : ''}`}>
                      <input type="radio" className="form-check-input" name="bt" checked={businessTypeId === t.id} onChange={() => setBusinessTypeId(t.id)} />
                      <span><span className="fw-semibold">{t.name}</span><br /><span className="small text-secondary">{t.description}</span></span>
                    </label>))}
                </div>
              </div>
              <div className="col-md-6">
                <label className="form-label">Inventory management level <span className="text-danger">*</span></label>
                <div className="d-grid gap-1">
                  {ref.levels.map((l) => (
                    <label key={l.id} className={`border rounded p-2 d-flex gap-2 cursor-pointer ${levelId === l.id ? 'border-primary bg-primary-subtle' : ''}`}>
                      <input type="radio" className="form-check-input" name="lv" checked={levelId === l.id} onChange={() => setLevelId(l.id)} />
                      <span><span className="fw-semibold">{l.name}</span><br /><span className="small text-secondary">{l.description}</span></span>
                    </label>))}
                </div>
                <label className="form-label mt-3">E. Subscription plan <span className="text-danger">*</span></label>
                <select className="form-select" value={planId} onChange={(e) => setPlanId(e.target.value)} aria-label="Plan">
                  {ref.plans.map((p) => <option key={p.id} value={p.id}>{p.name} {p.isFree ? '(free, never expires)' : `– ₹${p.price} / ${p.billingType}`}</option>)}
                </select>
                {plan && !plan.isFree && !plan.isLifetime && <><label className="form-label mt-2">Subscription end (optional override)</label><input type="date" className="form-control" value={subscriptionEnd} onChange={(e) => setSubscriptionEnd(e.target.value)} /></>}
                <div className="form-text">{plan && `Users ${plan.maxUsers} · Branches ${plan.maxBranches} · Warehouses ${plan.maxWarehouses} · Products ${plan.maxProducts}`}</div>
              </div>
            </div>
            <h6 className="text-secondary text-uppercase small fw-bold mt-4 mb-2">Modules ({modules.length}) – from template “{template?.name ?? 'default'}”</h6>
            <ModulePicker modules={ref.modules} selected={modules} onChange={setModules} />
            <h6 className="text-secondary text-uppercase small fw-bold mt-4 mb-2">D. Initial organisation administrator</h6>
            <div className="row g-3">
              {([['fullName', 'Full name'], ['email', 'Email'], ['mobile', 'Mobile'], ['username', 'Username'], ['password', 'Password'], ['confirmPassword', 'Confirm password']] as const).map(([k, l]) => (
                <div className="col-md-4" key={k}>
                  <label className="form-label" htmlFor={`adm-${k}`}>{l}{k !== 'mobile' && <span className="text-danger"> *</span>}</label>
                  <input id={`adm-${k}`} className="form-control" type={k.toLowerCase().includes('password') ? 'password' : k === 'email' ? 'email' : 'text'} value={admin[k]} onChange={(e) => setAdmin({ ...admin, [k]: e.target.value })} />
                </div>))}
              <div className="col-12 form-text">Password: min 8 chars with upper, lower, digit and special character. A welcome email with a secure set-password link is sent when platform SMTP is configured.</div>
            </div>
            <h6 className="text-secondary text-uppercase small fw-bold mt-4 mb-2">F. Automatic configuration</h6>
            {([['createDefaultBranch', 'Create default branch (Head Office)'], ['createDefaultWarehouse', 'Create default warehouse (Main Warehouse)'], ['sendWelcomeEmail', 'Send welcome email']] as const).map(([k, l]) => (
              <div className="form-check form-switch" key={k}><input id={k} className="form-check-input" type="checkbox" checked={defaults[k]} onChange={(e) => setDefaults({ ...defaults, [k]: e.target.checked })} /><label className="form-check-label" htmlFor={k}>{l}</label></div>
            ))}
          </>} />
      </div></div>
    </>
  )
}

export function OrganisationDetailPage() {
  const { id } = useParams()
  const [d, setD] = useState<any>(null)
  const [err, setErr] = useState<string | null>(null)
  const [tab, setTab] = useState('overview')
  const [ref, setRef] = useState<any>({ modules: [], plans: [], types: [], levels: [] })
  const confirm = useConfirm()
  const load = () => api.get(`/root/organisations/${id}`).then(setD).catch((e) => setErr(e.message))
  useEffect(() => {
    load()
    Promise.all([api.get('/root/modules'), api.get('/root/plans'), api.get('/root/business-types'), api.get('/root/inventory-levels')])
      .then(([modules, plans, types, levels]) => setRef({ modules, plans, types, levels }))
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id])
  if (err) return <ErrorState message={err} onRetry={load} />
  if (!d) return <Skeleton rows={10} />
  const o = d.organisation

  const setStatus = async (status: string) => {
    const r = await confirm({ message: `Change status of ${o.name} to ${status}?`, input: status === 'Suspended' ? { label: 'Reason', required: true } : undefined, variant: status === 'Active' ? 'success' : 'danger' })
    if (!r.ok) return
    try { await api.post(`/root/organisations/${id}/status`, { status, reason: r.value }); toast.success('Status updated'); load() } catch (e) { applyServerErrors(e) }
  }
  const resetAdmin = async () => {
    const r = await confirm({ message: 'Generate a temporary password for the organisation administrator? Existing sessions will be signed out.' })
    if (!r.ok) return
    try { const res = await api.post<any>(`/root/organisations/${id}/reset-admin-password`, {}); await confirm({ title: 'Temporary password', message: <>Share securely: <code className="fs-5">{res.temporaryPassword}</code><br />The administrator must change it at next login.</>, confirmText: 'Done' }) } catch (e) { applyServerErrors(e) }
  }
  const remove = async () => {
    const r = await confirm({ title: 'Delete organisation', message: <>This deactivates all users and hides the organisation. Business data is retained for audit. Type <b>{o.code}</b> to confirm.</>, input: { label: 'Organisation code', required: true }, variant: 'danger', confirmText: 'Delete' })
    if (!r.ok) return
    try { await api.post(`/root/organisations/${id}/delete`, { confirmCode: r.value }); toast.success('Organisation deleted'); history.back() } catch (e) { applyServerErrors(e) }
  }

  return (
    <>
      <PageHeader title={o.name} subtitle={<>{o.code} · {o.businessType} · {o.inventoryLevel} <StatusBadge status={o.status} /></>}
        breadcrumbs={[{ label: 'Organisations', to: '/root/organisations' }, { label: o.name }]}
        actions={<>
          {o.status !== 'Active' && <button className="btn btn-success btn-sm" onClick={() => setStatus('Active')}>Activate</button>}
          {o.status === 'Active' && <button className="btn btn-outline-warning btn-sm" onClick={() => setStatus('Suspended')}>Suspend</button>}
          {o.status === 'Active' && <button className="btn btn-outline-secondary btn-sm" onClick={() => setStatus('Inactive')}>Deactivate</button>}
          <button className="btn btn-outline-primary btn-sm" onClick={resetAdmin}>Reset admin password</button>
          {o.status !== 'Active' && <button className="btn btn-outline-danger btn-sm" onClick={remove}>Delete</button>}
        </>} />
      <Tabs active={tab} onChange={setTab} tabs={[
        { key: 'overview', label: 'Overview' }, { key: 'edit', label: 'Details' }, { key: 'modules', label: 'Modules & features' }, { key: 'subscription', label: 'Subscription' },
        { key: 'branding', label: 'Branding' }, { key: 'users', label: 'Users' }, { key: 'logins', label: 'Login history' }, { key: 'activity', label: 'Activity' }]} />
      {tab === 'overview' && <OverviewTab d={d} />}
      {tab === 'edit' && <div className="card"><div className="card-body"><DynamicForm fields={BASIC_FIELDS.filter((f) => f.name !== 'code' && f.section !== 'Branding' && !['primaryColor', 'secondaryColor', 'defaultTheme'].includes(f.name))} initial={o} onSubmit={async (v) => { await api.put(`/root/organisations/${id}`, v); toast.success('Saved'); load() }} />
        <hr /><ConfigurationChanger org={o} refData={ref} onDone={load} /></div></div>}
      {tab === 'modules' && <ModulesTab id={id!} d={d} modules={ref.modules} onSaved={load} />}
      {tab === 'subscription' && <SubscriptionTab id={id!} d={d} plans={ref.plans} onSaved={load} />}
      {tab === 'branding' && <BrandingTab id={id!} o={o} onSaved={load} />}
      {tab === 'users' && <DataTable endpoint={`/root/organisations/${id}/users`} clientSide columns={[{ key: 'fullName', label: 'Name' }, { key: 'username', label: 'Username' }, { key: 'email', label: 'Email' }, { key: 'isOrganisationOwner', label: 'Owner', render: (r) => r.isOrganisationOwner ? 'Yes' : '' }, { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> }, { key: 'lastLoginAt', label: 'Last login', render: (r) => fmtDateTime(r.lastLoginAt) }]} />}
      {tab === 'logins' && <DataTable endpoint={`/root/organisations/${id}/login-history`} clientSide columns={[{ key: 'createdAt', label: 'Time', render: (r) => fmtDateTime(r.createdAt) }, { key: 'username', label: 'User' }, { key: 'success', label: 'Result', render: (r) => r.success ? <span className="text-success">Success</span> : <span className="text-danger">{r.failureReason}</span> }, { key: 'ipAddress', label: 'IP' }]} />}
      {tab === 'activity' && <DataTable endpoint={`/root/organisations/${id}/activity`} clientSide columns={[{ key: 'createdAt', label: 'Time', render: (r) => fmtDateTime(r.createdAt) }, { key: 'userName', label: 'User' }, { key: 'action', label: 'Action' }, { key: 'entityType', label: 'Entity' }, { key: 'isPrivilegedAccess', label: 'Privileged', render: (r) => r.isPrivilegedAccess ? <span className="badge text-bg-warning">Platform</span> : '' }]} />}
    </>
  )
}

function OverviewTab({ d }: { d: any }) {
  const o = d.organisation, s = d.subscription, u = d.usage
  return (
    <div className="row g-3">
      <div className="col-lg-8"><div className="card"><div className="card-body">
        <KeyValue items={[['Code', o.code], ['GSTIN', o.gstin], ['PAN', o.pan], ['CIN', o.cin], ['Email', o.email], ['Mobile', o.mobile], ['Contact', o.contactPerson], ['Website', o.website],
          ['City', o.city], ['State', o.state], ['Currency', o.currency], ['Time zone', o.timeZone], ['Created', fmtDate(o.createdAt)], ['Admins', d.admins.map((a: any) => a.username).join(', ')]]} />
      </div></div></div>
      <div className="col-lg-4">
        <div className="card mb-3"><div className="card-body">
          <div className="small text-secondary">Subscription</div>
          <div className="fs-5 fw-bold">{s?.planName} <StatusBadge status={s?.status} /></div>
          <div className="small">{s?.message}</div>
          {s?.endDate && <div className="small text-secondary">Ends {fmtDate(s.endDate)}</div>}
        </div></div>
        <div className="card"><div className="card-body">
          <div className="small text-secondary mb-2">Usage</div>
          <KeyValue items={[['Users', `${u.users} / ${s?.maxUsers ?? '–'}`], ['Products', `${u.products} / ${s?.maxProducts ?? '–'}`], ['Warehouses', `${u.warehouses} / ${s?.maxWarehouses ?? '–'}`], ['Branches', `${u.branches} / ${s?.maxBranches ?? '–'}`], ['Storage', `${u.storageMb} MB`], ['Stock txns', u.transactions]]} />
        </div></div>
      </div>
    </div>
  )
}

function ConfigurationChanger({ org, refData, onDone }: { org: any; refData: any; onDone: () => void }) {
  const [bt, setBt] = useState(org.businessTypeId)
  const [lv, setLv] = useState(org.inventoryLevelId)
  const [apply, setApply] = useState(true)
  return (
    <div>
      <h6>Business type & inventory level</h6>
      <div className="row g-2 align-items-end">
        <div className="col-md-4"><label className="form-label">Business type</label><select className="form-select" value={bt} onChange={(e) => setBt(e.target.value)}>{refData.types.map((t: any) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></div>
        <div className="col-md-4"><label className="form-label">Inventory level</label><select className="form-select" value={lv} onChange={(e) => setLv(e.target.value)}>{refData.levels.map((t: any) => <option key={t.id} value={t.id}>{t.name}</option>)}</select></div>
        <div className="col-md-2"><div className="form-check"><input id="applyTpl" type="checkbox" className="form-check-input" checked={apply} onChange={(e) => setApply(e.target.checked)} /><label htmlFor="applyTpl" className="form-check-label small">Apply template modules</label></div></div>
        <div className="col-md-2"><button className="btn btn-outline-primary w-100" onClick={async () => { try { await api.post(`/root/organisations/${org.id}/configuration`, { businessTypeId: bt, inventoryLevelId: lv, applyTemplate: apply }); toast.success('Configuration updated'); onDone() } catch (e) { applyServerErrors(e) } }}>Apply</button></div>
      </div>
    </div>
  )
}

function ModulesTab({ id, d, modules, onSaved }: { id: string; d: any; modules: any[]; onSaved: () => void }) {
  const [selected, setSelected] = useState<string[]>(d.modules.filter((m: any) => m.isEnabled).map((m: any) => m.moduleCode))
  const [actions, setActions] = useState<Record<string, number>>(Object.fromEntries(d.modules.map((m: any) => [m.moduleCode, toMask(m.allowedActions)])))
  const [labels, setLabels] = useState<Record<string, string>>(Object.fromEntries(d.modules.filter((m: any) => m.customLabel).map((m: any) => [m.moduleCode, m.customLabel])))
  const save = async () => {
    const all = modules.map((m, i) => ({ moduleCode: m.code, isEnabled: selected.includes(m.code) || m.isCore, customLabel: labels[m.code] || null, sortOrder: i, allowedActions: actions[m.code] ?? toMask(m.supportedActions) }))
    try { await api.put(`/root/organisations/${id}/modules`, all); toast.success('Modules, menus and feature permissions updated'); onSaved() } catch (e) { applyServerErrors(e) }
  }
  return (
    <div className="card"><div className="card-body">
      <p className="small text-secondary">Enable modules, rename menu items and restrict feature actions available to this organisation. Organisation roles can never exceed these entitlements.</p>
      <ModulePicker modules={modules} selected={selected} onChange={setSelected} actions={actions} onActionsChange={(c, m) => setActions({ ...actions, [c]: m })} labels={labels} onLabelChange={(c, l) => setLabels({ ...labels, [c]: l })} />
      <div className="text-end mt-3"><button className="btn btn-primary" onClick={save}>Save module configuration</button></div>
    </div></div>
  )
}

function SubscriptionTab({ id, d, plans, onSaved }: { id: string; d: any; plans: any[]; onSaved: () => void }) {
  const [planId, setPlanId] = useState(plans[0]?.id ?? '')
  const [end, setEnd] = useState('')
  const [days, setDays] = useState(30)
  const [lic, setLic] = useState<any>(null)
  return (
    <div className="row g-3">
      <div className="col-lg-6"><div className="card h-100"><div className="card-body">
        <h6>Change subscription</h6>
        <select className="form-select mb-2" value={planId} onChange={(e) => setPlanId(e.target.value)} aria-label="Plan">{plans.filter((p) => p.isActive).map((p) => <option key={p.id} value={p.id}>{p.name}</option>)}</select>
        <label className="form-label small">End date (optional)</label><input type="date" className="form-control mb-2" value={end} onChange={(e) => setEnd(e.target.value)} />
        <button className="btn btn-primary btn-sm" onClick={async () => { try { await api.post(`/root/organisations/${id}/subscription`, { planId, endDate: end ? new Date(end).toISOString() : null }); toast.success('Plan changed'); onSaved() } catch (e) { applyServerErrors(e) } }}>Assign plan</button>
        <hr />
        <h6>Extend current subscription</h6>
        <div className="input-group input-group-sm" style={{ maxWidth: 260 }}><input type="number" className="form-control" value={days} min={1} onChange={(e) => setDays(Number(e.target.value))} /><span className="input-group-text">days</span>
          <button className="btn btn-outline-primary" onClick={async () => { try { await api.post(`/root/organisations/${id}/extend`, { days }); toast.success('Extended'); onSaved() } catch (e) { applyServerErrors(e) } }}>Extend</button></div>
        <hr />
        <h6>Generate activation key</h6>
        <button className="btn btn-outline-success btn-sm" onClick={async () => { try { setLic(await api.post('/root/licences', { organisationId: id, planId })) } catch (e) { applyServerErrors(e) } }}>Generate key for selected plan</button>
        {lic && <div className="mt-2"><div className="small">Licence {lic.licenceNumber}</div><textarea className="form-control font-monospace small" rows={4} readOnly value={lic.token} /><button className="btn btn-sm btn-light mt-1" onClick={() => { navigator.clipboard.writeText(lic.token); toast.success('Copied') }}>Copy</button></div>}
      </div></div></div>
      <div className="col-lg-6"><div className="card h-100"><div className="card-header bg-transparent fw-semibold">Subscription history</div>
        <ul className="list-group list-group-flush">
          {d.subscriptionHistory.map((s: any) => <li key={s.id} className="list-group-item small d-flex justify-content-between"><span>{s.plan} {s.isCurrent && <span className="badge text-bg-primary">current</span>}<br /><span className="text-secondary">{fmtDate(s.startDate)} → {s.endDate ? fmtDate(s.endDate) : 'never expires'}</span></span><StatusBadge status={s.status} /></li>)}
        </ul></div></div>
    </div>
  )
}

function BrandingTab({ id, o, onSaved }: { id: string; o: any; onSaved: () => void }) {
  const [b, setB] = useState({ logoUrl: o.logoUrl, faviconUrl: o.faviconUrl, primaryColor: o.primaryColor, secondaryColor: o.secondaryColor, sidebarColor: o.sidebarColor ?? '#111827', headerColor: o.headerColor ?? '#ffffff', buttonColor: o.buttonColor ?? o.primaryColor, defaultTheme: o.defaultTheme, loginBannerText: o.loginBannerText ?? '', allowCustomBranding: o.allowCustomBranding })
  return (
    <div className="card"><div className="card-body">
      <div className="row g-3">
        <div className="col-md-6"><label className="form-label">Logo</label><ImageUpload value={b.logoUrl} onChange={(v) => setB({ ...b, logoUrl: v })} entityType="OrganisationLogo" entityId={id} /></div>
        <div className="col-md-6"><label className="form-label">Favicon</label><ImageUpload value={b.faviconUrl} onChange={(v) => setB({ ...b, faviconUrl: v })} entityType="OrganisationFavicon" entityId={id} /></div>
        {(['primaryColor', 'secondaryColor', 'sidebarColor', 'headerColor', 'buttonColor'] as const).map((k) => (
          <div className="col-6 col-md-2" key={k}><label className="form-label small">{k.replace('Color', ' colour')}</label><input type="color" className="form-control form-control-color w-100" value={b[k] ?? '#000000'} onChange={(e) => setB({ ...b, [k]: e.target.value })} /></div>))}
        <div className="col-md-4"><label className="form-label">Default theme</label><select className="form-select" value={b.defaultTheme} onChange={(e) => setB({ ...b, defaultTheme: e.target.value })}><option value="light">Light</option><option value="dark">Dark</option><option value="custom">Custom</option></select></div>
        <div className="col-md-8"><label className="form-label">Login page banner text</label><input className="form-control" value={b.loginBannerText} onChange={(e) => setB({ ...b, loginBannerText: e.target.value })} /></div>
        <div className="col-12"><div className="form-check form-switch"><input id="acb" type="checkbox" className="form-check-input" checked={b.allowCustomBranding} onChange={(e) => setB({ ...b, allowCustomBranding: e.target.checked })} /><label htmlFor="acb" className="form-check-label">Allow organisation admins to customise branding</label></div></div>
      </div>
      <div className="text-end mt-3"><button className="btn btn-primary" onClick={async () => { try { await api.put(`/root/organisations/${id}/branding`, b); toast.success('Branding saved'); onSaved() } catch (e) { applyServerErrors(e) } }}>Save branding</button></div>
    </div></div>
  )
}

