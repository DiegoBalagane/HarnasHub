import { memo } from 'react'
import { Button } from '../../../components/ui/Button'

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
      <Button variant="secondary" size="sm" onClick={onRetry}>
        Spróbuj ponownie
      </Button>
    </div>
  )
})
