import { useModalGuard } from '../../../components/ModalGuardContext'
import { Button } from '../../../components/ui/Button'
import { toast } from '../../../components/ui/toastStore'
import { useNadeVideoUpload } from '../hooks/useNadeVideoUpload'
import { formatSize } from '../video/videoRules'
import { NadeVideoPicker } from './NadeVideoPicker'

interface NadeVideoFormProps {
  nadeId: string
  /** Called once the film is on the server. */
  onDone: () => void
}

/** Adds or replaces the film of an existing grenade. */
export function NadeVideoForm({ nadeId, onDone }: NadeVideoFormProps) {
  const video = useNadeVideoUpload()
  // Closing stops the work, so it is reported as unsaved input rather than as a task that carries on.
  useModalGuard({ isBusy: false, isDirty: video.file !== null })

  async function handleSubmit(event: React.FormEvent) {
    event.preventDefault()
    const film = await video.prepare()
    if (!film || !(await video.upload(nadeId, film))) return
    const sizes = `Film zapisany: ${formatSize(film.sourceBytes)} → ${formatSize(film.video.size)}`
    toast(film.note ? `${sizes}. ${film.note}` : sizes, {
      tone: 'success',
    })
    onDone()
  }

  return (
    <form onSubmit={handleSubmit} className="flex w-full flex-col gap-3">
      <NadeVideoPicker video={video} />
      <Button type="submit" disabled={!video.file || video.stage !== 'idle'}>
        {video.prepared && video.error ? 'Ponów wysyłkę' : 'Wyślij film'}
      </Button>
    </form>
  )
}
