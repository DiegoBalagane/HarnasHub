import { memo } from 'react'
import { iconPaths, type IconName } from './iconPaths'

interface IconProps {
  name: IconName
  className?: string
}

/** Inline stroke SVG icon (20px by default) that inherits the text colour; decorative, so label the control. */
export const Icon = memo(function Icon({ name, className = 'h-5 w-5' }: IconProps) {
  return (
    <svg
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={1.75}
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      className={`shrink-0 ${className}`}
    >
      {iconPaths[name].map((d) => (
        <path key={d} d={d} />
      ))}
    </svg>
  )
})
