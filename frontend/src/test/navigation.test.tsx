import { describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'

const authState: any = { user: { fullName: 'Asha', email: 'a@b.c', userType: 'OrganisationUser' }, menu: [], preferences: { theme: 'light', sidebarCollapsed: false }, branding: { name: 'Acme' }, subscription: null, isPlatform: false, savePreferences: vi.fn(), logout: vi.fn(), can: () => true }
vi.mock('../contexts/AuthContext', () => ({ useAuth: () => authState }))
vi.mock('../api/client', () => ({ api: { get: vi.fn().mockResolvedValue({ items: [], unread: 0 }), post: vi.fn() }, tokenStore: { get: () => null } }))
vi.mock('@microsoft/signalr', () => ({ HubConnectionBuilder: class { withUrl() { return this } withAutomaticReconnect() { return this } configureLogging() { return this } build() { return { on() {}, start: () => Promise.resolve(), stop() {} } } }, LogLevel: { None: 6 } }))

import AppLayout from '../layouts/AppLayout'

describe('permission-based navigation', () => {
  it('renders only the menu items returned for the user, grouped', () => {
    authState.menu = [
      { code: 'dashboard', label: 'Dashboard', group: 'Main', route: '/app', icon: 'LayoutDashboard', order: 1 },
      { code: 'products', label: 'Products', group: 'Inventory', route: '/app/products', icon: 'Package', order: 2 },
    ]
    render(<MemoryRouter><AppLayout /></MemoryRouter>)
    expect(screen.getByRole('link', { name: /Products/ })).toHaveAttribute('href', '/app/products')
    expect(screen.queryByRole('link', { name: /Purchase Orders/ })).not.toBeInTheDocument()
    expect(screen.getByText('Inventory')).toBeInTheDocument()
  })

  it('shows the subscription banner when expired', () => {
    authState.subscription = { status: 'Expired', canWrite: false, message: 'Subscription expired on 01-Nov-2026.', daysRemaining: 0 }
    render(<MemoryRouter><AppLayout /></MemoryRouter>)
    expect(screen.getByText(/Subscription Expired/)).toBeInTheDocument()
    expect(screen.getByRole('link', { name: /Renew/ })).toHaveAttribute('href', '/app/subscription')
    authState.subscription = null
  })
})
