import { createContext, useCallback, useContext, useEffect, useMemo, useState, type ReactNode } from 'react'
import { api, setSessionExpiredHandler, tokenStore } from '../api/client'
import type { AuthUser, Branding, MenuItem, Preferences, SubscriptionState } from '../types'
import { configureFormatting, hasFlag, toMask } from '../utils/format'

interface AuthState {
  user: AuthUser | null
  menu: MenuItem[]
  permissions: Record<string, number>
  subscription: SubscriptionState | null
  branding: Branding | null
  preferences: Preferences | null
  isAdmin: boolean
  loading: boolean
  login: (usernameOrEmail: string, password: string) => Promise<AuthUser>
  logout: () => Promise<void>
  reload: () => Promise<void>
  can: (module: string, action?: string) => boolean
  isPlatform: boolean
  savePreferences: (p: Partial<Preferences>) => Promise<void>
  setBranding: (b: Branding) => void
}

const AuthContext = createContext<AuthState>(null as unknown as AuthState)

export function applyTheme(prefs: Preferences | null, branding: Branding | null) {
  const root = document.documentElement
  const theme = prefs?.theme ?? (branding?.defaultTheme === 'dark' ? 'dark' : 'light')
  root.setAttribute('data-bs-theme', theme)
  const primary = prefs?.themeColor || branding?.primaryColor || '#2563eb'
  root.style.setProperty('--app-primary', primary)
  root.style.setProperty('--bs-primary', primary)
  root.style.setProperty('--bs-primary-rgb', hexToRgb(primary))
  root.style.setProperty('--bs-link-color', primary)
  root.style.setProperty('--bs-link-color-rgb', hexToRgb(primary))
  root.style.setProperty('--app-secondary', branding?.secondaryColor || '#64748b')
  root.style.setProperty('--app-sidebar', branding?.sidebarColor || (theme === 'dark' ? '#0f172a' : '#111827'))
  root.style.setProperty('--app-header', branding?.headerColor || (theme === 'dark' ? '#111827' : '#ffffff'))
  root.style.setProperty('--app-button', branding?.buttonColor || primary)
  root.setAttribute('data-density', prefs?.tableDensity ?? 'normal')
  if (branding?.faviconUrl) {
    const link = document.querySelector<HTMLLinkElement>('link[rel="icon"]')
    if (link) link.href = branding.faviconUrl
  }
}

function hexToRgb(hex: string) {
  const m = /^#?([0-9a-f]{2})([0-9a-f]{2})([0-9a-f]{2})$/i.exec(hex)
  return m ? `${parseInt(m[1], 16)}, ${parseInt(m[2], 16)}, ${parseInt(m[3], 16)}` : '37, 99, 235'
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null)
  const [menu, setMenu] = useState<MenuItem[]>([])
  const [permissions, setPermissions] = useState<Record<string, number>>({})
  const [subscription, setSubscription] = useState<SubscriptionState | null>(null)
  const [branding, setBranding] = useState<Branding | null>(null)
  const [preferences, setPreferences] = useState<Preferences | null>(null)
  const [isAdmin, setIsAdmin] = useState(false)
  const [loading, setLoading] = useState(true)

  const clear = useCallback(() => {
    tokenStore.set(null)
    setUser(null); setMenu([]); setPermissions({}); setSubscription(null); setBranding(null); setPreferences(null)
    applyTheme(null, null)
  }, [])

  const reload = useCallback(async () => {
    if (!tokenStore.get()) { setLoading(false); return }
    try {
      const me = await api.get<AuthUser>('/auth/me')
      const [m, prefs, brand] = await Promise.all([
        api.get<any>('/me/menu'),
        api.get<Preferences>('/me/preferences'),
        me.userType === 'OrganisationUser' ? api.get<Branding>('/me/branding') : Promise.resolve(null),
      ])
      setUser(me)
      setMenu(m.items)
      setPermissions(Object.fromEntries(Object.entries(m.permissions as Record<string, string | number>).map(([k, v]) => [k, toMask(v)])))
      setSubscription(m.subscription ?? null)
      setIsAdmin(Boolean(m.isAdmin))
      setPreferences(prefs)
      setBranding(brand)
      configureFormatting({ timeZone: brand?.timeZone, currency: brand?.currency, dateFormat: prefs?.dateFormat || brand?.dateFormat })
      applyTheme(prefs, brand)
    } catch {
      clear()
    } finally {
      setLoading(false)
    }
  }, [clear])

  useEffect(() => {
    setSessionExpiredHandler(() => { clear(); if (!location.pathname.startsWith('/login')) location.href = '/login?expired=1' })
    reload()
  }, [reload, clear])

  const login = useCallback(async (usernameOrEmail: string, password: string) => {
    const res = await api.post<any>('/auth/login', { usernameOrEmail, password })
    tokenStore.set({ accessToken: res.accessToken, refreshToken: res.refreshToken, accessTokenExpiresAt: res.accessTokenExpiresAt })
    setLoading(true)
    await reload()
    return res.user as AuthUser
  }, [reload])

  const logout = useCallback(async () => {
    try { await api.post('/auth/logout', { refreshToken: tokenStore.get()?.refreshToken }) } catch { /* ignore */ }
    clear()
  }, [clear])

  const savePreferences = useCallback(async (p: Partial<Preferences>) => {
    const updated = await api.put<Preferences>('/me/preferences', p)
    setPreferences(updated)
    configureFormatting({ dateFormat: updated.dateFormat || branding?.dateFormat })
    applyTheme(updated, branding)
  }, [branding])

  const can = useCallback((module: string, action = 'View') => hasFlag(permissions[module] ?? 0, action), [permissions])

  const value = useMemo<AuthState>(() => ({
    user, menu, permissions, subscription, branding, preferences, isAdmin, loading, login, logout, reload, can,
    isPlatform: user?.userType === 'RootAdmin' || user?.userType === 'SuperAdmin', savePreferences,
    setBranding: (b) => { setBranding(b); applyTheme(preferences, b) },
  }), [user, menu, permissions, subscription, branding, preferences, isAdmin, loading, login, logout, reload, can, savePreferences])

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

export const useAuth = () => useContext(AuthContext)
