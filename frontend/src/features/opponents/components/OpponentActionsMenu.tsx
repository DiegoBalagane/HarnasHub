import { useState } from 'react'
import { useHideOpponent, useUnhideOpponent } from '../hooks/useOpponents'
import { DeleteOpponentDialog } from './DeleteOpponentDialog'
import { RenameOpponentDialog } from './RenameOpponentDialog'
import { Menu, type MenuItem } from '../../../components/ui/Menu'

interface OpponentActionsMenuProps {
  name: string
  isHidden?: boolean
  /** Positioning classes of the wrapper; relative by default. */
  className?: string
  /** After a rename/merge, with the new name. */
  onRenamed?: (newName: string) => void
  /** After the opponent was deleted or hidden, i.e. it has left the visible list. */
  onGone?: () => void
}

/** "⋯" menu (Coach/Manager): rename/merge, hide/restore and delete an opponent, each with its confirmation. */
export function OpponentActionsMenu({
  name,
  isHidden = false,
  className = 'relative',
  onRenamed,
  onGone,
}: OpponentActionsMenuProps) {
  const [dialog, setDialog] = useState<'rename' | 'delete' | null>(null)
  const hide = useHideOpponent()
  const unhide = useUnhideOpponent()

  const items: MenuItem[] = [
    { label: 'Zmień nazwę / scal', onSelect: () => setDialog('rename') },
    isHidden
      ? { label: 'Przywróć', onSelect: () => unhide.mutate(name) }
      : { label: 'Ukryj', onSelect: () => hide.mutate(name, { onSuccess: () => onGone?.() }) },
    { label: 'Usuń', danger: true, onSelect: () => setDialog('delete') },
  ]

  return (
    <div className={className}>
      <Menu label={`Akcje przeciwnika ${name}`} items={items} />

      {dialog === 'rename' && (
        <RenameOpponentDialog
          name={name}
          onClose={() => setDialog(null)}
          onRenamed={(newName) => {
            setDialog(null)
            onRenamed?.(newName)
          }}
        />
      )}
      {dialog === 'delete' && (
        <DeleteOpponentDialog
          name={name}
          onCancel={() => setDialog(null)}
          onDeleted={() => {
            setDialog(null)
            onGone?.()
          }}
        />
      )}
    </div>
  )
}
