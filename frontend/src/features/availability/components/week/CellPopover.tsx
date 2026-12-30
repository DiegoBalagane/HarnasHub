import { useEffect, useRef } from 'react'
import { createPortal } from 'react-dom'
import { Sheet } from '../../../../components/ui/Sheet'
import { useDialog } from '../../../../components/useDialog'

const popoverWidth = 320
const margin = 8
const desktopWidth = 1024

interface CellPopoverProps {
  /** Screen rect of the clicked cell. */
  anchor: DOMRect
  onClose: () => void
  /** Accessible name of the dialog, and the heading of the phone sheet. */
  title: string
  children: React.ReactNode
}

/** Content of one grid cell (editor or note): a bottom sheet on phones, a popover next to the cell on desktop. */
export function CellPopover(props: CellPopoverProps) {
  if (window.innerWidth >= desktopWidth) return <AnchoredPopover {...props} />

  return (
    <Sheet title={props.title} onClose={props.onClose}>
      {props.children}
    </Sheet>
  )
}

function AnchoredPopover({ anchor, onClose, title, children }: CellPopoverProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)
  useDialog(dialogRef, onClose)

  useEffect(() => {
    window.addEventListener('resize', onClose)
    return () => window.removeEventListener('resize', onClose)
  }, [onClose])

  const left = Math.max(
    margin,
    Math.min(anchor.left + anchor.width / 2 - popoverWidth / 2, window.innerWidth - popoverWidth - margin),
  )
  const placeAbove = anchor.bottom > window.innerHeight / 2
  const vertical = placeAbove
    ? { bottom: window.innerHeight - anchor.top + 6, maxHeight: anchor.top - 14 }
    : { top: anchor.bottom + 6, maxHeight: window.innerHeight - anchor.bottom - 14 }

  return createPortal(
    <dialog ref={dialogRef} className="overlay backdrop:bg-transparent!" aria-label={title}>
      <div role="presentation" className="h-full" onClick={onClose}>
        <div
          data-dialog-panel
          tabIndex={-1}
          onClick={(event) => event.stopPropagation()}
          style={{ left, width: popoverWidth, ...vertical }}
          className="anim-pop fixed overflow-y-auto rounded-xl shadow-layer outline-none"
        >
          {children}
        </div>
      </div>
    </dialog>,
    document.body,
  )
}
