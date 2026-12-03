import { useEffect, useMemo, useRef, useState, type ReactNode } from 'react'
import { useForm, Controller, type UseFormSetError } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { z } from 'zod'
import AsyncSelect from 'react-select/async'
import Select from 'react-select'
import { toast } from '../utils/notify'
import { Upload } from 'lucide-react'
import { api, ApiError } from '../api/client'
import { toInputDate } from '../utils/format'

export interface FieldDef {
  name: string
  label: string
  type?: 'text' | 'number' | 'email' | 'textarea' | 'select' | 'checkbox' | 'date' | 'color' | 'entity' | 'password' | 'image' | 'url'
  options?: { value: string | number; label: string }[]
  /** Master resource for entity fields (e.g. "categories") or a custom endpoint starting with "/". */
  resource?: string
  labelKey?: string
  required?: boolean
  min?: number
  max?: number
  pattern?: RegExp
  patternMessage?: string
  col?: number
  help?: string
  placeholder?: string
  entityType?: string
  readOnlyOnEdit?: boolean
  section?: string
  params?: Record<string, any>
}

/** Builds a Zod schema from field definitions so forms validate consistently on the client (server validates again). */
export function buildSchema(fields: FieldDef[]) {
  const shape: Record<string, z.ZodTypeAny> = {}
  for (const f of fields) {
    let s: z.ZodTypeAny
    switch (f.type) {
      case 'number': {
        let n = z.coerce.number({ message: `${f.label} must be a number` })
        if (f.min !== undefined) n = n.min(f.min, `${f.label} must be ≥ ${f.min}`)
        if (f.max !== undefined) n = n.max(f.max, `${f.label} must be ≤ ${f.max}`)
        s = f.required ? n : z.union([n, z.literal('').transform(() => undefined), z.null(), z.undefined()])
        break
      }
      case 'checkbox': s = z.boolean().optional(); break
      case 'email': s = f.required ? z.string().trim().email('Enter a valid email') : z.string().trim().email('Enter a valid email').or(z.literal('')).nullish(); break
      default: {
        let t = z.string().trim()
        if (f.required) t = t.min(1, `${f.label} is required`)
        let checked: z.ZodTypeAny = t
        if (f.pattern) { const re = f.pattern; checked = t.refine((v) => v === '' || re.test(v), f.patternMessage ?? `Invalid ${f.label}`) }
        // Normalise null / numbers (e.g. select values) to strings before validating.
        s = z.preprocess((v) => (v === null || v === undefined ? '' : typeof v === 'number' || typeof v === 'boolean' ? String(v) : v), checked)
      }
    }
    shape[f.name] = s
  }
  return z.object(shape).passthrough()
}

export function applyServerErrors(e: unknown, setError?: UseFormSetError<any>) {
  if (e instanceof ApiError) {
    if (e.errors && setError) for (const [k, v] of Object.entries(e.errors)) setError(k as any, { message: v.join(' ') })
    toast.error(e.message)
  } else toast.error((e as Error)?.message ?? 'Something went wrong')
}

