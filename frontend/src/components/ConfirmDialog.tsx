import { useId, useRef } from 'react'
import { Button } from './ui/Button'
import { useDialog } from './useDialog'
import { useExitClose } from './useExitClose'

interface ConfirmDialogProps {
  title: string
  message: React.ReactNode
  confirmLabel: string
  cancelLabel?: string
  isConfirming?: boolean
  /** Button text while the action runs. */
  confirmingLabel?: string
  isDanger?: boolean
  onConfirm: () => void
  onCancel: () => void
}

/** Modal that blocks the page until the user explicitly confirms or cancels a destructive action. */
export function ConfirmDialog({
  title,
  message,
  confirmLabel,
  cancelLabel = 'Anuluj',
  isConfirming = false,
  confirmingLabel = 'Usuwanie…',
  isDanger = true,
  onConfirm,
  onCancel,
}: ConfirmDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const panelRef = useRef<HTMLDivElement>(null)
  const titleId = useId()
  const cancel = useExitClose(panelRef, onCancel, () => ({ opacity: 0 }))
  useDialog(dialogRef, cancel)

  return (
    <dialog ref={dialogRef} className="overlay" role="alertdialog" aria-labelledby={titleId}>
      <div
        role="presentation"
        className="flex h-full items-center justify-center overflow-y-auto p-4"
        onClick={cancel}
      >
        <div
          ref={panelRef}
          data-dialog-panel
          tabIndex={-1}
          onClick={(event) => event.stopPropagation()}
          className="anim-pop my-auto w-full max-w-sm rounded-xl bg-surface-card p-5 shadow-layer outline-none"
        >
          <h2 id={titleId} className="text-lg font-semibold break-words text-text">
            {title}
          </h2>
          <div className="mt-2 text-sm break-words text-text-muted">{message}</div>

          <div className="mt-5 flex flex-wrap justify-end gap-2">
            <Button variant="secondary" onClick={cancel} disabled={isConfirming}>
              {cancelLabel}
            </Button>
            <Button variant={isDanger ? 'danger' : 'primary'} onClick={onConfirm} disabled={isConfirming}>
              {isConfirming ? confirmingLabel : confirmLabel}
            </Button>
          </div>
        </div>
      </div>
    </dialog>
  )
}
