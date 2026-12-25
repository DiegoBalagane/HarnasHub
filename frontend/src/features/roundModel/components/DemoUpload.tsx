import { useRef, useState, type ChangeEvent, type FormEvent } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { dateToUtc } from '../labels'
import { useModelUploadStore } from '../stores/useModelUploadStore'
import { DemoQueue } from './DemoQueue'

/** Local calendar day of a file, the suggested match date. */
function fileDay(file: File) {
  const date = new Date(file.lastModified)
  const two = (value: number) => String(value).padStart(2, '0')
  return `${date.getFullYear()}-${two(date.getMonth() + 1)}-${two(date.getDate())}`
}

/** Picks several pro demos, asks once for their date and source, then queues them. */
export function DemoUpload({ disabled }: { disabled: boolean }) {
  const inputRef = useRef<HTMLInputElement>(null)
  const enqueue = useModelUploadStore((state) => state.enqueue)
  const [files, setFiles] = useState<File[]>([])
  const [rejected, setRejected] = useState(0)
  const [day, setDay] = useState('')
  const [source, setSource] = useState('')

  function pick(picked: File[]) {
    const demos = picked.filter((file) => file.name.toLowerCase().endsWith('.dem'))
    setRejected(picked.length - demos.length)
    setFiles(demos)
    if (demos.length > 0) setDay(demos.map(fileDay).sort()[0])
  }

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    pick(Array.from(event.target.files ?? []))
    event.target.value = ''
  }

  function send(event: FormEvent) {
    event.preventDefault()
    enqueue(files, dateToUtc(day), source.trim())
    setFiles([])
  }

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Dodaj demki pro</h2>
      <div
        onDragOver={(event) => event.preventDefault()}
        onDrop={(event) => {
          event.preventDefault()
          if (!disabled) pick(Array.from(event.dataTransfer.files))
        }}
        className="flex flex-col items-start gap-2 rounded-xl border border-dashed border-control-border p-4"
      >
        <input
          ref={inputRef}
          type="file"
          accept=".dem"
          multiple
          className="hidden"
          aria-label="Pliki demek"
          onChange={handleChange}
        />
        <Button variant="secondary" disabled={disabled} onClick={() => inputRef.current?.click()}>
          Wybierz pliki .dem
        </Button>
        <span className="text-xs text-text-subtle">
          Można wybrać lub upuścić wiele plików. Archiwa najpierw rozpakuj.
        </span>
        <details className="text-xs text-text-muted">
          <summary className="flex min-h-11 cursor-pointer items-center underline">
            Skąd brać demki i na jakich warunkach?
          </summary>
          <p>
            Demki pobierasz ręcznie, np. z HLTV albo FACEIT. Warunki ich użycia sprawdzasz sam przed
            pobraniem; jeśli są niejasne, nie wgrywaj demki. Aplikacja sama niczego nie pobiera. Plik .dem
            jest kasowany po analizie, a nicki i SteamID są zamieniane na numery.
          </p>
        </details>
      </div>

      {rejected > 0 && (
        <p role="alert" className="text-sm text-warning-300">
          Pominięto pliki inne niż .dem: {rejected}.
        </p>
      )}

      {files.length > 0 && (
        <form onSubmit={send} className="flex flex-col gap-3">
          <p className="text-sm text-text">Wybrane pliki: {files.length}</p>
          <div className="grid gap-3 sm:grid-cols-2">
            <Field label="Data meczu" hint="Z daty pliku — popraw, jeśli to nie data meczu.">
              {(control) => (
                <Input
                  {...control}
                  type="date"
                  required
                  value={day}
                  onChange={(e) => setDay(e.target.value)}
                />
              )}
            </Field>
            <Field label="Źródło" hint="Jedna wartość dla całej paczki.">
              {(control) => (
                <Input
                  {...control}
                  required
                  maxLength={100}
                  placeholder="np. HLTV"
                  value={source}
                  onChange={(e) => setSource(e.target.value)}
                />
              )}
            </Field>
          </div>
          <div className="flex flex-wrap gap-2">
            <Button type="submit" disabled={disabled || !day || !source.trim()}>
              Wyślij
            </Button>
            <Button variant="secondary" onClick={() => setFiles([])}>
              Anuluj
            </Button>
          </div>
        </form>
      )}

      <DemoQueue />
    </Card>
  )
}
