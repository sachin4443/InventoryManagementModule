import { useEffect, useMemo, useRef, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { toast } from '../../utils/notify'
import { BadgeCheck, Camera, Check, Eye, EyeOff, ImageUp, Laptop, Mail, Moon, ShieldCheck, Sun, Trash2 } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { applyServerErrors } from '../../components/forms'
import { Avatar, KeyValue, Skeleton, StatusBadge, Tabs, useConfirm } from '../../components/ui'
import { fmtDate, fmtDateTime, humanize } from '../../utils/format'

const MAX_PHOTO = 2 * 1024 * 1024
const PHOTO_TYPES = ['image/png', 'image/jpeg', 'image/webp', 'image/gif']

function errorFor(e: unknown, field: string): string | undefined {
  const errs = (e as any)?.errors as Record<string, string[]> | undefined
  return errs?.[field]?.join(' ')
}

// ---------------- Profile details + photo ----------------
function ProfileDetails({ profile, onSaved }: { profile: any; onSaved: () => Promise<void> }) {
  const [f, setF] = useState({ fullName: profile.fullName ?? '', email: profile.email ?? '', mobile: profile.mobile ?? '', address: profile.employee?.address ?? '', currentPassword: '' })
  const [file, setFile] = useState<File | null>(null)
  const [preview, setPreview] = useState<string | null>(null)
  const [remove, setRemove] = useState(false)
  const [drag, setDrag] = useState(false)
  const [busy, setBusy] = useState(false)
  const [errors, setErrors] = useState<Record<string, string | undefined>>({})
  const inputRef = useRef<HTMLInputElement>(null)
  useEffect(() => () => { if (preview) URL.revokeObjectURL(preview) }, [preview])
  const emailChanged = f.email.trim().toLowerCase() !== (profile.email ?? '').toLowerCase()
  const shownPhoto = remove ? null : preview ?? profile.profileImageUrl
  const dirty = !!file || remove || f.fullName !== (profile.fullName ?? '') || emailChanged || f.mobile !== (profile.mobile ?? '') || f.address !== (profile.employee?.address ?? '')

  const pick = (fl?: File | null) => {
    if (!fl) return
    if (!PHOTO_TYPES.includes(fl.type)) { toast.error('Choose a PNG, JPG, WEBP or GIF image.'); return }
    if (fl.size > MAX_PHOTO) { toast.error('The photo must be 2 MB or smaller.'); return }
    if (preview) URL.revokeObjectURL(preview)
    setFile(fl); setPreview(URL.createObjectURL(fl)); setRemove(false)
  }
  const reset = () => { setFile(null); if (preview) URL.revokeObjectURL(preview); setPreview(null); setRemove(false); setF({ fullName: profile.fullName ?? '', email: profile.email ?? '', mobile: profile.mobile ?? '', address: profile.employee?.address ?? '', currentPassword: '' }); setErrors({}) }

  const save = async () => {
    const errs: Record<string, string> = {}
    if (f.fullName.trim().length < 2) errs.fullName = 'Enter your full name.'
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(f.email.trim())) errs.email = 'Enter a valid email address.'
    if (f.mobile && !/^\+?[0-9 ()-]{7,20}$/.test(f.mobile.trim())) errs.mobile = 'Enter a valid mobile number.'
    if (emailChanged && !f.currentPassword) errs.currentPassword = 'Required to change your email.'
    setErrors(errs)
    if (Object.keys(errs).length) return
    setBusy(true)
    try {
      let profileImageUrl: string | null = null
      if (file) {
        const fd = new FormData(); fd.append('file', file); fd.append('entityType', 'ProfileImage')
        profileImageUrl = (await api.upload<any>('/files', fd)).url
      }
      const r = await api.put<any>('/me/profile', { fullName: f.fullName.trim(), email: f.email.trim(), mobile: f.mobile.trim() || null, address: profile.employee ? f.address : null, profileImageUrl, removePhoto: remove, currentPassword: emailChanged ? f.currentPassword : null })
      toast.success(r?.emailChanged ? 'Profile saved. Please verify your new email address.' : 'Profile saved')
      setFile(null); setPreview(null); setRemove(false); setF((x) => ({ ...x, currentPassword: '' }))
      await onSaved()
    } catch (e) {
      setErrors({ fullName: errorFor(e, 'fullName'), email: errorFor(e, 'email'), mobile: errorFor(e, 'mobile'), currentPassword: errorFor(e, 'currentPassword') })
      applyServerErrors(e)
    } finally { setBusy(false) }
  }

  const field = (key: 'fullName' | 'email' | 'mobile', label: string, type = 'text', help?: string) => (
    <div className="col-md-6">
      <label className="form-label" htmlFor={`p-${key}`}>{label}</label>
      <input id={`p-${key}`} type={type} className={`form-control ${errors[key] ? 'is-invalid' : ''}`} value={f[key]} onChange={(e) => setF({ ...f, [key]: e.target.value })} />
      {errors[key] ? <div className="invalid-feedback">{errors[key]}</div> : help && <div className="form-text">{help}</div>}
    </div>
  )

  return (
    <div className="row g-3">
      <div className="col-lg-8">
        <div className="card">
          <div className="card-header">Personal information</div>
          <div className="card-body">
            <div className="row g-3">
              {field('fullName', 'Full name')}
              {field('mobile', 'Mobile number', 'tel', 'Used for SMS alerts if enabled.')}
              {field('email', 'Email address', 'email', 'Used to sign in and for password resets.')}
              {emailChanged && <div className="col-md-6">
                <label className="form-label" htmlFor="p-currentPassword">Current password</label>
                <input id="p-currentPassword" type="password" autoComplete="current-password" className={`form-control ${errors.currentPassword ? 'is-invalid' : ''}`} value={f.currentPassword} onChange={(e) => setF({ ...f, currentPassword: e.target.value })} />
                {errors.currentPassword ? <div className="invalid-feedback">{errors.currentPassword}</div> : <div className="form-text">Confirm it's you before changing your email.</div>}
              </div>}
              {profile.employee && <div className="col-12">
                <label className="form-label" htmlFor="p-address">Address</label>
                <textarea id="p-address" className="form-control" rows={2} value={f.address} onChange={(e) => setF({ ...f, address: e.target.value })} />
              </div>}
            </div>
          </div>
          <div className="card-footer d-flex justify-content-end gap-2">
            <button className="btn btn-light" disabled={!dirty || busy} onClick={reset}>Discard</button>
            <button className="btn btn-primary" disabled={!dirty || busy} onClick={save}>{busy ? 'Saving…' : 'Save changes'}</button>
          </div>
        </div>
      </div>
      <div className="col-lg-4">
        <div className="card h-100">
          <div className="card-header">Profile photo</div>
          <div className="card-body">
            <div className={`photo-drop ${drag ? 'drag' : ''}`} onDragOver={(e) => { e.preventDefault(); setDrag(true) }} onDragLeave={() => setDrag(false)} onDrop={(e) => { e.preventDefault(); setDrag(false); pick(e.dataTransfer.files?.[0]) }}>
              <Avatar name={f.fullName || profile.fullName} src={shownPhoto} size={72} className="photo-preview" />
              <div className="min-w-0">
                <div className="fw-medium">{file ? 'New photo selected' : remove ? 'Photo will be removed' : shownPhoto ? 'Current photo' : 'No photo yet'}</div>
                <div className="small text-secondary">{file ? `${file.name} · ${(file.size / 1024).toFixed(0)} KB – preview only until you save` : 'Drag an image here, or browse. PNG, JPG or WEBP up to 2 MB.'}</div>
              </div>
            </div>
            <input ref={inputRef} type="file" accept={PHOTO_TYPES.join(',')} hidden aria-label="Choose profile photo" onChange={(e) => { pick(e.target.files?.[0]); e.target.value = '' }} />
            <div className="d-flex flex-wrap gap-2 mt-3">
              <button className="btn btn-outline-secondary btn-sm" onClick={() => inputRef.current?.click()}><ImageUp size={14} /> {shownPhoto ? 'Replace photo' : 'Upload photo'}</button>
              {(shownPhoto || file) && <button className="btn btn-outline-danger btn-sm" onClick={() => { if (preview) URL.revokeObjectURL(preview); setFile(null); setPreview(null); setRemove(!!profile.profileImageUrl) }}><Trash2 size={14} /> Remove</button>}
            </div>
            {(file || remove) && <div className="alert alert-info small mt-3 mb-0 py-2">Click <b>Save changes</b> to apply the photo change.</div>}
          </div>
        </div>
      </div>
    </div>
  )
}

// ---------------- Security ----------------
function strength(p: string) {
  let s = 0
  if (p.length >= 8) s++
  if (/[A-Z]/.test(p) && /[a-z]/.test(p)) s++
  if (/\d/.test(p)) s++
  if (/[^A-Za-z0-9]/.test(p) && p.length >= 10) s++
  return s
}
const RULES: [string, (p: string) => boolean][] = [['At least 8 characters', (p) => p.length >= 8], ['Upper and lower case letters', (p) => /[A-Z]/.test(p) && /[a-z]/.test(p)], ['A number', (p) => /\d/.test(p)], ['A special character', (p) => /[^A-Za-z0-9]/.test(p)]]

function Security({ profile, onSaved }: { profile: any; onSaved: () => Promise<void> }) {
  const confirm = useConfirm()
  const [pw, setPw] = useState({ currentPassword: '', newPassword: '', confirm: '' })
  const [show, setShow] = useState(false)
  const [busy, setBusy] = useState(false)
  const [err, setErr] = useState<Record<string, string | undefined>>({})
  const [sessions, setSessions] = useState<any[] | null>(null)
  const loadSessions = () => api.get<any[]>('/auth/sessions').then(setSessions).catch(() => setSessions([]))
  useEffect(() => { loadSessions() }, [])
  const st = strength(pw.newPassword)
  const colors = ['var(--danger)', 'var(--danger)', 'var(--warning)', 'var(--chart-2)', 'var(--success)']
  const submit = async () => {
    const e: Record<string, string> = {}
    if (!pw.currentPassword) e.currentPassword = 'Enter your current password.'
    if (!RULES.every(([, t]) => t(pw.newPassword))) e.newPassword = 'The new password does not meet the requirements.'
    if (pw.newPassword !== pw.confirm) e.confirm = 'Passwords do not match.'
    setErr(e); if (Object.keys(e).length) return
    setBusy(true)
    try { await api.post('/auth/change-password', pw); toast.success('Password changed'); setPw({ currentPassword: '', newPassword: '', confirm: '' }); await onSaved() }
    catch (x) { setErr({ currentPassword: errorFor(x, 'currentPassword'), newPassword: errorFor(x, 'newPassword') }); applyServerErrors(x) } finally { setBusy(false) }
  }
  const input = (k: keyof typeof pw, label: string, auto: string) => (
    <div>
      <label className="form-label" htmlFor={`pw-${k}`}>{label}</label>
      <div className="position-relative">
        <input id={`pw-${k}`} type={show ? 'text' : 'password'} autoComplete={auto} className={`form-control pe-5 ${err[k] ? 'is-invalid' : ''}`} value={pw[k]} onChange={(e) => setPw({ ...pw, [k]: e.target.value })} />
        <button type="button" className="btn btn-ghost btn-sm btn-icon position-absolute top-50 end-0 translate-middle-y me-1" onClick={() => setShow(!show)} aria-label={show ? 'Hide passwords' : 'Show passwords'}>{show ? <EyeOff size={14} /> : <Eye size={14} />}</button>
        {err[k] && <div className="invalid-feedback d-block">{err[k]}</div>}
      </div>
    </div>
  )
  return (
    <div className="row g-3">
      <div className="col-lg-6">
        <div className="card h-100">
          <div className="card-header">Change password</div>
          <div className="card-body d-grid gap-3">
            {input('currentPassword', 'Current password', 'current-password')}
            <div>
              {input('newPassword', 'New password', 'new-password')}
              <div className="pw-meter">{[0, 1, 2, 3].map((i) => <span key={i} style={{ background: pw.newPassword && i < st ? colors[st] : undefined }} />)}</div>
              <div className="row g-1 mt-1">{RULES.map(([l, t]) => <div key={l} className={`col-6 small d-flex align-items-center gap-1 ${t(pw.newPassword) ? 'text-success' : 'text-muted'}`}><Check size={12} />{l}</div>)}</div>
            </div>
            {input('confirm', 'Confirm new password', 'new-password')}
          </div>
          <div className="card-footer d-flex justify-content-end"><button className="btn btn-primary" disabled={busy} onClick={submit}>{busy ? 'Updating…' : 'Update password'}</button></div>
        </div>
      </div>
      <div className="col-lg-6 d-grid gap-3 align-content-start">
        <div className="card">
          <div className="card-header">Email verification</div>
          <div className="card-body d-flex align-items-center gap-3">
            <div className={`confirm-icon ${profile.emailConfirmed ? 'success' : 'warning'}`}>{profile.emailConfirmed ? <BadgeCheck size={18} /> : <Mail size={18} />}</div>
            <div className="flex-grow-1 min-w-0"><div className="fw-medium text-truncate">{profile.email}</div><div className="small text-secondary">{profile.emailConfirmed ? 'Verified' : 'Not verified yet'}</div></div>
            {!profile.emailConfirmed && <button className="btn btn-outline-secondary btn-sm" onClick={async () => { try { await api.post('/auth/send-verification'); toast.success('Verification email sent') } catch (e) { applyServerErrors(e) } }}>Send link</button>}
          </div>
        </div>
        <div className="card">
          <div className="card-header">Active sessions</div>
          {!sessions ? <Skeleton rows={2} /> : sessions.length === 0 ? <div className="card-body small text-secondary">No other sessions.</div> :
            <div>{sessions.map((s) => <div key={s.sessionId} className="list-row">
              <span className="d-flex align-items-center gap-2 min-w-0"><Laptop size={16} className="text-secondary flex-shrink-0" /><span className="min-w-0"><span className="d-block text-truncate small fw-medium">{s.userAgent?.slice(0, 70) ?? 'Unknown device'}</span><span className="meta">{s.createdByIp} · last active {fmtDateTime(s.lastUsedAt)}</span></span></span>
              <button className="btn btn-outline-danger btn-sm" onClick={async () => { if ((await confirm({ message: 'Sign this session out?', variant: 'danger', confirmText: 'Sign out' })).ok) { await api.del(`/auth/sessions/${s.sessionId}`); loadSessions() } }}>Sign out</button>
            </div>)}</div>}
        </div>
        <div className="card">
          <div className="card-header">Recent sign-ins</div>
          {profile.recentLogins.length === 0 ? <div className="card-body small text-secondary">No sign-ins recorded.</div> :
            <div>{profile.recentLogins.map((l: any, i: number) => <div key={i} className="list-row"><span className="small">{fmtDateTime(l.createdAt)} <span className="meta">· {l.ipAddress ?? '—'}</span></span><StatusBadge status={l.success ? 'Completed' : 'Failed'} /></div>)}</div>}
        </div>
      </div>
    </div>
  )
}

// ---------------- Preferences ----------------
function ThemeCard({ mode, current, onPick }: { mode: 'light' | 'dark'; current: string; onPick: (m: 'light' | 'dark') => void }) {
  const dark = mode === 'dark'
  const c = dark ? { bg: '#0a0a0c', s: '#121215', l: '#26262d', m: '#1d1d22' } : { bg: '#f7f7f9', s: '#ffffff', l: '#e8e8ed', m: '#f3f3f6' }
  return (
    <button type="button" className={`theme-card ${current === mode ? 'active' : ''}`} onClick={() => onPick(mode)} aria-pressed={current === mode}>
      <div className="preview" style={{ background: c.bg, border: `1px solid ${c.l}` }}>
        <div className="s" style={{ background: c.s, border: `1px solid ${c.l}` }} />
        <div className="m" style={{ background: c.s, border: `1px solid ${c.l}` }}><i style={{ background: 'var(--app-primary)', width: '45%' }} /><i style={{ background: c.m }} /><i style={{ background: c.m, width: '70%' }} /></div>
      </div>
      <div className="name">{dark ? <Moon size={13} /> : <Sun size={13} />}{dark ? 'Dark' : 'Light'}{current === mode && <Check size={13} className="ms-auto text-primary" />}</div>
    </button>
  )
}

function Preferences() {
  const { preferences, savePreferences } = useAuth()
  if (!preferences) return <Skeleton />
  const notif = (() => { try { return JSON.parse(preferences.notificationPrefsJson) } catch { return { inApp: true, email: true, sms: false } } })()
  const save = (p: any) => savePreferences(p).then(() => toast.success('Preference saved')).catch(applyServerErrors)
  const row = (title: string, desc: string, control: React.ReactNode, key?: string) => <div className="settings-row" key={key}><div className="min-w-0"><div className="title">{title}</div><div className="desc">{desc}</div></div><div className="flex-shrink-0">{control}</div></div>
  return (
    <div className="row g-3">
      <div className="col-lg-7"><div className="card"><div className="card-header">Appearance</div><div className="card-body py-1">
        <div className="settings-row align-items-start flex-wrap"><div><div className="title">Theme</div><div className="desc">Applies to the whole application on every device you sign in to.</div></div><div className="theme-cards"><ThemeCard mode="light" current={preferences.theme} onPick={(m) => save({ theme: m })} /><ThemeCard mode="dark" current={preferences.theme} onPick={(m) => save({ theme: m })} /></div></div>
        {row('Accent colour', 'Personal accent; leave on the organisation colour to follow branding.', <div className="d-flex gap-2 align-items-center"><input type="color" className="form-control form-control-color" value={preferences.themeColor ?? '#4f46e5'} onChange={(e) => save({ themeColor: e.target.value })} aria-label="Accent colour" /><button className="btn btn-light btn-sm" onClick={() => save({ themeColor: null })}>Reset</button></div>)}
        {row('Table density', 'Row spacing in lists and tables.', <select className="form-select form-select-sm" value={preferences.tableDensity} onChange={(e) => save({ tableDensity: e.target.value })}><option value="compact">Compact</option><option value="normal">Default</option><option value="comfortable">Comfortable</option></select>)}
        {row('Sidebar', 'Start with the navigation expanded or collapsed to icons.', <select className="form-select form-select-sm" value={preferences.sidebarCollapsed ? '1' : '0'} onChange={(e) => save({ sidebarCollapsed: e.target.value === '1' })}><option value="0">Expanded</option><option value="1">Collapsed</option></select>)}
      </div></div></div>
      <div className="col-lg-5 d-grid gap-3 align-content-start">
        <div className="card"><div className="card-header">Regional</div><div className="card-body py-1">
          {row('Language', 'Interface labels are currently in English.', <select className="form-select form-select-sm" value={preferences.language} onChange={(e) => save({ language: e.target.value })}><option value="en">English</option><option value="hi">हिन्दी</option></select>)}
          {row('Date format', 'Used in lists, documents and reports.', <select className="form-select form-select-sm" value={preferences.dateFormat ?? ''} onChange={(e) => save({ dateFormat: e.target.value || null })}><option value="">Organisation default</option>{['dd-MM-yyyy', 'dd/MM/yyyy', 'MM/dd/yyyy', 'yyyy-MM-dd', 'dd MMM yyyy'].map((x) => <option key={x}>{x}</option>)}</select>)}
        </div></div>
        <div className="card"><div className="card-header">Notifications</div><div className="card-body py-1">
          {[['inApp', 'In-app', 'Bell icon and real-time toasts.'], ['email', 'Email', 'Approvals, alerts and reminders by email.'], ['sms', 'SMS', 'Critical alerts by SMS (if configured).']].map(([k, t, d]) => row(t, d, <div className="form-check form-switch m-0"><input type="checkbox" className="form-check-input" checked={!!notif[k]} onChange={(e) => save({ notificationPrefsJson: JSON.stringify({ ...notif, [k]: e.target.checked }) })} aria-label={t} /></div>, k))}
        </div></div>
      </div>
    </div>
  )
}

// ---------------- Page ----------------
export function ProfilePage() {
  const { reload } = useAuth()
  const [params, setParams] = useSearchParams()
  const tab = params.get('tab') ?? 'profile'
  const [profile, setProfile] = useState<any>(null)
  const load = () => api.get('/me/profile').then(setProfile).catch(applyServerErrors)
  useEffect(() => { load() }, [])
  const refresh = async () => { await Promise.all([load(), reload()]) }
  const roleText = useMemo(() => profile ? (profile.userType === 'OrganisationUser' ? (profile.roles.join(', ') || 'User') : humanize(profile.userType)) : '', [profile])
  if (!profile) return <Skeleton rows={8} />
  return (
    <>
      <div className="card profile-hero mb-3">
        <div className="profile-cover" />
        <div className="profile-head">
          <div className="position-relative">
            <Avatar name={profile.fullName} src={profile.profileImageUrl} size={84} className="profile-avatar" />
            <button className="btn btn-light btn-icon btn-sm position-absolute bottom-0 end-0 rounded-circle" title="Change photo" aria-label="Change photo" onClick={() => setParams({ tab: 'profile' })}><Camera size={13} /></button>
          </div>
          <div className="min-w-0 flex-grow-1 pb-1">
            <h1 className="h4 mb-1 d-flex align-items-center gap-2 flex-wrap">{profile.fullName}{profile.emailConfirmed && <BadgeCheck size={18} className="text-primary" aria-label="Verified" />}</h1>
            <div className="text-secondary d-flex flex-wrap gap-x-3 gap-2 small">
              <span>@{profile.username}</span><span>·</span><span>{profile.email}</span>{profile.organisation && <><span>·</span><span>{profile.organisation}</span></>}
            </div>
          </div>
          <div className="d-flex flex-wrap gap-2 pb-1">
            <span className="badge text-bg-primary">{roleText}</span>
            {profile.isOrganisationOwner && <span className="badge text-bg-info"><ShieldCheck size={12} className="me-1" />Owner</span>}
          </div>
        </div>
      </div>
      <Tabs active={tab} onChange={(t) => setParams({ tab: t })} tabs={[{ key: 'profile', label: 'Profile' }, { key: 'security', label: 'Password & security' }, { key: 'preferences', label: 'Preferences' }, { key: 'account', label: 'Account' }]} />
      {tab === 'profile' && <ProfileDetails key={`${profile.fullName}|${profile.email}|${profile.mobile}|${profile.profileImageUrl}`} profile={profile} onSaved={refresh} />}
      {tab === 'security' && <Security profile={profile} onSaved={refresh} />}
      {tab === 'preferences' && <Preferences />}
      {tab === 'account' && <div className="card"><div className="card-header">Account information</div><div className="card-body">
        <KeyValue items={[
          ['Username', profile.username], ['Account type', humanize(profile.userType)], ['Roles', roleText], ['Organisation', profile.organisation ? `${profile.organisation} (${profile.organisationCode})` : 'Platform'],
          ['Member since', fmtDate(profile.createdAt)], ['Last sign-in', fmtDateTime(profile.lastLoginAt)], ['Email status', profile.emailConfirmed ? 'Verified' : 'Not verified'],
          ...(profile.employee ? [['Employee code', profile.employee.employeeCode], ['Department', profile.employee.department], ['Designation', profile.employee.designation], ['Branch', profile.employee.branch], ['Joining date', fmtDate(profile.employee.joiningDate)]] as [string, any][] : []),
        ]} />
      </div></div>}
    </>
  )
}
