import { useRef, type ChangeEvent } from 'react'
import { Button } from '../../../components/ui/Button'

interface OpponentDemoPickerProps {
  files: File[]
  onChange: (files: File[]) => void
}

/** Multi-file .dem picker with a removable list of what was chosen. */
export function OpponentDemoPicker({ files, onChange }: OpponentDemoPickerProps) {
  const inputRef = useRef<HTMLInputElement>(null)

  function handleFiles(event: ChangeEvent<HTMLInputElement>) {
    const picked = Array.from(event.target.files ?? [])
    event.target.value = ''
    onChange([
      ...files,
      ...picked.filter((file) => !files.some((c) => c.name === file.name && c.size === file.size)),
    ])
  }

  return (
    <>
      <input
        ref={inputRef}
        aria-label="Pliki demek"
        type="file"
        accept=".dem"
        multiple
        className="hidden"
        onChange={handleFiles}
      />
      <Button variant="secondary" className="self-start" onClick={() => inputRef.current?.click()}>
        Wybierz pliki .dem
      </Button>
      {files.length > 0 && (
        <ul className="flex flex-col gap-1 text-sm">
          {files.map((file) => (
            <li
              key={`${file.name}:${file.size}`}
              className="flex items-center justify-between gap-3 rounded-lg bg-surface-raised pl-3"
            >
              <span className="min-w-0 truncate">{file.name}</span>
              <Button
                variant="ghost"
                type="button"
                aria-label={`Usuń ${file.name}`}
                onClick={() => onChange(files.filter((f) => f !== file))}
              >
                ×
              </Button>
            </li>
          ))}
        </ul>
      )}
    </>
  )
}
