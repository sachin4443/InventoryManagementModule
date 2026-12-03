import { useRef, useState, type ReactNode } from 'react'
import { toast } from '../../utils/notify'
import { Download, Plus, Upload } from 'lucide-react'
import { api } from '../../api/client'
import { useAuth } from '../../contexts/AuthContext'
import { DataTable, type Column } from '../../components/DataTable'
import { DynamicForm, applyServerErrors, type FieldDef } from '../../components/forms'
import { Modal, PageHeader, StatusBadge, useConfirm } from '../../components/ui'

export interface MasterConfig {
  resource: string
  module: string
  title: string
  singular: string
  subtitle?: string
  fields: FieldDef[]
  columns: Column<any>[]
  params?: Record<string, any>
  defaults?: Record<string, any>
  rowActions?: (row: any, reload: () => void) => ReactNode
  modalSize?: 'lg' | 'xl'
  filters?: ReactNode
  /** Extra content shown in the edit modal for existing records (e.g. tabs). */
  detail?: (row: any) => ReactNode
}

export const activeColumn: Column<any> = { key: 'isActive', label: 'Status', render: (r) => <StatusBadge status={r.isActive ? 'Active' : 'Inactive'} /> }

export function MasterPage({ cfg }: { cfg: MasterConfig }) {
  const { can } = useAuth()
  const [edit, setEdit] = useState<any>(null)
  const [key, setKey] = useState(0)
  const confirm = useConfirm()
  const fileRef = useRef<HTMLInputElement>(null)
  const reload = () => setKey((k) => k + 1)

  const openEdit = async (row: any) => {
    try { setEdit(await api.get(`/masters/${cfg.resource}/${row.id}`)) } catch (e) { applyServerErrors(e) }
  }
  const importFile = async (file: File) => {
    const fd = new FormData(); fd.append('file', file)
    try {
      const r = await api.upload<any>(`/masters/${cfg.resource}/import`, fd)
      toast.success(`Imported: ${r.created} created, ${r.updated} updated, ${r.failed} failed`)
      if (r.failed) toast.warn(r.errors.slice(0, 5).map((e: any) => `Row ${e.row}: ${e.error}`).join('\n'))
      reload()
    } catch (e) { applyServerErrors(e) }
  }

  return (
    <>
      <PageHeader title={cfg.title} subtitle={cfg.subtitle} actions={<>
        {can(cfg.module, 'Import') && <><input ref={fileRef} type="file" accept=".csv,.xlsx" hidden onChange={(e) => { if (e.target.files?.[0]) importFile(e.target.files[0]); e.target.value = '' }} />
          <button className="btn btn-outline-secondary btn-sm" onClick={() => fileRef.current?.click()}><Upload size={14} /> Import</button></>}
        {can(cfg.module, 'Export') && <div className="btn-group btn-group-sm">
          <button className="btn btn-outline-secondary" onClick={() => api.download(`/masters/${cfg.resource}/export`, { params: { format: 'xlsx', ...cfg.params } })}><Download size={14} /> Excel</button>
          <button className="btn btn-outline-secondary" onClick={() => api.download(`/masters/${cfg.resource}/export`, { params: { format: 'csv', ...cfg.params } })}>CSV</button>
        </div>}
        {can(cfg.module, 'Add') && <button className="btn btn-primary" onClick={() => setEdit({ isActive: true, ...cfg.defaults })}><Plus size={16} /> New {cfg.singular}</button>}
      </>} />
      <DataTable endpoint={`/masters/${cfg.resource}`} params={cfg.params} columns={cfg.columns} refreshKey={key} filters={cfg.filters}
        onRowClick={can(cfg.module, 'Edit') ? openEdit : undefined}
        actions={(row, rl) => <>
          {cfg.rowActions?.(row, rl)}
          {can(cfg.module, 'Edit') && <button className="btn btn-sm btn-outline-primary" onClick={() => openEdit(row)}>Edit</button>}
          {can(cfg.module, 'Delete') && <button className="btn btn-sm btn-outline-danger" onClick={async () => {
            if (!(await confirm({ message: `Delete this ${cfg.singular.toLowerCase()}? Master records are deactivated and kept for history.`, variant: 'danger', confirmText: 'Delete' })).ok) return
            try { await api.del(`/masters/${cfg.resource}/${row.id}`); toast.success('Deleted'); rl() } catch (e) { applyServerErrors(e) }
          }}>Delete</button>}
        </>} />
      <Modal show={!!edit} title={edit?.id ? `Edit ${cfg.singular}` : `New ${cfg.singular}`} onClose={() => setEdit(null)} size={cfg.modalSize ?? 'lg'}>
        {edit && <>
          <DynamicForm fields={cfg.fields} initial={edit} isEdit={!!edit.id} entityId={edit.id} onCancel={() => setEdit(null)} onSubmit={async (v) => {
            if (edit.id) await api.put(`/masters/${cfg.resource}/${edit.id}`, v); else await api.post(`/masters/${cfg.resource}`, { ...cfg.params, ...v })
            toast.success(`${cfg.singular} saved`); setEdit(null); reload()
          }} />
          {edit.id && cfg.detail && <div className="mt-4 border-top pt-3">{cfg.detail(edit)}</div>}
        </>}
      </Modal>
    </>
  )
}
