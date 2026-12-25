import { Link } from 'react-router-dom'
import { buttonBase, variantClasses } from '../../../components/ui/buttonStyles'
import { EmptyState } from '../../../components/ui/EmptyState'

interface AddDemoEmptyStateProps {
  title: string
  description: string
}

/** Single "no data yet" block of the Rozwój page, with the one way to get data: adding a demo to a result. */
export function AddDemoEmptyState({ title, description }: AddDemoEmptyStateProps) {
  return (
    <div className="w-full">
      <EmptyState
        title={title}
        description={description}
        action={
          <Link to="/results" className={`${buttonBase} ${variantClasses.primary} min-h-11 px-4 text-sm`}>
            Dodaj demkę
          </Link>
        }
      />
    </div>
  )
}
