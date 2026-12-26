import { useNadeVideoUsage } from '../hooks/useNades'
import { formatSize } from '../video/videoRules'

const WARNING_SHARE = 0.8

/** How much of the team's room for grenade films is taken. */
export function NadeVideoUsageBar() {
  const { data } = useNadeVideoUsage()
  if (!(data && data.limitBytes > 0)) return null

  const isNearlyFull = data.usedBytes >= data.limitBytes * WARNING_SHARE

  return (
    <div className="flex flex-wrap items-center gap-2 text-sm">
      <span className={isNearlyFull ? 'text-danger-400' : 'text-text-muted'}>
        Filmy: {formatSize(data.usedBytes)} z {formatSize(data.limitBytes)}
        {isNearlyFull && '. Kończy się miejsce, usuń starsze filmy.'}
      </span>
      <progress
        aria-label="Zajęte miejsce na filmy"
        value={Math.min(data.usedBytes, data.limitBytes)}
        max={data.limitBytes}
        className="h-1.5 w-32 accent-primary-400"
      />
    </div>
  )
}
