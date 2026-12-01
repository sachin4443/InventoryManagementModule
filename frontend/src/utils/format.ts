let currentTimeZone = 'Asia/Kolkata'
let currentCurrency = 'INR'
let currentDateFormat = 'dd-MM-yyyy'

export function configureFormatting(opts: { timeZone?: string; currency?: string; dateFormat?: string | null }) {
  if (opts.timeZone) currentTimeZone = opts.timeZone
  if (opts.currency) currentCurrency = opts.currency
  if (opts.dateFormat) currentDateFormat = opts.dateFormat
}

function parts(value: string | Date) {
  const d = typeof value === 'string' ? new Date(value) : value
  const f = new Intl.DateTimeFormat('en-GB', { timeZone: currentTimeZone, year: 'numeric', month: '2-digit', day: '2-digit', hour: '2-digit', minute: '2-digit', hour12: false })
  const p = Object.fromEntries(f.formatToParts(d).map((x) => [x.type, x.value]))
  return p as Record<string, string>
}

/** Formats a UTC timestamp in the organisation time zone using the organisation / user date format. */
export function fmtDate(value?: string | Date | null, withTime = false) {
  if (!value) return ''
  const d = typeof value === 'string' ? new Date(value) : value
  if (isNaN(d.getTime())) return ''
  const p = parts(d)
  const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
  const date = currentDateFormat
    .replace('yyyy', p.year).replace('MMM', months[Number(p.month) - 1]).replace('MM', p.month).replace('dd', p.day)
  return withTime ? `${date} ${p.hour}:${p.minute}` : date
}

export const fmtDateTime = (v?: string | Date | null) => fmtDate(v, true)

export function fmtMoney(value?: number | null, currency = currentCurrency) {
  if (value === null || value === undefined || isNaN(Number(value))) return ''
  return new Intl.NumberFormat('en-IN', { style: 'currency', currency, maximumFractionDigits: 2 }).format(Number(value))
}

export function fmtNumber(value?: number | null, digits = 3) {
  if (value === null || value === undefined || isNaN(Number(value))) return ''
  return new Intl.NumberFormat('en-IN', { maximumFractionDigits: digits }).format(Number(value))
}

/** yyyy-MM-dd for <input type="date"> from an ISO timestamp. */
export const toInputDate = (v?: string | null) => (v ? new Date(v).toISOString().slice(0, 10) : '')
export const today = () => new Date().toISOString().slice(0, 10)

export function humanize(s?: string | null) {
  if (!s) return ''
  return s.replace(/([a-z])([A-Z])/g, '$1 $2').replace(/[-_]/g, ' ').replace(/^./, (c) => c.toUpperCase())
}

export const ACTIONS = ['View', 'Add', 'Edit', 'Delete', 'Approve', 'Reject', 'Export', 'Print', 'Import'] as const
const FLAG: Record<string, number> = { View: 1, Add: 2, Edit: 4, Delete: 8, Approve: 16, Reject: 32, Export: 64, Print: 128, Import: 256 }

/** Parses a .NET flags enum (number or "View, Add") into a bitmask. */
export function toMask(v: string | number | null | undefined): number {
  if (v === null || v === undefined) return 0
  if (typeof v === 'number') return v
  if (v === 'All') return 511
  return v.split(',').map((x) => x.trim()).reduce((m, a) => m | (FLAG[a] ?? (a === 'All' ? 511 : 0)), 0)
}
export const hasFlag = (mask: number, action: string) => (mask & (FLAG[action] ?? 0)) !== 0
export const flagValue = (action: string) => FLAG[action] ?? 0
