import { useCallback, useState } from 'react'

/** Measures an element's width (and follows resizes), so SVG text can be drawn at its real size. */
export function useElementWidth(fallback: number) {
  const [width, setWidth] = useState(fallback)

  const ref = useCallback((element: HTMLElement | null) => {
    if (!element) return
    const measure = () => {
      if (element.clientWidth > 0) setWidth(element.clientWidth)
    }
    measure()
    if (typeof ResizeObserver === 'undefined') return
    const observer = new ResizeObserver(measure)
    observer.observe(element)
    return () => observer.disconnect()
  }, [])

  return [ref, width] as const
}
