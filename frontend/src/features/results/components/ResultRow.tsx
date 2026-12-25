import { memo, useState } from 'react'
import { confirmAction } from '../../../components/confirmAction'
import { Modal } from '../../../components/Modal'
import { ListRow } from '../../../components/ui/Card'
import { Menu, type MenuItem } from '../../../components/ui/Menu'
import type { MatchResult } from '../../../services/resultsApi'
import { opponentProfilePath } from '../../opponents/paths'
import { useDeleteResult } from '../hooks/useResults'
import { scoreOutcomeLabel, scoreToneClass } from '../scoreTone'
import { EditResultForm } from './EditResultForm'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { day: 'numeric', month: 'short' })
const fullDateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

interface ResultRowProps {
  result: MatchResult
  canManage: boolean
}

/** One match as a single clickable row; the rest of the actions sit under "…". */
export const ResultRow = memo(function ResultRow({ result, canManage }: ResultRowProps) {
  const deleteResult = useDeleteResult()
  const [isEditing, setIsEditing] = useState(false)
  const playedAt = new Date(result.playedAtUtc)

  async function handleDelete() {
    const confirmed = await confirmAction({
      title: 'Usunąć wynik?',
      message: `Wynik meczu vs ${result.opponent} zniknie. Tej operacji nie można cofnąć.`,
    })
    if (confirmed) deleteResult.mutate(result.id)
  }

  const items: MenuItem[] = [
    { label: 'Profil przeciwnika', icon: 'opponents', to: opponentProfilePath(result.opponent) },
  ]
  if (canManage) {
    items.push(
      { label: 'Edytuj wynik', icon: 'edit', onSelect: () => setIsEditing(true) },
      {
        label: 'Usuń wynik',
        icon: 'trash',
        danger: true,
        disabled: deleteResult.isPending,
        onSelect: () => void handleDelete(),
      },
    )
  }

  return (
    <li className="min-w-0 rounded-xl bg-surface-card py-1 pr-1 pl-1">
      <ListRow
        to={`/results/${result.id}`}
        title={`vs ${result.opponent}`}
        description={[result.mapName, result.notes].filter(Boolean).join(' · ') || undefined}
        trailing={
          <span className="flex shrink-0 flex-col items-end gap-1">
            <span
              className={`flex items-baseline gap-2 whitespace-nowrap ${scoreToneClass(result.ourScore, result.opponentScore)}`}
            >
              <span className="text-xs font-semibold">
                {scoreOutcomeLabel(result.ourScore, result.opponentScore)}
              </span>
              <span className="score">
                {result.ourScore}:{result.opponentScore}
              </span>
            </span>
            <time
              dateTime={result.playedAtUtc}
              title={fullDateFormatter.format(playedAt)}
              className="text-xs whitespace-nowrap text-text-subtle"
            >
              {dateFormatter.format(playedAt)}
            </time>
          </span>
        }
        actions={<Menu label={`Akcje meczu vs ${result.opponent}`} items={items} />}
      />

      {isEditing && (
        <Modal title="Edytuj wynik" onClose={() => setIsEditing(false)}>
          <EditResultForm result={result} onClose={() => setIsEditing(false)} />
        </Modal>
      )}
    </li>
  )
})
