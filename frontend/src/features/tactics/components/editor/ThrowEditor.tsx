import { useState } from 'react'
import { Button } from '../../../../components/ui/Button'
import { IconButton } from '../../../../components/ui/IconButton'
import { Input, Select } from '../../../../components/ui/Input'
import type { GrenadeType, NadeEntry } from '../../../../services/nadesApi'
import { grenadeTypeLabels, grenadeTypes } from '../../../nades/labels'
import { formatRoundTime } from '../import/demoImport'
import {
  addThrow,
  canAddThrow,
  MAX_PURPOSE_LENGTH,
  newThrow,
  removeThrow,
  updateThrow,
  type DraftThrow,
  type TacticDraft,
} from './draft'
import type { RadarTool } from './radarTool'
import { RoundTimeField } from './RoundTimeField'

interface ThrowEditorProps {
  draft: TacticDraft
  stepIndex: number
  onChange: (draft: TacticDraft) => void
  onToolChange: (tool: RadarTool) => void
  selectedThrow: string | null
  onSelectThrow: (key: string | null) => void
  /** Library entries of the map. */
  nades: readonly NadeEntry[] | undefined
}

const slotValue = (value: string) => (value === '' ? null : Number(value))

function PlayerSelect({
  draft,
  value,
  onChange,
}: {
  draft: TacticDraft
  value: number | null
  onChange: (slot: number | null) => void
}) {
  return (
    <Select
      aria-label="Kto rzuca"
      value={value ?? ''}
      onChange={(event) => onChange(slotValue(event.target.value))}
    >
      <option value="">Kto rzuca?</option>
      {draft.players.map((player) => (
        <option key={player.slot} value={player.slot}>
          {player.slot}. {player.label}
        </option>
      ))}
    </Select>
  )
}

function TypeSelect({ value, onChange }: { value: GrenadeType; onChange: (type: GrenadeType) => void }) {
  return (
    <Select
      aria-label="Rodzaj granatu"
      value={value}
      onChange={(event) => onChange(event.target.value as GrenadeType)}
    >
      {grenadeTypes.map((type) => (
        <option key={type} value={type}>
          {grenadeTypeLabels[type]}
        </option>
      ))}
    </Select>
  )
}

/** "0:48 Dymna · 3. Wsparcie · odcina pomoc". */
function summary(draft: TacticDraft, grenade: DraftThrow): string {
  const player = draft.players.find((candidate) => candidate.slot === grenade.slot)
  const time = grenade.second === null ? '' : `${formatRoundTime(grenade.second)} `
  return [
    `${time}${grenadeTypeLabels[grenade.type]}`,
    player ? `${player.slot}. ${player.label}` : 'nikt',
    grenade.purpose,
  ]
    .filter(Boolean)
    .join(' · ')
}

/** The throws of the edited step: a new one is drawn on the radar or taken from the library. */
export function ThrowEditor({
  draft,
  stepIndex,
  onChange,
  onToolChange,
  selectedThrow,
  onSelectThrow,
  nades,
}: ThrowEditorProps) {
  const step = draft.steps[stepIndex]
  const [slot, setSlot] = useState<number | null>(null)
  const [type, setType] = useState<GrenadeType>('Smoke')
  const canAdd = canAddThrow(draft, stepIndex)
  const usable = nades?.filter((nade) => nade.landingX !== null && nade.landingY !== null) ?? []

  function startThrow() {
    // It starts where the player stands, unless moved afterwards.
    const position = step.positions.find((candidate) => candidate.slot === slot)
    onSelectThrow(null)
    onToolChange({ kind: 'throw', slot, type, from: position ? { x: position.x, y: position.y } : null })
  }

  function addFromLibrary(nadeId: string) {
    const nade = usable.find((candidate) => candidate.id === nadeId)
    if (!nade) return
    const grenade = newThrow({
      slot,
      type: nade.type,
      throwX: nade.throwX ?? null,
      throwY: nade.throwY ?? null,
      landX: nade.landingX!,
      landY: nade.landingY!,
      nadeEntryId: nade.id,
    })
    onChange(addThrow(draft, stepIndex, grenade))
    onSelectThrow(grenade.key)
  }

  return (
    <section aria-label="Rzuty" className="flex flex-col gap-2">
      <h3 className="text-sm font-semibold">Rzuty</h3>

      <ul className="flex flex-col gap-1">
        {step.throws.map((grenade) => {
          const isSelected = grenade.key === selectedThrow
          const change = (changes: Parameters<typeof updateThrow>[3]) =>
            onChange(updateThrow(draft, stepIndex, grenade.key, changes))

          return (
            <li key={grenade.key} className="rounded-lg bg-surface-card p-2">
              <div className="flex items-center gap-1">
                <button
                  type="button"
                  aria-expanded={isSelected}
                  onClick={() => onSelectThrow(isSelected ? null : grenade.key)}
                  className="min-h-11 min-w-0 flex-1 text-left text-sm break-words"
                >
                  {summary(draft, grenade)}
                </button>
                <IconButton
                  icon="trash"
                  label="Usuń rzut"
                  onClick={() => onChange(removeThrow(draft, stepIndex, grenade.key))}
                />
              </div>

              {isSelected && (
                <div className="flex flex-col gap-2">
                  <div className="grid grid-cols-2 gap-2">
                    <PlayerSelect
                      draft={draft}
                      value={grenade.slot}
                      onChange={(next) => change({ slot: next })}
                    />
                    <TypeSelect value={grenade.type} onChange={(next) => change({ type: next })} />
                  </div>
                  <RoundTimeField
                    label="Kiedy leci (czas rundy)"
                    value={grenade.second}
                    onChange={(second) => change({ second })}
                  />
                  <Input
                    aria-label="Po co ten rzut"
                    maxLength={MAX_PURPOSE_LENGTH}
                    placeholder="Po co ten rzut, np. odcina pomoc z CT"
                    value={grenade.purpose ?? ''}
                    onChange={(event) => change({ purpose: event.target.value || null })}
                  />
                  {grenade.throwX === null && (
                    <Button
                      variant="secondary"
                      size="sm"
                      className="self-start"
                      onClick={() => onToolChange({ kind: 'throwFrom', key: grenade.key })}
                    >
                      Zaznacz, skąd leci
                    </Button>
                  )}
                  <p className="text-xs text-text-subtle">Punkty rzutu przeciągniesz na radarze.</p>
                </div>
              )}
            </li>
          )
        })}
      </ul>

      {canAdd ? (
        <div className="flex flex-col gap-2 rounded-lg border border-surface-border p-2">
          <div className="grid grid-cols-2 gap-2">
            <PlayerSelect draft={draft} value={slot} onChange={setSlot} />
            <TypeSelect value={type} onChange={setType} />
          </div>
          <Button variant="secondary" onClick={startThrow}>
            + Dodaj rzut na mapie
          </Button>
          {usable.length > 0 && (
            <Select
              aria-label="Wybierz z biblioteki"
              value=""
              onChange={(e) => addFromLibrary(e.target.value)}
            >
              <option value="">…albo wybierz z biblioteki</option>
              {usable.map((nade) => (
                <option key={nade.id} value={nade.id}>
                  {grenadeTypeLabels[nade.type]} — {nade.title}
                </option>
              ))}
            </Select>
          )}
        </div>
      ) : (
        <p className="text-xs text-warning-300">
          Więcej rzutów się nie zmieści (10 w momencie, 40 w taktyce).
        </p>
      )}
    </section>
  )
}
