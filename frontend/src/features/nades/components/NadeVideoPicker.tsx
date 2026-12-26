import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import type { NadeVideoUpload } from '../hooks/useNadeVideoUpload'
import { formatSize } from '../video/videoRules'
import { TrimPicker } from './TrimPicker'

const stageLabels = { compressing: 'Kompresowanie', uploading: 'Wysyłanie' }

/** Choosing a recording and watching it being compressed and sent. */
export function NadeVideoPicker({ video }: { video: NadeVideoUpload }) {
  const { file, stage, progress, prepared, error } = video

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <Field
        label="Film z rzutem"
        hint="Nagranie zostanie przycięte i zmniejszone na tym urządzeniu, bez dźwięku."
      >
        {(control) => (
          <Input
            {...control}
            type="file"
            accept="video/*,.mkv"
            disabled={stage !== 'idle'}
            onChange={(event) => video.setFile(event.target.files?.[0] ?? null)}
          />
        )}
      </Field>

      {file && (
        // A new recording starts with a fresh preview.
        <TrimPicker
          key={`${file.name}/${file.size}/${file.lastModified}`}
          file={file}
          range={video.range}
          onChange={video.setRange}
          disabled={stage !== 'idle'}
        />
      )}

      {prepared && (
        <p className="text-sm text-text-muted">
          Rozmiar: {formatSize(prepared.sourceBytes)} → {formatSize(prepared.video.size)}
        </p>
      )}

      {stage !== 'idle' && (
        <div className="flex flex-wrap items-center gap-2">
          <span role="status" className="text-sm tabular-nums">
            {stageLabels[stage]}… {Math.round(progress * 100)}%
          </span>
          <progress
            aria-label={stageLabels[stage]}
            value={progress}
            max={1}
            className="min-w-0 flex-1 accent-primary-400"
          />
          <Button variant="ghost" size="sm" onClick={video.cancel}>
            Anuluj
          </Button>
        </div>
      )}

      {error && (
        <p role="alert" className="text-sm text-danger-400">
          {error}
        </p>
      )}
    </div>
  )
}
