import { memo, useState } from 'react'
import { Button } from '../../../components/ui/Button'
import type { TeamInfoEntry } from '../../../services/teamInfoApi'
import { classifyValue, containsPassword } from '../entryValue'
import { buttonBase, variantClasses } from '../../../components/ui/buttonStyles'
import { Menu } from '../../../components/ui/Menu'

const FEEDBACK_MS = 1500
const SECRET_MASK = '••••••'

interface TeamInfoEntryRowProps {
  entry: TeamInfoEntry
  /** Coach/Manager: shows edit, delete and reorder controls. */
  canManage: boolean
  isFirst: boolean
  isLast: boolean
  onMoveUp: (entry: TeamInfoEntry) => void
  onMoveDown: (entry: TeamInfoEntry) => void
  onEdit: (entry: TeamInfoEntry) => void
  onDelete: (entry: TeamInfoEntry) => void
}

/** One info entry: title, value (link / connect button / monospace block / masked secret) with copy and management controls. */
export const TeamInfoEntryRow = memo(function TeamInfoEntryRow({
  entry,
  canManage,
  isFirst,
  isLast,
  onMoveUp,
  onMoveDown,
  onEdit,
  onDelete,
}: TeamInfoEntryRowProps) {
  const [isRevealed, setIsRevealed] = useState(false)
  const [copyState, setCopyState] = useState<'idle' | 'copied' | 'failed'>('idle')
  const isSecret = entry.isSecret || containsPassword(entry.value)
  const isMasked = isSecret && !isRevealed
  const kind = classifyValue(entry.value)

  async function handleCopy() {
    try {
      await navigator.clipboard.writeText(entry.value)
      setCopyState('copied')
    } catch {
      setCopyState('failed')
    }
    setTimeout(() => setCopyState('idle'), FEEDBACK_MS)
  }

  return (
    <div className="flex flex-col gap-2 rounded-lg bg-surface-raised p-3">
      <div className="flex items-center justify-between gap-2">
        <h3 className="min-w-0 font-medium">{entry.title}</h3>
        {canManage && (
          <Menu
            label={`Więcej: ${entry.title}`}
            items={[
              {
                label: 'Przenieś wyżej',
                icon: 'arrowUp',
                disabled: isFirst,
                onSelect: () => onMoveUp(entry),
              },
              {
                label: 'Przenieś niżej',
                icon: 'arrowDown',
                disabled: isLast,
                onSelect: () => onMoveDown(entry),
              },
              { label: 'Edytuj', icon: 'edit', onSelect: () => onEdit(entry) },
              { label: 'Usuń', icon: 'trash', danger: true, onSelect: () => onDelete(entry) },
            ]}
          />
        )}
      </div>

      {isMasked ? (
        <p className="font-mono text-sm tracking-widest text-text-muted" aria-label="Wartość ukryta">
          {SECRET_MASK}
        </p>
      ) : kind.type === 'code' ? (
        <pre className="max-h-64 overflow-auto rounded-md bg-surface-card p-3 font-mono text-xs whitespace-pre-wrap text-text">
          {kind.text}
        </pre>
      ) : kind.type === 'link' ? (
        <a
          href={kind.href}
          target="_blank"
          rel="noopener noreferrer"
          className="text-sm break-all text-primary-400 hover:underline"
        >
          {entry.value}
        </a>
      ) : (
        <p className="font-mono text-sm break-all text-text">{entry.value}</p>
      )}

      <div className="flex flex-wrap items-center gap-2">
        {kind.type === 'connect' && !isMasked && (
          <a href={kind.href} className={`${buttonBase} ${variantClasses.primary} min-h-11 px-4 text-sm`}>
            Połącz
          </a>
        )}
        <Button variant="secondary" onClick={handleCopy}>
          {copyState === 'copied' ? 'Skopiowano' : copyState === 'failed' ? 'Nie udało się' : 'Kopiuj'}
        </Button>
        {isSecret && (
          <Button variant="ghost" onClick={() => setIsRevealed((current) => !current)}>
            {isRevealed ? 'Ukryj' : 'Pokaż'}
          </Button>
        )}
      </div>
    </div>
  )
})
