import { memo, useState, type FormEvent } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Field } from '../../../components/ui/Field'
import { Input, Select } from '../../../components/ui/Input'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { BEST_PLAYS_SETTINGS } from '../../../constants'
import type { GenerateBestPlaysPayload, RoundKind } from '../../../services/bestPlaysApi'
import type { MapSide } from '../../../services/mapStrategyApi'
import { plural } from '../../opponentReport/demoLabels'
import { isByFrequency, roundKindLabels, roundKinds } from '../labels'

const sides = [
  { id: 'T', label: 'T' },
  { id: 'CT', label: 'CT' },
] as const

/** Props of {@link GenerateForm}. */
interface GenerateFormProps {
  isBusy: boolean
  /** The result on screen: after a reload the form takes its side and kind of round, not the defaults. */
  shown?: { side: MapSide; roundKind: RoundKind }
  onGenerate: (options: Omit<GenerateBestPlaysPayload, 'mapName'>) => void
}

/** A typed count as a whole number within 0..max. */
const toCount = (text: string, max: number) => Math.min(max, Math.max(0, Math.trunc(Number(text) || 0)))

/** Side, kind of round and how many grenades and tactics to look for in pro demos; the counts stay folded until asked
 * for. */
export const GenerateForm = memo(function GenerateForm({ isBusy, shown, onGenerate }: GenerateFormProps) {
  const [side, setSide] = useState<MapSide>('T')
  const [roundKind, setRoundKind] = useState<RoundKind>('Any')
  // Set once the person chooses something, so a result arriving later does not undo the choice.
  const [isTouched, setIsTouched] = useState(false)
  const [nades, setNades] = useState(String(BEST_PLAYS_SETTINGS.defaultNades))
  const [tactics, setTactics] = useState(String(BEST_PLAYS_SETTINGS.defaultTactics))
  const [isEditing, setIsEditing] = useState(false)
  const nadeCount = toCount(nades, BEST_PLAYS_SETTINGS.maxNades)
  const tacticCount = toCount(tactics, BEST_PLAYS_SETTINGS.maxTactics)
  const isEmpty = nadeCount === 0 && tacticCount === 0

  if (shown && !isTouched) {
    setIsTouched(true)
    setSide(shown.side)
    setRoundKind(shown.roundKind)
  }

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setIsTouched(true)
    setNades(String(nadeCount))
    setTactics(String(tacticCount))
    onGenerate({ side, nadeCount, tacticCount, roundKind })
  }

  return (
    <Card className="w-full">
      <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-3">
        <div className="flex flex-wrap items-center gap-3">
          <SegmentedControl
            label="Strona"
            options={sides}
            value={side}
            onChange={(next: MapSide) => {
              setIsTouched(true)
              setSide(next)
            }}
          />
          <label className="flex items-center gap-2 text-sm text-text-muted">
            Rodzaj rundy
            <span className="w-40">
              <Select
                value={roundKind}
                onChange={(event) => {
                  setIsTouched(true)
                  setRoundKind(event.target.value as RoundKind)
                }}
              >
                {roundKinds.map((kind) => (
                  <option key={kind} value={kind}>
                    {roundKindLabels[kind]}
                  </option>
                ))}
              </Select>
            </span>
          </label>
          <p className="text-sm text-text-muted">
            Szukaj w demkach pro: {tacticCount} {plural(tacticCount, 'taktyka', 'taktyki', 'taktyk')},{' '}
            {nadeCount} {plural(nadeCount, 'granat', 'granaty', 'granatów')}
          </p>
          <Button
            variant="ghost"
            size="sm"
            aria-expanded={isEditing}
            onClick={() => setIsEditing(!isEditing)}
          >
            Zmień
          </Button>
          <Button type="submit" className="sm:ml-auto" isLoading={isBusy} disabled={isEmpty}>
            Generuj
          </Button>
        </div>

        {isByFrequency(roundKind) && (
          <p className="text-sm text-text-muted">
            Pokażemy to, co grane najczęściej, także gdy rzadko wygrywa.
            {roundKind === 'Eco' && ' Eco obejmuje też semi-eco.'}
          </p>
        )}

        {isEditing && (
          <div className="grid grid-cols-2 gap-3 sm:max-w-sm">
            <Field label="Taktyki" hint={`0–${BEST_PLAYS_SETTINGS.maxTactics}`}>
              {(control) => (
                <Input
                  {...control}
                  type="number"
                  inputMode="numeric"
                  min={0}
                  max={BEST_PLAYS_SETTINGS.maxTactics}
                  value={tactics}
                  onChange={(event) => setTactics(event.target.value)}
                />
              )}
            </Field>
            <Field label="Granaty" hint={`0–${BEST_PLAYS_SETTINGS.maxNades}`}>
              {(control) => (
                <Input
                  {...control}
                  type="number"
                  inputMode="numeric"
                  min={0}
                  max={BEST_PLAYS_SETTINGS.maxNades}
                  value={nades}
                  onChange={(event) => setNades(event.target.value)}
                />
              )}
            </Field>
          </div>
        )}

        {isEmpty && (
          <p role="alert" className="text-sm text-danger-400">
            Wybierz co najmniej jeden granat lub taktykę.
          </p>
        )}
      </form>
    </Card>
  )
})
