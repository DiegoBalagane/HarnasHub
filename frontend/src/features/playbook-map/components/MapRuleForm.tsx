import { useState, type FormEvent } from 'react'
import { confirmAction } from '../../../components/confirmAction'
import { Button } from '../../../components/ui/Button'
import { Textarea } from '../../../components/ui/Input'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { useModalGuard } from '../../../components/ModalGuardContext'
import type { MapName } from '../../../services/nadesApi'
import { useSetPlaybookRule } from '../hooks/usePlaybookRules'
import type { RuleTopic } from '../ruleLabels'

type Scope = 'map' | 'all'

interface MapRuleFormProps {
  mapName: MapName
  topic: RuleTopic
  /** The saved text of this map and of every map; empty when there is none. */
  mapText: string
  generalText: string
  onDone: () => void
}

const scopes = [
  { id: 'map', label: 'Ta mapa' },
  { id: 'all', label: 'Wszystkie mapy' },
] as const

/** Writes one rule for this map or for every map; saving an empty text removes it. */
export function MapRuleForm({ mapName, topic, mapText, generalText, onDone }: MapRuleFormProps) {
  const savedText = (scope: Scope) => (scope === 'map' ? mapText : generalText)
  const [scope, setScope] = useState<Scope>(() => {
    if (mapText) return 'map'
    return generalText || topic.isUsuallyGeneral ? 'all' : 'map'
  })
  const [text, setText] = useState(() => savedText(scope))
  const setRule = useSetPlaybookRule()
  const isDirty = text.trim() !== savedText(scope)
  useModalGuard({ isDirty, isBusy: false })

  async function changeScope(next: Scope) {
    if (next === scope) return
    const discard =
      !isDirty ||
      (await confirmAction({
        title: 'Porzucić wpisane zmiany?',
        message: 'Po przełączeniu wczytamy zapisany tekst z drugiego miejsca.',
        confirmLabel: 'Porzuć',
      }))
    if (!discard) return
    setScope(next)
    setText(savedText(next))
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setRule.mutate(
      { mapName: scope === 'map' ? mapName : null, topic: topic.id, text: text.trim() },
      { onSuccess: onDone },
    )
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-3">
      <SegmentedControl
        label="Gdzie obowiązuje"
        options={scopes}
        value={scope}
        onChange={changeScope}
        className="self-start"
      />
      <Textarea
        aria-label={topic.label}
        maxLength={1000}
        rows={6}
        placeholder={topic.placeholder}
        value={text}
        onChange={(event) => setText(event.target.value)}
      />
      <p className="text-xs text-text-subtle">
        {scope === 'map'
          ? `Tylko na ${mapName} zastępuje zasadę dla wszystkich map.`
          : 'Widać ją na każdej mapie bez własnej zasady.'}{' '}
        Pusty tekst usuwa zasadę.
      </p>
      {setRule.isError && <p className="text-sm text-danger-400">Nie udało się zapisać zasady.</p>}
      <Button type="submit" disabled={!isDirty} isLoading={setRule.isPending}>
        Zapisz
      </Button>
    </form>
  )
}
