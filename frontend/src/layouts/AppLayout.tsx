import { useEffect, useMemo, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Bell, LogOut, Menu, Moon, PanelLeftClose, PanelLeftOpen, Search, Sun, User } from 'lucide-react'
import * as signalR from '@microsoft/signalr'
import { toast } from 'react-toastify'
import { useAuth } from '../contexts/AuthContext'
import { api, tokenStore } from '../api/client'
import { Icon, useInterval } from '../components/ui'
import { fmtDateTime } from '../utils/format'

function NotificationBell() {
  const [data, setData] = useState<{ items: any[]; unread: number }>({ items: [], unread: 0 })
  const [open, setOpen] = useState(false)
  const navigate = useNavigate()
  const load = () => api.get('/notifications', { take: 15 }).then(setData).catch(() => {})
  useEffect(() => { load() }, [])
  useInterval(load, 60000)
  useEffect(() => {
    const conn = new signalR.HubConnectionBuilder()
      .withUrl('/hubs/notifications', { accessTokenFactory: () => tokenStore.get()?.accessToken ?? '' })
      .withAutomaticReconnect().configureLogging(signalR.LogLevel.None).build()
    conn.on('notification', (n: any) => { toast.info(`${n.title}: ${n.message}`); load() })
    conn.start().catch(() => {})
    return () => { conn.stop() }
  }, [])
  const openItem = async (n: any) => {
    if (!n.isRead) await api.post(`/notifications/${n.id}/read`).catch(() => {})
    setOpen(false); load()
    if (n.link) navigate(n.link)
  }
  return (
    <div className="dropdown">
      <button className="btn btn-light position-relative" onClick={() => setOpen((o) => !o)} aria-label="Notifications">
        <Bell size={18} />
        {data.unread > 0 && <span className="position-absolute top-0 start-100 translate-middle badge rounded-pill bg-danger">{data.unread > 99 ? '99+' : data.unread}</span>}
      </button>
      {open && (
        <div className="dropdown-menu dropdown-menu-end show shadow p-0" style={{ width: 340, maxWidth: '92vw', right: 0, left: 'auto' }}>
          <div className="d-flex justify-content-between align-items-center px-3 py-2 border-bottom">
            <strong>Notifications</strong>
            <button className="btn btn-link btn-sm p-0" onClick={() => api.post('/notifications/read-all').then(load)}>Mark all read</button>
          </div>
          <div style={{ maxHeight: 380, overflowY: 'auto' }}>
            {data.items.length === 0 && <div className="p-3 text-secondary small">No notifications</div>}
            {data.items.map((n) => (
              <button key={n.id} className={`dropdown-item text-wrap py-2 border-bottom ${n.isRead ? '' : 'bg-primary-subtle'}`} onClick={() => openItem(n)}>
                <div className="fw-semibold small">{n.title}</div>
                <div className="small text-secondary">{n.message}</div>
                <div className="small text-secondary opacity-75">{fmtDateTime(n.createdAt)}</div>
              </button>
            ))}
          </div>
        </div>
      )}
    </div>
  )
}

