import { memo } from 'react'

/** A failed load with its message and a button that asks again. */
export const LoadError = memo(function LoadError({
  message,
  onRetry,
}: {
  message: string
  onRetry: () => void
}) {
  return (
    <div role="alert" className="flex flex-wrap items-center gap-2 text-sm text-danger-400">
      <p>{message}</p>
      <button
        type="button"
        onClick={onRetry}
        className="rounded-md border border-surface-border px-3 py-1.5 text-text-muted hover:border-control-border"
      >
        Spróbuj ponownie
      </button>
    </div>
  )
})
