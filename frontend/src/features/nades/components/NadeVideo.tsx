import { useQuery } from '@tanstack/react-query'
import { useRef, useState } from 'react'
import { Icon } from '../../../components/ui/Icon'
import { Button } from '../../../components/ui/Button'
import { VideoPlayer } from '../../../components/video/VideoPlayer'
import { formatVideoTime } from '../../../components/video/frames'
import { nadesApi, type NadeEntry } from '../../../services/nadesApi'

interface NadeVideoProps {
  nade: NadeEntry & { videoId: string }
}

/** The own video of a grenade: a poster until pressed, then the player with a signed address. */
export function NadeVideo({ nade }: NadeVideoProps) {
  const [isOpen, setIsOpen] = useState(false)
  const retried = useRef(false)
  const [hasFailed, setHasFailed] = useState(false)
  // Kept apart from ['nades'], so a live update of the library does not restart a playing film.
  const link = useQuery({
    queryKey: ['nade-video', nade.videoId],
    queryFn: () => nadesApi.getVideoLink(nade.id),
    enabled: isOpen,
    staleTime: 50 * 60 * 1000,
    refetchOnWindowFocus: false,
    refetchOnReconnect: false,
  })
  const poster = nadesApi.posterUrl(nade.id, nade.videoId)

  // An expired address is replaced once; a second failure is shown.
  function handleSourceError() {
    if (retried.current) {
      setHasFailed(true)
      return
    }
    retried.current = true
    void link.refetch()
  }

  function retry() {
    retried.current = false
    setHasFailed(false)
    void link.refetch()
  }

  if (link.isError || hasFailed) {
    return (
      <div role="alert" className="flex flex-wrap items-center gap-2 text-sm text-danger-400">
        Nie udało się odtworzyć filmu.
        <Button variant="secondary" size="sm" onClick={retry}>
          Spróbuj ponownie
        </Button>
      </div>
    )
  }

  if (link.data) {
    return (
      <VideoPlayer
        src={link.data.url}
        title={nade.title}
        poster={poster}
        onSourceError={handleSourceError}
        hasCrosshair
      />
    )
  }

  return (
    <button
      type="button"
      onClick={() => setIsOpen(true)}
      aria-label={`Odtwórz film: ${nade.title}`}
      className="group relative aspect-video w-full overflow-hidden rounded-md bg-black"
    >
      <img src={poster} alt="" loading="lazy" className="h-full w-full object-contain" />
      <span className="absolute inset-0 flex items-center justify-center bg-black/30 transition group-hover:bg-black/50">
        <span className="flex h-12 w-12 items-center justify-center rounded-full bg-primary-400 text-surface-page shadow-lg">
          <Icon name="play" className="h-6 w-6 fill-current" />
        </span>
      </span>
      {nade.videoDurationMs !== null && (
        <span className="absolute right-2 bottom-2 rounded bg-black/70 px-1.5 text-xs text-white">
          {formatVideoTime(nade.videoDurationMs / 1000)}
        </span>
      )}
    </button>
  )
}
