import { useCallback, useLayoutEffect, useState, type RefObject } from 'react'

/**
 * A full screen of our own, for browsers with none for elements (iPhone): the system one for videos draws its own
 * controls and drops whatever we put over the picture. The element stays where it is, so the film keeps playing; the
 * top layer lifts it above dialogs and their transforms where the browser has popovers.
 */
export function useExpandedView(ref: RefObject<HTMLElement | null>) {
  const [isExpanded, setIsExpanded] = useState(false)

  useLayoutEffect(() => {
    const element = ref.current
    if (!element || !isExpanded) return

    const overflow = document.body.style.overflow
    document.body.style.overflow = 'hidden'
    if (typeof element.showPopover === 'function') {
      element.setAttribute('popover', 'manual')
      element.showPopover()
    }
    // Escape and the player's shortcuts reach it from here on.
    element.focus({ preventScroll: true })

    return () => {
      document.body.style.overflow = overflow
      if (element.hasAttribute('popover')) {
        element.hidePopover()
        element.removeAttribute('popover')
      }
    }
  }, [ref, isExpanded])

  return {
    isExpanded,
    toggleExpanded: useCallback(() => setIsExpanded((current) => !current), []),
    collapse: useCallback(() => setIsExpanded(false), []),
  }
}
