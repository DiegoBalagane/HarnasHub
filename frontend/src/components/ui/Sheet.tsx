import { useId, useRef, type ReactNode } from 'react'
import { useDialog } from '../useDialog'
import { isAtLeast, useExitClose } from '../useExitClose'
import { IconButton } from './IconButton'
import { useSheetDrag } from './useSheetDrag'

interface SheetProps {
  title: string
  onClose: () => void
  children: ReactNode
  /** Actions pinned under the scrolling content. */
  footer?: ReactNode
  /** Accessible name of the ✕ button. */
  closeLabel?: string
}

/** Panel for details and pickers: slides up from the bottom below 1024px (drag down to close), from the side above. */
export function Sheet({ title, onClose, children, footer, closeLabel = 'Zamknij' }: SheetProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  const panelRef = useRef<HTMLDivElement>(null)
  const titleId = useId()
  const close = useExitClose(panelRef, onClose, () => ({
    transform: isAtLeast(1024) ? 'translateX(100%)' : 'translateY(100%)',
  }))
  useDialog(dialogRef, close)
  const drag = useSheetDrag(panelRef, close)

  return (
    <dialog ref={dialogRef} className="overlay" aria-labelledby={titleId}>
      <div
        role="presentation"
        className="flex h-full flex-col justify-end lg:flex-row lg:items-stretch"
        onClick={close}
      >
        <div
          ref={panelRef}
          data-dialog-panel
          tabIndex={-1}
          onClick={(event) => event.stopPropagation()}
          className="anim-sheet anim-side flex max-h-[90dvh] w-full flex-col rounded-t-2xl bg-surface-card shadow-layer outline-none lg:max-h-none lg:w-[28rem] lg:rounded-none"
        >
          <div {...drag} className="shrink-0 cursor-grab touch-none select-none lg:cursor-auto">
            <div
              aria-hidden="true"
              className="mx-auto mt-2 h-1 w-10 rounded-full bg-control-border lg:hidden"
            />
            <div className="flex items-center justify-between gap-2 py-1 pr-2 pl-4 lg:py-3">
              <h2 id={titleId} className="min-w-0 text-lg font-semibold break-words text-text">
                {title}
              </h2>
              <IconButton icon="close" label={closeLabel} onClick={close} />
            </div>
          </div>
          <div className="min-h-0 flex-1 overflow-y-auto overscroll-contain px-4 pb-[calc(1rem+env(safe-area-inset-bottom))]">
            {children}
          </div>
          {footer && (
            <div className="flex shrink-0 flex-wrap justify-end gap-2 border-t border-surface-border p-4 pb-[calc(1rem+env(safe-area-inset-bottom))]">
              {footer}
            </div>
          )}
        </div>
      </div>
    </dialog>
  )
}
