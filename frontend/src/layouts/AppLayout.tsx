import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom'
import { Bell, ChevronDown, ChevronRight, CornerDownLeft, KeyRound, LogOut, Menu, Moon, PanelLeftClose, PanelLeftOpen, Search, Settings, Sun, UserRound } from 'lucide-react'
import * as signalR from '@microsoft/signalr'
import { toast } from '../utils/notify'
import { useAuth } from '../contexts/AuthContext'
import { api, tokenStore } from '../api/client'
import { Avatar, Icon, useInterval } from '../components/ui'
import { fmtDateTime } from '../utils/format'
import type { MenuItem } from '../types'

/** Closes a popover when clicking outside of it. */
function useOutside(ref: React.RefObject<HTMLElement | null>, onOutside: () => void, active: boolean) {
  useEffect(() => {
    if (!active) return
    const h = (e: MouseEvent) => { if (ref.current && !ref.current.contains(e.target as Node)) onOutside() }
    document.addEventListener('mousedown', h)
    return () => document.removeEventListener('mousedown', h)
  }, [ref, onOutside, active])
}

function NotificationBell() {
  const [data, setData] = useState<{ items: any[]; unread: number }>({ items: [], unread: 0 })
  const [open, setOpen] = useState(false)
  const ref = useRef<HTMLDivElement>(null)
  const navigate = useNavigate()
  const load = () => api.get('/notifications', { take: 15 }).then(setData).catch(() => {})
  useEffect(() => { load() }, [])
  useInterval(load, 60000)
  useOutside(ref, useCallback(() => setOpen(false), []), open)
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
    <div className="position-relative" ref={ref}>
      <button className="hdr-btn" onClick={() => setOpen((o) => !o)} aria-label="Notifications" title="Notifications">
        <Bell size={17} />
        {data.unread > 0 && <span className="hdr-dot">{data.unread > 99 ? '99+' : data.unread}</span>}
      </button>
      {open && (
        <div className="dropdown-menu show notif-panel">
          <div className="d-flex justify-content-between align-items-center px-3 py-2 border-bottom">
            <span className="fw-semibold">Notifications</span>
            {data.unread > 0 && <button className="btn btn-link btn-sm p-0" onClick={() => api.post('/notifications/read-all').then(load)}>Mark all as read</button>}
          </div>
          <div style={{ maxHeight: 400, overflowY: 'auto' }}>
            {data.items.length === 0 && <div className="empty-state py-4"><div className="empty-icon"><Bell size={18} /></div><div className="small">You're all caught up.</div></div>}
            {data.items.map((n) => (
              <button key={n.id} className={`notif-item ${n.isRead ? '' : 'unread'}`} onClick={() => openItem(n)}>
                <span className="dot" style={{ visibility: n.isRead ? 'hidden' : 'visible' }} />
                <span className="min-w-0">
                  <span className="d-block fw-medium small">{n.title}</span>
                  <span className="d-block small text-secondary text-truncate-2">{n.message}</span>
                  <span className="d-block text-muted" style={{ fontSize: '.75rem' }}>{fmtDateTime(n.createdAt)}</span>
                </span>
              </button>
            ))}
          </div>
        </div>
      )}
    </div>
  )
}

/** ⌘K / Ctrl+K palette to jump to any module the user can access. */
function CommandPalette({ menu, open, onClose }: { menu: MenuItem[]; open: boolean; onClose: () => void }) {
  const [q, setQ] = useState('')
  const [active, setActive] = useState(0)
  const navigate = useNavigate()
  const results = useMemo(() => {
    const t = q.trim().toLowerCase()
    return (t ? menu.filter((m) => m.label.toLowerCase().includes(t) || m.group.toLowerCase().includes(t)) : menu).slice(0, 40)
  }, [q, menu])
  useEffect(() => { if (open) { setQ(''); setActive(0) } }, [open])
  if (!open) return null
  const go = (m?: MenuItem) => { if (!m) return; navigate(m.route); onClose() }
  return (
    <div className="cmdk" onMouseDown={(e) => e.target === e.currentTarget && onClose()} role="dialog" aria-label="Search modules">
      <div className="cmdk-panel">
        <div className="cmdk-input"><Search size={17} />
          <input autoFocus placeholder="Search modules, pages and settings…" value={q} aria-label="Search modules"
            onChange={(e) => { setQ(e.target.value); setActive(0) }}
            onKeyDown={(e) => {
              if (e.key === 'ArrowDown') { e.preventDefault(); setActive((a) => Math.min(a + 1, results.length - 1)) }
              else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((a) => Math.max(a - 1, 0)) }
              else if (e.key === 'Enter') { e.preventDefault(); go(results[active]) }
              else if (e.key === 'Escape') onClose()
            }} />
          <span className="kbd">Esc</span>
        </div>
        <div className="cmdk-list">
          {results.length === 0 && <div className="text-center text-secondary small py-4">No results for “{q}”.</div>}
          {results.map((m, i) => {
            const header = i === 0 || results[i - 1].group !== m.group ? <div className="cmdk-group">{m.group}</div> : null
            return <div key={m.code}>{header}<div className={`cmdk-item ${i === active ? 'active' : ''}`} onMouseEnter={() => setActive(i)} onClick={() => go(m)}><Icon name={m.icon} size={16} /><span className="flex-grow-1">{m.label}</span>{i === active && <CornerDownLeft size={14} />}</div></div>
          })}
        </div>
        <div className="cmdk-foot"><span><span className="kbd">↑</span> <span className="kbd">↓</span> navigate</span><span><span className="kbd">↵</span> open</span><span><span className="kbd">Esc</span> close</span></div>
      </div>
    </div>
  )
}

