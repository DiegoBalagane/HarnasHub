import { Link } from 'react-router-dom'
import { EmptyState } from '../../components/ui/EmptyState'

/** Shown for any unknown address. */
export function NotFoundPage() {
  return (
    <EmptyState
      icon="alert"
      title="Nie ma takiej strony"
      description="Adres jest błędny albo strona została przeniesiona."
      action={
        <Link
          to="/dashboard"
          className="inline-flex min-h-11 items-center rounded-lg bg-primary-500 px-4 text-sm font-medium text-primary-950 hover:bg-primary-400"
        >
          Wróć na stronę główną
        </Link>
      }
    />
  )
}