export function EntitySelect({ resource, value, onChange, labelKey = 'name', placeholder = 'Select…', isClearable = true, params, isDisabled, getLabel, inputId }: {
  resource: string; value?: string | null; onChange: (id: string | null, row?: any) => void; labelKey?: string; placeholder?: string
  isClearable?: boolean; params?: Record<string, any>; isDisabled?: boolean; getLabel?: (row: any) => string; inputId?: string
}) {
  const endpoint = resource.startsWith('/') ? resource : `/masters/${resource}`
  const label = (r: any) => (getLabel ? getLabel(r) : r[labelKey] ?? r.name ?? r.fullName ?? r.code ?? r.id) + (r.code && labelKey === 'name' && !getLabel ? ` (${r.code})` : '')
  const [selected, setSelected] = useState<{ value: string; label: string; row?: any } | null>(null)
  const paramsKey = JSON.stringify(params ?? {})

  useEffect(() => {
    if (!value) { setSelected(null); return }
    if (selected?.value === value) return
    let cancelled = false
    const load = resource.startsWith('/')
      ? api.get<any>(endpoint, { pageSize: 500, ...params }).then((r) => (Array.isArray(r) ? r : r.items).find((x: any) => x.id === value))
      : api.get<any>(`${endpoint}/${value}`)
    load.then((r) => { if (!cancelled && r) setSelected({ value: r.id, label: label(r), row: r }) }).catch(() => {})
    return () => { cancelled = true }
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [value, endpoint])

  const loadOptions = async (input: string) => {
    const res = await api.get<any>(endpoint, { search: input || undefined, pageSize: 50, isActive: resource.startsWith('/') ? undefined : undefined, ...JSON.parse(paramsKey) })
    const items = Array.isArray(res) ? res : res.items
    return items.filter((r: any) => !input || !Array.isArray(res) || label(r).toLowerCase().includes(input.toLowerCase())).map((r: any) => ({ value: r.id, label: label(r), row: r }))
  }

  return (
    <AsyncSelect key={paramsKey} inputId={inputId} classNamePrefix="react-select" cacheOptions={false} defaultOptions loadOptions={loadOptions} value={selected} isClearable={isClearable}
      isDisabled={isDisabled} placeholder={placeholder} menuPortalTarget={document.body} styles={{ menuPortal: (b) => ({ ...b, zIndex: 2000 }) }}
      onChange={(o: any) => { setSelected(o); onChange(o?.value ?? null, o?.row) }} />
  )
}

export function ImageUpload({ value, onChange, entityType, entityId }: { value?: string | null; onChange: (url: string | null) => void; entityType: string; entityId?: string }) {
  const ref = useRef<HTMLInputElement>(null)
  const [busy, setBusy] = useState(false)
  const upload = async (file: File) => {
    const fd = new FormData()
    fd.append('file', file); fd.append('entityType', entityType)
    if (entityId) fd.append('entityId', entityId)
    setBusy(true)
    try { const r = await api.upload<any>('/files', fd); onChange(r.url); toast.success('Uploaded') } catch (e) { applyServerErrors(e) } finally { setBusy(false) }
  }
  return (
    <div className="d-flex align-items-center gap-2">
      {value ? <img src={value} alt="" style={{ height: 44, maxWidth: 120, objectFit: 'contain' }} className="border rounded bg-white" /> : <div className="border rounded bg-body-secondary" style={{ width: 44, height: 44 }} />}
      <input ref={ref} type="file" accept="image/png,image/jpeg,image/gif,image/webp,image/x-icon" hidden onChange={(e) => e.target.files?.[0] && upload(e.target.files[0])} />
      <button type="button" className="btn btn-sm btn-outline-secondary" disabled={busy} onClick={() => ref.current?.click()}><Upload size={14} /> {busy ? 'Uploading…' : 'Upload'}</button>
      {value && <button type="button" className="btn btn-sm btn-link text-danger" onClick={() => onChange(null)}>Remove</button>}
    </div>
  )
}

export function FieldControl({ f, control, register, error, isEdit, entityId }: { f: FieldDef; control: any; register: any; error?: string; isEdit?: boolean; entityId?: string }) {
  const id = `f-${f.name}`
  const disabled = isEdit && f.readOnlyOnEdit
  let input: ReactNode
  switch (f.type) {
    case 'textarea': input = <textarea id={id} className={`form-control ${error ? 'is-invalid' : ''}`} rows={3} placeholder={f.placeholder} {...register(f.name)} />; break
    case 'checkbox': input = <div className="form-check form-switch mt-1"><input id={id} type="checkbox" className="form-check-input" {...register(f.name)} /><label className="form-check-label" htmlFor={id}>{f.label}</label></div>; break
    case 'select': input = (
      <select id={id} className={`form-select ${error ? 'is-invalid' : ''}`} {...register(f.name)} disabled={disabled}>
        {!f.required && <option value="">—</option>}
        {f.options?.map((o) => <option key={o.value} value={o.value}>{o.label}</option>)}
      </select>); break
    case 'entity': input = <Controller control={control} name={f.name} render={({ field }) => <EntitySelect inputId={id} resource={f.resource!} labelKey={f.labelKey} value={field.value} params={f.params} onChange={(v) => field.onChange(v)} isDisabled={disabled} />} />; break
    case 'image': input = <Controller control={control} name={f.name} render={({ field }) => <ImageUpload value={field.value} onChange={field.onChange} entityType={f.entityType ?? 'ProductImage'} entityId={entityId} />} />; break
    case 'color': input = <input id={id} type="color" className="form-control form-control-color" {...register(f.name)} />; break
    default: input = <input id={id} type={f.type === 'url' ? 'url' : f.type ?? 'text'} step={f.type === 'number' ? 'any' : undefined} className={`form-control ${error ? 'is-invalid' : ''}`} placeholder={f.placeholder} disabled={disabled} {...register(f.name)} />
  }
  return (
    <div className={`col-12 col-md-${f.col ?? 6}`}>
      {f.type !== 'checkbox' && <label className="form-label" htmlFor={id}>{f.label}{f.required && <span className="text-danger"> *</span>}</label>}
      {input}
      {error && <div className="invalid-feedback d-block">{error}</div>}
      {f.help && <div className="form-text">{f.help}</div>}
    </div>
  )
}

/** Generic form driven by field definitions (react-hook-form + zod). */
export function DynamicForm({ fields, initial, onSubmit, submitLabel = 'Save', onCancel, isEdit, entityId, extra }: {
  fields: FieldDef[]; initial?: Record<string, any>; onSubmit: (values: any) => Promise<void>; submitLabel?: string; onCancel?: () => void
  isEdit?: boolean; entityId?: string; extra?: ReactNode
}) {
  const schema = useMemo(() => buildSchema(fields), [fields])
  const defaults = useMemo(() => {
    const d: Record<string, any> = {}
    for (const f of fields) {
      const v = initial?.[f.name]
      d[f.name] = f.type === 'date' ? toInputDate(v) : f.type === 'checkbox' ? Boolean(v ?? false) : v ?? (f.type === 'select' && f.required ? f.options?.[0]?.value ?? '' : f.type === 'color' ? '#2563eb' : '')
    }
    return d
  }, [fields, initial])
  const { register, control, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm({ resolver: zodResolver(schema as any), defaultValues: defaults })
  const submit = handleSubmit(async (values: any) => {
    const clean: Record<string, any> = {}
    for (const f of fields) {
      let v = values[f.name]
      if (v === '' || v === undefined) v = null
      if (f.type === 'number' && v !== null) v = Number(v)
      if (f.type === 'date' && v) v = new Date(v).toISOString()
      clean[f.name] = v
    }
    try { await onSubmit(clean) } catch (e) { applyServerErrors(e, setError) }
  })
  const sections = [...new Set(fields.map((f) => f.section ?? ''))]
  return (
    <form onSubmit={submit} noValidate>
      {sections.map((s) => (
        <div key={s} className="mb-2">
          {s && <h6 className="text-secondary text-uppercase small fw-bold mt-2 mb-2">{s}</h6>}
          <div className="row g-3">
            {fields.filter((f) => (f.section ?? '') === s).map((f) => (
              <FieldControl key={f.name} f={f} control={control} register={register} error={(errors as any)[f.name]?.message} isEdit={isEdit} entityId={entityId} />
            ))}
          </div>
        </div>
      ))}
      {extra}
      <div className="d-flex gap-2 justify-content-end mt-4">
        {onCancel && <button type="button" className="btn btn-light" onClick={onCancel}>Cancel</button>}
        <button type="submit" className="btn btn-primary" disabled={isSubmitting}>{isSubmitting ? 'Saving…' : submitLabel}</button>
      </div>
    </form>
  )
}

export function SimpleSelect<T extends string | number>({ value, options, onChange, placeholder, isMulti }: { value: T | T[] | null; options: { value: T; label: string }[]; onChange: (v: any) => void; placeholder?: string; isMulti?: boolean }) {
  const sel = isMulti ? options.filter((o) => (value as T[] | null)?.includes(o.value)) : options.find((o) => o.value === value) ?? null
  return <Select classNamePrefix="react-select" isMulti={isMulti} options={options} value={sel as any} placeholder={placeholder} menuPortalTarget={document.body} styles={{ menuPortal: (b) => ({ ...b, zIndex: 2000 }) }}
    onChange={(o: any) => onChange(isMulti ? (o as any[]).map((x) => x.value) : o?.value ?? null)} isClearable />
}