const GROUP_KEY = 'imos.sidebar.collapsedGroups'

export default function AppLayout() {
  const { user, menu, branding, preferences, savePreferences, logout, subscription, isPlatform } = useAuth()
  const [mobileOpen, setMobileOpen] = useState(false)
  const [userMenu, setUserMenu] = useState(false)
  const [palette, setPalette] = useState(false)
  const [closedGroups, setClosedGroups] = useState<string[]>(() => { try { return JSON.parse(localStorage.getItem(GROUP_KEY) ?? '[]') } catch { return [] } })
  const userRef = useRef<HTMLDivElement>(null)
  const location = useLocation()
  const navigate = useNavigate()
  const collapsed = preferences?.sidebarCollapsed ?? false
  const theme = preferences?.theme ?? 'light'
  useOutside(userRef, useCallback(() => setUserMenu(false), []), userMenu)

  useEffect(() => { setMobileOpen(false); setUserMenu(false) }, [location.pathname])
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if ((e.metaKey || e.ctrlKey) && e.key.toLowerCase() === 'k') { e.preventDefault(); setPalette((p) => !p) } }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [])

  const groups = useMemo(() => {
    const g = new Map<string, MenuItem[]>()
    for (const m of menu) g.set(m.group, [...(g.get(m.group) ?? []), m])
    return [...g.entries()]
  }, [menu])
  const current = useMemo<MenuItem | undefined>(() => {
    if (/\/profile$/.test(location.pathname)) return { code: 'profile', label: 'My profile', group: 'Account', route: location.pathname, icon: 'UserRound', order: 0, actions: '' }
    // Root routes (/app, /root) only match exactly; deeper routes match by the longest prefix.
    return [...menu].sort((a, b) => b.route.length - a.route.length)
      .find((m) => location.pathname === m.route || (m.route !== '/app' && m.route !== '/root' && location.pathname.startsWith(m.route + '/')))
  }, [menu, location.pathname])
  const toggleGroup = (g: string) => {
    const next = closedGroups.includes(g) ? closedGroups.filter((x) => x !== g) : [...closedGroups, g]
    setClosedGroups(next)
    try { localStorage.setItem(GROUP_KEY, JSON.stringify(next)) } catch { /* ignore */ }
  }
  const title = isPlatform ? 'One Solution' : branding?.name ?? 'Inventory'
  const profilePath = isPlatform ? '/root/profile' : '/app/profile'
  const setTheme = (t: 'light' | 'dark') => { if (t !== theme) savePreferences({ theme: t }).catch(() => {}) }

  return (
    <div className={`app-shell ${collapsed ? 'sidebar-collapsed' : ''} ${mobileOpen ? 'sidebar-open' : ''}`}>
      <aside className="app-sidebar" aria-label="Main navigation">
        <div className="sb-brand">
          {branding?.logoUrl ? <img className="sb-logo-img" src={branding.logoUrl} alt="logo" /> : <span className="sb-logo"><Icon name="Boxes" size={17} /></span>}
          <div className="sb-brand-text">
            <div className="sb-brand-name">{title}</div>
            <div className="sb-brand-sub">{isPlatform ? 'Platform administration' : user?.organisationCode ? `Workspace · ${user.organisationCode}` : 'Workspace'}</div>
          </div>
        </div>
        <nav className="sb-nav">
          {groups.map(([group, items]) => {
            const isClosed = closedGroups.includes(group) && !items.some((m) => m.code === current?.code)
            return (
              <div key={group} className={`sb-group ${isClosed ? 'collapsed' : ''}`}>
                <button type="button" className="sb-group-title" onClick={() => toggleGroup(group)} aria-expanded={!isClosed}><span>{group}</span><ChevronDown size={13} /></button>
                <div className="sb-items">
                  {items.map((m) => (
                    <NavLink key={m.code} to={m.route} end={m.route === '/app' || m.route === '/root'} className="sb-link" title={m.label}>
                      <Icon name={m.icon} size={16} /><span className="sb-label">{m.label}</span>
                    </NavLink>
                  ))}
                </div>
              </div>
            )
          })}
        </nav>
        <div className="sb-footer">
          {subscription && !isPlatform ? (
            <Link to="/app/subscription" className="sb-plan" title={`${subscription.planName} · ${subscription.status}`}>
              <Icon name="BadgeCheck" size={16} className="text-primary flex-shrink-0" />
              <span className="sb-plan-text min-w-0 text-truncate"><b>{subscription.planName}</b> · {subscription.status}</span>
            </Link>
          ) : (
            <button className="sb-plan w-100" onClick={() => savePreferences({ sidebarCollapsed: !collapsed })} aria-label="Toggle sidebar">
              {collapsed ? <PanelLeftOpen size={16} /> : <PanelLeftClose size={16} />}<span className="sb-plan-text">Collapse sidebar</span>
            </button>
          )}
        </div>
      </aside>
      <div className="sidebar-backdrop" onClick={() => setMobileOpen(false)} />
      <div className="app-main">
        <header className="app-header">
          <button className="hdr-btn d-lg-none" onClick={() => setMobileOpen(true)} aria-label="Open menu"><Menu size={18} /></button>
          <button className="hdr-btn d-none d-lg-inline-grid" onClick={() => savePreferences({ sidebarCollapsed: !collapsed })} aria-label="Toggle sidebar" title={collapsed ? 'Expand sidebar' : 'Collapse sidebar'}>
            {collapsed ? <PanelLeftOpen size={17} /> : <PanelLeftClose size={17} />}
          </button>
          <div className="hdr-title d-none d-md-flex">
            {current && <><span>{current.group}</span><ChevronRight size={13} /><b>{current.label}</b></>}
          </div>
          <div className="ms-auto d-flex align-items-center gap-1 gap-sm-2">
            <button className="cmd-trigger d-none d-md-flex" onClick={() => setPalette(true)} aria-label="Search modules">
              <Search size={14} /><span className="flex-grow-1 text-start">Search or jump to…</span><span className="kbd">Ctrl K</span>
            </button>
            <button className="hdr-btn d-md-none" onClick={() => setPalette(true)} aria-label="Search"><Search size={17} /></button>
            <div className="theme-switch d-none d-sm-inline-flex" role="group" aria-label="Theme">
              <button className={theme === 'light' ? 'active' : ''} onClick={() => setTheme('light')} aria-label="Light theme" title="Light theme"><Sun size={14} /></button>
              <button className={theme === 'dark' ? 'active' : ''} onClick={() => setTheme('dark')} aria-label="Dark theme" title="Dark theme"><Moon size={14} /></button>
            </div>
            <button className="hdr-btn d-sm-none" onClick={() => setTheme(theme === 'dark' ? 'light' : 'dark')} aria-label="Toggle theme">{theme === 'dark' ? <Sun size={17} /> : <Moon size={17} />}</button>
            <NotificationBell />
            <div className="position-relative" ref={userRef}>
              <button className="user-chip" onClick={() => setUserMenu((o) => !o)} aria-label="User menu">
                <Avatar name={user?.fullName} src={user?.profileImageUrl} size={28} />
                <span className="d-none d-xl-inline small fw-medium text-truncate" style={{ maxWidth: 140 }}>{user?.fullName}</span>
                <ChevronDown size={14} className="text-secondary d-none d-xl-inline" />
              </button>
              {userMenu && (
                <div className="dropdown-menu dropdown-menu-end show" style={{ right: 0, left: 'auto', top: 'calc(100% + 8px)', minWidth: 250 }}>
                  <div className="d-flex align-items-center gap-2 px-2 py-2">
                    <Avatar name={user?.fullName} src={user?.profileImageUrl} size={36} />
                    <div className="min-w-0"><div className="fw-semibold text-truncate">{user?.fullName}</div><div className="small text-secondary text-truncate">{user?.email}</div></div>
                  </div>
                  <div className="px-2 pb-2 small text-muted text-truncate">{user?.organisationName ?? 'Platform administrator'}</div>
                  <div className="dropdown-divider my-1" />
                  <Link className="dropdown-item" to={profilePath}><UserRound size={15} /> My profile</Link>
                  <Link className="dropdown-item" to={`${profilePath}?tab=security`}><KeyRound size={15} /> Password & security</Link>
                  <Link className="dropdown-item" to={`${profilePath}?tab=preferences`}><Settings size={15} /> Preferences</Link>
                  <div className="dropdown-divider my-1" />
                  <button className="dropdown-item text-danger" onClick={async () => { await logout(); navigate('/login') }}><LogOut size={15} /> Sign out</button>
                </div>
              )}
            </div>
          </div>
        </header>
        {subscription && subscription.status !== 'Active' && subscription.status !== 'Trial' && (
          <div className={`app-banner ${subscription.canWrite ? 'warning' : 'danger'}`} role="alert">
            <strong>Subscription {subscription.status}.</strong> {subscription.message}
            <Link to="/app/subscription" className="ms-auto">Renew / activate licence</Link>
          </div>
        )}
        {subscription?.status === 'Active' && subscription.endDate && subscription.daysRemaining <= 7 && (
          <div className="app-banner info">{subscription.message} <Link to="/app/subscription">Renew now</Link></div>
        )}
        {user?.mustChangePassword && (
          <div className="app-banner warning">You are using a temporary password. <Link to={`${profilePath}?tab=security`}>Change it now</Link></div>
        )}
        <main className="app-content" key={location.pathname}><Outlet /></main>
      </div>
      <CommandPalette menu={menu} open={palette} onClose={() => setPalette(false)} />
    </div>
  )
}
