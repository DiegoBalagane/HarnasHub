import { grenadeTypeColors, grenadeTypeLabels, grenadeTypeMarks, grenadeTypes } from '../labels'

/** What the letters and colours of the radar markers mean. */
export function GrenadeLegend() {
  return (
    <ul aria-label="Legenda granatów" className="flex flex-wrap gap-x-4 gap-y-1 text-xs text-text-muted">
      {grenadeTypes.map((type) => (
        <li key={type} className="flex items-center gap-1.5">
          <span
            aria-hidden="true"
            className={`flex h-5 w-5 items-center justify-center rounded-full text-[10px] font-bold text-surface-page ${grenadeTypeColors[type]}`}
          >
            {grenadeTypeMarks[type]}
          </span>
          {grenadeTypeLabels[type]}
        </li>
      ))}
    </ul>
  )
}
