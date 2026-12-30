import { useRef } from 'react'
import { Button } from '../../../components/ui/Button'
import { Field } from '../../../components/ui/Field'
import type { NadeVideoUpload } from '../hooks/useNadeVideoUpload'
import { formatSize } from '../video/videoRules'
import { TrimPicker } from './TrimPicker'

const stageLabels = { compressing: 'Kompresowanie', uploading: 'Wysyłanie' }

/** Choosing a recording and watching it being compressed and sent. */
export function NadeVideoPicker({ video }: { video: NadeVideoUpload }) {
  const { file, stage, progress, prepared, error } = video
  const inputRef = useRef<HTMLInputElement>(null)

  return (
    <div className="flex min-w-0 flex-col gap-2">
      <Field
        label="Film z rzutem"
        hint="Nagranie zostanie przycięte i zmniejszone na tym urządzeniu, bez dźwięku."
      >
        {(control) => (
          // The browser's own file control can't be styled or translated, so a button opens it.
          <>
            <input
              {...control}
              ref={inputRef}
              type="file"
              accept="video/*,.mkv"
              tabIndex={-1}
              className="sr-only"
              disabled={stage !== 'idle'}
              onChange={(event) => {
                video.setFile(event.target.files?.[0] ?? null)
                // Lets the same file be chosen again.
                event.target.value = ''
              }}
            />
            <Button
              variant="secondary"
              className="w-full"
              aria-describedby={control['aria-describedby']}
              disabled={stage !== 'idle'}
              onClick={() => inputRef.current?.click()}
            >
              {file ? 'Zmień film' : 'Wybierz film z urządzenia'}
            </Button>
            <p className="text-center text-sm break-all text-text-muted">
              {file ? file.name : 'Nie wybrano filmu.'}
            </p>
          </>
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
