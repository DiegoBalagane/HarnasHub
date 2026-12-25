import { NavIcon } from './NavIcon'

/** 32px round Discord avatar with a neutral fallback. */
export function Avatar({ url }: { url: string | null | undefined }) {
  return url ? (
    <img src={url} alt="" width={32} height={32} className="h-8 w-8 shrink-0 rounded-full" />
  ) : (
    <span className="flex h-8 w-8 shrink-0 items-center justify-center rounded-full bg-surface-raised text-text-muted">
      <NavIcon name="settings" className="h-4 w-4" />
    </span>
  )
}
