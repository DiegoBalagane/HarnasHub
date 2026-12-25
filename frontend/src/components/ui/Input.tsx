import type { InputHTMLAttributes, Ref, SelectHTMLAttributes, TextareaHTMLAttributes } from 'react'

const controlClass =
  'w-full min-w-0 rounded-lg border border-control-border bg-surface-raised px-3 text-base text-text placeholder:text-text-muted disabled:opacity-50 aria-invalid:border-danger-400 lg:text-sm'

/** Single-line text field (44px); wrap it in {@link Field} for a label. */
export function Input({
  className = '',
  ...rest
}: InputHTMLAttributes<HTMLInputElement> & { ref?: Ref<HTMLInputElement> }) {
  return <input className={`${controlClass} min-h-11 ${className}`} {...rest} />
}

/** Multi-line text field; wrap it in {@link Field} for a label. */
export function Textarea({
  className = '',
  ...rest
}: TextareaHTMLAttributes<HTMLTextAreaElement> & { ref?: Ref<HTMLTextAreaElement> }) {
  return <textarea className={`${controlClass} min-h-24 py-2 ${className}`} {...rest} />
}

/** Native select (44px); wrap it in {@link Field} for a label. */
export function Select({
  className = '',
  ...rest
}: SelectHTMLAttributes<HTMLSelectElement> & { ref?: Ref<HTMLSelectElement> }) {
  return <select className={`${controlClass} min-h-11 ${className}`} {...rest} />
}