export default function AppLayout() {
  const { user, menu, branding, preferences, savePreferences, logout, subscription, isPlatform } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)
  const [userMenu, setUserMenu] = useState(false)
  const [quick, setQuick] = useState('')
  const location = useLocation()
  const navigate = useNavigate()
  const collapsed = preferences?.sidebarCollapsed ?? false

  useEffect(() => { setMobileOpen(false); setUserMenu(false) }, [location.pathname])

  const groups = useMemo(() => {
    const g = new Map<string, typeof menu>()
    for (const m of menu) g.set(m.group, [...(g.get(m.group) ?? []), m])
    return [...g.entries()]
  }, [menu])

  const matches = quick ? menu.filter((m) => m.label.toLowerCase().includes(quick.toLowerCase())).slice(0, 8) : []
  const title = isPlatform ? 'Root Admin' : branding?.name ?? 'Inventory'

  return (
    <div className={`app-shell ${collapsed ? 'sidebar-collapsed' : ''} ${mobileOpen ? 'sidebar-open' : ''}`}>
      <aside className="app-sidebar" aria-label="Main navigation">
        <div className="brand">
          {branding?.logoUrl ? <img src={branding.logoUrl} alt="logo" /> : <Icon name="Boxes" size={26} />}
          <span className="text-truncate">{title}</span>
        </div>
        <nav>
          {groups.map(([group, items]) => (
            <div key={group}>
              <div className="group-title">{group}</div>
              {items.map((m) => (
                <NavLink key={m.code} to={m.route} end={m.route === '/app' || m.route === '/root'} className="nav-item-link" title={m.label}>
                  <Icon name={m.icon} /><span className="label">{m.label}</span>
                </NavLink>
              ))}
            </div>
          ))}
        </nav>
      </aside>
      <div className="sidebar-backdrop" onClick={() => setMobileOpen(false)} />
      <div className="app-main">
        <header className="app-header">
          <button className="btn btn-light d-lg-none" onClick={() => setMobileOpen(true)} aria-label="Open menu"><Menu size={18} /></button>
          <button className="btn btn-light d-none d-lg-inline-flex" onClick={() => savePreferences({ sidebarCollapsed: !collapsed })} aria-label="Toggle sidebar">
            {collapsed ? <PanelLeftOpen size={18} /> : <PanelLeftClose size={18} />}
          </button>
          <div className="position-relative d-none d-md-block" style={{ width: 280 }}>
            <div className="input-group input-group-sm">
              <span className="input-group-text"><Search size={14} /></span>
              <input className="form-control" placeholder="Jump to module…" value={quick} onChange={(e) => setQuick(e.target.value)}
                onKeyDown={(e) => { if (e.key === 'Enter' && matches[0]) { navigate(matches[0].route); setQuick('') } }} aria-label="Quick search" />
            </div>
            {matches.length > 0 && (
              <div className="dropdown-menu show w-100 shadow">
                {matches.map((m) => <Link key={m.code} className="dropdown-item" to={m.route} onClick={() => setQuick('')}><Icon name={m.icon} size={14} /> {m.label}</Link>)}
              </div>
            )}
          </div>
          <div className="ms-auto d-flex align-items-center gap-2">
            <button className="btn btn-light" onClick={() => savePreferences({ theme: preferences?.theme === 'dark' ? 'light' : 'dark' })} aria-label="Toggle theme">
              {preferences?.theme === 'dark' ? <Sun size={18} /> : <Moon size={18} />}
            </button>
            <NotificationBell />
            <div className="dropdown">
              <button className="btn btn-light d-flex align-items-center gap-2" onClick={() => setUserMenu((o) => !o)} aria-label="User menu">
                {user?.profileImageUrl ? <img src={user.profileImageUrl} alt="" className="rounded-circle" width={26} height={26} /> : <User size={18} />}
                <span className="d-none d-sm-inline small fw-semibold text-truncate" style={{ maxWidth: 140 }}>{user?.fullName}</span>
              </button>
              {userMenu && (
                <div className="dropdown-menu dropdown-menu-end show shadow" style={{ right: 0, left: 'auto' }}>
                  <div className="px-3 py-2 small text-secondary border-bottom">
                    <div className="fw-semibold text-body">{user?.fullName}</div>
                    {user?.email}<br />{user?.organisationName ?? user?.userType}
                  </div>
                  <Link className="dropdown-item" to={isPlatform ? '/root/profile' : '/app/profile'}>Profile & preferences</Link>
                  <button className="dropdown-item text-danger" onClick={async () => { await logout(); navigate('/login') }}><LogOut size={14} /> Sign out</button>
                </div>
              )}
            </div>
          </div>
        </header>
        {subscription && subscription.status !== 'Active' && subscription.status !== 'Trial' && (
          <div className={`alert alert-${subscription.canWrite ? 'warning' : 'danger'} rounded-0 m-0 py-2 small d-flex flex-wrap gap-2 align-items-center`}>
            <strong>Subscription {subscription.status}.</strong> {subscription.message}
            <Link to="/app/subscription" className="ms-auto">Renew / activate licence</Link>
          </div>
        )}
        {subscription?.status === 'Active' && subscription.endDate && subscription.daysRemaining <= 7 && (
          <div className="alert alert-info rounded-0 m-0 py-2 small">{subscription.message} <Link to="/app/subscription">Renew now</Link></div>
        )}
        {user?.mustChangePassword && (
          <div className="alert alert-warning rounded-0 m-0 py-2 small">You are using a temporary password. <Link to={isPlatform ? '/root/profile' : '/app/profile'}>Change it now</Link>.</div>
        )}
        <main className="app-content"><Outlet /></main>
      </div>
    </div>
  )
}
