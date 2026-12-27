import { Button } from './Button'

interface PagerProps {
  /** Zero-based index of the shown page. */
  page: number
  pageCount: number
  onChange: (page: number) => void
  disabled?: boolean
  /** Accessible name of the navigation. */
  label: string
}

/** Previous/next switch between the pages of a long list. */
export function Pager({ page, pageCount, onChange, disabled = false, label }: PagerProps) {
  return (
    <nav aria-label={label} className="flex items-center justify-between gap-2">
      <Button
        variant="secondary"
        size="sm"
        disabled={disabled || page === 0}
        onClick={() => onChange(page - 1)}
      >
        Poprzednia
      </Button>
      <span aria-live="polite" className="text-sm text-text-muted">
        Strona {page + 1} z {pageCount}
      </span>
      <Button
        variant="secondary"
        size="sm"
        disabled={disabled || page >= pageCount - 1}
        onClick={() => onChange(page + 1)}
      >
        Następna
      </Button>
    </nav>
  )
}
