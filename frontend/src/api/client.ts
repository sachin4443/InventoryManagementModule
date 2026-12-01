import axios, { AxiosError, type AxiosRequestConfig } from 'axios'

/** Standard error shape produced by the API exception middleware. */
export class ApiError extends Error {
  status: number
  code: string
  errors?: Record<string, string[]>
  constructor(status: number, code: string, message: string, errors?: Record<string, string[]>) {
    super(message)
    this.status = status
    this.code = code
    this.errors = errors
  }
}

const TOKEN_KEY = 'imos.auth'
export interface StoredAuth { accessToken: string; refreshToken: string; accessTokenExpiresAt: string }

export const tokenStore = {
  get(): StoredAuth | null {
    try { return JSON.parse(localStorage.getItem(TOKEN_KEY) ?? 'null') } catch { return null }
  },
  set(v: StoredAuth | null) {
    if (v) localStorage.setItem(TOKEN_KEY, JSON.stringify(v)); else localStorage.removeItem(TOKEN_KEY)
  },
}

export const http = axios.create({ baseURL: '/api/v1', timeout: 60000 })

http.interceptors.request.use((config) => {
  const auth = tokenStore.get()
  if (auth?.accessToken) config.headers.Authorization = `Bearer ${auth.accessToken}`
  return config
})

let refreshing: Promise<boolean> | null = null
let onSessionExpired: () => void = () => {}
export const setSessionExpiredHandler = (fn: () => void) => { onSessionExpired = fn }

async function refreshTokens(): Promise<boolean> {
  const auth = tokenStore.get()
  if (!auth?.refreshToken) return false
  try {
    const res = await axios.post('/api/v1/auth/refresh', { refreshToken: auth.refreshToken })
    const d = res.data.data
    tokenStore.set({ accessToken: d.accessToken, refreshToken: d.refreshToken, accessTokenExpiresAt: d.accessTokenExpiresAt })
    return true
  } catch {
    tokenStore.set(null)
    return false
  }
}

http.interceptors.response.use(
  (res) => res,
  async (error: AxiosError<any>) => {
    const original = error.config as AxiosRequestConfig & { _retry?: boolean }
    if (error.response?.status === 401 && original && !original._retry && !String(original.url).includes('/auth/')) {
      original._retry = true
      refreshing ??= refreshTokens().finally(() => { setTimeout(() => (refreshing = null), 0) })
      if (await refreshing) return http(original)
      onSessionExpired()
    }
    let body = error.response?.data
    if (body instanceof Blob) { try { body = JSON.parse(await body.text()) } catch { body = undefined } }
    const message = body?.message ?? (error.code === 'ECONNABORTED' ? 'The request timed out.' : error.response ? `Request failed (${error.response.status}).` : 'Cannot reach the server. Check your connection.')
    return Promise.reject(new ApiError(error.response?.status ?? 0, body?.code ?? 'NETWORK_ERROR', message, body?.errors ?? undefined))
  },
)

/** Unwraps the { success, data } envelope. */
export const api = {
  get: async <T = any>(url: string, params?: any): Promise<T> => (await http.get(url, { params })).data.data,
  post: async <T = any>(url: string, body?: any, params?: any): Promise<T> => (await http.post(url, body ?? {}, { params })).data.data,
  put: async <T = any>(url: string, body?: any): Promise<T> => (await http.put(url, body ?? {})).data.data,
  del: async <T = any>(url: string): Promise<T> => (await http.delete(url)).data.data,
  upload: async <T = any>(url: string, form: FormData): Promise<T> => (await http.post(url, form, { headers: { 'Content-Type': 'multipart/form-data' } })).data.data,
  /** Downloads a binary response and saves it with the server-provided file name. */
  download: async (url: string, opts: { method?: 'get' | 'post'; body?: any; params?: any; fallbackName?: string } = {}) => {
    const res = opts.method === 'post'
      ? await http.post(url, opts.body ?? {}, { params: opts.params, responseType: 'blob' })
      : await http.get(url, { params: opts.params, responseType: 'blob' })
    const cd = res.headers['content-disposition'] as string | undefined
    const match = cd?.match(/filename\*?=(?:UTF-8'')?"?([^";]+)"?/i)
    const name = match ? decodeURIComponent(match[1]) : opts.fallbackName ?? 'download'
    const href = URL.createObjectURL(res.data)
    const a = document.createElement('a')
    a.href = href; a.download = name; document.body.appendChild(a); a.click(); a.remove()
    setTimeout(() => URL.revokeObjectURL(href), 2000)
  },
  /** Fetches a binary and opens it in a new tab (PDF preview / print). */
  openBlob: async (url: string) => {
    const res = await http.get(url, { responseType: 'blob' })
    const href = URL.createObjectURL(res.data)
    window.open(href, '_blank')
  },
}

export interface Paged<T> { items: T[]; total: number; page: number; pageSize: number; totalPages: number }
