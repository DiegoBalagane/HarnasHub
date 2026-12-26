import { useEffect, useRef } from 'react'
import { createPortal } from 'react-dom'
import { animateOut } from '../animateOut'
import { useTopDialog } from '../dialogStack'
import { Button } from './Button'
import { Icon } from './Icon'
import { IconButton } from './IconButton'
import { useToastStore } from './toastStore'

const toneIcons = {
  info: { name: 'info', className: 'text-info-300' },
  success: { name: 'check', className: 'text-success-400' },
  error: { name: 'alert', className: 'text-danger-400' },
} as const

/** The single place toasts appear: above the bottom navigation on phones, bottom right on desktop. */
export function ToastViewport() {
  const toasts = useToastStore((state) => state.toasts)
  const dismiss = useToastStore((state) => state.dismiss)
  const ref = useRef<HTMLDivElement>(null)
  // A modal dialog makes the rest of the page inert, so toasts move into the one on top to stay clickable.
  const host = useTopDialog()

  function leave(button: HTMLElement, id: number) {
    animateOut(
      button.closest<HTMLElement>('[data-toast]'),
      { opacity: 0, transform: 'translateY(8px)' },
      150,
      () => dismiss(id),
    )
  }

  // The top layer keeps toasts visible over open dialogs; re-showing moves them above a newer one.
  useEffect(() => {
    const element = ref.current
    // A toast raised while its host dialog closes lands in a detached element first; showing that one throws.
    if (!element?.isConnected || typeof element.showPopover !== 'function') return
    if (element.matches(':popover-open')) element.hidePopover()
    element.showPopover()
  }, [toasts, host])

  const viewport = (
    <div
      ref={ref}
      popover="manual"
      role="status"
      className="pointer-events-none fixed inset-x-0 top-auto bottom-(--bottom-offset) z-[60] m-0 h-auto w-full overflow-visible border-0 bg-transparent p-0 text-text lg:left-auto lg:w-[26rem]"
    >
      <div className="flex flex-col items-center gap-2 p-3 lg:items-end">
        {toasts.map((item) => (
          <div
            key={item.id}
            data-toast
            className="anim-toast pointer-events-auto flex w-full max-w-md items-center gap-3 rounded-xl border border-surface-border bg-surface-raised py-1 pr-1 pl-3 shadow-layer"
          >
            <Icon name={toneIcons[item.tone].name} className={`h-5 w-5 ${toneIcons[item.tone].className}`} />
            <span className="min-w-0 flex-1 py-2 text-sm break-words">{item.message}</span>
            {item.onUndo && (
              <Button
                variant="ghost"
                className="text-primary-400!"
                onClick={(event) => {
                  item.onUndo?.()
                  leave(event.currentTarget, item.id)
                }}
              >
                Cofnij
              </Button>
            )}
            <IconButton
              icon="close"
              label="Zamknij komunikat"
              onClick={(event) => leave(event.currentTarget, item.id)}
            />
          </div>
        ))}
      </div>
    </div>
  )

  return host ? createPortal(viewport, host) : viewport
}
