import { useState } from 'react'
import { Card } from '../../../components/ui/Card'
import { EmptyState } from '../../../components/ui/EmptyState'
import { Field } from '../../../components/ui/Field'
import { Select } from '../../../components/ui/Input'
import type { ProBenchmarks, ProBenchmarkValue } from '../../../services/proDemosApi'
import { formatValue, metricTitle } from '../labels'

const ALL = ''

interface FilterProps {
  label: string
  value: string
  options: { value: string; text: string }[]
  onChange: (value: string) => void
}

function Filter({ label, value, options, onChange }: FilterProps) {
  return (
    <Field label={label}>
      {(control) => (
        <Select {...control} value={value} onChange={(e) => onChange(e.target.value)}>
          {options.map((option) => (
            <option key={option.value} value={option.value}>
              {option.text}
            </option>
          ))}
        </Select>
      )}
    </Field>
  )
}

// With enough players but no value, it is their events together that fall short. A row asking for more
// than the small sample's events has no small level at all.
function missingReason(value: ProBenchmarkValue, data: ProBenchmarks) {
  const { minimumPlayers } = data
  if (value.playersSeen === 0) return 'brak danych w demkach'
  if (value.minimumSample > data.minimumPlayerSample) {
    return `za mało graczy z pełną próbą (${value.players} z ${minimumPlayers})`
  }
  if (value.players >= minimumPlayers) return `za mało prób (razem ${value.samples})`
  return `za mało prób (${value.players} z ${minimumPlayers} graczy)`
}

function Row({ value, data }: { value: ProBenchmarkValue; data: ProBenchmarks }) {
  const format = (number: number) => formatValue(value.metric, number)
  return (
    <tr className="border-t border-surface-raised">
      <th scope="row" className="py-1 pr-3 text-left font-normal text-text">
        {metricTitle(value.metric, value.side, value.variant)}
      </th>
      {value.median === null ? (
        <td colSpan={2} className="py-1 pr-3 text-text-muted">
          {missingReason(value, data)}
        </td>
      ) : (
        <>
          <td className="py-1 pr-3 text-text">
            {format(value.median)}
            {value.smallSample && (
              <span className="ml-2 text-xs whitespace-nowrap text-text-muted">mała próba</span>
            )}
          </td>
          <td className="py-1 pr-3 whitespace-nowrap">
            {format(value.percentile25!)}–{format(value.percentile75!)}
          </td>
        </>
      )}
      <td className="py-1 pr-3">{value.players}</td>
      <td className="py-1">{value.samples}</td>
    </tr>
  )
}

/** Reference values of the chosen map and side. */
export function BenchmarkTable({ data }: { data: ProBenchmarks }) {
  const [map, setMap] = useState(ALL)
  const [side, setSide] = useState<string>('T')
  const maps = [...new Set(data.values.flatMap((v) => v.map ?? []))]
  // New data may no longer have the chosen map.
  const activeMap = maps.some((name) => name === map) ? map : ALL
  const rows = data.values.filter((v) => (v.map ?? ALL) === activeMap && v.side === side)

  return (
    <Card className="flex flex-col gap-3">
      <h2 className="text-base font-semibold text-text">Wartości odniesienia</h2>
      <p className="text-sm text-text-muted">
        Policzone z {data.demoCount} {data.demoCount === 1 ? 'demki' : 'demek'}. Jeden gracz to jedna
        obserwacja; wartość pojawia się od {data.minimumPlayers} graczy z pełną próbą. Gdy tylu nie ma,
        liczymy ją z małej próby (od {data.minimumPlayers} graczy po co najmniej {data.minimumPlayerSample}{' '}
        prób i {data.minimumTotalSample} prób razem) i oznaczamy „mała próba”. Przy niej zakres 25–75 zawiera
        dużo przypadku. Powtarzana strefa śmierci wymaga pełnej próby.
      </p>
      {data.values.length === 0 ? (
        <EmptyState title="Nie ma jeszcze wartości." description="Wgraj demki pro powyżej." />
      ) : (
        <>
          <div className="grid gap-3 sm:grid-cols-2">
            <Filter
              label="Mapa"
              value={activeMap}
              onChange={setMap}
              options={[
                { value: ALL, text: 'Wszystkie mapy' },
                ...maps.map((name) => ({ value: name, text: name })),
              ]}
            />
            <Filter
              label="Strona"
              value={side}
              onChange={setSide}
              options={[
                { value: 'T', text: 'T' },
                { value: 'CT', text: 'CT' },
              ]}
            />
          </div>
          {rows.length === 0 ? (
            <p className="text-sm text-text-muted">Brak danych dla tego wyboru.</p>
          ) : (
            <div className="overflow-x-auto">
              <table className="w-full text-sm text-text-muted">
                <thead>
                  <tr className="text-left">
                    <th scope="col" className="pr-3 font-medium">
                      Metryka
                    </th>
                    <th scope="col" className="pr-3 font-medium">
                      Mediana
                    </th>
                    <th scope="col" className="pr-3 font-medium">
                      Zakres 25–75
                    </th>
                    <th scope="col" className="pr-3 font-medium">
                      Gracze
                    </th>
                    <th scope="col" className="font-medium">
                      Próbki
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {rows.map((value) => (
                    <Row key={`${value.metric}:${value.variant}`} value={value} data={data} />
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </>
      )}
    </Card>
  )
}
