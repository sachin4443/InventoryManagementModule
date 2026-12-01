import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { api } from '../../api/client'
import { ErrorState, PageHeader, Skeleton, StatCard, StatusBadge } from '../../components/ui'
import { fmtDate, fmtDateTime, fmtMoney } from '../../utils/format'

export default function RootDashboard() {
  const [d, setD] = useState<any>(null)
  const [err, setErr] = useState<string | null>(null)
  const load = () => api.get('/root/dashboard').then(setD).catch((e) => setErr(e.message))
  useEffect(() => { load() }, [])
  if (err) return <ErrorState message={err} onRetry={load} />
  if (!d) return <Skeleton rows={8} />
  return (
    <>
      <PageHeader title="Platform Dashboard" subtitle="SaaS overview across all organisations" actions={<Link to="/root/organisations/new" className="btn btn-primary">+ New organisation</Link>} />
      <div className="row g-3 mb-3">
        {[
          ['Total Organisations', d.totalOrganisations, 'Building2'], ['Active Organisations', d.activeOrganisations, 'BadgeCheck'],
          ['Free Organisations', d.freeOrganisations, 'Tag'], ['Paid Organisations', d.paidOrganisations, 'Wallet'],
          ['Expired Subscriptions', d.expiredSubscriptions, 'BellRing'], ['Suspended Organisations', d.suspendedOrganisations, 'Lock'],
          ['Registered Users', d.totalUsers, 'Users'], ['Active Users', d.activeUsers, 'UserCheck'],
        ].map(([l, v, i]) => <div className="col-6 col-lg-3" key={l as string}><StatCard label={l as string} value={v as number} icon={i as string} /></div>)}
        <div className="col-6 col-lg-3"><StatCard label="Monthly Recurring Revenue" value={fmtMoney(d.mrr)} icon="BadgeIndianRupee" /></div>
        <div className="col-6 col-lg-3"><StatCard label="Annual Recurring Revenue" value={fmtMoney(d.arr)} icon="BarChart3" /></div>
        <div className="col-6 col-lg-3"><StatCard label="Renewals (30 days)" value={d.upcomingRenewals.length} icon="KeyRound" /></div>
        <div className="col-6 col-lg-3"><StatCard label="System Health" value={d.systemHealth.database} icon="DatabaseBackup" hint={`Uptime ${d.systemHealth.uptimeMinutes} min · ${d.systemHealth.memoryMb} MB`} /></div>
      </div>
      <div className="row g-3">
        <div className="col-lg-6">
          <div className="card h-100"><div className="card-header bg-transparent fw-semibold">Organisation registrations (12 months)</div>
            <div className="card-body" style={{ height: 260 }}>
              <ResponsiveContainer><BarChart data={d.monthlyRegistrations}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="month" fontSize={11} /><YAxis allowDecimals={false} fontSize={11} /><Tooltip /><Bar dataKey="count" fill="var(--app-primary)" name="Organisations" /></BarChart></ResponsiveContainer>
            </div></div>
        </div>
        <div className="col-lg-6">
          <div className="card h-100"><div className="card-header bg-transparent fw-semibold">Revenue by month</div>
            <div className="card-body" style={{ height: 260 }}>
              <ResponsiveContainer><BarChart data={d.revenueByMonth}><CartesianGrid strokeDasharray="3 3" /><XAxis dataKey="month" fontSize={11} /><YAxis fontSize={11} /><Tooltip formatter={(v: any) => fmtMoney(v)} /><Bar dataKey="amount" fill="#16a34a" name="Revenue" /></BarChart></ResponsiveContainer>
            </div></div>
        </div>
        <div className="col-lg-6">
          <div className="card h-100"><div className="card-header bg-transparent fw-semibold">Recent organisation registrations</div>
            <ul className="list-group list-group-flush">
              {d.recentOrganisations.length === 0 && <li className="list-group-item text-secondary small">No organisations yet.</li>}
              {d.recentOrganisations.map((o: any) => (
                <li key={o.id} className="list-group-item d-flex justify-content-between align-items-center">
                  <Link to={`/root/organisations/${o.id}`}>{o.name} <span className="text-secondary small">({o.code})</span></Link>
                  <span className="small text-secondary">{fmtDate(o.createdAt)} <StatusBadge status={o.status} /></span>
                </li>))}
            </ul></div>
        </div>
        <div className="col-lg-6">
          <div className="card h-100"><div className="card-header bg-transparent fw-semibold">Recent payments</div>
            <ul className="list-group list-group-flush">
              {d.recentPayments.length === 0 && <li className="list-group-item text-secondary small">No payments recorded.</li>}
              {d.recentPayments.map((p: any) => <li key={p.id} className="list-group-item d-flex justify-content-between"><span>{p.organisation}</span><span>{fmtMoney(p.amount, p.currency)} · <span className="small text-secondary">{fmtDate(p.paymentDate)}</span></span></li>)}
            </ul></div>
        </div>
        <div className="col-lg-6">
          <div className="card h-100"><div className="card-header bg-transparent fw-semibold">Upcoming renewals</div>
            <ul className="list-group list-group-flush">
              {d.upcomingRenewals.length === 0 && <li className="list-group-item text-secondary small">No renewals due in the next 30 days.</li>}
              {d.upcomingRenewals.map((r: any, i: number) => <li key={i} className="list-group-item d-flex justify-content-between"><span>{r.organisation} · {r.plan}</span><span className="small">{fmtDate(r.endDate)} ({r.daysRemaining} d)</span></li>)}
            </ul></div>
        </div>
        <div className="col-lg-6">
          <div className="card h-100"><div className="card-header bg-transparent fw-semibold">Licence activations</div>
            <ul className="list-group list-group-flush">
              {d.licenceActivations.length === 0 && <li className="list-group-item text-secondary small">No activations yet.</li>}
              {d.licenceActivations.map((a: any, i: number) => <li key={i} className="list-group-item d-flex justify-content-between"><span>{a.organisation}</span><span className="small text-secondary">{a.mode} · {fmtDateTime(a.createdAt)}</span></li>)}
            </ul></div>
        </div>
      </div>
    </>
  )
}
