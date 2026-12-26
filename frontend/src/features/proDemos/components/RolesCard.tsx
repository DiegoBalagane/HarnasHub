import { useRef, useState, type ChangeEvent } from 'react'
import { ConfirmDialog } from '../../../components/ConfirmDialog'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { useSaveRoles } from '../hooks/useProDemos'
import { useUnsavedWork } from '../../../components/useUnsavedWork'

const example = `{
  "76561198000000000": "AWPer",
  "76561198000000001": { "default": "Rifler", "Nuke:CT": "Support" }
}`

/** The optional role file of the pro players. */
export function RolesCard({ rolePlayers }: { rolePlayers: number }) {
  const inputRef = useRef<HTMLInputElement>(null)
  const save = useSaveRoles()
  const [removing, setRemoving] = useState(false)
  useUnsavedWork(save.isPending)

  function handleChange(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0]
    event.target.value = ''
    if (file) save.mutate(file)
  }

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Role graczy (opcjonalnie)</h2>
      <p className="text-sm text-text-muted">
        Demka nie mówi, kto gra jaką rolę. Plik JSON przypisuje SteamID64 rolę (IGL, EntryFragger, Support,
        AWPer, Lurker, Rifler, Bambik) albo role według klucza: default, T, CT, mapa lub mapa:strona. SteamID
        nie są zapisywane. Graczy z przypisaną rolą: {rolePlayers}.
      </p>
      <pre className="overflow-x-auto rounded-lg bg-surface-raised p-2 text-xs text-text-muted">
        {example}
      </pre>
      <input
        ref={inputRef}
        type="file"
        accept=".json"
        className="hidden"
        aria-label="Plik ról"
        onChange={handleChange}
      />
      <div className="flex flex-wrap gap-2">
        <Button variant="secondary" isLoading={save.isPending} onClick={() => inputRef.current?.click()}>
          Wgraj plik ról
        </Button>
        {rolePlayers > 0 && (
          <Button variant="secondary" onClick={() => setRemoving(true)}>
            Usuń role
          </Button>
        )}
      </div>
      {save.data && (
        <p role="status" className="text-sm text-text">
          Zapisano role graczy: {save.data.players}.
        </p>
      )}
      {save.isError && (
        <p role="alert" className="text-sm text-danger-400">
          {save.error.message}
        </p>
      )}
      {removing && (
        <ConfirmDialog
          title="Usunąć role?"
          message="Wartości dla ról znikną. Można wgrać plik ponownie."
          confirmLabel="Usuń"
          isConfirming={save.isPending}
          onConfirm={() => save.mutate(null, { onSettled: () => setRemoving(false) })}
          onCancel={() => setRemoving(false)}
        />
      )}
    </Card>
  )
}
