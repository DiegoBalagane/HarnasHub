import type { ReactNode } from 'react'

/** Folded-away text meant for whoever runs the server (environment variable names). */
export function TechnicalDetails({ children }: { children: ReactNode }) {
  return (
    <details className="text-xs text-text-subtle">
      <summary className="flex min-h-11 cursor-pointer items-center">Szczegóły techniczne</summary>
      <p className="break-all">{children}</p>
    </details>
  )
}
