export type UserType = 'RootAdmin' | 'SuperAdmin' | 'OrganisationUser'

export interface AuthUser {
  id: string; username: string; email: string; fullName: string; userType: UserType
  organisationId?: string | null; organisationName?: string | null; organisationCode?: string | null
  mustChangePassword: boolean; emailConfirmed: boolean; profileImageUrl?: string | null
}

export interface MenuItem { code: string; label: string; group: string; route: string; icon: string; order: number; actions: string }

export interface SubscriptionState {
  status: string; planName: string; planCode: string; isFree: boolean; endDate?: string | null; graceEndsAt?: string | null
  daysRemaining: number; canWrite: boolean; canRead: boolean; maxUsers: number; maxBranches: number; maxWarehouses: number; maxProducts: number; message: string
}

export interface Branding {
  name: string; code?: string; logoUrl?: string | null; faviconUrl?: string | null; primaryColor: string; secondaryColor: string
  sidebarColor?: string | null; headerColor?: string | null; buttonColor?: string | null; defaultTheme: string; loginBannerText?: string | null
  allowCustomBranding?: boolean; currency?: string; timeZone?: string; dateFormat?: string
}

export interface Preferences {
  theme: 'light' | 'dark'; themeColor?: string | null; sidebarCollapsed: boolean; dashboardWidgetsJson: string; tableDensity: string
  language: string; dateFormat?: string | null; notificationPrefsJson: string
}

export type Action = 'View' | 'Add' | 'Edit' | 'Delete' | 'Approve' | 'Reject' | 'Export' | 'Print' | 'Import'
