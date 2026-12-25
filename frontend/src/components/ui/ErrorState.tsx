import { Button } from './Button'
import { Icon } from './Icon'

interface ErrorStateProps {
  /** What went wrong, in words the player understands. */
  message?: string
  onRetry?: () => void
}

/** Failed section: says what happened and offers a retry, while the rest of the page keeps working. */
export function ErrorState({ message = 'Nie udało się wczytać danych.', onRetry }: ErrorStateProps) {
  return (
    <div
      role="alert"
      className="flex flex-col items-center gap-3 rounded-xl bg-surface-card px-4 py-8 text-center"
    >
      <Icon name="alert" className="h-8 w-8 text-danger-400" />
      <p className="max-w-sm text-sm break-words text-text">{message}</p>
      {onRetry && (
        <Button variant="secondary" onClick={onRetry}>
          Spróbuj ponownie
        </Button>
      )}
    </div>
  )
}
