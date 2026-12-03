import { toast as base, type Id, type ToastContent, type ToastOptions } from 'react-toastify'

/**
 * Central notification API used by every module (wraps React-Toastify).
 * - Per-type auto-dismiss: success / info 3 s, warning 4 s, error 5 s
 * - Progress bar, pause on hover, manual close (configured on the ToastContainer)
 * - The same message of the same type is never shown twice at the same time
 */
export const TOAST_DURATION = { success: 3000, info: 3000, warning: 4000, error: 5000 } as const

type Kind = keyof typeof TOAST_DURATION

function show(kind: Kind, content: ToastContent, options?: ToastOptions): Id {
  const key = typeof content === 'string' ? `${kind}:${content}` : undefined
  const opts: ToastOptions = { autoClose: TOAST_DURATION[kind], ...options, toastId: options?.toastId ?? key }
  if (opts.toastId !== undefined && base.isActive(opts.toastId)) return opts.toastId
  switch (kind) {
    case 'success': return base.success(content, opts)
    case 'error': return base.error(content, opts)
    case 'warning': return base.warn(content, opts)
    default: return base.info(content, opts)
  }
}

export const toast = {
  success: (c: ToastContent, o?: ToastOptions) => show('success', c, o),
  error: (c: ToastContent, o?: ToastOptions) => show('error', c, o),
  warn: (c: ToastContent, o?: ToastOptions) => show('warning', c, o),
  warning: (c: ToastContent, o?: ToastOptions) => show('warning', c, o),
  info: (c: ToastContent, o?: ToastOptions) => show('info', c, o),
  dismiss: base.dismiss,
  isActive: base.isActive,
}
