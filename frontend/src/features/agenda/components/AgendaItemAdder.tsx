import { useState } from 'react'
import { Button } from '../../../components/ui/Button'
import { Input, Select } from '../../../components/ui/Input'
import type { AgendaItemInput, AgendaItemKind } from '../../../services/agendaApi'
import { useNades } from '../../nades/hooks/useNades'
import { useResults } from '../../results/hooks/useResults'
import { useTactics } from '../../tactics/hooks/useTactics'

const kindLabels: Record<AgendaItemKind, string> = {
  Text: 'Własny punkt',
  Tactic: 'Taktyka',
  Nade: 'Granat',
  Round: 'Runda z meczu',
}

const titleMaxLength = 200

/** Picks what the next agenda point is about and hands it to the editor. */
export function AgendaItemAdder({ onAdd }: { onAdd: (item: AgendaItemInput) => void }) {
  const [kind, setKind] = useState<AgendaItemKind>('Text')
  const [text, setText] = useState('')
  const [targetId, setTargetId] = useState('')
  const [round, setRound] = useState('')
  const { data: tactics } = useTactics({})
  const { data: nades } = useNades({})
  const { data: results } = useResults()

  const options =
    kind === 'Tactic'
      ? (tactics ?? []).map((t) => ({ id: t.id, label: `${t.mapName}: ${t.name}` }))
      : kind === 'Nade'
        ? (nades ?? []).map((n) => ({ id: n.id, label: `${n.mapName}: ${n.title}` }))
        : (results ?? []).map((r) => ({
            id: r.id,
            label: `vs ${r.opponent} ${r.ourScore}:${r.opponentScore}`,
          }))
  const picked = options.find((option) => option.id === targetId)
  const roundNumber = Number(round)
  const canAdd =
    kind === 'Text' ? text.trim() !== '' : picked !== undefined && (kind !== 'Round' || roundNumber >= 1)

  function add() {
    const title =
      kind === 'Text'
        ? text.trim()
        : kind === 'Round'
          ? `Runda ${roundNumber}, ${picked!.label}`
          : picked!.label
    onAdd({
      kind,
      title: title.slice(0, titleMaxLength),
      targetId: kind === 'Text' ? null : targetId,
      roundNumber: kind === 'Round' ? roundNumber : null,
      isDone: false,
    })
    setText('')
    setTargetId('')
    setRound('')
  }

  return (
    <div className="flex flex-col gap-2 rounded-lg bg-surface-raised p-2">
      <Select
        aria-label="Rodzaj punktu"
        value={kind}
        onChange={(event) => {
          setKind(event.target.value as AgendaItemKind)
          setTargetId('')
        }}
      >
        {Object.entries(kindLabels).map(([value, label]) => (
          <option key={value} value={value}>
            {label}
          </option>
        ))}
      </Select>

      {kind === 'Text' ? (
        <Input
          aria-label="Treść punktu"
          maxLength={titleMaxLength}
          value={text}
          onChange={(event) => setText(event.target.value)}
        />
      ) : (
        <Select aria-label="Wybierz" value={targetId} onChange={(event) => setTargetId(event.target.value)}>
          <option value="">Wybierz…</option>
          {options.map((option) => (
            <option key={option.id} value={option.id}>
              {option.label}
            </option>
          ))}
        </Select>
      )}
      {kind === 'Round' && (
        <Input
          aria-label="Numer rundy"
          type="number"
          min={1}
          max={60}
          placeholder="Numer rundy"
          value={round}
          onChange={(event) => setRound(event.target.value)}
        />
      )}
      <Button variant="secondary" type="button" disabled={!canAdd} onClick={add}>
        + Dodaj punkt
      </Button>
    </div>
  )
}
