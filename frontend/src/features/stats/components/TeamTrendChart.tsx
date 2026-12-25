import { recordLabel } from '../trendLabels'
import { useMemo, useState } from 'react'
import { useElementWidth } from '../hooks/useElementWidth'
import { AddDemoEmptyState } from './AddDemoEmptyState'
import { useTeamTrend } from '../hooks/useStats'
import { SectionLoading, SectionError } from '../../../components/ui/SectionStates'

const dateFormatter = new Intl.DateTimeFormat('pl-PL', { dateStyle: 'medium' })

const HEIGHT = 220
const PAD_LEFT = 44
const PAD_RIGHT = 16
const PAD_TOP = 16
const PAD_BOTTOM = 28
const PLOT_HEIGHT = HEIGHT - PAD_TOP - PAD_BOTTOM

/** Line chart of the team's cumulative win rate over logged matches, with a hover crosshair. */
export function TeamTrendChart() {
  const { data: points, isLoading, isError } = useTeamTrend()
  const [hoverIndex, setHoverIndex] = useState<number | null>(null)
  const [chartRef, width] = useElementWidth(600)
  const plotWidth = width - PAD_LEFT - PAD_RIGHT

  const scaled = useMemo(() => {
    if (!points || points.length === 0) return []
    const step = points.length > 1 ? plotWidth / (points.length - 1) : 0
    return points.map((point, index) => ({
      ...point,
      x: PAD_LEFT + step * index,
      y: PAD_TOP + PLOT_HEIGHT * (1 - point.winRatePercentage / 100),
    }))
  }, [points, plotWidth])

  if (isLoading) {
    return <SectionLoading label="Ładowanie trendu…" />
  }

  if (isError) {
    return <SectionError message="Nie udało się pobrać trendu." />
  }

  if (!points || points.length === 0) {
    return (
      <AddDemoEmptyState
        title="Brak danych o trendzie."
        description="Dodaj pierwszy wynik, żeby zobaczyć, jak zmienia się skuteczność drużyny."
      />
    )
  }

  const linePath = scaled.map((point, index) => `${index === 0 ? 'M' : 'L'} ${point.x} ${point.y}`).join(' ')
  const areaPath = `${linePath} L ${scaled[scaled.length - 1].x} ${PAD_TOP + PLOT_HEIGHT} L ${scaled[0].x} ${PAD_TOP + PLOT_HEIGHT} Z`
  const last = scaled[scaled.length - 1]
  const hovered = hoverIndex !== null ? scaled[hoverIndex] : null

  function handlePointer(event: React.PointerEvent<SVGSVGElement>) {
    const relativeX = event.clientX - event.currentTarget.getBoundingClientRect().left
    const step = scaled.length > 1 ? plotWidth / (scaled.length - 1) : 1
    const index = Math.max(0, Math.min(scaled.length - 1, Math.round((relativeX - PAD_LEFT) / step)))
    setHoverIndex(index)
  }

  return (
    <div className="w-full min-w-0" ref={chartRef}>
      <p className="mb-1 text-sm text-text-muted">
        Skuteczność drużyny w czasie ·{' '}
        <span className="font-medium text-text">{last.winRatePercentage.toFixed(0)}%</span> (
        {recordLabel(last)})
      </p>

      <svg
        viewBox={`0 0 ${width} ${HEIGHT}`}
        height={HEIGHT}
        className="block w-full touch-pan-y"
        onPointerDown={handlePointer}
        onPointerMove={handlePointer}
        onPointerLeave={(event) => event.pointerType === 'mouse' && setHoverIndex(null)}
      >
        {[0, 25, 50, 75, 100].map((tick) => {
          const y = PAD_TOP + PLOT_HEIGHT * (1 - tick / 100)
          return (
            <g key={tick}>
              <line
                x1={PAD_LEFT}
                y1={y}
                x2={width - PAD_RIGHT}
                y2={y}
                className="stroke-surface-border"
                strokeWidth={1}
              />
              <text x={PAD_LEFT - 8} y={y + 4} textAnchor="end" fontSize={12} className="fill-text-muted">
                {tick}%
              </text>
            </g>
          )
        })}

        <path d={areaPath} fillOpacity={0.12} stroke="none" className="fill-primary-500" />
        <path
          d={linePath}
          fill="none"
          className="stroke-primary-500"
          strokeWidth={2}
          strokeLinecap="round"
          strokeLinejoin="round"
        />

        <circle cx={last.x} cy={last.y} r={3.5} className="fill-primary-500" />

        {hovered && (
          <>
            <line
              x1={hovered.x}
              y1={PAD_TOP}
              x2={hovered.x}
              y2={PAD_TOP + PLOT_HEIGHT}
              className="stroke-control-border"
              strokeWidth={1}
            />
            <circle
              cx={hovered.x}
              cy={hovered.y}
              r={4}
              strokeWidth={2}
              className="fill-text stroke-primary-500"
            />
          </>
        )}
      </svg>

      {hovered && (
        <div className="mt-2 rounded-lg bg-surface-card px-3 py-2 text-xs text-text-muted">
          <p className="text-text-muted">{dateFormatter.format(new Date(hovered.playedAtUtc))}</p>
          <p>
            {hovered.won ? (
              <span className="text-success-400">Wygrana</span>
            ) : hovered.draw ? (
              <span className="text-text-muted">Remis</span>
            ) : (
              <span className="text-danger-400">Przegrana</span>
            )}{' '}
            · {hovered.winRatePercentage.toFixed(0)}% skuteczności ({recordLabel(hovered)})
          </p>
        </div>
      )}
    </div>
  )
}
