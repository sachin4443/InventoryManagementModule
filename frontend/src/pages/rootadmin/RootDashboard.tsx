import { useEffect, useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import { api } from '../../api/client'
import { Avatar, EmptyState, Icon, ErrorState, PageHeader, StatCard, StatusBadge } from '../../components/ui'
import { ChartCard, axisProps, gridProps, tooltipProps } from '../../components/charts'
import { DashboardSkeleton } from '../organisation/Dashboard'
import { fmtDate, fmtDateTime, fmtMoney } from '../../utils/format'

export default function RootDashboard() {
  const [d, setD] = useState<any>(null)
  const [err, setErr] = useState<string | null>(null)
  const load = () => api.get('/root/dashboard').then(setD).catch((e) => setErr(e.message))
  useEffect(() => { load() }, [])
  if (err) return <ErrorState message={err} onRetry={load} />
  if (!d) return <DashboardSkeleton />
  return (
    <>
      <PageHeader title="Platform Dashboard" subtitle="SaaS overview across all organisations" actions={<Link to="/root/organisations/new" className="btn btn-primary"><Icon name="Building2" size={15} /> New organisation</Link>} />
      <div className="row g-3 mb-3">
        {[
          ['Total Organisations', d.totalOrganisations, 'Building2'], ['Active Organisations', d.activeOrganisations, 'BadgeCheck'],
          ['Free Organisations', d.freeOrganisations, 'Tag'], ['Paid Organisations', d.paidOrganisations, 'Wallet'],
          ['Expired Subscriptions', d.expiredSubscriptions, 'BellRing'], ['Suspended Organisations', d.suspendedOrganisations, 'Lock'],
          ['Registered Users', d.totalUsers, 'Users'], ['Active Users', d.activeUsers, 'UserCheck'],
        ].map(([l, v, i]) => <div className="col-6 col-lg-3" key={l as string}><StatCard label={l as string} value={v as number} icon={i as string} tone={(l === 'Expired Subscriptions' || l === 'Suspended Organisations') && (v as number) > 0 ? 'warning' : undefined} /></div>)}
        <div className="col-6 col-lg-3"><StatCard label="Monthly Recurring Revenue" value={fmtMoney(d.mrr)} icon="BadgeIndianRupee" /></div>
        <div className="col-6 col-lg-3"><StatCard label="Annual Recurring Revenue" value={fmtMoney(d.arr)} icon="BarChart3" /></div>
        <div className="col-6 col-lg-3"><StatCard label="Renewals (30 days)" value={d.upcomingRenewals.length} icon="KeyRound" /></div>
        <div className="col-6 col-lg-3"><StatCard label="System Health" value={d.systemHealth.database} icon="DatabaseBackup" hint={`Uptime ${d.systemHealth.uptimeMinutes} min · ${d.systemHealth.memoryMb} MB`} /></div>
      </div>
      <div className="row g-3">
        <div className="col-lg-6"><ChartCard title="Organisation registrations" subtitle="Last 12 months">
          <ResponsiveContainer><BarChart data={d.monthlyRegistrations} margin={{ left: -18, right: 6, top: 6 }}><CartesianGrid {...gridProps} /><XAxis dataKey="month" {...axisProps} /><YAxis allowDecimals={false} {...axisProps} /><Tooltip {...tooltipProps} /><Bar dataKey="count" fill="var(--chart-1)" name="Organisations" radius={[4, 4, 0, 0]} maxBarSize={28} /></BarChart></ResponsiveContainer>
        </ChartCard></div>
        <div className="col-lg-6"><ChartCard title="Revenue" subtitle="Payments received by month">
          <ResponsiveContainer><BarChart data={d.revenueByMonth} margin={{ left: -6, right: 6, top: 6 }}><CartesianGrid {...gridProps} /><XAxis dataKey="month" {...axisProps} /><YAxis {...axisProps} /><Tooltip {...tooltipProps} formatter={(v: any) => fmtMoney(v)} /><Bar dataKey="amount" fill="var(--chart-2)" name="Revenue" radius={[4, 4, 0, 0]} maxBarSize={28} /></BarChart></ResponsiveContainer>
        </ChartCard></div>
        <div className="col-lg-6"><Panel title="Recent organisations" link="/root/organisations" empty="No organisations yet." rows={d.recentOrganisations.map((o: any) => (
          <div key={o.id} className="list-row"><Link to={`/root/organisations/${o.id}`} className="d-flex align-items-center gap-2 min-w-0 text-body"><Avatar name={o.name} size={26} /><span className="text-truncate fw-medium">{o.name}</span><span className="meta">{o.code}</span></Link><span className="d-flex align-items-center gap-2 meta">{fmtDate(o.createdAt)} <StatusBadge status={o.status} /></span></div>))} /></div>
        <div className="col-lg-6"><Panel title="Recent payments" link="/root/payments" empty="No payments recorded." rows={d.recentPayments.map((p: any) => (
          <div key={p.id} className="list-row"><span className="text-truncate">{p.organisation}</span><span className="text-nowrap"><b className="fw-medium">{fmtMoney(p.amount, p.currency)}</b> <span className="meta ms-2">{fmtDate(p.paymentDate)}</span></span></div>))} /></div>
        <div className="col-lg-6"><Panel title="Upcoming renewals" empty="No renewals due in the next 30 days." rows={d.upcomingRenewals.map((r: any, i: number) => (
          <div key={i} className="list-row"><span className="text-truncate">{r.organisation} <span className="meta">· {r.plan}</span></span><span className={`badge badge-status ${r.daysRemaining <= 7 ? 'text-bg-warning' : 'text-bg-secondary'}`}>{fmtDate(r.endDate)} · {r.daysRemaining} d</span></div>))} /></div>
        <div className="col-lg-6"><Panel title="Licence activations" link="/root/licences" empty="No activations yet." rows={d.licenceActivations.map((a: any, i: number) => (
          <div key={i} className="list-row"><span className="text-truncate">{a.organisation}</span><span className="meta">{a.mode} · {fmtDateTime(a.createdAt)}</span></div>))} /></div>
      </div>
    </>
  )
}

function Panel({ title, rows, empty, link }: { title: string; rows: ReactNode[]; empty: string; link?: string }) {
  return (
    <div className="card h-100">
      <div className="card-header">{title}{link && <Link to={link} className="small fw-normal ms-auto">View all</Link>}</div>
      {rows.length === 0 ? <EmptyState title="Nothing yet" message={empty} /> : <div>{rows}</div>}
    </div>
  )
}
