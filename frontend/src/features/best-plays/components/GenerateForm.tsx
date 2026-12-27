import { memo, useState, type FormEvent } from 'react'
import { Button } from '../../../components/ui/Button'
import { Card } from '../../../components/ui/Card'
import { Field } from '../../../components/ui/Field'
import { Input } from '../../../components/ui/Input'
import { SegmentedControl } from '../../../components/ui/SegmentedControl'
import { BEST_PLAYS_SETTINGS } from '../../../constants'
import type { GenerateBestPlaysPayload, PlaySource } from '../../../services/bestPlaysApi'
import type { MapSide } from '../../../services/mapStrategyApi'

const sides = [
  { id: 'T', label: 'T' },
  { id: 'CT', label: 'CT' },
] as const

const sources = [
  { id: 'Pro', label: 'Demki pro' },
  { id: 'Own', label: 'Nasze mecze' },
] as const

/** Props of {@link GenerateForm}. */
interface GenerateFormProps {
  isBusy: boolean
  onGenerate: (options: Omit<GenerateBestPlaysPayload, 'mapName'>) => void
}

/** A typed count as a whole number within 0..max. */
const toCount = (text: string, max: number) => Math.min(max, Math.max(0, Math.trunc(Number(text) || 0)))

/** Side, demo source and how many grenades and tactics to look for. */
export const GenerateForm = memo(function GenerateForm({ isBusy, onGenerate }: GenerateFormProps) {
  const [side, setSide] = useState<MapSide>('T')
  const [source, setSource] = useState<PlaySource>('Pro')
  const [nades, setNades] = useState(String(BEST_PLAYS_SETTINGS.defaultNades))
  const [tactics, setTactics] = useState(String(BEST_PLAYS_SETTINGS.defaultTactics))
  const nadeCount = toCount(nades, BEST_PLAYS_SETTINGS.maxNades)
  const tacticCount = toCount(tactics, BEST_PLAYS_SETTINGS.maxTactics)
  const isEmpty = nadeCount === 0 && tacticCount === 0

  function handleSubmit(event: FormEvent) {
    event.preventDefault()
    setNades(String(nadeCount))
    setTactics(String(tacticCount))
    onGenerate({ side, source, nadeCount, tacticCount })
  }

  return (
    <Card className="w-full">
      <form onSubmit={handleSubmit} noValidate className="flex flex-col gap-3">
        <div className="flex flex-wrap gap-3">
          <SegmentedControl label="Strona" options={sides} value={side} onChange={setSide} />
          <SegmentedControl label="Źródło demek" options={sources} value={source} onChange={setSource} />
        </div>

        <div className="grid grid-cols-2 gap-3 sm:max-w-sm">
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
        </div>

        {isEmpty && (
          <p role="alert" className="text-sm text-danger-400">
            Wybierz co najmniej jeden granat lub taktykę.
          </p>
        )}

        <Button type="submit" className="self-start" isLoading={isBusy} disabled={isEmpty}>
          Generuj
        </Button>
      </form>
    </Card>
  )
})
