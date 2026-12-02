import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { ChevronDown, ChevronLeft, ChevronRight, ChevronUp, RefreshCw, Search } from 'lucide-react'
import { api, type Paged } from '../api/client'
import { EmptyState, ErrorState, Skeleton, useDebounced } from './ui'

export interface Column<T> {
  key: string
  label: string
  render?: (row: T) => ReactNode
  sortable?: boolean
  className?: string
  hideOnMobile?: boolean
}

interface Props<T> {
  endpoint: string
  columns: Column<T>[]
  params?: Record<string, any>
  actions?: (row: T, reload: () => void) => ReactNode
  toolbar?: ReactNode
  filters?: ReactNode
  searchPlaceholder?: string
  refreshKey?: number
  onRowClick?: (row: T) => void
  defaultSort?: string
  pageSize?: number
  emptyMessage?: ReactNode
  /** For endpoints returning a plain array instead of a paged result. */
  clientSide?: boolean
}

/** Server-side paginated, searchable, sortable table with mobile card layout. */
export function DataTable<T extends Record<string, any>>({ endpoint, columns, params, actions, toolbar, filters, searchPlaceholder = 'Search…', refreshKey = 0, onRowClick, defaultSort, pageSize = 20, emptyMessage, clientSide }: Props<T>) {
  const [data, setData] = useState<Paged<T> | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [loading, setLoading] = useState(true)
  const [page, setPage] = useState(1)
  const [size, setSize] = useState(pageSize)
  const [search, setSearch] = useState('')
  const [sort, setSort] = useState<{ key?: string; desc: boolean }>({ key: defaultSort, desc: false })
  const term = useDebounced(search)
  const paramsKey = JSON.stringify(params ?? {})

  const load = useCallback(async () => {
    setLoading(true)
    setError(null)
    try {
      const res = await api.get<any>(endpoint, { page, pageSize: size, search: term || undefined, sort: sort.key, desc: sort.desc, ...JSON.parse(paramsKey) })
      if (Array.isArray(res)) {
        const filtered = term ? res.filter((r) => JSON.stringify(r).toLowerCase().includes(term.toLowerCase())) : res
        setData({ items: filtered.slice((page - 1) * size, page * size), total: filtered.length, page, pageSize: size, totalPages: Math.ceil(filtered.length / size) })
      } else setData(res)
    } catch (e: any) {
      setError(e.message)
    } finally {
      setLoading(false)
    }
  }, [endpoint, page, size, term, sort, paramsKey])

  useEffect(() => { load() }, [load, refreshKey])
  useEffect(() => { setPage(1) }, [term, paramsKey])

  const toggleSort = (c: Column<T>) => {
    if (!c.sortable || clientSide) return
    setSort((s) => ({ key: c.key, desc: s.key === c.key ? !s.desc : false }))
  }

  return (
    <div className="card">
      <div className="dt-toolbar">
        <div className="search-input">
          <Search size={14} />
          <input className="form-control form-control-sm" placeholder={searchPlaceholder} value={search} onChange={(e) => setSearch(e.target.value)} aria-label="Search" />
        </div>
        {filters}
        <div className="ms-auto d-flex gap-2 flex-wrap align-items-center">
          {toolbar}
          <button className="btn btn-sm btn-outline-secondary btn-icon" onClick={load} title="Refresh" aria-label="Refresh"><RefreshCw size={14} className={loading ? 'spin' : ''} /></button>
        </div>
      </div>
      {error ? <div className="p-3"><ErrorState message={error} onRetry={load} /></div> : loading && !data ? <div className="p-2"><Skeleton rows={6} /></div> : (
        <div className="table-responsive">
          <table className="table table-hover mb-0 table-cards">
            <thead>
              <tr>
                {columns.map((c) => (
                  <th key={c.key} className={`${c.className ?? ''} ${c.sortable ? 'th-sort' : ''}`} onClick={() => toggleSort(c)}>
                    <span className="d-inline-flex align-items-center gap-1">{c.label}{sort.key === c.key && (sort.desc ? <ChevronDown size={12} /> : <ChevronUp size={12} />)}</span>
                  </th>
                ))}
                {actions && <th className="text-end">Actions</th>}
              </tr>
            </thead>
            <tbody style={{ opacity: loading ? 0.6 : 1 }}>
              {data?.items.length === 0 && <tr><td colSpan={columns.length + 1}><EmptyState message={emptyMessage ?? (term ? 'No records match your search.' : 'No records yet.')} /></td></tr>}
              {data?.items.map((row, i) => (
                <tr key={row.id ?? i} className={onRowClick ? 'cursor-pointer' : ''} onClick={() => onRowClick?.(row)}>
                  {columns.map((c) => (
                    <td key={c.key} data-label={c.label} className={`${c.className ?? ''} ${c.hideOnMobile ? 'd-none d-md-table-cell' : ''}`}>
                      {c.render ? c.render(row) : (row[c.key] ?? '')}
                    </td>
                  ))}
                  {actions && <td className="text-end actions-cell" onClick={(e) => e.stopPropagation()}><div className="d-inline-flex gap-1 flex-wrap justify-content-end">{actions(row, load)}</div></td>}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {data && data.total > 0 && (
        <div className="dt-footer">
          <span>Showing <b className="text-body">{(data.page - 1) * data.pageSize + 1}–{Math.min(data.page * data.pageSize, data.total)}</b> of <b className="text-body">{data.total}</b></span>
          <select className="form-select form-select-sm w-auto" value={size} onChange={(e) => { setSize(Number(e.target.value)); setPage(1) }} aria-label="Page size">
            {[10, 20, 50, 100].map((n) => <option key={n} value={n}>{n} / page</option>)}
          </select>
          <div className="ms-auto pager">
            <button className="btn btn-sm btn-outline-secondary btn-icon" disabled={page <= 1} onClick={() => setPage((p) => p - 1)} aria-label="Previous page"><ChevronLeft size={14} /></button>
            {pages(data.page, Math.max(1, data.totalPages)).map((p, i) => p === 0
              ? <span key={`e${i}`} className="px-1 text-secondary">…</span>
              : <button key={p} className={`btn btn-sm ${p === data.page ? 'page-current' : 'btn-ghost'}`} onClick={() => setPage(p)}>{p}</button>)}
            <button className="btn btn-sm btn-outline-secondary btn-icon" disabled={page >= data.totalPages} onClick={() => setPage((p) => p + 1)} aria-label="Next page"><ChevronRight size={14} /></button>
          </div>
        </div>
      )}
    </div>
  )
}

/** Compact page list: 1 … 4 5 6 … 20 (0 = ellipsis). */
function pages(current: number, total: number): number[] {
  if (total <= 7) return Array.from({ length: total }, (_, i) => i + 1)
  const set = new Set([1, total, current - 1, current, current + 1].filter((p) => p >= 1 && p <= total))
  const sorted = [...set].sort((a, b) => a - b)
  const out: number[] = []
  sorted.forEach((p, i) => { if (i > 0 && p - sorted[i - 1] > 1) out.push(0); out.push(p) })
  return out
}
