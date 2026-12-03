import { useEffect, useState, type ReactNode } from 'react'
import { Link, Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { useForm } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import { toast } from '../../utils/notify'
import { Boxes, CheckCircle2, Database, KeyRound } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { applyServerErrors } from '../../components/forms'
import { Spinner } from '../../components/ui'

export function AuthCard({ title, subtitle, children, wide }: { title: string; subtitle?: ReactNode; children: ReactNode; wide?: boolean }) {
  const [brand, setBrand] = useState<any>(null)
  const [params] = useSearchParams()
  const org = params.get('org') ?? localStorage.getItem('imos.lastOrg')
  useEffect(() => { if (org) api.get(`/public/branding/${org}`).then((b) => { setBrand(b); document.documentElement.style.setProperty('--app-primary', b.primaryColor) }).catch(() => {}) }, [org])
  const name = brand?.name ?? 'Inventory Management'
  return (
    <div className="auth-shell">
      <aside className="auth-aside">
        <div className="d-flex align-items-center gap-2">
          {brand?.logoUrl ? <img src={brand.logoUrl} alt="" style={{ height: 34, background: '#fff', borderRadius: 8, padding: 3 }} /> : <span className="sb-logo" style={{ background: 'rgba(255,255,255,.18)' }}><Boxes size={17} /></span>}
          <span className="fw-semibold">{name}</span>
        </div>
        <div>
          <h2>{brand?.loginBannerText ?? 'Run inventory, purchase, sales, finance and people on one platform.'}</h2>
          {[['Real-time stock ledger', 'Batch, serial and expiry tracking across every warehouse.'], ['GST-ready ERP', 'E-invoice, e-way bill, GSTR reports and double-entry books.'], ['Secure multi-tenant SaaS', 'Role-based access, licence seats and complete data isolation.']].map(([t, d]) => (
            <div key={t} className="auth-feature"><CheckCircle2 size={18} /><div><div className="fw-semibold text-white">{t}</div><div style={{ opacity: .8 }}>{d}</div></div></div>
          ))}
        </div>
        <div className="small" style={{ opacity: .7 }}>{brand ? 'Powered by One Solution' : 'One Solution · SaaS ERP'} · © {new Date().getFullYear()}</div>
      </aside>
      <main className="auth-main">
        <div className={`auth-form ${wide ? 'wide' : ''}`}>
          <div className="d-flex align-items-center gap-2 mb-4 d-lg-none">
            {brand?.logoUrl ? <img src={brand.logoUrl} alt="" style={{ height: 32 }} /> : <span className="sb-logo"><Boxes size={17} /></span>}
            <span className="fw-semibold">{name}</span>
          </div>
          {brand?.loginBannerText && <div className="alert alert-light small py-2 d-lg-none">{brand.loginBannerText}</div>}
          <h1 className="mb-1">{title}</h1>
          {subtitle && <p className="text-secondary mb-4">{subtitle}</p>}
          {children}
        </div>
      </main>
    </div>
  )
}

const loginSchema = z.object({ usernameOrEmail: z.string().trim().min(1, 'Enter your username or email'), password: z.string().min(1, 'Enter your password') })

export function LoginPage() {
  const { login, user } = useAuth()
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const [setupNeeded, setSetupNeeded] = useState<boolean | null>(null)
  const { register, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm({ resolver: zodResolver(loginSchema) })
  useEffect(() => { api.get<any>('/setup/status').then((s) => setSetupNeeded(!s.installed)).catch(() => setSetupNeeded(false)) }, [])
  if (setupNeeded) return <Navigate to="/setup" replace />
  if (user) return <Navigate to={user.userType === 'OrganisationUser' ? '/app' : '/root'} replace />
  const submit = handleSubmit(async (v) => {
    try {
      const u = await login(v.usernameOrEmail, v.password)
      if (u.organisationCode) localStorage.setItem('imos.lastOrg', u.organisationCode)
      navigate(params.get('next') ?? (u.userType === 'OrganisationUser' ? '/app' : '/root'))
    } catch (e) { applyServerErrors(e, setError) }
  })
  return (
    <AuthCard title="Sign in" subtitle="Use your organisation or platform administrator account.">
      {params.get('expired') && <div className="alert alert-warning small py-2">Your session expired. Please sign in again.</div>}
      <form onSubmit={submit} noValidate>
        <div className="mb-3">
          <label className="form-label" htmlFor="login-user">Username or email</label>
          <input id="login-user" className={`form-control ${errors.usernameOrEmail ? 'is-invalid' : ''}`} autoComplete="username" autoFocus {...register('usernameOrEmail')} />
          <div className="invalid-feedback">{errors.usernameOrEmail?.message as string}</div>
        </div>
        <div className="mb-3">
          <label className="form-label" htmlFor="login-pass">Password</label>
          <input id="login-pass" type="password" className={`form-control ${errors.password ? 'is-invalid' : ''}`} autoComplete="current-password" {...register('password')} />
          <div className="invalid-feedback">{errors.password?.message as string}</div>
        </div>
        <button className="btn btn-primary w-100" disabled={isSubmitting}>{isSubmitting ? 'Signing in…' : 'Sign in'}</button>
      </form>
      <div className="text-center mt-3 small"><Link to="/forgot-password">Forgot password?</Link></div>
    </AuthCard>
  )
}

export function ForgotPasswordPage() {
  const [email, setEmail] = useState('')
  const [sent, setSent] = useState(false)
  const [busy, setBusy] = useState(false)
  return (
    <AuthCard title="Reset password" subtitle="Enter your registered email address and we will send you a reset link.">
      {sent ? <div className="alert alert-success small">If the email is registered, a reset link has been sent. <Link to="/login">Back to sign in</Link></div> : (
        <form onSubmit={async (e) => { e.preventDefault(); setBusy(true); try { await api.post('/auth/forgot-password', { email }); setSent(true) } catch (er) { applyServerErrors(er) } finally { setBusy(false) } }}>
          <label className="form-label" htmlFor="fp-email">Email</label>
          <input id="fp-email" type="email" required className="form-control mb-3" value={email} onChange={(e) => setEmail(e.target.value)} />
          <button className="btn btn-primary w-100" disabled={busy}>Send reset link</button>
          <div className="text-center mt-3 small"><Link to="/login">Back to sign in</Link></div>
        </form>
      )}
    </AuthCard>
  )
}

const strongPassword = z.string().min(8, 'At least 8 characters').regex(/[A-Z]/, 'Needs an uppercase letter').regex(/[a-z]/, 'Needs a lowercase letter').regex(/\d/, 'Needs a digit').regex(/[^A-Za-z0-9]/, 'Needs a special character')
const resetSchema = z.object({
  password: strongPassword,
  confirm: z.string(),
}).refine((v) => v.password === v.confirm, { path: ['confirm'], message: 'Passwords do not match' })

export function ResetPasswordPage() {
  const [params] = useSearchParams()
  const navigate = useNavigate()
  const { register, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm({ resolver: zodResolver(resetSchema) })
  const submit = handleSubmit(async (v) => {
    try { await api.post('/auth/reset-password', { token: params.get('token'), newPassword: v.password }); toast.success('Password updated. Please sign in.'); navigate('/login') }
    catch (e) { applyServerErrors(e, setError) }
  })
  return (
    <AuthCard title="Choose a new password">
      <form onSubmit={submit} noValidate>
        <label className="form-label" htmlFor="rp-pass">New password</label>
        <input id="rp-pass" type="password" className={`form-control ${errors.password ? 'is-invalid' : ''}`} {...register('password')} />
        <div className="invalid-feedback">{errors.password?.message as string}</div>
        <label className="form-label mt-3" htmlFor="rp-confirm">Confirm password</label>
        <input id="rp-confirm" type="password" className={`form-control ${errors.confirm ? 'is-invalid' : ''}`} {...register('confirm')} />
        <div className="invalid-feedback">{errors.confirm?.message as string}</div>
        <button className="btn btn-primary w-100 mt-3" disabled={isSubmitting}>Update password</button>
      </form>
    </AuthCard>
  )
}

export function VerifyEmailPage() {
  const [params] = useSearchParams()
  const [state, setState] = useState<'busy' | 'ok' | 'fail'>('busy')
  const [msg, setMsg] = useState('')
  useEffect(() => { api.post('/auth/verify-email', { token: params.get('token') }).then(() => setState('ok')).catch((e) => { setState('fail'); setMsg(e.message) }) }, [params])
  return (
    <AuthCard title="Email verification">
      {state === 'busy' && <Spinner />}
      {state === 'ok' && <div className="alert alert-success">Your email has been verified. <Link to="/login">Continue</Link></div>}
      {state === 'fail' && <div className="alert alert-danger">{msg}</div>}
    </AuthCard>
  )
}

const setupSchema = z.object({
  setupToken: z.string().trim().min(1, 'Setup token is required'),
  applicationName: z.string().trim().min(1, 'Application name is required'),
  applicationUrl: z.string().trim().url('Enter a valid URL'),
  fullName: z.string().trim().min(1, 'Full name is required'),
  username: z.string().trim().min(3, 'At least 3 characters').regex(/^[A-Za-z0-9._@-]+$/, 'Letters, digits, . _ - @ only'),
  email: z.string().trim().email('Enter a valid email'),
  password: strongPassword,
  confirmPassword: z.string(),
}).refine((v) => v.password === v.confirmPassword, { path: ['confirmPassword'], message: 'Passwords do not match' })

export function SetupPage() {
  const [status, setStatus] = useState<any>(null)
  const [db, setDb] = useState({ host: 'localhost', port: 5431, database: 'InventryMgmt', username: 'postgres', password: '' })
  const [dbResult, setDbResult] = useState<any>(null)
  const navigate = useNavigate()
  const { register, handleSubmit, setError, getValues, formState: { errors, isSubmitting } } = useForm({
    resolver: zodResolver(setupSchema),
    defaultValues: { applicationName: 'Inventory Management – One Solution', applicationUrl: window.location.origin, setupToken: '', fullName: '', username: '', email: '', password: '', confirmPassword: '' },
  })
  useEffect(() => { api.get('/setup/status').then(setStatus).catch(() => setStatus({ databaseConnected: false })) }, [])
  if (!status) return <AuthCard title="Initial setup"><Spinner /></AuthCard>
  if (status.installed) return <Navigate to="/login" replace />
  const submit = handleSubmit(async (v) => {
    try { await api.post('/setup/complete', v); toast.success('Setup complete. Sign in with your Root Admin account.'); navigate('/login') }
    catch (e) { applyServerErrors(e, setError) }
  })
  const F = ({ name, label, type = 'text', col = 6, help }: { name: keyof z.infer<typeof setupSchema>; label: string; type?: string; col?: number; help?: string }) => (
    <div className={`col-md-${col}`}>
      <label className="form-label" htmlFor={`s-${name}`}>{label}</label>
      <input id={`s-${name}`} type={type} className={`form-control ${errors[name] ? 'is-invalid' : ''}`} {...register(name)} />
      <div className="invalid-feedback">{errors[name]?.message as string}</div>
      {help && <div className="form-text">{help}</div>}
    </div>
  )
  return (
    <AuthCard wide title="Welcome – first-run setup" subtitle="Configure the platform and create the first Root Admin. This page is disabled permanently once setup completes.">
      <div className={`alert ${status.databaseConnected ? 'alert-success' : 'alert-danger'} small d-flex gap-2 align-items-start`}>
        <Database size={18} />
        <div>
          <strong>PostgreSQL: {status.databaseConnected ? 'connected' : 'not reachable'}</strong> {status.databaseInfo && <span className="text-secondary">({status.databaseInfo})</span>}
          {!status.databaseConnected && <div>Fix the connection below (or in <code>.env</code>), then restart the application.</div>}
        </div>
      </div>
      <details className="mb-3" open={!status.databaseConnected}>
        <summary className="small fw-semibold mb-2">PostgreSQL connection</summary>
        <div className="row g-2">
          {(['host', 'port', 'database', 'username', 'password'] as const).map((k) => (
            <div className="col-md-4" key={k}>
              <label className="form-label text-capitalize" htmlFor={`db-${k}`}>{k}</label>
              <input id={`db-${k}`} type={k === 'password' ? 'password' : k === 'port' ? 'number' : 'text'} className="form-control form-control-sm" value={(db as any)[k]} onChange={(e) => setDb({ ...db, [k]: k === 'port' ? Number(e.target.value) : e.target.value })} />
            </div>
          ))}
          <div className="col-12 d-flex gap-2 align-items-center">
            <button type="button" className="btn btn-sm btn-outline-secondary" onClick={async () => { try { setDbResult(await api.post('/setup/test-database', { ...db, setupToken: getValues('setupToken') })) } catch (e) { applyServerErrors(e) } }}>Test connection</button>
            <button type="button" className="btn btn-sm btn-outline-primary" onClick={async () => { try { const r = await api.post<any>('/setup/save-database', { ...db, setupToken: getValues('setupToken') }); toast.info(r.message) } catch (e) { applyServerErrors(e) } }}>Save connection</button>
            {dbResult && <span className={`small ${dbResult.success ? 'text-success' : 'text-danger'}`}>{dbResult.success ? <CheckCircle2 size={14} /> : null} {dbResult.message}</span>}
          </div>
          <div className="form-text">Enter the setup token first – these actions are protected by it. Passwords are never written to config files; set <code>DB_PASSWORD</code> in <code>.env</code>.</div>
        </div>
      </details>
      <form onSubmit={submit} noValidate>
        <div className="row g-3">
          {F({ name: "setupToken", label: "Setup token", col: 12, help: "Printed in the server console at startup and stored in App_Data/setup-token.txt on the server." })}
          {F({ name: "applicationName", label: "Application name" })}
          {F({ name: "applicationUrl", label: "Application URL" })}
          <div className="col-12"><h6 className="mb-0 mt-2 d-flex align-items-center gap-2"><KeyRound size={16} /> Root Admin account</h6></div>
          {F({ name: "fullName", label: "Full name" })}
          {F({ name: "username", label: "Username" })}
          {F({ name: "email", label: "Email", type: "email", col: 12 })}
          {F({ name: "password", label: "Password", type: "password" })}
          {F({ name: "confirmPassword", label: "Confirm password", type: "password" })}
        </div>
        <button className="btn btn-primary w-100 mt-4" disabled={isSubmitting || !status.databaseConnected}>{isSubmitting ? 'Setting up…' : 'Complete setup'}</button>
      </form>
    </AuthCard>
  )
}
