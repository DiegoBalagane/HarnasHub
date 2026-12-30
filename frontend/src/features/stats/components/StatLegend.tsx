import { Fragment, useState } from 'react'

interface StatLegendProps {
  items: readonly { label: string; title: string }[]
}

/** "Co znaczą kolumny?": the column explanations in plain view, since a phone has no hover to show a header's
 * tooltip. */
export function StatLegend({ items }: StatLegendProps) {
  const [isOpen, setIsOpen] = useState(false)

  return (
    <div>
      <button
        type="button"
        aria-expanded={isOpen}
        onClick={() => setIsOpen(!isOpen)}
        className="min-h-11 text-sm text-text-muted underline hover:text-text"
      >
        Co znaczą kolumny?
      </button>
      {isOpen && (
        <dl className="grid gap-x-4 text-sm sm:grid-cols-[max-content_1fr] sm:gap-y-1">
          {items.map((item) => (
            <Fragment key={item.label}>
              <dt className="font-medium">{item.label}</dt>
              <dd className="mb-2 text-text-muted sm:mb-0">{item.title}</dd>
            </Fragment>
          ))}
        </dl>
      )}
    </div>
  )
}
