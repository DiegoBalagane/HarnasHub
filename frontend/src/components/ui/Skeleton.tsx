/** Grey placeholder block; size it with `className` to match the content it stands in for. */
export function Skeleton({ className = 'h-4 w-full' }: { className?: string }) {
  return (
    <span aria-hidden="true" className={`anim-skeleton block rounded-lg bg-surface-raised ${className}`} />
  )
}

/** Placeholder for a list inside a card: `rows` lines of 56px. */
export function ListSkeleton({ rows = 3 }: { rows?: number }) {
  return (
    <div className="flex flex-col gap-2 rounded-xl bg-surface-card p-4">
      {Array.from({ length: rows }, (_, index) => (
        <Skeleton key={index} className="h-14 w-full" />
      ))}
    </div>
  )
}

/** Placeholder for a whole page: heading and two cards. */
export function PageSkeleton() {
  return (
    <div className="flex flex-col gap-4">
      <Skeleton className="h-8 w-48 max-w-full" />
      <ListSkeleton rows={3} />
      <ListSkeleton rows={2} />
    </div>
  )
}
