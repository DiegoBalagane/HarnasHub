import { Link } from 'react-router-dom'
import { buttonBase, variantClasses } from '../../../components/ui/buttonStyles'
import { EmptyState } from '../../../components/ui/EmptyState'
import { useIsCoachOrManager } from '../../auth/hooks/useIsCoachOrManager'

interface AddDemoEmptyStateProps {
  title: string
  description: string
}

/** Single "no data yet" block of the Rozwój page. Data comes from demos, which only the coach or a Manager can add,
 * so only they get the button. */
export function AddDemoEmptyState({ title, description }: AddDemoEmptyStateProps) {
  const canAddDemo = useIsCoachOrManager()

  return (
    <div className="w-full">
      <EmptyState
        title={title}
        description={canAddDemo ? description : `${description} Demki dodaje trener lub manager.`}
        action={
          canAddDemo && (
            <Link to="/results" className={`${buttonBase} ${variantClasses.primary} min-h-11 px-4 text-sm`}>
              Dodaj demkę
            </Link>
          )
        }
      />
    </div>
  )
}
