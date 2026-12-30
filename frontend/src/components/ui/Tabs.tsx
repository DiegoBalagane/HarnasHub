import { memo, useEffect, useRef } from 'react'
import { moveFocusByKey } from './rovingKeys'

/** One tab definition. */
export interface TabItem<T extends string> {
  id: T
  label: string
}

interface TabsProps<T extends string> {
  tabs: readonly TabItem<T>[]
  value: T
  onChange: (id: T) => void
  className?: string
  /** When set, tabs get ids `<idBase>-tab-<id>` and point at a panel `<idBase>-panel`. */
  idBase?: string
}

/** Underlined tab bar: scrolls sideways on phones, arrow keys move between tabs. */
function TabsInner<T extends string>({ tabs, value, onChange, className = '', idBase }: TabsProps<T>) {
  const listRef = useRef<HTMLDivElement>(null)

  // Scrolls the bar itself, so a tab opened from a link is not left off screen on a phone.
  useEffect(() => {
    const list = listRef.current
    const tab = list?.querySelector<HTMLElement>('[aria-selected="true"]')
    if (!list || !tab) return
    const offset = tab.offsetLeft - list.offsetLeft
    if (offset < list.scrollLeft || offset + tab.offsetWidth > list.scrollLeft + list.clientWidth) {
      list.scrollLeft = offset
    }
  }, [value])

  return (
    <div
      ref={listRef}
      className={`flex max-w-full gap-1 overflow-x-auto border-b border-surface-border sm:flex-wrap ${className}`}
      role="tablist"
      onKeyDown={(event) => {
        const next = moveFocusByKey(event, '[role="tab"]')
        if (next !== null) onChange(tabs[next].id)
      }}
    >
      {tabs.map((tab) => {
        const active = tab.id === value
        return (
          <button
            key={tab.id}
            type="button"
            role="tab"
            id={idBase ? `${idBase}-tab-${tab.id}` : undefined}
            aria-controls={idBase ? `${idBase}-panel` : undefined}
            aria-selected={active}
            tabIndex={active ? 0 : -1}
            onClick={() => onChange(tab.id)}
            className={`min-h-11 min-w-11 shrink-0 border-b-2 px-3 text-sm whitespace-nowrap transition-colors duration-[180ms] focus-visible:-outline-offset-2 ${
              active ? 'border-primary-500 text-text' : 'border-transparent text-text-muted hover:text-text'
            }`}
          >
            {tab.label}
          </button>
        )
      })}
    </div>
  )
}

export const Tabs = memo(TabsInner) as typeof TabsInner
