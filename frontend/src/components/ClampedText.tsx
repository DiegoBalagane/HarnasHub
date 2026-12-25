import { useLayoutEffect, useRef, useState } from 'react'

interface ClampedTextProps {
  text: string
  /** Classes of the text itself (colour, size, decoration). */
  className?: string
}

/** User-written text cut after two lines, with a "Więcej" switch that appears only when something is cut. */
export function ClampedText({ text, className = '' }: ClampedTextProps) {
  const ref = useRef<HTMLSpanElement>(null)
  const [isOpen, setIsOpen] = useState(false)
  const [isCut, setIsCut] = useState(false)

  useLayoutEffect(() => {
    const element = ref.current
    if (!element || isOpen || typeof ResizeObserver === 'undefined') return

    // Fires once on `observe` too, so the first measurement needs no separate call.
    const observer = new ResizeObserver(() => setIsCut(element.scrollHeight > element.clientHeight + 1))
    observer.observe(element)
    return () => observer.disconnect()
  }, [text, isOpen])

  return (
    <span className="block min-w-0 whitespace-normal">
      <span ref={ref} className={`break-words ${isOpen ? 'block' : 'line-clamp-2'} ${className}`}>
        {text}
      </span>
      {(isCut || isOpen) && (
        <button
          type="button"
          aria-expanded={isOpen}
          onClick={() => setIsOpen((current) => !current)}
          className="inline-flex min-h-11 items-center text-sm text-text-muted underline lg:min-h-6"
        >
          {isOpen ? 'Mniej' : 'Więcej'}
        </button>
      )}
    </span>
  )
}
