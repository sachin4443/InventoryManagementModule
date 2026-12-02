import type { ReactNode } from 'react'

/** Shared Recharts styling bound to the design tokens, so charts follow the light / dark theme automatically. */
export const axisProps = { tick: { fill: 'var(--text-3)', fontSize: 11 }, tickLine: false, axisLine: false } as const
export const gridProps = { stroke: 'var(--border)', strokeDasharray: '3 3', vertical: false } as const
export const tooltipProps = {
  contentStyle: { background: 'var(--surface)', border: '1px solid var(--border)', borderRadius: 8, boxShadow: 'var(--shadow-md)', fontSize: 12, color: 'var(--text)' },
  labelStyle: { color: 'var(--text-2)', fontWeight: 500, marginBottom: 4 },
  itemStyle: { color: 'var(--text)' },
  cursor: { fill: 'var(--surface-3)', stroke: 'var(--border-strong)' },
} as const
export const CHART = ['var(--chart-1)', 'var(--chart-2)', 'var(--chart-3)', 'var(--chart-4)', 'var(--chart-5)']

export function ChartCard({ title, subtitle, legend, children, height = 260, action }: { title: string; subtitle?: string; legend?: [string, string][]; children: ReactNode; height?: number; action?: ReactNode }) {
  return (
    <div className="card h-100">
      <div className="card-header justify-content-between">
        <div><div>{title}</div>{subtitle && <div className="small text-secondary fw-normal">{subtitle}</div>}</div>
        <div className="d-flex align-items-center gap-3">{legend && <div className="chart-legend">{legend.map(([l, c]) => <span key={l}><i style={{ background: c }} />{l}</span>)}</div>}{action}</div>
      </div>
      <div className="card-body pt-3" style={{ height }}>{children}</div>
    </div>
  )
}
