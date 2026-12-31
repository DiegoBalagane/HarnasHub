import { memo, useMemo, useState } from 'react'
import type { AdvancedFormPoint, AdvancedPlayer } from '../../../services/advancedStatsApi'
import { buildFormSeries } from '../advancedStats'
import { useElementWidth } from '../hooks/useElementWidth'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

const HEIGHT = 220
const PAD_LEFT = 44
const PAD_RIGHT = 16
const PAD_TOP = 16
const PAD_BOTTOM = 28
const PLOT_HEIGHT = HEIGHT - PAD_TOP - PAD_BOTTOM
const DEFAULT_SELECTED = 3
const COLORS = ['#f59e0b', '#38bdf8', '#34d399', '#f472b6', '#a78bfa', '#fb923c', '#facc15', '#94a3b8']

interface PlayerFormChartProps {
  players: AdvancedPlayer[]
  form: AdvancedFormPoint[]
}

/** Line chart of the rating per match for the selected players (multi-select), same visual style as the team trend chart. */
function PlayerFormChartInner({ players, form }: PlayerFormChartProps) {
  const [selection, setSelection] = useState<string[] | null>(null)
  const [hover, setHover] = useState<AdvancedFormPoint | null>(null)
  const [chartRef, width] = useElementWidth(600)
  const plotWidth = width - PAD_LEFT - PAD_RIGHT
  const selected = useMemo(
    () => selection ?? players.slice(0, DEFAULT_SELECTED).map((p) => p.userId),
    [selection, players],
  )

  const { matchIds, series, min, max } = useMemo(() => {
    const model = buildFormSeries(form, selected)
    const ratings = model.series.flatMap((s) => s.points.map((p) => p.point.rating))
    return {
      ...model,
      min: Math.floor(Math.min(0.5, ...ratings) * 10) / 10,
      max: Math.ceil(Math.max(1.5, ...ratings) * 10) / 10,
    }
  }, [form, selected])

  const xOf = (index: number) =>
    PAD_LEFT + (matchIds.length > 1 ? (plotWidth / (matchIds.length - 1)) * index : plotWidth / 2)
  const yOf = (rating: number) => PAD_TOP + PLOT_HEIGHT * (1 - (rating - min) / (max - min))
  const ticks = [min, (min + max) / 2, max]

  function toggle(userId: string) {
    setSelection(selected.includes(userId) ? selected.filter((id) => id !== userId) : [...selected, userId])
  }

  return (
    <div className="w-full min-w-0" ref={chartRef}>
      <div className="mb-2 flex flex-wrap gap-2" role="group" aria-label="Gracze na wykresie formy">
        {players.map((player, index) => {
          const active = selected.includes(player.userId)
          return (
            <button
              key={player.userId}
              type="button"
              aria-pressed={active}
              onClick={() => toggle(player.userId)}
              className={`min-h-11 rounded-lg border px-3 text-sm ${
                active
                  ? 'border-control-border text-text'
                  : 'border-surface-border text-text-subtle hover:text-text-muted'
              }`}
            >
              <span
                className="mr-1 inline-block h-2 w-2 rounded-full"
                style={{ backgroundColor: COLORS[index % COLORS.length] }}
              />
              {player.name}
            </button>
          )
        })}
      </div>

      {matchIds.length === 0 ? (
        <p className="text-text-muted">Wybierz zawodnika, żeby zobaczyć jego formę.</p>
      ) : matchIds.length === 1 ? (
        <p className="text-text-muted">Wykres pojawi się, gdy będą co najmniej dwa mecze z demką.</p>
      ) : (
        <svg
          viewBox={`0 0 ${width} ${HEIGHT}`}
          height={HEIGHT}
          className="block w-full"
          onMouseLeave={() => setHover(null)}
          role="img"
          aria-label="Ocena HarnasHub w kolejnych meczach"
        >
          {ticks.map((tick) => (
            <g key={tick}>
              <line
                x1={PAD_LEFT}
                y1={yOf(tick)}
                x2={width - PAD_RIGHT}
                y2={yOf(tick)}
                className="stroke-surface-border"
                strokeWidth={1}
              />
              <text
                x={PAD_LEFT - 8}
                y={yOf(tick) + 4}
                textAnchor="end"
                fontSize={12}
                className="fill-text-muted"
              >
                {tick.toFixed(2)}
              </text>
            </g>
          ))}
          {series.map((s) => {
            const color = COLORS[players.findIndex((p) => p.userId === s.userId) % COLORS.length]
            const path = s.points
              .map((p, i) => `${i === 0 ? 'M' : 'L'} ${xOf(p.index)} ${yOf(p.point.rating)}`)
              .join(' ')
            return (
              <g key={s.userId}>
                <path
                  d={path}
                  fill="none"
                  stroke={color}
                  strokeWidth={2}
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
                {s.points.map((p) => (
                  <circle
                    key={p.point.matchResultId}
                    cx={xOf(p.index)}
                    cy={yOf(p.point.rating)}
                    r={4}
                    fill={color}
                    onPointerEnter={() => setHover(p.point)}
                    onClick={() => setHover(p.point)}
                  />
                ))}
              </g>
            )
          })}
        </svg>
      )}

      {hover && (
        <div className="mt-2 rounded-lg bg-surface-card px-3 py-2 text-xs text-text-muted">
          <p className="text-text-muted">
            {dateFormatter.format(new Date(hover.playedAtUtc))} · {hover.opponent} · {hover.map}
          </p>
          <p>
            {players.find((p) => p.userId === hover.userId)?.name}: ocena {hover.rating.toFixed(2)} · ADR{' '}
            {hover.adr.toFixed(1)}
          </p>
        </div>
      )}
    </div>
  )
}

export const PlayerFormChart = memo(PlayerFormChartInner)
