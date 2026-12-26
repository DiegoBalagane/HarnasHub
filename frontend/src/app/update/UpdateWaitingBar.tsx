import { useEffect, useRef } from 'react'

/** Notice shown instead of the blocking window while there is unsaved work. It lives in the top layer, so an open
 * form dialog does not cover it, and pushes the page down instead of covering it. */
export function UpdateWaitingBar() {
  const barRef = useRef<HTMLDivElement>(null)

  useEffect(() => {
    const bar = barRef.current
    if (!bar) return

    bar.showPopover?.()
    const previousPadding = document.body.style.paddingTop
    document.body.style.paddingTop = `${bar.offsetHeight}px`

    // The top layer stacks in opening order: a dialog opened later would cover the bar until it is shown again.
    const observer = new MutationObserver((records) => {
      if (records.some((record) => (record.target as Element).hasAttribute('open'))) {
        bar.hidePopover?.()
        bar.showPopover?.()
      }
    })
    observer.observe(document.body, { subtree: true, attributes: true, attributeFilter: ['open'] })

    return () => {
      observer.disconnect()
      document.body.style.paddingTop = previousPadding
    }
  }, [])

  return (
    <div
      ref={barRef}
      popover="manual"
      role="status"
      className="fixed inset-x-0 top-0 bottom-auto m-0 w-full max-w-none border-b border-surface-border bg-surface-raised px-4 pt-[calc(0.5rem+env(safe-area-inset-top))] pb-2 text-center text-sm text-text shadow-layer"
    >
      Nowa wersja czeka. Zapisz zmiany, potem odśwież.
    </div>
  )
}
