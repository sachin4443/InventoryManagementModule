import { useCallback, useEffect, useState, type ReactNode } from 'react'
import { ChevronDown, ChevronUp, RefreshCw, Search } from 'lucide-react'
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
      <div className="card-body border-bottom d-flex flex-wrap gap-2 align-items-center py-2">
        <div className="input-group input-group-sm" style={{ maxWidth: 320 }}>
          <span className="input-group-text"><Search size={14} /></span>
          <input className="form-control" placeholder={searchPlaceholder} value={search} onChange={(e) => setSearch(e.target.value)} aria-label="Search" />
        </div>
        {filters}
        <div className="ms-auto d-flex gap-2 flex-wrap">
          {toolbar}
          <button className="btn btn-sm btn-outline-secondary" onClick={load} title="Refresh" aria-label="Refresh"><RefreshCw size={14} /></button>
        </div>
      </div>
      {error ? <div className="p-3"><ErrorState message={error} onRetry={load} /></div> : loading && !data ? <Skeleton rows={6} /> : (
        <div className="table-responsive">
          <table className="table table-hover mb-0 table-cards">
            <thead>
              <tr>
                {columns.map((c) => (
                  <th key={c.key} className={`${c.className ?? ''} ${c.sortable ? 'th-sort' : ''}`} onClick={() => toggleSort(c)}>
                    {c.label}{sort.key === c.key && (sort.desc ? <ChevronDown size={12} /> : <ChevronUp size={12} />)}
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
        <div className="card-footer d-flex flex-wrap align-items-center gap-2 small">
          <span className="text-secondary">{(data.page - 1) * data.pageSize + 1}–{Math.min(data.page * data.pageSize, data.total)} of {data.total}</span>
          <select className="form-select form-select-sm w-auto" value={size} onChange={(e) => { setSize(Number(e.target.value)); setPage(1) }} aria-label="Page size">
            {[10, 20, 50, 100].map((n) => <option key={n} value={n}>{n} / page</option>)}
          </select>
          <div className="ms-auto btn-group btn-group-sm">
            <button className="btn btn-outline-secondary" disabled={page <= 1} onClick={() => setPage((p) => p - 1)}>Prev</button>
            <span className="btn btn-outline-secondary disabled">{data.page} / {Math.max(1, data.totalPages)}</span>
            <button className="btn btn-outline-secondary" disabled={page >= data.totalPages} onClick={() => setPage((p) => p + 1)}>Next</button>
          </div>
        </div>
      )}
    </div>
  )
}
