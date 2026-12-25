import { useEffect, useId, useRef, useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { useExitClose } from '../useExitClose'
import { Icon } from './Icon'
import { IconButton } from './IconButton'
import type { IconName } from './iconPaths'
import { moveFocusByKey } from './rovingKeys'

/** One menu entry: a link (`to`) or an action (`onSelect`). */
export interface MenuItem {
  label: string
  icon?: IconName
  to?: string
  onSelect?: () => void
  danger?: boolean
  disabled?: boolean
}

interface MenuProps {
  /** Accessible name of the trigger (and of the default "…" button). */
  label: string
  items: MenuItem[]
  /** Custom trigger content; defaults to a "…" icon button. */
  trigger?: ReactNode
  triggerClassName?: string
  /** Where the list opens relative to the trigger. */
  side?: 'top' | 'bottom'
  align?: 'start' | 'end'
}

const itemClass =
  'flex min-h-11 w-full items-center gap-3 rounded-lg px-3 text-left text-sm whitespace-nowrap hover:bg-surface-card focus-visible:-outline-offset-2 disabled:opacity-50'

/** Popover list of secondary actions, operable with arrows, Home/End and Escape. */
export function Menu({
  label,
  items,
  trigger,
  triggerClassName = '',
  side = 'bottom',
  align = 'end',
}: MenuProps) {
  const [open, setOpen] = useState(false)
  const rootRef = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const listRef = useRef<HTMLDivElement>(null)
  const listId = useId()
  const leave = useExitClose(
    listRef,
    () => setOpen(false),
    () => ({ opacity: 0, transform: 'scale(0.96)' }),
  )
  const leaveRef = useRef(leave)
  useEffect(() => {
    leaveRef.current = leave
  })

  useEffect(() => {
    if (!open) return
    listRef.current?.querySelector<HTMLElement>('[role="menuitem"]')?.focus()

    function handlePointerDown(event: Event) {
      if (!rootRef.current?.contains(event.target as Node)) leaveRef.current()
    }
    document.addEventListener('pointerdown', handlePointerDown)
    return () => document.removeEventListener('pointerdown', handlePointerDown)
  }, [open])

  function close() {
    // Focus returns at once, so a dialog opened by the chosen action remembers the trigger.
    triggerRef.current?.focus()
    leave()
  }

  const triggerProps = {
    ref: triggerRef,
    'aria-haspopup': 'menu' as const,
    'aria-expanded': open,
    'aria-controls': open ? listId : undefined,
    onClick: () => (open ? leave() : setOpen(true)),
  }

  return (
    <div
      ref={rootRef}
      className="relative"
      onKeyDown={(event) => {
        if (!open) return
        if (event.key === 'Escape') {
          event.preventDefault()
          event.stopPropagation()
          close()
        } else if (event.key === 'Tab') leave()
        else moveFocusByKey(event, '[role="menuitem"]')
      }}
    >
      {trigger ? (
        <button type="button" aria-label={label} className={triggerClassName} {...triggerProps}>
          {trigger}
        </button>
      ) : (
        <IconButton icon="more" label={label} className={triggerClassName} {...triggerProps} />
      )}

      {open && (
        <div
          ref={listRef}
          id={listId}
          role="menu"
          aria-label={label}
          className={`anim-pop absolute z-40 min-w-48 rounded-xl border border-surface-border bg-surface-raised p-1 shadow-layer ${
            side === 'top' ? 'bottom-full mb-1 origin-bottom' : 'top-full mt-1 origin-top'
          } ${align === 'end' ? 'right-0' : 'left-0'}`}
        >
          {items.map((item) => {
            const content = (
              <>
                {item.icon && <Icon name={item.icon} />}
                {item.label}
              </>
            )
            const tone = item.danger ? 'text-danger-400' : 'text-text'
            return item.to ? (
              <Link
                key={item.label}
                role="menuitem"
                tabIndex={-1}
                to={item.to}
                onClick={leave}
                className={`${itemClass} ${tone}`}
              >
                {content}
              </Link>
            ) : (
              <button
                key={item.label}
                type="button"
                role="menuitem"
                tabIndex={-1}
                disabled={item.disabled}
                onClick={() => {
                  close()
                  item.onSelect?.()
                }}
                className={`${itemClass} ${tone}`}
              >
                {content}
              </button>
            )
          })}
        </div>
      )}
    </div>
  )
}
